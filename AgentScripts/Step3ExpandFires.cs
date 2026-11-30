using System.Linq;
using Rimbara.Interaction;
using Rimbara.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step3ExpandFires
{
    private static readonly Vector2[] Positions =
    {
        new Vector2(-8f, 49f), new Vector2(11f, 58f), new Vector2(-15f, 42f), new Vector2(-3f, 54f), new Vector2(6f, 46f),
        new Vector2(17f, 50f), new Vector2(-12f, 63f), new Vector2(1f, 64f), new Vector2(13f, 68f), new Vector2(-19f, 55f)
    };

    public static string Main()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/FromAshes.unity")
            return "ERROR: active scene must be FromAshes, got " + scene.path;

        GameState state = Object.FindFirstObjectByType<GameState>();
        MissionSystem missions = Object.FindFirstObjectByType<MissionSystem>();
        DisasterChapter chapter = Object.FindFirstObjectByType<DisasterChapter>();
        WorldGuide guide = Object.FindFirstObjectByType<WorldGuide>();
        if (state == null || missions == null || chapter == null || guide == null)
            return "ERROR: missing GameState, MissionSystem, DisasterChapter or WorldGuide.";

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Interaction/RemainingFire.prefab");
        if (prefab == null) return "ERROR: RemainingFire.prefab not found.";

        FirePoint[] existing = Object.FindObjectsByType<FirePoint>(FindObjectsSortMode.None).OrderBy(f => f.Slot).ToArray();
        Transform parent = existing.Length > 0 ? existing[0].transform.parent : null;
        if (parent == null) return "ERROR: no existing fire parent.";

        for (int i = existing.Length; i < Positions.Length; i++)
        {
            GameObject fire = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(fire, "Add mission fire " + (i + 1));
            fire.name = "Remaining fire " + (i + 1).ToString("00");
            ScaleVisual(fire, 1.3f + (i % 6) * 0.1f);
            Configure(fire, i, state, missions);
            existing = Object.FindObjectsByType<FirePoint>(FindObjectsSortMode.None).OrderBy(f => f.Slot).ToArray();
        }

        if (existing.Length < Positions.Length) return "ERROR: only " + existing.Length + " fires after expansion.";

        FirePoint[] ordered = new FirePoint[Positions.Length];
        GameObject[] beacons = new GameObject[Positions.Length];
        Terrain terrain = Terrain.activeTerrain;
        for (int i = 0; i < Positions.Length; i++)
        {
            FirePoint fire = existing[i];
            Vector2 p = Positions[i];
            Vector3 position = new Vector3(p.x, 0f, p.y);
            if (terrain != null) position.y = terrain.SampleHeight(position) + terrain.transform.position.y + 0.05f;
            fire.transform.position = position;
            fire.transform.rotation = Quaternion.Euler(0f, i * 37f, 0f);
            if (fire.Slot != i) Configure(fire.gameObject, i, state, missions);
            ScaleVisual(fire.gameObject, 1.3f + (i % 6) * 0.1f);
            ordered[i] = fire;
            beacons[i] = fire.transform.Find("Beacon - REMAINING FIRE") != null
                ? fire.transform.Find("Beacon - REMAINING FIRE").gameObject
                : null;
        }

        AssignArray(chapter, "fires", ordered.Cast<Object>().ToArray());
        AssignArray(guide, "fires", ordered.Cast<Object>().ToArray());
        AssignArray(guide, "fireBeacons", beacons.Cast<Object>().ToArray());

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: " + ordered.Length + " fires configured in " + scene.path + " (profile goal " + state.Profile.Fires + ").";
    }

    private static void Configure(GameObject fire, int index, GameState state, MissionSystem missions)
    {
        FirePoint point = fire.GetComponent<FirePoint>();
        if (point == null) return;
        Transform flames = fire.transform.Find("Flames");
        Transform smoke = fire.transform.Find("Smoke");
        Transform steam = fire.transform.Find("Steam after suppression");
        Light glow = fire.GetComponentInChildren<Light>();
        point.Configure("fire-" + (index + 1).ToString("00"), index, state, missions,
            new[] { flames != null ? flames.GetComponent<ParticleSystem>() : null, smoke != null ? smoke.GetComponent<ParticleSystem>() : null },
            glow, steam != null ? steam.gameObject : null);
        point.ConfigureAudio(fire.GetComponent<AudioSource>());
    }

    private static void ScaleVisual(GameObject fire, float scale)
    {
        Transform flames = fire.transform.Find("Flames");
        Transform smoke = fire.transform.Find("Smoke");
        Transform steam = fire.transform.Find("Steam after suppression");
        if (flames != null) flames.localScale = Vector3.one * scale;
        if (smoke != null) smoke.localScale = Vector3.one * scale;
        if (steam != null) steam.localScale = Vector3.one * scale;
        Light glow = fire.GetComponentInChildren<Light>();
        if (glow != null)
        {
            glow.intensity = 2.4f * scale;
            glow.range = 7.5f * Mathf.Sqrt(scale);
        }
        SphereCollider target = fire.GetComponent<SphereCollider>();
        if (target != null) target.radius = 1.15f * (1f + (scale - 1.3f) * 0.35f);
    }

    private static void AssignArray(Object target, string property, Object[] values)
    {
        SerializedObject data = new SerializedObject(target);
        SerializedProperty list = data.FindProperty(property);
        if (list == null || !list.isArray) return;
        list.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}

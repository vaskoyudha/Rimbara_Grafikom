using System.Linq;
using Rimbara.Editor;
using Rimbara.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step4WireMissionZones
{
    public static string Main()
    {
        Scene scene = EditorSceneManager.OpenScene(StorylineBuilder.ScenePath, OpenSceneMode.Single);
        MissionSystem missions = Object.FindFirstObjectByType<MissionSystem>(FindObjectsInactive.Include);
        if (missions == null) throw new System.Exception("MissionSystem is missing.");
        SerializedObject serialized = new SerializedObject(missions);
        GameState state = serialized.FindProperty("state").objectReferenceValue as GameState;
        Transform inspection = serialized.FindProperty("inspectionMarker").objectReferenceValue as Transform;
        Transform post = serialized.FindProperty("volunteerPost").objectReferenceValue as Transform;
        if (state == null || inspection == null || post == null)
            throw new System.Exception("MissionSystem inspection/post wiring is incomplete.");

        GameObject objectiveRoot = scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Storyline objectives - Slavic village");
        if (objectiveRoot == null) throw new System.Exception("Objective root is missing.");
        Transform planting = EnsureAnchor(objectiveRoot.transform, "Planting zone destination", 0f, 16f);
        Transform fire = EnsureAnchor(objectiveRoot.transform, "Fire zone destination", 0f, 25f);
        missions.Configure(state, inspection, post, planting, fire);

        MissionZone[] zones = Object.FindObjectsByType<MissionZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MissionZone zone in zones) zone.gameObject.SetActive(true);

        EditorUtility.SetDirty(missions);
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        StorylineBuilder.VerifyChapter();
        return "OK: planting/fire destinations wired and " + zones.Length + " MissionZone triggers activated.";
    }

    private static Transform EnsureAnchor(Transform root, string name, float x, float z)
    {
        Transform anchor = root.Find(name);
        if (anchor == null)
        {
            anchor = new GameObject(name).transform;
            anchor.SetParent(root, false);
        }
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) throw new System.Exception("Active terrain is missing.");
        anchor.position = new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y + 0.06f, z);
        EditorUtility.SetDirty(anchor);
        return anchor;
    }
}

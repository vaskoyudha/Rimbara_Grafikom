using System;
using System.Linq;
using Rimbara.Interaction;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step3SpreadFires
{
    private static readonly Vector2[] Points =
    {
        new Vector2(-34f, 8f), new Vector2(-18f, -2f), new Vector2(28f, 3f),
        new Vector2(41f, 19f), new Vector2(-41f, 27f), new Vector2(-22f, 39f),
        new Vector2(3f, 22f), new Vector2(20f, 34f), new Vector2(-8f, 52f),
        new Vector2(33f, 51f)
    };

    public static string Main()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/FromAshes.unity")
            throw new InvalidOperationException("Active scene must be Assets/Scenes/FromAshes.unity, got " + scene.path);

        FirePoint[] fires = UnityEngine.Object.FindObjectsByType<FirePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .OrderBy(f => f.Slot).ToArray();
        if (fires.Length != Points.Length)
            throw new InvalidOperationException("Expected " + Points.Length + " fire points, found " + fires.Length);

        Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
        for (int i = 0; i < fires.Length; i++)
        {
            Vector2 point = Points[i];
            float y = 0.05f;
            if (terrain != null)
                y = terrain.SampleHeight(new Vector3(point.x, 0f, point.y)) + terrain.transform.position.y + 0.05f;
            fires[i].transform.position = new Vector3(point.x, y, point.y);
            fires[i].transform.rotation = Quaternion.Euler(0f, i * 37f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: 10 fires spread across the terrain in " + scene.path + ".";
    }
}

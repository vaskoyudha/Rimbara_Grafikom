using System.Linq;
using Rimbara.Editor;
using Rimbara.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step5GameplayFixes
{
    public static string Main()
    {
        Scene scene = EditorSceneManager.OpenScene(StorylineBuilder.ScenePath, OpenSceneMode.Single);
        int footprints = 0;
        Transform[] transforms = scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (Transform footprint in transforms.Where(t => t.name == "Inspection footprint"))
        {
            Object.DestroyImmediate(footprint.gameObject);
            footprints++;
        }

        const string prefabPath = "Assets/Prefabs/Interaction/RemainingFire.prefab";
        GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
        Transform logs = contents.transform.Find("campfire_logs_0_6");
        if (logs != null)
        {
            Object.DestroyImmediate(logs.gameObject);
            PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
        }
        PrefabUtility.UnloadPrefabContents(contents);

        int campfires = 0;
        foreach (FirePoint fire in Object.FindObjectsByType<FirePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform instanceLogs = fire.transform.Find("campfire_logs_0_6");
            if (instanceLogs == null) continue;
            Object.DestroyImmediate(instanceLogs.gameObject);
            campfires++;
        }

        GameObject environment = DisasterMapBuilder.FindEnvironment(scene);
        if (environment == null) throw new System.Exception("Environment root is missing.");
        Transform forest = environment.transform.Find("03 - hutan kebakar");
        if (forest == null) throw new System.Exception("Forest group is missing.");
        DisasterMapBuilder.WireRoadTreeDebris(forest);

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        StorylineBuilder.VerifyChapter();
        DebrisPickup[] debris = Object.FindObjectsByType<DebrisPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        return "OK: campfire visuals removed, " + footprints + " inspection footprints removed, "
            + campfires + " scene campfire overrides removed, " + debris.Length + " debris pickups configured.";
    }
}

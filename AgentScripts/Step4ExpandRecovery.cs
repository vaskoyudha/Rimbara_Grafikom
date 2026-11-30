using System;
using System.Linq;
using Rimbara.Editor;
using Rimbara.Interaction;
using Rimbara.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step4ExpandRecovery
{
    public static string Main()
    {
        Scene scene = EditorSceneManager.OpenScene(StorylineBuilder.ScenePath, OpenSceneMode.Single);
        GameObject root = scene.GetRootGameObjects().FirstOrDefault(r => r.name == RecoveryMapBuilder.RootName);
        if (root == null) throw new Exception("Recovery root is missing.");
        RecoveryChapter chapter = UnityEngine.Object.FindFirstObjectByType<RecoveryChapter>(FindObjectsInactive.Include);
        if (chapter == null) throw new Exception("RecoveryChapter is missing.");

        RecoverySeedling[] seeds = root.GetComponentsInChildren<RecoverySeedling>(true)
            .OrderBy(s => s.ObjectId).ToArray();
        RecoveryPlantingPoint[] beds = root.GetComponentsInChildren<RecoveryPlantingPoint>(true)
            .OrderBy(b => b.ObjectId).ToArray();
        RecoveryTask[] tasks = root.GetComponentsInChildren<RecoveryTask>(true);

        if (seeds.Length == 5 && beds.Length == 5)
            return "OK: Recovery already has 5 seedlings and 5 beds.";
        if (seeds.Length != 4 || beds.Length != 4)
            throw new Exception("Expected 4 recovery seedlings and 4 beds before expansion.");

        GameObject seedCopy = UnityEngine.Object.Instantiate(seeds[3].gameObject, seeds[3].transform.parent);
        seedCopy.name = "Recovery seedling 5";
        seedCopy.transform.position = Ground(-6.2f, -10.5f);
        RecoverySeedling fifthSeed = seedCopy.GetComponent<RecoverySeedling>();
        fifthSeed.Configure("recovery-seed-4", chapter,
            Child(seedCopy.transform, "Seedling pot visual"),
            Child(seedCopy.transform, "Recovery beacon - AMBIL BIBIT"),
            Child(seedCopy.transform, "Recovery focus ring"));

        GameObject bedCopy = UnityEngine.Object.Instantiate(beds[3].gameObject, beds[3].transform.parent);
        bedCopy.name = "Recovery planting bed 5";
        bedCopy.transform.position = Ground(14f, 18f);
        RecoveryPlantingPoint fifthBed = bedCopy.GetComponent<RecoveryPlantingPoint>();
        fifthBed.Configure("recovery-bed-4", chapter, 4,
            Child(bedCopy.transform, "Dug planting hole"),
            Child(bedCopy.transform, "Young planted tree"),
            Child(bedCopy.transform, "Watered soil and roots"),
            Child(bedCopy.transform, "Recovery beacon - TANAM DAN SIRAM"),
            Child(bedCopy.transform, "Recovery focus ring"));
        Child(bedCopy.transform, "Dug planting hole").SetActive(false);
        Child(bedCopy.transform, "Young planted tree").SetActive(false);
        Child(bedCopy.transform, "Watered soil and roots").SetActive(false);

        RecoverySeedling[] allSeeds = seeds.Concat(new[] { fifthSeed }).ToArray();
        RecoveryPlantingPoint[] allBeds = beds.Concat(new[] { fifthBed }).ToArray();
        chapter.Configure(chapter.Disaster, chapter.Ranger, allSeeds, allBeds, tasks);

        foreach (InteractableBehaviour target in allSeeds.Cast<InteractableBehaviour>().Concat(allBeds))
            EditorUtility.SetDirty(target);
        EditorUtility.SetDirty(chapter);
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        RecoveryMapBuilder.VerifyRecovery();
        return "OK: 5 recovery seedlings and 5 planting beds configured in " + StorylineBuilder.ScenePath + ".";
    }

    private static GameObject Child(Transform parent, string name)
    {
        Transform found = parent.Find(name);
        if (found == null) throw new Exception("Missing child " + name + " under " + parent.name + ".");
        return found.gameObject;
    }

    private static Vector3 Ground(float x, float z)
    {
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null) throw new Exception("Active terrain is missing.");
        return new Vector3(x, terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y + 0.06f, z);
    }
}

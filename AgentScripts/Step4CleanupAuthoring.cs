using System.Linq;
using Rimbara.Editor;
using Rimbara.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step4CleanupAuthoring
{
    public static string Main()
    {
        Scene scene = EditorSceneManager.OpenScene(StorylineBuilder.ScenePath, OpenSceneMode.Single);
        DebrisPickup[] pickups = Object.FindObjectsByType<DebrisPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int patched = 0;
        foreach (DebrisPickup pickup in pickups)
        {
            SerializedObject serialized = new SerializedObject(pickup);
            Reparent(serialized.FindProperty("preparedGround"), pickup, ref patched);
            Reparent(serialized.FindProperty("clearDust"), pickup, ref patched);
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: prepared patches and clear dust are siblings of " + pickups.Length + " debris roots; " + patched + " reparented.";
    }

    private static void Reparent(SerializedProperty property, DebrisPickup pickup, ref int patched)
    {
        if (property == null) return;
        GameObject target = property.objectReferenceValue as GameObject;
        if (target == null || target.transform.parent != pickup.transform) return;
        target.transform.SetParent(pickup.transform.parent, true);
        EditorUtility.SetDirty(target.transform);
        patched++;
    }
}

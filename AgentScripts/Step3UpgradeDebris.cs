using System;
using System.Linq;
using System.Reflection;
using Rimbara.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Step3UpgradeDebris
{
    public static string Main()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/FromAshes.unity")
            throw new InvalidOperationException("Active scene must be Assets/Scenes/FromAshes.unity, got " + scene.path);

        Type factory = AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("Rimbara.Editor.ParticleFactory"))
            .FirstOrDefault(t => t != null);
        if (factory == null) throw new InvalidOperationException("Rimbara.Editor.ParticleFactory not found.");
        MethodInfo clearDust = factory.GetMethod("ClearDust", BindingFlags.Public | BindingFlags.Static);
        if (clearDust == null) throw new InvalidOperationException("ParticleFactory.ClearDust not found.");
        var dustPrefab = (GameObject)clearDust.Invoke(null, null);
        if (dustPrefab == null) throw new InvalidOperationException("ClearDust prefab could not be created.");

        DebrisPickup[] debris = UnityEngine.Object.FindObjectsByType<DebrisPickup>(FindObjectsSortMode.None);
        int added = 0;
        foreach (DebrisPickup pile in debris)
        {
            var so = new SerializedObject(pile);
            SerializedProperty groundProp = so.FindProperty("preparedGround");
            var ground = groundProp.objectReferenceValue as GameObject;
            if (ground != null && ground.transform.parent == pile.transform)
                ground.transform.SetParent(pile.transform.parent, true);

            SerializedProperty dustProp = so.FindProperty("clearDust");
            if (dustProp.objectReferenceValue == null)
            {
                var dust = (GameObject)PrefabUtility.InstantiatePrefab(dustPrefab, pile.transform.parent);
                dust.name = pile.name.Replace("Designated debris", "Clear dust");
                dust.transform.position = pile.transform.position;
                dust.SetActive(false);
                dustProp.objectReferenceValue = dust;
                added++;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "OK: " + debris.Length + " debris configured (" + added + " dust effects added) in " + scene.path + ".";
    }
}

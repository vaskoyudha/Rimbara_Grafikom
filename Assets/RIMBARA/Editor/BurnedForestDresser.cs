using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rimbara.Editor
{
    // Applies the hand-authored burnt forest layout. No random placement and no
    // terrain sculpting: every object and every ground change is authored data.
    public static class BurnedForestDresser
    {
        private const string LayoutPath = "Assets/Settings/DisasterMap/BurntForestLayout.asset";

        [MenuItem("RIMBARA/Environment/Dress abandoned burned forest")]
        public static void Dress()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene scene = EditorSceneManager.OpenScene(StorylineBuilder.ScenePath, OpenSceneMode.Single);
            var layout = AssetDatabase.LoadAssetAtPath<BurntForestLayout>(LayoutPath);
            if (layout == null)
                throw new InvalidOperationException("Missing " + LayoutPath
                    + ". Capture the layout first (RIMBARA/Environment/Burnt Forest Layout).");

            GameObject environment = scene.GetRootGameObjects().FirstOrDefault(r =>
                r.name == DisasterMapBuilder.EnvironmentName || r.name == DisasterMapBuilder.LocalizedEnvironmentName);
            if (environment == null)
                throw new InvalidOperationException("The authored RIMBARA environment is missing.");

            BurntForestLayoutApplier.Apply(layout, environment.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Applied hand-authored burnt forest: " + layout.entries.Count + " entries.");
        }
    }
}

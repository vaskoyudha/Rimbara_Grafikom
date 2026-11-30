using System;
using Rimbara.UI;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    /// <summary>
    /// Authors the storyline-only HUD nodes into RimbaraHud.prefab without
    /// saving or regenerating any scene. Re-run after changing the welcome or
    /// mission-card layout.
    /// </summary>
    public static class StorylineHudAuthoring
    {
        private const string PrefabPath = "Assets/UI/RimbaraHud.prefab";

        [MenuItem("RIMBARA/UI/Author storyline HUD")]
        public static void Author()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode first.");

            UiKit kit = AssetDatabase.LoadAssetAtPath<UiKit>(FantasticThemeBuilder.AssetPath);
            if (kit == null)
                throw new InvalidOperationException("Run RIMBARA/UI/Build Fantastic theme first.");

            GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                HudThemeBuilder.EnsureStorylineNodes(contents.transform, kit);
                if (contents.GetComponent<WelcomeSequence>() == null)
                    contents.AddComponent<WelcomeSequence>();
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            HudReferenceWirer.Wire();
            Debug.Log("Authored storyline HUD nodes in " + PrefabPath + ".");
        }
    }
}

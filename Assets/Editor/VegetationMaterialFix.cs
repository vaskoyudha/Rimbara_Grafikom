using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rimbara.Editor
{
    /// <summary>
    /// The Slavic kit shares one coloursheet material between village props and
    /// vegetation, and the village pass repurposed it with the triplanar
    /// <c>Rimbara/Village Surface</c> shader. Trees, bushes, grass and moss that
    /// still reference it therefore render as pale plaster. Swap only the
    /// vegetation renderers back to the URP-Lit coloursheet used by tree 01b.
    /// Buildings, fences, roads and props are untouched.
    /// </summary>
    public static class VegetationMaterialFix
    {
        private const string VillageMaterialPath =
            "Assets/EmaceArt/Slavic World Free/Materials/EA03_LPNP-Slavika_Colorsheet_v1.mat";
        private const string VegetationMaterialPath =
            "Assets/EmaceArt/Slavic World Free/Materials/EA03_LPNP-Slavika_Colorsheet_wind_tree.mat";

        private static readonly string[] VegetationPrefixes =
        {
            "EA03_Nature_Tree_", "EA03_Nature_Bush_", "EA03_Nature_SweetFlag_",
            "EA03_Nature_TrunkPlant_", "EA03_Plant_", "EA03_Environment_Moss_",
            "EA03_Environment_RoadSide_"
        };

        [MenuItem("RIMBARA/Environment/Fix vegetation materials")]
        public static void FixSceneVegetation()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Exit Play mode first.");
            Scene scene = SceneManager.GetActiveScene();
            int changed = Apply(null);
            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("RIMBARA: restored green vegetation material on " + changed + " renderers.");
        }

        /// <summary>Applies the vegetation material to a hierarchy or the whole open scene.</summary>
        public static int Apply(Transform root)
        {
            Material village = AssetDatabase.LoadAssetAtPath<Material>(VillageMaterialPath);
            Material vegetation = AssetDatabase.LoadAssetAtPath<Material>(VegetationMaterialPath);
            if (village == null || vegetation == null)
                throw new System.InvalidOperationException("Missing Slavic kit coloursheet materials.");

            IEnumerable<Renderer> renderers = root != null
                ? root.GetComponentsInChildren<Renderer>(true)
                : Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int changed = 0;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !IsVegetation(renderer.transform)) continue;
                Material[] materials = renderer.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != village) continue;
                    materials[i] = vegetation;
                    dirty = true;
                }
                if (!dirty) continue;
                renderer.sharedMaterials = materials;
                changed++;
            }
            return changed;
        }

        private static bool IsVegetation(Transform transform)
        {
            for (Transform current = transform; current != null; current = current.parent)
            {
                foreach (string prefix in VegetationPrefixes)
                    if (current.name.StartsWith(prefix)) return true;
            }
            return false;
        }
    }
}

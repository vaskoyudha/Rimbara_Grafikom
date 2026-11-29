using System;
using System.IO;
using Rimbara.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.Editor
{
    /// <summary>
    /// Bakes the authored UI into RimbaraHud.prefab and the shared card styles
    /// into Card_*.prefab. The scene instance stays connected so the Inspector
    /// shows the real prefab, not a runtime-built hierarchy.
    /// </summary>
    public static class HudPrefabBaker
    {
        private const string UiFolder = "Assets/UI";
        private const string CardsFolder = "Assets/UI/Cards";
        private const string HudPath = "Assets/UI/RimbaraHud.prefab";

        [MenuItem("RIMBARA/UI/Bake HUD prefab")]
        public static void Bake()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode first.");

            GameObject root = GameObject.Find("UI - RIMBARA");
            if (root == null)
                throw new InvalidOperationException("Open FromAshes: UI - RIMBARA is missing.");
            Canvas canvas = root.GetComponent<Canvas>();
            if (canvas == null)
                throw new InvalidOperationException("UI - RIMBARA has no Canvas.");

            UiKit kit = AssetDatabase.LoadAssetAtPath<UiKit>(FantasticThemeBuilder.AssetPath);
            if (kit == null)
                throw new InvalidOperationException("Run RIMBARA/UI/Build Fantastic theme first.");

            EnsureFolder(CardsFolder);
            int tagged = HudCardCatalog.Tag(canvas);
            int cards = BuildCardPrefabs(kit);

            PrefabUtility.SaveAsPrefabAssetAndConnect(root, HudPath, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Baked " + HudPath + " with " + tagged + " tagged cards and " + cards + " card prefabs.");
        }

        private static int BuildCardPrefabs(UiKit kit)
        {
            int built = 0;
            foreach (HudSurface surface in Enum.GetValues(typeof(HudSurface)))
            {
                var go = new GameObject("Card_" + surface, typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = new Vector2(480f, 320f);
                var image = go.GetComponent<Image>();
                HudThemeBuilder.ApplyPanel(image, kit, surface);
                go.AddComponent<HudSurfaceTag>().surface = surface;

                string path = CardsFolder + "/Card_" + surface + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
                built++;
            }
            return built;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}

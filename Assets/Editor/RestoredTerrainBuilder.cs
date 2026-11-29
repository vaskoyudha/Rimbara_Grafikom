using Rimbara.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rimbara.Editor
{
    // Bakes the restored alphamap into an asset so the runtime does not repaint terrain.
    public static class RestoredTerrainBuilder
    {
        private const string Folder = "Assets/Settings/RestoredMap";
        private const string AssetPath = Folder + "/RestoredTerrain.asset";

        [MenuItem("RIMBARA/Environment/Bake restored terrain")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Stop Play Mode before baking the restored terrain.");
                return;
            }

            RestoredEnvironment environment = Object.FindFirstObjectByType<RestoredEnvironment>(FindObjectsInactive.Include);
            if (environment == null)
            {
                Debug.LogError("No RestoredEnvironment found in the open scene.");
                return;
            }

            var probe = new SerializedObject(environment);
            var terrain = probe.FindProperty("terrain").objectReferenceValue as Terrain;
            var restoredLayer = probe.FindProperty("restoredLayer").objectReferenceValue as TerrainLayer;
            if (terrain == null || terrain.terrainData == null || restoredLayer == null)
            {
                Debug.LogError("Restored environment needs a terrain and a restored layer before baking.");
                return;
            }

            TerrainData original = terrain.terrainData;
            TerrainLayer[] layers = original.terrainLayers;
            if (layers.Length < 2)
            {
                Debug.LogError($"Disaster terrain has {layers.Length} layer(s); baking needs at least two.");
                return;
            }

            EnsureFolder();
            TerrainData restored = AssetDatabase.LoadAssetAtPath<TerrainData>(AssetPath);
            if (restored == null)
            {
                restored = Object.Instantiate(original);
                restored.name = "RestoredTerrain";
                AssetDatabase.CreateAsset(restored, AssetPath);
            }

            restored.terrainLayers = new[] { layers[0], layers[1], restoredLayer };
            int resolution = restored.alphamapResolution;
            restored.SetAlphamaps(0, 0, RestoredEnvironment.BuildRestoredAlphamap(resolution, terrain.transform.position, restored.size));
            EditorUtility.SetDirty(restored);
            AssetDatabase.SaveAssets();

            var serialized = new SerializedObject(environment);
            serialized.FindProperty("restoredTerrain").objectReferenceValue = restored;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(environment.gameObject.scene);
            EditorSceneManager.SaveScene(environment.gameObject.scene);

            Debug.Log($"Restored terrain baked: {AssetPath}");
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
            AssetDatabase.CreateFolder("Assets/Settings", "RestoredMap");
        }
    }
}

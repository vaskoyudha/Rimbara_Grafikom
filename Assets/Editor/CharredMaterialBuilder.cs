using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rimbara.Editor
{
    /// <summary>
    /// Points the burnt-forest materials at the authored Poly Haven bark maps and
    /// applies them to the open scene. The kit tree meshes use a flat palette UV
    /// layout, so the bark is projected in world space (triplanar) instead of
    /// sampled through those UVs. Assets are updated in place so the open scene
    /// keeps its prefab references and layout.
    /// </summary>
    public static class CharredMaterialBuilder
    {
        private const string Folder = "Assets/Settings/DisasterMap";
        private const string KitTreeMaterialPath =
            "Assets/EmaceArt/Slavic World Free/Materials/EA03_LPNP-Slavika_Colorsheet_wind_tree.mat";
        private const string CharredTreeMaterialPath = Folder + "/CharredTree.mat";
        private const string CharredTreeSmokeMaterialPath = Folder + "/CharredTreeSmoke.mat";
        private const string CharredBarkMaterialPath = "Assets/Art/Materials/CharredBark.mat";

        private const string AuthoredBarkAlbedoPath = "Assets/Art/Textures/Bark/BarkBrown02_Albedo.jpg";
        private const string AuthoredBarkNormalPath = "Assets/Art/Textures/Bark/BarkBrown02_Normal.jpg";
        private const string AuthoredBarkArmPath = "Assets/Art/Textures/Bark/BarkBrown02_ARM.jpg";

        private const string TriplanarShaderName = "Rimbara/Charred Bark Triplanar";

        private static readonly string[] TreePrefixes =
        {
            "Scorched standing tree ",
            "Burned standing tree ",
            "Burned fallen tree ",
            "Fallen charred tree ",
            "Burnt branches ",
            "Damaged forest edge ",
            "Distant horizon tree "
        };

        [MenuItem("RIMBARA/Art/Rebuild Charred Materials")]
        public static void UpgradeAll()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode before applying charred tree textures.");

            EnsureAssets();
            ApplyToScene();
            AssetDatabase.SaveAssets();
            Debug.Log("RIMBARA charred materials now use the authored bark maps.");
        }

        /// <summary>Configures the authored bark importers and refreshes the materials only.</summary>
        public static void EnsureAssets()
        {
            ConfigureTexture(AuthoredBarkAlbedoPath, false);
            ConfigureTexture(AuthoredBarkNormalPath, true);
            ConfigureTexture(AuthoredBarkArmPath, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            CreateMaterials();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Assigns the new materials to the burnt trees in the open scene.</summary>
        public static void ApplyToScene()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Exit Play mode before applying charred tree materials.");

            Material tree = AssetDatabase.LoadAssetAtPath<Material>(CharredTreeMaterialPath);
            Material smoke = AssetDatabase.LoadAssetAtPath<Material>(CharredTreeSmokeMaterialPath);
            if (tree == null) return;

            Scene scene = SceneManager.GetActiveScene();
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int changed = 0;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                string root = FindTreeRoot(renderer.transform);
                if (root == null) continue;

                bool useSmoke = smoke != null &&
                    ((root.StartsWith("Damaged forest edge ", StringComparison.Ordinal) && IndexOf(root) % 4 == 0) ||
                     (root.StartsWith("Distant horizon tree ", StringComparison.Ordinal) && IndexOf(root) % 3 == 0));
                Material material = useSmoke ? smoke : tree;
                int count = Mathf.Max(1, renderer.sharedMaterials.Length);
                if (renderer.sharedMaterials.All(m => m == material)) continue;
                renderer.sharedMaterials = Enumerable.Repeat(material, count).ToArray();
                changed++;
            }

            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log("RIMBARA charred tree material applied to " + changed + " renderers in " + scene.name + ".");
        }

        private static void CreateMaterials()
        {
            Shader triplanar = Shader.Find(TriplanarShaderName);
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(AuthoredBarkAlbedoPath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(AuthoredBarkNormalPath);
            Texture2D arm = AssetDatabase.LoadAssetAtPath<Texture2D>(AuthoredBarkArmPath);

            if (triplanar == null || albedo == null)
            {
                Debug.LogWarning("RIMBARA charred bark needs the triplanar shader and " + AuthoredBarkAlbedoPath + ".");
                return;
            }

            Material kit = AssetDatabase.LoadAssetAtPath<Material>(KitTreeMaterialPath);

            Material tree = LoadOrCreateMaterial(CharredTreeMaterialPath, kit);
            ApplyTriplanar(tree, triplanar, albedo, normal, arm,
                new Color(1.25f, 1.15f, 1.05f, 1f), normalScale: 1.0f, desaturation: 0.55f,
                vertexColorInfluence: 0.45f, smoothness: 0.03f);

            Material smoke = LoadOrCreateMaterial(CharredTreeSmokeMaterialPath, tree);
            ApplyTriplanar(smoke, triplanar, albedo, normal, arm,
                new Color(0.50f, 0.48f, 0.45f, 1f), normalScale: 1.1f, desaturation: 0.85f,
                vertexColorInfluence: 0.45f, smoothness: 0f);

            Material bark = LoadOrCreateMaterial(CharredBarkMaterialPath, kit);
            ApplyTriplanar(bark, triplanar, albedo, normal, arm,
                new Color(0.62f, 0.58f, 0.54f, 1f), normalScale: 1.1f, desaturation: 0.70f,
                vertexColorInfluence: 0.35f, smoothness: 0.03f);

            AssetDatabase.SaveAssets();
        }

        private static void ApplyTriplanar(
            Material material, Shader shader, Texture2D albedo, Texture2D normal, Texture2D arm,
            Color tint, float normalScale, float desaturation, float vertexColorInfluence, float smoothness)
        {
            material.shader = shader;
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_NormalMap", normal);
            material.SetTexture("_ArmMap", arm);
            material.SetFloat("_OcclusionStrength", 0.85f);
            material.SetFloat("_SmoothnessScale", 1f);
            material.SetFloat("_NormalScale", normalScale);
            material.SetFloat("_TriplanarScale", 0.30f);
            material.SetFloat("_BlendSharpness", 4f);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_VertexColorInfluence", vertexColorInfluence);
            material.SetFloat("_Desaturation", desaturation);
            material.renderQueue = -1;
            EditorUtility.SetDirty(material);
        }

        private static Material LoadOrCreateMaterial(string path, Material source)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = source != null
                    ? new Material(source)
                    : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static void ConfigureTexture(string path, bool normal)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("No texture importer for " + path);
                return;
            }
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        private static string FindTreeRoot(Transform transform)
        {
            for (; transform != null; transform = transform.parent)
                foreach (string prefix in TreePrefixes)
                    if (transform.name.StartsWith(prefix, StringComparison.Ordinal))
                        return transform.name;
            return null;
        }

        private static int IndexOf(string name)
        {
            int space = name.LastIndexOf(' ');
            return space >= 0 && int.TryParse(name.Substring(space + 1), out int index) ? index : 0;
        }
    }
}

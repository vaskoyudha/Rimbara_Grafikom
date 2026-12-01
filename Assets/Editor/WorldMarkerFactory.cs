using System.Collections.Generic;
using System.IO;
using Rimbara.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rimbara.Editor
{
    /// <summary>
    /// Builds an authored objective marker: a thin light beam, a pool of light on
    /// the ground, two pulsing rings and a floating icon badge. The badge uses the
    /// project's own HUD icon set on a themed frame, so each job type reads
    /// differently and matches the rest of the game's art.
    /// </summary>
    internal static class WorldMarkerFactory
    {
        private const string Folder = "Assets/Art/WorldMarkers";
        private const string Materials = "Assets/Art/Materials";
        private const string ObjectiveFontPath = "Assets/External/Fonts/TMP/Cinzel-Bold SDF.asset";
        private const string ResourceFontPath = "Assets/External/Fonts/TMP/EBGaramond-Regular SDF.asset";

        private static readonly Dictionary<MarkerFont, TMP_FontAsset> FontCache =
            new Dictionary<MarkerFont, TMP_FontAsset>();

        private static TMP_FontAsset FontFor(MarkerFont font)
        {
            if (FontCache.TryGetValue(font, out TMP_FontAsset cached) && cached != null) return cached;
            string path = font == MarkerFont.Resource ? ResourceFontPath : ObjectiveFontPath;
            TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null) asset = AssetCatalog.Font;
            FontCache[font] = asset;
            return asset;
        }

        private const string BeamMeshPath = Folder + "/MarkerBeam.asset";
        private const string BeamTexturePath = Folder + "/MarkerPillarGradient.png";
        private const string HaloTexturePath = Folder + "/MarkerHalo.png";
        private const string QuadMeshPath = Folder + "/MarkerQuad.asset";
        private const string LabelPlatePath = Folder + "/MarkerLabelPlate.png";

        private static readonly HashSet<string> Generated = new HashSet<string>();

        public static GameObject Build(GameObject root, MarkerStyle style, float height)
        {
            EnsureFolder();
            RemoveGenerated(root.transform);
            BuildVisuals(root, height);
            ApplyStyle(root, style, height);
            return root;
        }

        /// <summary>
        /// Creates the marker hierarchy with no style-specific sprites or
        /// materials. Used to bake the shared Marker prefab; the per-marker look
        /// is applied afterwards by <see cref="ApplyStyle"/>.
        /// </summary>
        internal static void BuildVisuals(GameObject root, float height)
        {
            float iconHeight = height + 0.2f;
            float beamHeight = Mathf.Max(2.4f, height + 1.0f);

            TMP_Text labelText = FindLabel(root.transform);
            if (labelText == null)
                labelText = EnvironmentFactory.WorldText("Marker", root.transform, new Vector3(0f, iconHeight + 0.78f, 0f), Color.white, 2.4f, 9f);
            EnsureLabelBacking(labelText);

            GameObject beam = MarkerObject("Marker pillar", root.transform, BeamMesh(), null);
            beam.transform.localPosition = Vector3.zero;
            beam.transform.localScale = new Vector3(1f, beamHeight, 1f);

            GameObject disc = MarkerObject("Marker disc", root.transform, QuadMesh(), null);
            disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(2.2f, 2.2f, 1f);

            GameObject inner = MarkerObject("Marker ring inner", root.transform, AssetCatalog.RingMesh(), null);
            inner.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            inner.transform.localScale = new Vector3(0.78f, 1f, 0.78f);

            GameObject outer = MarkerObject("Marker ring outer", root.transform, AssetCatalog.RingMesh(), null);
            outer.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            outer.transform.localScale = new Vector3(1.18f, 1f, 1.18f);

            GameObject badge = new GameObject("Marker badge");
            badge.transform.SetParent(root.transform, false);
            badge.transform.localPosition = new Vector3(0f, iconHeight, 0f);
            badge.AddComponent<Billboard>();

            GameObject halo = MarkerObject("Marker halo", badge.transform, QuadMesh(), null);
            halo.transform.localScale = Vector3.one * 0.95f;

            SpriteObject("Marker backing", badge.transform, null, Color.white, 10);
            SpriteObject("Marker icon", badge.transform, null, Color.white, 11);

            MarkerBeacon beacon = root.GetComponent<MarkerBeacon>();
            if (beacon == null) beacon = root.AddComponent<MarkerBeacon>();
            var serialized = new SerializedObject(beacon);
            serialized.FindProperty("badge").objectReferenceValue = badge.transform;
            serialized.FindProperty("icon").objectReferenceValue = badge.transform.Find("Marker icon");
            serialized.FindProperty("halo").objectReferenceValue = halo.transform;
            serialized.FindProperty("ringInner").objectReferenceValue = inner.transform;
            serialized.FindProperty("ringOuter").objectReferenceValue = outer.transform;
            serialized.FindProperty("pillar").objectReferenceValue = beam.transform;
            serialized.FindProperty("disc").objectReferenceValue = disc.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = 2;
        }

        /// <summary>
        /// Applies one job type's look to an existing marker hierarchy. Works for
        /// plain scene markers and for instances of the shared Marker prefab.
        /// </summary>
        internal static void ApplyStyle(GameObject root, MarkerStyle style, float height)
        {
            float iconHeight = height + 0.2f;
            float beamHeight = Mathf.Max(2.4f, height + 1.0f);
            float frameSize = FrameSize(style.Frame);
            float iconSize = IconSize(style.Frame);

            TMP_Text labelText = FindLabel(root.transform);
            if (labelText == null)
                labelText = EnvironmentFactory.WorldText(style.Label, root.transform, new Vector3(0f, iconHeight + 0.78f, 0f), style.Color, 2.4f, 9f);
            StyleLabel(labelText, style, iconHeight);
            labelText.gameObject.name = "Label - " + style.Label;
            EnsureLabelBacking(labelText);

            string key = Key(style.Color);
            Material beamMaterial = AdditiveMaterial("Marker beam " + key, style.Color, LoadTexture(BeamTexturePath), 0.55f);
            Material haloMaterial = AdditiveMaterial("Marker halo " + key, style.Color, LoadTexture(HaloTexturePath), 0.9f);
            Material ringMaterial = AdditiveMaterial("Marker ring " + key, style.Color, null, 1f);

            SetMaterial(root.transform, "Marker pillar", beamMaterial);
            SetMaterial(root.transform, "Marker disc", haloMaterial);
            SetMaterial(root.transform, "Marker ring inner", ringMaterial);
            SetMaterial(root.transform, "Marker ring outer", ringMaterial);
            SetMaterial(root.transform, "Marker badge/Marker halo", haloMaterial);

            Transform beam = root.transform.Find("Marker pillar");
            if (beam != null) beam.localScale = new Vector3(1f, beamHeight, 1f);

            Transform badge = root.transform.Find("Marker badge");
            if (badge != null) badge.localPosition = new Vector3(0f, iconHeight, 0f);

            Transform backing = badge != null ? badge.Find("Marker backing") : null;
            if (backing != null)
            {
                Sprite frameSprite = BadgeSprite(style.Frame);
                var renderer = backing.GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.sprite = frameSprite;
                if (frameSprite != null) backing.localScale = Vector3.one * (frameSize / SpriteSize(frameSprite));
            }

            Transform icon = badge != null ? badge.Find("Marker icon") : null;
            if (icon != null)
            {
                Sprite iconSprite = LoadIcon(style.IconPath);
                var renderer = icon.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    renderer.sprite = iconSprite;
                    renderer.color = style.Color;
                }
                if (iconSprite != null) icon.localScale = Vector3.one * (iconSize / SpriteSize(iconSprite));
            }
        }

        internal static void RecordOverrides(GameObject root)
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                PrefabUtility.RecordPrefabInstancePropertyModifications(transform.gameObject);
            foreach (Component component in root.GetComponentsInChildren<Component>(true))
                if (component != null) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        private static void EnsureLabelBacking(TMP_Text label)
        {
            if (label == null) return;

            Transform backingT = label.transform.Find("Label backing");
            if (backingT == null)
            {
                var go = new GameObject("Label backing", typeof(SpriteRenderer), typeof(WorldLabelBacking));
                go.layer = 2;
                go.transform.SetParent(label.transform, false);
                backingT = go.transform;
                backingT.localPosition = new Vector3(0f, 0f, 0.02f);
                backingT.localRotation = Quaternion.identity;
            }

            Sprite plateSprite = LabelPlateSprite();
            if (plateSprite == null) return;

            var renderer = backingT.GetComponent<SpriteRenderer>();
            if (renderer == null) return;
            renderer.sprite = plateSprite;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(2.4f, 0.62f);
            renderer.sortingOrder = -1;
            renderer.color = Color.white;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var backing = backingT.GetComponent<WorldLabelBacking>();
            if (backing == null) backing = backingT.gameObject.AddComponent<WorldLabelBacking>();
            var serialized = new SerializedObject(backing);
            serialized.FindProperty("label").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite LabelPlateSprite()
        {
            if (!Generated.Contains(LabelPlatePath))
            {
                if (!File.Exists(LabelPlatePath)) WriteLabelPlate(LabelPlatePath);
                AssetDatabase.ImportAsset(LabelPlatePath, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(LabelPlatePath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spriteBorder = new Vector4(32f, 32f, 32f, 32f);
                    importer.spritePixelsPerUnit = 128f;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }
                Generated.Add(LabelPlatePath);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(LabelPlatePath);
        }

        private static void WriteLabelPlate(string path)
        {
            const int width = 128;
            const int height = 64;
            const float radius = 30f;
            const float border = 2f;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            float cx = (width - 1) * 0.5f;
            float cy = (height - 1) * 0.5f;
            float halfW = width * 0.5f - 1f;
            float halfH = height * 0.5f - 1f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float qx = Mathf.Abs(x - cx) - (halfW - radius);
                    float qy = Mathf.Abs(y - cy) - (halfH - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float sd = outside + inside - radius;
                    Color32 color;
                    if (sd > 0.5f)
                        color = new Color32(0, 0, 0, 0);
                    else if (sd > -border)
                        color = new Color32(201, 154, 63, 200);
                    else
                        color = new Color32(18, 14, 11, 238);
                    pixels[y * width + x] = color;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        /// <summary>Rebuilds the shared Marker.prefab so every instance inherits the label plate.</summary>
        [MenuItem("RIMBARA/World/Rebuild marker prefab")]
        public static void RebuildSharedPrefab()
        {
            string path = Folder + "/Marker.prefab";
            if (!File.Exists(path)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                BuildVisuals(root, 1f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
        }

        private static void SetMaterial(Transform root, string name, Material material)
        {
            Transform target = root.Find(name);
            var renderer = target != null ? target.GetComponent<Renderer>() : null;
            if (renderer != null) renderer.sharedMaterial = material;
        }

        private static void StyleLabel(TMP_Text label, MarkerStyle style, float iconHeight)
        {
            TMP_FontAsset font = FontFor(style.Font);
            if (font != null)
            {
                label.font = font;
                label.fontStyle = FontStyles.Normal;
            }

            label.text = style.Label;
            label.color = Color.Lerp(style.Color, new Color(0.96f, 0.91f, 0.80f), 0.55f);
            label.fontSize = style.Font == MarkerFont.Resource ? 2.7f : 2.5f;
            label.fontSizeMin = 1.4f;
            label.fontSizeMax = 2.8f;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.transform.localPosition = new Vector3(0f, iconHeight + 0.78f, 0f);
            label.rectTransform.sizeDelta = new Vector2(10f, 2.6f);
        }

        private static GameObject MarkerObject(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.layer = 2;
            return go;
        }

        private static GameObject SpriteObject(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.layer = 2;
            return go;
        }

        private static float SpriteSize(Sprite sprite)
        {
            Vector2 size = sprite.bounds.size;
            return Mathf.Max(size.x, size.y);
        }

        private static float FrameSize(MarkerFrame frame) =>
            frame == MarkerFrame.Diamond ? 0.92f : frame == MarkerFrame.Circle ? 0.82f : 0.84f;

        private static float IconSize(MarkerFrame frame) =>
            frame == MarkerFrame.Diamond ? 0.38f : 0.44f;

        private static TMP_Text FindLabel(Transform root)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                if (text != null && text.name.StartsWith("Label - ")) return text;
            return null;
        }

        private static void RemoveGenerated(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (child.name == "Floating diamond" || child.name.StartsWith("Marker "))
                    Object.DestroyImmediate(child.gameObject);
            }
        }

        private static string Key(Color color)
        {
            if (ColorApproximately(color, MarkerStyles.Equipment.Color)) return "Amber";
            if (ColorApproximately(color, MarkerStyles.Debris.Color)) return "Ember";
            if (ColorApproximately(color, MarkerStyles.Road.Color)) return "Road";
            if (ColorApproximately(color, MarkerStyles.Seedling.Color)) return "Spring";
            if (ColorApproximately(color, MarkerStyles.Planting.Color)) return "Leaf";
            if (ColorApproximately(color, MarkerStyles.Water.Color)) return "Cyan";
            if (ColorApproximately(color, MarkerStyles.Habitat.Color)) return "DeepGreen";
            if (ColorApproximately(color, MarkerStyles.Ranger.Color)) return "Forest";
            if (ColorApproximately(color, MarkerStyles.Inspect.Color)) return "AmberGreen";
            return "Amber";
        }

        private static bool ColorApproximately(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "WorldMarkers");
        }

        private static Material AdditiveMaterial(string name, Color color, Texture2D texture, float alpha)
        {
            string path = Materials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent - 1;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite LoadIcon(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            Debug.LogWarning("Marker icon missing: " + path + ", falling back to Icon_Zone.");
            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/Icon_Zone.png");
        }

        private static Texture2D LoadTexture(string path)
        {
            if (!Generated.Contains(path))
            {
                if (path.EndsWith("MarkerPillarGradient.png")) WriteBeamGradient(path);
                else WriteHalo(path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                Generated.Add(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Sprite BadgeSprite(MarkerFrame frame)
        {
            string path = Folder + "/MarkerBadge_" + frame + ".png";
            if (!Generated.Contains(path))
            {
                WriteBadge(path, frame);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 100f;
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.SaveAndReimport();
                }
                Generated.Add(path);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WriteBeamGradient(string path)
        {
            const int width = 4;
            const int height = 64;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float alpha = Mathf.Pow(1f - v, 2.2f);
                byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                for (int x = 0; x < width; x++) pixels[y * width + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void WriteHalo(string path)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void WriteBadge(string path, MarkerFrame frame)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            float centre = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sd = BadgeDistance(x - centre, y - centre, frame);
                    Color32 color;
                    if (sd > 0.5f)
                        color = new Color32(0, 0, 0, 0);
                    else if (sd > -2.5f)
                        color = new Color32(10, 7, 4, 255);
                    else if (sd > -10f)
                        color = new Color32(201, 154, 63, 245);
                    else
                    {
                        float depth = Mathf.Clamp01(-sd / 100f);
                        byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(46, 28, depth));
                        byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(33, 20, depth));
                        byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(22, 13, depth));
                        color = new Color32(r, g, b, 235);
                    }
                    pixels[y * size + x] = color;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static float BadgeDistance(float x, float y, MarkerFrame frame)
        {
            const float radius = 116f;
            if (frame == MarkerFrame.Diamond)
                return (Mathf.Abs(x) + Mathf.Abs(y) - radius) * 0.7071f;
            if (frame == MarkerFrame.Circle)
                return Mathf.Sqrt(x * x + y * y) - radius;

            const float half = 108f;
            const float corner = 34f;
            float qx = Mathf.Abs(x) - (half - corner);
            float qy = Mathf.Abs(y) - (half - corner);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - corner;
        }

        private static Mesh BeamMesh()
        {
            if (Generated.Contains(BeamMeshPath))
                return AssetDatabase.LoadAssetAtPath<Mesh>(BeamMeshPath);

            const int sides = 24;
            const float bottomRadius = 0.17f;
            const float topRadius = 0.04f;
            var vertices = new Vector3[sides * 2];
            var uv = new Vector2[sides * 2];
            var triangles = new int[sides * 6];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices[i * 2] = new Vector3(cos * bottomRadius, 0f, sin * bottomRadius);
                vertices[i * 2 + 1] = new Vector3(cos * topRadius, 1f, sin * topRadius);
                uv[i * 2] = new Vector2(i / (float)sides, 0f);
                uv[i * 2 + 1] = new Vector2(i / (float)sides, 1f);
                int next = (i + 1) % sides;
                int t = i * 6;
                triangles[t] = i * 2;
                triangles[t + 1] = i * 2 + 1;
                triangles[t + 2] = next * 2;
                triangles[t + 3] = next * 2;
                triangles[t + 4] = i * 2 + 1;
                triangles[t + 5] = next * 2 + 1;
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BeamMeshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Marker beam" };
                AssetDatabase.CreateAsset(mesh, BeamMeshPath);
            }
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            Generated.Add(BeamMeshPath);
            return mesh;
        }

        private static Mesh QuadMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(QuadMeshPath);
            if (mesh != null) return mesh;

            var vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f)
            };
            var uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            var triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh = new Mesh { name = "Marker quad", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, QuadMeshPath);
            return mesh;
        }
    }
}

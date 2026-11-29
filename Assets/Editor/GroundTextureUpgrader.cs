using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Editor
{
    public static class GroundTextureUpgrader
    {
        private const int Resolution = 1024;
        private const string MenuPath = "RIMBARA/Art/Upgrade Ground Textures";

        private sealed class SoilJob
        {
            public string AlbedoPath;
            public float Amplitude;
            public float Smoothness;
            public int Seed;
            public float NormalStrength;
        }

        [MenuItem(MenuPath)]
        public static void UpgradeAll()
        {
            var jobs = new[]
            {
                new SoilJob { AlbedoPath = "Assets/Settings/DisasterMap/Village-soil.png", Amplitude = 0.09f, Smoothness = 0.12f, Seed = 11, NormalStrength = 10f },
                new SoilJob { AlbedoPath = "Assets/Settings/DisasterMap/Burnt-soil.png", Amplitude = 0.04f, Smoothness = 0.05f, Seed = 23, NormalStrength = 8f },
                new SoilJob { AlbedoPath = "Assets/Art/Textures/DryEarth.png", Amplitude = 0.09f, Smoothness = 0.06f, Seed = 37, NormalStrength = 10f },
                new SoilJob { AlbedoPath = "Assets/Art/Textures/BurntEarth.png", Amplitude = 0.045f, Smoothness = 0.05f, Seed = 41, NormalStrength = 8f },
                new SoilJob { AlbedoPath = "Assets/Art/Textures/NewGrowth.png", Amplitude = 0.09f, Smoothness = 0.10f, Seed = 53, NormalStrength = 10f },
                new SoilJob { AlbedoPath = "Assets/Settings/RestoredMap/RestoredSoil.png", Amplitude = 0.09f, Smoothness = 0.14f, Seed = 67, NormalStrength = 10f },
            };

            foreach (SoilJob job in jobs) GenerateSoil(job);

            GenerateDerived("Assets/EmaceArt/Slavic World Free/Texture/Pobbles_Sand_Dirt.png",
                "Assets/Art/Terrain/Dirt", 0.10f, 5f);
            GenerateMaskOnly("Assets/EmaceArt/Slavic World Free/Texture/Flower_Grass.png",
                "Assets/Art/Terrain/Flowers_Mask.png", 0.10f);
            GenerateMaskOnly("Assets/EmaceArt/Slavic World Free/Texture/Flower_Grass.png",
                "Assets/Art/Terrain/Grass_Mask.png", 0.10f);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (SoilJob job in jobs) ConfigureSoilImporters(job.AlbedoPath);
            ConfigureImporter("Assets/Art/Terrain/Dirt_Normal.png", TextureImporterType.NormalMap, false, false);
            ConfigureImporter("Assets/Art/Terrain/Dirt_Mask.png", TextureImporterType.Default, false, true);
            ConfigureImporter("Assets/Art/Terrain/Flowers_Mask.png", TextureImporterType.Default, false, true);
            ConfigureImporter("Assets/Art/Terrain/Grass_Mask.png", TextureImporterType.Default, false, true);

            AssignAll();
            AssetDatabase.SaveAssets();
            Debug.Log("RIMBARA ground textures upgraded to " + Resolution + " px with normal and mask maps.");
        }

        public static void GenerateSoilTexture(string albedoPath, Color mean, float amplitude, float smoothness, float normalStrength, int seed)
        {
            var albedo = new Color[Resolution * Resolution];
            var height = new float[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                float macro = Fbm(x, y, Resolution, 4, 32, seed);
                float meso = Fbm(x, y, Resolution, 16, 128, seed + 101);
                float micro = Fbm(x, y, Resolution, 64, 512, seed + 211);
                float grain = ValueNoise(x * 256f / Resolution, y * 256f / Resolution, 256, seed + 307);
                float speck = Hash(x, y, Resolution, seed + 401);
                float variation = (macro - 0.5f) + (meso - 0.5f) * 0.7f + (micro - 0.5f) * 0.45f;
                variation /= 1.075f;
                float shade = variation * amplitude * 2f + (grain - 0.5f) * amplitude * 0.5f +
                    (speck - 0.5f) * amplitude * 0.12f;
                float tint = (meso - 0.5f) * amplitude * 0.3f;
                Color color = new Color(mean.r + shade + tint, mean.g + shade * 0.95f - tint * 0.4f,
                    mean.b + shade * 0.9f + tint * 0.2f, 1f);
                albedo[y * Resolution + x] = Clamp01(color);
                height[y * Resolution + x] = macro * 0.33f + meso * 0.23f + micro * 0.21f + grain * 0.18f + speck * 0.012f;
            }

            WritePng(albedoPath, albedo);
            WriteNormal(MapPath(albedoPath, "_Normal"), height, normalStrength, false);
            WriteMask(MapPath(albedoPath, "_Mask"), height, smoothness, false);
        }

        public static void ApplyMaps(TerrainLayer layer, string albedoPath, float normalScale, float smoothness)
        {
            if (layer == null) return;
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath(albedoPath, "_Normal"));
            layer.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MapPath(albedoPath, "_Mask"));
            layer.normalScale = normalScale;
            layer.smoothness = smoothness;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
        }

        private static void GenerateSoil(SoilJob job)
        {
            Color[] source = ReadPixels(job.AlbedoPath, out int width, out int height);
            Measure(source, out Color mean, out _);
            float amplitude = job.Amplitude;
            var albedo = new Color[Resolution * Resolution];
            var relief = new float[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                float macro = Fbm(x, y, Resolution, 4, 32, job.Seed);
                float meso = Fbm(x, y, Resolution, 16, 128, job.Seed + 101);
                float micro = Fbm(x, y, Resolution, 64, 512, job.Seed + 211);
                float grain = ValueNoise(x * 256f / Resolution, y * 256f / Resolution, 256, job.Seed + 307);
                float speck = Hash(x, y, Resolution, job.Seed + 401);
                float variation = (macro - 0.5f) + (meso - 0.5f) * 0.7f + (micro - 0.5f) * 0.45f;
                variation /= 1.075f;
                float shade = variation * amplitude * 2f + (grain - 0.5f) * amplitude * 0.5f +
                    (speck - 0.5f) * amplitude * 0.12f;
                float tint = (meso - 0.5f) * amplitude * 0.3f;
                Color color = new Color(mean.r + shade + tint, mean.g + shade * 0.95f - tint * 0.4f,
                    mean.b + shade * 0.9f + tint * 0.2f, 1f);
                albedo[y * Resolution + x] = Clamp01(color);
                relief[y * Resolution + x] = macro * 0.33f + meso * 0.23f + micro * 0.21f + grain * 0.18f + speck * 0.012f;
            }

            WritePng(job.AlbedoPath, albedo);
            WriteNormal(MapPath(job.AlbedoPath, "_Normal"), relief, job.NormalStrength, false);
            WriteMask(MapPath(job.AlbedoPath, "_Mask"), relief, job.Smoothness, false);
            Debug.Log("Ground texture generated: " + job.AlbedoPath + " " + width + "x" + height + " -> " + Resolution + "x" + Resolution);
        }

        private static void GenerateDerived(string albedoPath, string outputBase, float smoothness, float normalStrength)
        {
            float[] relief = ReadHeight(albedoPath);
            relief = Blur3(Blur3(relief));
            WriteNormal(outputBase + "_Normal.png", relief, normalStrength, false);
            WriteMask(outputBase + "_Mask.png", relief, smoothness, false);
        }

        private static void GenerateMaskOnly(string albedoPath, string maskPath, float smoothness)
        {
            float[] relief = ReadHeight(albedoPath);
            relief = Blur3(Blur3(relief));
            WriteMask(maskPath, relief, smoothness, false);
        }

        private static float[] ReadHeight(string albedoPath)
        {
            Color[] pixels = ReadPixels(albedoPath, out int width, out int height);
            var relief = new float[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                int sx = Mathf.Clamp(x * width / Resolution, 0, width - 1);
                int sy = Mathf.Clamp(y * height / Resolution, 0, height - 1);
                Color color = pixels[sy * width + sx];
                relief[y * Resolution + x] = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            }
            Normalize(relief);
            return relief;
        }

        private static Color[] ReadPixels(string path, out int width, out int height)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            width = texture.width;
            height = texture.height;
            Color[] pixels = texture.GetPixels();
            UnityEngine.Object.DestroyImmediate(texture);
            return pixels;
        }

        private static void Measure(Color[] pixels, out Color mean, out float range)
        {
            double r = 0d, g = 0d, b = 0d;
            float minR = 1f, minG = 1f, minB = 1f, maxR = 0f, maxG = 0f, maxB = 0f;
            foreach (Color color in pixels)
            {
                r += color.r; g += color.g; b += color.b;
                minR = Mathf.Min(minR, color.r); maxR = Mathf.Max(maxR, color.r);
                minG = Mathf.Min(minG, color.g); maxG = Mathf.Max(maxG, color.g);
                minB = Mathf.Min(minB, color.b); maxB = Mathf.Max(maxB, color.b);
            }
            float count = Mathf.Max(1, pixels.Length);
            mean = new Color((float)(r / count), (float)(g / count), (float)(b / count), 1f);
            range = Mathf.Max(maxR - minR, Mathf.Max(maxG - minG, maxB - minB));
        }

        private static void WritePng(string path, Color[] pixels)
        {
            var texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void WriteNormal(string path, float[] relief, float strength, bool blur)
        {
            if (blur) relief = Blur3(relief);
            var pixels = new Color[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                float left = relief[y * Resolution + Wrap(x - 1)];
                float right = relief[y * Resolution + Wrap(x + 1)];
                float down = relief[Wrap(y - 1) * Resolution + x];
                float up = relief[Wrap(y + 1) * Resolution + x];
                float dx = (right - left) * strength;
                float dy = (up - down) * strength;
                Vector3 normal = new Vector3(-dx, -dy, 1f).normalized;
                pixels[y * Resolution + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f,
                    normal.z * 0.5f + 0.5f, 1f);
            }
            WritePng(path, pixels);
        }

        private static void WriteMask(string path, float[] relief, float smoothness, bool blur)
        {
            if (blur) relief = Blur3(relief);
            var pixels = new Color[Resolution * Resolution];
            for (int i = 0; i < pixels.Length; i++)
            {
                float height = relief[i];
                pixels[i] = new Color(0f, Mathf.Lerp(0.8f, 1f, height), height, smoothness);
            }
            WritePng(path, pixels);
        }

        private static float[] Blur3(float[] source)
        {
            var result = new float[source.Length];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                float sum = 0f;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    sum += source[Wrap(y + dy) * Resolution + Wrap(x + dx)];
                result[y * Resolution + x] = sum / 9f;
            }
            return result;
        }

        private static void Normalize(float[] values)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (float value in values)
            {
                min = Mathf.Min(min, value);
                max = Mathf.Max(max, value);
            }
            float range = Mathf.Max(0.0001f, max - min);
            for (int i = 0; i < values.Length; i++) values[i] = (values[i] - min) / range;
        }

        private static float Fbm(int x, int y, int size, int minPeriod, int maxPeriod, int seed)
        {
            float sum = 0f, amplitude = 0.5f, total = 0f;
            for (int period = minPeriod; period <= maxPeriod; period *= 2)
            {
                sum += ValueNoise(x * (float)period / size, y * (float)period / size, period, seed + period) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
            }
            return sum / total;
        }

        private static float ValueNoise(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float v00 = Hash(xi, yi, period, seed);
            float v10 = Hash(xi + 1, yi, period, seed);
            float v01 = Hash(xi, yi + 1, period, seed);
            float v11 = Hash(xi + 1, yi + 1, period, seed);
            return Mathf.Lerp(Mathf.Lerp(v00, v10, fx), Mathf.Lerp(v01, v11, fx), fy);
        }

        private static float Hash(int x, int y, int period, int seed)
        {
            x = ((x % period) + period) % period;
            y = ((y % period) + period) % period;
            unchecked
            {
                uint hash = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash ^= hash >> 16;
                return (hash & 0x00FFFFFFu) / 16777215f;
            }
        }

        public static void ConfigureSoilImporters(string albedoPath)
        {
            ConfigureImporter(albedoPath, TextureImporterType.Default, true, false);
            ConfigureImporter(MapPath(albedoPath, "_Normal"), TextureImporterType.NormalMap, false, false);
            ConfigureImporter(MapPath(albedoPath, "_Mask"), TextureImporterType.Default, false, true);
        }

        private static void ConfigureImporter(string path, TextureImporterType type, bool sRGB, bool keepAlpha)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("No texture importer for " + path);
                return;
            }
            importer.textureType = type;
            importer.sRGBTexture = sRGB;
            importer.alphaSource = keepAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.SaveAndReimport();
        }

        private static void AssignAll()
        {
            Assign("Assets/Settings/DisasterMap/VillageSoil.terrainlayer", "Assets/Settings/DisasterMap/Village-soil.png", 1f, 0.12f);
            Assign("Assets/Settings/DisasterMap/BurntSoil.terrainlayer", "Assets/Settings/DisasterMap/Burnt-soil.png", 1f, 0.05f);
            Assign("Assets/Art/Environment/DryEarth.terrainlayer", "Assets/Art/Textures/DryEarth.png", 1f, 0.06f);
            Assign("Assets/Art/Environment/BurntEarth.terrainlayer", "Assets/Art/Textures/BurntEarth.png", 1f, 0.05f);
            Assign("Assets/Art/Environment/NewGrowth.terrainlayer", "Assets/Art/Textures/NewGrowth.png", 1f, 0.10f);
            Assign("Assets/Settings/RestoredMap/RestoredSoil.terrainlayer", "Assets/Settings/RestoredMap/RestoredSoil.png", 1f, 0.14f);
            Assign("Assets/Settings/DisasterMap/NewLayer.terrainlayer", "Assets/Art/Textures/DryEarth.png", 1f, 0.06f);
            Assign("Assets/Settings/DisasterMap/NewLayer 1.terrainlayer", "Assets/Art/Textures/DryEarth.png", 1f, 0.06f);

            AssignExplicit("Assets/Art/Terrain/Dirt.terrainlayer", "Assets/EmaceArt/Slavic World Free/Texture/Pobbles_Sand_Dirt.png",
                "Assets/Art/Terrain/Dirt_Normal.png", "Assets/Art/Terrain/Dirt_Mask.png", 1f, 0.10f);
            AssignExplicit("Assets/Art/Terrain/Flowers.terrainlayer", "Assets/EmaceArt/Slavic World Free/Texture/Flower_Grass.png",
                "Assets/EmaceArt/Slavic World Free/Texture/Flower_Grass_NM.png", "Assets/Art/Terrain/Flowers_Mask.png", 1f, 0.10f);
            AssignExplicit("Assets/Art/Terrain/Grass.terrainlayer", "Assets/EmaceArt/Slavic World Free/Texture/Flower_Grass.png",
                "Assets/EmaceArt/Slavic World Free/Texture/Flower_Grass_NM.png", "Assets/Art/Terrain/Grass_Mask.png", 1f, 0.10f);
        }

        private static void Assign(string layerPath, string albedoPath, float normalScale, float smoothness)
        {
            AssignExplicit(layerPath, albedoPath, MapPath(albedoPath, "_Normal"), MapPath(albedoPath, "_Mask"), normalScale, smoothness);
        }

        private static void AssignExplicit(string layerPath, string albedoPath, string normalPath, string maskPath, float normalScale, float smoothness)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                Debug.LogWarning("Missing terrain layer " + layerPath);
                return;
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            layer.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            layer.normalScale = normalScale;
            layer.smoothness = smoothness;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
        }

        private static string MapPath(string albedoPath, string suffix)
        {
            string directory = Path.GetDirectoryName(albedoPath) ?? string.Empty;
            return (directory + "/" + Path.GetFileNameWithoutExtension(albedoPath) + suffix + ".png").Replace('\\', '/');
        }

        private static Color Clamp01(Color color)
        {
            return new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);
        }

        private static int Wrap(int value)
        {
            return (value + Resolution) % Resolution;
        }
    }
}

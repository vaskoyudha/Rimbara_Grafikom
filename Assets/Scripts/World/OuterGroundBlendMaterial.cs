using UnityEngine;

namespace Rimbara.World
{
    /// <summary>
    /// Builds the outer horizon-skirt material from the same terrain layers and
    /// alphamap the playable terrain uses. The disaster phase uses a baked skirt
    /// material; the restored (green) phase swaps the terrain to a 3-layer blend,
    /// so the skirt must be rebuilt from those layers or it reads as a flat,
    /// differently coloured ring around the playable ground.
    /// </summary>
    public static class OuterGroundBlendMaterial
    {
        public const string ShaderName = "Rimbara/Outer Ground Blend";

        /// <summary>
        /// Builds a material that blends <paramref name="layers"/> through
        /// <paramref name="alphamap"/>. <paramref name="shaderSource"/> is any
        /// material already using the blend shader (the disaster skirt), which
        /// avoids relying on <see cref="Shader.Find"/> in a player build.
        /// Returns <paramref name="fallback"/> if the shader or inputs are missing.
        /// </summary>
        public static Material Build(Terrain terrain, TerrainLayer[] layers, float[,,] alphamap,
            int resolution, Material shaderSource, Material fallback)
        {
            Shader shader = shaderSource != null ? shaderSource.shader : Shader.Find(ShaderName);
            if (shader == null || terrain == null || layers == null || layers.Length < 3
                || alphamap == null || resolution < 2)
                return fallback;

            int res = resolution;
            var pixels = new Color32[res * res];
            for (int z = 0; z < res; z++)
            {
                for (int x = 0; x < res; x++)
                {
                    int i = z * res + x;
                    pixels[i] = new Color32(
                        ToByte(alphamap[z, x, 0]),
                        ToByte(alphamap[z, x, 1]),
                        ToByte(alphamap[z, x, 2]),
                        0);
                }
            }

            var alphamapTexture = new Texture2D(res, res, TextureFormat.RGBA32, false, true)
            {
                name = "RestoredOuterGroundAlphamap",
                wrapMode = TextureWrapMode.Mirror,
                filterMode = FilterMode.Bilinear
            };
            alphamapTexture.SetPixels32(pixels);
            alphamapTexture.Apply(false, false);

            TerrainLayer village = layers[0];
            TerrainLayer burnt = layers[1];
            TerrainLayer restored = layers[2];

            var material = new Material(shader) { name = "RestoredOuterGround (blend)" };
            material.SetTexture("_Layer0", village.diffuseTexture);
            material.SetTexture("_Layer1", burnt.diffuseTexture);
            material.SetTexture("_Layer2", restored.diffuseTexture);
            material.SetFloat("_Tile0", Mathf.Max(village.tileSize.x, 0.01f));
            material.SetFloat("_Tile1", Mathf.Max(burnt.tileSize.x, 0.01f));
            material.SetFloat("_Tile2", Mathf.Max(restored.tileSize.x, 0.01f));
            material.SetTexture("_Normal0", burnt.normalMapTexture != null ? burnt.normalMapTexture : village.normalMapTexture);
            material.SetTexture("_Normal1", restored.normalMapTexture);
            material.SetFloat("_NormalScale", 1f);
            material.SetTexture("_Alpha0", alphamapTexture);
            material.SetTexture("_Alpha1", Texture2D.blackTexture);
            Vector3 position = terrain.transform.position;
            Vector3 size = terrain.terrainData != null ? terrain.terrainData.size : new Vector3(120f, 1f, 120f);
            material.SetVector("_TerrainRect", new Vector4(position.x, position.z, size.x, size.z));
            material.SetColor("_BaseColor", new Color(1f, 0.96f, 0.86f, 1f));
            material.SetFloat("_Brightness", 1f);
            material.SetFloat("_VertexColorInfluence", 0.12f);
            material.SetFloat("_Smoothness", 0.06f);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        /// <summary>Destroys a material built by <see cref="Build"/> and its generated alphamap.</summary>
        public static void Release(Material material)
        {
            if (material == null) return;
            Texture2D alphamap = material.HasProperty("_Alpha0") ? material.GetTexture("_Alpha0") as Texture2D : null;
            if (alphamap != null)
            {
                if (Application.isPlaying) Object.Destroy(alphamap);
                else Object.DestroyImmediate(alphamap);
            }
            if (Application.isPlaying) Object.Destroy(material);
            else Object.DestroyImmediate(material);
        }

        private static byte ToByte(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
    }
}

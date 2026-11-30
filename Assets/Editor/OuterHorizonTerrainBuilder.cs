using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rimbara.Editor
{
    /// <summary>
    /// Replaces the baked "Outer Horizon Ground Skirt" mesh with a real Terrain:
    /// copies the skirt's heightfield into a TerrainData, cuts a hole for the
    /// playable 120 m terrain, and mirrors the playable splatmap outward exactly
    /// like Rimbara/Outer Ground Blend does at runtime. The skirt renderer is
    /// disabled (not deleted) so the change is reversible.
    /// </summary>
    public static class OuterHorizonTerrainBuilder
    {
        private const string TerrainAssetPath = "Assets/Settings/DisasterMap/OuterHorizonTerrain.asset";
        private const string SkirtMeshPath = "Assets/Settings/DisasterMap/OuterHorizonSkirt.asset";
        private const string TerrainName = "Outer Horizon Ground Terrain";
        private const string SkirtName = "Outer Horizon Ground Skirt";
        private const float OuterSize = 420f;
        private const float OuterHeight = 40f;
        private const int HeightmapResolution = 513;
        private const int AlphamapResolution = 512;
        private const int BaseMapResolution = 1024;
        private const float HoleInset = 1.5f;
        private const float SeamBlend = 8f;
        private const float UnderTerrainDrop = 0.1f;

        [MenuItem("RIMBARA/World/Build Outer Horizon Terrain", priority = 100)]
        public static void Build()
        {
            Terrain playable = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None)
                .Where(t => t.terrainData != null)
                .OrderBy(t => t.terrainData.size.x)
                .FirstOrDefault();
            if (playable == null) { Debug.LogError("[OuterHorizonTerrain] No playable Terrain found."); return; }

            TerrainData playableData = playable.terrainData;
            TerrainLayer[] layers = playableData.terrainLayers;
            if (layers == null || layers.Length == 0) { Debug.LogError("[OuterHorizonTerrain] Playable terrain has no TerrainLayers."); return; }

            GameObject skirt = GameObject.Find(SkirtName);
            Mesh skirtMesh = AssetDatabase.LoadAssetAtPath<Mesh>(SkirtMeshPath);
            if (skirt == null || skirtMesh == null) { Debug.LogError($"[OuterHorizonTerrain] Missing '{SkirtName}' or {SkirtMeshPath}."); return; }

            Vector3 playablePos = playable.transform.position;
            Vector3 playableSize = playableData.size;
            Vector3 outerPos = new Vector3(
                playablePos.x - (OuterSize - playableSize.x) * 0.5f,
                playablePos.y,
                playablePos.z - (OuterSize - playableSize.z) * 0.5f);

            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainAssetPath);
            bool created = data == null;
            if (created) data = new TerrainData();
            data.heightmapResolution = HeightmapResolution;
            data.alphamapResolution = AlphamapResolution;
            data.baseMapResolution = BaseMapResolution;
            data.size = new Vector3(OuterSize, OuterHeight, OuterSize);
            data.terrainLayers = layers;

            float[,] heights = BuildHeights(skirtMesh, skirt.transform, playable, data, outerPos, playablePos, playableSize);
            data.SetHeights(0, 0, heights);

            bool[,] holes = BuildHoles(data, outerPos, playablePos, playableSize);
            data.SetHoles(0, 0, holes);

            float[,,] alphamap = BuildMirroredAlphamap(playable, data, outerPos);
            data.SetAlphamaps(0, 0, alphamap);

            if (created) AssetDatabase.CreateAsset(data, TerrainAssetPath);
            else EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            GameObject go = GameObject.Find(TerrainName);
            if (go == null)
            {
                go = Terrain.CreateTerrainGameObject(data);
                go.name = TerrainName;
                Undo.RegisterCreatedObjectUndo(go, "Create Outer Horizon Terrain");
            }
            Terrain terrain = go.GetComponent<Terrain>();
            if (terrain == null) terrain = go.AddComponent<Terrain>();
            terrain.terrainData = data;
            terrain.drawInstanced = true;
            terrain.materialTemplate = playable.materialTemplate;
            go.transform.SetParent(skirt.transform.parent, true);
            go.transform.position = outerPos;
            TerrainCollider collider = go.GetComponent<TerrainCollider>();
            if (collider != null) Object.DestroyImmediate(collider);

            MeshRenderer skirtRenderer = skirt.GetComponent<MeshRenderer>();
            if (skirtRenderer != null && skirtRenderer.enabled)
            {
                Undo.RecordObject(skirtRenderer, "Disable Outer Horizon Skirt");
                skirtRenderer.enabled = false;
            }

            EditorSceneManager.MarkSceneDirty(go.scene);
            var sb = new StringBuilder();
            sb.AppendLine($"[OuterHorizonTerrain] Built '{TerrainName}' at {outerPos} size={data.size} hm={data.heightmapResolution} am={data.alphamapResolution} holes={data.holesResolution} layers={layers.Length}");
            sb.AppendLine($"[OuterHorizonTerrain] heightmap min={heights.Cast<float>().Min():F3} max={heights.Cast<float>().Max():F3}; holes false={CountHoles(holes)}/{holes.Length}; skirt renderer disabled; scene NOT saved.");
            Debug.Log(sb.ToString());
        }

        private static float[,] BuildHeights(Mesh mesh, Transform skirt, Terrain playable, TerrainData data,
            Vector3 outerPos, Vector3 playablePos, Vector3 playableSize)
        {
            Vector3[] local = mesh.vertices;
            int n = Mathf.RoundToInt(Mathf.Sqrt(local.Length));
            if (n * n != local.Length)
                throw new System.InvalidOperationException($"Skirt mesh is not a square grid ({local.Length} vertices).");

            Matrix4x4 toWorld = skirt.localToWorldMatrix;
            var world = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++) world[i] = toWorld.MultiplyPoint3x4(local[i]);
            float minX = world.Min(v => v.x);
            float maxX = world.Max(v => v.x);
            float minZ = world.Min(v => v.z);
            float maxZ = world.Max(v => v.z);
            float stepX = (maxX - minX) / (n - 1);
            float stepZ = (maxZ - minZ) / (n - 1);
            var grid = new float[n, n];
            for (int i = 0; i < world.Length; i++)
            {
                int ix = Mathf.Clamp(Mathf.RoundToInt((world[i].x - minX) / stepX), 0, n - 1);
                int iz = Mathf.Clamp(Mathf.RoundToInt((world[i].z - minZ) / stepZ), 0, n - 1);
                grid[iz, ix] = world[i].y;
            }

            int res = data.heightmapResolution;
            float pMinX = playablePos.x;
            float pMaxX = playablePos.x + playableSize.x;
            float pMinZ = playablePos.z;
            float pMaxZ = playablePos.z + playableSize.z;
            var heights = new float[res, res];
            for (int z = 0; z < res; z++)
            {
                float wz = outerPos.z + z / (res - 1f) * OuterSize;
                for (int x = 0; x < res; x++)
                {
                    float wx = outerPos.x + x / (res - 1f) * OuterSize;
                    float meshY = SampleGrid(grid, minX, minZ, stepX, stepZ, n, wx, wz);
                    float worldY = meshY;
                    bool inside = wx >= pMinX && wx <= pMaxX && wz >= pMinZ && wz <= pMaxZ;
                    if (inside)
                    {
                        worldY = playablePos.y + playable.SampleHeight(new Vector3(wx, 0f, wz)) - UnderTerrainDrop;
                    }
                    else
                    {
                        float dx = Mathf.Max(pMinX - wx, 0f, wx - pMaxX);
                        float dz = Mathf.Max(pMinZ - wz, 0f, wz - pMaxZ);
                        float distance = Mathf.Sqrt(dx * dx + dz * dz);
                        if (distance < SeamBlend)
                        {
                            float cx = Mathf.Clamp(wx, pMinX, pMaxX);
                            float cz = Mathf.Clamp(wz, pMinZ, pMaxZ);
                            float edgeY = playablePos.y + playable.SampleHeight(new Vector3(cx, 0f, cz)) - UnderTerrainDrop;
                            float t = Mathf.SmoothStep(0f, 1f, distance / SeamBlend);
                            worldY = Mathf.Lerp(edgeY, meshY, t);
                        }
                    }
                    heights[z, x] = Mathf.Clamp01((worldY - outerPos.y) / OuterHeight);
                }
            }
            return heights;
        }

        private static bool[,] BuildHoles(TerrainData data, Vector3 outerPos, Vector3 playablePos, Vector3 playableSize)
        {
            int res = data.holesResolution;
            var holes = new bool[res, res];
            float pMinX = playablePos.x + HoleInset;
            float pMaxX = playablePos.x + playableSize.x - HoleInset;
            float pMinZ = playablePos.z + HoleInset;
            float pMaxZ = playablePos.z + playableSize.z - HoleInset;
            for (int z = 0; z < res; z++)
            {
                float wz = outerPos.z + (z + 0.5f) / res * OuterSize;
                for (int x = 0; x < res; x++)
                {
                    float wx = outerPos.x + (x + 0.5f) / res * OuterSize;
                    bool insidePlayable = wx > pMinX && wx < pMaxX && wz > pMinZ && wz < pMaxZ;
                    holes[z, x] = !insidePlayable;
                }
            }
            return holes;
        }

        private static float[,,] BuildMirroredAlphamap(Terrain playable, TerrainData data, Vector3 outerPos)
        {
            TerrainData source = playable.terrainData;
            int sourceRes = source.alphamapResolution;
            int layers = data.terrainLayers.Length;
            float[,,] src = source.GetAlphamaps(0, 0, sourceRes, sourceRes);
            int res = data.alphamapResolution;
            var dst = new float[res, res, layers];
            Vector3 pPos = playable.transform.position;
            Vector3 pSize = source.size;
            for (int z = 0; z < res; z++)
            {
                float wz = outerPos.z + (z + 0.5f) / res * OuterSize;
                float v = Mirror((wz - pPos.z) / pSize.z);
                for (int x = 0; x < res; x++)
                {
                    float wx = outerPos.x + (x + 0.5f) / res * OuterSize;
                    float u = Mirror((wx - pPos.x) / pSize.x);
                    float fx = u * (sourceRes - 1);
                    float fz = v * (sourceRes - 1);
                    int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, sourceRes - 1);
                    int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, sourceRes - 1);
                    int x1 = Mathf.Min(x0 + 1, sourceRes - 1);
                    int z1 = Mathf.Min(z0 + 1, sourceRes - 1);
                    float tx = fx - x0;
                    float tz = fz - z0;
                    float sum = 0f;
                    for (int l = 0; l < layers; l++)
                    {
                        float a = Mathf.Lerp(
                            Mathf.Lerp(src[z0, x0, l], src[z0, x1, l], tx),
                            Mathf.Lerp(src[z1, x0, l], src[z1, x1, l], tx), tz);
                        dst[z, x, l] = a;
                        sum += a;
                    }
                    if (sum > 1e-5f)
                        for (int l = 0; l < layers; l++) dst[z, x, l] /= sum;
                    else
                        dst[z, x, 0] = 1f;
                }
            }
            return dst;
        }

        private static float Mirror(float value)
        {
            float t = Mathf.Repeat(value, 2f);
            return t > 1f ? 2f - t : t;
        }

        private static float SampleGrid(float[,] grid, float minX, float minZ, float stepX, float stepZ, int n, float wx, float wz)
        {
            float gx = Mathf.Clamp((wx - minX) / stepX, 0f, n - 1f);
            float gz = Mathf.Clamp((wz - minZ) / stepZ, 0f, n - 1f);
            int x0 = Mathf.FloorToInt(gx);
            int z0 = Mathf.FloorToInt(gz);
            int x1 = Mathf.Min(x0 + 1, n - 1);
            int z1 = Mathf.Min(z0 + 1, n - 1);
            float tx = gx - x0;
            float tz = gz - z0;
            return Mathf.Lerp(
                Mathf.Lerp(grid[z0, x0], grid[z0, x1], tx),
                Mathf.Lerp(grid[z1, x0], grid[z1, x1], tx), tz);
        }

        private static int CountHoles(bool[,] holes)
        {
            int count = 0;
            foreach (bool value in holes) if (!value) count++;
            return count;
        }
    }
}

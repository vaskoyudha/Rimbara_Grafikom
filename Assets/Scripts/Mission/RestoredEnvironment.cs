using Rimbara.World;
using UnityEngine;

namespace Rimbara.Mission
{
    public sealed class RestoredEnvironment : MonoBehaviour
    {
        [SerializeField] private RestoredChapter chapter;
        [SerializeField] private GameObject restoredVisuals;
        [SerializeField] private Renderer[] charredRenderers;
        [SerializeField] private GameObject[] youngTrees;
        [SerializeField] private Terrain terrain;
        [SerializeField] private TerrainLayer restoredLayer;
        [SerializeField] private TerrainData restoredTerrain;
        [SerializeField] private Terrain outerTerrain;
        [SerializeField] private TerrainData restoredOuterTerrain;
        [SerializeField] private Renderer river;
        [SerializeField] private Material riverMaterial;
        [SerializeField] private Renderer outerGround;
        [SerializeField] private Material restoredOuterGround;
        [SerializeField] private Material sky;
        [SerializeField] private Light sun;
        [SerializeField] private ParticleSystem smoke;
        [Header("Data-driven phase (optional during migration)")]
        [SerializeField] private PhaseController phaseController;
        [SerializeField] private PhaseDefinition phase;
        private TerrainData originalTerrain;
        private TerrainData runtimeTerrain;
        private TerrainData originalOuterTerrain;
        private TerrainData runtimeOuterTerrain;
        private Material originalSky;
        private Material originalOuterGround;
        private Material runtimeOuterGround;
        private bool outerGroundApplied;
        public bool Applied { get; private set; }
        public bool Previewing { get; private set; }
        private bool previewSaved;
        private Material previewSky;
        private bool previewFog;
        private FogMode previewFogMode;
        private float previewFogDensity;
        private Color previewFogColor;
        private Color previewAmbientSky;
        private Color previewAmbientEquator;
        private float previewSunIntensity;
        private Color previewSunColor;
        private bool previewSmokeWasPlaying;
        private bool[] previewCharredEnabled;
        private bool[] previewYoungTreeActive;
        private bool previewRestoredVisualsActive;
        private readonly System.Collections.Generic.List<GameObject> previewBeacons = new System.Collections.Generic.List<GameObject>();
        private Material previewRiverMaterial;
        private Material previewOuterGroundMaterial;
        private TerrainData previewTerrainData;
        private TerrainData previewOuterTerrainData;
        private void Awake()
        {
            if (chapter == null || restoredVisuals == null || charredRenderers == null || youngTrees == null || terrain == null
                || restoredLayer == null || river == null || riverMaterial == null || sky == null || sun == null || smoke == null)
                throw new System.InvalidOperationException("Restored environment requires its complete authored visual and terrain references.");
        }
        public void Configure(RestoredChapter owner, GameObject visuals, Renderer[] charred, GameObject[] saplings, Terrain ground,
            TerrainLayer greenSoil, Renderer water, Material cleanWater, Material cleanSky, Light light, ParticleSystem particles,
            Renderer outerGroundRenderer = null, Material outerGroundMaterial = null)
        { chapter = owner; restoredVisuals = visuals; charredRenderers = charred; youngTrees = saplings; terrain = ground; restoredLayer = greenSoil; river = water; riverMaterial = cleanWater; sky = cleanSky; sun = light; smoke = particles; outerGround = outerGroundRenderer; restoredOuterGround = outerGroundMaterial; }
        public void Apply()
        {
            if (Applied || chapter.Progress.Stage != RestoredStage.TimeTransition) return;
            ApplyInternal();
        }

        /// <summary>Applies the lush restored environment immediately when loading a saved post-transition run.</summary>
        public void ApplyFromSave()
        {
            if (Applied || chapter == null || chapter.Progress.Stage < RestoredStage.TimeTransition) return;
            ApplyInternal();
        }

        /// <summary>Shows the lush restored state without committing it, for the menu backdrop.</summary>
        public void PreviewApply()
        {
            if (Previewing || Applied) return;
            Previewing = true;
            SavePreviewState();
            ApplyVisuals();
        }

        /// <summary>Undoes <see cref="PreviewApply"/> and returns the world to its charred state.</summary>
        public void PreviewRestore()
        {
            if (!Previewing) return;
            Previewing = false;
            RestorePreviewState();
        }

        private void ApplyInternal()
        {
            Applied = true;
            if (phaseController != null && phase != null) phaseController.Apply(phase);
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            EnsureCharredResolved();
            if (outerGround == null)
            {
                GameObject skirt = GameObject.Find("Outer Horizon Ground Skirt");
                if (skirt != null) outerGround = skirt.GetComponent<Renderer>();
            }
            originalSky = RenderSettings.skybox; RenderSettings.skybox = sky;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0015f; RenderSettings.fogColor = new Color(0.66f, 0.78f, 0.72f);
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.67f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.5f, 0.3f);
            sun.intensity = 1.65f; sun.color = new Color(1f, 0.96f, 0.83f);
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (Renderer r in charredRenderers) if (r != null) r.enabled = false;
            foreach (GameObject tree in youngTrees) if (tree != null) tree.SetActive(false);
            restoredVisuals.SetActive(true);
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name.StartsWith("Beacon - ") || t.name.StartsWith("Recovery beacon - ")) t.gameObject.SetActive(false);
            river.sharedMaterial = riverMaterial;
            river.SetPropertyBlock(null);
            originalTerrain = terrain.terrainData;
            TerrainLayer[] layers = originalTerrain.terrainLayers;
            int resolution;
            float[,,] map;
            TerrainLayer[] restoredLayers;
            if (restoredTerrain != null)
            {
                runtimeTerrain = restoredTerrain;
                restoredLayers = restoredTerrain.terrainLayers;
                resolution = restoredTerrain.alphamapResolution;
                map = restoredTerrain.GetAlphamaps(0, 0, resolution, resolution);
            }
            else
            {
                runtimeTerrain = Instantiate(originalTerrain);
                runtimeTerrain.terrainLayers = new[] { layers[0], layers[1], restoredLayer };
                resolution = runtimeTerrain.alphamapResolution;
                map = BuildRestoredAlphamap(resolution, terrain.transform.position, runtimeTerrain.size);
                runtimeTerrain.SetAlphamaps(0, 0, map);
                restoredLayers = runtimeTerrain.terrainLayers;
            }
            terrain.terrainData = runtimeTerrain;
            terrain.GetComponent<TerrainCollider>().terrainData = runtimeTerrain;
            ApplyOuterTerrain(restoredLayers);
            if (outerGround != null)
            {
                if (!outerGroundApplied) { originalOuterGround = outerGround.sharedMaterial; outerGroundApplied = true; }
                Material built = OuterGroundBlendMaterial.Build(terrain, restoredLayers, map, resolution, originalOuterGround, restoredOuterGround);
                if (built != null && built != restoredOuterGround)
                {
                    if (runtimeOuterGround != null && runtimeOuterGround != built) OuterGroundBlendMaterial.Release(runtimeOuterGround);
                    runtimeOuterGround = built;
                    outerGround.sharedMaterial = built;
                }
                else if (restoredOuterGround != null)
                {
                    runtimeOuterGround = null;
                    outerGround.sharedMaterial = restoredOuterGround;
                }
            }
        }
        private static readonly string[] CharredPrefixes =
        {
            "Scorched standing tree ", "Burned standing tree ", "Damaged forest edge ",
            "Burnt branches ", "Distant horizon tree ", "Dead tree ", "Focal snag",
            "Secondary snag", "Surviving scorched trunk", "Leaning snag", "Fire-damaged tree"
        };

        // Authored references can be orphaned when the disaster map is rebuilt;
        // recover them by name so the restored phase never leaves bare trunks.
        // The authored array is merged (not replaced) so newly named charred groups
        // (outer field dead trees, snags) are covered without re-authoring the scene.
        // A final material pass catches charred debris whose object names are not
        // prefixed (fallen timber, brush, debris cut-outs, leftover test trees);
        // recovery-zone habitat shelters keep their charred branches as deadwood.
        private void EnsureCharredResolved()
        {
            var found = new System.Collections.Generic.List<Renderer>();
            if (charredRenderers != null)
                foreach (Renderer r in charredRenderers)
                    if (r != null && !found.Contains(r)) found.Add(r);

            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name.StartsWith("Fallen charred tree ")) continue;
                bool match = false;
                foreach (string prefix in CharredPrefixes)
                    if (t.name.StartsWith(prefix)) { match = true; break; }
                if (!match) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
                    if (!found.Contains(r)) found.Add(r);
            }

            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null || found.Contains(r) || IsUnderRecoveryZone(r.transform)) continue;
                bool charred = false;
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.name.StartsWith("Charred")) { charred = true; break; }
                if (!charred) continue;

                // Hide the authored object, not just the mesh: fallen logs and
                // debris carry marker/beacon children that must clear as well.
                Transform root = r.transform;
                for (Transform p = root.parent; p != null; p = p.parent)
                {
                    if (p.GetComponent<LODGroup>() == null) continue;
                    root = p.parent != null ? p.parent : p;
                    break;
                }
                foreach (Renderer rr in root.GetComponentsInChildren<Renderer>(true))
                    if (!found.Contains(rr)) found.Add(rr);
            }

            // Objective rings/halos/badges are separate from the beacons that own
            // them; hide every marker outside the restored zone so the cleared
            // world does not keep floating interaction rings.
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null || found.Contains(r) || IsUnderRestoredZone(r.transform)) continue;
                bool marker = false;
                foreach (Material m in r.sharedMaterials)
                    if (m != null && (m.name.StartsWith("Marker ") || m.name == "Amber marker")) { marker = true; break; }
                if (!marker) continue;

                Transform root = r.transform;
                for (Transform p = r.transform; p != null; p = p.parent)
                    if (p.name.StartsWith("Marker")) root = p;
                foreach (Renderer rr in root.GetComponentsInChildren<Renderer>(true))
                    if (!found.Contains(rr)) found.Add(rr);
            }
            charredRenderers = found.ToArray();
        }

        private static bool IsUnderRecoveryZone(Transform transform)
        {
            for (Transform current = transform; current != null; current = current.parent)
                if (current.name.StartsWith("Alur Cerita - Zona Pemulihan")) return true;
            return false;
        }

        private static bool IsUnderRestoredZone(Transform transform)
        {
            for (Transform current = transform; current != null; current = current.parent)
                if (current.name.StartsWith("Alur Cerita - Zona Restorasi")) return true;
            return false;
        }

        private void SavePreviewState()
        {
            EnsureCharredResolved();
            previewSky = RenderSettings.skybox;
            previewFog = RenderSettings.fog;
            previewFogMode = RenderSettings.fogMode;
            previewFogDensity = RenderSettings.fogDensity;
            previewFogColor = RenderSettings.fogColor;
            previewAmbientSky = RenderSettings.ambientSkyColor;
            previewAmbientEquator = RenderSettings.ambientEquatorColor;
            previewSunIntensity = sun.intensity;
            previewSunColor = sun.color;
            previewSmokeWasPlaying = smoke.isPlaying;
            previewCharredEnabled = new bool[charredRenderers.Length];
            for (int i = 0; i < charredRenderers.Length; i++)
                previewCharredEnabled[i] = charredRenderers[i] != null && charredRenderers[i].enabled;
            previewYoungTreeActive = new bool[youngTrees.Length];
            for (int i = 0; i < youngTrees.Length; i++)
                previewYoungTreeActive[i] = youngTrees[i] != null && youngTrees[i].activeSelf;
            previewRestoredVisualsActive = restoredVisuals.activeSelf;
            previewBeacons.Clear();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name.StartsWith("Beacon - ") || t.name.StartsWith("Recovery beacon - ")) previewBeacons.Add(t.gameObject);
            if (outerGround == null)
            {
                GameObject skirt = GameObject.Find("Outer Horizon Ground Skirt");
                if (skirt != null) outerGround = skirt.GetComponent<Renderer>();
            }
            previewRiverMaterial = river.sharedMaterial;
            previewOuterGroundMaterial = outerGround != null ? outerGround.sharedMaterial : null;
            previewTerrainData = terrain.terrainData;
            ResolveOuterTerrain();
            previewOuterTerrainData = outerTerrain != null ? outerTerrain.terrainData : null;
            previewSaved = true;
        }

        private void RestorePreviewState()
        {
            if (!previewSaved) return;
            previewSaved = false;
            RenderSettings.skybox = previewSky;
            RenderSettings.fog = previewFog;
            RenderSettings.fogMode = previewFogMode;
            RenderSettings.fogDensity = previewFogDensity;
            RenderSettings.fogColor = previewFogColor;
            RenderSettings.ambientSkyColor = previewAmbientSky;
            RenderSettings.ambientEquatorColor = previewAmbientEquator;
            sun.intensity = previewSunIntensity;
            sun.color = previewSunColor;
            if (previewSmokeWasPlaying) smoke.Play();
            else smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            for (int i = 0; i < charredRenderers.Length; i++)
                if (charredRenderers[i] != null) charredRenderers[i].enabled = previewCharredEnabled[i];
            for (int i = 0; i < youngTrees.Length; i++)
                if (youngTrees[i] != null) youngTrees[i].SetActive(previewYoungTreeActive[i]);
            restoredVisuals.SetActive(previewRestoredVisualsActive);
            foreach (GameObject beacon in previewBeacons) if (beacon != null) beacon.SetActive(true);
            previewBeacons.Clear();
            river.sharedMaterial = previewRiverMaterial;
            river.SetPropertyBlock(null);
            if (outerGround != null && previewOuterGroundMaterial != null) outerGround.sharedMaterial = previewOuterGroundMaterial;
            if (runtimeOuterGround != null) { OuterGroundBlendMaterial.Release(runtimeOuterGround); runtimeOuterGround = null; }
            if (previewTerrainData != null)
            {
                if (OwnsRuntimeTerrain) DestroyTerrainData(runtimeTerrain);
                runtimeTerrain = null;
                terrain.terrainData = previewTerrainData;
                terrain.GetComponent<TerrainCollider>().terrainData = previewTerrainData;
            }
            TerrainData restoreOuter = previewOuterTerrainData != null ? previewOuterTerrainData : originalOuterTerrain;
            if (outerTerrain != null && restoreOuter != null)
            {
                if (runtimeOuterTerrain != null) { DestroyTerrainData(runtimeOuterTerrain); runtimeOuterTerrain = null; }
                outerTerrain.terrainData = restoreOuter;
                TerrainCollider outerCollider = outerTerrain.GetComponent<TerrainCollider>();
                if (outerCollider != null) outerCollider.terrainData = restoreOuter;
            }
            previewOuterTerrainData = null;
        }

        private void ApplyOuterTerrain(TerrainLayer[] greenLayers)
        {
            ResolveOuterTerrain();
            if (outerTerrain == null) return;
            if (originalOuterTerrain == null) originalOuterTerrain = outerTerrain.terrainData;
            if (originalOuterTerrain == null || greenLayers == null || greenLayers.Length == 0) return;

            TerrainData data;
            if (restoredOuterTerrain != null)
            {
                data = restoredOuterTerrain;
            }
            else
            {
                if (runtimeOuterTerrain == null)
                {
                    runtimeOuterTerrain = Instantiate(originalOuterTerrain);
                    runtimeOuterTerrain.name = originalOuterTerrain.name + " (Restored Runtime)";
                    runtimeOuterTerrain.terrainLayers = greenLayers;
                    int resolution = Mathf.Max(2, runtimeOuterTerrain.alphamapResolution);
                    int green = greenLayers.Length - 1;
                    var greenMap = new float[resolution, resolution, greenLayers.Length];
                    for (int z = 0; z < resolution; z++)
                        for (int x = 0; x < resolution; x++)
                            greenMap[z, x, green] = 1f;
                    runtimeOuterTerrain.SetAlphamaps(0, 0, greenMap);
                }
                data = runtimeOuterTerrain;
            }
            outerTerrain.terrainData = data;
            TerrainCollider collider = outerTerrain.GetComponent<TerrainCollider>();
            if (collider != null) collider.terrainData = data;
        }

        private void ResolveOuterTerrain()
        {
            if (outerTerrain != null) return;
            GameObject outer = GameObject.Find("Outer Horizon Ground Terrain");
            if (outer != null) outerTerrain = outer.GetComponent<Terrain>();
        }

        private bool OwnsRuntimeTerrain => runtimeTerrain != null && runtimeTerrain != restoredTerrain;

        public static float[,,] BuildRestoredAlphamap(int resolution, Vector3 terrainPosition, Vector3 terrainSize)
        {
            if (resolution < 2)
                throw new System.ArgumentOutOfRangeException(nameof(resolution), "Alphamap resolution must be at least 2.");

            var map = new float[resolution, resolution, 3];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float wx = terrainPosition.x + x * terrainSize.x / (resolution - 1);
                    float wz = terrainPosition.z + z * terrainSize.z / (resolution - 1);
                    float path = Mathf.Abs(wx) < 2.8f && wz < 18f ? 0.75f : 0.12f;
                    map[z, x, 0] = path;
                    map[z, x, 1] = 0f;
                    map[z, x, 2] = 1f - path;
                }
            }
            return map;
        }

        private static void DestroyTerrainData(TerrainData data)
        {
            if (data == null) return;
            if (Application.isPlaying) Destroy(data);
            else DestroyImmediate(data);
        }

        private void OnDestroy()
        {
            if (Previewing) { PreviewRestore(); return; }
            if (!Applied) return;
            if (terrain != null && originalTerrain != null)
            { terrain.terrainData = originalTerrain; terrain.GetComponent<TerrainCollider>().terrainData = originalTerrain; }
            if (RenderSettings.skybox == sky) RenderSettings.skybox = originalSky;
            if (outerGroundApplied && outerGround != null) outerGround.sharedMaterial = originalOuterGround;
            if (runtimeOuterGround != null) { OuterGroundBlendMaterial.Release(runtimeOuterGround); runtimeOuterGround = null; }
            if (outerTerrain != null && originalOuterTerrain != null)
            {
                outerTerrain.terrainData = originalOuterTerrain;
                TerrainCollider outerCollider = outerTerrain.GetComponent<TerrainCollider>();
                if (outerCollider != null) outerCollider.terrainData = originalOuterTerrain;
            }
            if (runtimeOuterTerrain != null) { DestroyTerrainData(runtimeOuterTerrain); runtimeOuterTerrain = null; }
            if (OwnsRuntimeTerrain) DestroyTerrainData(runtimeTerrain);
            if (phaseController != null && phaseController.Applied) phaseController.Revert();
        }
    }
}

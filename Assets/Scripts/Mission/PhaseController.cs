using System.Collections.Generic;
using UnityEngine;

namespace Rimbara.Mission
{
    // Applies and reverts a phase definition. Progress code decides when; this decides what.
    public sealed class PhaseController : MonoBehaviour
    {
        private PhaseDefinition current;
        private GameObject[] enabledRoots = new GameObject[0];
        private bool[] previousEnableActive = new bool[0];
        private GameObject[] disabledRoots = new GameObject[0];
        private bool[] previousDisableActive = new bool[0];
        private readonly List<GameObject> hiddenByPrefix = new List<GameObject>();
        private Material previousSkybox;
        private bool previousFog;
        private Color previousFogColor;
        private FogMode previousFogMode;
        private float previousFogDensity;
        private Color previousAmbientSky;
        private Color previousAmbientEquator;
        private Light sun;
        private float previousSunIntensity;
        private Color previousSunColor;
        private ParticleSystem smoke;
        private bool previousSmokePlaying;
        private Renderer[] swapRenderers = new Renderer[0];
        private Material[] previousSwapMaterials = new Material[0];

        public bool Applied => current != null;

        public void Apply(PhaseDefinition definition)
        {
            if (definition == null || Applied) return;
            if (!definition.Validate(out string error))
            {
                Debug.LogError($"Phase definition rejected: {error}", definition);
                return;
            }

            current = definition;
            Dictionary<string, Transform> index = BuildIndex();
            ResolveRoots(definition, index);
            CaptureAndApplyAtmosphere(definition);
            CaptureAndApplySun(definition, index);
            CaptureAndApplySmoke(definition, index);
            CaptureAndApplySwaps(definition, index);
            HidePrefixedObjects(definition.hideNamePrefixes);
        }

        public void Revert()
        {
            if (!Applied) return;
            PhaseDefinition definition = current;
            current = null;

            for (int i = 0; i < enabledRoots.Length && i < previousEnableActive.Length; i++)
                if (enabledRoots[i] != null) enabledRoots[i].SetActive(previousEnableActive[i]);
            for (int i = 0; i < disabledRoots.Length && i < previousDisableActive.Length; i++)
                if (disabledRoots[i] != null) disabledRoots[i].SetActive(previousDisableActive[i]);

            RestoreAtmosphere();
            if (sun != null) { sun.intensity = previousSunIntensity; sun.color = previousSunColor; }
            if (smoke != null && previousSmokePlaying) smoke.Play();
            for (int i = 0; i < swapRenderers.Length && i < previousSwapMaterials.Length; i++)
                if (swapRenderers[i] != null) swapRenderers[i].sharedMaterial = previousSwapMaterials[i];

            RestorePrefixedObjects();
            ResetResolved();
        }

        private void ResolveRoots(PhaseDefinition definition, Dictionary<string, Transform> index)
        {
            enabledRoots = Resolve(definition.enableRoots, index);
            previousEnableActive = new bool[enabledRoots.Length];
            for (int i = 0; i < enabledRoots.Length; i++)
            {
                previousEnableActive[i] = enabledRoots[i].activeSelf;
                enabledRoots[i].SetActive(true);
            }

            disabledRoots = Resolve(definition.disableRoots, index);
            previousDisableActive = new bool[disabledRoots.Length];
            for (int i = 0; i < disabledRoots.Length; i++)
            {
                previousDisableActive[i] = disabledRoots[i].activeSelf;
                disabledRoots[i].SetActive(false);
            }
        }

        private static GameObject[] Resolve(string[] names, Dictionary<string, Transform> index)
        {
            if (names == null || names.Length == 0) return new GameObject[0];
            var result = new List<GameObject>(names.Length);
            foreach (string name in names)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                if (index.TryGetValue(name, out Transform transform)) result.Add(transform.gameObject);
            }
            return result.ToArray();
        }

        private void CaptureAndApplyAtmosphere(PhaseDefinition definition)
        {
            previousSkybox = RenderSettings.skybox;
            if (definition.skybox != null) RenderSettings.skybox = definition.skybox;

            previousFog = RenderSettings.fog;
            previousFogColor = RenderSettings.fogColor;
            previousFogMode = RenderSettings.fogMode;
            previousFogDensity = RenderSettings.fogDensity;
            if (definition.applyFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogColor = definition.fogColor;
                RenderSettings.fogMode = definition.fogMode;
                RenderSettings.fogDensity = definition.fogDensity;
            }

            previousAmbientSky = RenderSettings.ambientSkyColor;
            previousAmbientEquator = RenderSettings.ambientEquatorColor;
            if (definition.applyAmbient)
            {
                RenderSettings.ambientSkyColor = definition.ambientSky;
                RenderSettings.ambientEquatorColor = definition.ambientEquator;
            }
        }

        private void RestoreAtmosphere()
        {
            RenderSettings.skybox = previousSkybox;
            RenderSettings.fog = previousFog;
            RenderSettings.fogColor = previousFogColor;
            RenderSettings.fogMode = previousFogMode;
            RenderSettings.fogDensity = previousFogDensity;
            RenderSettings.ambientSkyColor = previousAmbientSky;
            RenderSettings.ambientEquatorColor = previousAmbientEquator;
        }

        private void CaptureAndApplySun(PhaseDefinition definition, Dictionary<string, Transform> index)
        {
            sun = ResolveComponent<Light>(definition.sunName, index);
            if (sun == null) return;
            previousSunIntensity = sun.intensity;
            previousSunColor = sun.color;
            sun.intensity = definition.sunIntensity;
            sun.color = definition.sunColor;
        }

        private void CaptureAndApplySmoke(PhaseDefinition definition, Dictionary<string, Transform> index)
        {
            smoke = ResolveComponent<ParticleSystem>(definition.smokeName, index);
            if (smoke == null) return;
            previousSmokePlaying = smoke.isPlaying;
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void CaptureAndApplySwaps(PhaseDefinition definition, Dictionary<string, Transform> index)
        {
            RendererMaterialSwap[] swaps = definition.rendererSwaps;
            if (swaps == null || swaps.Length == 0) return;
            var renderers = new List<Renderer>(swaps.Length);
            var materials = new List<Material>(swaps.Length);
            foreach (RendererMaterialSwap swap in swaps)
            {
                Renderer renderer = ResolveComponent<Renderer>(swap.rendererName, index);
                if (renderer == null) continue;
                renderers.Add(renderer);
                materials.Add(renderer.sharedMaterial);
                renderer.sharedMaterial = swap.material;
            }
            swapRenderers = renderers.ToArray();
            previousSwapMaterials = materials.ToArray();
        }

        private static T ResolveComponent<T>(string name, Dictionary<string, Transform> index) where T : Component
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            return index.TryGetValue(name, out Transform transform) ? transform.GetComponent<T>() : null;
        }

        private void HidePrefixedObjects(string[] prefixes)
        {
            hiddenByPrefix.Clear();
            if (prefixes == null || prefixes.Length == 0) return;

            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform candidate in all)
            {
                if (candidate == null || !candidate.gameObject.activeSelf) continue;
                foreach (string prefix in prefixes)
                {
                    if (string.IsNullOrEmpty(prefix)) continue;
                    if (!candidate.name.StartsWith(prefix)) continue;
                    hiddenByPrefix.Add(candidate.gameObject);
                    candidate.gameObject.SetActive(false);
                    break;
                }
            }
        }

        private void RestorePrefixedObjects()
        {
            foreach (GameObject hidden in hiddenByPrefix)
                if (hidden != null) hidden.SetActive(true);
            hiddenByPrefix.Clear();
        }

        private static Dictionary<string, Transform> BuildIndex()
        {
            var index = new Dictionary<string, Transform>();
            foreach (Transform transform in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (transform == null) continue;
                if (!index.ContainsKey(transform.name)) index.Add(transform.name, transform);
            }
            return index;
        }

        private void ResetResolved()
        {
            enabledRoots = new GameObject[0];
            previousEnableActive = new bool[0];
            disabledRoots = new GameObject[0];
            previousDisableActive = new bool[0];
            sun = null;
            smoke = null;
            swapRenderers = new Renderer[0];
            previousSwapMaterials = new Material[0];
        }

        private void OnDestroy()
        {
            if (Applied) Revert();
        }
    }
}

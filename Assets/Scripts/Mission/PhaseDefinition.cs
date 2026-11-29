using System;
using UnityEngine;

namespace Rimbara.Mission
{
    [Serializable]
    public struct RendererMaterialSwap
    {
        [Tooltip("Name of a scene object whose Renderer receives the material.")]
        public string rendererName;
        public Material material;
    }

    // Scene objects are addressed by name: an asset cannot serialize scene references.
    [CreateAssetMenu(menuName = "RIMBARA/Phase Definition", fileName = "PhaseDefinition")]
    public sealed class PhaseDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string phaseName = "New Phase";

        [Header("Roots (scene object names)")]
        public string[] enableRoots = Array.Empty<string>();
        public string[] disableRoots = Array.Empty<string>();
        public string[] hideNamePrefixes = Array.Empty<string>();

        [Header("Atmosphere")]
        public Material skybox;
        public bool applyFog = true;
        public Color fogColor = new Color(0.6f, 0.69f, 0.61f);
        public FogMode fogMode = FogMode.ExponentialSquared;
        public float fogDensity = 0.0015f;
        public bool applyAmbient = true;
        public Color ambientSky = new Color(0.54f, 0.67f, 0.62f);
        public Color ambientEquator = new Color(0.42f, 0.5f, 0.3f);

        [Header("Sun (scene object name)")]
        public string sunName;
        public float sunIntensity = 1.65f;
        public Color sunColor = new Color(1f, 0.96f, 0.83f);

        [Header("Particles (scene object name)")]
        public string smokeName;

        [Header("Renderer swaps")]
        public RendererMaterialSwap[] rendererSwaps = Array.Empty<RendererMaterialSwap>();

        public bool Validate(out string error)
        {
            if (string.IsNullOrWhiteSpace(phaseName))
            {
                error = "phaseName is required.";
                return false;
            }

            if (!ValidateNames(enableRoots, "enableRoots", out error)) return false;
            if (!ValidateNames(disableRoots, "disableRoots", out error)) return false;

            if (rendererSwaps != null)
            {
                for (int i = 0; i < rendererSwaps.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(rendererSwaps[i].rendererName) || rendererSwaps[i].material == null)
                    {
                        error = $"rendererSwaps[{i}] needs both a rendererName and a material.";
                        return false;
                    }
                }
            }

            error = string.Empty;
            return true;
        }

        private static bool ValidateNames(string[] names, string label, out string error)
        {
            if (names != null)
            {
                for (int i = 0; i < names.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(names[i]))
                    {
                        error = $"{label}[{i}] is empty.";
                        return false;
                    }
                }
            }
            error = string.Empty;
            return true;
        }
    }
}

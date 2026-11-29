using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.World
{
    public sealed class RecoveryRiver : MonoBehaviour
    {
        [SerializeField] private RecoveryChapter chapter;
        [SerializeField] private Renderer surface;
        [SerializeField] private GameObject recoveredBanks;
        [SerializeField] private AudioSource flow;
        private MaterialPropertyBlock properties;
        private GameObject exposedBanks;
        public float CleanupFraction => chapter.Progress == null ? 0f : (float)chapter.Progress.Waste / chapter.Progress.WasteGoal;
        public bool BanksRecovered => recoveredBanks.activeSelf;
        public bool FlowAudible => flow != null && flow.isPlaying && flow.volume > 0f;
        public void Configure(RecoveryChapter owner, Renderer water, GameObject vegetation, AudioSource sound)
        { chapter = owner; surface = water; recoveredBanks = vegetation; flow = sound; }
        private void Awake()
        {
            if (chapter == null || surface == null || recoveredBanks == null || flow == null || flow.clip == null)
                throw new System.InvalidOperationException("River needs its chapter, water surface, recovered banks and flow audio.");
            properties = new MaterialPropertyBlock();
            // Authored inactive so the disaster phase never shows a river; the
            // dry channel appears with the water when recovery actually begins.
            Transform banks = transform.Find("Exposed river banks");
            exposedBanks = banks != null ? banks.gameObject : null;
        }
        private void LateUpdate()
        {
            bool restored = IsRestoredVisible();
            bool visible = chapter.Active || restored;
            if (surface != null) surface.gameObject.SetActive(visible);
            if (exposedBanks != null) exposedBanks.SetActive(visible);
            if (flow != null)
            {
                if (!flow.isPlaying) flow.Play();
                flow.volume = !visible ? 0f : chapter.Active ? 0.22f : 0.08f;
                // Keep ambience subject to the same master volume as all game audio.
                flow.ignoreListenerPause = false;
            }
            if (!visible)
            {
                recoveredBanks.SetActive(false);
                return;
            }
            if (restored) return;
            surface.GetPropertyBlock(properties);
            properties.SetFloat("_Recovery", CleanupFraction);
            surface.SetPropertyBlock(properties);
            recoveredBanks.SetActive(chapter.Progress.WaterClean);
        }

        private bool IsRestoredVisible()
        {
            if (chapter.Restored == null) return false;
            if (chapter.Restored.WorldApplied) return true;
            RestoredEnvironment environment = chapter.Restored.Director != null
                ? chapter.Restored.Director.GetComponent<RestoredEnvironment>()
                : null;
            return environment != null && environment.Previewing;
        }
    }
}

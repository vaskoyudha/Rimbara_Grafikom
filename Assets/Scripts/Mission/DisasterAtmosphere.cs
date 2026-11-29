using UnityEngine;

namespace Rimbara.Mission
{
    // A stylized chapter cue, not weather or a physical smoke simulation.
    public sealed class DisasterAtmosphere : MonoBehaviour
    {
        public const float GameplayFogStart = 6f;
        public const float GameplayFogEnd = 50f;
        public const float GameplayContainedFogStart = 10f;
        public const float GameplayContainedFogEnd = 70f;
        public const float DisasterFogDensity = 0.018f;
        public const float ContainedFogDensity = 0.012f;
        private static readonly Color DisasterFogColor = new Color(0.29f, 0.27f, 0.23f);
        private static readonly Color ContainedFogColor = new Color(0.48f, 0.52f, 0.46f);

        [SerializeField] private DisasterChapter chapter;
        [SerializeField] private Light sun;
        [SerializeField] private ParticleSystem overheadSmoke;
        [SerializeField] private Material gameplaySky;
        public void ConfigureSmoke(ParticleSystem smoke) { overheadSmoke = smoke; }
        public ParticleSystem OverheadSmoke => overheadSmoke;
        private Color originalAmbient;
        private Color originalSunColor;
        private float originalSunIntensity;
        private bool originalFog;
        private FogMode originalFogMode;
        private Color originalFogColor;
        private float originalFogDensity;
        private Material originalSky;
        private bool skySwapped;
        private bool inGame;

        public void Configure(DisasterChapter owner, Light directionalLight) { chapter = owner; sun = directionalLight; }

        /// <summary>
        /// Switches between the front-end baseline (exponential, captured by the
        /// menu phase morph) and the near-field Linear haze used in gameplay,
        /// where the third-person camera sits only a few metres from the ground.
        /// </summary>
        public void ApplyGameplayFog(bool gameplay)
        {
            inGame = gameplay;
            // Recovery and the restored world own their own fog while they run;
            // do not stomp them when a gameplay mode change (pause, inventory,
            // victory) re-applies the disaster profile.
            if (gameplay && WorldOwnsFog()) return;
            ApplySky(gameplay);
            Refresh();
        }

        // Unity's distance fog never reaches the skybox, so gameplay swaps in an
        // authored haze dome that reads as the same smoke; the front-end keeps
        // the curated procedural backdrop.
        private void ApplySky(bool gameplay)
        {
            if (gameplay)
            {
                if (gameplaySky == null) gameplaySky = Resources.Load<Material>("DisasterHazeSky");
                if (!skySwapped && gameplaySky != null && RenderSettings.skybox != gameplaySky)
                {
                    originalSky = RenderSettings.skybox;
                    RenderSettings.skybox = gameplaySky;
                    skySwapped = true;
                }
            }
            else if (skySwapped)
            {
                if (RenderSettings.skybox == gameplaySky) RenderSettings.skybox = originalSky;
                skySwapped = false;
            }
        }

        private bool WorldOwnsFog()
        {
            if (chapter == null) return false;
            RecoveryChapter recovery = chapter.Recovery;
            if (recovery == null) return false;
            if (recovery.Active) return true;
            RestoredChapter restored = recovery.Restored;
            return restored != null && (restored.Active || restored.WorldApplied);
        }

        public static void ApplyFogProfile(bool gameplay, bool contained)
        {
            RenderSettings.fog = true;
            RenderSettings.fogDensity = contained ? ContainedFogDensity : DisasterFogDensity;
            if (gameplay)
            {
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = contained ? GameplayContainedFogStart : GameplayFogStart;
                RenderSettings.fogEndDistance = contained ? GameplayContainedFogEnd : GameplayFogEnd;
            }
            else
            {
                RenderSettings.fogMode = FogMode.ExponentialSquared;
            }
            RenderSettings.fogColor = contained ? ContainedFogColor : DisasterFogColor;
        }

        private void Awake()
        {
            if (gameplaySky == null) gameplaySky = Resources.Load<Material>("DisasterHazeSky");
            originalAmbient = RenderSettings.ambientLight;
            originalFog = RenderSettings.fog;
            originalFogMode = RenderSettings.fogMode;
            originalFogColor = RenderSettings.fogColor;
            originalFogDensity = RenderSettings.fogDensity;
            if (sun != null) { originalSunColor = sun.color; originalSunIntensity = sun.intensity; }
            // Apply before any Start so the front-end menu captures the disaster
            // fog as its baseline instead of the scene's distant Linear haze.
            Refresh();
        }

        private void Start()
        {
            chapter.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            bool contained = chapter.Progress.Stage >= DisasterStage.CleanTheWasteland;
            ApplyFogProfile(inGame, contained);
            RenderSettings.ambientLight = originalAmbient * (contained ? 0.85f : 0.65f);
            if (overheadSmoke != null)
            {
                var emission = overheadSmoke.emission;
                emission.rateOverTime = contained ? 0.4f : 2f;
            }
            if (sun != null)
            {
                sun.intensity = originalSunIntensity * (contained ? 0.85f : 0.6f);
                sun.color = contained ? originalSunColor : new Color(0.85f, 0.70f, 0.53f);
            }
        }

        private void OnDestroy()
        {
            if (chapter != null) chapter.Changed -= Refresh;
            if (skySwapped && RenderSettings.skybox == gameplaySky) RenderSettings.skybox = originalSky;
            RenderSettings.ambientLight = originalAmbient;
            RenderSettings.fog = originalFog;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogDensity = originalFogDensity;
            if (sun != null) { sun.color = originalSunColor; sun.intensity = originalSunIntensity; }
        }
    }
}

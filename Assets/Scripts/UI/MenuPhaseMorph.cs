using Rimbara.Interaction;
using Rimbara.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    /// <summary>
    /// Drives the front-end backdrop through the game's three environment phases
    /// (disaster, recovery, restored) in step with <see cref="MenuBackdropDirector"/>,
    /// crossfading through a black overlay so each world state is swapped out of sight.
    /// </summary>
    [DefaultExecutionOrder(151)]
    public sealed class MenuPhaseMorph : MonoBehaviour
    {
        [SerializeField] private GameFlow flow;
        [SerializeField] private MenuBackdropDirector tour;
        [SerializeField] private Image fadeImage;
        [SerializeField] private float fadeSeconds = 1.1f;

        private bool active;
        private int phase;
        private bool saved;
        private RestoredEnvironment restored;
        private RecoveryEnvironment recovery;
        private DisasterAtmosphere disaster;
        private Light sun;
        private ParticleSystem smoke;
        private FirePoint[] fires;
        private bool recoveryWasEnabled;

        private Color ambientLight;
        private bool fog;
        private FogMode fogMode;
        private Color fogColor;
        private float fogDensity;
        private Color sunColor;
        private float sunIntensity;
        private Material sky;
        private float smokeRate;
        private bool smokeWasPlaying;

        public bool IsActive => active;
        public int Phase => phase;

        public void Configure(GameFlow gameFlow, MenuBackdropDirector backdropTour, Image fade)
        {
            flow = gameFlow;
            tour = backdropTour;
            fadeImage = fade;
        }

        private void Awake()
        {
            if (flow != null) flow.ModeChanged += Apply;
        }

        private void Start()
        {
            if (flow != null) Apply(flow.Mode);
        }

        private void OnDestroy()
        {
            if (flow != null) flow.ModeChanged -= Apply;
            Deactivate();
        }

        private void Apply(ScreenMode mode)
        {
            if (tour == null || fadeImage == null) return;
            if (mode == ScreenMode.Menu)
            {
                if (!active) Activate();
            }
            else if (active)
            {
                Deactivate();
            }
        }

        private void Activate()
        {
            ResolveReferences();
            // Always capture the authored exponential disaster baseline, even if
            // the menu is entered straight from a Linear-fog gameplay session.
            if (disaster != null) disaster.ApplyGameplayFog(false);
            active = true;
            SaveBaseline();
            if (recovery != null)
            {
                recoveryWasEnabled = recovery.enabled;
                recovery.enabled = false;
            }
            phase = 0;
            ApplyPhase(0);
            SetFade(1f);
        }

        private void Deactivate()
        {
            if (!active) return;
            active = false;
            RestoreBaseline();
            if (restored != null) restored.PreviewRestore();
            if (recovery != null) recovery.enabled = recoveryWasEnabled;
            SetFade(0f);
        }

        private void ResolveReferences()
        {
            if (restored == null) restored = FindFirstObjectByType<RestoredEnvironment>(FindObjectsInactive.Include);
            if (recovery == null) recovery = FindFirstObjectByType<RecoveryEnvironment>(FindObjectsInactive.Include);
            if (disaster == null) disaster = FindFirstObjectByType<DisasterAtmosphere>(FindObjectsInactive.Include);
            if (sun == null)
            {
                Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (Light light in lights)
                    if (light.type == LightType.Directional) { sun = light; break; }
            }
            if (smoke == null && disaster != null) smoke = disaster.OverheadSmoke;
            if (fires == null) fires = FindObjectsByType<FirePoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void Update()
        {
            if (!active) return;
            float alpha = FadeAlpha(tour.Clock);
            int target = PhaseAt(tour.Clock);
            if (target != phase && alpha > 0.5f) ApplyPhase(target);
            SetFade(alpha);
        }

        private float FadeAlpha(float seconds)
        {
            float segment = tour.SegmentSeconds;
            if (segment <= 0f) return 0f;
            float fade = Mathf.Clamp(fadeSeconds, 0.0001f, segment * 0.5f);
            float local = Mathf.Repeat(seconds, segment);
            if (local < fade) return 1f - local / fade;
            float until = segment - local;
            if (until < fade) return 1f - until / fade;
            return 0f;
        }

        private int PhaseAt(float seconds)
        {
            float segment = tour.SegmentSeconds;
            if (segment <= 0f) return 0;
            float local = Mathf.Repeat(seconds, tour.LoopSeconds);
            return Mathf.Clamp(Mathf.FloorToInt(local / segment), 0, Mathf.Max(0, tour.PoseCount - 1));
        }

        private void ApplyPhase(int next)
        {
            phase = next;
            RestoreBaseline();
            if (next == 1) ApplyRecovery();
            else if (next == 2 && restored != null) restored.PreviewApply();
            if (next >= 1) SuppressFires(true);
        }

        private void SaveBaseline()
        {
            ambientLight = RenderSettings.ambientLight;
            fog = RenderSettings.fog;
            fogMode = RenderSettings.fogMode;
            fogColor = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            sky = RenderSettings.skybox;
            if (sun != null) { sunIntensity = sun.intensity; sunColor = sun.color; }
            if (smoke != null)
            {
                smokeRate = smoke.emission.rateOverTime.constant;
                smokeWasPlaying = smoke.isPlaying;
            }
            saved = true;
        }

        private void RestoreBaseline()
        {
            if (!saved) return;
            if (restored != null) restored.PreviewRestore();
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.fog = fog;
            RenderSettings.fogMode = fogMode;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.skybox = sky;
            if (sun != null) { sun.intensity = sunIntensity; sun.color = sunColor; }
            if (smoke != null)
            {
                var emission = smoke.emission;
                emission.rateOverTime = smokeRate;
                if (smokeWasPlaying) smoke.Play();
            }
            if (fires != null)
                foreach (FirePoint fire in fires)
                    if (fire != null && fire.gameObject.activeInHierarchy) fire.SetPreviewSuppressed(false);
        }

        private void ApplyRecovery()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.48f, 0.52f, 0.46f);
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.ambientLight = ambientLight * 1.31f;
            if (sun != null) { sun.intensity = sunIntensity * 1.42f; sun.color = sunColor; }
            if (smoke != null)
            {
                var emission = smoke.emission;
                emission.rateOverTime = 0.4f;
            }
        }

        private void SuppressFires(bool suppressed)
        {
            if (fires == null) return;
            foreach (FirePoint fire in fires)
                if (fire != null && fire.gameObject.activeInHierarchy) fire.SetPreviewSuppressed(suppressed);
        }

        private void SetFade(float alpha)
        {
            if (fadeImage == null) return;
            fadeImage.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        }
    }
}

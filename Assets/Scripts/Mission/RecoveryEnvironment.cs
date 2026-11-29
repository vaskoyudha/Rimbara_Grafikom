using UnityEngine;

namespace Rimbara.Mission
{
    // Modest local recovery, not instant mature forest growth.
    public sealed class RecoveryEnvironment : MonoBehaviour
    {
        [SerializeField] private RecoveryChapter chapter;
        [SerializeField] private Renderer water;
        [SerializeField] private Material affectedWater;
        [SerializeField] private Material cleanerWater;
        [SerializeField] private GameObject wildlifeSigns;
        [SerializeField] private ParticleSystem smoke;
        [SerializeField] private Light sun;
        private Material recoverySky;
        private Material initialSky;
        private float appliedFraction = float.NaN;
        private bool waterApplied;
        private bool waterCleanApplied;
        private bool wildlifeApplied;
        private bool wildlifeValueApplied;
        public const float FogDensityStart = 0.006f;
        public const float FogDensityEnd = 0.0035f;
        public const float SunIntensityStart = 0.95f;
        public const float SunIntensityEnd = 1.2f;
        private const float SmokeRate = 0.15f;

        public readonly struct AtmosphereSample
        {
            public readonly Color FogColor;
            public readonly FogMode FogMode;
            public readonly float FogDensity;
            public readonly float SunIntensity;
            public readonly Color SunColor;

            public AtmosphereSample(Color fogColor, FogMode fogMode, float fogDensity, float sunIntensity, Color sunColor)
            {
                FogColor = fogColor;
                FogMode = fogMode;
                FogDensity = fogDensity;
                SunIntensity = sunIntensity;
                SunColor = sunColor;
            }
        }

        public static AtmosphereSample EvaluateAtmosphere(float fraction)
        {
            float clamped = Mathf.Clamp01(fraction);
            return new AtmosphereSample(
                new Color(0.51f, 0.56f, 0.48f),
                FogMode.ExponentialSquared,
                Mathf.Lerp(FogDensityStart, FogDensityEnd, clamped),
                Mathf.Lerp(SunIntensityStart, SunIntensityEnd, clamped),
                new Color(0.88f, 0.85f, 0.7f));
        }

        public bool RecoverySkyActive => recoverySky != null && RenderSettings.skybox == recoverySky;
        public bool WildlifeReturned => chapter.Progress != null && chapter.Progress.WaterClean && chapter.Progress.Habitats == chapter.Progress.HabitatGoal;
        public void ConfigureWater(Renderer renderer, Material affected, Material cleaner)
        { water = renderer; affectedWater = affected; cleanerWater = cleaner; }
        public void Configure(RecoveryChapter owner, Renderer pool, Material before, Material after, GameObject wildlife, ParticleSystem overhead, Light light)
        { chapter = owner; water = pool; affectedWater = before; cleanerWater = after; wildlifeSigns = wildlife; smoke = overhead; sun = light; }
        private void LateUpdate()
        {
            if (chapter.Restored != null && chapter.Restored.WorldApplied) return;

            bool wildlife = WildlifeReturned;
            if (!wildlifeApplied || wildlife != wildlifeValueApplied)
            {
                wildlifeSigns.SetActive(wildlife);
                wildlifeApplied = true;
                wildlifeValueApplied = wildlife;
            }

            bool clean = chapter.Progress.WaterClean;
            if (!waterApplied || clean != waterCleanApplied)
            {
                water.sharedMaterial = clean ? cleanerWater : affectedWater;
                waterApplied = true;
                waterCleanApplied = clean;
            }

            if (!chapter.Active) return;

            // Atmosphere is a pure function of progress, so it only needs to be
            // written when progress changes. Writing RenderSettings every frame
            // needlessly dirties the render state.
            float fraction = chapter.Progress.Fraction;
            if (Mathf.Approximately(fraction, appliedFraction)) return;
            appliedFraction = fraction;

            if (recoverySky == null && RenderSettings.skybox != null)
            {
                initialSky = RenderSettings.skybox;
                recoverySky = new Material(initialSky);
                recoverySky.SetColor("_SkyTint", new Color(0.43f, 0.48f, 0.48f));
                recoverySky.SetFloat("_AtmosphereThickness", 1.45f);
                recoverySky.SetFloat("_Exposure", 0.8f);
                RenderSettings.skybox = recoverySky;
            }

            AtmosphereSample sample = EvaluateAtmosphere(fraction);
            RenderSettings.fogColor = sample.FogColor;
            RenderSettings.fogMode = sample.FogMode;
            RenderSettings.fogDensity = sample.FogDensity;
            if (sun != null)
            {
                sun.intensity = sample.SunIntensity;
                sun.color = sample.SunColor;
            }
            if (smoke != null) { var emission = smoke.emission; emission.rateOverTime = SmokeRate; }
        }
        private void OnDestroy()
        {
            if (recoverySky == null) return;
            if (RenderSettings.skybox == recoverySky) RenderSettings.skybox = initialSky;
            Destroy(recoverySky);
        }
    }
}

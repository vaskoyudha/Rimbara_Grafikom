using Rimbara.Interaction;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Audio
{
    public sealed class GameAudio : MonoBehaviour
    {
        [SerializeField] private GameState state;
        [SerializeField] private MissionSystem missions;
        [SerializeField] private WaterSprayer sprayer;
        [SerializeField] private AudioSource wind;
        [SerializeField] private AudioSource birds;
        [SerializeField] private AudioSource water;
        [SerializeField] private AudioSource feedback;
        [SerializeField] private AudioClip collect;
        [SerializeField] private AudioClip plant;
        [SerializeField] private AudioClip extinguish;
        [SerializeField] private AudioClip complete;
        private const string AmbiencePrefKey = "Rimbara.AmbienceVolume";
        private float birdTarget;
        private float windBase = 0.25f;
        private float birdsBase = 0.04f;
        private RecoveryChapter recovery;
        private RestoredChapter restored;
        public float Volume { get; private set; } = 0.65f;
        public float AmbienceVolume { get; private set; } = 1f;
        public static float AmbienceLevel { get; private set; } = 1f;

        public void Configure(GameState gameState, MissionSystem system, WaterSprayer tool, AudioSource windSource,
            AudioSource birdSource, AudioSource waterSource, AudioSource feedbackSource,
            AudioClip collected, AudioClip planted, AudioClip outSound, AudioClip completion)
        {
            state = gameState;
            missions = system;
            sprayer = tool;
            wind = windSource;
            birds = birdSource;
            water = waterSource;
            feedback = feedbackSource;
            collect = collected;
            plant = planted;
            extinguish = outSound;
            complete = completion;
        }

        private void Awake()
        {
            Volume = PlayerPrefs.GetFloat("Rimbara.MasterVolume", 0.65f);
            AudioListener.volume = Volume;
            AmbienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AmbiencePrefKey, 1f));
            AmbienceLevel = AmbienceVolume;
            if (wind != null) windBase = wind.volume;
            if (birds != null) birdsBase = birds.volume;
            ApplyAmbience();
            state.SeedlingCollected += PlayCollect;
            state.TreePlanted += PlayPlant;
            state.FireExtinguished += PlayOut;
            state.ProgressChanged += RefreshBirds;
            missions.Completed += PlayComplete;
            recovery = missions.DisasterChapter == null ? null : missions.DisasterChapter.Recovery;
            if (recovery != null) recovery.Changed += RefreshRecoveryBirds;
            restored = recovery == null ? null : recovery.Restored;
            if (restored != null) restored.Changed += RefreshRestoredBirds;
        }

        private void Start()
        {
            wind.Play();
            birds.volume = birdsBase * AmbienceVolume;
            birds.Play();
            RefreshBirds(state.Snapshot);
        }

        private void Update()
        {
            if (sprayer.Spraying && !water.isPlaying) water.Play();
            else if (!sprayer.Spraying && water.isPlaying) water.Stop();
            birds.volume = Mathf.MoveTowards(birds.volume, birdTarget * AmbienceVolume, Time.unscaledDeltaTime * 0.05f);
        }

        public void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat("Rimbara.MasterVolume", Volume);
        }

        public void SetAmbienceVolume(float value)
        {
            AmbienceVolume = Mathf.Clamp01(value);
            AmbienceLevel = AmbienceVolume;
            PlayerPrefs.SetFloat(AmbiencePrefKey, AmbienceVolume);
            ApplyAmbience();
        }

        private void ApplyAmbience()
        {
            if (wind != null) wind.volume = windBase * AmbienceVolume;
        }

        private void RefreshBirds(ProgressSnapshot progress)
        {
            // Fire containment alone is not ecosystem recovery in the new story.
            birdTarget = missions.DisasterChapter != null ? 0.04f : Mathf.Lerp(0.04f, 0.28f, progress.Restoration);
        }
        private void PlayCollect(string id) { feedback.PlayOneShot(collect, 0.5f); }
        private void RefreshRecoveryBirds()
        {
            birdTarget = recovery.Progress.WaterClean && recovery.Progress.Habitats == recovery.Progress.HabitatGoal ? 0.18f : 0.04f;
        }
        private void PlayPlant(string id) { feedback.PlayOneShot(plant, 0.6f); }
        public void PlayDebrisClear() { if (feedback != null && collect != null) feedback.PlayOneShot(collect, 0.35f); }
        private void RefreshRestoredBirds() { if (restored.EnvironmentReady) birdTarget = 0.25f; }
        private void PlayOut(string id) { feedback.PlayOneShot(extinguish, 0.55f); }
        private void PlayComplete() { feedback.PlayOneShot(complete, 0.75f); }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.SeedlingCollected -= PlayCollect;
                state.TreePlanted -= PlayPlant;
                state.FireExtinguished -= PlayOut;
                state.ProgressChanged -= RefreshBirds;
            }
            if (missions != null) missions.Completed -= PlayComplete;
            if (recovery != null) recovery.Changed -= RefreshRecoveryBirds;
            if (restored != null) restored.Changed -= RefreshRestoredBirds;
        }
    }
}

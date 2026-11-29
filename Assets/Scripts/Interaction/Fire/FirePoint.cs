using Rimbara.Audio;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Interaction
{
    public sealed class FirePoint : MonoBehaviour
    {
        [SerializeField] private string objectId;
        [SerializeField] private int slot;
        [SerializeField] private GameState state;
        [SerializeField] private MissionSystem missions;
        [SerializeField] private ParticleSystem[] fireAndSmoke;
        [SerializeField] private Light glow;
        [SerializeField] private GameObject steamEffect;
        [SerializeField] private AudioSource crackle;
        private FireSuppression suppression;
        private bool recorded;
        private float glowBaseIntensity;
        private float crackleBase;
        private float lastAmbience = -1f;
        public int Slot => slot;
        public string ObjectId => objectId;
        public bool Extinguished => recorded;
        public float SuppressionFraction => suppression == null ? 0f : suppression.Fraction;
        public Vector3 AimPosition => transform.position + Vector3.up * 1.1f;

        public void Configure(string id, int index, GameState gameState, MissionSystem missionSystem,
            ParticleSystem[] particles, Light fireLight, GameObject steam)
        {
            objectId = id;
            slot = index;
            state = gameState;
            missions = missionSystem;
            fireAndSmoke = particles;
            glow = fireLight;
            glowBaseIntensity = glow != null ? glow.intensity : 0f;
            steamEffect = steam;
        }

        private void Start()
        {
            suppression = new FireSuppression(state.Profile.ExtinguishSeconds);
            if (slot >= state.Profile.Fires) gameObject.SetActive(false);
            if (crackle != null) crackleBase = crackle.volume;
        }

        private void Update()
        {
            if (crackle == null) return;
            float level = GameAudio.AmbienceLevel;
            if (Mathf.Approximately(level, lastAmbience)) return;
            lastAmbience = level;
            crackle.volume = crackleBase * level;
        }

        public bool ReceiveWater(float deltaTime)
        {
            if (recorded || !gameObject.activeInHierarchy || !missions.CanExtinguish) return false;
            bool newlyOut = suppression.ApplyWater(deltaTime);
            if (glow != null) glow.intensity = Mathf.Lerp(glowBaseIntensity, 0f, suppression.Fraction);
            if (!newlyOut) return false;
            // Commit the counter exactly once before removing the collision target.
            if (!state.ExtinguishFire(objectId)) return false;
            recorded = true;
            foreach (ParticleSystem particles in fireAndSmoke)
                if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (glow != null) glow.enabled = false;
            if (crackle != null) crackle.Stop();
            foreach (Collider collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            if (steamEffect != null)
            {
                steamEffect.SetActive(true);
                foreach (ParticleSystem particles in steamEffect.GetComponentsInChildren<ParticleSystem>()) particles.Play();
            }
            return true;
        }

        public void ConfigureAudio(AudioSource source) { crackle = source; }

        /// <summary>Turns the fire visuals on/off for the menu backdrop without changing progress.</summary>
        public void SetPreviewSuppressed(bool suppressed)
        {
            if (fireAndSmoke != null)
                foreach (ParticleSystem particles in fireAndSmoke)
                    if (particles != null)
                    {
                        if (suppressed) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        else if (!recorded) particles.Play();
                    }
            if (glow != null) glow.enabled = !suppressed && !recorded;
            if (crackle != null)
            {
                if (suppressed) crackle.Stop();
                else if (!recorded) crackle.Play();
            }
        }

        /// <summary>Applies extinguished visuals when loading a saved game.</summary>
        public void RestoreExtinguished()
        {
            if (recorded) return;
            recorded = true;
            if (fireAndSmoke != null)
                foreach (ParticleSystem particles in fireAndSmoke)
                    if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (glow != null) glow.enabled = false;
            if (crackle != null) crackle.Stop();
            foreach (Collider collider in GetComponentsInChildren<Collider>()) collider.enabled = false;
            if (steamEffect != null) steamEffect.SetActive(false);
        }
    }
}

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
            UpdateGlow();
            if (!newlyOut) return false;
            if (!state.ExtinguishFire(objectId)) return false;

            recorded = true;
            StopFireVisuals();
            if (glow != null) glow.enabled = false;
            if (crackle != null) crackle.Stop();
            DisableColliders();
            PlaySteam();
            return true;
        }

        public void ConfigureAudio(AudioSource source)
        {
            crackle = source;
        }

        public void SetPreviewSuppressed(bool suppressed)
        {
            if (fireAndSmoke != null)
            {
                foreach (ParticleSystem particles in fireAndSmoke)
                {
                    if (particles == null) continue;

                    if (suppressed) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    else if (!recorded) particles.Play();
                }
            }

            if (glow != null) glow.enabled = !suppressed && !recorded;

            if (crackle != null)
            {
                if (suppressed) crackle.Stop();
                else if (!recorded) crackle.Play();
            }
        }

        public void RestoreExtinguished()
        {
            if (recorded) return;

            recorded = true;
            StopFireVisuals();
            if (glow != null) glow.enabled = false;
            if (crackle != null) crackle.Stop();
            DisableColliders();
            if (steamEffect != null) steamEffect.SetActive(false);
        }

        private void UpdateGlow()
        {
            if (glow == null) return;
            glow.intensity = Mathf.Lerp(glowBaseIntensity, 0f, suppression.Fraction);
        }

        private void StopFireVisuals()
        {
            if (fireAndSmoke == null) return;

            foreach (ParticleSystem particles in fireAndSmoke)
            {
                if (particles == null) continue;
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void DisableColliders()
        {
            foreach (Collider collider in GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
            }
        }

        private void PlaySteam()
        {
            if (steamEffect == null) return;

            steamEffect.SetActive(true);
            foreach (ParticleSystem particles in steamEffect.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Play();
            }
        }
    }
}

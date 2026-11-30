using Rimbara.Audio;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Interaction
{
    public sealed class DebrisPickup : InteractableBehaviour
    {
        [SerializeField] private DisasterChapter chapter;
        [SerializeField] private GameObject burntVisual;
        [SerializeField] private GameObject preparedGround;
        [SerializeField] private GameObject clearDust;

        public bool Cleared { get; private set; }
        public override bool Available => chapter != null && chapter.Progress != null && !Cleared && gameObject.activeInHierarchy;

        public void Configure(string id, DisasterChapter owner, GameObject visual, GameObject ground,
            GameObject ring, GameObject dust = null)
        {
            SetIdentity(id, ring);
            chapter = owner;
            burntVisual = visual;
            preparedGround = ground;
            clearDust = dust;
        }

        public override string GetPrompt(VolunteerActor actor)
        {
            if (chapter == null || chapter.Progress == null) return "Jalan ini belum bisa dibersihkan.";
            if (chapter.Progress.Stage == DisasterStage.CleanTheWasteland)
                return "[E]  Bersihkan puing sisa kebakaran";
            return "Padamkan api sebelum membersihkan area ini";
        }

        public override InteractionResult Interact(VolunteerActor actor)
        {
            if (!Available || !InRange(actor)) return Failed("Dekati puing yang ditandai.");
            if (!chapter.ClearDebris(objectId)) return Failed("Padamkan api sebelum menyiapkan lahan.");

            Cleared = true;
            SetFocused(false);
            ApplyClearedVisuals(true);

            GameAudio audio = FindFirstObjectByType<GameAudio>();
            if (audio != null) audio.PlayDebrisClear();

            gameObject.SetActive(false);
            return Succeeded("Awal yang bersih. Lahan ini siap untuk pemulihan.");
        }

        public void RestoreCleared()
        {
            if (Cleared) return;

            Cleared = true;
            SetFocused(false);
            ApplyClearedVisuals(false);
            gameObject.SetActive(false);
        }

        private void ApplyClearedVisuals(bool playDust)
        {
            if (burntVisual != null) burntVisual.SetActive(false);
            if (preparedGround != null) preparedGround.SetActive(true);
            if (clearDust == null) return;

            clearDust.SetActive(playDust);
            if (!playDust) return;

            foreach (ParticleSystem particles in clearDust.GetComponentsInChildren<ParticleSystem>())
            {
                particles.Play();
            }
        }

        private static InteractionResult Failed(string message)
        {
            return new InteractionResult(false, message);
        }

        private static InteractionResult Succeeded(string message)
        {
            return new InteractionResult(true, message);
        }
    }
}

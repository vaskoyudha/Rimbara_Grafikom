using Rimbara.Mission;
using Rimbara.UI;
using UnityEngine;

namespace Rimbara.Interaction
{
    public sealed class CoordinatorDialogue : InteractableBehaviour
    {
        [SerializeField] private DisasterChapter chapter;
        [SerializeField] private DisasterHud hud;
        public override bool Available => chapter.Recovery == null || !chapter.Recovery.Active;
        private void Update()
        {
            Transform beacon = transform.Find("Beacon - MISSION COORDINATOR");
            if (beacon != null) beacon.gameObject.SetActive(Available);
        }

        public void Configure(DisasterChapter owner, DisasterHud view, GameObject ring)
        {
            SetIdentity("disaster-coordinator", ring);
            chapter = owner;
            hud = view;
        }

        public override string GetPrompt(VolunteerActor actor)
        {
            if (chapter == null || chapter.Progress == null) return "[E]  Bicara dengan koordinator misi";
            switch (chapter.Progress.Stage)
            {
                case DisasterStage.Briefing: return "[E]  Dengar pengarahan koordinator";
                case DisasterStage.RecoveryReady: return "[E]  Laporkan hasil ke koordinator";
                default: return "[E]  Mengobrol dengan koordinator";
            }
        }
        public override InteractionResult Interact(VolunteerActor actor)
        {
            if (!InRange(actor)) return new InteractionResult(false, "Dekati koordinator.");
            hud.OpenCoordinatorDialogue(transform);
            return new InteractionResult(true, "Posko Misi Darurat");
        }
    }
}

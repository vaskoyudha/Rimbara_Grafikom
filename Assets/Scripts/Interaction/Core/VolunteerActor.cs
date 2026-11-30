using System;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Interaction
{
    public sealed class VolunteerActor : MonoBehaviour
    {
        private static readonly int PickupTrigger = Animator.StringToHash("AmbilAlat");
        private static readonly int PickupState = Animator.StringToHash("Base Layer.Ambil Alat");
        private static readonly int PlantState = Animator.StringToHash("Base Layer.Tanam Bibit");
        private const string IdleStateName = "Base Layer.Idle - walk - run";

        [SerializeField] private GameState state;
        [SerializeField] private MissionSystem missions;

        private Animator animator;
        private EquipmentPickup alatYangDiraih;
        private RecoveryPlantingPoint lahanYangDitanam;
        private float requestedAt;

        public bool SedangMenanam => lahanYangDitanam != null;
        public GameState State => state;
        public MissionSystem Missions => missions;
        public event Action<InteractionResult> ActionPerformed;

        public void Configure(GameState gameState, MissionSystem missionSystem)
        {
            state = gameState;
            missions = missionSystem;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
        }

        public bool MulaiAmbilAlat(EquipmentPickup alat)
        {
            if (alat == null || alatYangDiraih != null || !CanUseAnimator()) return false;
            if (!animator.HasState(0, PickupState) || InPickupAnimation) return false;

            alatYangDiraih = alat;
            requestedAt = Time.time;
            animator.SetTrigger(PickupTrigger);
            return true;
        }

        public void GenggamAlat()
        {
            if (alatYangDiraih == null) return;

            EquipmentPickup alat = alatYangDiraih;
            alatYangDiraih = null;
            Report(alat.SelesaikanPengambilan(this));
        }

        public bool MulaiTanamBibit(RecoveryPlantingPoint lahan)
        {
            if (lahan == null || SedangMenanam || alatYangDiraih != null || !CanUseAnimator()) return false;
            if (animator.IsInTransition(0)) return false;
            if (!animator.GetCurrentAnimatorStateInfo(0).IsName(IdleStateName)) return false;
            if (!animator.HasState(0, PlantState)) return false;

            lahanYangDitanam = lahan;
            animator.SetTrigger("TanamBibit");
            return true;
        }

        public void AkhiriAnimasiTanam(bool selesai)
        {
            RecoveryPlantingPoint lahan = lahanYangDitanam;
            lahanYangDitanam = null;

            if (selesai && lahan != null) Report(lahan.SelesaikanPenanaman(this));
        }

        private void LateUpdate()
        {
            if (alatYangDiraih == null) return;
            if (state == null || !state.SessionRunning) return;
            if (Time.time - requestedAt <= 0.6f) return;
            if (CanUseAnimator() && InPickupAnimation) return;

            alatYangDiraih = null;
        }

        private void OnDisable()
        {
            alatYangDiraih = null;
            lahanYangDitanam = null;
        }

        public void Report(InteractionResult result)
        {
            ActionPerformed?.Invoke(result);
        }

        private bool CanUseAnimator()
        {
            return animator != null && animator.isActiveAndEnabled;
        }

        private bool InPickupAnimation
        {
            get
            {
                if (animator.GetCurrentAnimatorStateInfo(0).fullPathHash == PickupState) return true;
                return animator.IsInTransition(0)
                    && animator.GetNextAnimatorStateInfo(0).fullPathHash == PickupState;
            }
        }
    }
}

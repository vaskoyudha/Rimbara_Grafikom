using System;
using Rimbara.Interaction;
using Rimbara.Inventory;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Player
{
    [DefaultExecutionOrder(-50)]
    public sealed class VolunteerLoadout : MonoBehaviour
    {
        [SerializeField] private VolunteerInput input;
        [SerializeField] private VolunteerActor actor;
        [SerializeField] private bool autoSelectOnUnlock = true;

        public QuickSlotBar Bar { get; } = new QuickSlotBar();
        public HeldItem ActiveItem => Bar.ActiveItem;
        public event Action Changed;

        private bool? lastEquipment;
        private bool? lastSeedling;

        private void Awake()
        {
            if (input == null) input = GetComponent<VolunteerInput>();
            if (actor == null) actor = GetComponent<VolunteerActor>();
            Bar.Changed += OnBarChanged;
        }

        private void OnDestroy()
        {
            Bar.Changed -= OnBarChanged;
        }

        private void Update()
        {
            if (input != null)
            {
                if (input.Slot1Pressed) Bar.Select(0);
                if (input.Slot2Pressed) Bar.Select(1);
                if (input.Slot3Pressed) Bar.Select(2);
                float cycle = input.CycleDelta;
                if (Mathf.Abs(cycle) > 0.1f) Bar.Cycle(cycle > 0f ? 1 : -1);
            }
            SyncEquipment();
            SyncSeedling();
        }

        public void SyncEquipment()
        {
            bool has = actor != null && actor.Missions != null
                && actor.Missions.DisasterChapter != null
                && actor.Missions.DisasterChapter.Progress != null
                && actor.Missions.DisasterChapter.Progress.HasEquipment;
            if (lastEquipment == has) return;
            lastEquipment = has;
            if (has)
            {
                Bar.SetUnlocked(HeldItem.Extinguisher, true);
                if (autoSelectOnUnlock) Bar.Select(HeldItem.Extinguisher);
            }
            else
            {
                Bar.SetUnlocked(HeldItem.Extinguisher, false);
            }
        }

        public void SyncSeedling()
        {
            bool carrying = IsCarryingSeedling();
            if (lastSeedling == carrying) return;
            lastSeedling = carrying;
            Bar.SetUnlocked(HeldItem.Seedling, carrying);
        }

        private bool IsCarryingSeedling()
        {
            if (actor == null || actor.Missions == null) return false;
            DisasterChapter disaster = actor.Missions.DisasterChapter;
            if (disaster == null) return actor.State != null && actor.State.Snapshot.CarriedSeedlings > 0;
            RecoveryChapter recovery = disaster.Recovery;
            if (recovery == null) return false;
            if (recovery.Progress != null && recovery.Progress.Carried > 0) return true;
            RestoredChapter restored = recovery.Restored;
            return restored != null && restored.Progress != null && restored.Progress.HasSeedling;
        }

        private void OnBarChanged() => Changed?.Invoke();
    }
}

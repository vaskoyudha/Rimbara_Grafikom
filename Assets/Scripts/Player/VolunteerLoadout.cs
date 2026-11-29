using System;
using Rimbara.Interaction;
using Rimbara.Inventory;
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

        private void OnBarChanged() => Changed?.Invoke();
    }
}

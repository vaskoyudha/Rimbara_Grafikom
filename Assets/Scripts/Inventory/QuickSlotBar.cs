using System;
using System.Collections.Generic;

namespace Rimbara.Inventory
{
    public sealed class QuickSlotBar
    {
        public static readonly IReadOnlyList<QuickSlotDefinition> Catalog = new[]
        {
            new QuickSlotDefinition(HeldItem.Hand, "Quick slot 0 label", "Icon_Hand", true),
            new QuickSlotDefinition(HeldItem.Extinguisher, "Quick slot 1 label", "Icon_Water", false),
            new QuickSlotDefinition(HeldItem.Seedling, "Quick slot 2 label", "Icon_Seedling", false)
        };

        private readonly bool[] unlocked = new bool[Catalog.Count];

        public int Count => Catalog.Count;
        public int ActiveIndex { get; private set; }
        public QuickSlotDefinition Active => Catalog[ActiveIndex];
        public HeldItem ActiveItem => Active.Item;
        public event Action Changed;

        public QuickSlotBar()
        {
            ResetState();
        }

        public static int IndexOf(HeldItem item)
        {
            for (int i = 0; i < Catalog.Count; i++)
                if (Catalog[i].Item == item) return i;
            return -1;
        }

        public bool IsUnlocked(int index) =>
            index >= 0 && index < Count && unlocked[index];

        public bool IsUnlocked(HeldItem item) => IsUnlocked(IndexOf(item));

        public bool Select(int index)
        {
            if (index < 0 || index >= Count || !unlocked[index] || index == ActiveIndex) return false;
            ActiveIndex = index;
            Changed?.Invoke();
            return true;
        }

        public bool Select(HeldItem item) => Select(IndexOf(item));

        public bool Cycle(int direction)
        {
            if (direction == 0) return false;
            int step = direction > 0 ? 1 : -1;
            for (int i = 1; i <= Count; i++)
            {
                int candidate = ((ActiveIndex + step * i) % Count + Count) % Count;
                if (unlocked[candidate]) return Select(candidate);
            }
            return false;
        }

        public bool SetUnlocked(HeldItem item, bool value)
        {
            int index = IndexOf(item);
            if (index < 0 || unlocked[index] == value) return false;
            unlocked[index] = value;
            if (!value && ActiveIndex == index) ActiveIndex = 0;
            Changed?.Invoke();
            return true;
        }

        public void Reset()
        {
            ResetState();
            Changed?.Invoke();
        }

        private void ResetState()
        {
            for (int i = 0; i < Catalog.Count; i++) unlocked[i] = Catalog[i].StartsUnlocked;
            ActiveIndex = 0;
        }
    }
}

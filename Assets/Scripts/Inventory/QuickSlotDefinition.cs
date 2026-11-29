namespace Rimbara.Inventory
{
    public readonly struct QuickSlotDefinition
    {
        public readonly HeldItem Item;
        public readonly string LabelKey;
        public readonly string IconKey;
        public readonly bool StartsUnlocked;

        public QuickSlotDefinition(HeldItem item, string labelKey, string iconKey, bool startsUnlocked)
        {
            Item = item;
            LabelKey = labelKey;
            IconKey = iconKey;
            StartsUnlocked = startsUnlocked;
        }
    }
}

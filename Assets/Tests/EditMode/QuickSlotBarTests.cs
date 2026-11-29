using NUnit.Framework;
using Rimbara.Inventory;

namespace Rimbara.Tests
{
    public sealed class QuickSlotBarTests
    {
        [Test]
        public void DefaultsToHandWithOnlyHandUnlocked()
        {
            var bar = new QuickSlotBar();
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
            Assert.That(bar.IsUnlocked(HeldItem.Hand), Is.True);
            Assert.That(bar.IsUnlocked(HeldItem.Extinguisher), Is.False);
            Assert.That(bar.IsUnlocked(HeldItem.Seedling), Is.False);
        }

        [Test]
        public void LockedSlotRejectsSelection()
        {
            var bar = new QuickSlotBar();
            Assert.That(bar.Select(HeldItem.Extinguisher), Is.False);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
        }

        [Test]
        public void UnlockingAllowsSelectionAndCycleWraps()
        {
            var bar = new QuickSlotBar();
            Assert.That(bar.SetUnlocked(HeldItem.Extinguisher, true), Is.True);
            Assert.That(bar.Select(HeldItem.Extinguisher), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Extinguisher));
            Assert.That(bar.Cycle(1), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
            Assert.That(bar.Cycle(-1), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Extinguisher));
        }

        [Test]
        public void LockingActiveSlotFallsBackToHand()
        {
            var bar = new QuickSlotBar();
            bar.SetUnlocked(HeldItem.Extinguisher, true);
            bar.Select(HeldItem.Extinguisher);
            Assert.That(bar.SetUnlocked(HeldItem.Extinguisher, false), Is.True);
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
        }

        [Test]
        public void ChangedFiresOnlyOnRealChanges()
        {
            var bar = new QuickSlotBar();
            int count = 0;
            bar.Changed += () => count++;
            bar.Select(HeldItem.Hand);
            bar.Select(HeldItem.Extinguisher);
            bar.SetUnlocked(HeldItem.Extinguisher, true);
            bar.Select(HeldItem.Extinguisher);
            bar.Cycle(1);
            Assert.That(count, Is.EqualTo(3));
        }

        [Test]
        public void ResetRestoresDefaults()
        {
            var bar = new QuickSlotBar();
            bar.SetUnlocked(HeldItem.Extinguisher, true);
            bar.Select(HeldItem.Extinguisher);
            bar.Reset();
            Assert.That(bar.ActiveItem, Is.EqualTo(HeldItem.Hand));
            Assert.That(bar.IsUnlocked(HeldItem.Extinguisher), Is.False);
        }
    }
}

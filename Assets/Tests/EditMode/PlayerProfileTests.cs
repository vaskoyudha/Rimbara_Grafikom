using NUnit.Framework;
using Rimbara.Player;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class PlayerProfileTests
    {
        [TearDown]
        public void TearDown()
        {
            PlayerProfile.Clear();
        }

        [Test]
        public void SanitizeTrimsAndClampsToLimit()
        {
            Assert.That(PlayerProfile.Sanitize("  Arunika  "), Is.EqualTo("Arunika"));

            string longName = new string('A', PlayerProfile.MaxNameLength + 8);
            Assert.That(PlayerProfile.Sanitize(longName).Length, Is.EqualTo(PlayerProfile.MaxNameLength));

            Assert.That(PlayerProfile.Sanitize("   "), Is.Empty);
            Assert.That(PlayerProfile.Sanitize(null), Is.Empty);
        }

        [Test]
        public void TrySaveRejectsBlankAndKeepsExistingName()
        {
            Assert.That(PlayerProfile.TrySave("Vasco"), Is.True);
            Assert.That(PlayerProfile.TrySave("   "), Is.False);
            Assert.That(PlayerProfile.Name, Is.EqualTo("Vasco"));
        }

        [Test]
        public void TrySavePersistsName()
        {
            Assert.That(PlayerProfile.HasName, Is.False);
            Assert.That(PlayerProfile.Name, Is.EqualTo(PlayerProfile.DefaultName));

            Assert.That(PlayerProfile.TrySave("  Relawan Api  "), Is.True);

            Assert.That(PlayerProfile.HasName, Is.True);
            Assert.That(PlayerProfile.Name, Is.EqualTo("Relawan Api"));
            Assert.That(PlayerPrefs.GetString(PlayerProfile.NamePrefKey), Is.EqualTo("Relawan Api"));
        }

        [Test]
        public void ClearForgetsName()
        {
            PlayerProfile.TrySave("Vasco");
            PlayerProfile.Clear();

            Assert.That(PlayerProfile.HasName, Is.False);
            Assert.That(PlayerProfile.Name, Is.EqualTo(PlayerProfile.DefaultName));
        }
    }
}

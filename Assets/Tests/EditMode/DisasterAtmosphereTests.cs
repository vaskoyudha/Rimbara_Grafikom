using NUnit.Framework;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class DisasterAtmosphereTests
    {
        private bool fog;
        private FogMode mode;
        private Color color;
        private float density;
        private float start;
        private float end;

        [SetUp]
        public void Capture()
        {
            fog = RenderSettings.fog;
            mode = RenderSettings.fogMode;
            color = RenderSettings.fogColor;
            density = RenderSettings.fogDensity;
            start = RenderSettings.fogStartDistance;
            end = RenderSettings.fogEndDistance;
        }

        [TearDown]
        public void Restore()
        {
            RenderSettings.fog = fog;
            RenderSettings.fogMode = mode;
            RenderSettings.fogColor = color;
            RenderSettings.fogDensity = density;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
        }

        [Test]
        public void GameplayUsesDenseNearFieldLinearHaze()
        {
            DisasterAtmosphere.ApplyFogProfile(gameplay: true, contained: false);

            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.fogMode, Is.EqualTo(FogMode.Linear));
            Assert.That(RenderSettings.fogStartDistance, Is.EqualTo(DisasterAtmosphere.GameplayFogStart));
            Assert.That(RenderSettings.fogEndDistance, Is.EqualTo(DisasterAtmosphere.GameplayFogEnd));
            Assert.That(DisasterAtmosphere.GameplayFogEnd, Is.LessThanOrEqualTo(60f));
        }

        [Test]
        public void FrontEndKeepsTheAuthoredExponentialBaseline()
        {
            DisasterAtmosphere.ApplyFogProfile(gameplay: false, contained: false);

            Assert.That(RenderSettings.fogMode, Is.EqualTo(FogMode.ExponentialSquared));
            Assert.That(RenderSettings.fogDensity, Is.EqualTo(DisasterAtmosphere.DisasterFogDensity));
        }

        [Test]
        public void GameplayHazeSkyMaterialIsAvailable()
        {
            Material haze = Resources.Load<Material>("DisasterHazeSky");

            Assert.That(haze, Is.Not.Null);
            Assert.That(haze.shader, Is.Not.Null);
            Assert.That(haze.shader.isSupported, Is.True);
        }
    }
}

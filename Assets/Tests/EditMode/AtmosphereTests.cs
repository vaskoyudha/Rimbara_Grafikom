using NUnit.Framework;
using Rimbara.Mission;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class RecoveryEnvironmentTests
    {
        [Test]
        public void AtmosphereClampsBelowZero()
        {
            RecoveryEnvironment.AtmosphereSample sample = RecoveryEnvironment.EvaluateAtmosphere(-1f);
            Assert.That(sample.FogDensity, Is.EqualTo(RecoveryEnvironment.FogDensityStart).Within(1e-6f));
            Assert.That(sample.SunIntensity, Is.EqualTo(RecoveryEnvironment.SunIntensityStart).Within(1e-6f));
        }

        [Test]
        public void AtmosphereClampsAboveOne()
        {
            RecoveryEnvironment.AtmosphereSample sample = RecoveryEnvironment.EvaluateAtmosphere(2f);
            Assert.That(sample.FogDensity, Is.EqualTo(RecoveryEnvironment.FogDensityEnd).Within(1e-6f));
            Assert.That(sample.SunIntensity, Is.EqualTo(RecoveryEnvironment.SunIntensityEnd).Within(1e-6f));
        }

        [Test]
        public void AtmosphereInterpolatesMidpoint()
        {
            RecoveryEnvironment.AtmosphereSample sample = RecoveryEnvironment.EvaluateAtmosphere(0.5f);
            Assert.That(sample.FogDensity, Is.EqualTo(0.00475f).Within(1e-6f));
            Assert.That(sample.SunIntensity, Is.EqualTo(1.075f).Within(1e-6f));
            Assert.That(sample.FogMode, Is.EqualTo(FogMode.ExponentialSquared));
        }
    }

    public sealed class RestoredEnvironmentTests
    {
        private static readonly Vector3 Position = Vector3.zero;
        private static readonly Vector3 Size = new Vector3(100f, 10f, 100f);

        [Test]
        public void AlphamapHasResolutionAndThreeLayers()
        {
            float[,,] map = RestoredEnvironment.BuildRestoredAlphamap(4, Position, Size);
            Assert.That(map.GetLength(0), Is.EqualTo(4));
            Assert.That(map.GetLength(1), Is.EqualTo(4));
            Assert.That(map.GetLength(2), Is.EqualTo(3));
        }

        [Test]
        public void AlphamapUsesPathNearOriginAndGrassAwayFromIt()
        {
            float[,,] map = RestoredEnvironment.BuildRestoredAlphamap(3, Position, Size);
            Assert.That(map[0, 0, 0], Is.EqualTo(0.75f));
            Assert.That(map[0, 0, 2], Is.EqualTo(0.25f));
            Assert.That(map[0, 2, 0], Is.EqualTo(0.12f));
            Assert.That(map[0, 2, 2], Is.EqualTo(0.88f));
        }

        [Test]
        public void AlphamapWeightsSumToOne()
        {
            float[,,] map = RestoredEnvironment.BuildRestoredAlphamap(5, Position, Size);
            for (int z = 0; z < 5; z++)
                for (int x = 0; x < 5; x++)
                    Assert.That(map[z, x, 0] + map[z, x, 1] + map[z, x, 2], Is.EqualTo(1f).Within(1e-5f));
        }
    }
}

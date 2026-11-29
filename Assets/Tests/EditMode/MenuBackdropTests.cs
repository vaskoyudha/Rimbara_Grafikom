using NUnit.Framework;
using Rimbara.Mission;
using Rimbara.UI;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class MenuBackdropTests
    {
        private static readonly Vector3[] Positions =
        {
            new Vector3(0f, 10f, 0f),
            new Vector3(10f, 10f, 0f),
            new Vector3(10f, 10f, 10f)
        };

        private static readonly Quaternion[] Rotations =
        {
            Quaternion.identity, Quaternion.identity, Quaternion.identity
        };

        [Test]
        public void CycleSecondsMultipliesPoseCount()
        {
            Assert.That(MenuBackdropDirector.CycleSeconds(4, 6f, 9f), Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void BackdropModesCoverFrontEndScreens()
        {
            Assert.That(MenuBackdropDirector.IsBackdropMode(ScreenMode.Menu), Is.True);
            Assert.That(MenuBackdropDirector.IsBackdropMode(ScreenMode.NameEntry), Is.True);
            Assert.That(MenuBackdropDirector.IsBackdropMode(ScreenMode.Briefing), Is.True);
            Assert.That(MenuBackdropDirector.IsBackdropMode(ScreenMode.Playing), Is.False);
            Assert.That(MenuBackdropDirector.IsBackdropMode(ScreenMode.Paused), Is.False);
            Assert.That(MenuBackdropDirector.IsBackdropMode(ScreenMode.Victory), Is.False);
        }

        [Test]
        public void SamplePoseHoldsThenTravelsToNextZone()
        {
            MenuBackdropDirector.SamplePose(Positions, Rotations, 0f, 6f, 9f, out Vector3 start, out _);
            Assert.That(start, Is.EqualTo(Positions[0]));

            MenuBackdropDirector.SamplePose(Positions, Rotations, 5.9f, 6f, 9f, out Vector3 held, out _);
            Assert.That(held, Is.EqualTo(Positions[0]));

            MenuBackdropDirector.SamplePose(Positions, Rotations, 15f, 6f, 9f, out Vector3 next, out _);
            Assert.That(next, Is.EqualTo(Positions[1]));
        }

        [Test]
        public void SamplePoseIsContinuousAcrossHoldBoundary()
        {
            MenuBackdropDirector.SamplePose(Positions, Rotations, 6f, 6f, 9f, out Vector3 endHold, out _);
            MenuBackdropDirector.SamplePose(Positions, Rotations, 6.0001f, 6f, 9f, out Vector3 startTravel, out _);
            Assert.That(Vector3.Distance(endHold, startTravel), Is.LessThan(0.01f));
        }

        [Test]
        public void SamplePoseWrapsBackToFirstZone()
        {
            MenuBackdropDirector.SamplePose(Positions, Rotations, 45f, 6f, 9f, out Vector3 wrapped, out _);
            Assert.That(wrapped, Is.EqualTo(Positions[0]));
        }

        [Test]
        public void SamplePoseHandlesSingleAndEmptyPoses()
        {
            MenuBackdropDirector.SamplePose(new[] { Positions[0] }, new[] { Quaternion.identity }, 12f, 6f, 9f,
                out Vector3 single, out _);
            Assert.That(single, Is.EqualTo(Positions[0]));

            MenuBackdropDirector.SamplePose(null, null, 12f, 6f, 9f, out Vector3 empty, out Quaternion emptyRotation);
            Assert.That(empty, Is.EqualTo(Vector3.zero));
            Assert.That(emptyRotation, Is.EqualTo(Quaternion.identity));
        }
    }
}

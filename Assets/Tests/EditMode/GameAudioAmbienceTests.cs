using NUnit.Framework;
using Rimbara.Audio;
using UnityEditor;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class GameAudioAmbienceTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null)
            {
                var audio = root.GetComponent<GameAudio>();
                if (audio != null) audio.SetAmbienceVolume(1f);
                Object.DestroyImmediate(root);
            }
            PlayerPrefs.DeleteKey("Rimbara.AmbienceVolume");
            PlayerPrefs.Save();
        }

        [Test]
        public void AmbienceVolumeScalesWindAndPersists()
        {
            root = new GameObject("Audio test");
            AudioSource wind = root.AddComponent<AudioSource>();
            wind.volume = 0.25f;
            GameAudio audio = root.AddComponent<GameAudio>();

            var so = new SerializedObject(audio);
            so.FindProperty("wind").objectReferenceValue = wind;
            so.ApplyModifiedPropertiesWithoutUndo();

            audio.SetAmbienceVolume(0.5f);

            Assert.That(audio.AmbienceVolume, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(GameAudio.AmbienceLevel, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(wind.volume, Is.EqualTo(0.125f).Within(0.0001f));
            Assert.That(PlayerPrefs.GetFloat("Rimbara.AmbienceVolume"), Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void AmbienceVolumeClampsToUnitRange()
        {
            root = new GameObject("Audio test");
            GameAudio audio = root.AddComponent<GameAudio>();

            audio.SetAmbienceVolume(2f);
            Assert.That(audio.AmbienceVolume, Is.EqualTo(1f).Within(0.0001f));

            audio.SetAmbienceVolume(-1f);
            Assert.That(audio.AmbienceVolume, Is.EqualTo(0f).Within(0.0001f));
        }
    }
}

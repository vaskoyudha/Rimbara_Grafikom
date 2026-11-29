using NUnit.Framework;
using Rimbara.Mission;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rimbara.Tests
{
    public sealed class PhaseDefinitionTests
    {
        [Test]
        public void RejectsMissingName()
        {
            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = string.Empty;
            Assert.That(definition.Validate(out string error), Is.False);
            StringAssert.Contains("phaseName", error);
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void AcceptsCompleteDefinition()
        {
            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = "Restored";
            Assert.That(definition.Validate(out string error), Is.True, error);
            Object.DestroyImmediate(definition);
        }

        [Test]
        public void RejectsIncompleteRendererSwap()
        {
            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = "Recovery";
            definition.rendererSwaps = new[] { new RendererMaterialSwap() };
            Assert.That(definition.Validate(out string error), Is.False);
            StringAssert.Contains("rendererSwaps[0]", error);
            Object.DestroyImmediate(definition);
        }
    }

    public sealed class PhaseControllerTests
    {
        private static Material MakeMaterial(string name)
        {
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            return new Material(shader) { name = name };
        }

        [Test]
        public void ApplyTogglesRootsAndIsIdempotent()
        {
            var controller = new GameObject("phase-test-controller").AddComponent<PhaseController>();
            var root = new GameObject("phase-test-restored-root");
            root.SetActive(false);
            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = "Restored";
            definition.enableRoots = new[] { root.name };

            controller.Apply(definition);
            Assert.That(controller.Applied, Is.True);
            Assert.That(root.activeSelf, Is.True);

            controller.Apply(definition);
            Assert.That(root.activeSelf, Is.True);

            controller.Revert();
            Assert.That(controller.Applied, Is.False);
            Assert.That(root.activeSelf, Is.False);

            Object.DestroyImmediate(definition);
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(controller.gameObject);
        }

        [Test]
        public void RevertRestoresSunAndRendererMaterial()
        {
            var controller = new GameObject("phase-test-controller").AddComponent<PhaseController>();
            var sunObject = new GameObject("phase-test-sun");
            Light sun = sunObject.AddComponent<Light>();
            sun.intensity = 0.5f;
            sun.color = Color.red;

            var rendererObject = new GameObject("phase-test-river");
            MeshRenderer renderer = rendererObject.AddComponent<MeshRenderer>();
            Material before = MakeMaterial("phase-test-before");
            Material after = MakeMaterial("phase-test-after");
            renderer.sharedMaterial = before;

            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = "Recovery";
            definition.sunName = sunObject.name;
            definition.sunIntensity = 2f;
            definition.sunColor = Color.blue;
            definition.rendererSwaps = new[]
            {
                new RendererMaterialSwap { rendererName = rendererObject.name, material = after }
            };

            controller.Apply(definition);
            Assert.That(sun.intensity, Is.EqualTo(2f));
            Assert.That(sun.color, Is.EqualTo(Color.blue));
            Assert.That(renderer.sharedMaterial, Is.SameAs(after));

            controller.Revert();
            Assert.That(sun.intensity, Is.EqualTo(0.5f));
            Assert.That(sun.color, Is.EqualTo(Color.red));
            Assert.That(renderer.sharedMaterial, Is.SameAs(before));

            Object.DestroyImmediate(before);
            Object.DestroyImmediate(after);
            Object.DestroyImmediate(definition);
            Object.DestroyImmediate(sunObject);
            Object.DestroyImmediate(rendererObject);
            Object.DestroyImmediate(controller.gameObject);
        }

        [Test]
        public void RevertRestoresPrefixedObjects()
        {
            var controller = new GameObject("phase-test-controller").AddComponent<PhaseController>();
            var beacon = new GameObject("Beacon - PhaseTest");

            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = "Restored";
            definition.hideNamePrefixes = new[] { "Beacon - " };

            controller.Apply(definition);
            Assert.That(beacon.activeSelf, Is.False);

            controller.Revert();
            Assert.That(beacon.activeSelf, Is.True);

            Object.DestroyImmediate(definition);
            Object.DestroyImmediate(beacon);
            Object.DestroyImmediate(controller.gameObject);
        }

        [Test]
        public void ApplyRejectsInvalidDefinition()
        {
            var controller = new GameObject("phase-test-controller").AddComponent<PhaseController>();
            var definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            definition.phaseName = string.Empty;

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("phaseName"));
            controller.Apply(definition);
            Assert.That(controller.Applied, Is.False);

            Object.DestroyImmediate(definition);
            Object.DestroyImmediate(controller.gameObject);
        }
    }

    public sealed class GameEventChannelTests
    {
        [Test]
        public void RaiseInvokesSubscribedListenerOnlyWhileSubscribed()
        {
            var channel = ScriptableObject.CreateInstance<GameEventChannel>();
            var go = new GameObject("listener");
            var listener = go.AddComponent<GameEventListener>();
            listener.channel = channel;
            int calls = 0;
            listener.response.AddListener(() => calls++);

            listener.Subscribe();
            channel.Raise();
            Assert.That(calls, Is.EqualTo(1));

            listener.Unsubscribe();
            channel.Raise();
            Assert.That(calls, Is.EqualTo(1));

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(channel);
        }

        [Test]
        public void SubscribeIsIdempotent()
        {
            var channel = ScriptableObject.CreateInstance<GameEventChannel>();
            var go = new GameObject("listener");
            var listener = go.AddComponent<GameEventListener>();
            listener.channel = channel;
            int calls = 0;
            listener.response.AddListener(() => calls++);

            listener.Subscribe();
            listener.Subscribe();
            channel.Raise();
            Assert.That(calls, Is.EqualTo(1));

            listener.Unsubscribe();
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(channel);
        }
    }

    public sealed class PhaseVolumeControllerTests
    {
        [Test]
        public void ActiveRecoveryDominatesDisaster()
        {
            PhaseVolumeController.WeightsFor(DisasterStage.RecoveryReady, RecoveryStage.Planting, RestoredStage.Dormant,
                out float disaster, out float recovery, out float restored);
            Assert.That(disaster, Is.EqualTo(0f));
            Assert.That(recovery, Is.EqualTo(1f));
            Assert.That(restored, Is.EqualTo(0f));
        }

        [Test]
        public void ActiveRestoredTakesPrecedence()
        {
            PhaseVolumeController.WeightsFor(DisasterStage.RecoveryReady, RecoveryStage.Complete, RestoredStage.TimeTransition,
                out float disaster, out float recovery, out float restored);
            Assert.That(disaster, Is.EqualTo(0f));
            Assert.That(recovery, Is.EqualTo(0f));
            Assert.That(restored, Is.EqualTo(1f));
        }
    }
}

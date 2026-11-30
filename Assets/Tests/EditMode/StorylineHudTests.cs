using NUnit.Framework;
using Rimbara.Mission;
using Rimbara.UI;

namespace Rimbara.Tests
{
    public sealed class StorylineHudTests
    {
        [Test]
        public void WelcomePhasesMapTheWholeSequence()
        {
            Assert.That(WelcomeSequence.PhaseForTime(0f, out float p0), Is.EqualTo(WelcomeSequence.Phase.Scrim));
            Assert.That(p0, Is.EqualTo(0f).Within(0.001f));

            Assert.That(WelcomeSequence.PhaseForTime(WelcomeSequence.ScrimSeconds, out _), Is.EqualTo(WelcomeSequence.Phase.Greeting));
            Assert.That(WelcomeSequence.PhaseForTime(WelcomeSequence.ScrimSeconds + WelcomeSequence.GreetingSeconds, out _),
                Is.EqualTo(WelcomeSequence.Phase.Logo));
            Assert.That(WelcomeSequence.PhaseForTime(WelcomeSequence.ScrimSeconds + WelcomeSequence.GreetingSeconds
                + WelcomeSequence.LogoSeconds, out _), Is.EqualTo(WelcomeSequence.Phase.Mission));
            Assert.That(WelcomeSequence.PhaseForTime(WelcomeSequence.ScrimSeconds + WelcomeSequence.GreetingSeconds
                + WelcomeSequence.LogoSeconds + WelcomeSequence.MissionSeconds, out _), Is.EqualTo(WelcomeSequence.Phase.Flight));
            Assert.That(WelcomeSequence.PhaseForTime(WelcomeSequence.TotalSeconds, out float done), Is.EqualTo(WelcomeSequence.Phase.Done));
            Assert.That(done, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ProgressPanelStaysHiddenUntilTheBriefingIsAccepted()
        {
            Assert.That(DisasterHud.ProgressVisible(DisasterStage.Briefing, false, false), Is.False);
            Assert.That(DisasterHud.ProgressVisible(DisasterStage.Equipment, false, false), Is.True);
            Assert.That(DisasterHud.ProgressVisible(DisasterStage.StopTheFlames, false, false), Is.True);
            Assert.That(DisasterHud.ProgressVisible(DisasterStage.RecoveryReady, false, false), Is.True);
            Assert.That(DisasterHud.ProgressVisible(DisasterStage.Briefing, true, false), Is.True);
            Assert.That(DisasterHud.ProgressVisible(DisasterStage.Briefing, false, true), Is.True);
            Assert.That(DisasterHud.ProgressVisible(ScreenMode.Welcome, DisasterStage.Equipment, false, false), Is.False);
            Assert.That(DisasterHud.ProgressVisible(ScreenMode.Welcome, DisasterStage.Briefing, true, true), Is.False);
            Assert.That(DisasterHud.ProgressVisible(ScreenMode.Playing, DisasterStage.Equipment, false, false), Is.True);
            Assert.That(DisasterHud.ProgressVisible(ScreenMode.Playing, DisasterStage.Briefing, false, false), Is.False);
        }

        [Test]
        public void ChoiceLabelsDoNotCarryNumericPrefixes()
        {
            string label = DialogueCopy.FormatChoiceLabel(new DialogueOption("Siap, saya bergerak sekarang.", string.Empty));
            Assert.That(label, Is.EqualTo("Siap, saya bergerak sekarang."));
            Assert.That(label, Does.Not.StartWith("1."));
            Assert.That(label, Does.Not.StartWith("2."));
        }

        [Test]
        public void IdleConversationsMatchPagesAndOptions()
        {
            foreach (DialogueConversation[] pool in new[]
            {
                DialogueCopy.CoordinatorIdle,
                DialogueCopy.RangerIdlePlanting,
                DialogueCopy.RangerIdleEcosystem,
                DialogueCopy.ElderIdle
            })
            {
                Assert.That(pool, Is.Not.Empty);
                foreach (DialogueConversation conversation in pool)
                {
                    Assert.That(conversation.IsValid, Is.True);
                    Assert.That(conversation.Options, Is.Not.Null);
                    Assert.That(conversation.Options.Length, Is.EqualTo(conversation.Pages.Length));
                    Assert.That(conversation.Narration, Is.Not.Empty);
                }
            }
        }

        [Test]
        public void IdleRotationNeverRepeatsImmediately()
        {
            int cursor = -1;
            DialogueConversation previous = DialogueCopy.PickConversation(DialogueCopy.CoordinatorIdle, ref cursor);
            for (int i = 0; i < 9; i++)
            {
                DialogueConversation next = DialogueCopy.PickConversation(DialogueCopy.CoordinatorIdle, ref cursor);
                Assert.That(next.Pages, Is.Not.SameAs(previous.Pages));
                previous = next;
            }
        }
    }
}

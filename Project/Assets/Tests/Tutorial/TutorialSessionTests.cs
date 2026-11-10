using NUnit.Framework;
using SectorMenu.Domain;
using TextEntryModes.Domain;
using VRTutorial.Domain;

namespace VRTutorial.Tests
{
    public sealed class TutorialSessionTests
    {
        private static TutorialObservation Typed(string value) => new TutorialObservation(TutorialGoal.SymbolsTyped, "gesture", text: value);

        [Test]
        public void ManualNavigationAlwaysWorksAndResetsStepEvidence()
        {
            var session = new TutorialSession(new[]
            {
                new TutorialStep("one", "", "", goal: TutorialGoal.SymbolsTyped, requiredCount: 2),
                new TutorialStep("two", "", "")
            });
            session.Start("gesture");
            session.Observe(Typed("a"));
            session.Next();
            session.Previous();
            session.Observe(Typed("a"));
            Assert.That(session.Completed, Is.False);
            session.Observe(Typed("b"));
            Assert.That(session.Completed, Is.True);
        }

        [Test]
        public void GoingBackDoesNotImmediatelyAutoSkipAnAlreadyHeldPose()
        {
            var session = new TutorialSession(new[]
            {
                new TutorialStep("pose", "", "", goal: TutorialGoal.GesturePosition, pose: RingPosition.Up,
                    acceptSnapshot: true, autoAdvance: true, minimumSeconds: 0, successSeconds: 0),
                new TutorialStep("next", "", "")
            });
            var snapshot = new TutorialObservation(TutorialGoal.GesturePosition, "gesture", pose: RingPosition.Up, snapshot: true);
            session.Start("gesture"); session.Observe(snapshot); session.Tick(1);
            Assert.That(session.Index, Is.EqualTo(1));
            session.Previous(); session.Observe(snapshot); session.Tick(20);
            Assert.That(session.Completed, Is.True);
            Assert.That(session.Index, Is.Zero);
        }

        [Test]
        public void CurrentStateCannotFakeARequiredFreshModeChange()
        {
            var session = new TutorialSession(new[] { new TutorialStep("switch", "", "", requiredMode: "coupled", goal: TutorialGoal.ModeSelected) });
            session.Start("coupled");
            session.Observe(new TutorialObservation(TutorialGoal.ModeSelected, "coupled", snapshot: true));
            Assert.That(session.Completed, Is.False);
            session.Observe(new TutorialObservation(TutorialGoal.ModeSelected, "coupled"));
            Assert.That(session.Completed, Is.True);
        }

        [Test]
        public void WordExerciseUsesOnlyThisVisitsInputAndSupportsEditing()
        {
            var session = new TutorialSession(new[] { new TutorialStep("word", "", "", goal: TutorialGoal.TextMatches, targetText: "cat") });
            session.Start("gesture");
            session.Observe(Typed("c")); session.Observe(Typed("x"));
            session.Observe(new TutorialObservation(TutorialGoal.Backspace, "gesture"));
            session.Observe(Typed("a")); session.Observe(Typed("t"));
            Assert.That(session.Completed, Is.True);
            Assert.That(session.PracticeText, Is.EqualTo("cat"));
            session.Stop(); session.Start("gesture");
            Assert.That(session.PracticeText, Is.Empty);
            Assert.That(session.Completed, Is.False);
        }

        [Test]
        public void WrongModeAndWrongHandDoNotCompleteTheTask()
        {
            var session = new TutorialSession(new[] { new TutorialStep("ring", "", "", requiredMode: "gesture",
                goal: TutorialGoal.RingConfirmed, anyHand: false, hand: ControllerHand.Right) });
            session.Start("coupled");
            session.Observe(new TutorialObservation(TutorialGoal.RingConfirmed, "coupled"));
            Assert.That(session.Completed, Is.False);
            session.Observe(new TutorialObservation(TutorialGoal.ModeSelected, "gesture"));
            session.Observe(new TutorialObservation(TutorialGoal.RingConfirmed, "gesture", ControllerHand.Left));
            Assert.That(session.Completed, Is.False);
            session.Observe(new TutorialObservation(TutorialGoal.RingConfirmed, "gesture", ControllerHand.Right));
            Assert.That(session.Completed, Is.True);
        }

        [Test]
        public void StopDiscardsPendingAutoAdvanceAndLateEvents()
        {
            var session = new TutorialSession(new[]
            {
                new TutorialStep("type", "", "", goal: TutorialGoal.SymbolsTyped, autoAdvance: true, minimumSeconds: 0),
                new TutorialStep("next", "", "")
            });
            session.Start("gesture"); session.Observe(Typed("x")); session.Stop();
            session.Tick(20); session.Observe(Typed("y"));
            Assert.That(session.IsRunning, Is.False);
            Assert.That(session.Index, Is.Zero);
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using SectorMenu.Domain;
using TextEntryModes.Domain;
using VRTextInput.Domain;

namespace TextEntryModes.Tests
{
    public sealed class TextEntryModeTests
    {
        [TestCase(1, 0, 0, RingPosition.Center)]
        [TestCase(0, 1, 0, RingPosition.Left)]
        [TestCase(0, -1, 0, RingPosition.Right)]
        [TestCase(0, 0, 1, RingPosition.Up)]
        public void GravityRelativeReferencePosesChooseTheirRings(double up, double right, double forward, RingPosition expected)
        {
            var selector = new GestureRingSelection();
            selector.Update(up, right, forward, 0.1);
            Assert.That(selector.Position, Is.EqualTo(expected));
        }

        [Test]
        public void UpReferenceCanBeSixtyFiveDegreesAndStillReturnsToHorizontalCenter()
        {
            var selector = new GestureRingSelection(upPitchDegrees: 65);
            var radians = 65 * Math.PI / 180;
            selector.Update(Math.Cos(radians), 0, Math.Sin(radians), 0.1);
            Assert.That(selector.Position, Is.EqualTo(RingPosition.Up));
            selector.Update(1, 0, 0, 0.1);
            Assert.That(selector.Position, Is.EqualTo(RingPosition.Center));
        }

        [Test]
        public void LowerUpReferenceReducesTheRequiredUpwardMotion()
        {
            var previous = new GestureRingSelection(upPitchDegrees: 90);
            var comfortable = new GestureRingSelection(upPitchDegrees: 65);
            var radians = 45 * Math.PI / 180;
            previous.Update(Math.Cos(radians), 0, Math.Sin(radians), 0.1);
            comfortable.Update(Math.Cos(radians), 0, Math.Sin(radians), 0.1);
            Assert.That(previous.Position, Is.EqualTo(RingPosition.Center));
            Assert.That(comfortable.Position, Is.EqualTo(RingPosition.Up));
        }

        [Test]
        public void ComfortableIntermediateTiltSelectsWithoutRequiringNinetyDegrees()
        {
            var selector = new GestureRingSelection();
            var radians = 60 * Math.PI / 180;
            selector.Update(Math.Cos(radians), Math.Sin(radians), 0, 0.1);
            Assert.That(selector.Position, Is.EqualTo(RingPosition.Left));
        }

        [Test]
        public void BoundaryNoiseAndBriefMotionDoNotSwitchRings()
        {
            var selector = new GestureRingSelection();
            selector.Update(0, 1, 0, 0.02);
            Assert.That(selector.Position, Is.EqualTo(RingPosition.Center));
            selector.Update(1, 0, 0, 0.1);
            selector.Update(0.71, 0.70, 0, 0.1);
            Assert.That(selector.Position, Is.EqualTo(RingPosition.Center));
            selector.Update(0, 1, 0, 0.1);
            selector.Update(0.71, 0.70, 0, 0.1);
            Assert.That(selector.Position, Is.EqualTo(RingPosition.Left));
        }

        [Test]
        public void EachHandHasItsOwnPoseAndResetReturnsToCenter()
        {
            var left = new GestureRingSelection();
            var right = new GestureRingSelection();
            left.Update(0, 1, 0, 0.1);
            Assert.That(right.Position, Is.EqualTo(RingPosition.Center));
            left.Reset();
            Assert.That(left.Position, Is.EqualTo(RingPosition.Center));
        }

        [Test]
        public void ShiftIsHeldPerHandAndDoesNotChangePunctuation()
        {
            var output = new TextOutput();
            var shift = new ShiftModifier();
            var input = new HandTextInput(output, shift);
            shift.Set(ControllerHand.Left, true);
            input.Type(ControllerHand.Left, TextSymbol.From("e"));
            input.Type(ControllerHand.Right, TextSymbol.From("n"));
            input.Type(ControllerHand.Left, TextSymbol.From("?"));
            shift.Set(ControllerHand.Left, false);
            input.Type(ControllerHand.Left, TextSymbol.From("t"));
            Assert.That(output.Text, Is.EqualTo("En?t"));
        }

        [Test]
        public void ShiftDoesNotEmitDuplicateChangesForUnchangedPressure()
        {
            var shift = new ShiftModifier();
            var count = 0;
            shift.Changed += (_, __) => ++count;
            shift.Set(ControllerHand.Left, true);
            shift.Set(ControllerHand.Left, true);
            shift.Set(ControllerHand.Left, false);
            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void HeldButtonsAreIgnoredAfterActivationAndReconnection()
        {
            var button = new PressEdge();
            Assert.That(button.Sample(true), Is.False);
            Assert.That(button.Sample(false), Is.False);
            Assert.That(button.Sample(true), Is.True);
            Assert.That(button.Sample(true), Is.False);
            button.Reset();
            Assert.That(button.Sample(true), Is.False);
            button.Sample(false);
            Assert.That(button.Sample(true), Is.True);
        }

        [Test]
        public void SwitchingStopsTheOldModeBeforeStartingTheNextAndIsIdempotent()
        {
            var trace = new List<string>();
            var first = new FakeMode("gesture", trace);
            var second = new FakeMode("prototype", trace);
            var modes = new InputModeSwitcher(new IInputMode[] { first, second });
            modes.Resume();
            trace.Clear();
            modes.Select(1);
            Assert.That(trace, Is.EqualTo(new[] { "gesture:stop", "prototype:start" }));
            Assert.That(first.Running, Is.False);
            Assert.That(second.Running, Is.True);
            trace.Clear();
            modes.Select(1);
            Assert.That(trace, Is.Empty);
        }

        [Test]
        public void SuspendResumePreservesTheSelectedMode()
        {
            var trace = new List<string>();
            var modes = new InputModeSwitcher(new IInputMode[] { new FakeMode("one", trace), new FakeMode("two", trace) });
            modes.Resume();
            modes.Select(1);
            modes.Suspend();
            Assert.That(modes.IsRunning, Is.False);
            modes.Resume();
            Assert.That(modes.SelectedIndex, Is.EqualTo(1));
            Assert.That(modes.IsRunning, Is.True);
        }

        [Test]
        public void InvalidModeDoesNotInterruptTheCurrentOne()
        {
            var trace = new List<string>();
            var mode = new FakeMode("one", trace);
            var modes = new InputModeSwitcher(new IInputMode[] { mode });
            modes.Resume();
            trace.Clear();
            Assert.Throws<ArgumentOutOfRangeException>(() => modes.Select(2));
            Assert.That(mode.Running, Is.True);
            Assert.That(trace, Is.Empty);
        }

        private sealed class TextOutput : ITextInput
        {
            public string Text { get; private set; } = string.Empty;
            public void Type(TextSymbol symbol) => Text += symbol.Value;
            public void Edit(TextEditOperation operation) { }
        }

        private sealed class FakeMode : IInputMode
        {
            private readonly List<string> _trace;
            public InputModeInfo Info { get; }
            public bool Running { get; private set; }
            public FakeMode(string id, List<string> trace) { Info = new InputModeInfo(id, id); _trace = trace; }
            public void Activate() { if (Running) return; Running = true; _trace.Add(Info.Id + ":start"); }
            public void Deactivate() { if (!Running) return; Running = false; _trace.Add(Info.Id + ":stop"); }
        }
    }
}

using System;
using System.Collections.Generic;
using NUnit.Framework;
using SectorMenu.Domain;
using TextEntryModes.Domain;

namespace TextEntryModes.Tests
{
    public sealed class CoupledInputTests
    {
        private static SectorControlSample Neutral => new SectorControlSample(0, 0);
        private static SectorControlSample Point(int index, int count, bool cancel = false)
        {
            var angle = index * 2 * Math.PI / count;
            return new SectorControlSample(Math.Sin(angle), Math.Cos(angle), cancel);
        }
        private static CoupledInputSession Ready()
        {
            var session = new CoupledInputSession(new SectorSelectionFactory(), new[] { 6, 6, 6, 6, 6, 6, 6, 6, 5, 5 });
            session.Update(Neutral, Neutral);
            return session;
        }

        [Test]
        public void LeftHoverPreviewsAndReleasePersistsTheGroup()
        {
            using (var session = Ready())
            {
                session.Update(Point(2, 10), Neutral);
                Assert.That(session.PreviewLayout, Is.EqualTo(2));
                Assert.That(session.SymbolLayout, Is.EqualTo(2));
                Assert.That(session.SelectedLayout, Is.Zero);
                session.Update(Neutral, Neutral);
                Assert.That(session.SelectedLayout, Is.EqualTo(2));
                Assert.That(session.PreviewLayout, Is.EqualTo(2));
            }
        }

        [Test]
        public void CanTypeRepeatedlyWhileHoldingTheLeftStick()
        {
            using (var session = Ready())
            {
                var output = new List<CoupledSymbolChoice>();
                session.SymbolCommitted += output.Add;
                session.Update(Point(1, 10), Point(2, 6));
                session.Update(Point(1, 10), Neutral);
                session.Update(Point(1, 10), Point(4, 6));
                session.Update(Point(1, 10), Neutral);
                Assert.That(output.Count, Is.EqualTo(2));
                Assert.That(output[0].Layout, Is.EqualTo(1));
                Assert.That(output[0].Symbol, Is.EqualTo(2));
                Assert.That(output[1].Layout, Is.EqualTo(1));
                Assert.That(output[1].Symbol, Is.EqualTo(4));
            }
        }

        [Test]
        public void RightGestureKeepsItsSnapshotWhenLeftChangesAndBothReleaseTogether()
        {
            using (var session = Ready())
            {
                var output = new List<CoupledSymbolChoice>();
                session.SymbolCommitted += output.Add;
                session.Update(Point(1, 10), Point(3, 6));
                session.Update(Point(2, 10), Point(3, 6));
                Assert.That(session.SymbolLayout, Is.EqualTo(1));
                Assert.That(session.PreviewLayout, Is.EqualTo(2));
                session.Update(Neutral, Neutral);
                Assert.That(output.Count, Is.EqualTo(1));
                Assert.That(output[0].Layout, Is.EqualTo(1));
                Assert.That(output[0].Symbol, Is.EqualTo(3));
                Assert.That(session.SymbolLayout, Is.EqualTo(2));
                Assert.That(session.SelectedLayout, Is.EqualTo(2));
            }
        }

        [Test]
        public void CancellingLeftRestoresTheCommittedGroupWithoutPrinting()
        {
            using (var session = Ready())
            {
                var printed = 0;
                session.SymbolCommitted += _ => ++printed;
                session.Update(Point(1, 10), Neutral);
                session.Update(Neutral, Neutral);
                session.Update(Point(3, 10), Neutral);
                session.Update(Point(3, 10, true), Neutral);
                session.Update(Point(5, 10), Neutral);
                Assert.That(session.SelectedLayout, Is.EqualTo(1));
                Assert.That(session.PreviewLayout, Is.EqualTo(1));
                Assert.That(session.LayoutSelection.State.IsOpen, Is.False);
                Assert.That(printed, Is.Zero);
            }
        }

        [Test]
        public void RightCancelCannotBeBypassedBySelectingAnotherGroup()
        {
            using (var session = Ready())
            {
                var printed = 0;
                session.SymbolCommitted += _ => ++printed;
                session.Update(Point(1, 10), Point(0, 6));
                session.Update(Point(2, 10), Point(0, 6, true));
                session.Update(Point(3, 10), Point(0, 6));
                Assert.That(session.SymbolSelection.State.IsOpen, Is.False);
                Assert.That(printed, Is.Zero);
                session.Update(Point(3, 10), Neutral);
                session.Update(Point(3, 10), Point(0, 6));
                Assert.That(session.SymbolSelection.State.IsOpen, Is.True);
            }
        }

        [TestCase(8)]
        [TestCase(9)]
        public void DigitGroupsUseFiveSectorsWithoutPadding(int group)
        {
            using (var session = Ready())
            {
                CoupledSymbolChoice output = default;
                session.SymbolCommitted += choice => output = choice;
                session.Update(Point(group, 10), Point(4, 5));
                session.Update(Point(group, 10), Neutral);
                Assert.That(output.Layout, Is.EqualTo(group));
                Assert.That(output.Symbol, Is.EqualTo(4));
            }
        }

        [Test]
        public void ResetDuringCommitDoesNotContinueTheOldFrame()
        {
            using (var session = Ready())
            {
                session.SymbolCommitted += _ => session.Reset();
                session.Update(Point(2, 10), Point(1, 6));
                session.Update(Point(3, 10), Neutral);
                Assert.That(session.SelectedLayout, Is.Zero);
                Assert.That(session.SymbolLayout, Is.Zero);
                Assert.That(session.RightAvailable, Is.False);
                session.Update(Point(3, 10), Point(1, 6));
                Assert.That(session.SymbolSelection.State.IsOpen, Is.False);
            }
        }

        [Test]
        public void TrackingLossCancelsWithoutProducingACharacter()
        {
            using (var session = Ready())
            {
                var printed = 0;
                session.SymbolCommitted += _ => ++printed;
                session.Update(Point(2, 10), Point(1, 6));
                session.Update(default, default);
                Assert.That(session.SymbolSelection.State.IsOpen, Is.False);
                Assert.That(printed, Is.Zero);
                session.Update(Neutral, Point(1, 6));
                Assert.That(session.SymbolSelection.State.IsOpen, Is.False);
            }
        }
    }
}

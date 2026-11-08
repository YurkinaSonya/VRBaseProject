using System;
using NUnit.Framework;
using SectorMenu.Domain;

namespace SectorMenu.Tests
{
    public sealed class SectorSelectionTests
    {
        private static SectorSelection Ready(int count = 4)
        {
            var menu = new SectorSelection(count);
            menu.Update(0, 0);
            return menu;
        }

        private static void Point(SectorSelection menu, double degrees, double radius = 1)
        {
            var radians = degrees * Math.PI / 180;
            menu.Update(Math.Sin(radians) * radius, Math.Cos(radians) * radius);
        }

        [Test]
        public void MustSeeNeutralBeforeOpeningIncludingAfterReset()
        {
            var menu = new SectorSelection(6);
            menu.Update(1, 0);
            Assert.That(menu.State.IsOpen, Is.False);
            menu.Update(0, 0);
            menu.Update(1, 0);
            Assert.That(menu.State.IsOpen, Is.True);
            menu.Reset();
            menu.Update(1, 0);
            Assert.That(menu.State.IsOpen, Is.False);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(6)]
        [TestCase(12)]
        [TestCase(24)]
        [TestCase(64)]
        public void EverySectorCentreMapsClockwiseFromNorth(int count)
        {
            var menu = Ready(count);
            for (var i = 0; i < count; ++i)
            {
                Point(menu, i * 360.0 / count);
                Assert.That(menu.State.SelectedIndex, Is.EqualTo(i));
            }
        }

        [Test]
        public void ReleaseClosesBeforeExecutingAndExecutesOnlyOnce()
        {
            var menu = Ready();
            var calls = 0;
            menu.Committed += index =>
            {
                Assert.That(menu.State.IsOpen, Is.False);
                Assert.That(index, Is.EqualTo(1));
                ++calls;
            };
            menu.Update(1, 0);
            menu.Update(0, 0);
            menu.Update(0, 0);
            Assert.That(calls, Is.EqualTo(1));
        }

        [Test]
        public void SpringReturnRetainsTheLastDeliberateDirection()
        {
            var menu = Ready();
            var chosen = -1;
            menu.Committed += index => chosen = index;
            menu.Update(1, 0);
            menu.Update(0, 0.18);
            menu.Update(0, 0);
            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void AngularHysteresisPreventsBoundaryFlickerIncludingTheSeam()
        {
            var menu = Ready();
            Point(menu, 0);
            Point(menu, 47);
            Assert.That(menu.State.SelectedIndex, Is.Zero);
            Point(menu, 50);
            Assert.That(menu.State.SelectedIndex, Is.EqualTo(1));
            Point(menu, 44);
            Assert.That(menu.State.SelectedIndex, Is.EqualTo(1));
            Point(menu, 40);
            Assert.That(menu.State.SelectedIndex, Is.Zero);
            Point(menu, 313);
            Assert.That(menu.State.SelectedIndex, Is.Zero);
            Point(menu, 310);
            Assert.That(menu.State.SelectedIndex, Is.EqualTo(3));
        }

        [Test]
        public void CancelWinsOverReleaseAndRequiresAnotherNeutralThenDeflection()
        {
            var menu = Ready();
            var commits = 0;
            menu.Committed += _ => ++commits;
            menu.Update(1, 0);
            menu.Update(0, 0, cancelHeld: true);
            Assert.That(menu.State.IsOpen, Is.False);
            Assert.That(commits, Is.Zero);
            menu.Update(0, 1);
            menu.Update(-1, 0);
            Assert.That(menu.State.IsOpen, Is.False);
            menu.Update(0, 0);
            Assert.That(menu.State.IsOpen, Is.False);
            menu.Update(0, 1);
            Assert.That(menu.State.IsOpen, Is.True);
            menu.Update(0, 0);
            Assert.That(commits, Is.EqualTo(1));
        }

        [Test]
        public void NeutralWhileCancelIsHeldDoesNotRearmTheRing()
        {
            var menu = Ready();
            menu.Update(1, 0);
            menu.Update(1, 0, cancelHeld: true);
            menu.Update(0, 0, cancelHeld: true);
            menu.Update(0, 1);
            Assert.That(menu.State.IsOpen, Is.False);
            menu.Update(0, 0);
            menu.Update(0, 1);
            Assert.That(menu.State.IsOpen, Is.True);
        }

        [Test]
        public void CancellingAllPoseSessionsPreventsChangingPoseToBypassTheLock()
        {
            var sessions = new[] { Ready(6), Ready(6), Ready(6), Ready(6) };
            sessions[0].Update(1, 0);
            foreach (var session in sessions) session.Update(1, 0, cancelHeld: true);
            foreach (var session in sessions)
            {
                session.Update(0, 1);
                Assert.That(session.State.IsOpen, Is.False);
            }
            foreach (var session in sessions) session.Update(0, 0);
            sessions[3].Update(0, 1);
            Assert.That(sessions[3].State.IsOpen, Is.True);
        }

        [Test]
        public void CancellationOrInvalidSampleNeverCommits()
        {
            var menu = Ready();
            var calls = 0;
            menu.Committed += _ => ++calls;
            menu.Update(1, 0);
            menu.Reset();
            menu.Update(0, 0);
            menu.Update(1, 0);
            menu.Update(double.NaN, 0);
            menu.Update(0, 0);
            Assert.That(calls, Is.Zero);
        }

        [Test]
        public void HandsHaveIndependentSessionsAndStationaryInputDoesNotSpamEvents()
        {
            var factory = new SectorSelectionFactory();
            var left = factory.Create(6, 0.25, 0.12, 4);
            var right = factory.Create(4, 0.25, 0.12, 4);
            left.Update(0, 0);
            right.Update(0, 0);
            var changes = 0;
            left.StateChanged += _ => ++changes;
            left.Update(1, 0);
            left.Update(1, 0);
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(right.State.IsOpen, Is.False);
        }

        [Test]
        public void InvalidConfigurationIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SectorSelection(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SectorSelection(4, 0.1, 0.2));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SectorSelection(4, double.NaN));
        }
    }
}

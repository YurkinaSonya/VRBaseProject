using NUnit.Framework;
using SectorMenu.Domain;

public sealed class InputCaptureTests
{
    [Test]
    public void NestedOwnersKeepInputCapturedUntilTheLastOwnerReleases()
    {
        var capture = new InputCapture();
        var changes = 0;
        capture.Changed += () => ++changes;
        var first = capture.Capture();
        var second = capture.Capture();
        Assert.That(capture.IsCaptured, Is.True);
        Assert.That(changes, Is.EqualTo(1));
        first.Dispose();
        Assert.That(capture.IsCaptured, Is.True);
        second.Dispose();
        Assert.That(capture.IsCaptured, Is.False);
        Assert.That(changes, Is.EqualTo(2));
    }

    [Test]
    public void ReleasingAnOldLeaseTwiceCannotReleaseANewOwner()
    {
        var capture = new InputCapture();
        var oldLease = capture.Capture();
        oldLease.Dispose();
        var current = capture.Capture();
        oldLease.Dispose();
        Assert.That(capture.IsCaptured, Is.True);
        current.Dispose();
        Assert.That(capture.IsCaptured, Is.False);
    }
}

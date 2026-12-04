using SectorMenu.Domain;

namespace VRWorkspace.Unity
{
    public readonly struct WorkspaceGrabChanged
    {
        public bool IsGrabbed { get; }
        public ControllerHand Hand { get; }
        public WorkspaceGrabChanged(bool isGrabbed, ControllerHand hand)
        { IsGrabbed = isGrabbed; Hand = hand; }
    }
}

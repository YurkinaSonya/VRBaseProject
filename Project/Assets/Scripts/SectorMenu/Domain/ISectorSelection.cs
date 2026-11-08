using System;

namespace SectorMenu.Domain
{
    public readonly struct SectorSelectionState
    {
        public static readonly SectorSelectionState Closed = new SectorSelectionState(false, -1);
        public bool IsOpen { get; }
        public int SelectedIndex { get; }

        public SectorSelectionState(bool isOpen, int selectedIndex)
        {
            IsOpen = isOpen;
            SelectedIndex = selectedIndex;
        }
    }

    public interface ISectorSelection
    {
        SectorSelectionState State { get; }
        event Action<SectorSelectionState> StateChanged;
        event Action<int> Committed;
        /// <summary>Cancellation wins over release and blocks reopening until a later neutral sample.</summary>
        void Update(double x, double y, bool cancelHeld = false);
        /// <summary>Cancel without executing. A neutral sample is required before rearming.</summary>
        void Reset();
    }

    public interface ISectorSelectionFactory
    {
        ISectorSelection Create(int count, double activationRadius, double releaseRadius, double hysteresisDegrees);
    }

    public sealed class SectorSelectionFactory : ISectorSelectionFactory
    {
        public ISectorSelection Create(int count, double activationRadius, double releaseRadius, double hysteresisDegrees)
            => new SectorSelection(count, activationRadius, releaseRadius, hysteresisDegrees);
    }
}

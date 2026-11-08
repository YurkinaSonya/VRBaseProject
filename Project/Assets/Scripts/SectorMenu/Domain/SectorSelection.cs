using System;

namespace SectorMenu.Domain
{
    /// <summary>Clockwise sectors, sector zero centred on up. No Unity or device dependency.</summary>
    public sealed class SectorSelection : ISectorSelection
    {
        private const double Turn = Math.PI * 2;
        private readonly int _count;
        private readonly double _step;
        private readonly double _activationSquared;
        private readonly double _releaseSquared;
        private readonly double _angularMargin;
        private bool _waitingForNeutral = true;

        public SectorSelectionState State { get; private set; } = SectorSelectionState.Closed;
        public event Action<SectorSelectionState> StateChanged;
        public event Action<int> Committed;

        public SectorSelection(int count, double activationRadius = 0.25, double releaseRadius = 0.12,
            double hysteresisDegrees = 4)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (!Finite(activationRadius) || activationRadius <= 0 || activationRadius > 1)
                throw new ArgumentOutOfRangeException(nameof(activationRadius));
            if (!Finite(releaseRadius) || releaseRadius < 0 || releaseRadius >= activationRadius)
                throw new ArgumentOutOfRangeException(nameof(releaseRadius));
            if (!Finite(hysteresisDegrees) || hysteresisDegrees < 0 || hysteresisDegrees > 45)
                throw new ArgumentOutOfRangeException(nameof(hysteresisDegrees));
            _count = count;
            _step = Turn / count;
            _activationSquared = activationRadius * activationRadius;
            _releaseSquared = releaseRadius * releaseRadius;
            _angularMargin = Math.Min(hysteresisDegrees * Math.PI / 180, _step * 0.15);
        }

        public void Update(double x, double y, bool cancelHeld = false)
        {
            if (cancelHeld || !Finite(x) || !Finite(y))
            {
                Reset();
                return;
            }
            var radiusSquared = x * x + y * y;
            if (_waitingForNeutral)
            {
                if (radiusSquared <= _releaseSquared)
                    _waitingForNeutral = false;
                return;
            }
            if (!State.IsOpen)
            {
                if (radiusSquared >= _activationSquared)
                    SetState(new SectorSelectionState(true, Index(x, y, false)));
                return;
            }
            if (radiusSquared <= _releaseSquared)
            {
                var selected = State.SelectedIndex;
                // Observers see the ring close before the command is invoked.
                SetState(SectorSelectionState.Closed);
                Committed?.Invoke(selected);
            }
            else if (radiusSquared >= _activationSquared)
                SetState(new SectorSelectionState(true, Index(x, y, true)));
            // Retain the last deliberate direction while the stick springs through the inner band.
        }

        public void Reset()
        {
            _waitingForNeutral = true;
            SetState(SectorSelectionState.Closed);
        }

        private int Index(double x, double y, bool retainNearBoundary)
        {
            var angle = Math.Atan2(x, y);
            if (angle < 0) angle += Turn;
            if (retainNearBoundary)
            {
                var distance = Math.Abs(angle - State.SelectedIndex * _step);
                distance = Math.Min(distance, Turn - distance);
                if (distance <= _step * 0.5 + _angularMargin)
                    return State.SelectedIndex;
            }
            return (int)Math.Floor((angle + _step * 0.5) / _step) % _count;
        }

        private void SetState(SectorSelectionState state)
        {
            if (state.IsOpen == State.IsOpen && state.SelectedIndex == State.SelectedIndex) return;
            State = state;
            StateChanged?.Invoke(state);
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}

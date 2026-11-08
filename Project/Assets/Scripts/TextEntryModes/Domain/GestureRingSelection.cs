using System;

namespace TextEntryModes.Domain
{
    public enum RingPosition { Center, Left, Right, Up }

    /// <summary>Nearest gravity-relative controller pose, with a score margin and settling time.</summary>
    public sealed class GestureRingSelection
    {
        private readonly double _margin;
        private readonly double _settleTime;
        private readonly double _centerBias;
        private readonly double _upCos;
        private readonly double _upSin;
        private RingPosition _candidate;
        private double _candidateTime;
        public RingPosition Position { get; private set; }
        public event Action<RingPosition> Changed;

        public GestureRingSelection(double margin = 0.12, double settleTime = 0.06, double centerBias = 0.04,
            double upPitchDegrees = 65)
        {
            if (!Finite(margin) || margin < 0 || margin >= 1) throw new ArgumentOutOfRangeException(nameof(margin));
            if (!Finite(settleTime) || settleTime < 0) throw new ArgumentOutOfRangeException(nameof(settleTime));
            if (!Finite(centerBias) || centerBias < 0 || centerBias >= 1) throw new ArgumentOutOfRangeException(nameof(centerBias));
            if (!Finite(upPitchDegrees) || upPitchDegrees <= 0 || upPitchDegrees > 90)
                throw new ArgumentOutOfRangeException(nameof(upPitchDegrees));
            _margin = margin;
            _settleTime = settleTime;
            _centerBias = centerBias;
            var upRadians = upPitchDegrees * Math.PI / 180;
            _upCos = Math.Cos(upRadians);
            _upSin = Math.Sin(upRadians);
        }

        // Components of world-up expressed in the controller's orthonormal basis.
        public void Update(double up, double right, double forward, double deltaTime)
        {
            if (!Finite(up) || !Finite(right) || !Finite(forward) || !Finite(deltaTime) || deltaTime < 0)
            {
                Reset();
                return;
            }
            var best = RingPosition.Center;
            var bestScore = Score(best, up, right, forward);
            for (var i = 1; i < 4; ++i)
            {
                var pose = (RingPosition)i;
                var score = Score(pose, up, right, forward);
                if (score > bestScore) { best = pose; bestScore = score; }
            }
            if (best == Position || bestScore <= Score(Position, up, right, forward) + _margin)
            {
                _candidate = Position;
                _candidateTime = 0;
                return;
            }
            if (_candidate != best) { _candidate = best; _candidateTime = 0; }
            _candidateTime += deltaTime;
            if (_candidateTime < _settleTime) return;
            Position = best;
            _candidateTime = 0;
            Changed?.Invoke(Position);
        }

        public void Reset()
        {
            _candidate = RingPosition.Center;
            _candidateTime = 0;
            if (Position == RingPosition.Center) return;
            Position = RingPosition.Center;
            Changed?.Invoke(Position);
        }

        private double Score(RingPosition position, double up, double right, double forward)
        {
            switch (position)
            {
                case RingPosition.Center: return up + _centerBias;
                case RingPosition.Left: return right;
                case RingPosition.Right: return -right;
                case RingPosition.Up: return up * _upCos + forward * _upSin;
                default: throw new ArgumentOutOfRangeException(nameof(position));
            }
        }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}

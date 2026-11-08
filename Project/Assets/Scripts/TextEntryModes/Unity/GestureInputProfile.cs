using System;
using SectorMenu.Domain;
using TextEntryModes.Domain;
using UnityEngine;
using VRTextInput.Domain;

namespace TextEntryModes.Unity
{
    [Serializable]
    public sealed class SymbolRing
    {
        [SerializeField] private string[] _symbols;
        public TextSymbol[] CreateSymbols()
        {
            if (_symbols == null || _symbols.Length < 1 || _symbols.Length > 6)
                throw new InvalidOperationException("Experimental text rings need 1..6 symbols.");
            var result = new TextSymbol[_symbols.Length];
            for (var i = 0; i < result.Length; ++i) result[i] = TextSymbol.From(_symbols[i]);
            return result;
        }
    }

    [Serializable]
    public sealed class HandGestureLayout
    {
        [SerializeField] private SymbolRing _center;
        [SerializeField] private SymbolRing _left;
        [SerializeField] private SymbolRing _right;
        [SerializeField] private SymbolRing _up;
        [SerializeField] private Vector3 _neutralEulerOffset;
        public Quaternion NeutralOffset => Quaternion.Euler(_neutralEulerOffset);
        public SymbolRing Ring(RingPosition position)
        {
            switch (position)
            {
                case RingPosition.Center: return _center;
                case RingPosition.Left: return _left;
                case RingPosition.Right: return _right;
                case RingPosition.Up: return _up;
                default: throw new ArgumentOutOfRangeException(nameof(position));
            }
        }
    }

    [CreateAssetMenu(menuName = "VR Text Input/Gesture Input Profile")]
    public sealed class GestureInputProfile : ScriptableObject
    {
        [SerializeField] private HandGestureLayout _left;
        [SerializeField] private HandGestureLayout _right;
        [SerializeField, Range(0.05f, 1f)] private float _activationRadius = 0.25f;
        [SerializeField, Range(0.01f, 0.5f)] private float _releaseRadius = 0.12f;
        [SerializeField, Range(0f, 10f)] private float _sectorHysteresis = 4f;
        [SerializeField, Range(0f, 0.5f)] private float _poseMargin = 0.12f;
        [SerializeField, Range(0f, 0.3f)] private float _poseSettleSeconds = 0.06f;
        [SerializeField, Range(0f, 0.3f)] private float _centerBias = 0.04f;
        [SerializeField, Range(10f, 90f)] private float _upPitchDegrees = 65f;
        public float ReleaseRadius => _releaseRadius;
        public HandGestureLayout For(ControllerHand hand) => hand == ControllerHand.Left ? _left : _right;
        public ISectorSelection CreateSelection(ISectorSelectionFactory factory, int count)
            => factory.Create(count, _activationRadius, _releaseRadius, _sectorHysteresis);
        public GestureRingSelection CreatePoseSelection()
            => new GestureRingSelection(_poseMargin, _poseSettleSeconds, _centerBias, _upPitchDegrees);

        public bool TryValidate(out string error)
        {
            try
            {
                CreatePoseSelection();
                foreach (var hand in new[] { ControllerHand.Left, ControllerHand.Right })
                    for (var i = 0; i < 4; ++i)
                    {
                        var symbols = For(hand)?.Ring((RingPosition)i)?.CreateSymbols()
                            ?? throw new InvalidOperationException($"Missing layout for {hand}, {(RingPosition)i}.");
                        CreateSelection(new SectorSelectionFactory(), symbols.Length);
                    }
                error = null;
                return true;
            }
            catch (Exception exception) { error = exception.Message; return false; }
        }
    }
}

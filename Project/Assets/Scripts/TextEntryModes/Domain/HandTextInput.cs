using System;
using SectorMenu.Domain;
using VRTextInput.Domain;

namespace TextEntryModes.Domain
{
    public interface IShiftModifier
    {
        bool IsHeld(ControllerHand hand);
        event Action<ControllerHand, bool> Changed;
    }

    public sealed class ShiftModifier : IShiftModifier
    {
        private bool _left;
        private bool _right;
        public event Action<ControllerHand, bool> Changed;
        public bool IsHeld(ControllerHand hand) => hand == ControllerHand.Left ? _left : _right;
        public void Set(ControllerHand hand, bool held)
        {
            if (IsHeld(hand) == held) return;
            if (hand == ControllerHand.Left) _left = held; else _right = held;
            Changed?.Invoke(hand, held);
        }
    }

    public interface IHandTextInput
    {
        TextSymbol Resolve(ControllerHand hand, TextSymbol symbol);
        void Type(ControllerHand hand, TextSymbol symbol);
    }

    public sealed class HandTextInput : IHandTextInput
    {
        private readonly ITextInput _input;
        private readonly IShiftModifier _shift;
        public HandTextInput(ITextInput input, IShiftModifier shift) { _input = input; _shift = shift; }
        public TextSymbol Resolve(ControllerHand hand, TextSymbol symbol)
        {
            if (!symbol.IsValid) throw new ArgumentException("A valid symbol is required.", nameof(symbol));
            return _shift.IsHeld(hand) ? TextSymbol.From(symbol.Value.ToUpperInvariant()) : symbol;
        }
        public void Type(ControllerHand hand, TextSymbol symbol) => _input.Type(Resolve(hand, symbol));
    }

    /// <summary>Ignore a held button on activation; emit one edge per subsequent press.</summary>
    public sealed class PressEdge
    {
        private bool _armed;
        private bool _previous;
        public bool Sample(bool pressed)
        {
            if (!_armed)
            {
                _armed = !pressed;
                _previous = pressed;
                return false;
            }
            var edge = pressed && !_previous;
            _previous = pressed;
            return edge;
        }
        public void Reset() { _armed = false; _previous = false; }
    }
}

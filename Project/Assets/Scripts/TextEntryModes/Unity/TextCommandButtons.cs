using SectorMenu.Domain;
using SectorMenu.Unity;
using TextEntryModes.Domain;
using UnityEngine;
using VRTextInput.Domain;
using Zenject;

namespace TextEntryModes.Unity
{
    /// <summary>Shared commands for all input modes. Right A/B, left Y, each hand's grip. No X.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TextCommandButtons : MonoBehaviour
    {
        private readonly PressEdge _space = new PressEdge();
        private readonly PressEdge _backspace = new PressEdge();
        private readonly PressEdge _clear = new PressEdge();
        private IControllerInput _controllers;
        private ITextInput _input;
        private ShiftModifier _shift;
        private IInputModeSwitcher _modes;
        private bool _subscribed;

        [Inject]
        public void Construct(IControllerInput controllers, ITextInput input, ShiftModifier shift, IInputModeSwitcher modes)
        {
            if (_subscribed) { _modes.Changed -= Reset; _subscribed = false; }
            _controllers = controllers;
            _input = input;
            _shift = shift;
            _modes = modes;
            if (isActiveAndEnabled) Subscribe();
        }

        private void Update()
        {
            if (_modes == null || !_modes.IsRunning) { Reset(); return; }
            if (_controllers.TryReadController(ControllerHand.Left, out var left))
            {
                _shift.Set(ControllerHand.Left, left.GripHeld);
                if (_clear.Sample(left.SecondaryPressed)) _input.Edit(TextEditOperation.Clear);
            }
            else
            {
                _clear.Reset();
                _shift.Set(ControllerHand.Left, false);
            }
            if (_controllers.TryReadController(ControllerHand.Right, out var right))
            {
                _shift.Set(ControllerHand.Right, right.GripHeld);
                if (_space.Sample(right.PrimaryPressed)) _input.Type(TextSymbol.From(" "));
                if (_backspace.Sample(right.SecondaryPressed)) _input.Edit(TextEditOperation.Backspace);
            }
            else
            {
                _space.Reset();
                _backspace.Reset();
                _shift.Set(ControllerHand.Right, false);
            }
        }

        private void Subscribe()
        {
            if (_subscribed || _modes == null) return;
            _modes.Changed += Reset;
            _subscribed = true;
        }
        private void Reset()
        {
            _space.Reset(); _backspace.Reset(); _clear.Reset();
            _shift?.Set(ControllerHand.Left, false);
            _shift?.Set(ControllerHand.Right, false);
        }
        private void OnEnable() { Subscribe(); Reset(); }
        private void OnDisable()
        {
            if (_subscribed) _modes.Changed -= Reset;
            _subscribed = false;
            Reset();
        }
        private void OnApplicationPause(bool paused) { if (paused) Reset(); }
    }
}

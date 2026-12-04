using SectorMenu.Domain;
using UnityEngine;

namespace SectorMenu.Unity
{
    /// <summary>All text devices see tracking loss during capture, cancelling rather than committing their rings.</summary>
    public sealed class CapturedControllerInput : IControllerInput, IControllerStickInput
    {
        private readonly ControllerStickInput _physical;
        private readonly IInputCaptureState _capture;
        public CapturedControllerInput(ControllerStickInput physical, IInputCaptureState capture)
        { _physical = physical; _capture = capture; }
        public bool TryReadController(ControllerHand hand, out ControllerInputSample sample)
        {
            sample = default;
            return !_capture.IsCaptured && _physical.TryReadController(hand, out sample);
        }
        public bool TryRead(ControllerHand hand, out Vector2 value)
        {
            var available = TryReadController(hand, out var sample);
            value = sample.Stick;
            return available;
        }
    }
}

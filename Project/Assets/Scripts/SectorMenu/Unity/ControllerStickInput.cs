using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using SectorMenu.Domain;

namespace SectorMenu.Unity
{
    public readonly struct ControllerInputSample
    {
        public Vector2 Stick { get; }
        public bool PrimaryPressed { get; }
        public bool SecondaryPressed { get; }
        public bool GripHeld { get; }
        public bool CancelHeld { get; }
        public bool StickClicked { get; }
        public ControllerInputSample(Vector2 stick, bool primary, bool secondary, bool grip, bool cancelHeld = false, bool stickClicked = false)
        {
            Stick = stick;
            PrimaryPressed = primary;
            SecondaryPressed = secondary;
            GripHeld = grip;
            CancelHeld = cancelHeld;
            StickClicked = stickClicked;
        }
    }

    public interface IControllerInput
    {
        bool TryReadController(ControllerHand hand, out ControllerInputSample sample);
    }

    public interface IControllerStickInput
    {
        bool TryRead(ControllerHand hand, out Vector2 value);
    }

    public sealed class ControllerStickInput : IControllerStickInput, IControllerInput
    {
        public bool TryRead(ControllerHand hand, out Vector2 value)
        {
            var available = TryReadController(hand, out var sample);
            value = sample.Stick;
            return available;
        }

        public bool TryReadController(ControllerHand hand, out ControllerInputSample sample)
        {
            var controller = hand == ControllerHand.Left ? XRController.leftHand : XRController.rightHand;
            var stick = controller?.TryGetChildControl<Vector2Control>("thumbstick");
            sample = default;
            if (controller == null || !controller.added || !controller.enabled || !controller.isTracked.isPressed || stick == null)
                return false;
            // Apply the menu's radial thresholds once, without Input System's default stick deadzone.
            // The left primary button is X: deliberately never read or bind it.
            var primary = hand == ControllerHand.Right
                && controller.TryGetChildControl<ButtonControl>("primaryButton")?.isPressed == true;
            var secondary = controller.TryGetChildControl<ButtonControl>("secondaryButton")?.isPressed == true;
            var grip = controller.TryGetChildControl<ButtonControl>("gripPressed")?.isPressed == true;
            var trigger = controller.TryGetChildControl<ButtonControl>("triggerPressed");
            var cancel = trigger != null && (trigger.isPressed || trigger.wasPressedThisFrame);
            var stickClicked = hand == ControllerHand.Right
                && controller.TryGetChildControl<ButtonControl>("thumbstickClicked")?.isPressed == true;
            sample = new ControllerInputSample(stick.ReadUnprocessedValue(), primary, secondary, grip, cancel, stickClicked);
            return true;
        }
    }
}

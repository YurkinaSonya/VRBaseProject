using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using Zenject;

[RequireComponent(typeof(LineRenderer))]
public class VRUIPointer : MonoBehaviour
{
    [SerializeField] private Transform _trackingOrigin;
    [SerializeField] private bool _leftHand;
    [SerializeField] private float _maxDistance = 5f;

    private LineRenderer _line;
    private InputSystemUIInputModule _input;

    [Inject]
    public void Construct(InputSystemUIInputModule input) => _input = input;

    public void Configure(Transform trackingOrigin, bool leftHand)
    {
        _trackingOrigin = trackingOrigin;
        _leftHand = leftHand;
    }

    private void Awake()
    {
        _line = GetComponent<LineRenderer>();
    }

    private void LateUpdate()
    {
        var controller = _leftHand ? XRController.leftHand : XRController.rightHand;
        var position = controller?.TryGetChildControl<Vector3Control>("pointerPosition");
        var rotation = controller?.TryGetChildControl<QuaternionControl>("pointerRotation");
        _line.enabled = _trackingOrigin && controller != null && controller.isTracked.isPressed
            && position != null && rotation != null;
        if (!_line.enabled)
            return;

        // Use the same OpenXR aim pose as the UI actions, not the controller's grip pose.
        var origin = _trackingOrigin.TransformPoint(position.ReadValue());
        var direction = _trackingOrigin.rotation * rotation.ReadValue() * Vector3.forward;
        var distance = _maxDistance;
        var hit = _input ? _input.GetLastRaycastResult(controller.deviceId) : default;
        if (hit.isValid)
            distance = Mathf.Min(distance, Vector3.Distance(origin, hit.worldPosition));
        if (Physics.Raycast(origin, direction, out var worldHit, distance, ~0, QueryTriggerInteraction.Ignore))
            distance = worldHit.distance;

        _line.SetPosition(0, origin);
        _line.SetPosition(1, origin + direction * distance);
    }

    private void OnDisable()
    {
        if (_line)
            _line.enabled = false;
    }
}

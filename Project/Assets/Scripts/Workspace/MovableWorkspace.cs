using System;
using Oculus.Interaction;
using SectorMenu.Domain;
using SectorMenu.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using Zenject;

namespace VRWorkspace.Unity
{
    /// <summary>
    /// Bridges existing OpenXR controller rays to ISDK Grabbable. No second interaction/camera rig.
    /// Runs before text input: acquiring a grip on the handle cancels both hands' input in the same frame.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Canvas))]
    public sealed class MovableWorkspace : MonoBehaviour
    {
        [SerializeField] private Transform _trackingOrigin;
        [SerializeField] private RectTransform[] _content;
        [SerializeField, Min(0.5f)] private float _initialDistance = 1.65f;
        [SerializeField] private float _heightBelowEyes = 0.30f;
        [SerializeField, Min(0.1f)] private float _maxGrabDistance = 5;
        [SerializeField, Min(0)] private float _nearGrabDistance = 0.09f;
        [SerializeField] private bool _placeInFrontOnStart = true;

        private ControllerStickInput _physical;
        private ControllerMenuAnchors _anchors;
        private IInputCapture _capture;
        private IEventPublisher _events;
        private IDisposable _lease;
        private Grabbable _grabbable;
        private CanvasGroup _ui;
        private bool _originalInteractable;
        private WorkspaceSurfaceGraphic _backplate, _handle;
        private BoxCollider _handleCollider;
        private RectTransform _handleRect, _backplateRect;
        private readonly Vector3[] _corners = new Vector3[4];
        private Rect _lastBounds;
        private bool _hasBounds, _grabbed, _nearGrab, _recentering, _paused, _subscribed;
        private bool _leftReady, _rightReady, _recenterReady, _placementPending;
        private ControllerHand _hand;
        private float _grabDistance;
        private Pose _lastPose;
        private int PointerId => GetInstanceID();

        [Inject]
        public void Construct(ControllerStickInput physical, ControllerMenuAnchors anchors,
            IInputCapture capture, IEventPublisher events)
        {
            _physical = physical; _anchors = anchors; _capture = capture; _events = events;
            if (isActiveAndEnabled) Subscribe();
        }

        private void Awake()
        {
            _ui = GetComponent<CanvasGroup>();
            if (!_ui) _ui = gameObject.AddComponent<CanvasGroup>();
            _originalInteractable = _ui.interactable;
            _backplate = Surface("Workspace Backplate", transform, new Color(0.055f, 0.043f, 0.078f, 0.96f));
            _backplateRect = _backplate.rectTransform;
            _backplateRect.SetAsFirstSibling();
            _handle = Surface("Grab Handle", transform, new Color(0.46f, 0.38f, 0.59f));
            _handleRect = _handle.rectTransform;
            _handleRect.sizeDelta = new Vector2(170, 20);
            _handle.Radius = 10;
            _handle.raycastTarget = true;
            _handleCollider = _handle.gameObject.AddComponent<BoxCollider>();
            _handleCollider.size = new Vector3(230, 52, 24);
            _handleCollider.isTrigger = true;

            // Configure before ISDK Start initializes its transformer; movement itself stays in the SDK.
            var manipulator = new GameObject("Workspace ISDK Manipulator");
            manipulator.transform.SetParent(transform, false);
            manipulator.SetActive(false);
            var transformer = manipulator.AddComponent<GrabFreeTransformer>();
            transformer.InjectOptionalRotationConstraints(new TransformerUtils.RotationConstraints
            {
                XAxis = new TransformerUtils.ConstrainedAxis
                { ConstrainAxis = true, AxisRange = new TransformerUtils.FloatRange { Min = 340, Max = 20 } },
                ZAxis = new TransformerUtils.ConstrainedAxis
                { ConstrainAxis = true, AxisRange = new TransformerUtils.FloatRange { Min = 0, Max = 0 } }
            });
            _grabbable = manipulator.AddComponent<Grabbable>();
            _grabbable.InjectOptionalOneGrabTransformer(transformer);
            _grabbable.InjectOptionalTargetTransform(transform);
            _grabbable.InjectOptionalThrowWhenUnselected(false);
            _grabbable.MaxGrabPoints = 1;
            manipulator.SetActive(true);
            _placementPending = _placeInFrontOnStart;
            if (_capture != null) OnCaptureChanged();
        }

        private void Start() => Layout();
        private void OnEnable()
        {
            ResetEdges(); Subscribe();
            if (_backplate) _backplate.gameObject.SetActive(true);
            if (_handle) _handle.gameObject.SetActive(true);
        }
        private void Subscribe()
        {
            if (_capture == null || _subscribed) return;
            _capture.Changed += OnCaptureChanged;
            _subscribed = true;
            OnCaptureChanged();
        }
        private void OnCaptureChanged()
        { if (_ui) _ui.interactable = _originalInteractable && !_capture.IsCaptured; }

        private void Update()
        {
            if (_paused || _physical == null) return;
            if (!_grabbable || !_grabbable.isActiveAndEnabled) { EndGrab(true); return; }
            var leftAvailable = _physical.TryReadController(ControllerHand.Left, out var left);
            var rightAvailable = _physical.TryReadController(ControllerHand.Right, out var right);
            if (_placementPending && (leftAvailable || rightAvailable))
            { Recenter(); _placementPending = false; }
            var leftPress = Press(leftAvailable, left.GripHeld, ref _leftReady);
            var rightPress = Press(rightAvailable, right.GripHeld, ref _rightReady);
            var recenterPress = Press(rightAvailable, right.StickClicked, ref _recenterReady);

            if (recenterPress)
            {
                EndGrab(true);
                if (!_capture.IsCaptured)
                {
                    _lease = _capture.Capture();
                    _recentering = true;
                    Recenter();
                }
            }
            if (_recentering)
            {
                if (!rightAvailable || !right.StickClicked) ReleaseCapture();
                return;
            }
            if (_grabbed)
            {
                var available = _hand == ControllerHand.Left ? leftAvailable : rightAvailable;
                var sample = _hand == ControllerHand.Left ? left : right;
                if (!available || !TryAim(_hand, out var aim)) { EndGrab(true); return; }
                if (!sample.GripHeld) { EndGrab(false); return; }
                _lastPose = GrabPose(aim);
                Send(PointerEventType.Move);
                return;
            }
            Layout();
            if (_capture.IsCaptured) { Tint(false); return; }
            var leftAim = default(Pose); var rightAim = default(Pose);
            var leftNear = false; var rightNear = false;
            var leftDistance = 0f; var rightDistance = 0f;
            var leftHover = leftAvailable && Candidate(ControllerHand.Left, out leftAim, out leftNear, out leftDistance);
            var rightHover = rightAvailable && Candidate(ControllerHand.Right, out rightAim, out rightNear, out rightDistance);
            Tint(leftHover || rightHover);
            // First press wins; the other hand cannot take over or accidentally scale the panel.
            if (leftHover && leftPress) BeginGrab(ControllerHand.Left, leftAim, leftNear, leftDistance);
            else if (rightHover && rightPress) BeginGrab(ControllerHand.Right, rightAim, rightNear, rightDistance);
        }

        private void LateUpdate() { if (!_grabbed) Layout(); }
        private static bool Press(bool available, bool held, ref bool ready)
        {
            if (!available) { ready = false; return false; }
            if (!held) { ready = true; return false; }
            if (!ready) return false;
            ready = false;
            return true;
        }
        private bool TryAim(ControllerHand hand, out Pose aim)
        {
            aim = default;
            if (!_trackingOrigin) return false;
            var controller = hand == ControllerHand.Left ? XRController.leftHand : XRController.rightHand;
            var position = controller?.TryGetChildControl<Vector3Control>("pointerPosition");
            var rotation = controller?.TryGetChildControl<QuaternionControl>("pointerRotation");
            if (position == null || rotation == null || !controller.isTracked.isPressed) return false;
            aim = new Pose(_trackingOrigin.TransformPoint(position.ReadValue()), _trackingOrigin.rotation * rotation.ReadValue());
            return true;
        }
        private bool Candidate(ControllerHand hand, out Pose aim, out bool near, out float distance)
        {
            near = false; distance = 0;
            if (!TryAim(hand, out aim)) return false;
            var grip = _anchors.For(hand).position;
            // Transform-space checks also work immediately after repositioning, before Physics syncs colliders.
            var localGrip = _handleRect.InverseTransformPoint(grip);
            var halfSize = _handleCollider.size * 0.5f;
            var closest = new Vector3(Mathf.Clamp(localGrip.x, -halfSize.x, halfSize.x),
                Mathf.Clamp(localGrip.y, -halfSize.y, halfSize.y), Mathf.Clamp(localGrip.z, -halfSize.z, halfSize.z));
            if (Vector3.Distance(grip, _handleRect.TransformPoint(closest)) <= _nearGrabDistance)
            { near = true; return true; }
            var ray = new Ray(aim.position, aim.rotation * Vector3.forward);
            var plane = new Plane(_handleRect.forward, _handleRect.position);
            if (!plane.Raycast(ray, out distance) || distance > _maxGrabDistance) return false;
            var point = _handleRect.InverseTransformPoint(ray.GetPoint(distance));
            return Mathf.Abs(point.x) <= halfSize.x && Mathf.Abs(point.y) <= halfSize.y;
        }
        private Pose GrabPose(Pose aim) => _nearGrab
            ? new Pose(_anchors.For(_hand).position, _anchors.For(_hand).rotation)
            : new Pose(aim.position + aim.rotation * Vector3.forward * _grabDistance, aim.rotation);

        private void BeginGrab(ControllerHand hand, Pose aim, bool near, float distance)
        {
            _hand = hand; _nearGrab = near; _grabDistance = distance;
            _lease = _capture.Capture();
            _lastPose = GrabPose(aim);
            _grabbed = true;
            Send(PointerEventType.Hover);
            Send(PointerEventType.Select);
            Tint(true);
            _events.Publish(new WorkspaceGrabChanged(true, _hand));
        }
        private void Send(PointerEventType type) => _grabbable.ProcessPointerEvent(new PointerEvent(PointerId, type, _lastPose));
        private void EndGrab(bool cancelled)
        {
            if (_grabbed)
            {
                _grabbed = false;
                try
                {
                    if (_grabbable)
                    {
                        Send(cancelled ? PointerEventType.Cancel : PointerEventType.Unselect);
                        if (!cancelled) Send(PointerEventType.Unhover);
                    }
                }
                finally
                {
                    ReleaseCapture();
                    _events?.Publish(new WorkspaceGrabChanged(false, _hand));
                }
            }
            else ReleaseCapture();
            Tint(false);
        }
        private void ReleaseCapture()
        {
            var lease = _lease; _lease = null; _recentering = false;
            lease?.Dispose();
        }
        [ContextMenu("Place In Front Of Viewer")]
        public void Recenter()
        {
            if (_anchors == null || _grabbed) return;
            var forward = Vector3.ProjectOnPlane(_anchors.Viewer.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.ProjectOnPlane(_anchors.Viewer.up, Vector3.up);
            forward.Normalize();
            transform.SetPositionAndRotation(_anchors.Viewer.position + forward * _initialDistance - Vector3.up * _heightBelowEyes,
                Quaternion.LookRotation(forward, Vector3.up));
        }
        private void Layout()
        {
            if (!_backplate || _content == null) return;
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var content in _content)
            {
                if (!content || !content.gameObject.activeInHierarchy) continue;
                Include(content, ref min, ref max);
                // Includes expandable child panels (tutorial), without including overflowing/clipped text descendants.
                foreach (Transform child in content)
                    if (child is RectTransform rect && child.gameObject.activeInHierarchy) Include(rect, ref min, ref max);
            }
            if (float.IsInfinity(min.x)) return;
            var bounds = Rect.MinMaxRect(min.x - 24, min.y - 72, max.x + 24, max.y + 24);
            if (_hasBounds && Vector2.SqrMagnitude(bounds.min - _lastBounds.min) < 0.01f
                && Vector2.SqrMagnitude(bounds.max - _lastBounds.max) < 0.01f) return;
            _lastBounds = bounds; _hasBounds = true;
            _backplateRect.anchoredPosition = bounds.center;
            _backplateRect.sizeDelta = bounds.size;
            _handleRect.anchoredPosition = new Vector2(bounds.center.x, bounds.yMin + 30);
        }
        private void Include(RectTransform rect, ref Vector2 min, ref Vector2 max)
        {
            rect.GetWorldCorners(_corners);
            foreach (var corner in _corners)
            {
                var point = (Vector2)transform.InverseTransformPoint(corner);
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
        }
        private static WorkspaceSurfaceGraphic Surface(string name, Transform parent, Color colour)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(WorkspaceSurfaceGraphic));
            obj.layer = parent.gameObject.layer; obj.transform.SetParent(parent, false);
            var graphic = obj.GetComponent<WorkspaceSurfaceGraphic>();
            graphic.color = colour; graphic.raycastTarget = false;
            return graphic;
        }
        private void Tint(bool hover)
        { if (_handle) _handle.color = hover ? new Color(0.78f, 0.66f, 0.95f) : new Color(0.46f, 0.38f, 0.59f); }
        private void ResetEdges() { _leftReady = _rightReady = _recenterReady = false; }
        private void OnDisable()
        {
            EndGrab(true); ResetEdges();
            if (_subscribed) _capture.Changed -= OnCaptureChanged;
            _subscribed = false;
            if (_ui) _ui.interactable = _originalInteractable;
            if (_backplate) _backplate.gameObject.SetActive(false);
            if (_handle) _handle.gameObject.SetActive(false);
        }
        private void OnApplicationPause(bool paused)
        { _paused = paused; if (paused) { EndGrab(true); ResetEdges(); } }
        private void OnDestroy()
        {
            if (_grabbable) Destroy(_grabbable.gameObject);
            if (_backplate) Destroy(_backplate.gameObject);
            if (_handle) Destroy(_handle.gameObject);
        }
    }
}

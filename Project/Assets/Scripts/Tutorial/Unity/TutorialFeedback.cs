using SectorMenu.Unity;
using SectorMenu.Domain;
using UnityEngine;
using UnityEngine.XR;
using VRTutorial.Domain;
using Zenject;

namespace VRTutorial.Unity
{
    /// <summary>Optional attention channel. Never changes a ring's real selection colour.</summary>
    public sealed class TutorialFeedback : MonoBehaviour
    {
        [SerializeField] private RectTransform _textField;
        [SerializeField] private RectTransform _modeSwitch;
        [SerializeField] private Transform _worldParent;
        private ControllerMenuAnchors _anchors;
        private IControllerInput _controllers;
        private TutorialFocus _focus;
        private TutorialFocusGraphic _textFrame, _modeFrame, _leftHalo, _rightHalo;
        private InputDevice _leftDevice, _rightDevice;
        private float _leftUntil, _rightUntil;
        [Inject] public void Construct(ControllerMenuAnchors anchors, IControllerInput controllers)
        { _anchors = anchors; _controllers = controllers; }

        public void Show(TutorialFocus focus, bool vibrate)
        {
            Clear();
            _focus = focus;
            if (focus == TutorialFocus.TextField && _textField) EnableFrame(ref _textFrame, _textField);
            if (focus == TutorialFocus.ModeSwitch && _modeSwitch) EnableFrame(ref _modeFrame, _modeSwitch);
            if (focus == TutorialFocus.LeftHand || focus == TutorialFocus.BothHands)
            {
                EnableHalo(ref _leftHalo);
                if (vibrate) Pulse(XRNode.LeftHand, out _leftDevice, out _leftUntil);
            }
            if (focus == TutorialFocus.RightHand || focus == TutorialFocus.BothHands)
            {
                EnableHalo(ref _rightHalo);
                if (vibrate) Pulse(XRNode.RightHand, out _rightDevice, out _rightUntil);
            }
        }
        public void Clear()
        {
            _focus = TutorialFocus.None;
            foreach (var graphic in new[] { _textFrame, _modeFrame, _leftHalo, _rightHalo })
                if (graphic) graphic.gameObject.SetActive(false);
            if (_leftDevice.isValid && Time.unscaledTime < _leftUntil) _leftDevice.StopHaptics();
            if (_rightDevice.isValid && Time.unscaledTime < _rightUntil) _rightDevice.StopHaptics();
            _leftUntil = _rightUntil = 0;
        }
        private static void Pulse(XRNode node, out InputDevice device, out float until)
        {
            device = InputDevices.GetDeviceAtXRNode(node);
            until = 0;
            if (device.isValid && device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse
                && device.SendHapticImpulse(0, 0.18f, 0.07f)) until = Time.unscaledTime + 0.07f;
        }
        private void EnableFrame(ref TutorialFocusGraphic frame, RectTransform target)
        {
            if (!frame)
            {
                var obj = new GameObject("Tutorial Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(TutorialFocusGraphic));
                obj.layer = 5;
                obj.transform.SetParent(target, false);
                var rect = (RectTransform)obj.transform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(-7, -7); rect.offsetMax = new Vector2(7, 7);
                rect.localPosition += new Vector3(0, 0, -0.2f);
                frame = obj.GetComponent<TutorialFocusGraphic>();
                frame.raycastTarget = false;
            }
            frame.gameObject.SetActive(true);
        }
        private void EnableHalo(ref TutorialFocusGraphic halo)
        {
            if (!halo)
            {
                var obj = new GameObject("Tutorial Hand Halo", typeof(RectTransform), typeof(Canvas), typeof(TutorialFocusGraphic));
                obj.layer = 5;
                obj.transform.SetParent(_worldParent, false);
                obj.transform.localScale = Vector3.one * 0.001f;
                ((RectTransform)obj.transform).sizeDelta = new Vector2(100, 100);
                obj.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                halo = obj.GetComponent<TutorialFocusGraphic>();
                halo.Circle = true; halo.raycastTarget = false;
            }
            halo.gameObject.SetActive(true);
        }
        private void Update()
        {
            if (_focus == TutorialFocus.None) return;
            var tint = new Color(1f, 0.79f, 0.35f, 0.35f + 0.25f * (Mathf.Sin(Time.unscaledTime * 4f) * 0.5f + 0.5f));
            if (_textFrame && _textFrame.gameObject.activeSelf) _textFrame.color = tint;
            if (_modeFrame && _modeFrame.gameObject.activeSelf) _modeFrame.color = tint;
            if (_leftHalo && _leftHalo.gameObject.activeSelf) _leftHalo.color = tint;
            if (_rightHalo && _rightHalo.gameObject.activeSelf) _rightHalo.color = tint;
        }
        private void LateUpdate() => Position();
        [BeforeRenderOrder(110)] private void Position()
        {
            if (_anchors == null || _focus == TutorialFocus.None) return;
            Place(_leftHalo, _anchors.Left, ControllerHand.Left); Place(_rightHalo, _anchors.Right, ControllerHand.Right);
        }
        private void Place(TutorialFocusGraphic halo, Transform anchor, ControllerHand hand)
        {
            if (!halo || !halo.gameObject.activeSelf || !anchor || !_anchors.Viewer) return;
            var tracked = _controllers != null && _controllers.TryReadController(hand, out _);
            halo.GetComponent<Canvas>().enabled = tracked;
            if (!tracked) return;
            var position = anchor.position + Vector3.up * 0.055f;
            var direction = position - _anchors.Viewer.position;
            if (direction.sqrMagnitude > 0.0001f)
                halo.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction, _anchors.Viewer.up));
        }
        private void OnEnable() => Application.onBeforeRender += Position;
        private void OnDisable() { Application.onBeforeRender -= Position; Clear(); }
        private void OnDestroy()
        {
            Clear();
            foreach (var graphic in new[] { _textFrame, _modeFrame, _leftHalo, _rightHalo })
                if (graphic) Destroy(graphic.gameObject);
        }
    }
}

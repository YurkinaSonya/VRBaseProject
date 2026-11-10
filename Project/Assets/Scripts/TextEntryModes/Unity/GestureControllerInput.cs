using SectorMenu.Domain;
using SectorMenu.Unity;
using TextEntryModes.Domain;
using UnityEngine;
using VRTextInput.Domain;
using Zenject;

namespace TextEntryModes.Unity
{
    [RequireComponent(typeof(SectorRingView), typeof(GestureRingIndicator))]
    public sealed class GestureControllerInput : MonoBehaviour
    {
        [SerializeField] private ControllerHand _hand;
        [SerializeField] private GestureInputProfile _profile;
        [SerializeField] private SectorRingView _view;
        [SerializeField] private GestureRingIndicator _indicator;
        private ISectorSelectionFactory _factory;
        private IControllerInput _controller;
        private IHandTextInput _textInput;
        private IShiftModifier _shift;
        private ControllerMenuAnchors _anchors;
        private ISectorSelection[] _sessions;
        private TextSymbol[][] _symbols;
        private string[][] _labels;
        private ISectorSelection _selection;
        private GestureRingSelection _pose;
        private RingPosition _position;
        private bool _subscribed;
        private float _releaseSquared;
        private Quaternion _neutralOffset;
        public GestureInputProfile Profile => _profile;
        public ControllerHand Hand => _hand;
        public ISectorSelection Selection => _selection;
        public GestureRingSelection PoseSelection => _pose;

        [Inject]
        public void Construct(ISectorSelectionFactory factory, IControllerInput controller, IHandTextInput textInput,
            IShiftModifier shift, ControllerMenuAnchors anchors)
        {
            if (_subscribed) { _shift.Changed -= OnShift; _subscribed = false; }
            _factory = factory;
            _controller = controller;
            _textInput = textInput;
            _shift = shift;
            _anchors = anchors;
            if (isActiveAndEnabled) Subscribe();
        }

        private void Start()
        {
            string error = null;
            if (!_view || !_indicator || !_profile || !_profile.TryValidate(out error) || _factory == null)
            {
                Debug.LogError($"{name}: {error ?? "Assign gesture views, profile and injected dependencies."}", this);
                enabled = false;
                return;
            }
            _symbols = new TextSymbol[4][];
            _labels = new string[4][];
            _sessions = new ISectorSelection[4];
            for (var i = 0; i < 4; ++i)
            {
                _symbols[i] = _profile.For(_hand).Ring((RingPosition)i).CreateSymbols();
                _labels[i] = new string[_symbols[i].Length];
                _sessions[i] = _profile.CreateSelection(_factory, _symbols[i].Length);
            }
            _pose = _profile.CreatePoseSelection();
            _releaseSquared = _profile.ReleaseRadius * _profile.ReleaseRadius;
            _neutralOffset = _profile.For(_hand).NeutralOffset;
            _indicator.Bind(_anchors.For(_hand), _anchors.Viewer);
            BindPosition(RingPosition.Center);
        }

        private void Update()
        {
            if (_sessions == null) return;
            if (!_view.isActiveAndEnabled || !_controller.TryReadController(_hand, out var sample))
            {
                Cancel();
                return;
            }
            _indicator.SetAvailable(true);
            // Cancel every pose's session, so changing pose cannot bypass the neutral lock.
            if (sample.CancelHeld)
                foreach (var session in _sessions) session.Reset();
            // Keep idle sessions armed by genuine neutral samples, without ever feeding them a gesture.
            else if (sample.Stick.sqrMagnitude <= _releaseSquared)
                foreach (var session in _sessions)
                    if (!session.State.IsOpen) session.Update(sample.Stick.x, sample.Stick.y);
            if (!_selection.State.IsOpen)
            {
                var rotation = _anchors.For(_hand).rotation * _neutralOffset;
                _pose.Update(Vector3.Dot(rotation * Vector3.up, Vector3.up),
                    Vector3.Dot(rotation * Vector3.right, Vector3.up),
                    Vector3.Dot(rotation * Vector3.forward, Vector3.up), Time.unscaledDeltaTime);
                if (_pose.Position != _position) BindPosition(_pose.Position);
            }
            // The pose/layout stays latched until release, including the commit callback.
            _selection.Update(sample.Stick.x, sample.Stick.y, sample.CancelHeld);
        }

        private void BindPosition(RingPosition position)
        {
            if (_selection != null)
            {
                _selection.Committed -= Commit;
                _selection.StateChanged -= OnSelectionState;
            }
            _position = position;
            _selection = _sessions[(int)position];
            _selection.Committed += Commit;
            _selection.StateChanged += OnSelectionState;
            RefreshLabels();
            _view.Bind(_selection, _labels[(int)position], _anchors.For(_hand), _anchors.Viewer);
            _indicator.SetSelected(position);
            _indicator.SetRingOpen(_selection.State.IsOpen);
        }

        private void OnSelectionState(SectorSelectionState state) => _indicator.SetRingOpen(state.IsOpen);

        private void Commit(int index) => _textInput.Type(_hand, _symbols[(int)_position][index]);

        private void RefreshLabels()
        {
            var symbols = _symbols[(int)_position];
            var labels = _labels[(int)_position];
            for (var i = 0; i < labels.Length; ++i) labels[i] = _textInput.Resolve(_hand, symbols[i]).Value;
            _indicator.SetSymbols(labels);
        }

        private void OnShift(ControllerHand hand, bool held)
        {
            if (hand != _hand || _sessions == null) return;
            RefreshLabels();
            _view.SetLabels(_labels[(int)_position]);
        }

        private void Subscribe()
        {
            if (_subscribed || _shift == null) return;
            _shift.Changed += OnShift;
            _subscribed = true;
        }

        private void OnEnable()
        {
            Subscribe();
            if (_sessions == null) return;
            Cancel();
            BindPosition(RingPosition.Center);
        }

        private void OnDisable()
        {
            if (_subscribed) _shift.Changed -= OnShift;
            _subscribed = false;
            Cancel();
        }

        private void Cancel()
        {
            if (_sessions == null) return;
            foreach (var session in _sessions) session?.Reset();
            _pose?.Reset();
            _indicator.SetSelected(RingPosition.Center);
            _indicator.SetAvailable(false);
        }

        private void OnApplicationPause(bool paused) { if (paused) Cancel(); }
        private void OnDestroy()
        {
            if (_selection != null)
            {
                _selection.Committed -= Commit;
                _selection.StateChanged -= OnSelectionState;
            }
            if (_view) _view.Unbind();
        }
    }
}

using SectorMenu.Domain;
using SectorMenu.Unity;
using TextEntryModes.Domain;
using UnityEngine;
using VRTextInput.Domain;
using Zenject;

namespace TextEntryModes.Unity
{
    /// <summary>Scene adapter for a single coordinated two-hand domain session.</summary>
    public sealed class CoupledControllerInput : MonoBehaviour
    {
        [SerializeField] private CoupledInputProfile _profile;
        [SerializeField] private SectorRingView _leftRing;
        [SerializeField] private SectorRingView _rightRing;
        [SerializeField] private ControllerLayoutCue _leftCue;
        [SerializeField] private ControllerLayoutCue _rightCue;
        private ICoupledInputSessionFactory _factory;
        private IControllerInput _controllers;
        private ControllerMenuAnchors _anchors;
        private IHandTextInput _textInput;
        private IShiftModifier _shift;
        private CoupledInputSession _session;
        private TextSymbol[][] _symbols;
        private string[][] _labels;
        private string[] _badges;
        private Color[] _accents;
        private ISectorSelection _boundRight;
        private int _renderedGroup = -1;
        private bool _renderedShift;
        private bool _subscribed;
        public CoupledInputProfile Profile => _profile;
        public CoupledInputSession Session => _session;

        [Inject]
        public void Construct(ICoupledInputSessionFactory factory, IControllerInput controllers,
            ControllerMenuAnchors anchors, IHandTextInput textInput, IShiftModifier shift)
        {
            Unsubscribe();
            _factory = factory; _controllers = controllers; _anchors = anchors; _textInput = textInput; _shift = shift;
            if (isActiveAndEnabled) Subscribe();
        }
        private void Start()
        {
            string error = null;
            if (!_profile || !_profile.TryValidate(out error) || !_leftRing || !_rightRing || !_leftCue || !_rightCue || _factory == null)
            {
                Debug.LogError($"{name}: {error ?? "Configure coupled input views, profile and injected dependencies."}", this);
                enabled = false;
                return;
            }
            _symbols = new TextSymbol[_profile.Count][];
            _labels = new string[_profile.Count][];
            var counts = new int[_profile.Count];
            _badges = new string[_profile.Count];
            _accents = new Color[_profile.Count];
            for (var i = 0; i < counts.Length; ++i)
            {
                _symbols[i] = _profile.Layout(i).CreateSymbols();
                counts[i] = _symbols[i].Length;
                _labels[i] = new string[counts[i]];
                _badges[i] = _profile.Layout(i).Badge;
                _accents[i] = _profile.Layout(i).Accent;
            }
            _session = _profile.CreateSession(_factory, counts);
            _leftCue.Bind(_anchors.Left, _anchors.Viewer);
            _rightCue.Bind(_anchors.Right, _anchors.Viewer);
            _leftRing.Bind(_session.LayoutSelection, _badges, _anchors.Left, _anchors.Viewer);
            Subscribe();
            Render();
        }
        private void Update()
        {
            if (_session == null) return;
            _session.Update(Read(ControllerHand.Left, _leftRing), Read(ControllerHand.Right, _rightRing));
        }
        private SectorControlSample Read(ControllerHand hand, SectorRingView view)
        {
            if (!view || !view.isActiveAndEnabled || !_controllers.TryReadController(hand, out var sample)) return default;
            return new SectorControlSample(sample.Stick.x, sample.Stick.y, sample.CancelHeld);
        }
        private void Commit(CoupledSymbolChoice choice)
            => _textInput.Type(ControllerHand.Right, _symbols[choice.Layout][choice.Symbol]);

        private void Render()
        {
            if (_session == null) return;
            var left = _session.PreviewLayout;
            var right = _session.SymbolLayout;
            _leftRing.SetHighlightColor(_accents[left]);
            _rightRing.SetHighlightColor(_accents[right]);
            _leftCue.SetGroup(_badges[left], _accents[left]);
            _rightCue.SetGroup(_badges[right], _accents[right]);
            var shift = _shift.IsHeld(ControllerHand.Right);
            if (_boundRight != _session.SymbolSelection || _renderedGroup != _session.SymbolLayout || _renderedShift != shift)
            {
                var symbols = _symbols[_session.SymbolLayout];
                var labels = _labels[_session.SymbolLayout];
                for (var i = 0; i < symbols.Length; ++i) labels[i] = _textInput.Resolve(ControllerHand.Right, symbols[i]).Value;
                if (_boundRight != _session.SymbolSelection)
                {
                    _boundRight = _session.SymbolSelection;
                    _rightRing.Bind(_boundRight, labels, _anchors.Right, _anchors.Viewer);
                }
                else _rightRing.SetLabels(labels);
                _rightCue.SetSymbols(labels);
                _renderedGroup = _session.SymbolLayout;
                _renderedShift = shift;
            }
            _rightCue.SetRingOpen(_session.SymbolSelection.State.IsOpen);
            _leftCue.SetAvailable(_session.LeftAvailable);
            _rightCue.SetAvailable(_session.RightAvailable);
        }
        private void OnShift(ControllerHand hand, bool held) { if (hand == ControllerHand.Right) Render(); }
        private void Subscribe()
        {
            if (_subscribed || _session == null || _shift == null) return;
            _session.Changed += Render;
            _session.SymbolCommitted += Commit;
            _shift.Changed += OnShift;
            _subscribed = true;
        }
        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _session.Changed -= Render;
            _session.SymbolCommitted -= Commit;
            _shift.Changed -= OnShift;
            _subscribed = false;
        }
        private void OnEnable()
        {
            if (_session == null) return;
            _session.Reset();
            Subscribe();
            Render();
        }
        private void OnDisable()
        {
            Unsubscribe();
            _session?.Reset();
            if (_leftCue) _leftCue.SetAvailable(false);
            if (_rightCue) _rightCue.SetAvailable(false);
        }
        private void OnApplicationPause(bool paused) { if (paused) _session?.Reset(); }
        private void OnDestroy()
        {
            Unsubscribe();
            _session?.Dispose();
            if (_leftRing) _leftRing.Unbind();
            if (_rightRing) _rightRing.Unbind();
        }
    }
}

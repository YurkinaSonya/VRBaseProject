using System;
using System.Collections.Generic;
using SectorMenu.Domain;
using SectorMenu.Unity;
using TextEntryModes.Domain;
using TextEntryModes.Unity;
using UnityEngine;
using VRTextInput.Domain;
using VRTutorial.Domain;
using Zenject;

namespace VRTutorial.Unity
{
    public sealed class TutorialModeCatalog
    {
        public IReadOnlyList<InputModeRoot> Roots { get; }
        public TutorialModeCatalog(InputModeRoot[] roots)
        {
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            Roots = Array.AsReadOnly((InputModeRoot[])roots.Clone());
        }
    }

    /// <summary>Optional observer. Binds existing model events; does not execute or change input.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class TutorialObservationBridge : MonoBehaviour
    {
        private IInputModeSwitcher _modes;
        private IShiftModifier _shift;
        private IEventSubscriber _events;
        private IControllerInput _controllers;
        private IReadOnlyList<InputModeRoot> _roots;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<GestureBinding> _gestures = new List<GestureBinding>();
        private CoupledControllerInput _coupledDriver;
        private CoupledInputSession _coupled;
        private RingBinding _layoutRing;
        private RingBinding _symbolRing;
        private int _layout;
        private bool _listening;
        private string _lastMode;
        public event Action<TutorialObservation> Observed;
        private string Mode => _modes.Modes[_modes.SelectedIndex].Id;

        [Inject]
        public void Construct(IInputModeSwitcher modes, IShiftModifier shift, IEventSubscriber events,
            IControllerInput controllers, TutorialModeCatalog roots)
        {
            End();
            _modes = modes; _shift = shift; _events = events; _controllers = controllers; _roots = roots.Roots;
            if (isActiveAndEnabled) Begin();
        }
        private void OnEnable() { if (_modes != null) Begin(); }
        private void OnDisable() => End();
        private void Begin()
        {
            if (_listening) return;
            _listening = true;
            _lastMode = Mode;
            foreach (var root in _roots)
            {
                foreach (var driver in root.GetComponentsInChildren<GestureControllerInput>(true))
                    _gestures.Add(new GestureBinding(this, driver));
                var coupled = root.GetComponentInChildren<CoupledControllerInput>(true);
                if (coupled) _coupledDriver = coupled;
            }
            _layoutRing = new RingBinding(this, ControllerHand.Left, () => _coupledDriver && _coupledDriver.isActiveAndEnabled);
            _symbolRing = new RingBinding(this, ControllerHand.Right, () => _coupledDriver && _coupledDriver.isActiveAndEnabled);
            _subscriptions.Add(_events.Subscribe<SymbolTyped>(e => Emit(TutorialGoal.SymbolsTyped, text: e.Symbol.Value)));
            _subscriptions.Add(_events.Subscribe<TextEditRequested>(e =>
            {
                if (e.Operation == TextEditOperation.Backspace) Emit(TutorialGoal.Backspace);
                else if (e.Operation == TextEditOperation.Clear) Emit(TutorialGoal.Clear);
            }));
            _modes.Changed += OnMode;
            _shift.Changed += OnShift;
            Refresh();
        }
        private void End()
        {
            if (!_listening) return;
            _listening = false;
            _modes.Changed -= OnMode;
            _shift.Changed -= OnShift;
            foreach (var token in _subscriptions) token.Dispose();
            _subscriptions.Clear();
            foreach (var binding in _gestures) binding.Dispose();
            _gestures.Clear();
            if (_coupled != null) _coupled.Changed -= OnCoupled;
            _coupled = null;
            _coupledDriver = null;
            _layoutRing?.Dispose(); _symbolRing?.Dispose();
            _layoutRing = _symbolRing = null;
        }
        private void Update() => Refresh();
        private void Refresh()
        {
            if (!_listening) return;
            foreach (var binding in _gestures) binding.Refresh();
            var next = _coupledDriver && _coupledDriver.isActiveAndEnabled ? _coupledDriver.Session : null;
            if (next != _coupled)
            {
                if (_coupled != null) _coupled.Changed -= OnCoupled;
                _coupled = next;
                if (_coupled != null) { _layout = _coupled.PreviewLayout; _coupled.Changed += OnCoupled; }
            }
            _layoutRing?.Bind(_coupled?.LayoutSelection);
            _symbolRing?.Bind(_coupled?.SymbolSelection);
        }
        private void OnCoupled()
        {
            if (_coupled == null) return;
            if (_layout != _coupled.PreviewLayout)
            {
                _layout = _coupled.PreviewLayout;
                if (_coupledDriver && _coupledDriver.isActiveAndEnabled) Emit(TutorialGoal.LayoutChanged, ControllerHand.Left);
            }
            _symbolRing.Bind(_coupled.SymbolSelection);
        }
        private void OnMode()
        {
            var changed = _lastMode != Mode;
            _lastMode = Mode;
            Refresh();
            if (_modes.IsRunning) Emit(TutorialGoal.ModeSelected, snapshot: !changed);
        }
        private void OnShift(ControllerHand hand, bool held) { if (held) Emit(TutorialGoal.ShiftHeld, hand); }
        private void Emit(TutorialGoal kind, ControllerHand hand = ControllerHand.Right, string text = null,
            RingPosition pose = RingPosition.Center, bool snapshot = false)
        {
            if (_listening && _modes.IsRunning)
                Observed?.Invoke(new TutorialObservation(kind, Mode, hand, text, pose, snapshot));
        }
        public void CaptureCurrent()
        {
            Refresh();
            Emit(TutorialGoal.ModeSelected, snapshot: true);
            foreach (var binding in _gestures) binding.Capture();
            _layoutRing?.Capture(); _symbolRing?.Capture();
            foreach (var hand in new[] { ControllerHand.Left, ControllerHand.Right })
                if (_shift.IsHeld(hand)) Emit(TutorialGoal.ShiftHeld, hand, snapshot: true);
        }

        private sealed class RingBinding : IDisposable
        {
            private readonly TutorialObservationBridge _owner;
            private readonly ControllerHand _hand;
            private readonly Func<bool> _active;
            private ISectorSelection _selection;
            private bool _open;
            public RingBinding(TutorialObservationBridge owner, ControllerHand hand, Func<bool> active)
            { _owner = owner; _hand = hand; _active = active; }
            public void Bind(ISectorSelection selection)
            {
                if (_selection == selection) return;
                var hadSource = _selection != null;
                Dispose();
                _selection = selection;
                if (_selection == null) return;
                _selection.StateChanged += OnState;
                _selection.Committed += OnCommit;
                _open = _selection.State.IsOpen;
                if (_open && _active()) _owner.Emit(TutorialGoal.RingOpened, _hand, snapshot: !hadSource);
            }
            private void OnState(SectorSelectionState state)
            {
                if (_active())
                {
                    if (state.IsOpen && !_open) _owner.Emit(TutorialGoal.RingOpened, _hand);
                    else if (!state.IsOpen && _open && _owner._controllers.TryReadController(_hand, out var sample) && sample.CancelHeld)
                        _owner.Emit(TutorialGoal.RingCancelled, _hand);
                }
                _open = state.IsOpen;
            }
            private void OnCommit(int index) { if (_active()) _owner.Emit(TutorialGoal.RingConfirmed, _hand); }
            public void Capture() { if (_active() && _selection != null && _selection.State.IsOpen) _owner.Emit(TutorialGoal.RingOpened, _hand, snapshot: true); }
            public void Dispose()
            {
                if (_selection != null) { _selection.StateChanged -= OnState; _selection.Committed -= OnCommit; }
                _selection = null; _open = false;
            }
        }
        private sealed class GestureBinding : IDisposable
        {
            private readonly TutorialObservationBridge _owner;
            private readonly GestureControllerInput _driver;
            private readonly RingBinding _ring;
            private GestureRingSelection _pose;
            public GestureBinding(TutorialObservationBridge owner, GestureControllerInput driver)
            { _owner = owner; _driver = driver; _ring = new RingBinding(owner, driver.Hand, () => driver && driver.isActiveAndEnabled); }
            public void Refresh()
            {
                var active = _driver && _driver.isActiveAndEnabled;
                _ring.Bind(active ? _driver.Selection : null);
                var next = active ? _driver.PoseSelection : null;
                if (next == _pose) return;
                if (_pose != null) _pose.Changed -= OnPose;
                _pose = next;
                if (_pose != null) _pose.Changed += OnPose;
            }
            private void OnPose(RingPosition pose)
            {
                if (_driver && _driver.isActiveAndEnabled) _owner.Emit(TutorialGoal.GesturePosition, _driver.Hand, pose: pose);
            }
            public void Capture()
            {
                _ring.Capture();
                if (_pose != null) _owner.Emit(TutorialGoal.GesturePosition, _driver.Hand, pose: _pose.Position, snapshot: true);
            }
            public void Dispose() { _ring.Dispose(); if (_pose != null) _pose.Changed -= OnPose; _pose = null; }
        }
    }
}

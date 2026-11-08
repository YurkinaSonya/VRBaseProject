using System;
using SectorMenu.Domain;
using UnityEngine;
using Zenject;

namespace SectorMenu.Unity
{
    [Serializable]
    public sealed class SectorSlot
    {
        [SerializeField] private string _label;
        [SerializeField, SectorAction] private MonoBehaviour _action;
        public string Label => _label;
        public ISectorAction Action => _action as ISectorAction;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class SectorActionAttribute : PropertyAttribute { }

    [RequireComponent(typeof(SectorRingView))]
    public sealed class ControllerSectorMenu : MonoBehaviour
    {
        [SerializeField] private ControllerHand _hand;
        [SerializeField] private SectorSlot[] _sectors;
        [SerializeField] private SectorRingView _view;
        [SerializeField, Range(0.05f, 1f)] private float _activationRadius = 0.25f;
        [SerializeField, Range(0.01f, 0.5f)] private float _releaseRadius = 0.12f;
        [SerializeField, Range(0f, 10f)] private float _hysteresisDegrees = 4f;

        private ISectorSelectionFactory _factory;
        private IControllerInput _input;
        private ControllerMenuAnchors _anchors;
        private ISectorSelection _selection;

        public ControllerHand Hand => _hand;
        public int SectorCount => _sectors?.Length ?? 0;

        [Inject]
        public void Construct(ISectorSelectionFactory factory, IControllerInput input, ControllerMenuAnchors anchors)
        {
            _factory = factory;
            _input = input;
            _anchors = anchors;
        }

        private void Start()
        {
            string error = null;
            if (_factory == null || _input == null || _anchors == null || !TryValidate(out error))
            {
                Debug.LogError($"{name}: {error ?? "Sector menu dependencies were not injected."}", this);
                enabled = false;
                return;
            }
            _selection = _factory.Create(_sectors.Length, _activationRadius, _releaseRadius, _hysteresisDegrees);
            var labels = new string[_sectors.Length];
            for (var i = 0; i < labels.Length; ++i) labels[i] = _sectors[i].Label;
            _view.Bind(_selection, labels, _anchors.For(_hand), _anchors.Viewer);
            _selection.Committed += Execute;
        }

        private void Update()
        {
            if (_selection == null) return;
            if (!_view || !_view.isActiveAndEnabled || !_input.TryReadController(_hand, out var sample))
            {
                _selection.Reset();
                return;
            }
            _selection.Update(sample.Stick.x, sample.Stick.y, sample.CancelHeld);
        }

        private void Execute(int index)
        {
            // A disabled action is a disabled sector; it cannot execute accidentally.
            if (_sectors[index].Action is MonoBehaviour component && component && component.isActiveAndEnabled)
                ((ISectorAction)component).Execute();
        }

        private void OnEnable() => _selection?.Reset();
        private void OnDisable() => _selection?.Reset();
        private void OnApplicationPause(bool paused) { if (paused) _selection?.Reset(); }

        private void OnDestroy()
        {
            if (_selection != null) _selection.Committed -= Execute;
            if (_view) _view.Unbind();
        }

        public bool TryValidate(out string error)
        {
            error = null;
            if (!_view) error = "Assign a SectorRingView.";
            else if (SectorCount < 1 || SectorCount > 64) error = "Use between 1 and 64 sectors.";
            else if (_releaseRadius < 0 || _releaseRadius >= _activationRadius || _activationRadius <= 0 || _activationRadius > 1
                || float.IsNaN(_activationRadius) || float.IsNaN(_releaseRadius)
                || float.IsNaN(_hysteresisDegrees) || _hysteresisDegrees < 0 || _hysteresisDegrees > 45)
                error = "Use finite thresholds: 0 <= release < activation <= 1, hysteresis 0..45 degrees.";
            else
                for (var i = 0; i < _sectors.Length; ++i)
                    if (_sectors[i] == null || _sectors[i].Action == null)
                    {
                        error = $"Sector {i} needs a component implementing ISectorAction.";
                        break;
                    }
            return error == null;
        }
    }
}

using TextEntryModes.Domain;
using UnityEngine;
using Zenject;

namespace TextEntryModes.Unity
{
    [DefaultExecutionOrder(-60)]
    public sealed class InputModesHost : MonoBehaviour
    {
        [SerializeField, Min(0)] private int _defaultMode;
        private IInputModeSwitcher _modes;
        private bool _started;
        private bool _resumeRequested;
        [Inject] public void Construct(IInputModeSwitcher modes) => _modes = modes;
        private void Start()
        {
            _modes.Select(_defaultMode);
            _started = true;
            _modes.Resume();
        }
        // Resume outside native OnEnable recursion, before the shared buttons and device Update methods.
        private void OnEnable() { if (_started) _resumeRequested = true; }
        private void Update()
        {
            if (!_resumeRequested) return;
            _resumeRequested = false;
            _modes.Resume();
        }
        private void OnDisable()
        {
            _resumeRequested = false;
            if (_started) _modes.Suspend();
        }
        private void OnApplicationPause(bool paused)
        {
            if (!_started) return;
            if (paused) { _resumeRequested = false; _modes.Suspend(); }
            else if (isActiveAndEnabled) _resumeRequested = true;
        }
    }
}

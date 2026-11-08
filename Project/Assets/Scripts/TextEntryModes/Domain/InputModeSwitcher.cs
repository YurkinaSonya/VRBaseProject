using System;
using System.Collections.Generic;

namespace TextEntryModes.Domain
{
    public readonly struct InputModeInfo
    {
        public string Id { get; }
        public string Label { get; }
        public InputModeInfo(string id, string label) { Id = id; Label = label; }
    }

    public interface IInputMode
    {
        InputModeInfo Info { get; }
        void Activate();
        void Deactivate();
    }

    public interface IInputModeSwitcher
    {
        IReadOnlyList<InputModeInfo> Modes { get; }
        int SelectedIndex { get; }
        bool IsRunning { get; }
        event Action Changed;
        void Select(int index);
        void Resume();
        void Suspend();
    }

    public sealed class InputModeSwitcher : IInputModeSwitcher
    {
        private readonly IInputMode[] _modes;
        public IReadOnlyList<InputModeInfo> Modes { get; }
        public int SelectedIndex { get; private set; }
        public bool IsRunning { get; private set; }
        public event Action Changed;

        public InputModeSwitcher(IReadOnlyList<IInputMode> modes)
        {
            if (modes == null || modes.Count == 0) throw new ArgumentException("Configure at least one input mode.", nameof(modes));
            _modes = new IInputMode[modes.Count];
            var infos = new InputModeInfo[modes.Count];
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < modes.Count; ++i)
            {
                _modes[i] = modes[i] ?? throw new ArgumentException("A mode is missing.", nameof(modes));
                infos[i] = modes[i].Info;
                if (string.IsNullOrWhiteSpace(infos[i].Id) || !ids.Add(infos[i].Id))
                    throw new ArgumentException("Mode IDs must be nonempty and unique.", nameof(modes));
            }
            Modes = Array.AsReadOnly(infos);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= _modes.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (index == SelectedIndex) return;
            var running = IsRunning;
            IsRunning = false;
            if (running)
            {
                try { _modes[SelectedIndex].Deactivate(); }
                catch { Changed?.Invoke(); throw; }
            }
            SelectedIndex = index;
            if (running) Resume(); else Changed?.Invoke();
        }

        public void Resume()
        {
            if (IsRunning) return;
            try
            {
                for (var i = 0; i < _modes.Length; ++i)
                    if (i != SelectedIndex) _modes[i].Deactivate();
                _modes[SelectedIndex].Activate();
                IsRunning = true;
            }
            catch
            {
                _modes[SelectedIndex].Deactivate();
                Changed?.Invoke();
                throw;
            }
            Changed?.Invoke();
        }

        public void Suspend()
        {
            if (!IsRunning) return;
            IsRunning = false;
            try { _modes[SelectedIndex].Deactivate(); }
            finally { Changed?.Invoke(); }
        }
    }
}

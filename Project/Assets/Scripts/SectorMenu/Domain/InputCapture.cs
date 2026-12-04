using System;

namespace SectorMenu.Domain
{
    public interface IInputCaptureState
    {
        bool IsCaptured { get; }
        event Action Changed;
    }

    public interface IInputCapture : IInputCaptureState
    {
        IDisposable Capture();
    }

    /// <summary>Scoped, nestable ownership of controller input. Releasing twice is harmless.</summary>
    public sealed class InputCapture : IInputCapture
    {
        private int _owners;
        public bool IsCaptured => _owners != 0;
        public event Action Changed;
        public IDisposable Capture()
        {
            ++_owners;
            if (_owners == 1) Changed?.Invoke();
            return new Lease(this);
        }
        private void Release()
        {
            if (--_owners == 0) Changed?.Invoke();
        }
        private sealed class Lease : IDisposable
        {
            private InputCapture _owner;
            public Lease(InputCapture owner) => _owner = owner;
            public void Dispose()
            {
                var owner = _owner;
                _owner = null;
                owner?.Release();
            }
        }
    }
}

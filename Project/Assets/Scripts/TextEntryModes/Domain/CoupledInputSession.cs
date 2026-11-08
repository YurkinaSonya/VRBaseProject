using System;
using System.Collections.Generic;
using SectorMenu.Domain;

namespace TextEntryModes.Domain
{
    public readonly struct SectorControlSample
    {
        public bool Available { get; }
        public double X { get; }
        public double Y { get; }
        public bool CancelHeld { get; }
        public SectorControlSample(double x, double y, bool cancelHeld = false)
        {
            Available = !double.IsNaN(x) && !double.IsInfinity(x) && !double.IsNaN(y) && !double.IsInfinity(y);
            X = x; Y = y; CancelHeld = cancelHeld;
        }
    }

    public readonly struct CoupledSymbolChoice
    {
        public int Layout { get; }
        public int Symbol { get; }
        public CoupledSymbolChoice(int layout, int symbol) { Layout = layout; Symbol = symbol; }
    }

    public interface ICoupledInputSessionFactory
    {
        CoupledInputSession Create(IReadOnlyList<int> symbolCounts, double activation, double release, double hysteresis);
    }

    public sealed class CoupledInputSessionFactory : ICoupledInputSessionFactory
    {
        private readonly ISectorSelectionFactory _selections;
        public CoupledInputSessionFactory(ISectorSelectionFactory selections) => _selections = selections;
        public CoupledInputSession Create(IReadOnlyList<int> symbolCounts, double activation, double release, double hysteresis)
            => new CoupledInputSession(_selections, symbolCounts, activation, release, hysteresis);
    }

    /// <summary>Owns dependency ordering and the right-hand snapshot; knows no symbols, views or XR SDK.</summary>
    public sealed class CoupledInputSession : IDisposable
    {
        private readonly ISectorSelection[] _symbols;
        private readonly double _releaseSquared;
        private bool _dirty;
        private bool _disposed;
        private int _generation;
        public ISectorSelection LayoutSelection { get; }
        public ISectorSelection SymbolSelection => _symbols[SymbolLayout];
        public int SelectedLayout { get; private set; }
        public int PreviewLayout { get; private set; }
        public int SymbolLayout { get; private set; }
        public bool LeftAvailable { get; private set; }
        public bool RightAvailable { get; private set; }
        public event Action Changed;
        public event Action<CoupledSymbolChoice> SymbolCommitted;

        public CoupledInputSession(ISectorSelectionFactory factory, IReadOnlyList<int> symbolCounts,
            double activation = 0.25, double release = 0.12, double hysteresis = 4)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            if (symbolCounts == null || symbolCounts.Count == 0) throw new ArgumentException("Configure layouts.", nameof(symbolCounts));
            LayoutSelection = factory.Create(symbolCounts.Count, activation, release, hysteresis);
            _symbols = new ISectorSelection[symbolCounts.Count];
            _releaseSquared = release * release;
            for (var i = 0; i < _symbols.Length; ++i)
            {
                _symbols[i] = factory.Create(symbolCounts[i], activation, release, hysteresis);
                _symbols[i].StateChanged += OnSymbolState;
                _symbols[i].Committed += OnSymbolCommit;
            }
            LayoutSelection.StateChanged += OnLayoutState;
            LayoutSelection.Committed += OnLayoutCommit;
        }

        public void Update(SectorControlSample left, SectorControlSample right)
        {
            if (_disposed) return;
            var generation = _generation;
            if (LeftAvailable != left.Available || RightAvailable != right.Available) _dirty = true;
            LeftAvailable = left.Available;
            RightAvailable = right.Available;
            if (left.Available) LayoutSelection.Update(left.X, left.Y, left.CancelHeld);
            else LayoutSelection.Reset();
            if (_generation != generation) return;

            if (!right.Available || right.CancelHeld)
                foreach (var session in _symbols) session.Reset();
            else if (right.X * right.X + right.Y * right.Y <= _releaseSquared)
                foreach (var session in _symbols)
                    if (!session.State.IsOpen) session.Update(right.X, right.Y);

            if (!SymbolSelection.State.IsOpen) FollowPreview();
            if (right.Available) SymbolSelection.Update(right.X, right.Y, right.CancelHeld);
            if (_generation != generation) return;
            // A closing state's callback must not rebind before its commit callback has used the old group.
            if (!SymbolSelection.State.IsOpen) FollowPreview();
            Publish();
        }

        private void FollowPreview()
        {
            if (SymbolLayout == PreviewLayout) return;
            SymbolLayout = PreviewLayout;
            _dirty = true;
        }

        private void OnLayoutState(SectorSelectionState state)
        {
            PreviewLayout = state.IsOpen ? state.SelectedIndex : SelectedLayout;
            _dirty = true;
        }
        private void OnLayoutCommit(int index)
        {
            SelectedLayout = PreviewLayout = index;
            _dirty = true;
        }
        private void OnSymbolState(SectorSelectionState state) => _dirty = true;
        private void OnSymbolCommit(int symbol)
            => SymbolCommitted?.Invoke(new CoupledSymbolChoice(SymbolLayout, symbol));

        public void Reset()
        {
            if (_disposed) return;
            ++_generation;
            LayoutSelection.Reset();
            foreach (var session in _symbols) session.Reset();
            SelectedLayout = PreviewLayout = SymbolLayout = 0;
            LeftAvailable = RightAvailable = false;
            _dirty = true;
            Publish();
        }
        private void Publish()
        {
            if (!_dirty) return;
            _dirty = false;
            Changed?.Invoke();
        }
        public void Dispose()
        {
            if (_disposed) return;
            Reset();
            _disposed = true;
            LayoutSelection.StateChanged -= OnLayoutState;
            LayoutSelection.Committed -= OnLayoutCommit;
            foreach (var session in _symbols)
            {
                session.StateChanged -= OnSymbolState;
                session.Committed -= OnSymbolCommit;
            }
            Changed = null;
            SymbolCommitted = null;
        }
    }
}

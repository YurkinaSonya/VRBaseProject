using System;
using SectorMenu.Domain;
using TextEntryModes.Domain;
using UnityEngine;
using VRTextInput.Domain;

namespace TextEntryModes.Unity
{
    [Serializable]
    public sealed class CoupledLayout
    {
        [SerializeField] private string _badge;
        [SerializeField] private Color _accent = new Color(0.6f, 0.46f, 0.82f, 1f);
        [SerializeField] private SymbolRing _ring;
        public string Badge => _badge;
        public Color Accent => _accent;
        public TextSymbol[] CreateSymbols() => _ring?.CreateSymbols()
            ?? throw new InvalidOperationException("Assign the layout's symbol ring.");
    }

    [CreateAssetMenu(menuName = "VR Text Input/Coupled Input Profile")]
    public sealed class CoupledInputProfile : ScriptableObject
    {
        [SerializeField] private CoupledLayout[] _layouts;
        [SerializeField, Range(0.05f, 1f)] private float _activationRadius = 0.25f;
        [SerializeField, Range(0.01f, 0.5f)] private float _releaseRadius = 0.12f;
        [SerializeField, Range(0f, 10f)] private float _sectorHysteresis = 4f;
        public int Count => _layouts?.Length ?? 0;
        public CoupledLayout Layout(int index) => _layouts[index];

        public CoupledInputSession CreateSession(ICoupledInputSessionFactory factory, int[] counts)
            => factory.Create(counts, _activationRadius, _releaseRadius, _sectorHysteresis);

        public bool TryValidate(out string error)
        {
            try
            {
                if (Count < 1 || Count > 64) throw new InvalidOperationException("Configure 1..64 layouts.");
                var counts = new int[Count];
                for (var i = 0; i < Count; ++i)
                {
                    if (_layouts[i] == null || string.IsNullOrWhiteSpace(_layouts[i].Badge))
                        throw new InvalidOperationException($"Layout {i} needs a short badge.");
                    counts[i] = _layouts[i].CreateSymbols().Length;
                }
                using (CreateSession(new CoupledInputSessionFactory(new SectorSelectionFactory()), counts)) { }
                error = null;
                return true;
            }
            catch (Exception exception) { error = exception.Message; return false; }
        }
    }
}

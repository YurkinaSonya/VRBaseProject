using UnityEngine;
using UnityEngine.UI;

namespace TextEntryModes.Unity
{
    /// <summary>Stable group badge above a hand; the symbol hand can also show the full ordered preview.</summary>
    public sealed class ControllerLayoutCue : MonoBehaviour
    {
        [SerializeField] private bool _showSymbols;
        [SerializeField] private float _heightAboveController = 0.2f;
        [SerializeField] private float _forwardOffset = 0.025f;
        private Transform _anchor;
        private Transform _viewer;
        private GameObject _surface;
        private Text _badge;
        private SymbolPreviewView _preview;
        private bool _available;

        public void Bind(Transform anchor, Transform viewer)
        {
            _anchor = anchor;
            _viewer = viewer;
            if (_surface) return;
            _surface = new GameObject("Layout Cue", typeof(RectTransform), typeof(Canvas));
            _surface.SetActive(false);
            _surface.layer = 5;
            _surface.transform.SetParent(transform, false);
            _surface.transform.localScale = Vector3.one * 0.0005f;
            ((RectTransform)_surface.transform).sizeDelta = new Vector2(360, 180);
            _surface.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var obj = new GameObject("Group Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            obj.layer = 5;
            obj.transform.SetParent(_surface.transform, false);
            ((RectTransform)obj.transform).sizeDelta = new Vector2(150, 38);
            _badge = obj.GetComponent<Text>();
            _badge.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _badge.fontSize = 30;
            _badge.alignment = TextAnchor.MiddleCenter;
            _badge.supportRichText = false;
            _badge.raycastTarget = false;
            if (_showSymbols) _preview = SymbolPreviewView.Create(_surface.transform, new Vector2(0, -24));
        }
        public void SetGroup(string badge, Color accent)
        {
            if (!_badge) return;
            _badge.text = badge;
            _badge.color = accent;
        }
        public void SetSymbols(string[] symbols) { if (_preview) _preview.SetSymbols(symbols); }
        public void SetRingOpen(bool open) { if (_preview) _preview.gameObject.SetActive(!open); }
        public void SetAvailable(bool available)
        {
            _available = available;
            if (_surface) _surface.SetActive(available && isActiveAndEnabled);
        }
        private void OnEnable() => Application.onBeforeRender += Position;
        private void OnDisable() { Application.onBeforeRender -= Position; SetAvailable(false); }
        private void LateUpdate() => Position();
        [BeforeRenderOrder(100)]
        private void Position()
        {
            if (!_available || !_surface || !_anchor || !_viewer) return;
            var position = _anchor.position + Vector3.up * _heightAboveController + _anchor.forward * _forwardOffset;
            var forward = position - _viewer.position;
            if (forward.sqrMagnitude < 0.0001f) return;
            var up = Mathf.Abs(Vector3.Dot(forward.normalized, Vector3.up)) > 0.98f ? _viewer.up : Vector3.up;
            _surface.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
        }
    }
}

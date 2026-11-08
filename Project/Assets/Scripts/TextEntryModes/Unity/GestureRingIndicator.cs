using TextEntryModes.Domain;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace TextEntryModes.Unity
{
    public sealed class GestureRingIndicator : MonoBehaviour
    {
        [SerializeField] private float _heightAboveController = 0.2f;
        [SerializeField] private float _forwardOffset = 0.025f;
        private Transform _anchor;
        private Transform _viewer;
        private GameObject _surface;
        private GestureDotsGraphic _dots;
        private Text _preview;
        private bool _available;
        private bool _ringOpen;

        public void Bind(Transform anchor, Transform viewer)
        {
            _anchor = anchor;
            _viewer = viewer;
            if (_surface) return;
            _surface = new GameObject("Ring Positions", typeof(RectTransform), typeof(Canvas), typeof(GestureDotsGraphic));
            _surface.SetActive(false);
            _surface.transform.SetParent(transform, false);
            _surface.layer = 5;
            _surface.transform.localScale = Vector3.one * 0.0005f;
            ((RectTransform)_surface.transform).sizeDelta = new Vector2(320, 180);
            _surface.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _dots = _surface.GetComponent<GestureDotsGraphic>();
            _dots.raycastTarget = false;
            var previewObject = new GameObject("Symbol Preview", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            previewObject.layer = 5;
            previewObject.transform.SetParent(_surface.transform, false);
            var rect = (RectTransform)previewObject.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -24f);
            rect.sizeDelta = new Vector2(320, 80);
            _preview = previewObject.GetComponent<Text>();
            _preview.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _preview.fontSize = 28;
            _preview.lineSpacing = 1.1f;
            _preview.color = new Color(0.94f, 0.91f, 0.98f);
            _preview.alignment = TextAnchor.UpperCenter;
            _preview.horizontalOverflow = HorizontalWrapMode.Overflow;
            _preview.verticalOverflow = VerticalWrapMode.Truncate;
            _preview.supportRichText = false;
            _preview.raycastTarget = false;
            SetRingOpen(_ringOpen);
        }

        public void SetSelected(RingPosition position) { if (_dots) _dots.Select(position); }
        public void SetSymbols(string[] symbols)
        {
            if (!_preview) return;
            var text = new StringBuilder();
            for (var i = 0; i < symbols.Length; ++i)
            {
                if (i > 0) text.Append(i % 3 == 0 ? "\n" : "  ·  ");
                text.Append(symbols[i] == " " ? "пробел" : symbols[i]);
            }
            _preview.text = text.ToString();
        }
        public void SetRingOpen(bool open)
        {
            _ringOpen = open;
            if (_preview) _preview.gameObject.SetActive(!open);
        }
        public void SetAvailable(bool available)
        {
            _available = available;
            if (_surface) _surface.SetActive(available && isActiveAndEnabled);
        }
        private void OnEnable() => Application.onBeforeRender += Position;
        private void OnDisable()
        {
            Application.onBeforeRender -= Position;
            SetAvailable(false);
        }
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

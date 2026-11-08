using System;
using SectorMenu.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace SectorMenu.Unity
{
    public sealed class SectorRingView : MonoBehaviour
    {
        [SerializeField, Min(100f)] private float _outerRadius = 220f;
        [SerializeField, Min(20f)] private float _bandWidth = 98f;
        [SerializeField, Min(0f)] private float _gap = 7f;
        [SerializeField, Min(0.0001f)] private float _worldUnitsPerPixel = 0.0005f;
        [SerializeField, Min(0f)] private float _heightAboveController = 0.2f;
        [SerializeField] private float _forwardOffset = 0.025f;
        [SerializeField] private Color _normalColor = new Color(0.19f, 0.15f, 0.25f, 0.98f);
        [SerializeField] private Color _selectedColor = new Color(0.6f, 0.46f, 0.82f, 1f);

        private ISectorSelection _selection;
        private Transform _anchor;
        private Transform _viewer;
        private GameObject _surface;
        private SectorRingGraphic _ring;
        private Text[] _labels;
        private bool _subscribed;

        public void Bind(ISectorSelection selection, string[] labels, Transform anchor, Transform viewer)
        {
            Unsubscribe();
            if (_surface) _surface.SetActive(false);
            if (labels == null || labels.Length < 1) throw new ArgumentException("A ring needs sectors.", nameof(labels));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _anchor = anchor;
            _viewer = viewer;
            if (_surface && _labels.Length == labels.Length)
                SetLabels(labels);
            else
            {
                DestroySurface();
                CreateSurface(labels);
            }
            if (isActiveAndEnabled) Subscribe();
        }

        public void Unbind()
        {
            Unsubscribe();
            _selection = null;
            DestroySurface();
        }

        private void DestroySurface()
        {
            if (_surface)
            {
                _surface.SetActive(false);
                Destroy(_surface);
            }
            _surface = null;
            _ring = null;
            _labels = null;
        }

        public void SetLabels(string[] labels)
        {
            if (_labels == null || labels == null || labels.Length != _labels.Length)
                throw new ArgumentException("Label count must match the bound ring.", nameof(labels));
            for (var i = 0; i < labels.Length; ++i)
                _labels[i].text = labels[i] ?? string.Empty;
        }

        public void SetHighlightColor(Color color)
        {
            _selectedColor = color;
            if (_ring) _ring.SetHighlight(color);
        }

        private void OnEnable()
        {
            Application.onBeforeRender += BeforeRender;
            if (_selection != null) Subscribe();
        }
        private void OnDisable()
        {
            Application.onBeforeRender -= BeforeRender;
            Unsubscribe();
            if (_surface) _surface.SetActive(false);
        }
        private void OnDestroy() => Unbind();

        private void Subscribe()
        {
            if (_subscribed) return;
            _selection.StateChanged += Display;
            _subscribed = true;
            Display(_selection.State);
        }

        private void Unsubscribe()
        {
            if (_subscribed) _selection.StateChanged -= Display;
            _subscribed = false;
        }

        private void Display(SectorSelectionState state)
        {
            _surface.SetActive(state.IsOpen);
            if (!state.IsOpen) return;
            PositionSurface();
            _ring.Select(state.SelectedIndex);
            for (var i = 0; i < _labels.Length; ++i)
                _labels[i].color = i == state.SelectedIndex ? Color.white : new Color(0.86f, 0.83f, 0.92f);
        }

        private void LateUpdate()
        {
            if (_surface && _surface.activeSelf) PositionSurface();
        }

        [BeforeRenderOrder(100)]
        private void BeforeRender() => PositionSurface();

        private void PositionSurface()
        {
            if (!_surface || !_surface.activeSelf || !_anchor || !_viewer) return;
            var position = _anchor.position + Vector3.up * _heightAboveController + _anchor.forward * _forwardOffset;
            var forward = position - _viewer.position;
            if (forward.sqrMagnitude < 0.0001f) return;
            // Canvas front faces -Z. Keep north aligned with the viewer's projected world-up.
            var up = Mathf.Abs(Vector3.Dot(forward.normalized, Vector3.up)) > 0.98f ? _viewer.up : Vector3.up;
            _surface.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, up));
        }

        private void CreateSurface(string[] labels)
        {
            _surface = new GameObject("Ring Surface", typeof(RectTransform), typeof(Canvas));
            _surface.SetActive(false);
            _surface.transform.SetParent(transform, false);
            _surface.layer = 5;
            _surface.transform.localScale = Vector3.one * _worldUnitsPerPixel;
            var canvas = _surface.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            // Slightly grow dense rings rather than crush their labels into narrow wedges.
            var band = Mathf.Min(_bandWidth, _outerRadius * 0.7f);
            var outer = Mathf.Max(_outerRadius, band * 0.5f + labels.Length * 44f / (2f * Mathf.PI));
            var inner = outer - band;
            var middle = (outer + inner) * 0.5f;
            ((RectTransform)_surface.transform).sizeDelta = Vector2.one * (outer * 2f);
            var meshObject = new GameObject("Sectors", typeof(RectTransform), typeof(CanvasRenderer), typeof(SectorRingGraphic));
            meshObject.layer = 5;
            meshObject.transform.SetParent(_surface.transform, false);
            ((RectTransform)meshObject.transform).sizeDelta = Vector2.one * (outer * 2f);
            _ring = meshObject.GetComponent<SectorRingGraphic>();
            _ring.Configure(labels.Length, outer, inner, _gap, _normalColor, _selectedColor);
            _labels = new Text[labels.Length];
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var chord = labels.Length == 1 ? band : 2f * middle * Mathf.Sin(Mathf.PI / labels.Length);
            for (var i = 0; i < labels.Length; ++i)
            {
                var obj = new GameObject("Sector Label " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                obj.layer = 5;
                obj.transform.SetParent(_surface.transform, false);
                var rect = (RectTransform)obj.transform;
                var angle = i * 2f * Mathf.PI / labels.Length;
                rect.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * middle;
                rect.sizeDelta = new Vector2(Mathf.Min(band * 0.88f, chord * 0.76f), band * 0.8f);
                var text = obj.GetComponent<Text>();
                text.font = font;
                text.text = labels[i] ?? string.Empty;
                text.fontSize = 38;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = 38;
                text.alignment = TextAnchor.MiddleCenter;
                text.supportRichText = false;
                text.raycastTarget = false;
                _labels[i] = text;
            }
        }
    }
}

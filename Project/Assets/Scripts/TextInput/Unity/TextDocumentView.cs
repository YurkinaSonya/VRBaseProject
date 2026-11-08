using System;
using UnityEngine;
using UnityEngine.UI;
using VRTextInput.Domain;
using Zenject;

namespace VRTextInput.Unity
{
    public sealed class TextDocumentView : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [SerializeField] private RectTransform _viewport;
        private IReadOnlyTextDocument _document;
        private IEventSubscriber _events;
        private IDisposable _subscription;
        private long _displayedRevision = -1;
        public Text Content => _text;
        public RectTransform Viewport => _viewport;

        public void Configure(Text text, RectTransform viewport)
        {
            _text = text;
            _viewport = viewport;
        }

        [Inject]
        public void Construct(IReadOnlyTextDocument document, IEventSubscriber events)
        {
            _subscription?.Dispose();
            _subscription = null;
            _document = document;
            _events = events;
            _displayedRevision = -1;
            if (isActiveAndEnabled)
                Subscribe();
        }

        private void OnEnable()
        {
            if (_document != null)
                Subscribe();
        }

        private void Subscribe()
        {
            if (_subscription != null)
                return;
            _subscription = _events.Subscribe<TextChanged>(OnTextChanged);
            Display(_document.Snapshot);
        }

        private void OnTextChanged(TextChanged changed) => Display(changed.Snapshot);

        private void Display(TextSnapshot snapshot)
        {
            // Ignore stale events when another subscriber requests input reentrantly.
            if (snapshot.Revision < _displayedRevision)
                return;
            _text.text = snapshot.Text;
            ScrollToEnd();
            _displayedRevision = snapshot.Revision;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_text && _viewport)
                ScrollToEnd();
        }

        private void ScrollToEnd()
        {
            // A masked text surface has no native keyboard or independent editing state.
            var height = Mathf.Max(_viewport.rect.height, _text.preferredHeight);
            var rect = _text.rectTransform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.anchoredPosition = new Vector2(0f, height - _viewport.rect.height);
        }

        private void OnDisable()
        {
            _subscription?.Dispose();
            _subscription = null;
        }
    }
}

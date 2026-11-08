using TextEntryModes.Domain;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace TextEntryModes.Unity
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class InputModeSelectorView : MonoBehaviour
    {
        private IInputModeSwitcher _modes;
        private Toggle[] _toggles;
        private Image[] _backgrounds;
        private bool _subscribed;

        [Inject]
        public void Construct(IInputModeSwitcher modes)
        {
            if (_subscribed) { _modes.Changed -= Render; _subscribed = false; }
            _modes = modes;
            if (isActiveAndEnabled) Subscribe();
        }
        private void Start()
        {
            var group = gameObject.AddComponent<ToggleGroup>();
            group.allowSwitchOff = false;
            _toggles = new Toggle[_modes.Modes.Count];
            _backgrounds = new Image[_toggles.Length];
            var width = ((RectTransform)transform).rect.width / _toggles.Length;
            for (var i = 0; i < _toggles.Length; ++i)
            {
                var index = i;
                var obj = new GameObject("Mode " + _modes.Modes[i].Id, typeof(RectTransform), typeof(Image), typeof(Toggle));
                obj.layer = 5;
                obj.transform.SetParent(transform, false);
                var rect = (RectTransform)obj.transform;
                rect.sizeDelta = new Vector2(width - 8f, ((RectTransform)transform).rect.height);
                rect.anchoredPosition = new Vector2((i + 0.5f) * width - ((RectTransform)transform).rect.width * 0.5f, 0);
                var toggle = obj.GetComponent<Toggle>();
                var image = obj.GetComponent<Image>();
                toggle.targetGraphic = image;
                toggle.group = group;
                var navigation = toggle.navigation;
                navigation.mode = Navigation.Mode.None;
                toggle.navigation = navigation;
                toggle.onValueChanged.AddListener(on => { if (on && isActiveAndEnabled) _modes.Select(index); });
                _toggles[i] = toggle;
                _backgrounds[i] = image;
                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelObject.layer = 5;
                labelObject.transform.SetParent(obj.transform, false);
                var labelRect = (RectTransform)labelObject.transform;
                labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(8, 2); labelRect.offsetMax = new Vector2(-8, -2);
                var text = labelObject.GetComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 26;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 18; text.resizeTextMaxSize = 26;
                text.text = _modes.Modes[i].Label;
                text.alignment = TextAnchor.MiddleCenter;
                text.supportRichText = false;
                text.raycastTarget = false;
            }
            Render();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _modes.Changed += Render;
            _subscribed = true;
            Render();
        }
        private void Render()
        {
            if (_toggles == null) return;
            for (var i = 0; i < _toggles.Length; ++i)
            {
                _toggles[i].SetIsOnWithoutNotify(i == _modes.SelectedIndex);
                _backgrounds[i].color = i == _modes.SelectedIndex ? new Color(0.4f, 0.29f, 0.57f) : new Color(0.15f, 0.12f, 0.2f);
            }
        }
        private void OnEnable() { if (_modes != null) Subscribe(); }
        private void OnDisable()
        {
            if (_subscribed) _modes.Changed -= Render;
            _subscribed = false;
        }
    }
}

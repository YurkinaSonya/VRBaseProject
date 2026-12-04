using TextEntryModes.Domain;
using SectorMenu.Domain;
using UnityEngine;
using UnityEngine.UI;
using VRTutorial.Domain;
using Zenject;

namespace VRTutorial.Unity
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class TutorialController : MonoBehaviour
    {
        [SerializeField] private TutorialScenario _scenario;
        [SerializeField] private TutorialObservationBridge _observer;
        [SerializeField] private TutorialFeedback _feedback;
        private IInputModeSwitcher _modes;
        private ITutorialSessionFactory _factory;
        private IInputCaptureState _capture;
        private TutorialSession _session;
        private GameObject _panel;
        private Text _startLabel, _title, _instruction, _status, _progress, _nextLabel;
        private Button _back;
        private RectTransform[] _footerButtons;
        private int _shownVisit = -1;
        private bool _observing;
        private bool _paused;
        private TutorialFocus _shownFocus;
        public TutorialScenario Scenario => _scenario;

        [Inject] public void Construct(IInputModeSwitcher modes, ITutorialSessionFactory factory, IInputCaptureState capture)
        { _modes = modes; _factory = factory; _capture = capture; }
        private void Start()
        {
            CreateUi();
            if (_observer) _observer.enabled = false;
        }
        private void Toggle()
        {
            if (_session != null && _session.IsRunning) { _session.Stop(); return; }
            if (!_scenario || !_observer || !_feedback) { Debug.LogError("Assign tutorial scenario, observer and feedback.", this); return; }
            if (_session != null) _session.Changed -= OnChanged;
            try { _session = _factory.Create(_scenario.BuildPlan(_modes.Modes[_modes.SelectedIndex].Id, _modes.Modes)); }
            catch (System.Exception error) { Debug.LogError("Tutorial scenario: " + error.Message, this); return; }
            _shownVisit = -1;
            _session.Changed += OnChanged;
            _observer.Observed += OnObservation;
            _observing = true;
            _observer.enabled = true;
            _session.Start(_modes.Modes[_modes.SelectedIndex].Id);
        }
        private void OnObservation(TutorialObservation observation) => _session?.Observe(observation);
        private void OnChanged()
        {
            if (_panel == null) return;
            if (_session == null || !_session.IsRunning)
            {
                StopObservation();
                _panel.SetActive(false);
                _startLabel.text = "Обучение";
                return;
            }
            _panel.SetActive(true);
            _startLabel.text = "Завершить обучение";
            if (_shownVisit != _session.Visit)
            {
                _shownVisit = _session.Visit;
                _feedback.Clear();
                _shownFocus = TutorialFocus.None;
                var step = _session.Step;
                if (step.SelectModeOnEnter)
                    for (var i = 0; i < _modes.Modes.Count; ++i)
                        if (_modes.Modes[i].Id == step.RequiredMode) { _modes.Select(i); break; }
                _observer.CaptureCurrent();
                ShowFocus(true);
            }
            else ShowFocus(false);
            Render();
        }
        private void ShowFocus(bool entering)
        {
            if (_paused) return;
            var focus = !_session.ContextReady ? TutorialFocus.ModeSwitch : _session.Completed ? TutorialFocus.None : _session.Step.Focus;
            if (focus == _shownFocus && !entering) return;
            _shownFocus = focus;
            _feedback.Show(focus, entering && _session.ContextReady && _session.Step.Vibrate);
        }
        private void Render()
        {
            var step = _session.Step;
            _title.text = step.Title;
            _instruction.text = step.Instruction;
            _progress.text = $"{_session.Index + 1} / {_session.Count}";
            _back.interactable = _session.Index > 0;
            _nextLabel.text = _session.Index == _session.Count - 1 ? "Завершить" : "Далее";
            if (!_session.ContextReady)
            {
                var label = step.RequiredMode;
                foreach (var mode in _modes.Modes) if (mode.Id == step.RequiredMode) label = mode.Label;
                _status.text = "Для этого шага выберите режим «" + label + "» над полем.";
            }
            else if (_session.Completed) _status.text = string.IsNullOrEmpty(step.Success) ? "Получилось. Можно продолжить." : step.Success;
            else if (step.Goal == TutorialGoal.TextMatches)
                _status.text = "Введите: " + step.TargetText + "\nВ этом задании: " + (_session.PracticeText.Length == 0 ? "…" : _session.PracticeText);
            else _status.text = step.Goal == TutorialGoal.Manual ? "Нажмите «Далее», когда будете готовы." : "Шаг можно пройти самостоятельно или перейти дальше.";
            ResizeInstruction();
        }
        private void ResizeInstruction()
        {
            // Keep the original spacing for short steps; grow downwards to fit every wrapped line.
            var height = Mathf.Max(120f, Mathf.Ceil(_instruction.preferredHeight) + 2f);
            var extra = height - 120f;
            _instruction.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            _status.rectTransform.anchoredPosition = new Vector2(24, -182 - extra);
            foreach (var button in _footerButtons)
                button.anchoredPosition = new Vector2(button.anchoredPosition.x, -276 - extra);
            ((RectTransform)_panel.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 310 + extra);
        }
        private void Update()
        {
            if (!_paused && !_capture.IsCaptured && _modes.IsRunning && _session != null && _session.IsRunning)
                _session.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }
        private void StopObservation()
        {
            if (_observing && _observer) { _observer.Observed -= OnObservation; _observer.enabled = false; }
            _observing = false;
            if (_feedback) _feedback.Clear();
        }
        private void OnDisable() { _session?.Stop(); StopObservation(); }
        private void OnDestroy() { StopObservation(); if (_session != null) _session.Changed -= OnChanged; }
        private void OnApplicationPause(bool paused)
        {
            _paused = paused;
            if (paused) { if (_feedback) _feedback.Clear(); }
            else if (_session != null && _session.IsRunning) ShowFocus(true);
        }

        private void CreateUi()
        {
            var start = CreateButton(transform, "Training", "Обучение", new Vector2(0, 0), new Vector2(320, 52), Toggle);
            _startLabel = start.GetComponentInChildren<Text>();
            _panel = new GameObject("Tutorial Panel", typeof(RectTransform), typeof(Image));
            _panel.layer = 5;
            _panel.transform.SetParent(transform, false);
            var rect = (RectTransform)_panel.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0, -42);
            rect.sizeDelta = new Vector2(660, 310);
            _panel.GetComponent<Image>().color = new Color(0.04f, 0.032f, 0.058f, 0.98f);
            _title = CreateText(_panel.transform, new Vector2(24, -14), new Vector2(440, 36), 28);
            _progress = CreateText(_panel.transform, new Vector2(480, -14), new Vector2(156, 36), 20);
            _progress.alignment = TextAnchor.MiddleRight;
            _instruction = CreateText(_panel.transform, new Vector2(24, -58), new Vector2(612, 120), 24);
            _status = CreateText(_panel.transform, new Vector2(24, -182), new Vector2(612, 66), 20);
            _status.color = new Color(0.81f, 0.77f, 0.92f);
            _back = CreateButton(_panel.transform, "Back", "Назад", new Vector2(-206, -276), new Vector2(180, 44), () => _session?.Previous(), true);
            var next = CreateButton(_panel.transform, "Next", "Далее", new Vector2(0, -276), new Vector2(180, 44), () => _session?.Next(), true);
            _nextLabel = next.GetComponentInChildren<Text>();
            var stop = CreateButton(_panel.transform, "Stop", "Закрыть", new Vector2(206, -276), new Vector2(180, 44), () => _session?.Stop(), true);
            _footerButtons = new[] { (RectTransform)_back.transform, (RectTransform)next.transform, (RectTransform)stop.transform };
            _panel.SetActive(false);
        }
        private static Text CreateText(Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var obj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            obj.layer = 5; obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize; text.supportRichText = false; text.raycastTarget = false;
            text.alignment = TextAnchor.UpperLeft;
            return text;
        }
        private static Button CreateButton(Transform parent, string name, string caption, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction action, bool topAnchor = false)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.layer = 5; obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, topAnchor ? 1 : 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = obj.GetComponent<Image>(); image.color = new Color(0.22f, 0.17f, 0.3f);
            var button = obj.GetComponent<Button>(); button.targetGraphic = image;
            var navigation = button.navigation; navigation.mode = Navigation.Mode.None; button.navigation = navigation;
            button.onClick.AddListener(action);
            var text = CreateText(obj.transform, Vector2.zero, size, 22);
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(6, 2); text.rectTransform.offsetMax = new Vector2(-6, -2);
            text.alignment = TextAnchor.MiddleCenter; text.text = caption;
            return button;
        }
    }
}

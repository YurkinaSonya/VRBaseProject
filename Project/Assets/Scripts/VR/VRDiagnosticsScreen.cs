using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

public class VRDiagnosticsScreen : ScreenView
{
    [SerializeField] private Text _status;
    [SerializeField] private Text _clickCounter;
    [SerializeField] private Button _testButton;

    private readonly List<XRDisplaySubsystem> _displays = new();
    private EventManager _events;
    private int _clicks;
    private float _nextRefresh;

    public void Configure(Text status, Text clickCounter, Button testButton)
    {
        _status = status;
        _clickCounter = clickCounter;
        _testButton = testButton;
    }

    public override ScreenController Construct(EventManager eventManager)
    {
        _events = eventManager;
        _testButton.onClick.RemoveListener(TestInput);
        _testButton.onClick.AddListener(TestInput);
        return base.Construct(eventManager);
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextRefresh)
            return;
        _nextRefresh = Time.unscaledTime + 0.5f;
        SubsystemManager.GetSubsystems(_displays);
        var running = _displays.Exists(display => display.running);
        _status.text = $"XR: {(running ? "работает" : "нет активного дисплея")}\n"
            + $"Шлем: {Tracking(XRNode.Head)}\n"
            + $"Левая рука: {Tracking(XRNode.LeftHand)}   Правая: {Tracking(XRNode.RightHand)}";
    }

    private static string Tracking(XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        return device.TryGetFeatureValue(CommonUsages.isTracked, out var tracked) && tracked ? "OK" : "—";
    }

    private void TestInput()
    {
        _clickCounter.text = $"Нажатий: {++_clicks}";
        _events?.Publish(new VRInputTestEvent());
    }

    private void OnDestroy()
    {
        if (_testButton)
            _testButton.onClick.RemoveListener(TestInput);
    }
}

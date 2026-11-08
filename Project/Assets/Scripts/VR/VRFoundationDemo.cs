using UnityEngine;
using Zenject;

public class VRFoundationDemo : MonoBehaviour
{
    [SerializeField] private Renderer _testObject;
    private EventManager _events;
    private UIController _ui;
    private MaterialPropertyBlock _properties;
    private bool _alternateColor;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public void Configure(Renderer testObject)
    {
        _testObject = testObject;
    }

    [Inject]
    public void Initialize(EventManager events, UIController ui)
    {
        _events = events;
        _ui = ui;
        _events.Subscribe<VRInputTestEvent>(OnInputTest);
    }

    private void Start()
    {
        _properties = new MaterialPropertyBlock();
        _ui.OpenScreen(new EventsProvider.OpenScreenEvent("vr-diagnostics"));
    }

    private void OnInputTest(VRInputTestEvent testEvent)
    {
        _alternateColor = !_alternateColor;
        _testObject.GetPropertyBlock(_properties);
        _properties.SetColor(BaseColor, _alternateColor ? new Color(1f, 0.45f, 0.12f) : new Color(0.1f, 0.8f, 0.7f));
        _testObject.SetPropertyBlock(_properties);
    }

    private void OnDestroy()
    {
        _events?.Unsubscribe<VRInputTestEvent>(OnInputTest);
    }
}

using UnityEngine;
using UnityEngine.UI;
using VRTextInput.Domain;
using Zenject;

namespace VRTextInput.Unity
{
    [RequireComponent(typeof(Button))]
    public sealed class TextInputKey : MonoBehaviour
    {
        [SerializeField] private TextInputAction _action;
        [SerializeField] private Text _label;
        private ITextInput _input;
        public ITextInputAction Action => _action;

        public void Configure(TextInputAction action, Text label)
        {
            _action = action;
            _label = label;
            _label.text = action.Label;
        }

        [Inject]
        public void Construct(ITextInput input) => _input = input;
        private void OnEnable() => GetComponent<Button>().onClick.AddListener(Execute);
        private void OnDisable() => GetComponent<Button>().onClick.RemoveListener(Execute);
        private void Execute() => Action.Execute(_input);
    }
}

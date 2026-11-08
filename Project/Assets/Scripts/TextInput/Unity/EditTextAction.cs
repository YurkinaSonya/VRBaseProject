using UnityEngine;
using VRTextInput.Domain;

namespace VRTextInput.Unity
{
    [CreateAssetMenu(menuName = "VR Text Input/Edit Text")]
    public sealed class EditTextAction : TextInputAction
    {
        [SerializeField] private TextEditOperation _operation;
        public TextEditOperation Operation => _operation;
        public override string Label => _operation == TextEditOperation.Backspace ? "←" : "×";
        public void Configure(TextEditOperation operation) => _operation = operation;
        public override void Execute(ITextInput input) => input.Edit(_operation);
    }
}

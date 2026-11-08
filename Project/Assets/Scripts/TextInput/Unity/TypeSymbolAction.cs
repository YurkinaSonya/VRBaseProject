using UnityEngine;
using VRTextInput.Domain;

namespace VRTextInput.Unity
{
    [CreateAssetMenu(menuName = "VR Text Input/Type Symbol")]
    public sealed class TypeSymbolAction : TextInputAction
    {
        [SerializeField] private string _symbol = "A";
        public TextSymbol Symbol => TextSymbol.From(_symbol);
        public override string Label => _symbol;
        public void Configure(string symbol) => _symbol = TextSymbol.From(symbol).Value;
        public override void Execute(ITextInput input) => input.Type(Symbol);
    }
}

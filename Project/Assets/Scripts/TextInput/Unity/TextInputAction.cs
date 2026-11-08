using UnityEngine;
using VRTextInput.Domain;

namespace VRTextInput.Unity
{
    /// <summary>Stateless action asset. The calling device supplies its injected input port.</summary>
    public abstract class TextInputAction : ScriptableObject, ITextInputAction
    {
        public abstract string Label { get; }
        public abstract void Execute(ITextInput input);
    }
}

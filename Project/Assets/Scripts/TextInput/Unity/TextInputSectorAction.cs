using SectorMenu.Domain;
using UnityEngine;
using VRTextInput.Domain;
using Zenject;

namespace VRTextInput.Unity
{
    /// <summary>Adapts the generic sector command to the existing text-input port.</summary>
    public sealed class TextInputSectorAction : MonoBehaviour, ISectorAction
    {
        [SerializeField] private TextInputAction _action;
        private ITextInput _input;

        [Inject]
        public void Construct(ITextInput input) => _input = input;
        public void Execute() => _action.Execute(_input);
    }
}

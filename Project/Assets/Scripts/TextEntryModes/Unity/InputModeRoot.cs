using TextEntryModes.Domain;
using UnityEngine;

namespace TextEntryModes.Unity
{
    public sealed class InputModeRoot : MonoBehaviour, IInputMode
    {
        [SerializeField] private string _id;
        [SerializeField] private string _label;
        public InputModeInfo Info => new InputModeInfo(_id, _label);
        public void Activate() { if (!gameObject.activeSelf) gameObject.SetActive(true); }
        public void Deactivate()
        {
            // A disabled/destroying parent already stopped this hierarchy. Avoid nested native activation callbacks.
            if (this && gameObject.activeSelf && gameObject.activeInHierarchy) gameObject.SetActive(false);
        }
    }
}

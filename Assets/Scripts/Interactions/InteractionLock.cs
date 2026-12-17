using UnityEngine;

namespace Echo.Interactions
{
    [DisallowMultipleComponent]
    public sealed class InteractionLock : MonoBehaviour
    {
        [SerializeField] private string lockedPrompt = "Derrota al guardián para liberar el fragmento";
        public bool IsLocked { get; private set; } = true;
        public string LockedPrompt => lockedPrompt;
        public event System.Action Released;
        public void Release()
        {
            if (!IsLocked) return;
            IsLocked = false;
            Released?.Invoke();
        }
    }
}

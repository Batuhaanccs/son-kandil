using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// A physics object the player can pick up (Interact) and throw (Throw). It only announces the
    /// request on a channel; the player's carrier does the holding and throwing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Carryable : MonoBehaviour, IInteractable
    {
        [SerializeField] private CarryableEventChannel pickUpRequested;
        [SerializeField] private string displayName = "Barut fıçısı";

        public Rigidbody Body { get; private set; }
        public bool IsCarried { get; set; }

        public bool CanInteract => !IsCarried && pickUpRequested != null;
        public string Prompt => $"{displayName}\n[E] kaldır   ·   taşırken [G] fırlat";
        public float HoldDuration => 0f;
        public bool RepeatHold => false;

        private void Awake() => Body = GetComponent<Rigidbody>();

        public void Interact() => pickUpRequested.Raise(this);
        public void CompleteHold() { }
    }
}

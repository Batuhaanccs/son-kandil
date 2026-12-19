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
        /// <summary>Bumped on every release, so a pending collision restore from an older release is ignored.</summary>
        public int ReleaseToken { get; set; }

        private float _pickUpBlockedUntil;

        public bool CanInteract => !IsCarried && pickUpRequested != null && Time.time >= _pickUpBlockedUntil;
        public string Prompt => $"{displayName}\n[E] kaldır   ·   taşırken [G] fırlat, [E] bırak";
        public float HoldDuration => 0f;
        public bool RepeatHold => false;

        private void Awake() => Body = GetComponent<Rigidbody>();

        public void Interact() => pickUpRequested.Raise(this);
        public void CompleteHold() { }

        /// <summary>Stops the object being picked up again for a moment (right after it is dropped).</summary>
        public void BlockPickUp(float seconds) => _pickUpBlockedUntil = Time.time + seconds;
    }
}

using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Holds a picked-up physics object in front of the camera and throws it (Throw key) along the
    /// view direction. While held the body is kinematic and does not collide with the player.
    /// Thrown kegs are flagged so they can explode on a hard landing.
    /// </summary>
    public sealed class PlayerCarry : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private CarryableEventChannel pickUpRequested;
        [Tooltip("Where the object is held (a child of the camera pivot).")]
        [SerializeField] private Transform holdPoint;
        [SerializeField] private Collider playerCollider;
        [SerializeField, Min(0)] private float throwSpeed = 15f;
        [SerializeField, Min(0)] private float throwLift = 3f;

        private Carryable _held;
        private Collider[] _heldColliders;

        public bool IsCarrying => _held != null;

        private void OnEnable()
        {
            pickUpRequested.Raised += PickUp;
            input.ThrowPressed += Throw;
        }

        private void OnDisable()
        {
            pickUpRequested.Raised -= PickUp;
            input.ThrowPressed -= Throw;
            Release(Vector3.zero);
        }

        private void PickUp(Carryable c)
        {
            if (_held != null || c == null || c.IsCarried) return;
            _held = c;
            c.IsCarried = true;
            _heldColliders = c.GetComponentsInChildren<Collider>();
            foreach (Collider col in _heldColliders) Physics.IgnoreCollision(col, playerCollider, true);
            c.Body.isKinematic = true;
            c.transform.SetParent(holdPoint, worldPositionStays: false);
            c.transform.localPosition = Vector3.zero;
            c.transform.localRotation = Quaternion.identity;
        }

        private void Throw()
        {
            if (_held == null) return;
            Vector3 velocity = holdPoint.forward * throwSpeed + Vector3.up * throwLift;
            if (_held.TryGetComponent(out ExplosiveBarrel keg)) keg.MarkThrown();
            Release(velocity);
        }

        private void Release(Vector3 velocity)
        {
            if (_held == null) return;
            Carryable c = _held;
            _held = null;
            c.transform.SetParent(null, worldPositionStays: true);
            c.Body.isKinematic = false;
            c.Body.linearVelocity = velocity;
            c.Body.angularVelocity = Random.insideUnitSphere * 3f;
            c.IsCarried = false;
            // Collide with the player again only once it is clear of them.
            Collider[] cols = _heldColliders;
            StartCoroutine(RestoreCollisions(cols));
        }

        private System.Collections.IEnumerator RestoreCollisions(Collider[] cols)
        {
            yield return new WaitForSeconds(0.5f);
            foreach (Collider col in cols) if (col != null) Physics.IgnoreCollision(col, playerCollider, false);
        }
    }
}

using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Holds a picked-up physics object in front of the camera, throws it (Throw key) along the view
    /// direction, or sets it down (Interact again). While held the body is kinematic, its interpolation
    /// is off (an interpolated kinematic body lags behind a moving parent) and its colliders are
    /// disabled so it neither blocks the player's own shots nor snags on walls. It glides into the
    /// hands instead of teleporting so the pick-up reads clearly.
    /// </summary>
    public sealed class PlayerCarry : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private CarryableEventChannel pickUpRequested;
        [Tooltip("Where the object is held (a child of the camera pivot).")]
        [SerializeField] private Transform holdPoint;
        [SerializeField] private Collider playerCollider;
        [Tooltip("Put away while carrying: both hands hold the object.")]
        [SerializeField] private PlayerWeaponController weapons;
        [Tooltip("Optional: raised true on pick-up and false on release (HUD hint).")]
        [SerializeField] private BoolEventChannel carryingChannel;
        [Tooltip("Optional: drops a held object cleanly on dawn, win, lose or menu transitions.")]
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField, Min(0)] private float throwSpeed = 15f;
        [SerializeField, Min(0)] private float throwLift = 3f;
        [Tooltip("Forward speed when the object is set down with Interact.")]
        [SerializeField, Min(0)] private float dropSpeed = 1.5f;
        [Tooltip("Seconds the object takes to glide from where it was into the hands.")]
        [SerializeField, Min(0.01f)] private float pickUpGlide = 0.15f;
        [Tooltip("Geometry the released object must not start inside (walls, floor).")]
        [SerializeField] private LayerMask obstacleMask = (1 << 6) | (1 << 12);
        [Tooltip("Rough radius of a carried object, used to keep it out of walls on release.")]
        [SerializeField, Min(0.05f)] private float heldRadius = 0.5f;

        private Carryable _held;
        private Collider[] _heldColliders;
        private RigidbodyInterpolation _heldInterpolation;
        private float _glideT;
        private Vector3 _glideFromPos;
        private Quaternion _glideFromRot;

        public bool IsCarrying => _held != null;

        private void OnEnable()
        {
            pickUpRequested.Raised += PickUp;
            input.ThrowPressed += Throw;
            if (stateChannel != null) stateChannel.Raised += OnStateChanged;
        }

        private void OnDisable()
        {
            pickUpRequested.Raised -= PickUp;
            input.ThrowPressed -= Throw;
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
            Release(Vector3.zero);
        }

        private void OnStateChanged(GameStateChange change)
        {
            if (_held == null || change.Paused) return;
            if (change.Current == GameState.Dawn || change.Current == GameState.Win
                || change.Current == GameState.Lose || change.Current == GameState.MainMenu)
                Release(Vector3.zero);
        }

        private void LateUpdate()
        {
            if (_held == null || _glideT >= 1f) return;
            _glideT = Mathf.Min(1f, _glideT + Time.deltaTime / pickUpGlide);
            float k = 1f - (1f - _glideT) * (1f - _glideT); // ease out
            _held.transform.localPosition = Vector3.Lerp(_glideFromPos, Vector3.zero, k);
            _held.transform.localRotation = Quaternion.Slerp(_glideFromRot, Quaternion.identity, k);
        }

        private void PickUp(Carryable c)
        {
            if (_held != null || c == null || c.IsCarried) return;
            _held = c;
            c.IsCarried = true;
            _heldInterpolation = c.Body.interpolation;
            c.Body.interpolation = RigidbodyInterpolation.None;
            c.Body.linearVelocity = Vector3.zero;
            c.Body.angularVelocity = Vector3.zero;
            c.Body.isKinematic = true;
            _heldColliders = c.GetComponentsInChildren<Collider>();
            foreach (Collider col in _heldColliders) col.enabled = false;
            c.transform.SetParent(holdPoint, worldPositionStays: true);
            _glideFromPos = c.transform.localPosition;
            _glideFromRot = c.transform.localRotation;
            _glideT = 0f;
            if (weapons != null) weapons.SetHolstered(true);
            if (carryingChannel != null) carryingChannel.Raise(true);
        }

        private void Throw()
        {
            if (_held == null) return;
            Vector3 velocity = holdPoint.forward * throwSpeed + Vector3.up * throwLift;
            if (_held.TryGetComponent(out ExplosiveBarrel keg)) keg.MarkThrown(gameObject);
            Release(velocity);
        }

        /// <summary>
        /// Sets the carried object down just in front. Called by the interactor, which owns the
        /// Interact key: while carrying, a press drops and does nothing else.
        /// </summary>
        public void Drop()
        {
            if (_held == null) return;
            Vector3 fwd = Vector3.ProjectOnPlane(holdPoint.forward, Vector3.up).normalized;
            Release(fwd * dropSpeed);
        }

        private void Release(Vector3 velocity)
        {
            if (_held == null) return;
            Carryable c = _held;
            _held = null;
            c.transform.SetParent(null, worldPositionStays: true);
            // Upright again (it was tilted towards the camera while held).
            c.transform.rotation = Quaternion.Euler(0f, c.transform.eulerAngles.y, 0f);
            // The colliders were off while held, so the object may now overlap a wall: pull it back
            // towards the camera until it is clear.
            Vector3 eye = holdPoint.parent.position;
            Vector3 centre = c.transform.position;
            if (c.TryGetComponent(out Renderer _) || c.GetComponentInChildren<Renderer>() != null)
            {
                Bounds b = c.GetComponentInChildren<Renderer>().bounds;
                foreach (Renderer r in c.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                centre = b.center;
            }
            Vector3 toObj = centre - eye;
            if (Physics.SphereCast(eye, heldRadius, toObj.normalized, out RaycastHit hit, toObj.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
                c.transform.position += eye + toObj.normalized * Mathf.Max(0f, hit.distance - 0.05f) - centre;
            Collider[] cols = _heldColliders;
            foreach (Collider col in cols)
            {
                if (col == null) continue;
                col.enabled = true;
                Physics.IgnoreCollision(col, playerCollider, true);
            }
            Physics.SyncTransforms();
            PushOutOfGeometry(c.transform, cols);
            // The physics body still sits where it was last simulated: move it with the transform,
            // or interpolation would drag the object back to the old spot (inside the wall).
            c.Body.position = c.transform.position;
            c.Body.rotation = c.transform.rotation;
            c.Body.isKinematic = false;
            c.Body.interpolation = _heldInterpolation;
            c.Body.linearVelocity = velocity;
            c.Body.angularVelocity = velocity.sqrMagnitude > 1f ? Random.insideUnitSphere * 3f : Vector3.zero;
            c.IsCarried = false;
            c.BlockPickUp(0.4f);
            int token = ++c.ReleaseToken;
            if (weapons != null) weapons.SetHolstered(false);
            if (carryingChannel != null) carryingChannel.Raise(false);
            if (isActiveAndEnabled) StartCoroutine(RestoreCollisions(c, cols, token));
            else foreach (Collider col in cols) if (col != null) Physics.IgnoreCollision(col, playerCollider, false);
        }

        // Collide with the player again only once it is clear of them.
        // A later pick-up and release supersedes this one (token), so an old timer never restores early.
        private System.Collections.IEnumerator RestoreCollisions(Carryable c, Collider[] cols, int token)
        {
            yield return new WaitForSeconds(0.5f);
            if (c == null || c.IsCarried || c.ReleaseToken != token) yield break;
            foreach (Collider col in cols) if (col != null) Physics.IgnoreCollision(col, playerCollider, false);
        }

        // The sweep above uses a sphere; the real collider (a tall keg) can still poke into the floor
        // or a wall, e.g. when dropped while crouching. Resolve any remaining overlap with the exact shapes.
        private readonly Collider[] _overlaps = new Collider[8];
        private void PushOutOfGeometry(Transform t, Collider[] cols)
        {
            for (int iteration = 0; iteration < 3; iteration++)
            {
                bool moved = false;
                foreach (Collider col in cols)
                {
                    if (col == null || col.isTrigger) continue;
                    Vector3 centre = col.transform.TransformPoint(col is CapsuleCollider cap ? cap.center : col is BoxCollider box ? box.center : Vector3.zero);
                    int n = Physics.OverlapSphereNonAlloc(centre, heldRadius * 2f, _overlaps, obstacleMask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        Collider other = _overlaps[i];
                        if (Physics.ComputePenetration(col, col.transform.position, col.transform.rotation,
                                other, other.transform.position, other.transform.rotation, out Vector3 dir, out float dist))
                        {
                            t.position += dir * (dist + 0.01f);
                            Physics.SyncTransforms();
                            moved = true;
                        }
                    }
                }
                if (!moved) break;
            }
        }
    }
}

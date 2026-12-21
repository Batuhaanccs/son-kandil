using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Something to walk over. Stays on the ground when the player has no use for it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Pickup : MonoBehaviour
    {
        [SerializeField] private PickupKind kind;
        [SerializeField, Min(0)] private int amount = 10;
        [Tooltip("Only for weapon pickups.")]
        [SerializeField] private ArmData arm;
        [SerializeField] private SoundCue cue;
        [SerializeField] private Transform visual;
        [SerializeField, Min(0)] private float bob = .09f;

        public PickupKind Kind => kind;
        public int Amount => amount;
        public ArmData Arm => arm;
        public SoundCue Cue => cue;

        private Vector3 _rest, _velocity;
        private bool _falling;
        private float _phase, _armedAt;

        private void Awake()
        {
            if (visual != null) _rest = visual.localPosition;
            _phase = Random.value * 6f;
        }

        /// <summary>Dropped by a creature: hops out and settles on the floor.</summary>
        public void Toss()
        {
            Vector2 r = Random.insideUnitCircle * 2.2f;
            _velocity = new Vector3(r.x, 5f, r.y);
            _falling = true;
            _armedAt = Time.time + .3f;
        }

        private void Update()
        {
            if (visual != null) visual.localPosition = _rest + Vector3.up * (Mathf.Sin(Time.time * 2.6f + _phase) * bob);
            if (!_falling) return;
            float dt = Time.deltaTime;
            _velocity += Physics.gravity * (1.4f * dt);
            Vector3 step = _velocity * dt;
            if (Physics.Raycast(transform.position + Vector3.up * .3f, step.normalized, out RaycastHit hit, step.magnitude + .35f, 1 << 6, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > .5f)
                {
                    transform.position = hit.point;
                    _falling = false;
                    return;
                }
                _velocity = Vector3.Reflect(_velocity, hit.normal) * .3f;
                return;
            }
            transform.position += step;
        }

        private void OnTriggerStay(Collider other)
        {
            if (Time.time < _armedAt || !other.TryGetComponent(out Satchel satchel) || !satchel.TryTake(this)) return;
            Destroy(gameObject);
        }
    }
}

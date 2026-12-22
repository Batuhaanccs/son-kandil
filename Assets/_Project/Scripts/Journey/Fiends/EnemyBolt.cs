using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A slow, readable projectile. The yatagan can swat it back at whoever threw it.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class EnemyBolt : MonoBehaviour
    {
        [SerializeField, Min(.05f)] private float radius = .22f;
        [SerializeField, Min(.5f)] private float lifetime = 6f;
        [SerializeField] private LayerMask world = (1 << 0) | (1 << 6) | (1 << 10) | (1 << 12);
        [SerializeField] private LayerMask playerMask = 1 << 7;
        [SerializeField] private LayerMask fiendMask = 1 << 8;
        [SerializeField] private PooledObject burst;
        [SerializeField] private SoundCue launchCue, burstCue;
        [SerializeField] private TrailRenderer trail;
        [Tooltip("Spins the sprite for tumbling bolts (degrees per second).")]
        [SerializeField] private float spin;

        private JourneyContext _context;
        private int _attempt;
        private GameObject _owner;
        private PooledObject _pooled;
        private float _speed, _damage, _age;
        private bool _reflected;

        private void Awake() => _pooled = GetComponent<PooledObject>();

        public void Launch(JourneyContext context, GameObject owner, float speed, float damage)
        {
            _context = context;
            _attempt = context.Attempt;
            _owner = owner;
            _speed = speed;
            _damage = damage;
            _age = 0f;
            _reflected = false;
            if (trail != null) trail.Clear();
            context.Play(launchCue, transform.position);
        }

        /// <summary>Turned around by a blade: faster, stronger, and now it hurts creatures.</summary>
        public bool Reflect(Vector3 direction)
        {
            if (_reflected) return false;
            _reflected = true;
            _age = 0f;
            _speed *= 1.9f;
            _damage *= 5f;
            transform.rotation = Quaternion.LookRotation(direction);
            return true;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > lifetime || _attempt != _context.Attempt) { _pooled.Release(); return; }
            float step = _speed * dt;
            int mask = world | (_reflected ? fiendMask : playerMask);
            if (Physics.SphereCast(transform.position, radius, transform.forward, out RaycastHit hit, step, mask, QueryTriggerInteraction.Ignore))
            {
                Vector3 at = hit.distance > 0f ? hit.point : transform.position;
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.CanTakeDamage)
                    target.TakeDamage(new DamageInfo(_damage, DamageType.Fire, at, transform.forward,
                        _reflected ? _context.Player.gameObject : _owner));
                _context.Effect(burst, at, Quaternion.identity);
                _context.Play(burstCue, at);
                _pooled.Release();
                return;
            }
            transform.position += transform.forward * step;
            if (spin != 0f) transform.Rotate(0f, 0f, spin * dt, Space.Self);
        }
    }
}

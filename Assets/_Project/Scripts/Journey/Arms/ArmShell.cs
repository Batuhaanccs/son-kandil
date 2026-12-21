using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Pooling;
using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A lobbed bomb: bursts on a creature at once, bounces once or twice off stone, and throws the shooter upward.</summary>
    [RequireComponent(typeof(PooledObject))]
    public sealed class ArmShell : MonoBehaviour
    {
        [SerializeField, Min(.02f)] private float radius = .16f;
        [SerializeField, Min(.1f)] private float fuse = 1.5f;
        [SerializeField, Min(0)] private float gravity = 17f;
        [SerializeField, Range(0, 1)] private float bounce = .45f;
        [SerializeField, Min(.5f)] private float blastRadius = 5.2f;
        [SerializeField, Range(0, 1)] private float selfDamage = .22f;
        [SerializeField, Min(0)] private float selfPush = 13f;
        [SerializeField] private LayerMask solid = (1 << 0) | (1 << 6) | (1 << 8) | (1 << 10) | (1 << 12);
        [SerializeField] private PooledObject blast;
        [SerializeField] private SoundCue blastCue, bounceCue;
        [SerializeField] private TrailRenderer trail;

        private static readonly Collider[] Hits = new Collider[96];
        private static readonly System.Collections.Generic.HashSet<int> Done = new();
        private JourneyContext _context;
        private PooledObject _pooled;
        private Vector3 _velocity;
        private float _age, _damage;

        private void Awake() => _pooled = GetComponent<PooledObject>();

        public void Launch(JourneyContext context, Vector3 velocity, float damage)
        {
            _context = context;
            _velocity = velocity;
            _damage = damage;
            _age = 0f;
            if (trail != null) trail.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= fuse) { Explode(transform.position); return; }
            _velocity += Vector3.down * (gravity * dt);
            Vector3 step = _velocity * dt;
            if (Physics.SphereCast(transform.position, radius, step.normalized, out RaycastHit hit, step.magnitude, solid, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.distance > 0f ? transform.position + step.normalized * hit.distance : transform.position;
                if (hit.distance <= 0f || hit.collider.GetComponentInParent<IDamageable>() != null)
                {
                    Explode(transform.position);
                    return;
                }
                _velocity = Vector3.Reflect(_velocity, hit.normal) * bounce;
                _context.Play(bounceCue, transform.position, .6f);
                return;
            }
            transform.position += step;
            transform.Rotate(420f * dt, 160f * dt, 0f, Space.Self);
        }

        private void Explode(Vector3 at)
        {
            _context.Effect(blast, at, Quaternion.identity);
            _context.Play(blastCue, at);
            _context.Shake(at, 2.2f);
            _context.MakeNoise(at, 45f, gameObject);
            Done.Clear();
            int n = Physics.OverlapSphereNonAlloc(at, blastRadius, Hits, (1 << 7) | (1 << 8) | (1 << 10), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                IDamageable d = Hits[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.CanTakeDamage || !Done.Add(d.OwnerId)) continue;
                Vector3 target = Hits[i].bounds.center;
                if (Physics.Linecast(at + Vector3.up * .2f, target, 1 << 6, QueryTriggerInteraction.Ignore)) continue;
                Vector3 dir = target - at;
                float k = 1f - Mathf.Clamp01(Vector3.Distance(at, Hits[i].ClosestPoint(at)) / blastRadius);
                float share = Mathf.Lerp(.35f, 1f, k);
                if (Hits[i].TryGetComponent(out PlayerMotor motor))
                {
                    // Standing on your own bomb is a way up, at a price.
                    motor.AddImpulse((dir.normalized + Vector3.up * .8f).normalized * (selfPush * share));
                    d.TakeDamage(new DamageInfo(_damage * selfDamage * share, DamageType.Explosion, target, dir.normalized, gameObject));
                    continue;
                }
                d.TakeDamage(new DamageInfo(_damage * share, DamageType.Explosion, target, dir.normalized, _context.Player.gameObject));
                dir.y = 0f;
                Hits[i].GetComponentInParent<IShovable>()?.Shove(dir.normalized, 12f * share, .5f);
            }
            _pooled.Release();
        }
    }
}

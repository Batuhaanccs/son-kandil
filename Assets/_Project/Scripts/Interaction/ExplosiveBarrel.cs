using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.Noise;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// A powder keg: a physics object that explodes when shot to pieces or when it lands hard after
    /// being thrown. The blast hurts everything in a radius (less with distance), throws enemies
    /// back, pushes rigidbodies, sets off other kegs and makes a loud noise the hunters hear.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Health))]
    public sealed class ExplosiveBarrel : MonoBehaviour
    {
        [Header("Blast")]
        [SerializeField, Min(0.5f)] private float radius = 5f;
        [SerializeField, Min(0)] private float maxDamage = 90f;
        [Tooltip("Damage at the edge of the radius, as a fraction of the maximum.")]
        [SerializeField, Range(0, 1)] private float edgeDamage = 0.2f;
        [SerializeField, Min(0)] private float pushForce = 14f;
        [SerializeField, Min(0)] private float knockbackSpeed = 10f;
        [SerializeField] private LayerMask affected = ~0;

        [Header("Impact")]
        [Tooltip("Explodes on landing faster than this (m/s) after being thrown.")]
        [SerializeField, Min(0)] private float impactSpeed = 7f;
        [Tooltip("The thrown flag lasts this long.")]
        [SerializeField, Min(0)] private float thrownWindow = 3f;
        [Tooltip("No impact blast this soon after the throw (it may clip the parapet right in front of the player).")]
        [SerializeField, Min(0)] private float armDelay = 0.25f;

        [Header("Feedback")]
        [SerializeField] private PrefabPool effectPool;
        [SerializeField] private PooledObject blastEffect;
        [SerializeField] private NoiseEventChannel noiseChannel;
        [SerializeField, Min(0)] private float noiseRadius = 40f;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField, Min(0)] private float shake = 1f;

        // Damage may synchronously detonate another keg inside this loop.
        private readonly Collider[] _hits = new Collider[128];
        private readonly HashSet<int> _damaged = new();
        private readonly HashSet<IShovable> _shoved = new();
        private Health _health;
        private GameObject _owner;
        private bool _exploded;
        private float _thrownUntil;
        private float _armedAt;

        private void Awake() => _health = GetComponent<Health>();
        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        /// <summary>Scene references for kegs spawned at runtime (prefabs cannot hold them).</summary>
        public void Initialise(PrefabPool pool) => effectPool = pool;

        public void MarkThrown(GameObject thrower = null)
        {
            if (thrower != null) _owner = thrower;
            _armedAt = Time.time + armDelay;
            _thrownUntil = Time.time + thrownWindow;
        }

        private void OnDied(DamageInfo info)
        {
            if (info.Source != null) _owner = info.Source;
            Explode(_owner);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time >= _armedAt && Time.time <= _thrownUntil && collision.relativeVelocity.magnitude >= impactSpeed) Explode(_owner);
        }

        public void Explode(GameObject instigator = null)
        {
            if (_exploded) return;
            _exploded = true;
            if (instigator != null) _owner = instigator;
            GameObject source = _owner != null ? _owner : gameObject;
            Vector3 centre = transform.position + Vector3.up * 0.5f;

            int n = Physics.OverlapSphereNonAlloc(centre, radius, _hits, affected, QueryTriggerInteraction.Ignore);
            _damaged.Clear();
            _shoved.Clear();
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i];
                if (c == null) continue;
                if (c.attachedRigidbody != null && c.attachedRigidbody.gameObject == gameObject) continue;
                Vector3 to = c.bounds.center - centre;
                float k = 1f - Mathf.Clamp01(to.magnitude / radius);
                Vector3 dir = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.up;

                IDamageable d = c.GetComponentInParent<IDamageable>();
                if (d != null && d.CanTakeDamage && _damaged.Add(d.OwnerId))
                    d.TakeDamage(new DamageInfo(maxDamage * Mathf.Lerp(edgeDamage, 1f, k), DamageType.Explosion, c.bounds.center, dir, source));

                IShovable s = c.GetComponentInParent<IShovable>();
                if (s != null && _shoved.Add(s)) s.Shove(new Vector3(dir.x, 0f, dir.z).normalized, knockbackSpeed * Mathf.Lerp(0.4f, 1f, k), 0.8f);

                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)
                    c.attachedRigidbody.AddExplosionForce(pushForce, centre, radius, 0.5f, ForceMode.Impulse);
            }

            if (effectPool != null && blastEffect != null) effectPool.Spawn(blastEffect, centre, Quaternion.identity);
            if (noiseChannel != null) noiseChannel.Raise(new NoiseEvent(centre, noiseRadius, NoiseType.Explosion, source));
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(centre, shake, global: false));
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, radius);
        }
    }
}

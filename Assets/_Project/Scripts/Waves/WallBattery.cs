using System;
using System.Collections.Generic;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.Noise;
using SonKandil.Economy.Vendors;
using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>Two gun platforms share one powder crew. The shell lands where it was aimed.</summary>
    public sealed class WallBattery : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private NightDirector night;
        [SerializeField] private HordeManager horde;
        [SerializeField] private RescueLedger ledger;
        [SerializeField] private Health player;
        [SerializeField] private WallGun[] guns;
        [SerializeField, Min(1)] private float range = 65;
        [SerializeField, Min(1)] private float radius = 6;
        [SerializeField, Min(1)] private float damage = 110;
        [SerializeField, Min(0)] private float extraDamage = 6;
        [SerializeField, Min(1)] private float reload = 42;
        [SerializeField, Min(1)] private float minReload = 16;
        [SerializeField, Min(0)] private float loadingBonus = .11f;
        [SerializeField, Min(.1f)] private float flight = 1.15f;
        [Header("Orders")]
        [SerializeField, Min(1)] private int minimumGroup = 3;
        [SerializeField, Min(.1f)] private float searchInterval = .55f;
        [SerializeField, Min(1)] private float minimumDepth = 6.5f;
        [SerializeField, Range(0,1)] private float lead = .65f;
        [SerializeField, Min(0)] private float deliverySeconds = 5;
        [SerializeField, Min(1)] private int fullCrew = 15;
        [Header("Blast & Feedback")]
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private NoiseEventChannel noiseChannel;
        [SerializeField] private LayerMask blastMask = ~0;
        [SerializeField, Min(0f)] private float knockbackSpeed = 12f;
        [SerializeField, Min(0f)] private float stunSeconds = 1f;
        [SerializeField, Min(0f)] private float launchShake = 0.45f;
        [SerializeField, Min(0f)] private float impactShake = 1.45f;
        [SerializeField, Min(0f)] private float noiseRadius = 55f;

        private readonly List<Health> _targets = new();
        private readonly List<Vector3> _predictions = new();
        private readonly Collider[] _blastColliders = new Collider[64];
        private readonly HashSet<IShovable> _shoved = new();
        private readonly HashSet<ExplosiveBarrel> _barrels = new();
        private int _eliteCount;
        private WallGun _activeGun;
        private Vector3 _aim;
        private float _elapsed, _charge = 1, _scanAt;
        private int _lastCrew;
        private bool _wasActive, _orderPending;
        public int Crew => ledger.PowderCrew;
        public float Reload => Mathf.Max(flight, Mathf.Max(minReload, reload / (1 + Crew * loadingBonus)));
        // Once every station is manned, extra hands still help with diminishing returns.
        public float Power => damage + extraDamage * (Mathf.Min(Crew, fullCrew) + Mathf.Sqrt(Mathf.Max(0, Crew - fullCrew)));
        public bool Active => night.Running && player.IsAlive;
        public bool Automatic { get; private set; }
        public float Remaining => (1 - _charge) * Reload;
        public float Radius => radius;
        public float Range => range;
        public float BlindDepth => minimumDepth;
        public bool Surveying => input.Surveying;
        public Vector3 Predict(Vector3 position, Vector3 velocity) => position + velocity * (lead * flight);
        public IReadOnlyList<HordeAgent> Swarm => horde.Agents;
        public IReadOnlyList<SonKandil.AI.Agents.IEliteAgent> Elites => night.Elites;
        public Transform Player => player.transform;
        public Vector3 Aim { get; set; }
        public bool InFlight => _activeGun && _elapsed < flight;
        public Vector3 Destination => _aim;
        public event Action<int> Report;

        private void OnEnable()
        {
            input.VolleyPressed += Order;
            input.AutoFirePressed += Toggle;
        }

        private void OnDisable()
        {
            _orderPending = false;
            input.VolleyPressed -= Order;
            input.AutoFirePressed -= Toggle;
        }

        private void Toggle()
        {
            if (!Active || Time.timeScale <= 0) return;
            Automatic = !Automatic;
            _scanAt = Time.time;
        }

        // Read the chart after its cursor update, even when Tab and Q arrive together.
        private void Order() => _orderPending = Active && _charge >= 1 && Time.timeScale > 0;

        private void LateUpdate()
        {
            if (!_orderPending) return;
            _orderPending = false;
            if (!Active || _charge < 1 || Time.timeScale <= 0) return;
            if (input.SurveyHeld && input.Surveying)
            {
                var gun = GunFor(Aim);
                if (gun) Launch(gun, Aim);
                else Report?.Invoke(-2);
                return;
            }
            TryFire(false);
        }

        private void Update()
        {
            if (!Active)
            {
                if (_activeGun) _activeGun.ResetGun();
                _activeGun = null;
                _charge = 1;
                _wasActive = false;
                return;
            }
            if (Time.deltaTime <= 0) return;
            int arrivals = _wasActive ? Mathf.Max(0, Crew - _lastCrew) : 0;
            _lastCrew = Crew;
            _wasActive = true;
            if (_charge >= 1)
            {
                if (Automatic && !_orderPending && !input.SurveyHeld && Time.time >= _scanAt)
                {
                    _scanAt = Time.time + searchInterval;
                    TryFire(true);
                }
                return;
            }
            _charge = Mathf.Min(1, _charge + (Time.deltaTime + arrivals * deliverySeconds) / Reload);
            if (_elapsed < flight)
            {
                _elapsed += Time.deltaTime;
                _activeGun.Fly(Mathf.Clamp01(_elapsed / flight));
                if (_elapsed >= flight) Impact();
                else _charge = Mathf.Min(.999f, _charge);
            }
            _activeGun.Reload(_charge);
            if (_charge >= 1) _activeGun.Ready();
        }

        private void Gather()
        {
            _targets.Clear();
            _predictions.Clear();
            foreach (var elite in night.Elites)
                if (elite is MonoBehaviour agent && agent) Collect(elite.Health, Vector3.zero);
            _eliteCount = _targets.Count;
            foreach (var unit in horde.Agents)
                if (unit && unit.isActiveAndEnabled) Collect(unit.Health, unit.Velocity);
        }

        private void Collect(Health target, Vector3 velocity)
        {
            if (!target || !target.isActiveAndEnabled || !target.IsAlive) return;
            _targets.Add(target);
            _predictions.Add(Predict(target.transform.position, velocity));
        }

        public WallGun GunFor(Vector3 point)
        {
            Vector3 offset = point - transform.position;
            if (offset.sqrMagnitude > range * range || Vector3.Dot(offset, transform.forward) < minimumDepth) return null;
            WallGun chosen = null;
            float nearest = float.MaxValue;
            foreach (var gun in guns)
            {
                float d = (gun.transform.position - point).sqrMagnitude;
                if (d >= nearest || !gun.CanReach(point)) continue;
                nearest = d;
                chosen = gun;
            }
            return chosen;
        }

        private void TryFire(bool automatic)
        {
            Gather();
            float best = 0;
            WallGun chosen = null;
            Vector3 target = default;
            for (int i = 0; i < _predictions.Count; i++)
            {
                Vector3 point = _predictions[i];
                Vector3 offset = point - transform.position;
                if (offset.sqrMagnitude > range * range || Vector3.Dot(offset, transform.forward) < minimumDepth) continue;
                int count = 0;
                foreach (var other in _predictions)
                    if ((other - point).sqrMagnitude <= radius * radius) count++;
                bool giant = i < _eliteCount && _targets[i].TryGetComponent<TepegozBrain>(out _);
                if (automatic && count < minimumGroup && !giant) continue;
                float score = count + (giant ? minimumGroup : 0) + 1 - offset.magnitude / range;
                if (score <= best) continue;
                var gun = GunFor(point);
                if (!gun) continue;
                best = score;
                chosen = gun;
                target = point;
            }
            if (chosen) Launch(chosen, target);
            else if (!automatic) Report?.Invoke(-1);
        }

        private void Launch(WallGun gun, Vector3 point)
        {
            _aim = point;
            _activeGun = gun;
            _charge = _elapsed = 0;
            gun.Launch(point, radius);
            if (screenShakeChannel != null && launchShake > 0f)
                screenShakeChannel.Raise(new ScreenShakeRequest(gun.transform.position, launchShake, global: false));
            if (noiseChannel != null && noiseRadius > 0f)
                noiseChannel.Raise(new NoiseEvent(gun.transform.position, noiseRadius * 0.8f, NoiseType.Explosion, player != null ? player.gameObject : gameObject));
        }

        private void Impact()
        {
            _activeGun.Burst();
            Gather();
            GameObject source = player != null ? player.gameObject : gameObject;
            int hits = 0;
            _shoved.Clear();
            _barrels.Clear();
            foreach (var target in _targets)
            {
                Vector3 offset = target.transform.position - _aim;
                if (offset.sqrMagnitude > radius * radius || !target.CanTakeDamage) continue;
                if (!_activeGun.BlastReaches(_aim, target.transform.position)) continue;
                float dist = offset.magnitude;
                float falloff = Mathf.Lerp(0.55f, 1f, 1f - Mathf.Clamp01(dist / radius));
                target.TakeDamage(new DamageInfo(Power * falloff, DamageType.Explosion, target.transform.position + Vector3.up,
                    (offset + Vector3.up).normalized, source));
                if (target.TryGetComponent(out IShovable shovable) && _shoved.Add(shovable))
                {
                    Vector3 away = new Vector3(offset.x, 0f, offset.z);
                    if (away.sqrMagnitude < 0.001f) away = transform.forward;
                    shovable.Shove(away.normalized, knockbackSpeed * falloff, stunSeconds * falloff);
                }
                hits++;
            }

            // Chain-detonate powder kegs and push loose physics bodies inside the blast radius.
            int overlapCount = Physics.OverlapSphereNonAlloc(_aim + Vector3.up * 0.5f, radius, _blastColliders, blastMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlapCount; i++)
            {
                Collider c = _blastColliders[i];
                if (c == null) continue;
                Vector3 pos = c.bounds.center;
                if (!_activeGun.BlastReaches(_aim, pos)) continue;

                ExplosiveBarrel barrel = c.GetComponentInParent<ExplosiveBarrel>();
                if (barrel != null && _barrels.Add(barrel)) continue;

                IShovable body = c.GetComponentInParent<IShovable>();
                if (body != null && _shoved.Add(body))
                {
                    Vector3 away = pos - _aim;
                    away.y = 0f;
                    float falloff = Mathf.Lerp(0.45f, 1f, 1f - Mathf.Clamp01(away.magnitude / radius));
                    if (away.sqrMagnitude < 0.001f) away = transform.forward;
                    body.Shove(away.normalized, knockbackSpeed * falloff, stunSeconds * falloff);
                }

                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)
                    c.attachedRigidbody.AddExplosionForce(16f, _aim + Vector3.up * 0.4f, radius, 0.5f, ForceMode.Impulse);
            }
            foreach (var barrel in _barrels)
                if (barrel != null) barrel.Explode(source);

            if (screenShakeChannel != null && impactShake > 0f)
                screenShakeChannel.Raise(new ScreenShakeRequest(_aim, impactShake, global: false));
            if (noiseChannel != null && noiseRadius > 0f)
                noiseChannel.Raise(new NoiseEvent(_aim, noiseRadius, NoiseType.Explosion, source));

            Report?.Invoke(hits);
        }
    }
}

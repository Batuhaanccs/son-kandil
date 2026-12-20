using System;
using System.Collections.Generic;
using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Economy.Vendors;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>The south battery shares one powder detail. Aim at a crowd, then resolve the blast at landing.</summary>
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

        private readonly List<Health> _targets = new();
        private WallGun _activeGun;
        private Vector3 _aim;
        private float _elapsed, _charge = 1;
        public int Crew => ledger.TravelersRescued;
        public float Reload => Mathf.Max(flight, Mathf.Max(minReload, reload / (1 + Crew * loadingBonus)));
        public float Power => damage + extraDamage * Crew;
        public bool Active => night.Running && player.IsAlive;
        public float Remaining => (1 - _charge) * Reload;
        public event Action<int> Report;

        private void OnEnable() => input.VolleyPressed += Fire;
        private void OnDisable() => input.VolleyPressed -= Fire;

        private void Update()
        {
            if (!Active)
            {
                if (_activeGun) _activeGun.ResetGun();
                _activeGun = null;
                _charge = 1;
                return;
            }
            if (_charge >= 1) return;
            _charge = Mathf.Min(1, _charge + Time.deltaTime / Reload);
            if (_elapsed < flight)
            {
                _elapsed += Time.deltaTime;
                _activeGun.Fly(Mathf.Clamp01(_elapsed / flight));
                if (_elapsed >= flight) Impact();
            }
            if (_charge >= 1) _activeGun.Ready();
        }

        private void Gather()
        {
            _targets.Clear();
            foreach (var elite in night.Elites)
                if (elite is MonoBehaviour agent && agent) Collect(elite.Health);
            foreach (var unit in horde.Agents)
                if (unit && unit.isActiveAndEnabled) Collect(unit.Health);
        }

        private void Collect(Health target)
        {
            if (target && target.isActiveAndEnabled && target.IsAlive) _targets.Add(target);
        }

        private void Fire()
        {
            if (!Active || _charge < 1 || Time.timeScale <= 0) return;
            Gather();
            float best = 0;
            WallGun chosen = null;
            foreach (var enemy in _targets)
            {
                Vector3 point = enemy.transform.position;
                float distance = Vector3.Distance(point, transform.position);
                float depth = Vector3.Dot(point - transform.position, transform.forward);
                if (distance > range || depth < 0) continue;
                // Put close impacts on the road so the shell clears the towers beside the gate.
                point += transform.forward * Mathf.Max(0, radius * .65f - depth);
                float score = 1 - distance / range;
                foreach (var other in _targets)
                    if ((other.transform.position - point).sqrMagnitude <= radius * radius) score++;
                if (score <= best) continue;
                float nearest = float.MaxValue;
                foreach (var gun in guns)
                {
                    float d = (gun.transform.position - point).sqrMagnitude;
                    if (d >= nearest) continue;
                    nearest = d;
                    chosen = gun;
                }
                best = score;
                _aim = point;
            }
            if (!chosen) { Report?.Invoke(-1); return; }
            _activeGun = chosen;
            _charge = _elapsed = 0;
            chosen.Launch(_aim);
        }

        private void Impact()
        {
            _activeGun.Burst();
            Gather();
            int hits = 0;
            foreach (var target in _targets)
            {
                Vector3 offset = target.transform.position - _aim;
                if (offset.sqrMagnitude > radius * radius || !target.CanTakeDamage) continue;
                target.TakeDamage(new DamageInfo(Power, DamageType.Explosion, target.transform.position + Vector3.up,
                    (offset + Vector3.up).normalized, player.gameObject));
                hits++;
            }
            Report?.Invoke(hits);
        }
    }
}

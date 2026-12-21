using System.Collections.Generic;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>Run state shared by the player's guns. A volley includes every pellet and penetration.</summary>
    public sealed class ShotBlessings
    {
        private readonly HashSet<int> _struck = new();
        private Collider[] _nearby = new Collider[32];
        private int _enemyMask, _blockers;
        private int _killsPerRound, _progress;
        private float _radius, _power, _retention;
        private int _pelletLimit;
        private Vector3 _firstPoint;
        private float _firstDamage;
        private int _kills;

        public int RefundRank { get; private set; }
        public int RicochetRank { get; private set; }

        public void SetRefund(int rank, int killsPerRound)
        {
            RefundRank = rank;
            _killsPerRound = Mathf.Max(1, killsPerRound);
            _progress = Mathf.Min(_progress, _killsPerRound - 1);
        }

        public void SetRicochet(int rank, float radius, float power, float retention, int pelletLimit)
        {
            RicochetRank = rank;
            _radius = radius;
            _power = power;
            _retention = retention;
            _pelletLimit = pelletLimit;
        }

        public ShotBlessings BeginVolley()
        {
            if (RefundRank == 0 && RicochetRank == 0) return null;
            if (_enemyMask == 0)
            {
                _enemyMask = LayerMask.GetMask("Enemy");
                _blockers = LayerMask.GetMask("Environment", "Default", "Gate", "Interactable");
            }
            _kills = 0;
            _struck.Clear();
            return this;
        }

        internal void RecordHit(Collider collider, Vector3 point, float damage)
        {
            if ((_enemyMask & (1 << collider.gameObject.layer)) == 0) return;
            Health enemy = collider.GetComponentInParent<Health>(true);
            if (enemy == null) return;
            if (_struck.Count == 0)
            {
                _firstPoint = point;
                _firstDamage = damage;
            }
            _struck.Add(enemy.OwnerId);
            if (!enemy.IsAlive) _kills++;
        }

        /// <returns>Rounds to put back in the firing weapon before checking for an empty magazine.</returns>
        public int FinishVolley(WeaponData data, GameObject shooter, PrefabPool effects)
        {
            if (_struck.Count == 0) return 0;
            Vector3 from = _firstPoint;
            // One chain per trigger pull, even when both barrels fired. Never inherit a headshot multiplier.
            float damage = _firstDamage * _power * Mathf.Min(_pelletLimit, data.pellets);
            for (int i = 0; i < RicochetRank && damage > 0f; i++)
            {
                Health enemy = NearestVisible(from, out Vector3 to);
                if (enemy == null) break;
                _struck.Add(enemy.OwnerId);
                Vector3 dir = (to - from).normalized;
                enemy.TakeDamage(new DamageInfo(damage, data.damageType, to, dir, shooter));
                if (!enemy.IsAlive) _kills++;
                if (effects != null && data.tracerEffect != null)
                {
                    var streak = effects.Spawn(data.tracerEffect, from, Quaternion.identity);
                    if (streak.TryGetComponent(out TracerEffect tracer)) tracer.Play(from, to);
                }
                from = to;
                damage *= _retention;
            }
            if (RefundRank == 0) return 0;
            // The last rank promises one round per killing shot, however many fall to it.
            if (_killsPerRound == 1) return _kills > 0 ? 1 : 0;
            _progress += _kills;
            int rounds = _progress / _killsPerRound;
            _progress %= _killsPerRound;
            return rounds;
        }

        private Health NearestVisible(Vector3 from, out Vector3 point)
        {
            int count;
            while ((count = Physics.OverlapSphereNonAlloc(from, _radius, _nearby, _enemyMask,
                       QueryTriggerInteraction.Ignore)) == _nearby.Length)
                System.Array.Resize(ref _nearby, _nearby.Length * 2);

            Health nearest = null;
            float best = _radius * _radius;
            point = default;
            for (int i = 0; i < count; i++)
            {
                // Only the body carries Health. Ignore child weak spots and all direct hits.
                Collider body = _nearby[i];
                if (!body.TryGetComponent(out Health enemy) || !enemy.CanTakeDamage || _struck.Contains(enemy.OwnerId))
                    continue;
                Vector3 center = body.bounds.center;
                float distance = (center - from).sqrMagnitude;
                if (distance > best || Physics.Linecast(from, center, _blockers, QueryTriggerInteraction.Ignore)) continue;
                nearest = enemy;
                point = center;
                best = distance;
            }
            return nearest;
        }
    }
}

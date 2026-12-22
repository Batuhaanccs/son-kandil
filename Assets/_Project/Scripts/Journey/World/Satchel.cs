using System;
using System.Collections.Generic;
using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>What the watchman carries besides weapons: decides whether a pickup is useful, keeps keys, relics and wards.</summary>
    public sealed class Satchel : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private Health health;
        [SerializeField] private HandLamp lamp;
        [SerializeField] private Arsenal arsenal;
        [Tooltip("Share of incoming damage a nazarlik absorbs while it lasts.")]
        [SerializeField, Range(0, 1)] private float wardAbsorption = .5f;
        [SerializeField, Min(1)] private int maxWard = 100;

        private readonly HashSet<PickupKind> _keys = new();

        public int Ward { get; private set; }
        public int Relics { get; private set; }
        public IReadOnlyCollection<PickupKind> Keys => _keys;
        private float _mercy;
        public event Action<Pickup> Taken;
        public event Action Changed;

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            context.Hardship.Changed += Weigh;
            context.Boons.Changed += Weigh;
            Weigh();
        }

        private void OnDisable()
        {
            health.Damaged -= OnDamaged;
            context.Hardship.Changed -= Weigh;
            context.Boons.Changed -= Weigh;
        }

        private void Weigh() => health.DamageTakenMultiplier =
            (Ward > 0 ? 1f - wardAbsorption : 1f) * (1f - _mercy) * context.Hardship.Current.damageTaken * context.Boons.DamageTaken;

        public bool Has(PickupKind key) => _keys.Contains(key);

        public bool TryTake(Pickup p)
        {
            if (!health.IsAlive) return false;
            switch (p.Kind)
            {
                case PickupKind.Vigor:
                case PickupKind.Kimiz:
                    if (health.Current >= health.Max) return false;
                    health.Heal(p.Amount);
                    break;
                case PickupKind.Flame:
                    if (lamp.Normalized >= .995f) return false;
                    lamp.Feed(p.Amount);
                    break;
                case PickupKind.Nazarlik:
                    if (Ward >= maxWard) return false;
                    SetWard(Ward + p.Amount);
                    break;
                case PickupKind.SunKey:
                case PickupKind.SkullKey:
                    _keys.Add(p.Kind);
                    break;
                case PickupKind.Relic:
                    Relics++;
                    break;
                case PickupKind.Weapon:
                    if (!arsenal.Give(p.Arm, p.Amount)) return false;
                    break;
                default:
                    if (!arsenal.AddAmmo(p.Kind, p.Amount)) return false;
                    break;
            }
            context.Play(p.Cue, transform.position);
            Taken?.Invoke(p);
            Changed?.Invoke();
            return true;
        }

        public void SetWard(int value)
        {
            Ward = Mathf.Clamp(value, 0, maxWard);
            Weigh();
            Changed?.Invoke();
        }

        /// <summary>Share of every blow Umay Ana takes on herself for someone who keeps falling at the same place.</summary>
        public void SetMercy(float share)
        {
            _mercy = Mathf.Clamp01(share);
            SetWard(Ward);
        }

        public void Restore(int ward, int relics, IEnumerable<PickupKind> keys)
        {
            _keys.Clear();
            foreach (PickupKind k in keys) _keys.Add(k);
            Relics = relics;
            SetWard(ward);
        }

        private void OnDamaged(DamageInfo info)
        {
            // The ward pays for what it absorbed.
            if (Ward > 0) SetWard(Ward - Mathf.CeilToInt(info.Amount * wardAbsorption / Mathf.Max(.05f, 1f - wardAbsorption)));
        }
    }
}

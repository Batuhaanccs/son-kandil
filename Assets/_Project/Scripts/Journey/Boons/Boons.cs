using System;
using System.Collections.Generic;
using System.Linq;
using SonKandil.Combat;
using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The gifts the watchman carries. Other systems ask here for one combined factor, so none of them
    /// has to know which boons exist.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class Boons : MonoBehaviour
    {
        [SerializeField] private Boon[] all = Array.Empty<Boon>();
        [SerializeField] private Health health;
        [SerializeField] private PlayerDash dash;

        private readonly List<Boon> _taken = new();
        private float _bareHealth, _bareDash;

        public event Action Changed;
        public IReadOnlyList<Boon> Taken => _taken;
        public bool AnyLeft => _taken.Count < all.Length;

        public float DamageTaken { get; private set; } = 1f;
        public float FlameDrain { get; private set; } = 1f;
        public float BurstCost { get; private set; } = 1f;
        public float BurstRadius { get; private set; } = 1f;
        public float AmmoCapacity { get; private set; } = 1f;
        public float WeaponDamage { get; private set; } = 1f;
        public float FinishHeal { get; private set; } = 1f;

        private void Awake()
        {
            _bareHealth = health.Max;
            _bareDash = dash.Cooldown;
        }

        /// <summary>Some boons that are not carried yet, in random order.</summary>
        public Boon[] Offer(int count) =>
            all.Where(b => !_taken.Contains(b)).OrderBy(_ => UnityEngine.Random.value).Take(count).ToArray();

        public void Take(Boon boon)
        {
            if (boon == null || _taken.Contains(boon)) return;
            _taken.Add(boon);
            Weigh();
        }

        public string[] Write() => _taken.Select(b => b.id).ToArray();

        public void Restore(IEnumerable<string> ids)
        {
            _taken.Clear();
            if (ids != null) _taken.AddRange(ids.Select(id => all.FirstOrDefault(b => b.id == id)).Where(b => b != null).Distinct());
            Weigh();
        }

        private float Product(Func<Boon, float> of) => _taken.Aggregate(1f, (total, b) => total * of(b));

        private void Weigh()
        {
            DamageTaken = Product(b => b.damageTaken);
            FlameDrain = Product(b => b.flameDrain);
            BurstCost = Product(b => b.burstCost);
            BurstRadius = Product(b => b.burstRadius);
            AmmoCapacity = Product(b => b.ammoCapacity);
            WeaponDamage = Product(b => b.weaponDamage);
            FinishHeal = Product(b => b.finishHeal);
            health.SetMax(_bareHealth + _taken.Sum(b => b.health));
            dash.ReduceCooldown(dash.Cooldown - _bareDash * Product(b => b.dashCooldown), .1f);
            Changed?.Invoke();
        }
    }
}

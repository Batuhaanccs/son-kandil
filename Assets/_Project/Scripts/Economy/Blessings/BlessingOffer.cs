using System;
using System.Collections.Generic;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>One free blessing per dawn. Only replacing the selection costs gold.</summary>
    public sealed class BlessingOffer : MonoBehaviour
    {
        [SerializeField] private Shop shop;
        [SerializeField] private Blessing[] pool = Array.Empty<Blessing>();
        [Tooltip("Repeatable supplies fill the remaining slots when too few upgrades are available.")]
        [SerializeField] private Blessing[] supplies = Array.Empty<Blessing>();
        [SerializeField, Range(1, 4)] private int choices = 3;
        [SerializeField, Min(1)] private int firstRerollCost = 25;
        [Tooltip("Additional gold for each repeat at the same dawn.")]
        [SerializeField, Min(1)] private int rerollCostStep = 35;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel dawnContinueRequested;

        private readonly List<Blessing> _offer = new();
        private readonly Dictionary<Blessing, int> _taken = new();
        private int _rerolls;
        private bool _paying;

        public event Action Offered;
        public IReadOnlyList<Blessing> Current => _offer;
        public int Taken(Blessing b) => _taken.TryGetValue(b, out int n) ? n : 0;
        public int RerollCost => (int)Math.Min(int.MaxValue, firstRerollCost + (long)_rerolls * rerollCostStep);
        public int Gold => shop != null && shop.Context?.Wallet != null ? shop.Gold : 0;
        public bool HasAlternatives { get; private set; }
        public bool CanReroll => AtDawn && !_paying && HasAlternatives && Gold >= RerollCost;
        private bool AtDawn => stateChannel != null && stateChannel.HasValue &&
            stateChannel.Last.Current == GameState.Dawn && !stateChannel.Last.Paused;

        private void OnEnable()
        {
            if (stateChannel != null) stateChannel.Raised += OnState;
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnState;
        }

        private void OnState(GameStateChange c)
        {
            if (c.Paused || c.Previous == c.Current) return;
            if (c.Current == GameState.Prep && c.NightIndex == 0 && c.Previous != GameState.Dawn)
                _taken.Clear();
            if (c.Current == GameState.Dawn)
            {
                _rerolls = 0;
                Draw(false);
            }
            else if (_offer.Count > 0) Clear();
        }

        private void Clear()
        {
            _offer.Clear();
            HasAlternatives = false;
            Offered?.Invoke();
        }

        private bool Eligible(Blessing b) => b != null && b.weight > 0f &&
            (b.maxTakes == 0 || Taken(b) < b.maxTakes) &&
            b.Available(stateChannel.Last.NightIndex + 1, stateChannel.Last.Endless) &&
            shop != null && shop.Context != null && b.CanApply(shop.Context);

        private void Collect(Blessing[] source, List<Blessing> candidates)
        {
            foreach (var b in source)
                if (Eligible(b) && !candidates.Contains(b)) candidates.Add(b);
        }

        private void TakeFrom(List<Blessing> candidates)
        {
            while (_offer.Count < choices && candidates.Count > 0)
            {
                float total = 0f;
                foreach (var b in candidates) total += b.weight;
                float roll = UnityEngine.Random.value * total;
                int i = 0;
                while (i < candidates.Count - 1 && roll > candidates[i].weight)
                    roll -= candidates[i++].weight;
                _offer.Add(candidates[i]);
                candidates.RemoveAt(i);
            }
        }

        public bool TryReroll() => CanReroll && Draw(true);

        private bool Draw(bool paid)
        {
            var fresh = new List<Blessing>();
            var repeats = new List<Blessing>();
            Collect(pool, fresh);
            var guaranteed = new List<Blessing>();
            if (fresh.Count < choices)
            {
                guaranteed.AddRange(fresh);
                fresh.Clear();
                Collect(supplies, fresh);
                fresh.RemoveAll(guaranteed.Contains);
            }
            int total = guaranteed.Count + fresh.Count;

            if (paid)
            {
                // Always show at least one new card. Charge before changing the offer or RNG.
                foreach (var b in _offer)
                    if (fresh.Remove(b)) repeats.Add(b);
                if (fresh.Count == 0) return false;
                _paying = true;
                try
                {
                    if (!shop.Context.Wallet.TrySpend(RerollCost)) return false;
                    _rerolls++;
                }
                finally { _paying = false; }
            }

            _offer.Clear();
            _offer.AddRange(guaranteed);
            TakeFrom(fresh);
            TakeFrom(repeats);
            HasAlternatives = total > _offer.Count;
            Offered?.Invoke();
            return true;
        }

        public void Choose(int index)
        {
            if (!AtDawn || _paying || index < 0 || index >= _offer.Count) return;
            var b = _offer[index];
            if (!Eligible(b))
            {
                Draw(false);
                return;
            }
            _offer.Clear();
            HasAlternatives = false;
            b.Apply(shop.Context);
            _taken[b] = Taken(b) + 1;
            Offered?.Invoke();
            if (dawnContinueRequested != null) dawnContinueRequested.Raise();
        }
    }
}

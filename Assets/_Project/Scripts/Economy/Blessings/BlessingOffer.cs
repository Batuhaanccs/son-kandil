using System;
using System.Collections.Generic;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>
    /// At every dawn (not the last), draws a few different blessings from the pool, weighted and
    /// skipping any that are used up or would do nothing right now. Choosing one applies it and moves
    /// on to the day. The view only listens to <see cref="Offered"/>; nothing else knows this exists.
    /// </summary>
    public sealed class BlessingOffer : MonoBehaviour
    {
        [SerializeField] private Shop shop;
        [SerializeField] private Blessing[] pool = Array.Empty<Blessing>();
        [SerializeField, Range(1, 4)] private int choices = 3;
        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Raised after a blessing is chosen, so the run continues to the day.")]
        [SerializeField] private VoidEventChannel dawnContinueRequested;

        private readonly List<Blessing> _offer = new();
        private readonly Dictionary<Blessing, int> _taken = new();

        /// <summary>A new set of choices is ready (empty when there is nothing to offer).</summary>
        public event Action Offered;
        public IReadOnlyList<Blessing> Current => _offer;
        public int Taken(Blessing b) => _taken.TryGetValue(b, out int n) ? n : 0;

        private void OnEnable()
        {
            if (stateChannel == null) return;
            stateChannel.Raised += OnState;
        }

        private void OnDisable() { if (stateChannel != null) stateChannel.Raised -= OnState; }

        private void OnState(GameStateChange c)
        {
            if (c.Paused) return;
            if (c.Current == GameState.Prep && c.NightIndex == 0 && c.Previous != GameState.Dawn) _taken.Clear(); // new run
            if (c.Current == GameState.Dawn && c.Previous != GameState.Dawn) Draw();
            else if (c.Current != GameState.Dawn && _offer.Count > 0) { _offer.Clear(); Offered?.Invoke(); }
        }

        private void Draw()
        {
            _offer.Clear();
            var context = shop != null ? shop.Context : null;
            var candidates = new List<Blessing>();
            foreach (var b in pool)
            {
                if (b == null || (b.maxTakes > 0 && Taken(b) >= b.maxTakes)) continue;
                if (context != null && b.CanApply(context)) candidates.Add(b);
            }
            for (int k = 0; k < choices && candidates.Count > 0; k++)
            {
                float total = 0f;
                foreach (var b in candidates) total += b.weight;
                float r = UnityEngine.Random.value * total;
                int pick = candidates.Count - 1;
                for (int i = 0; i < candidates.Count; i++) { r -= candidates[i].weight; if (r <= 0f) { pick = i; break; } }
                _offer.Add(candidates[pick]);
                candidates.RemoveAt(pick);
            }
            Offered?.Invoke();
        }

        /// <summary>Apply offer <paramref name="index"/> and continue to the day.</summary>
        public void Choose(int index)
        {
            if (index < 0 || index >= _offer.Count || shop == null) return;
            var b = _offer[index];
            if (b.CanApply(shop.Context)) b.Apply(shop.Context);
            _taken[b] = Taken(b) + 1;
            _offer.Clear();
            Offered?.Invoke();
            if (dawnContinueRequested != null) dawnContinueRequested.Raise();
        }
    }
}

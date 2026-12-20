using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// Runtime set of the wall torches in the scene. Torches add themselves on enable, so the wind
    /// can pick lit ones without searching the scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Runtime/Wall Torch Set", fileName = "WallTorchSet")]
    public sealed class WallTorchSet : ScriptableObject
    {
        private readonly List<WallTorch> _items = new();

        public event System.Action<WallTorch> AnyRelitByPlayer;

        public IReadOnlyList<WallTorch> Items => _items;

        internal void NotifyRelitByPlayer(WallTorch torch) => AnyRelitByPlayer?.Invoke(torch);

        public int LitCount
        {
            get
            {
                int n = 0;
                foreach (WallTorch t in _items) if (t.IsLit) n++;
                return n;
            }
        }

        public void Add(WallTorch torch) { if (!_items.Contains(torch)) _items.Add(torch); }
        public void Remove(WallTorch torch) => _items.Remove(torch);

        /// <summary>Blows out up to <paramref name="count"/> random lit torches; returns how many went out.</summary>
        public int SnuffRandom(int count)
        {
            int done = 0;
            for (int attempt = 0; attempt < count; attempt++)
            {
                int lit = LitCount;
                if (lit == 0) break;
                int pick = Random.Range(0, lit);
                foreach (WallTorch t in _items)
                {
                    if (!t.IsLit) continue;
                    if (pick-- > 0) continue;
                    t.Snuff();
                    done++;
                    break;
                }
            }
            return done;
        }

        /// <summary>Relights every torch (dawn, restart).</summary>
        public void RelightAll(bool instant)
        {
            foreach (WallTorch t in _items) if (!t.IsLit) t.Relight(instant);
        }

        /// <summary>Relights all snuffed torches via Kandil Flare wave.</summary>
        public int RelightAllByFlare()
        {
            int lit = 0;
            foreach (WallTorch t in _items)
            {
                if (t == null || t.IsLit) continue;
                t.RelightByFlare();
                lit++;
            }
            return lit;
        }

        private void OnEnable() => _items.Clear();
    }
}

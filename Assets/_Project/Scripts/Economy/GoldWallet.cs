using System;
using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>
    /// The run's gold. A shared asset so the night director (pays at dawn), the gate (repairs) and
    /// the HUD use the same purse without referencing each other. The amount is runtime-only:
    /// <see cref="WalletInitializer"/> resets it when the scene loads.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Economy/Gold Wallet", fileName = "GoldWallet")]
    public sealed class GoldWallet : ScriptableObject
    {
        [Tooltip("Gold at the start of a run.")]
        [Min(0)] public int startingGold = 30;

        [NonSerialized] private int _gold;

        /// <summary>Raised with the new amount after every change.</summary>
        public event Action<int> Changed;

        public int Gold => _gold;
        /// <summary>Multiplier on gold from kills (blessings raise it). Reset with the run.</summary>
        public float KillGoldMultiplier { get; set; } = 1f;

        /// <summary>True while Changed is raised by a run reset, so views can skip "spent" feedback.</summary>
        public bool IsResetting { get; private set; }

        public void ResetToStart()
        {
            KillGoldMultiplier = 1f;
            IsResetting = true;
            try { Set(startingGold); }
            finally { IsResetting = false; }
        }

        public void Add(int amount)
        {
            if (amount > 0) Set(_gold + amount);
        }

        public bool CanAfford(int amount) => _gold >= amount;

        /// <summary>Spends the amount if there is enough; returns false and changes nothing otherwise.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0 || _gold < amount) return false;
            Set(_gold - amount);
            return true;
        }

        private void Set(int value)
        {
            _gold = Mathf.Max(0, value);
            Changed?.Invoke(_gold);
        }
    }
}

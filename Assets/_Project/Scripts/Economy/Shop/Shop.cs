using System;
using SonKandil.AI.Agents.Guard;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Interaction;
using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>
    /// The day-time market: spends the wallet's gold on <see cref="ShopItem"/>s. Open only during
    /// Prep (the stall opens it, the view or Esc closes it); counts purchases per run. The view only
    /// listens to <see cref="Changed"/>; the input bridge listens to the open/closed channel.
    /// </summary>
    public sealed class Shop : MonoBehaviour
    {
        [SerializeField] private GoldWallet wallet;
        [SerializeField] private ShopItem[] items = Array.Empty<ShopItem>();

        [Header("What the items act on")]
        [SerializeField] private PlayerWeaponController weapons;
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerDash dash;
        [SerializeField] private Health gateHealth;
        [SerializeField] private GuardRoster guards;
        [SerializeField] private BarrelSupply barrels;
        [SerializeField] private SonKandil.AI.Core.LanternSupply lanterns;

        [Header("Channels")]
        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Raised with true when the shop opens and false when it closes (input mode, HUD).")]
        [SerializeField] private BoolEventChannel shopOpenChannel;
        [Tooltip("Raised by the input bridge when Esc is pressed while the shop is open.")]
        [SerializeField] private VoidEventChannel closeRequested;

        private ShopContext _context;
        private int[] _bought;

        /// <summary>Anything the view shows changed (opened, closed, bought).</summary>
        public event Action Changed;

        public bool IsOpen { get; private set; }
        public bool CanOpen { get; private set; }
        public int Gold => wallet.Gold;
        /// <summary>The scene objects items act on; dawn blessings use the same context.</summary>
        public ShopContext Context => _context;
        public int Count => items.Length;
        public ShopItem Item(int i) => items[i];
        public int Bought(int i) => _bought[i];
        /// <summary>Current price of item i (grows with each purchase for tiered upgrades).</summary>
        public int Price(int i) => items[i].PriceFor(_bought[i]);

        private void Awake()
        {
            _context = new ShopContext { Wallet = wallet, Weapons = weapons, PlayerHealth = playerHealth, Dash = dash, GateHealth = gateHealth, Guards = guards, Barrels = barrels, Lanterns = lanterns };
            _bought = new int[items.Length];
        }

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            wallet.Changed += OnGold;
            if (closeRequested != null) closeRequested.Raised += Close;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            wallet.Changed -= OnGold;
            if (closeRequested != null) closeRequested.Raised -= Close;
        }

        private void OnState(GameStateChange c)
        {
            CanOpen = c.Current == GameState.Prep && !c.Paused;
            if (!CanOpen) Close();
        }

        private void OnGold(int gold) => Changed?.Invoke();

        public void Open()
        {
            if (!CanOpen || IsOpen) return;
            IsOpen = true;
            if (shopOpenChannel != null) shopOpenChannel.Raise(true);
            Changed?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (shopOpenChannel != null) shopOpenChannel.Raise(false);
            Changed?.Invoke();
        }

        /// <summary>Why item i cannot be bought right now (null = it can).</summary>
        public string BlockReason(int i)
        {
            ShopItem item = items[i];
            if (item.maxPurchases > 0 && _bought[i] >= item.maxPurchases) return "Tükendi";
            if (!item.CanApply(_context, out string reason)) return reason;
            if (!wallet.CanAfford(Price(i))) return "Altın yetmiyor";
            return null;
        }

        public bool CanAfford(int i) => wallet.CanAfford(Price(i));

        /// <summary>True when the only thing stopping the purchase is gold (show the price in red, not a reason).</summary>
        public bool OnlyGoldMissing(int i)
        {
            ShopItem item = items[i];
            if (item.maxPurchases > 0 && _bought[i] >= item.maxPurchases) return false;
            return item.CanApply(_context, out _) && !wallet.CanAfford(Price(i));
        }

        public bool TryBuy(int i)
        {
            if (!IsOpen || i < 0 || i >= items.Length || BlockReason(i) != null) return false;
            if (!wallet.TrySpend(Price(i))) return false;
            items[i].Apply(_context);
            _bought[i]++;
            Changed?.Invoke(); // the wallet already raised once; this covers items whose state changed
            return true;
        }
    }
}

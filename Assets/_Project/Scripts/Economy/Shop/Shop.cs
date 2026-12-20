using System;
using System.Collections.Generic;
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
    /// Each courtyard stall (<see cref="Vendors.Vendor"/>) opens it with its own stock, title and
    /// greeting: the shop then lists only those items.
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

        [Header("Default stall")]
        [SerializeField] private string defaultTitle = "Çarşı";

        private ShopContext _context;
        private bool[] _listed;
        private float[] _multipliers;

        /// <summary>Anything the view shows changed (opened, closed, bought).</summary>
        public event Action Changed;

        public bool IsOpen { get; private set; }
        public bool CanOpen { get; private set; }
        public int Gold => wallet.Gold;
        /// <summary>The scene objects items act on; dawn blessings use the same context.</summary>
        public ShopContext Context => _context;
        public int Count => items.Length;
        public ShopItem Item(int i) => items[i];
        public int Bought(int i) => _context.Granted(items[i]);
        /// <summary>Current price of item i (grows with each purchase for tiered upgrades).</summary>
        public int Price(int i)
        {
            int price = items[i].PriceFor(Bought(i));
            return _multipliers == null ? price : Mathf.CeilToInt(price * _multipliers[i]);
        }
        /// <summary>True when item i belongs to the stall that is open now.</summary>
        public bool IsListed(int i) => _listed == null || _listed[i];
        /// <summary>Title of the open stall.</summary>
        public string Title { get; private set; }
        /// <summary>What the stall keeper said when the shop opened (may be empty).</summary>
        public string Greeting { get; private set; }

        private void Awake()
        {
            _context = new ShopContext { Wallet = wallet, Weapons = weapons, PlayerHealth = playerHealth, Dash = dash, GateHealth = gateHealth, Guards = guards, Barrels = barrels, Lanterns = lanterns };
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
            if (!c.Paused && c.Previous != c.Current)
            {
                if (c.Current == GameState.Night) _context.StartNight();
                else if (c.Previous == GameState.Night) _context.EndNight();
            }
            CanOpen = c.Current == GameState.Prep && !c.Paused;
            if (!CanOpen) Close();
        }

        private void OnGold(int gold) => Changed?.Invoke();

        /// <summary>Open with every item (the old single market).</summary>
        public void Open() => Open(null, defaultTitle, "");

        /// <summary>Open a stall: only <paramref name="stock"/> is listed (null = everything).</summary>
        public void Open(ShopItem[] stock, string title, string greeting) =>
            Open(stock, title, greeting, null, 1f);

        public void Open(ShopItem[] stock, string title, string greeting,
            ICollection<ShopItem> replacement, float priceMultiplier)
        {
            if (!CanOpen || IsOpen) return;
            _listed = null;
            _multipliers = null;
            if (stock != null)
            {
                _listed = new bool[items.Length];
                if (replacement != null && replacement.Count > 0) _multipliers = new float[items.Length];
                for (int i = 0; i < items.Length; i++)
                {
                    bool regular = Array.IndexOf(stock, items[i]) >= 0;
                    bool extra = !regular && _multipliers != null && replacement.Contains(items[i]);
                    _listed[i] = regular || extra;
                    if (_multipliers != null) _multipliers[i] = extra ? Mathf.Max(1f, priceMultiplier) : 1f;
                }
            }
            Title = string.IsNullOrEmpty(title) ? defaultTitle : title;
            Greeting = greeting ?? "";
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
            if (!_context.CanGrant(items[i], out string reason, purchase: true)) return reason;
            if (!wallet.CanAfford(Price(i))) return "Altın yetmiyor";
            return null;
        }

        public bool CanAfford(int i) => wallet.CanAfford(Price(i));

        /// <summary>True when the only thing stopping the purchase is gold (show the price in red, not a reason).</summary>
        public bool OnlyGoldMissing(int i)
        {
            return _context.CanGrant(items[i], out _, purchase: true) && !wallet.CanAfford(Price(i));
        }

        public bool TryBuy(int i)
        {
            if (!IsOpen || i < 0 || i >= items.Length || !IsListed(i) || BlockReason(i) != null) return false;
            if (!wallet.TrySpend(Price(i))) return false;
            _context.Grant(items[i]);
            Changed?.Invoke(); // the wallet already raised once; this covers items whose state changed
            return true;
        }
    }
}

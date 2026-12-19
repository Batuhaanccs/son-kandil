using System;
using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Core.GameFlow;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Economy.Vendors
{
    /// <summary>
    /// A rescued traveler's stall in the courtyard. Hidden until that traveler has been brought in;
    /// from the next day on it stands there with its wares. Looking at the keeper and pressing Interact
    /// opens the shop with only this stall's stock. At night the keeper shelters indoors, so the stall
    /// is empty. The innkeeper is <see cref="alwaysPresent"/>: the run starts with one stall.
    /// </summary>
    public sealed class Vendor : MonoBehaviour, IInteractable, IAnchoredInteractable
    {
        [SerializeField] private TravelerProfile profile;
        [Tooltip("Shown at the top of the shop, e.g. \"Hasan Usta'nın Örsü\".")]
        [SerializeField] private string stallTitle = "Tezgâh";
        [Tooltip("One greeting per line; a random one is shown each time the stall is opened.")]
        [SerializeField, TextArea(2, 5)] private string greetings = "";
        [SerializeField] private ShopItem[] stock = Array.Empty<ShopItem>();
        [Tooltip("Present from the first day (the innkeeper), without being rescued.")]
        [SerializeField] private bool alwaysPresent;

        [Header("Replacement goods")]
        [Tooltip("One lost keeper per fallback item. Repeat the keeper to offer several items.")]
        [SerializeField] private TravelerProfile[] fallbackFor = Array.Empty<TravelerProfile>();
        [SerializeField] private ShopItem[] fallbackStock = Array.Empty<ShopItem>();
        [SerializeField, Min(1f)] private float fallbackPriceMultiplier = 1.5f;
        private readonly List<ShopItem> _replacement = new();

        [Header("Scene")]
        [SerializeField] private GameObject coveredRoot;
        [SerializeField] private Shop shop;
        [SerializeField] private RescueLedger ledger;
        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Keeper sprite, stall props and lights: shown only while the stall is open for trade.")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Collider interactCollider;
        [Tooltip("Where the prompt marker sits (above the keeper's head).")]
        [SerializeField] private Transform promptAnchor;

        private bool _present;
        private bool _day;

        public TravelerProfile Profile => profile;
        public string StallTitle => stallTitle;
        public bool Present => _present;

        public bool CanInteract => _present && shop != null && shop.CanOpen && !shop.IsOpen;
        public string Prompt => $"{KeeperName}\n{stallTitle}";
        public float HoldDuration => 0f;
        public bool RepeatHold => false;

        private string KeeperName => profile != null ? profile.displayName : stallTitle;

        private void OnEnable()
        {
            if (ledger != null)
            {
                ledger.Added += OnLedgerChanged;
                ledger.LostForGood += OnLedgerChanged;
            }
            if (stateChannel != null)
            {
                stateChannel.Raised += OnState;
                if (stateChannel.HasValue) OnState(stateChannel.Last);
            }
            Refresh(); // a traveler rescued at night opens the stall on the next state change (dawn)
        }

        private void OnDisable()
        {
            if (ledger != null)
            {
                ledger.Added -= OnLedgerChanged;
                ledger.LostForGood -= OnLedgerChanged;
            }
            if (stateChannel != null) stateChannel.Raised -= OnState;
        }

        private void OnLedgerChanged(TravelerProfile changed)
        {
            if (changed == profile) Refresh();
        }

        private void OnState(GameStateChange change)
        {
            if (change.Paused) return;
            // Keepers trade by day; at night they shelter (and the dawn summary is a menu over the courtyard).
            _day = change.Current == GameState.Prep || change.Current == GameState.Dawn || change.Current == GameState.MainMenu;
            Refresh();
        }

        private void Refresh()
        {
            bool unlocked = alwaysPresent || (ledger != null && ledger.Has(profile));
            bool covered = _day && ledger != null && ledger.IsLostForGood(profile);
            _present = unlocked && _day && !covered;
            if (coveredRoot != null) coveredRoot.SetActive(covered);
            if (visualRoot != null && visualRoot.activeSelf != _present) visualRoot.SetActive(_present);
            if (interactCollider != null) interactCollider.enabled = _present;
        }

        public void Interact()
        {
            if (!CanInteract) return;
            _replacement.Clear();
            if (ledger != null && fallbackFor != null && fallbackStock != null)
            {
                int count = Mathf.Min(fallbackFor.Length, fallbackStock.Length);
                for (int i = 0; i < count; i++)
                    if (fallbackStock[i] != null && ledger.IsLostForGood(fallbackFor[i]))
                        _replacement.Add(fallbackStock[i]);
            }
            shop.Open(stock, stallTitle, PickGreeting(), _replacement, fallbackPriceMultiplier);
        }

        public void CompleteHold() { }

        public Vector3 PromptAnchor(Vector3 viewPoint) =>
            promptAnchor != null ? promptAnchor.position : transform.position + Vector3.up * 2f;

        private string PickGreeting()
        {
            string source = !string.IsNullOrWhiteSpace(greetings) ? greetings : profile != null ? profile.vendorGreeting : "";
            if (string.IsNullOrWhiteSpace(source)) return "";
            string[] lines = source.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            return lines.Length == 0 ? "" : lines[UnityEngine.Random.Range(0, lines.Length)].Trim();
        }
    }
}

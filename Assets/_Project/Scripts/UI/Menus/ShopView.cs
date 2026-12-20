using System.Collections.Generic;
using SonKandil.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace SonKandil.UI
{
    /// <summary>
    /// The shop panel. Builds one row per item from a template once, then only refreshes texts and
    /// button states when the shop raises Changed (open, close, purchase, gold change).
    /// Buttons call the shop; the view holds no rules of its own. Only the open stall's items are shown.
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        [SerializeField] private Shop shop;
        [SerializeField] private GameObject panel;
        [SerializeField] private ShopRowView rowTemplate;
        [SerializeField] private Transform listRoot;
        [SerializeField] private TMP_Text goldText;
        [Tooltip("Optional: the stall's name (e.g. \"Hasan Usta'nın Örsü\").")]
        [SerializeField] private TMP_Text titleText;
        [Tooltip("Optional: the keeper's greeting line.")]
        [SerializeField] private TMP_Text greetingText;
        [SerializeField] private Button closeButton;

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private FocusPanel focus;
        [SerializeField] private float greetingSpace = 90f;
        [SerializeField, Min(0)] private float flashDuration = 0.15f;
        [SerializeField] private Color goldFlash = new Color32(255, 240, 207, 255);

        private Color _goldColor;
        private Vector2 _listPosition, _listSize;
        private GameObject _lastSelected;
        private ShopRowView _highlighted;
        private float _remaining;
        private bool _buying;

        private readonly List<ShopRowView> _rows = new();

        private void Awake()
        {
            _goldColor = goldText.color;
            if (scroll != null)
            {
                var rect = (RectTransform)scroll.transform;
                _listPosition = rect.anchoredPosition;
                _listSize = rect.sizeDelta;
            }
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < shop.Count; i++)
            {
                ShopRowView row = Instantiate(rowTemplate, listRoot);
                row.gameObject.SetActive(true);
                int index = i; // captured per row
                row.BuyButton.onClick.AddListener(() => Buy(index));
                _rows.Add(row);
            }
            if (closeButton != null) closeButton.onClick.AddListener(shop.Close);
        }

        private void OnEnable()
        {
            shop.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => shop.Changed -= Refresh;

        private void Buy(int index)
        {
            // Spending and granting both notify the view. Present the final state once.
            _buying = true;
            bool bought;
            try { bought = shop.TryBuy(index); }
            finally { _buying = false; }
            Refresh();
            if (!bought || !shop.IsOpen) return;
            ClearFlash();
            _highlighted = _rows[index];
            _remaining = flashDuration;
            if (focus != null && _highlighted.BuyButton.interactable)
                focus.Prefer(_highlighted.BuyButton);
        }

        private void ClearFlash()
        {
            if (_highlighted != null) _highlighted.Highlight(0f);
            _highlighted = null;
            goldText.color = _goldColor;
        }

        private void LateUpdate()
        {
            if (!shop.IsOpen) return;
            if (_highlighted != null)
            {
                if (_remaining <= 0f) ClearFlash();
                else
                {
                    float t = _remaining / flashDuration;
                    goldText.color = Color.Lerp(_goldColor, goldFlash, t);
                    _highlighted.Highlight(t);
                    _remaining -= Time.unscaledDeltaTime;
                }
            }

            // React only to a new selection, so manual wheel scrolling remains possible.
            if (scroll == null || EventSystem.current == null) return;
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            if (selected == _lastSelected) return;
            _lastSelected = selected;
            if (selected == null || !selected.transform.IsChildOf(listRoot)) return;
            var row = selected.GetComponentInParent<ShopRowView>();
            if (row == null) return;
            RectTransform rect = (RectTransform)row.transform;
            RectTransform content = scroll.content;
            float top = -rect.anchoredPosition.y - (1f - rect.pivot.y) * rect.rect.height;
            float bottom = top + rect.rect.height;
            float height = scroll.viewport.rect.height;
            var pos = content.anchoredPosition;
            if (top < pos.y || rect.rect.height > height) pos.y = top;
            else if (bottom > pos.y + height) pos.y = bottom - height;
            else return;
            scroll.StopMovement();
            content.anchoredPosition = pos;
        }

        private void Refresh()
        {
            if (_buying) return;
            bool opening = !panel.activeSelf && shop.IsOpen;
            panel.SetActive(shop.IsOpen);
            if (!shop.IsOpen)
            {
                ClearFlash();
                return;
            }
            goldText.text = $"{shop.Gold} altın";
            if (titleText != null) titleText.text = shop.Title;
            bool greeted = greetingText != null && !string.IsNullOrWhiteSpace(shop.Greeting);
            if (greetingText != null)
            {
                greetingText.text = greeted ? $"“{shop.Greeting}”" : "";
                greetingText.gameObject.SetActive(greeted);
            }
            if (scroll != null)
            {
                var rect = (RectTransform)scroll.transform;
                Vector2 extra = greeted ? Vector2.zero : Vector2.up * greetingSpace;
                rect.anchoredPosition = _listPosition + extra;
                rect.sizeDelta = _listSize + extra;
                if (opening)
                {
                    scroll.StopMovement();
                    scroll.content.anchoredPosition = Vector2.zero;
                }
            }

            Button first = null, previous = null;
            for (int i = 0; i < _rows.Count; i++)
            {
                ShopRowView row = _rows[i];
                bool listed = shop.IsListed(i);
                if (row.gameObject.activeSelf != listed) row.gameObject.SetActive(listed);
                if (!listed) continue;
                ShopItem item = shop.Item(i);
                string blocked = shop.BlockReason(i);
                int bought = shop.Bought(i);
                string tier = item.maxPurchases > 0 ? $"{bought}/{item.maxPurchases}" : "";
                string description = item.description;
                if (item is HireGuardItem && shop.Context.Guards != null)
                {
                    var roster = shop.Context.Guards;
                    tier = $"{roster.Count}/{roster.Capacity}";
                    if (roster.GatePlating > 0f)
                        description = $"Boşta kapıyı onarır. Kapı zırhı %{roster.GatePlating * 100f:0}.";
                }
                if (item is WeaponUpgradeItem upgrade && upgrade.HasMastery)
                {
                    int rank = bought - upgrade.maxPurchases;
                    if (rank < 0)
                        tier += "   ·   Ardından sınırsız nakış";
                    else
                    {
                        tier = rank == 0 ? "Nakış açıldı" : $"Nakış {rank}   ·   Temel hasar +%{rank * upgrade.engravingDamage * 100f:0.#}";
                        description = $"Sonraki nakış: temel hasar +%{upgrade.engravingDamage * 100f:0.#}";
                        description += rank switch
                        {
                            0 => $", mermi {upgrade.extraPenetration} hedef daha deler.",
                            1 => $", atış aralığı -%{upgrade.intervalReduction * 100f:0.#}.",
                            2 => $", saçılma -%{upgrade.spreadReduction * 100f:0.#}.",
                            _ => "."
                        };
                    }
                }
                bool poor = blocked != null && !shop.CanAfford(i) && shop.OnlyGoldMissing(i);
                string label = blocked == null || poor ? $"{shop.Price(i)} altın" : blocked;
                row.Show(item.displayName, tier, description, label, blocked == null, poor);
                if (blocked != null) continue;
                if (first == null) first = row.BuyButton;
                Link(previous, row.BuyButton);
                previous = row.BuyButton;
            }
            Link(previous, closeButton);
            if (scroll != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            _lastSelected = null;
            var events = EventSystem.current;
            var selected = events == null ? null : events.currentSelectedGameObject;
            if (focus != null && (opening || selected == null || !selected.transform.IsChildOf(panel.transform)
                || !selected.TryGetComponent<Selectable>(out var control) || !control.IsInteractable()))
                focus.Prefer(first != null ? first : closeButton);
        }

        private static void Link(Button above, Button below)
        {
            if (above != null)
            {
                var navigation = above.navigation;
                navigation.selectOnDown = below;
                above.navigation = navigation;
            }
            if (below != null)
                below.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = above };
        }
    }
}

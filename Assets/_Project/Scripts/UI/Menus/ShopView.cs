using System.Collections.Generic;
using SonKandil.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

        private readonly List<ShopRowView> _rows = new();

        private void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < shop.Count; i++)
            {
                ShopRowView row = Instantiate(rowTemplate, listRoot);
                row.gameObject.SetActive(true);
                int index = i; // captured per row
                row.BuyButton.onClick.AddListener(() => shop.TryBuy(index));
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

        private void Refresh()
        {
            panel.SetActive(shop.IsOpen);
            if (!shop.IsOpen) return;
            goldText.text = $"Altın: {shop.Gold}";
            if (titleText != null) titleText.text = shop.Title;
            if (greetingText != null)
            {
                greetingText.text = string.IsNullOrEmpty(shop.Greeting) ? "" : $"“{shop.Greeting}”";
                greetingText.gameObject.SetActive(!string.IsNullOrEmpty(shop.Greeting));
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                bool listed = shop.IsListed(i);
                if (_rows[i].gameObject.activeSelf != listed) _rows[i].gameObject.SetActive(listed);
                if (!listed) continue;
                ShopItem item = shop.Item(i);
                string blocked = shop.BlockReason(i);
                string limit = item.maxPurchases > 0 ? $"  <size=70%>({shop.Bought(i)}/{item.maxPurchases})</size>" : "";
                bool tooPoor = blocked != null && !shop.CanAfford(i) && shop.OnlyGoldMissing(i);
                string button = blocked == null ? $"{shop.Price(i)} altın"
                    : tooPoor ? $"<color=#ff7766>{shop.Price(i)} altın</color>"
                    : $"<color=#BDD2E4>{blocked}</color>";
                _rows[i].Show(item.displayName + limit, item.description, button, blocked == null);
            }
        }
    }
}

using System.Collections.Generic;
using SonKandil.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Dawn panel cards for the blessing choice. Builds one card per offered blessing from a
    /// template; the plain "continue" button is shown only when there is nothing to choose.
    /// </summary>
    public sealed class BlessingView : MonoBehaviour
    {
        [SerializeField] private BlessingOffer offer;
        [SerializeField] private Button cardTemplate;
        [SerializeField] private Transform cardRoot;
        [SerializeField] private GameObject continueButton;
        [SerializeField] private GameObject heading;
        [SerializeField] private Button rerollButton;
        [SerializeField] private TMP_Text rerollLabel;

        private readonly List<Button> _cards = new();

        private void Awake() => cardTemplate.gameObject.SetActive(false);

        private void OnEnable()
        {
            if (offer == null) return;
            if (rerollButton != null) rerollButton.onClick.AddListener(Reroll);
            offer.Offered += Rebuild;
            Rebuild();
        }

        private void OnDisable()
        {
            if (offer != null) offer.Offered -= Rebuild;
            if (rerollButton != null) rerollButton.onClick.RemoveListener(Reroll);
        }

        private void Reroll() => offer.TryReroll();

        private void Rebuild()
        {
            foreach (var c in _cards)
            {
                if (c == null) continue;
                c.gameObject.SetActive(false);
                Destroy(c.gameObject);
            }
            _cards.Clear();
            var list = offer.Current;
            for (int i = 0; i < list.Count; i++)
            {
                int index = i;
                Button card = Instantiate(cardTemplate, cardRoot);
                card.gameObject.SetActive(true);
                var texts = card.GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 0) texts[0].text = list[i].displayName;
                if (texts.Length > 1) texts[1].text = list[i].description;
                if (texts.Length > 2) texts[2].text = list[i].flavour;
                card.onClick.AddListener(() => offer.Choose(index));
                _cards.Add(card);
            }
            bool choosing = list.Count > 0;
            if (continueButton != null) continueButton.SetActive(!choosing);
            if (heading != null) heading.SetActive(choosing);
            if (rerollButton != null)
            {
                rerollButton.gameObject.SetActive(choosing && offer.HasAlternatives);
                rerollButton.interactable = offer.CanReroll;
                if (rerollLabel != null)
                    rerollLabel.text = $"Yenile  ·  {offer.RerollCost} altın     Kese {offer.Gold}";
            }
        }
    }
}

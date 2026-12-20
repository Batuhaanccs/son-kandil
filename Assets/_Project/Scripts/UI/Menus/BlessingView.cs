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

        [SerializeField] private TMP_Text purse;
        [SerializeField] private FocusPanel focus;
        private readonly List<BlessingCard> _cards = new();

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
            var list = offer.Current;
            while (_cards.Count < list.Count)
            {
                int index = _cards.Count;
                var card = Instantiate(cardTemplate, cardRoot);
                card.onClick.AddListener(() => offer.Choose(index));
                _cards.Add(card.GetComponent<BlessingCard>());
            }
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                card.gameObject.SetActive(i < list.Count);
                if (i < list.Count) card.Show(list[i]);
            }
            if (purse) purse.text = $"{offer.Gold} altın";
            bool choosing = list.Count > 0;
            if (continueButton != null) continueButton.SetActive(!choosing);
            if (heading != null) heading.SetActive(choosing);
            if (focus) focus.Prefer(choosing ? _cards[0].GetComponent<Button>() : continueButton.GetComponent<Button>());
            if (rerollButton != null)
            {
                rerollButton.gameObject.SetActive(choosing && offer.HasAlternatives);
                rerollButton.interactable = offer.CanReroll;
                if (rerollLabel != null)
                    rerollLabel.text = $"Yenile · {offer.RerollCost} altın";
            }
        }
    }
}


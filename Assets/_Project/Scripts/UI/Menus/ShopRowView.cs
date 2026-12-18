using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>One line of the shop list: name, description, price and the buy button.</summary>
    public sealed class ShopRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buttonLabel;

        public Button BuyButton => buyButton;

        public void Show(string title, string description, string buttonText, bool interactable)
        {
            nameText.text = title;
            descriptionText.text = description;
            buttonLabel.text = buttonText;
            buyButton.interactable = interactable;
        }
    }
}

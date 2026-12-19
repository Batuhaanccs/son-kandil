using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Economy
{
    /// <summary>The merchant's stall in the courtyard: look at it by day and press Interact to open the shop.</summary>
    public sealed class ShopStall : MonoBehaviour, IInteractable
    {
        [SerializeField] private Shop shop;
        [SerializeField] private string prompt = "Alışveriş yap\nPazar tezgâhı";

        public bool CanInteract => shop != null && shop.CanOpen && !shop.IsOpen;
        public string Prompt => prompt;
        public float HoldDuration => 0f;
        public bool RepeatHold => false;

        public void Interact() => shop.Open();
        public void CompleteHold() { }
    }
}

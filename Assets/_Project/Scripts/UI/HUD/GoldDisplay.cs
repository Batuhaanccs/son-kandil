using SonKandil.Economy;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>The wallet's gold on the HUD. Updated only when the amount changes.</summary>
    public sealed class GoldDisplay : MonoBehaviour
    {
        [SerializeField] private GoldWallet wallet;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string format = "Altın: {0}";

        private void OnEnable()
        {
            wallet.Changed += Show;
            Show(wallet.Gold);
        }

        private void OnDisable() => wallet.Changed -= Show;

        private void Show(int gold)
        {
            if (label != null) label.text = string.Format(format, gold);
        }
    }
}

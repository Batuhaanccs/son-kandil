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
        [SerializeField] private string format = "<mspace=0.65em>{0}</mspace>";
        [SerializeField] private TMP_Text deltaText;
        [SerializeField] private CanvasGroup deltaGroup;
        [SerializeField] private Color gainColor = new Color32(255, 196, 101, 255);
        [SerializeField] private Color spendColor = new Color32(255, 240, 207, 255);
        [SerializeField, Min(0)] private float holdSeconds = .9f, fadeSeconds = .15f;

        private int _previous;
        private float _remaining;

        private void OnEnable()
        {
            wallet.Changed += Show;
            _remaining = 0;
            if (deltaGroup != null) deltaGroup.alpha = 0;
            _previous = wallet.Gold;
            Show(_previous);
        }

        private void OnDisable() => wallet.Changed -= Show;

        private void Show(int gold)
        {
            int delta = gold - _previous;
            _previous = gold;
            label.text = string.Format(format, gold);
            // A new run resets the purse to its starting amount: that is not a purchase.
            bool reset = delta < 0 && gold == wallet.startingGold;
            if (delta == 0 || reset || deltaGroup == null || deltaText == null || !isActiveAndEnabled) return;
            deltaText.color = delta > 0 ? gainColor : spendColor;
            deltaText.text = delta.ToString("+0;-0;0");
            _remaining = holdSeconds + fadeSeconds;
            deltaGroup.alpha = _remaining > 0 ? 1 : 0;
        }

        private void Update()
        {
            if (_remaining <= 0) return;
            _remaining -= Time.unscaledDeltaTime;
            deltaGroup.alpha = _remaining <= 0 ? 0 : _remaining >= fadeSeconds ? 1 : _remaining / fadeSeconds;
        }
    }
}

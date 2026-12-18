using SonKandil.Combat;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Weapon name and ammo counter. Updated only when an event arrives, never per frame.</summary>
    public sealed class AmmoDisplay : MonoBehaviour
    {
        [SerializeField] private AmmoEventChannel ammoChannel;
        [SerializeField] private WeaponEventChannel weaponChannel;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private Color normalColor = new Color(0.95f, 0.9f, 0.8f);
        [SerializeField] private Color emptyColor = new Color(1f, 0.35f, 0.3f);
        [SerializeField] private string reloadingLabel = "DOLDURULUYOR";

        private void OnEnable()
        {
            ammoChannel.Raised += OnAmmo;
            weaponChannel.Raised += OnWeapon;
        }

        private void OnDisable()
        {
            ammoChannel.Raised -= OnAmmo;
            weaponChannel.Raised -= OnWeapon;
        }

        private void OnWeapon(WeaponData weapon)
        {
            if (weaponNameText != null) weaponNameText.text = weapon != null ? weapon.displayName : string.Empty;
        }

        private void OnAmmo(AmmoState state)
        {
            if (ammoText == null) return;
            if (state.Reloading)
            {
                ammoText.text = reloadingLabel;
                ammoText.color = normalColor;
                return;
            }

            string reserve = state.Reserve < 0 ? "∞" : state.Reserve.ToString();
            ammoText.text = $"{state.Magazine} <size=60%>/ {reserve}</size>";
            ammoText.color = state.Magazine == 0 ? emptyColor : normalColor;
        }
    }
}

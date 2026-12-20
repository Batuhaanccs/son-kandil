using SonKandil.Combat;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Weapon name and ammo counter. Only the flash runs between events.</summary>
    public sealed class AmmoDisplay : MonoBehaviour
    {
        [SerializeField] private AmmoEventChannel ammoChannel;
        [SerializeField] private WeaponEventChannel weaponChannel;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private Color normalColor = new Color32(255, 240, 207, 255);
        [SerializeField] private Color emptyColor = new Color32(255, 121, 95, 255);
        [SerializeField] private string reloadingLabel = "Dolduruluyor";
        [SerializeField] private TMP_Text reserveText;
        [SerializeField] private Color shotColor = new Color32(255, 196, 101, 255);
        [SerializeField, Min(0)] private float shotSeconds = .09f;
        [SerializeField] private float numberSize = 64, reloadSize = 36;

        private int _magazine = -1;
        private float _flash;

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
            _magazine = -1;
            _flash = 0;
            if (weaponNameText != null) weaponNameText.text = weapon != null ? weapon.displayName : string.Empty;
        }

        private void OnAmmo(AmmoState state)
        {
            if (ammoText == null) return;
            bool shot = !state.Reloading && state.Magazine < _magazine;
            _magazine = state.Magazine;
            _flash = shot ? shotSeconds : 0;
            ammoText.fontSize = state.Reloading ? reloadSize : numberSize;
            if (state.Reloading) ammoText.text = reloadingLabel;
            else ammoText.SetText("<mspace=0.6em>{0}</mspace>", _magazine);
            if (reserveText != null)
            {
                if (state.Reserve < 0) reserveText.text = "∞";
                else reserveText.SetText("<mspace=0.65em>{0}</mspace>", state.Reserve);
            }
            ammoText.color = _flash > 0 ? shotColor : state.Reloading ? normalColor : RestColor;
        }

        private Color RestColor => _magazine == 0 ? emptyColor : normalColor;

        private void Update()
        {
            if (_flash <= 0) return;
            _flash -= Time.deltaTime;
            if (_flash <= 0) ammoText.color = RestColor;
        }
    }
}

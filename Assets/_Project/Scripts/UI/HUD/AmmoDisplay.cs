using System.Collections.Generic;
using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Weapon name, ammo counter, compact RMB alternate-fire hint and the pictures of the unlocked weapons.
    /// Only the shot flash runs between events.
    /// </summary>
    public sealed class AmmoDisplay : MonoBehaviour
    {
        [SerializeField] private AmmoEventChannel ammoChannel;
        [SerializeField] private WeaponEventChannel weaponChannel;
        [SerializeField] private WeaponData[] slotOrder;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text weaponNameText;
        [SerializeField] private Color normalColor = new Color32(255, 240, 207, 255);
        [SerializeField] private Color emptyColor = new Color32(255, 121, 95, 255);
        [SerializeField] private string reloadingLabel = "Dolduruluyor";
        [SerializeField] private TMP_Text reserveText;
        [SerializeField] private Color shotColor = new Color32(255, 196, 101, 255);
        [SerializeField, Min(0)] private float shotSeconds = .09f;
        [SerializeField, Min(.1f)] private float recoverySeconds = .75f;
        [SerializeField] private float numberSize = 64, reloadSize = 36;
        [Header("Around the plate")]
        [SerializeField] private TMP_Text altHintText;
        [Tooltip("Short notes such as a recovered cartridge.")]
        [SerializeField] private TMP_Text noteText;
        [Tooltip("One picture per weapon, in slot order. Locked weapons stay hidden.")]
        [SerializeField] private RawImage[] slotIcons;
        [SerializeField, Range(0, 1)] private float idleSlotAlpha = .42f;

        private readonly HashSet<WeaponData> _seenUnlocked = new();
        private WeaponData _currentWeapon;
        private int _magazine = -1;
        private float _flash;
        private float _recovery;

        private void Awake()
        {
            if (slotOrder == null) return;
            foreach (WeaponData weapon in slotOrder)
                if (weapon != null && weapon.unlockedAtStart) _seenUnlocked.Add(weapon);
        }

        private void OnEnable()
        {
            ammoChannel.Raised += OnAmmo;
            weaponChannel.Raised += OnWeapon;
            RefreshHints();
        }

        private void OnDisable()
        {
            ammoChannel.Raised -= OnAmmo;
            weaponChannel.Raised -= OnWeapon;
        }

        private void OnWeapon(WeaponData weapon)
        {
            _currentWeapon = weapon;
            if (weapon != null) _seenUnlocked.Add(weapon);
            _magazine = -1;
            _flash = 0;
            _recovery = 0;
            if (noteText != null) noteText.text = string.Empty;
            if (weaponNameText != null) weaponNameText.text = weapon != null ? weapon.displayName : string.Empty;
            RefreshHints();
        }

        private void RefreshHints()
        {
            if (altHintText != null) altHintText.text = AltFireHint(_currentWeapon);
            if (slotIcons == null || slotOrder == null) return;
            for (int i = 0; i < slotIcons.Length && i < slotOrder.Length; i++)
            {
                WeaponData weapon = slotOrder[i];
                bool held = weapon != null && weapon == _currentWeapon;
                slotIcons[i].gameObject.SetActive(held || _seenUnlocked.Contains(weapon));
                slotIcons[i].color = new Color(1f, 1f, 1f, held ? 1f : idleSlotAlpha);
            }
        }

        private static string AltFireHint(WeaponData weapon)
        {
            if (weapon == null) return string.Empty;
            if (weapon.altFireMode == WeaponAltFireMode.RapidFan) return "[Sağ Tık] Seri Horoz";
            if (weapon.altFireMode == WeaponAltFireMode.DoubleShock) return "[Sağ Tık] Çift Namlu";
            return weapon.pellets == 1 && weapon.range >= 90f ? "[Sağ Tık] 3× Dürbün" : string.Empty;
        }

        private void OnAmmo(AmmoState state)
        {
            if (ammoText == null) return;
            bool shot = !state.Reloading && (state.Magazine < _magazine || state.Recovered);
            if (state.Recovered && noteText != null)
            {
                _recovery = recoverySeconds;
                noteText.text = "Fişek geri geldi";
            }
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
            if (_recovery > 0f)
            {
                _recovery -= Time.deltaTime;
                if (_recovery <= 0f) noteText.text = string.Empty;
            }
            if (_flash <= 0) return;
            _flash -= Time.deltaTime;
            if (_flash <= 0) ammoText.color = RestColor;
        }
    }
}

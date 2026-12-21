using System.Collections.Generic;
using SonKandil.Combat;
using TMPro;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Weapon name, ammo counter, compact RMB alternate-fire hint and unlocked weapon slot strip (1 · 2 · 3).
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
        [SerializeField] private Color altHintColor = new Color32(228, 186, 106, 232);

        private readonly HashSet<WeaponData> _seenUnlocked = new();
        private TMP_Text _altHintText;
        private TMP_Text _slotsText;
        private WeaponData _currentWeapon;
        private int _magazine = -1;
        private float _flash;
        private float _recovery;
        private string _slotStrip;

        private void Awake()
        {
            if (slotOrder != null)
            {
                for (int i = 0; i < slotOrder.Length; i++)
                    if (slotOrder[i] != null && slotOrder[i].unlockedAtStart) _seenUnlocked.Add(slotOrder[i]);
            }
            BuildHintLabels();
        }

        private void BuildHintLabels()
        {
            TMP_FontAsset font = weaponNameText != null ? weaponNameText.font : (ammoText != null ? ammoText.font : null);

            // Alt-fire hint tucked cleanly on the top-left of the weapon panel (aligned opposite WeaponName).
            var altGo = new GameObject("AltFireHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            altGo.layer = gameObject.layer;
            var art = (RectTransform)altGo.transform;
            art.SetParent(transform, false);
            art.anchorMin = new Vector2(0f, 1f);
            art.anchorMax = new Vector2(0f, 1f);
            art.pivot = new Vector2(0f, 1f);
            art.anchoredPosition = new Vector2(14f, -12f);
            art.sizeDelta = new Vector2(215f, 26f);
            _altHintText = altGo.GetComponent<TextMeshProUGUI>();
            if (font != null) _altHintText.font = font;
            _altHintText.fontSize = 16f;
            _altHintText.alignment = TextAlignmentOptions.Left;
            _altHintText.color = altHintColor;
            _altHintText.raycastTarget = false;

            // Compact slot strip (1 · 2 · 3) seated along the left-bottom edge of the weapon card.
            var slotsGo = new GameObject("WeaponSlots", typeof(RectTransform), typeof(TextMeshProUGUI));
            slotsGo.layer = gameObject.layer;
            var srt = (RectTransform)slotsGo.transform;
            srt.SetParent(transform, false);
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0f, 0f);
            srt.pivot = new Vector2(0f, 0f);
            srt.anchoredPosition = new Vector2(14f, 10f);
            srt.sizeDelta = new Vector2(210f, 24f);
            _slotsText = slotsGo.GetComponent<TextMeshProUGUI>();
            if (font != null) _slotsText.font = font;
            _slotsText.fontSize = 18f;
            _slotsText.alignment = TextAlignmentOptions.Left;
            _slotsText.color = normalColor;
            _slotsText.raycastTarget = false;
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
            if (weaponNameText != null) weaponNameText.text = weapon != null ? weapon.displayName : string.Empty;
            RefreshHints();
        }

        private void RefreshHints()
        {
            if (_altHintText != null)
            {
                if (_currentWeapon == null) _altHintText.text = string.Empty;
                else if (_currentWeapon.altFireMode == WeaponAltFireMode.RapidFan)
                    _altHintText.text = "[Sağ Tık] Seri Horoz";
                else if (_currentWeapon.altFireMode == WeaponAltFireMode.DoubleShock)
                    _altHintText.text = "[Sağ Tık] Çift Namlu";
                else if (_currentWeapon.pellets == 1 && _currentWeapon.range >= 90f)
                    _altHintText.text = "[Sağ Tık] 3× Dürbün";
                else
                    _altHintText.text = string.Empty;
            }

            if (_slotsText != null)
            {
                if (slotOrder == null || slotOrder.Length == 0)
                {
                    _slotsText.text = string.Empty;
                    return;
                }
                var sb = new System.Text.StringBuilder(64);
                for (int i = 0; i < slotOrder.Length; i++)
                {
                    if (i > 0) sb.Append("  ");
                    WeaponData w = slotOrder[i];
                    bool active = w != null && w == _currentWeapon;
                    bool unlocked = w != null && (w.unlockedAtStart || _seenUnlocked.Contains(w));
                    if (active) sb.Append($"<color=#FFD269><b>[{i + 1}]</b></color>");
                    else if (unlocked) sb.Append($"<color=#CBBBA0>{i + 1}</color>");
                    else sb.Append($"<color=#5A4F44>{i + 1}</color>");
                }
                _slotStrip = sb.ToString();
                _slotsText.text = _slotStrip;
            }
        }

        private void OnAmmo(AmmoState state)
        {
            if (ammoText == null) return;
            bool shot = !state.Reloading && (state.Magazine < _magazine || state.Recovered);
            if (state.Recovered && _slotsText != null)
            {
                _recovery = recoverySeconds;
                _slotsText.text = _slotStrip + "   <color=#A9E7A0>+1 fişek</color>";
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
                if (_recovery <= 0f) _slotsText.text = _slotStrip;
            }
            if (_flash <= 0) return;
            _flash -= Time.deltaTime;
            if (_flash <= 0) ammoText.color = RestColor;
        }
    }
}

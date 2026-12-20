using SonKandil.Combat;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Reflects weapon upgrades and gunsmith engravings (Nakış) visually on the first-person weapon's
    /// brass fittings: stock weapons keep muted antique brass, upgraded weapons gleam warmer, and
    /// engraved tiers emit a subtle molten-gold shimmer that breathes gently in the dark.
    /// </summary>
    public sealed class WeaponEngravingVisual : MonoBehaviour
    {
        [SerializeField] private PlayerWeaponController weapons;
        [SerializeField] private WeaponEventChannel weaponChannel;
        [SerializeField] private Material brassMaterial;
        [SerializeField] private Color engravedGlow = new Color(1.45f, 0.78f, 0.16f, 1f);
        [SerializeField, Range(0f, 1f)] private float maxBaseGlow = 0.72f;
        [SerializeField, Min(0f)] private float pulseSpeed = 2.4f;
        [SerializeField, Range(0f, 0.5f)] private float pulseAmount = 0.16f;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private Material _runtimeBrass;
        private int _currentLevel;
        private float _baseSmoothness = 0.55f;

        private void Awake()
        {
            if (weapons == null) weapons = GetComponentInParent<PlayerWeaponController>();
            if (brassMaterial == null) return;
            _runtimeBrass = new Material(brassMaterial) { name = brassMaterial.name + " (runtime)" };
            if (_runtimeBrass.HasProperty(SmoothnessId)) _baseSmoothness = _runtimeBrass.GetFloat(SmoothnessId);
            SwapBrassMaterial(brassMaterial, _runtimeBrass);
        }

        private void OnEnable()
        {
            if (weaponChannel != null) weaponChannel.Raised += OnWeaponChanged;
            if (weapons != null)
            {
                weapons.WeaponUpgraded += OnWeaponUpgraded;
                Refresh(weapons.CurrentWeapon);
            }
        }

        private void OnDisable()
        {
            if (weaponChannel != null) weaponChannel.Raised -= OnWeaponChanged;
            if (weapons != null) weapons.WeaponUpgraded -= OnWeaponUpgraded;
        }

        private void OnDestroy()
        {
            if (_runtimeBrass != null) Destroy(_runtimeBrass);
        }

        private void OnWeaponChanged(WeaponData weapon) => Refresh(weapon);

        private void OnWeaponUpgraded(WeaponData weapon, int level)
        {
            if (weapons != null && weapon == weapons.CurrentWeapon) ApplyTier(level);
        }

        private void Refresh(WeaponData weapon)
        {
            int level = weapon != null && weapons != null ? weapons.UpgradeLevel(weapon) : 0;
            ApplyTier(Mathf.Max(0, level));
        }

        private void ApplyTier(int level)
        {
            _currentLevel = level;
            if (_runtimeBrass == null) return;
            float sheen = Mathf.Clamp01(_baseSmoothness + Mathf.Min(level, 6) * 0.055f);
            if (_runtimeBrass.HasProperty(SmoothnessId)) _runtimeBrass.SetFloat(SmoothnessId, sheen);
            if (level <= 0)
            {
                _runtimeBrass.DisableKeyword("_EMISSION");
                _runtimeBrass.SetColor(EmissionColorId, Color.black);
            }
            else
            {
                _runtimeBrass.EnableKeyword("_EMISSION");
                UpdateEmission();
            }
        }

        private void Update()
        {
            if (_currentLevel <= 0 || _runtimeBrass == null) return;
            UpdateEmission();
        }

        private void UpdateEmission()
        {
            // Standard tiers (1-3): warm subtle glint. Engraving tiers (4+): rich golden shimmer.
            float intensity = _currentLevel <= 3
                ? _currentLevel * 0.06f
                : Mathf.Min(maxBaseGlow, 0.22f + (_currentLevel - 3) * 0.14f);
            float pulse = _currentLevel > 3 ? 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount : 1f;
            _runtimeBrass.SetColor(EmissionColorId, engravedGlow * (intensity * pulse));
        }

        private void SwapBrassMaterial(Material original, Material replacement)
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != original) continue;
                    mats[i] = replacement;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }
}

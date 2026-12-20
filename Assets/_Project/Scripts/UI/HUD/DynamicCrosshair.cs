using SonKandil.Combat;
using SonKandil.Core.Events;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Responsive brass crosshair: opens with movement and firing bloom, adapts its base gap and tick
    /// geometry per weapon (Kubur crisp pistol cross, Alaybozan wider scatter bracket, Seshane fine
    /// sight), warms toward ember-gold with Kandil Har, and draws a radial brass reload arc around
    /// center while reloading. Driven purely by event channels and camera velocity.
    /// </summary>
    public sealed class DynamicCrosshair : MonoBehaviour
    {
        [Header("Channels")]
        [SerializeField] private WeaponEventChannel weaponChannel;
        [SerializeField] private AmmoEventChannel ammoChannel;
        [SerializeField] private FloatEventChannel scopePowerChannel;
        [SerializeField] private FloatEventChannel kandilHarChannel;

        [Header("Ticks")]
        [SerializeField] private RectTransform topTick;
        [SerializeField] private RectTransform bottomTick;
        [SerializeField] private RectTransform leftTick;
        [SerializeField] private RectTransform rightTick;
        [SerializeField] private Graphic dotGraphic;

        [Header("Tuning")]
        [SerializeField, Min(2f)] private float minGap = 9f;
        [SerializeField, Min(4f)] private float maxGap = 42f;
        [SerializeField, Min(0f)] private float movementSpreadScale = 1.65f;
        [SerializeField, Min(0f)] private float airBonusGap = 8f;
        [SerializeField, Min(0f)] private float shotKickGap = 11f;
        [SerializeField, Min(1f)] private float bloomReturnSpeed = 28f;
        [SerializeField, Min(1f)] private float gapSmoothSpeed = 18f;
        [SerializeField, Range(0f, 0.5f)] private float maxHarReloadReduction = 0.25f;

        [Header("Palette")]
        [SerializeField] private Color restColor = new Color32(246, 232, 198, 224);
        [SerializeField] private Color harColor = new Color32(255, 190, 92, 245);
        [SerializeField] private Color reloadArcColor = new Color32(236, 184, 88, 230);
        [SerializeField] private Color reloadTrackColor = new Color32(26, 20, 16, 145);

        private WeaponData _weapon;
        private int _lastMagazine = -1;
        private float _bloom;
        private float _currentGap = 11f;
        private float _har;
        private bool _scoped;
        private bool _reloading;
        private float _reloadElapsed;
        private float _reloadDuration = 1.2f;
        private Vector3 _prevCamPos;
        private bool _hasCamPos;
        private Graphic[] _tickGraphics;
        private CrosshairReloadArc _reloadArc;

        private void Awake()
        {
            AutoBindTicks();
            BuildReloadArc();
        }

        private void AutoBindTicks()
        {
            if (topTick == null) topTick = transform.Find("Top") as RectTransform;
            if (bottomTick == null) bottomTick = transform.Find("Bottom") as RectTransform;
            if (leftTick == null) leftTick = transform.Find("Left") as RectTransform;
            if (rightTick == null) rightTick = transform.Find("Right") as RectTransform;
            if (dotGraphic == null)
            {
                Transform d = transform.Find("Dot");
                if (d != null) d.TryGetComponent(out dotGraphic);
            }
            _tickGraphics = new[]
            {
                topTick != null ? topTick.GetComponent<Graphic>() : null,
                bottomTick != null ? bottomTick.GetComponent<Graphic>() : null,
                leftTick != null ? leftTick.GetComponent<Graphic>() : null,
                rightTick != null ? rightTick.GetComponent<Graphic>() : null
            };
        }

        private void BuildReloadArc()
        {
            var go = new GameObject("ReloadArc", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrosshairReloadArc));
            go.layer = gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(44f, 44f);
            _reloadArc = go.GetComponent<CrosshairReloadArc>();
            _reloadArc.raycastTarget = false;
            _reloadArc.Configure(reloadArcColor, reloadTrackColor);
            _reloadArc.SetProgress(0f, false);
        }

        private void OnEnable()
        {
            if (weaponChannel != null) weaponChannel.Raised += OnWeapon;
            if (ammoChannel != null) ammoChannel.Raised += OnAmmo;
            if (scopePowerChannel != null) scopePowerChannel.Raised += OnScope;
            if (kandilHarChannel != null) kandilHarChannel.Raised += OnHar;
            _hasCamPos = false;
        }

        private void OnDisable()
        {
            if (weaponChannel != null) weaponChannel.Raised -= OnWeapon;
            if (ammoChannel != null) ammoChannel.Raised -= OnAmmo;
            if (scopePowerChannel != null) scopePowerChannel.Raised -= OnScope;
            if (kandilHarChannel != null) kandilHarChannel.Raised -= OnHar;
            if (_reloadArc != null) _reloadArc.SetProgress(0f, false);
        }

        private void OnWeapon(WeaponData weapon)
        {
            _weapon = weapon;
            _lastMagazine = -1;
            _bloom = 0f;
            _reloading = false;
            ApplyWeaponTickGeometry();
        }

        private void OnAmmo(AmmoState state)
        {
            if (!state.Reloading && _lastMagazine >= 0 && state.Magazine < _lastMagazine)
            {
                int spent = Mathf.Clamp(_lastMagazine - state.Magazine, 1, 2);
                float kick = shotKickGap * (spent >= 2 ? 1.55f : 1f);
                if (_weapon != null && _weapon.pellets > 1) kick *= 1.25f;
                _bloom = Mathf.Min(maxGap * 0.65f, _bloom + kick);
            }
            _lastMagazine = state.Magazine;

            if (state.Reloading && !_reloading)
            {
                _reloading = true;
                _reloadElapsed = 0f;
                float baseReload = _weapon != null ? Mathf.Max(0.25f, _weapon.reloadTime) : 1.2f;
                _reloadDuration = baseReload * (1f - _har * maxHarReloadReduction);
            }
            else if (!state.Reloading)
            {
                _reloading = false;
                _reloadElapsed = 0f;
            }
        }

        private void OnScope(float power) => _scoped = power > 1.01f;
        private void OnHar(float har) => _har = Mathf.Clamp01(har);

        private void ApplyWeaponTickGeometry()
        {
            bool shotgun = _weapon != null && _weapon.pellets > 1;
            bool rifle = _weapon != null && _weapon.altFireMode == WeaponAltFireMode.None && _weapon.pellets == 1 && _weapon.range >= 90f;
            float length = shotgun ? 8f : rifle ? 12f : 10f;
            float thick = shotgun ? 3f : 2f;

            if (topTick != null) topTick.sizeDelta = new Vector2(thick, length);
            if (bottomTick != null) bottomTick.sizeDelta = new Vector2(thick, length);
            if (leftTick != null) leftTick.sizeDelta = new Vector2(length, thick);
            if (rightTick != null) rightTick.sizeDelta = new Vector2(length, thick);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float targetGap = BaseWeaponGap();

            Camera cam = Camera.main;
            if (cam != null && dt > 0.0001f)
            {
                Vector3 pos = cam.transform.position;
                if (_hasCamPos)
                {
                    Vector3 delta = pos - _prevCamPos;
                    float horizSpeed = new Vector2(delta.x, delta.z).magnitude / dt;
                    float vertSpeed = Mathf.Abs(delta.y) / dt;
                    targetGap += Mathf.Min(16f, horizSpeed * movementSpreadScale);
                    if (vertSpeed > 1.4f) targetGap += airBonusGap;
                }
                _prevCamPos = pos;
                _hasCamPos = true;
            }

            _bloom = Mathf.MoveTowards(_bloom, 0f, bloomReturnSpeed * dt);
            targetGap = Mathf.Clamp(targetGap + _bloom, minGap, maxGap);
            _currentGap = Mathf.Lerp(_currentGap, targetGap, 1f - Mathf.Exp(-gapSmoothSpeed * dt));

            if (topTick != null) topTick.anchoredPosition = new Vector2(0f, _currentGap);
            if (bottomTick != null) bottomTick.anchoredPosition = new Vector2(0f, -_currentGap);
            if (leftTick != null) leftTick.anchoredPosition = new Vector2(-_currentGap, 0f);
            if (rightTick != null) rightTick.anchoredPosition = new Vector2(_currentGap, 0f);

            Color tint = Color.Lerp(restColor, harColor, _har * 0.85f);
            if (_reloading) tint.a *= 0.42f;
            if (_tickGraphics != null)
            {
                for (int i = 0; i < _tickGraphics.Length; i++)
                    if (_tickGraphics[i] != null) _tickGraphics[i].color = tint;
            }
            if (dotGraphic != null) dotGraphic.color = Color.Lerp(restColor, harColor, _har);

            if (_reloadArc != null)
            {
                if (_reloading && !_scoped)
                {
                    _reloadElapsed += dt;
                    float p = Mathf.Clamp01(_reloadElapsed / Mathf.Max(0.1f, _reloadDuration));
                    _reloadArc.SetProgress(p, true);
                }
                else
                {
                    _reloadArc.SetProgress(0f, false);
                }
            }
        }

        private float BaseWeaponGap()
        {
            if (_weapon == null) return 11f;
            if (_weapon.pellets > 1) return 18f;
            return Mathf.Clamp(9f + _weapon.baseSpread * 3.8f, minGap, 22f);
        }
    }
}

using SonKandil.Combat;
using SonKandil.Core.Events;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Full-screen HUD combat feedback overlay driven by player health and dash cooldown events:
    /// crimson hit vignette, low-health heartbeat pulse, and radial wind streaks during dash.
    /// Uses procedural edge textures with zero raycast cost.
    /// </summary>
    public sealed class PlayerDamageFeedback : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Health playerHealth;
        [SerializeField] private FloatEventChannel dashCooldownChannel;

        [Header("Damage Vignette")]
        [SerializeField] private Color damageColor = new Color(0.68f, 0.06f, 0.04f, 1f);
        [SerializeField, Range(0f, 1f)] private float maxHitAlpha = 0.65f;
        [SerializeField, Min(0.5f)] private float hitFadeSpeed = 3.2f;
        [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.3f;
        [SerializeField, Range(0f, 0.8f)] private float lowHealthMaxAlpha = 0.38f;
        [SerializeField, Min(0.5f)] private float pulseSpeed = 4.5f;

        [Header("Dash Wind Streaks")]
        [SerializeField] private Color dashColor = new Color(0.95f, 0.85f, 0.65f, 1f);
        [SerializeField, Range(0f, 1f)] private float dashMaxAlpha = 0.34f;
        [SerializeField, Min(0.05f)] private float dashDuration = 0.24f;

        private RawImage _damageImage;
        private RawImage _dashImage;
        private float _hitAlpha;
        private float _dashRemaining;
        private static Texture2D _vignetteTex;
        private static Texture2D _streakTex;

        private void Awake()
        {
            EnsureTextures();
            _damageImage = CreateOverlay("DamageVignette", _vignetteTex, damageColor);
            _dashImage = CreateOverlay("DashStreaks", _streakTex, dashColor);
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.Damaged += OnPlayerDamaged;
            if (dashCooldownChannel != null) dashCooldownChannel.Raised += OnDashCooldown;
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
            if (dashCooldownChannel != null) dashCooldownChannel.Raised -= OnDashCooldown;
            SetAlpha(_damageImage, 0f);
            SetAlpha(_dashImage, 0f);
        }

        private void OnPlayerDamaged(DamageInfo info)
        {
            float maxHp = playerHealth != null && playerHealth.Max > 0f ? playerHealth.Max : 100f;
            float ratio = Mathf.Clamp01(info.Amount / (maxHp * 0.35f));
            float bump = Mathf.Lerp(0.28f, maxHitAlpha, ratio);
            _hitAlpha = Mathf.Min(maxHitAlpha, Mathf.Max(_hitAlpha, bump));
        }

        private void OnDashCooldown(float seconds)
        {
            if (seconds > 0f) _dashRemaining = dashDuration;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hitAlpha > 0f)
                _hitAlpha = Mathf.Max(0f, _hitAlpha - hitFadeSpeed * dt);

            float lowAlpha = 0f;
            if (playerHealth != null && playerHealth.IsAlive && playerHealth.Normalized < lowHealthThreshold)
            {
                float severity = 1f - playerHealth.Normalized / Mathf.Max(0.01f, lowHealthThreshold);
                float phase = Time.unscaledTime * pulseSpeed;
                float pulse = 0.55f + 0.45f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(phase)), 2f);
                lowAlpha = lowHealthMaxAlpha * severity * pulse;
            }

            SetAlpha(_damageImage, Mathf.Clamp01(Mathf.Max(_hitAlpha, lowAlpha)));

            if (_dashRemaining > 0f)
            {
                _dashRemaining = Mathf.Max(0f, _dashRemaining - dt);
                float t = _dashRemaining / dashDuration;
                SetAlpha(_dashImage, dashMaxAlpha * t * t);
            }
            else
            {
                SetAlpha(_dashImage, 0f);
            }
        }

        private RawImage CreateOverlay(string objectName, Texture2D texture, Color color)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<RawImage>();
            img.texture = texture;
            img.color = new Color(color.r, color.g, color.b, 0f);
            img.raycastTarget = false;
            return img;
        }

        private static void SetAlpha(RawImage image, float alpha)
        {
            if (image == null) return;
            Color c = image.color;
            if (Mathf.Approximately(c.a, alpha)) return;
            c.a = alpha;
            image.color = c;
        }

        private static void EnsureTextures()
        {
            if (_vignetteTex == null) _vignetteTex = BuildVignetteTexture();
            if (_streakTex == null) _streakTex = BuildStreakTexture();
        }

        private static Texture2D BuildVignetteTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DamageVignetteTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (size - 1f)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (size - 1f)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.SmoothStep(0.45f, 1.32f, dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, edge * edge);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildStreakTexture()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "DashStreakTex",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (size - 1f)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (size - 1f)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float angle = Mathf.Atan2(ny, nx);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * 18f)), 6f);
                    float rays2 = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 11f + 0.7f)), 8f) * 0.7f;
                    float outer = Mathf.SmoothStep(0.52f, 1.15f, dist);
                    float a = Mathf.Clamp01((rays + rays2) * outer);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}

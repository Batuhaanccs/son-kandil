using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// Brings the main menu backdrop to life with a softly pulsing flame halo over the hanging
    /// brass kandil and a stream of warm ember sparks rising past the stone parapet. Uses pure
    /// unscaled UI animation so it stays smooth regardless of Time.timeScale.
    /// </summary>
    public sealed class MainMenuAtmosphere : MonoBehaviour
    {
        [Header("Hanging kandil glow (normalized viewport anchor)")]
        [SerializeField] private Vector2 lampAnchor = new Vector2(0.752f, 0.618f);
        [SerializeField, Min(16f)] private float glowSize = 230f;
        [SerializeField] private Color glowColor = new Color(1f, 0.58f, 0.14f, 0.28f);

        [Header("Rising embers")]
        [SerializeField, Range(4, 36)] private int emberCount = 20;
        [SerializeField] private Vector2 spawnXRange = new Vector2(0.42f, 0.98f);
        [SerializeField] private Vector2 spawnYRange = new Vector2(0.0f, 0.42f);
        [SerializeField] private Color emberHot = new Color(1f, 0.84f, 0.36f, 0.92f);
        [SerializeField] private Color emberCool = new Color(0.95f, 0.32f, 0.08f, 0.72f);

        private struct Ember
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Anchor;
            public float Speed;
            public float Drift;
            public float Phase;
            public float Life;
            public float MaxLife;
            public float Size;
        }

        private RectTransform _container;
        private Image _lampGlow;
        private Ember[] _embers;
        private Sprite _softDisc;
        private Sprite _emberSquare;
        private bool _built;

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            if (!_built) Build();
        }

        private void OnDestroy()
        {
            if (_softDisc != null && _softDisc.texture != null) Destroy(_softDisc.texture);
            if (_softDisc != null) Destroy(_softDisc);
            if (_emberSquare != null && _emberSquare.texture != null) Destroy(_emberSquare.texture);
            if (_emberSquare != null) Destroy(_emberSquare);
        }

        private void Build()
        {
            if (_built) return;
            _built = true;

            _softDisc = CreateGlowSprite(64);
            _emberSquare = CreateEmberSprite(8);

            var host = new GameObject("MenuAtmosphere", typeof(RectTransform));
            _container = host.GetComponent<RectTransform>();
            _container.SetParent(transform, false);
            _container.anchorMin = Vector2.zero;
            _container.anchorMax = Vector2.one;
            _container.offsetMin = Vector2.zero;
            _container.offsetMax = Vector2.zero;
            // Sit right above the backdrop image and behind interactive menu buttons.
            _container.SetSiblingIndex(Mathf.Min(1, transform.childCount - 1));

            var glowGo = new GameObject("KandilGlow", typeof(RectTransform), typeof(Image));
            var glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.SetParent(_container, false);
            glowRt.anchorMin = lampAnchor;
            glowRt.anchorMax = lampAnchor;
            glowRt.sizeDelta = new Vector2(glowSize, glowSize);
            _lampGlow = glowGo.GetComponent<Image>();
            _lampGlow.sprite = _softDisc;
            _lampGlow.color = glowColor;
            _lampGlow.raycastTarget = false;

            _embers = new Ember[emberCount];
            for (int i = 0; i < emberCount; i++)
            {
                var go = new GameObject("Ember_" + i, typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(_container, false);
                var img = go.GetComponent<Image>();
                img.sprite = _emberSquare;
                img.raycastTarget = false;
                _embers[i] = new Ember { Rect = rt, Image = img };
                Respawn(ref _embers[i], randomProgress: true);
            }
        }

        private void Update()
        {
            if (!_built || !gameObject.activeInHierarchy) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Time.unscaledTime;

            if (_lampGlow != null)
            {
                float flicker = 0.88f + 0.09f * Mathf.Sin(t * 5.7f) + 0.05f * Mathf.Sin(t * 13.3f + 1.4f);
                Color c = glowColor;
                c.a = glowColor.a * flicker;
                _lampGlow.color = c;
                float s = 0.94f + 0.08f * flicker;
                _lampGlow.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            for (int i = 0; i < _embers.Length; i++)
            {
                ref Ember e = ref _embers[i];
                e.Life += dt;
                if (e.Life >= e.MaxLife)
                {
                    Respawn(ref e, randomProgress: false);
                    continue;
                }
                float p = e.Life / e.MaxLife;
                e.Anchor.y += e.Speed * dt;
                e.Anchor.x += Mathf.Sin(t * 2.1f + e.Phase) * e.Drift * dt;
                e.Rect.anchorMin = e.Anchor;
                e.Rect.anchorMax = e.Anchor;
                float fade = Mathf.Sin(p * Mathf.PI);
                Color col = Color.Lerp(emberHot, emberCool, p);
                col.a *= fade;
                e.Image.color = col;
                float sz = e.Size * (1f - p * 0.45f);
                e.Rect.sizeDelta = new Vector2(sz, sz);
            }
        }

        private void Respawn(ref Ember e, bool randomProgress)
        {
            e.MaxLife = Random.Range(3.2f, 7.0f);
            e.Life = randomProgress ? Random.Range(0f, e.MaxLife) : 0f;
            e.Speed = Random.Range(0.032f, 0.085f);
            e.Drift = Random.Range(0.008f, 0.025f);
            e.Phase = Random.Range(0f, Mathf.PI * 2f);
            e.Size = Random.Range(3.5f, 7.5f);
            e.Anchor = new Vector2(
                Random.Range(spawnXRange.x, spawnXRange.y),
                Random.Range(spawnYRange.x, spawnYRange.y) + (randomProgress ? e.Life * e.Speed : 0f));
            e.Rect.anchorMin = e.Anchor;
            e.Rect.anchorMax = e.Anchor;
            e.Rect.sizeDelta = new Vector2(e.Size, e.Size);
        }

        private static Sprite CreateGlowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = d * d * d;
                    tex.SetPixel(x, y, new Color(1f, 0.92f, 0.72f, a));
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateEmberSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) / half;
                    float dy = Mathf.Abs(y - half) / half;
                    float a = (dx + dy) <= 1.15f ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}

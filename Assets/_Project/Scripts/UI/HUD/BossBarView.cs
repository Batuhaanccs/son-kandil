using SonKandil.AI.Agents;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// The boss health bar across the top of the screen. Hidden until a boss announces its Health on
    /// the channel; follows it with a trailing "recent damage" bar and fades out when it dies.
    /// </summary>
    public sealed class BossBarView : MonoBehaviour
    {
        [SerializeField] private HealthEventChannel bossAnnounced;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Image fill;
        [SerializeField] private Image trail;
        [SerializeField] private TMP_Text title;
        [SerializeField] private string bossName = "TEPEGÖZ";
        [SerializeField] private string enragedSuffix = " · ÖFKELİ";
        [SerializeField] private Color enragedFillColor = new Color32(235, 58, 38, 255);
        [SerializeField, Min(0.1f)] private float trailSpeed = 0.35f;
        [SerializeField, Min(0.1f)] private float fadeSeconds = 0.6f;

        [SerializeField, Min(0)] private float splitGap = 24;

        private sealed class Bar
        {
            public RectTransform Root;
            public Image Fill, Trail;
            public TMP_Text Title;
            public Health Target;
            public TepegozBrain Giant;
            public Color BaseFillColor;
            public bool WasEnraged;

            public bool Alive => Target != null && Target.isActiveAndEnabled && Target.IsAlive;

            public void Bind(Health target)
            {
                Target = target;
                Giant = target != null ? target.GetComponent<TepegozBrain>() : null;
                WasEnraged = false;
                if (Fill != null) Fill.color = BaseFillColor;
                Fill.fillAmount = Trail.fillAmount = target.Normalized;
            }

            public void Refresh(float step, Color enragedColor, string baseTitle, string suffix)
            {
                float fraction = Alive ? Target.Normalized : 0;
                Fill.fillAmount = fraction;
                Trail.fillAmount = Mathf.Max(fraction, Mathf.MoveTowards(Trail.fillAmount, fraction, step));
                bool enraged = Alive && Giant != null && Giant.IsEnraged;
                if (enraged != WasEnraged)
                {
                    WasEnraged = enraged;
                    if (Fill != null) Fill.color = enraged ? enragedColor : BaseFillColor;
                    if (Title != null) Title.text = enraged ? baseTitle + suffix : baseTitle;
                }
            }
        }

        private Bar _first, _second;
        private Vector2 _center;
        private bool _split;
        private float _shown;

        private void Awake()
        {
            group.alpha = 0;
            _first = new Bar { Root = (RectTransform)transform, Fill = fill, Trail = trail, Title = title, BaseFillColor = fill != null ? fill.color : Color.white };
            _center = _first.Root.anchoredPosition;
            title.text = bossName;
        }

        private void OnEnable()
        {
            if (bossAnnounced != null) bossAnnounced.Raised += Show;
            // A giant can enter play while an overlay has disabled this HUD.
            var agents = EliteRegistry.All;
            for (int i = 0; i < agents.Count; ++i)
                if (agents[i] is TepegozBrain giant && giant != null) Show(giant.Health);
            Refresh();
        }

        private void OnDisable()
        {
            if (bossAnnounced != null) bossAnnounced.Raised -= Show;
            _shown = group.alpha = 0;
        }

        private Bar CreateSecond()
        {
            // Reuse the authored frame, typography and fills without copying the listener.
            var go = new GameObject("Second Giant", typeof(RectTransform));
            go.layer = gameObject.layer;
            var root = (RectTransform)go.transform;
            root.SetParent(transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            var bar = new Bar { Root = root, BaseFillColor = fill != null ? fill.color : Color.white };
            for (int i = 0; i < root.GetSiblingIndex(); ++i)
            {
                Transform original = transform.GetChild(i);
                Transform copy = Instantiate(original, root, false);
                if (original == fill.transform) bar.Fill = copy.GetComponent<Image>();
                if (original == trail.transform) bar.Trail = copy.GetComponent<Image>();
                if (original == title.transform) bar.Title = copy.GetComponent<TMP_Text>();
            }
            return bar;
        }

        private void Show(Health boss)
        {
            if (boss == null || !boss.isActiveAndEnabled || !boss.IsAlive) return;
            if (boss == _first.Target || boss == _second?.Target) return;
            if (!_first.Alive) _first.Bind(boss);
            else
            {
                _second ??= CreateSecond();
                _second.Bind(boss);
            }
            Refresh();
        }

        private void SetSplit(bool split)
        {
            if (_split == split) return;
            _split = split;
            float stride = _first.Root.rect.width + splitGap;
            _first.Root.anchoredPosition = split ? _center + Vector2.left * (stride * .5f) : _center;
            _second.Root.anchoredPosition = Vector2.right * stride;
            _second.Root.gameObject.SetActive(split);
            title.text = split ? $"{bossName} I" : bossName;
            _second.Title.text = $"{bossName} II";
        }

        private void Refresh()
        {
            if (!_first.Alive && _second is { Alive: true })
            {
                _first.Bind(_second.Target);
                trail.fillAmount = _second.Trail.fillAmount;
                _second.Target = null;
            }
            SetSplit(_second is { Alive: true });
            float step = Time.deltaTime * trailSpeed;
            string firstTitle = _split ? $"{bossName} I" : bossName;
            _first.Refresh(step, enragedFillColor, firstTitle, enragedSuffix);
            if (_split) _second.Refresh(step, enragedFillColor, $"{bossName} II", enragedSuffix);
        }

        private void LateUpdate()
        {
            Refresh();
            _shown = Mathf.MoveTowards(_shown, _first.Alive ? 1 : 0, Time.unscaledDeltaTime / fadeSeconds);
            group.alpha = _shown;
        }
    }
}

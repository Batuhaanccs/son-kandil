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
        [SerializeField] private string staggeredSuffix = " · SENDELEDİ";
        [SerializeField] private Color enragedFillColor = new Color32(235, 58, 38, 255);
        [SerializeField] private Color staggerTrackColor = new Color32(18, 14, 12, 175);
        [SerializeField] private Color staggerFillColor = new Color32(248, 198, 72, 240);
        [SerializeField] private Color staggerActiveColor = new Color32(255, 240, 168, 255);
        [SerializeField, Min(0.1f)] private float trailSpeed = 0.35f;
        [SerializeField, Min(0.1f)] private float fadeSeconds = 0.6f;
        [SerializeField, Min(0f)] private float omenClearanceDrop = 74f;
        [SerializeField, Min(0f)] private float cardClearanceDrop = 22f;

        [SerializeField, Min(0)] private float splitGap = 24;

        private sealed class Bar
        {
            public RectTransform Root;
            public Image Fill, Trail;
            public Image StaggerFill;
            public TMP_Text Title;
            public Health Target;
            public TepegozBrain Giant;
            public Color BaseFillColor;
            public int LastBadgeState = -1; // 0 = normal, 1 = enraged, 2 = staggered

            public bool Alive => Target != null && Target.isActiveAndEnabled && Target.IsAlive;

            public void Bind(Health target)
            {
                Target = target;
                Giant = target != null ? target.GetComponent<TepegozBrain>() : null;
                LastBadgeState = -1;
                if (Fill != null) Fill.color = BaseFillColor;
                Fill.fillAmount = Trail.fillAmount = target.Normalized;
                if (StaggerFill != null) StaggerFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            }

            public void Refresh(float step, Color enragedColor, Color staggerFill, Color staggerActive, string baseTitle, string enragedText, string staggeredText)
            {
                float fraction = Alive ? Target.Normalized : 0;
                Fill.fillAmount = fraction;
                Trail.fillAmount = Mathf.Max(fraction, Mathf.MoveTowards(Trail.fillAmount, fraction, step));
                bool enraged = Alive && Giant != null && Giant.IsEnraged;
                bool staggered = Alive && Giant != null && Giant.IsStaggered;
                int badge = staggered ? 2 : enraged ? 1 : 0;
                if (badge != LastBadgeState)
                {
                    LastBadgeState = badge;
                    if (Fill != null) Fill.color = enraged ? enragedColor : BaseFillColor;
                    if (Title != null)
                    {
                        Title.text = badge == 2 ? baseTitle + staggeredText
                            : badge == 1 ? baseTitle + enragedText
                            : baseTitle;
                    }
                }
                if (StaggerFill != null)
                {
                    float stag = Alive && Giant != null ? Giant.StaggerNormalized : 0f;
                    StaggerFill.rectTransform.anchorMax = new Vector2(stag, 1f);
                    if (staggered)
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f);
                        StaggerFill.color = Color.Lerp(staggerFill, staggerActive, pulse);
                    }
                    else
                    {
                        StaggerFill.color = staggerFill;
                    }
                }
            }
        }

        private Bar _first, _second;
        private Vector2 _center;
        private float _verticalOffset;
        private bool _split;
        private float _shown;

        private void Awake()
        {
            group.alpha = 0;
            _first = new Bar { Root = (RectTransform)transform, Fill = fill, Trail = trail, Title = title, BaseFillColor = fill != null ? fill.color : Color.white };
            _first.StaggerFill = BuildStaggerStrip(_first.Root);
            _center = _first.Root.anchoredPosition;
            title.text = bossName;
        }

        private Image BuildStaggerStrip(RectTransform parent)
        {
            var track = new GameObject("StaggerTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            track.layer = parent.gameObject.layer;
            var trt = (RectTransform)track.transform;
            trt.SetParent(parent, false);
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 0f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -5f);
            trt.sizeDelta = new Vector2(0f, 8f);
            var trackImg = track.GetComponent<Image>();
            trackImg.color = staggerTrackColor;
            trackImg.raycastTarget = false;

            var fillGo = new GameObject("StaggerFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.layer = parent.gameObject.layer;
            var frt = (RectTransform)fillGo.transform;
            frt.SetParent(track.transform, false);
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = new Vector2(1f, 1f);
            frt.offsetMax = new Vector2(-1f, -1f);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.color = staggerFillColor;
            fillImg.raycastTarget = false;
            return fillImg;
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
                if (original.name == "StaggerTrack") continue;
                Transform copy = Instantiate(original, root, false);
                if (original == fill.transform) bar.Fill = copy.GetComponent<Image>();
                if (original == trail.transform) bar.Trail = copy.GetComponent<Image>();
                if (original == title.transform) bar.Title = copy.GetComponent<TMP_Text>();
            }
            bar.StaggerFill = BuildStaggerStrip(root);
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
            ApplyPosition();
            if (_second != null) _second.Root.gameObject.SetActive(split);
            title.text = split ? $"{bossName} I" : bossName;
            if (_second != null && _second.Title != null) _second.Title.text = $"{bossName} II";
            _first.LastBadgeState = -1;
            if (_second != null) _second.LastBadgeState = -1;
        }

        private void ApplyPosition()
        {
            float stride = _first.Root.rect.width + splitGap;
            Vector2 basePos = _center + Vector2.down * _verticalOffset;
            _first.Root.anchoredPosition = _split ? basePos + Vector2.left * (stride * .5f) : basePos;
            if (_second != null) _second.Root.anchoredPosition = Vector2.right * stride;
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
            _first.Refresh(step, enragedFillColor, staggerFillColor, staggerActiveColor, firstTitle, enragedSuffix, staggeredSuffix);
            if (_split) _second.Refresh(step, enragedFillColor, staggerFillColor, staggerActiveColor, $"{bossName} II", enragedSuffix, staggeredSuffix);
        }

        private void LateUpdate()
        {
            Refresh();
            float desiredDrop = NightTitleCard.IsOmenTabVisible ? omenClearanceDrop
                : NightTitleCard.IsCardVisible ? cardClearanceDrop
                : 0f;
            float nextOffset = Mathf.MoveTowards(_verticalOffset, desiredDrop, Time.unscaledDeltaTime * 420f);
            if (!Mathf.Approximately(nextOffset, _verticalOffset))
            {
                _verticalOffset = nextOffset;
                ApplyPosition();
            }
            _shown = Mathf.MoveTowards(_shown, _first.Alive ? 1 : 0, Time.unscaledDeltaTime / fadeSeconds);
            group.alpha = _shown;
        }
    }
}

using SonKandil.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// The small panel shown while the hands are busy (on the rope, at the kandil): title, the
    /// consequence line, wick flames (chosen one bright), strike marks, and the controls.
    /// Flames and marks are pre-built children; extras are hidden.
    /// </summary>
    public sealed class FocusHudView : MonoBehaviour
    {
        [SerializeField] private FocusHudEventChannel channel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private TMP_Text controlsText;
        [SerializeField] private Image[] flames = System.Array.Empty<Image>();
        [SerializeField] private Image[] marks = System.Array.Empty<Image>();
        [Tooltip("Label next to the wick flames; hidden when there are none.")]
        [SerializeField] private GameObject flameLabel;
        [Tooltip("Row holding flames and marks; hidden when both are empty.")]
        [SerializeField] private GameObject row;
        [SerializeField] private Color flameOn = new Color(1f, 0.72f, 0.3f);
        [SerializeField] private Color flameOff = new Color(0.35f, 0.25f, 0.18f, 0.8f);
        [SerializeField] private Color markOn = new Color(1f, 0.85f, 0.5f);
        [SerializeField] private Color markOff = new Color(0.3f, 0.24f, 0.2f, 0.8f);
        [SerializeField, Min(0.1f)] private float fadeSpeed = 8f;
        [SerializeField, Min(0.01f)] private float popDuration = 0.18f;

        private FocusHudState _state = FocusHudState.Hidden;
        private float _flamePop = 1f, _markPop = 1f;
        private int _popFlame = -1, _popMark = -1;

        private void Awake() => group.alpha = 0f;

        private void OnEnable()
        {
            channel.Raised += OnState;
            OnState(FocusHudState.Hidden);
        }

        private void OnDisable() => channel.Raised -= OnState;

        private void OnState(FocusHudState s)
        {
            if (s.Visible && _state.Visible)
            {
                if (s.Level != _state.Level) { _popFlame = s.Level; _flamePop = 0f; }
                if (s.StepsDone > _state.StepsDone) { _popMark = s.StepsDone - 1; _markPop = 0f; }
            }
            _state = s;
            if (!s.Visible) return;

            titleText.text = s.Title;
            detailText.text = s.Detail;
            detailText.gameObject.SetActive(!string.IsNullOrEmpty(s.Detail));
            controlsText.text = s.Controls;
            if (flameLabel != null) flameLabel.SetActive(s.LevelCount > 0);
            if (row != null) row.SetActive(s.LevelCount > 0 || s.Steps > 0);
            for (int i = 0; i < flames.Length; i++)
            {
                flames[i].gameObject.SetActive(i < s.LevelCount);
                flames[i].color = i <= s.Level ? flameOn : flameOff;
            }
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].gameObject.SetActive(i < s.Steps);
                marks[i].color = i < s.StepsDone ? markOn : markOff;
            }
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            group.alpha = Mathf.MoveTowards(group.alpha, _state.Visible ? 1f : 0f, fadeSpeed * dt);

            _flamePop = Mathf.Min(1f, _flamePop + dt / popDuration);
            _markPop = Mathf.Min(1f, _markPop + dt / popDuration);
            for (int i = 0; i < flames.Length; i++)
                flames[i].rectTransform.localScale = Vector3.one * (i == _popFlame ? 1f + 0.5f * Mathf.Sin(_flamePop * Mathf.PI) : i == _state.Level ? 1.12f : 1f);
            for (int i = 0; i < marks.Length; i++)
                marks[i].rectTransform.localScale = Vector3.one * (i == _popMark ? 1f + 0.6f * Mathf.Sin(_markPop * Mathf.PI) : 1f);
        }
    }
}

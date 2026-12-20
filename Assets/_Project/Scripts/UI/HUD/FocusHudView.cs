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
        [SerializeField] private Color flameOn = new Color32(255,196,101,255);
        [SerializeField] private Color flameOff = new Color32(153,112,68,255);
        [SerializeField] private Color markOn = new Color32(255,196,101,255);
        [SerializeField] private Color markOff = new Color32(153,112,68,255);
        [SerializeField, Min(.1f)] private float fadeSpeed = 1f / .15f;
        [SerializeField, Min(.01f)] private float popDuration = .12f;
        [SerializeField, Min(1)] private float peakScale = 1.15f;
        [SerializeField] private RectTransform notch;
        [SerializeField] private float ritualHeight = 246, ropeHeight = 174;
        [SerializeField] private float ritualControlsY = 177, ropeControlsY = 108;

        private FocusHudState _state;
        private float _elapsed;
        private RectTransform _pulse;

        private void OnEnable()
        {
            group.alpha = 0;
            group.interactable = group.blocksRaycasts = false;
            channel.Raised += OnState;
            OnState(FocusHudState.Hidden);
        }

        private void OnDisable()
        {
            channel.Raised -= OnState;
            OnState(FocusHudState.Hidden);
        }

        private void OnState(FocusHudState s)
        {
            var previous = _state;
            _state = s;
            if (_pulse != null) _pulse.localScale = Vector3.one;
            _pulse = null;
            bool ritual = s.LevelCount > 0 || s.Steps > 0;
            row.SetActive(s.Visible && ritual);
            if (!s.Visible)
            {
                group.alpha = 0;
                return;
            }

            titleText.text = s.Title;
            detailText.text = s.Detail;
            detailText.gameObject.SetActive(!string.IsNullOrEmpty(s.Detail));
            // Keep the source command order and omit the wick when adjustment is unavailable.
            string controls = s.Controls;
            if (ritual && controls != controlsText.text && controls != null)
            {
                if (controls == previous.Controls && previous.Visible) controls = controlsText.text;
                else controls = controls.Replace("    [", " · ").Replace("[", "").Replace("]", "");
            }
            controlsText.text = controls;
            if (notch != null)
            {
                ((RectTransform)group.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    ritual ? ritualHeight : ropeHeight);
                var position = controlsText.rectTransform.anchoredPosition;
                position.y = ritual ? -ritualControlsY : -ropeControlsY;
                controlsText.rectTransform.anchoredPosition = position;
                notch.gameObject.SetActive(s.Level >= 0 && s.Level < s.LevelCount && s.Level < flames.Length);
                if (notch.gameObject.activeSelf)
                    notch.anchoredPosition = new Vector2(flames[s.Level].rectTransform.anchoredPosition.x -
                        notch.rect.width * .5f, notch.anchoredPosition.y);
            }
            flameLabel.SetActive(s.LevelCount > 0);
            for (int i = 0; i < flames.Length; i++)
            {
                flames[i].gameObject.SetActive(i < s.LevelCount);
                flames[i].color = i == s.Level ? flameOn : flameOff;
            }
            for (int i = 0; i < marks.Length; i++)
            {
                marks[i].gameObject.SetActive(i < s.Steps);
                marks[i].color = i < s.StepsDone ? markOn : markOff;
                if (previous.Visible && i < s.Steps && i == s.StepsDone - 1 && s.StepsDone > previous.StepsDone)
                {
                    _pulse = marks[i].rectTransform;
                    _elapsed = 0;
                }
            }
        }

        private void LateUpdate()
        {
            if (!_state.Visible) return;
            float dt = Time.unscaledDeltaTime;
            if (group.alpha < 1) group.alpha = Mathf.MoveTowards(group.alpha, 1, fadeSpeed * dt);
            if (_pulse == null) return;
            _elapsed += dt;
            if (_elapsed >= popDuration)
            {
                _pulse.localScale = Vector3.one;
                _pulse = null;
            }
            else _pulse.localScale = Vector3.one * (1 + (peakScale - 1) * Mathf.Sin(Mathf.PI * _elapsed / popDuration));
        }
    }
}


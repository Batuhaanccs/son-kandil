using SonKandil.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>Projects only the target. The command stays on the fixed HUD strip.</summary>
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private InteractionPromptEventChannel promptChannel;
        [SerializeField] private Camera viewCamera;
        [Tooltip("The canvas the marker lives in (for screen → canvas conversion).")]
        [SerializeField] private Canvas canvas;
        [Tooltip("Marker root: moved to the anchor's screen position.")]
        [SerializeField] private RectTransform marker;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text actionText;
        [SerializeField] private TMP_Text detailText;
        [Tooltip("Key cap shared by tap and hold actions.")]
        [SerializeField] private GameObject keyCap;
        [Tooltip("Radial ring shown for hold actions; fills while E is held.")]
        [SerializeField] private Image holdRing;
        [SerializeField] private GameObject holdRingBack;
        [Tooltip("World marker ornament.")]
        [SerializeField] private RectTransform diamond;

        [Header("Motion")]
        [SerializeField, Min(0f)] private float screenMargin = 60f;
        [SerializeField, Min(0.1f)] private float followSharpness = 18f;
        [SerializeField, Min(.001f)] private float openSeconds = .09f;
        [SerializeField, Min(.001f)] private float closeSeconds = .12f;
        [SerializeField] private CanvasGroup stripGroup;
        [SerializeField] private FocusHudEventChannel focusChannel;

        // Retain legacy scene data without applying the old looping animation.
        [SerializeField, HideInInspector] private float fadeSpeed, popDuration, pulseScale, pulseSpeed;

        private InteractionPrompt _prompt = InteractionPrompt.Hidden;
        private bool _placed, _focused;
        private RectTransform _area;

        private void Awake()
        {
            _area = marker.parent as RectTransform;
            group.interactable = group.blocksRaycasts = false;
            if (stripGroup != null) stripGroup.interactable = stripGroup.blocksRaycasts = false;
        }

        private void OnEnable()
        {
            promptChannel.Raised += OnPrompt;
            if (focusChannel != null) focusChannel.Raised += OnFocus;
            _focused = false;
            _prompt = InteractionPrompt.Hidden;
            SetAlpha(0);
        }

        private void OnDisable()
        {
            promptChannel.Raised -= OnPrompt;
            if (focusChannel != null) focusChannel.Raised -= OnFocus;
            SetAlpha(0);
        }

        private void OnFocus(FocusHudState state)
        {
            _focused = state.Visible;
            if (_focused) SetAlpha(0);
        }

        private void SetAlpha(float alpha)
        {
            group.alpha = alpha;
            if (stripGroup != null) stripGroup.alpha = alpha;
            if (alpha <= 0) _placed = false;
        }

        private void OnPrompt(InteractionPrompt p)
        {
            bool changed = !_prompt.Visible || p.Text != _prompt.Text;
            _prompt = p;
            if (!p.Visible) return;
            if (changed)
            {
                _placed = false;
                int split = p.Text.IndexOf('\n');
                string action = split < 0 ? p.Text : p.Text.Substring(0, split);
                bool prepare = action == "Kandili yak";
                actionText.text = prepare ? "Kandili kavra" : action;
                detailText.text = prepare ? "Fitili seçip ateşle." :
                    split < 0 ? string.Empty : p.Text.Substring(split + 1);
                detailText.gameObject.SetActive(prepare || split >= 0);
            }
            keyCap.SetActive(true);
            holdRingBack.SetActive(p.IsHold);
            holdRing.gameObject.SetActive(p.IsHold);
            holdRing.fillAmount = p.HoldProgress;
        }

        private void LateUpdate()
        {
            if (_focused || (!_prompt.Visible && group.alpha == 0)) return;
            float dt = Time.unscaledDeltaTime;
            if (_prompt.Visible && viewCamera != null)
            {
                Vector3 screen = viewCamera.WorldToScreenPoint(_prompt.Anchor);
                if (screen.z <= 0)
                {
                    SetAlpha(0);
                    return;
                }
                screen.x = Mathf.Clamp(screen.x, screenMargin, Screen.width - screenMargin);
                screen.y = Mathf.Clamp(screen.y, screenMargin, Screen.height - screenMargin);
                Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, uiCam, out Vector2 target);
                marker.anchoredPosition = _placed ? Vector2.Lerp(marker.anchoredPosition, target,
                    1f - Mathf.Exp(-followSharpness * dt)) : target;
                _placed = true;
                if (group.alpha < 1) SetAlpha(Mathf.MoveTowards(group.alpha, 1, dt / openSeconds));
            }
            else SetAlpha(Mathf.MoveTowards(group.alpha, 0, dt / closeSeconds));
        }
    }
}


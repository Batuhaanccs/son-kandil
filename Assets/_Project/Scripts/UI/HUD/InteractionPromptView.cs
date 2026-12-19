using SonKandil.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SonKandil.UI
{
    /// <summary>
    /// The interaction marker, pinned in the world on the thing under the crosshair: a small brass
    /// diamond, the key (or a ring that fills while E is held), the action, and a line of detail.
    /// Prompt text convention: first line = action, the rest = detail. It pops in, follows its
    /// anchor smoothly, stays on screen at the edges and fades out.
    /// </summary>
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
        [Tooltip("Key cap shown for a tap (hidden for hold actions).")]
        [SerializeField] private GameObject keyCap;
        [Tooltip("Radial ring shown for hold actions; fills while E is held.")]
        [SerializeField] private Image holdRing;
        [SerializeField] private GameObject holdRingBack;
        [Tooltip("The diamond: pulses gently while shown.")]
        [SerializeField] private RectTransform diamond;

        [Header("Motion")]
        [SerializeField, Min(0f)] private float screenMargin = 60f;
        [SerializeField, Min(0.1f)] private float followSharpness = 18f;
        [SerializeField, Min(0.1f)] private float fadeSpeed = 10f;
        [SerializeField, Min(0.01f)] private float popDuration = 0.14f;
        [SerializeField, Min(0f)] private float pulseScale = 0.08f;
        [SerializeField, Min(0f)] private float pulseSpeed = 3f;

        private InteractionPrompt _prompt = InteractionPrompt.Hidden;
        private bool _placed;
        private float _popT = 1f;
        private RectTransform _area;

        private void Awake()
        {
            _area = marker.parent as RectTransform;
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            promptChannel.Raised += OnPrompt;
            OnPrompt(InteractionPrompt.Hidden);
        }

        private void OnDisable() => promptChannel.Raised -= OnPrompt;

        private void OnPrompt(InteractionPrompt p)
        {
            bool newContent = p.Visible && (!_prompt.Visible || p.Text != _prompt.Text || (p.Anchor - _prompt.Anchor).sqrMagnitude > 0.01f);
            bool newTarget = p.Visible && (!_prompt.Visible || (p.Anchor - _prompt.Anchor).sqrMagnitude > 0.25f);
            _prompt = p;
            if (!p.Visible) return;

            if (newContent)
            {
                int split = p.Text.IndexOf('\n');
                actionText.text = split < 0 ? p.Text : p.Text.Substring(0, split);
                detailText.text = split < 0 ? string.Empty : p.Text.Substring(split + 1);
                detailText.gameObject.SetActive(split >= 0);
            }
            if (newTarget)
            {
                _popT = 0f;
                if (group.alpha < 0.05f) _placed = false; // appear right where it belongs, no slide in
            }

            keyCap.SetActive(!p.IsHold);
            holdRingBack.SetActive(p.IsHold);
            holdRing.gameObject.SetActive(p.IsHold);
            holdRing.fillAmount = p.HoldProgress;
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            bool show = _prompt.Visible && viewCamera != null;
            Vector2 local = marker.anchoredPosition;
            if (show)
            {
                Vector3 screen = viewCamera.WorldToScreenPoint(_prompt.Anchor);
                if (screen.z <= 0f) show = false;
                else
                {
                    screen.x = Mathf.Clamp(screen.x, screenMargin, Screen.width - screenMargin);
                    screen.y = Mathf.Clamp(screen.y, screenMargin, Screen.height - screenMargin);
                    Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, screen, uiCam, out Vector2 target);
                    local = _placed ? Vector2.Lerp(local, target, 1f - Mathf.Exp(-followSharpness * dt)) : target;
                    _placed = true;
                }
            }
            marker.anchoredPosition = local;

            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * dt);
            if (group.alpha <= 0f) _placed = false;

            _popT = Mathf.Min(1f, _popT + dt / popDuration);
            float pop = 1f + 0.25f * Mathf.Sin(_popT * Mathf.PI) * (1f - _popT);
            marker.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, _popT) * pop;
            if (diamond != null)
            {
                float pulse = 1f + pulseScale * Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f);
                diamond.localScale = Vector3.one * pulse;
            }
        }
    }
}

using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>
    /// Hides the gameplay HUD outside play (main menu, dawn, win, lose) and while a full-screen panel such
    /// as the shop is open, via a CanvasGroup.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class HudVisibility : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Optional: the HUD hides while this is true (shop open).")]
        [SerializeField] private BoolEventChannel overlayOpenChannel;

        private CanvasGroup _group;
        private bool _stateVisible;
        private bool _overlayOpen;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            if (overlayOpenChannel != null) overlayOpenChannel.Raised += OnOverlay;
            _stateVisible = stateChannel.HasValue && Visible(stateChannel.Last);
            Apply();
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnState;
            if (overlayOpenChannel != null) overlayOpenChannel.Raised -= OnOverlay;
        }

        private void OnState(GameStateChange c)
        {
            _stateVisible = Visible(c);
            Apply();
        }

        private void OnOverlay(bool open)
        {
            _overlayOpen = open;
            Apply();
        }

        private void Apply() => _group.alpha = _stateVisible && !_overlayOpen ? 1f : 0f;

        // Dawn has its own full-screen summary and blessing cards; the HUD would only clutter it.
        private static bool Visible(GameStateChange c) => !c.Paused && c.Current is GameState.Prep or GameState.Night;
    }
}

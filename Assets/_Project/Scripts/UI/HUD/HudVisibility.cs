using SonKandil.Core.GameFlow;
using UnityEngine;

namespace SonKandil.UI
{
    /// <summary>Hides the gameplay HUD outside play (main menu, win, lose) via a CanvasGroup.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class HudVisibility : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;

        private CanvasGroup _group;

        private void Awake() => _group = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            stateChannel.Raised += OnState;
            _group.alpha = stateChannel.HasValue && Visible(stateChannel.Last.Current) ? 1f : 0f;
        }

        private void OnDisable() => stateChannel.Raised -= OnState;

        private void OnState(GameStateChange c) => _group.alpha = Visible(c.Current) ? 1f : 0f;

        private static bool Visible(GameState s) => s is GameState.Prep or GameState.Night or GameState.Dawn;
    }
}

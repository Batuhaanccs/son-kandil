using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Core.GameFlow
{
    /// <summary>Raised by the GameStateManager on every state or pause change. Every other system listens here.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Game State Event Channel", fileName = "GameStateEvent")]
    public sealed class GameStateEventChannel : EventChannel<GameStateChange>
    {
        /// <summary>Last raised value, so a listener enabled late can sync immediately.</summary>
        public GameStateChange Last { get; private set; }
        public bool HasValue { get; private set; }

        public void RaiseAndRemember(GameStateChange change)
        {
            Last = change;
            HasValue = true;
            Raise(change);
        }

        private void OnEnable() => HasValue = false; // do not leak state between play sessions
    }
}

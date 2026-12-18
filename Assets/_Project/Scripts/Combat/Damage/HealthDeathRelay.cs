using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>
    /// Forwards a Health's death to a channel (e.g. Gate -> "GateDestroyed", Player -> "PlayerDied"),
    /// so the game state manager reacts without knowing what died.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class HealthDeathRelay : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel diedChannel;

        private Health _health;

        private void Awake() => _health = GetComponent<Health>();
        private void OnEnable() => _health.Died += OnDied;
        private void OnDisable() => _health.Died -= OnDied;

        private void OnDied(DamageInfo _)
        {
            if (diedChannel != null) diedChannel.Raise();
        }
    }
}

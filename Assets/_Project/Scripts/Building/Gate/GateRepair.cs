using SonKandil.Combat;
using SonKandil.Core.GameFlow;
using SonKandil.Economy;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Building
{
    /// <summary>
    /// Repairing the gate with gold, by day or in the middle of a night: look at it and hold Interact.
    /// Every completed hold spends gold and restores a chunk of health; keep holding to repeat.
    /// Standing at the gate to repair is itself the risk (the swarm is on the other side).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class GateRepair : MonoBehaviour, IInteractable
    {
        [SerializeField] private GoldWallet wallet;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private SonKandil.Core.Audio.SoundEventChannel soundChannel;
        [SerializeField] private SonKandil.Core.Audio.SoundCue repairCue;

        [Header("Tuning")]
        [SerializeField, Min(0.1f)] private float holdSeconds = 0.8f;
        [SerializeField, Min(0)] private int goldPerRepair = 10;
        [SerializeField, Min(1)] private float healthPerRepair = 250f;

        private Health _health;
        private bool _allowed;
        private string _prompt;

        public bool CanInteract => _allowed && _health.IsAlive && _health.Current < _health.Max;
        public string Prompt => _prompt;
        public float HoldDuration => holdSeconds;
        public bool RepeatHold => true;

        private void Awake() => _health = GetComponent<Health>();

        private void Start() => RefreshPrompt(); // Health's own Awake may run after our OnEnable

        private void OnEnable()
        {
            _health.Changed += OnChanged;
            wallet.Changed += OnGold;
            stateChannel.Raised += OnState;
            if (stateChannel.HasValue) OnState(stateChannel.Last);
            RefreshPrompt();
        }

        private void OnDisable()
        {
            _health.Changed -= OnChanged;
            wallet.Changed -= OnGold;
            stateChannel.Raised -= OnState;
        }

        private void OnState(GameStateChange c) =>
            _allowed = !c.Paused && c.Current is GameState.Prep or GameState.Night;

        public void Interact() { } // tapping does nothing; repairing takes a hold

        public void CompleteHold()
        {
            if (!CanInteract || !wallet.TrySpend(goldPerRepair)) return;
            _health.Heal(healthPerRepair);
            if (soundChannel != null) soundChannel.Play(repairCue, transform.position + Vector3.up * 2f);
        }

        private void OnChanged(float current, float max) => RefreshPrompt();
        private void OnGold(int gold) => RefreshPrompt();

        /// <summary>Built only when health or gold changes, not every frame.</summary>
        private void RefreshPrompt()
        {
            string cost = wallet.CanAfford(goldPerRepair)
                ? $"{goldPerRepair} altın"
                : $"<color=#ff6655>{goldPerRepair} altın (yetmiyor)</color>";
            _prompt = $"Kapı: {Mathf.CeilToInt(_health.Current)}/{Mathf.CeilToInt(_health.Max)}\n" +
                      $"[E basılı tut] tamir et: +{Mathf.RoundToInt(healthPerRepair)} can, {cost}";
        }
    }
}

using System;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Runtime;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// The kandil in the courtyard. During Prep: tap Interact to choose its level (risk vs reward),
    /// hold to light it, which requests the night. Its light follows the chosen level at night and
    /// dims during the day. At night the Al karısı can blow it out (<see cref="ISnuffableLight"/>):
    /// while it is out, kills pay less, until the player holds Interact at it to relight it.
    /// </summary>
    public sealed class Kandil : MonoBehaviour, IInteractable, ISnuffableLight
    {
        [SerializeField] private RunData run;
        [SerializeField] private Light flameLight;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel nightStartRequested;
        [Tooltip("Raised true when the flame is blown out and false when it is relit (the swarm grows bolder in the dark).")]
        [SerializeField] private BoolEventChannel snuffedChannel;
        [SerializeField, Min(0.1f)] private float holdToLight = 1f;
        [SerializeField, Min(0.1f)] private float holdToRelight = 1.5f;

        [Header("Day look")]
        [SerializeField, Min(0)] private float unlitIntensity = 0.3f;
        [SerializeField, Min(0)] private float unlitRange = 3f;
        [SerializeField, Min(0.1f)] private float lightFadeSpeed = 4f;

        [Header("Snuffed look")]
        [SerializeField, Min(0)] private float snuffedIntensity = 0.05f;
        [SerializeField, Min(0)] private float snuffedRange = 2f;

        private int _selected;
        private bool _prep;
        private bool _lit;
        private bool _snuffed;
        private float _targetIntensity, _targetRange;
        private string _prompt;

        /// <summary>Raised with true when blown out, false when relit or the night ends.</summary>
        public event Action<bool> SnuffedChanged;

        public int SelectedLevel => _selected;
        public bool IsSnuffed => _snuffed;

        public bool IsLit => _lit && !_snuffed;
        public Vector3 Position => transform.position;

        public bool CanInteract => _prep || _snuffed;
        public string Prompt => _prompt;
        public float HoldDuration => _snuffed ? holdToRelight : holdToLight;
        public bool RepeatHold => false;

        private void Awake()
        {
            _selected = run != null ? run.defaultKandilLevel : 0;
            RefreshPrompt();
            ApplyTargets(snap: true);
        }

        private void OnEnable()
        {
            stateChannel.Raised += OnStateChanged;
            if (stateChannel.HasValue) OnStateChanged(stateChannel.Last);
        }

        private void OnDisable() => stateChannel.Raised -= OnStateChanged;

        private void OnStateChanged(GameStateChange change)
        {
            _prep = change.Current == GameState.Prep && !change.Paused;
            _lit = change.Current == GameState.Night || (change.Paused && _lit);
            if (!_lit) SetSnuffed(false); // a new night always starts with the flame burning
            RefreshPrompt();
            ApplyTargets(snap: false);
        }

        public void Interact()
        {
            if (!_prep || run == null || run.kandilLevels.Length == 0) return;
            _selected = (_selected + 1) % run.kandilLevels.Length;
            RefreshPrompt();
        }

        public void CompleteHold()
        {
            if (_snuffed) { SetSnuffed(false); return; }
            if (!_prep) return;
            nightStartRequested.Raise();
        }

        public void Snuff()
        {
            if (IsLit) SetSnuffed(true);
        }

        private void SetSnuffed(bool snuffed)
        {
            if (_snuffed == snuffed) return;
            _snuffed = snuffed;
            RefreshPrompt();
            ApplyTargets(snap: snuffed); // blown out: goes dark at once; relit: fades back up
            SnuffedChanged?.Invoke(snuffed);
            if (snuffedChannel != null) snuffedChannel.Raise(snuffed);
        }

        private void RefreshPrompt()
        {
            if (_snuffed) { _prompt = "<color=#ff6655>Kandil söndü!</color> Sürü azdı, ganimet azaldı\n[E basılı tut] yeniden yak"; return; }
            if (run == null || run.kandilLevels.Length == 0) { _prompt = "Kandil"; return; }
            RunData.KandilLevel l = run.GetLevel(_selected);
            _prompt = $"Kandil: <b>{l.displayName}</b>  (düşman ×{l.enemyMultiplier:0.##}, ödül ×{l.rewardMultiplier:0.##})\n" +
                      "[E] kademe değiştir   ·   [E basılı tut] yak ve geceyi başlat";
        }

        private void ApplyTargets(bool snap)
        {
            RunData.KandilLevel l = run != null ? run.GetLevel(_selected) : default;
            _targetIntensity = _snuffed ? snuffedIntensity : _lit ? l.lightIntensity : unlitIntensity;
            _targetRange = _snuffed ? snuffedRange : _lit ? l.lightRange : unlitRange;
            if (snap && flameLight != null)
            {
                flameLight.intensity = _targetIntensity;
                flameLight.range = _targetRange;
            }
        }

        private void Update()
        {
            if (flameLight == null) return;
            float k = 1f - Mathf.Exp(-lightFadeSpeed * Time.deltaTime);
            flameLight.intensity = Mathf.Lerp(flameLight.intensity, _targetIntensity, k);
            flameLight.range = Mathf.Lerp(flameLight.range, _targetRange, k);
        }
    }
}

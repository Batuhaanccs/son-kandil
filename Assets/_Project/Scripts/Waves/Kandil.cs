using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// The kandil in the courtyard. During Prep: tap Interact to choose its level (risk vs reward),
    /// hold to light it, which requests the night. Its light follows the chosen level at night and
    /// dims during the day.
    /// </summary>
    public sealed class Kandil : MonoBehaviour, IInteractable
    {
        [SerializeField] private RunData run;
        [SerializeField] private Light flameLight;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel nightStartRequested;
        [SerializeField, Min(0.1f)] private float holdToLight = 1f;

        [Header("Day look")]
        [SerializeField, Min(0)] private float unlitIntensity = 0.3f;
        [SerializeField, Min(0)] private float unlitRange = 3f;
        [SerializeField, Min(0.1f)] private float lightFadeSpeed = 4f;

        private int _selected;
        private bool _prep;
        private bool _lit;
        private float _targetIntensity, _targetRange;
        private string _prompt;

        public int SelectedLevel => _selected;

        public bool CanInteract => _prep;
        public string Prompt => _prompt;
        public float HoldDuration => holdToLight;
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
            if (!_prep) return;
            nightStartRequested.Raise();
        }

        private void RefreshPrompt()
        {
            if (run == null || run.kandilLevels.Length == 0) { _prompt = "Kandil"; return; }
            RunData.KandilLevel l = run.GetLevel(_selected);
            _prompt = $"Kandil: <b>{l.displayName}</b>  (düşman ×{l.enemyMultiplier:0.##}, ödül ×{l.rewardMultiplier:0.##})\n" +
                      "[E] kademe değiştir   ·   [E basılı tut] yak ve geceyi başlat";
        }

        private void ApplyTargets(bool snap)
        {
            RunData.KandilLevel l = run != null ? run.GetLevel(_selected) : default;
            _targetIntensity = _lit ? l.lightIntensity : unlitIntensity;
            _targetRange = _lit ? l.lightRange : unlitRange;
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

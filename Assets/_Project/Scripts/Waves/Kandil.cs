using System;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Runtime;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>
    /// The kandil in the courtyard, lit by hand with flint and steel (<see cref="IRitualTarget"/>).
    /// During Prep the player takes it in hand, sets the wick (higher = more creatures, more gold)
    /// and strikes until it catches; catching flares the flame, raises <see cref="ignited"/> (the
    /// courtyard lights answer) and requests the night a moment later. At night the Al karısı can
    /// blow it out (<see cref="ISnuffableLight"/>): kills pay less until the player strikes it alight again.
    /// </summary>
    public sealed class Kandil : MonoBehaviour, IInteractable, IAnchoredInteractable, IRitualTarget, ISnuffableLight
    {
        [SerializeField] private RunData run;
        [SerializeField] private Light flameLight;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel nightStartRequested;
        [Tooltip("Raised the moment the flame catches in Prep (courtyard lights answer, distant drums).")]
        [SerializeField] private VoidEventChannel ignited;
        [Tooltip("Raised true when the flame is blown out and false when it is relit (the swarm grows bolder in the dark).")]
        [SerializeField] private BoolEventChannel snuffedChannel;
        [SerializeField] private RitualTargetEventChannel ritualRequested;

        [Header("Lighting by hand")]
        [Tooltip("Strikes it takes to light the kandil before the night.")]
        [SerializeField, Min(1)] private int strikesToLight = 3;
        [Tooltip("Strikes it takes to relight it after the Al karısı blew it out.")]
        [SerializeField, Min(1)] private int strikesToRelight = 3;
        [Tooltip("Seconds between the flame catching and the night starting (the lights answer meanwhile).")]
        [SerializeField, Min(0f)] private float nightDelay = 1.1f;
        [Tooltip("Extra flame on catching, as a multiple of the level's intensity; fades back.")]
        [SerializeField, Min(0f)] private float catchFlare = 2.2f;
        [Tooltip("Wick glow added by each strike's sparks (intensity), fading quickly.")]
        [SerializeField, Min(0f)] private float strikeGlow = 6f;
        [SerializeField, Min(0.1f)] private float flareFadeSpeed = 3f;
        [Tooltip("If the night request is refused (e.g. the game was paused that frame), ask again after this long.")]
        [SerializeField, Min(0.05f)] private float nightRetry = 0.25f;

        [Header("Day look")]
        [SerializeField, Min(0)] private float unlitIntensity = 0.3f;
        [SerializeField, Min(0)] private float unlitRange = 3f;
        [Tooltip("Ember glow of the unlit wick per level step (shows the chosen wick height).")]
        [SerializeField, Min(0)] private float emberPerLevel = 0.6f;
        [SerializeField, Min(0.1f)] private float lightFadeSpeed = 4f;

        [Header("Snuffed look")]
        [SerializeField, Min(0)] private float snuffedIntensity = 0.05f;
        [SerializeField, Min(0)] private float snuffedRange = 2f;

        [Header("Kandil Har (momentum flame surge)")]
        [SerializeField, Min(0f)] private float harIntensityBoost = 0.45f;
        [SerializeField, Min(0f)] private float harRangeBoost = 0.35f;

        [Header("Prompt")]
        [Tooltip("Height above the flame where the prompt marker sits.")]
        [SerializeField] private float promptHeight = 0.45f;
        [Tooltip("Highest the prompt may sit above the viewer's eye, in metres.")]
        [SerializeField] private float maxPromptRise = 0.6f;

        private int _selected;
        private bool _prep;
        private bool _lit;
        private bool _snuffed;
        private bool _inHand;
        private bool _igniting;
        private bool _paused;
        private float _nightAt = -1f;
        private int _strikes;
        private float _flare;
        private float _harLevel;
        private float _baseIntensity;
        private float _targetIntensity, _targetRange;
        private string _prompt;

        /// <summary>Raised with true when blown out, false when relit or the night ends.</summary>
        public event Action<bool> SnuffedChanged;
        /// <summary>Wick raised or lowered (new level).</summary>
        public event Action<int> LevelChanged;
        /// <summary>Steel struck flint over the wick (true if that strike lit it).</summary>
        public event Action<bool> Struck;
        public event Action Changed;

        public int SelectedLevel => _selected;
        public bool IsSnuffed => _snuffed;
        public float HarLevel { get => _harLevel; set => _harLevel = Mathf.Clamp01(value); }

        public bool IsLit => _lit && !_snuffed;
        public Vector3 Position => transform.position;

        // IInteractable: a press takes it in hand; PlayerRitual does the rest.
        public bool CanInteract => !_inHand && !_igniting && (_prep || _snuffed) && ritualRequested != null;
        public string Prompt => _prompt;
        public float HoldDuration => 0f;
        public bool RepeatHold => false;

        // IRitualTarget
        public Vector3 FocusPoint => flameLight != null ? flameLight.transform.position : transform.position + Vector3.up;
        public bool AcceptsStrikes => !_igniting && (_prep || _snuffed);
        public bool CanAdjust => _prep && !_igniting && run != null && run.kandilLevels.Length > 1;
        public int Level => _selected;
        public int LevelCount => run != null ? run.kandilLevels.Length : 0;
        public int StrikesDone => _strikes;
        public int StrikesNeeded => _snuffed ? strikesToRelight : strikesToLight;

        public string Title
        {
            get
            {
                if (_snuffed) return "Kandil söndü";
                return run != null && run.kandilLevels.Length > 0 ? $"Fitil: {run.GetLevel(_selected).displayName}" : "Kandil";
            }
        }

        public string Detail
        {
            get
            {
                if (_snuffed) return "Karanlıkta sürü azar, ganimet yarıya iner";
                if (run == null || run.kandilLevels.Length == 0) return string.Empty;
                RunData.KandilLevel l = run.GetLevel(_selected);
                return $"Sürü ×{l.enemyMultiplier:0.##}    Altın ×{l.rewardMultiplier:0.##}";
            }
        }

        public Vector3 PromptAnchor(Vector3 viewPoint)
        {
            Vector3 p = FocusPoint + Vector3.up * promptHeight;
            // The lamp sits high on its column: keep the prompt near eye level, clear of the top HUD.
            p.y = Mathf.Min(p.y, viewPoint.y + maxPromptRise);
            return p;
        }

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
            _paused = change.Paused;
            _lit = change.Current == GameState.Night || (change.Paused && _lit);
            if (change.Current != GameState.Prep && !change.Paused) { _igniting = false; _nightAt = -1f; }
            if (!_lit) SetSnuffed(false); // a new night always starts with the flame burning
            RefreshPrompt();
            ApplyTargets(snap: false);
            Changed?.Invoke();
        }

        public void Interact()
        {
            if (CanInteract) ritualRequested.Raise(this);
        }

        public void CompleteHold() { }

        public void BeginRitual()
        {
            _inHand = true;
            _strikes = 0;
            Changed?.Invoke();
        }

        public void EndRitual()
        {
            _inHand = false;
            if (!_igniting) _strikes = 0;
            Changed?.Invoke();
        }

        public void Adjust(int step)
        {
            if (!CanAdjust) return;
            int next = Mathf.Clamp(_selected + step, 0, run.kandilLevels.Length - 1);
            if (next == _selected) return;
            _selected = next;
            RefreshPrompt();
            ApplyTargets(snap: false);
            LevelChanged?.Invoke(_selected);
            Changed?.Invoke();
        }

        public bool Strike(Vector3 sparkPoint)
        {
            if (!AcceptsStrikes) return false;
            _strikes++;
            bool caught = _strikes >= StrikesNeeded;
            _flare = Mathf.Max(_flare, strikeGlow);
            if (caught)
            {
                if (_snuffed)
                {
                    SetSnuffed(false);
                    _flare = run != null ? run.GetLevel(_selected).lightIntensity * catchFlare * 0.6f : strikeGlow;
                }
                else
                {
                    _igniting = true;
                    _nightAt = Time.time + nightDelay;
                    _flare = run != null ? run.GetLevel(_selected).lightIntensity * catchFlare : strikeGlow;
                    if (ignited != null) ignited.Raise();
                }
                _strikes = 0;
                RefreshPrompt();
                ApplyTargets(snap: false);
            }
            Struck?.Invoke(caught);
            Changed?.Invoke();
            return caught;
        }

        public void Snuff()
        {
            if (IsLit) SetSnuffed(true);
        }

        private void SetSnuffed(bool snuffed)
        {
            if (_snuffed == snuffed) return;
            _snuffed = snuffed;
            _strikes = 0;
            RefreshPrompt();
            ApplyTargets(snap: snuffed); // blown out: goes dark at once; relit: flares back up
            SnuffedChanged?.Invoke(snuffed);
            if (snuffedChannel != null) snuffedChannel.Raise(snuffed);
            Changed?.Invoke();
        }

        private void RefreshPrompt()
        {
            if (_snuffed) { _prompt = "Kandili yeniden çak\n<color=#ff6655>Kandil söndü, sürü azdı</color>"; return; }
            _prompt = run != null && run.kandilLevels.Length > 0
                ? $"Kandili yak\nfitil {run.GetLevel(_selected).displayName} · geceyi başlatır"
                : "Kandili yak";
        }

        private void ApplyTargets(bool snap)
        {
            RunData.KandilLevel l = run != null ? run.GetLevel(_selected) : default;
            bool burning = _lit || _igniting;
            _targetIntensity = _snuffed ? snuffedIntensity : burning ? l.lightIntensity : unlitIntensity + emberPerLevel * _selected;
            _targetRange = _snuffed ? snuffedRange : burning ? l.lightRange : unlitRange;
            if (snap && flameLight != null)
            {
                _baseIntensity = _targetIntensity;
                flameLight.intensity = _targetIntensity;
                flameLight.range = _targetRange;
            }
        }

        private void Update()
        {
            // Keep asking until the night really starts (OnStateChanged clears _igniting then).
            if (_igniting && !_paused && _nightAt >= 0f && Time.time >= _nightAt)
            {
                _nightAt = Time.time + nightRetry;
                nightStartRequested.Raise();
            }

            if (flameLight == null) return;
            float k = 1f - Mathf.Exp(-lightFadeSpeed * Time.deltaTime);
            _flare *= Mathf.Exp(-flareFadeSpeed * Time.deltaTime);
            if (_flare < 0.01f) _flare = 0f;
            _baseIntensity = Mathf.Lerp(_baseIntensity, _targetIntensity, k);
            float harBoost = IsLit ? _harLevel : 0f;
            flameLight.intensity = _baseIntensity * (1f + harBoost * harIntensityBoost) + _flare;
            flameLight.range = Mathf.Lerp(flameLight.range, _targetRange * (1f + harBoost * harRangeBoost), k);
        }
    }
}

using SonKandil.Core.Audio;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Pooling;
using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Working at the kandil with flint and steel. Taking it in hand puts the weapon away, brings the
    /// flint and fire-steel up and turns the view onto the wick. W / S raise or lower the wick (the
    /// night's risk and reward), each left click strikes steel on flint (sparks, a flash that lights
    /// the dark for an instant, a kick of the hands), and the strike that catches lights the lamp.
    /// E lets go. The kandil itself decides how many strikes it takes and what lighting it does.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerRitual : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerWeaponController weapons;
        [SerializeField] private ViewmodelArms arms;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private Transform viewPoint;
        [SerializeField] private RitualTargetEventChannel ritualRequested;
        [SerializeField] private FocusHudEventChannel focusHud;
        [Tooltip("Any real state change (night falls, dawn, defeat) takes the kandil out of the hands.")]
        [SerializeField] private GameStateEventChannel stateChannel;

        [Header("Strike")]
        [SerializeField] private PrefabPool effectPool;
        [Tooltip("Sparks + flash spawned where steel meets flint, aimed at the wick.")]
        [SerializeField] private PooledObject sparksPrefab;
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue strikeCue;
        [Tooltip("Shortest time between two strikes.")]
        [SerializeField, Min(0.05f)] private float strikeInterval = 0.32f;
        [Tooltip("Time from the click to steel meeting flint (matches the Strike clip's contact frame).")]
        [SerializeField, Min(0f)] private float contactDelay = 0.1f;
        [Tooltip("Kick of the view on each strike (degrees up, sideways).")]
        [SerializeField] private Vector2 strikeKick = new Vector2(0.8f, 0.4f);
        [Tooltip("Fallback spark point in front of the eyes when the arms have none (right, up, forward).")]
        [SerializeField] private Vector3 fallbackSparkOffset = new Vector3(-0.06f, -0.18f, 0.46f);

        [Header("View")]
        [SerializeField, Min(0.1f)] private float guideSharpness = 7f;
        [Tooltip("Seconds the view is eased onto the wick after taking hold.")]
        [SerializeField, Min(0f)] private float guideTime = 0.45f;
        [Tooltip("How far the view may turn away from the kandil while holding it (degrees each side).")]
        [SerializeField, Range(5f, 180f)] private float yawHalfRange = 55f;
        [Tooltip("Seconds to watch the flame catch before the hands let go.")]
        [SerializeField, Min(0f)] private float catchHold = 0.7f;

        private IRitualTarget _target;
        private bool _armsInUse;
        private float _since;
        private float _nextStrike;
        private float _contactAt = -1f;
        private float _releaseAt = -1f;
        private int _lastStep;
        private bool _settled;

        public bool IsBusy => _target != null;

        private void OnEnable()
        {
            ritualRequested.Raised += OnRitualRequested;
            input.InteractPressed += OnLetGoPressed;
            input.AttackPressed += OnStrikePressed;
            if (stateChannel != null) stateChannel.Raised += OnStateChanged;
        }

        private void OnDisable()
        {
            ritualRequested.Raised -= OnRitualRequested;
            input.InteractPressed -= OnLetGoPressed;
            input.AttackPressed -= OnStrikePressed;
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
            if (_target != null) End();
        }

        private void OnRitualRequested(IRitualTarget target)
        {
            if (_target != null || target == null || motor.IsExternallyControlled) return;
            _target = target;
            _since = 0f;
            _contactAt = -1f;
            _releaseAt = -1f;
            _nextStrike = Time.time + 0.2f; // the hands need a moment to come up
            // W/S already held while walking up does not count as a choice: wait for a fresh push.
            _lastStep = input.Move.y > 0.5f ? 1 : input.Move.y < -0.5f ? -1 : 0;
            _settled = false;

            motor.SetExternalControl(true);
            interactor.enabled = false;
            _armsInUse = arms != null && arms.SupportsRituals;
            weapons.SetHolstered(true, keepArms: _armsInUse);
            if (_armsInUse) arms.SetRitual(ArmsRitual.Strike);
            look.GuideTowards(target.FocusPoint, guideSharpness);

            target.Changed += PublishHud;
            target.BeginRitual();
            PublishHud();
        }

        private void OnStateChanged(GameStateChange change)
        {
            if (_target != null && !change.Paused && change.Current != change.Previous) End();
        }

        private void OnLetGoPressed()
        {
            if (_target != null && _releaseAt < 0f) End();
        }

        private void OnStrikePressed()
        {
            if (_target == null || _releaseAt >= 0f || _contactAt >= 0f || !_target.AcceptsStrikes || Time.time < _nextStrike) return;
            _nextStrike = Time.time + strikeInterval;
            _contactAt = Time.time + contactDelay;
            if (_armsInUse) arms.PlayStrike();
        }

        private void Update()
        {
            if (_target == null) return;
            _since += Time.deltaTime;
            if (!_settled && _since >= guideTime && _releaseAt < 0f)
            {
                _settled = true; // clamp around where the view settled, once
                look.StopGuide();
                look.ClampYaw(transform.eulerAngles.y, yawHalfRange);
            }

            // Raise / lower the wick on each new push of W or S.
            int step = input.Move.y > 0.5f ? 1 : input.Move.y < -0.5f ? -1 : 0;
            if (step != 0 && step != _lastStep && _target.CanAdjust) _target.Adjust(step);
            _lastStep = step;

            if (_contactAt >= 0f && Time.time >= _contactAt)
            {
                _contactAt = -1f;
                Contact();
            }

            if (_releaseAt >= 0f && Time.time >= _releaseAt) End();
        }

        private void Contact()
        {
            Vector3 spark = arms != null && _armsInUse && arms.SparkPoint != null
                ? arms.SparkPoint.position
                : viewPoint.TransformPoint(fallbackSparkOffset);
            Vector3 toWick = _target.FocusPoint - spark;
            Quaternion aim = toWick.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(toWick) : viewPoint.rotation;
            if (effectPool != null && sparksPrefab != null) effectPool.Spawn(sparksPrefab, spark, aim);
            if (soundChannel != null) soundChannel.Play(strikeCue, spark);
            look.AddRecoil(new Vector2(strikeKick.x, Random.Range(-strikeKick.y, strikeKick.y)));

            if (_target.Strike(spark))
            {
                // Caught: watch it flare, then the hands come down.
                _releaseAt = Time.time + catchHold;
                look.GuideTowards(_target.FocusPoint, guideSharpness);
            }
        }

        private void PublishHud()
        {
            if (focusHud == null || _target == null) return;
            string controls = _target.CanAdjust
                ? "[W/S] Fitil    [Sol tık] Çak    [E] Bırak"
                : "[Sol tık] Çak    [E] Bırak";
            focusHud.Raise(new FocusHudState(_target.Title, _target.Detail, controls,
                _target.CanAdjust ? _target.LevelCount : 0, _target.Level, _target.StrikesNeeded, _target.StrikesDone));
        }

        private void End()
        {
            IRitualTarget target = _target;
            _target = null;
            target.Changed -= PublishHud;
            target.EndRitual();
            look.StopGuide();
            look.ReleaseYaw();
            motor.SetExternalControl(false);
            if (_armsInUse) arms.SetRitual(ArmsRitual.None);
            weapons.SetHolstered(false);
            if (input.AttackHeld) weapons.ConsumeAttackPress();
            interactor.enabled = true;
            if (focusHud != null) focusHud.Raise(FocusHudState.Hidden);
        }
    }
}

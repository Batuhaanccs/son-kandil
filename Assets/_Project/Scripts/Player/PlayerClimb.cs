using SonKandil.Core;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Input;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Climbing a rope hand over hand. Taking hold puts the weapon away and turns the player to the
    /// wall; W pulls (each pull = one hand reaching up, then both hands hauling the body up), S slides
    /// down, E or Jump lets go. At the top the player pulls over the parapet onto the wall walk.
    /// The body really travels up the wall (with collisions), so the climb takes time and the player
    /// can look around, see what is below, and be hit, but cannot shoot. Holding Sprint makes it an
    /// emergency climb: faster hauls, a faster slide and a quicker roll over the parapet.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerClimb : MonoBehaviour
    {
        private enum Phase { None, Grabbing, Climbing, Mantling }

        [SerializeField] private InputReader input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerWeaponController weapons;
        [SerializeField] private ViewmodelArms arms;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private ClimbPointEventChannel climbRequested;
        [SerializeField] private FocusHudEventChannel focusHud;
        [SerializeField] private CameraMotion cameraMotion;
        [Tooltip("Leaving Prep / Night (dawn, defeat, victory) lets go of the rope.")]
        [SerializeField] private GameStateEventChannel stateChannel;

        [Header("Sound")]
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue grabCue;
        [SerializeField] private SoundCue pullCue;
        [SerializeField] private SoundCue mantleCue;
        [Tooltip("Looping rope-friction sound, played while sliding down.")]
        [SerializeField] private AudioSource slideSource;
        [SerializeField, Range(0f, 1f)] private float slideVolume = 0.7f;

        [Header("Hanging")]
        [Tooltip("Distance from the rope to the player's body centre (the rope hangs in front of the face).")]
        [SerializeField, Min(0.1f)] private float standOff = 0.45f;
        [SerializeField, Min(0.05f)] private float grabDuration = 0.25f;
        [Tooltip("How far the view may turn away from the wall while hanging (degrees each side).")]
        [SerializeField, Range(10f, 180f)] private float yawHalfRange = 80f;

        [Header("Pulling")]
        [Tooltip("Height gained by one pull (one hand over the other).")]
        [SerializeField, Min(0.1f)] private float pullLength = 0.7f;
        [Tooltip("Pulls per second while W is held.")]
        [SerializeField, Min(0.1f)] private float pullsPerSecond = 1.9f;
        [Tooltip("Part of each pull spent reaching up with the free hand before the body moves (0..1).")]
        [SerializeField, Range(0f, 0.9f)] private float reachFraction = 0.4f;
        [SerializeField, Min(0.1f)] private float slideSpeed = 3.2f;
        [Tooltip("Holding Sprint hauls this many times faster (an emergency climb: shakier and quicker).")]
        [SerializeField, Min(1f)] private float sprintPullMultiplier = 1.9f;
        [Tooltip("Holding Sprint while sliding drops this many times faster.")]
        [SerializeField, Min(1f)] private float sprintSlideMultiplier = 1.6f;
        [Tooltip("Holding Sprint at the top rolls over the parapet this many times faster.")]
        [SerializeField, Min(1f)] private float sprintMantleMultiplier = 1.6f;

        [Header("Pulling over the parapet")]
        [Tooltip("Start pulling over when the feet are this far below the wall walk (hands reach the stone).")]
        [SerializeField, Min(0f)] private float mantleReach = 1.2f;
        [Tooltip("How high above the wall walk the body passes over the parapet.")]
        [SerializeField, Min(0f)] private float mantleClearance = 0.5f;
        [SerializeField, Min(0.1f)] private float mantleDuration = 0.75f;
        [Tooltip("Push away from the wall when letting go (m/s).")]
        [SerializeField] private Vector2 releasePush = new Vector2(2f, 1f);

        [Header("Camera")]
        [Tooltip("Roll towards the pulling hand (degrees).")]
        [SerializeField, Min(0f)] private float pullRoll = 4f;
        [Tooltip("Nod down on each haul (degrees).")]
        [SerializeField, Min(0f)] private float pullNod = 2.5f;
        [SerializeField, Min(0f)] private float slideShake = 0.6f;

        private Phase _phase;
        private ClimbPoint _rope;
        private Vector3 _facing;
        private float _facingYaw;
        private float _pulls;          // pulls done; the fraction is how far into the current one
        private float _timer;
        private Vector3 _grabFrom, _grabTo;
        private Vector3 _mantleFrom, _mantleMid;
        private bool _armsInUse;
        private bool _hurriedMantle;

        public bool IsClimbing => _phase != Phase.None;

        private void OnEnable()
        {
            climbRequested.Raised += OnClimbRequested;
            input.InteractPressed += OnLetGoPressed;
            input.JumpPressed += OnLetGoPressed;
            if (stateChannel != null) stateChannel.Raised += OnStateChanged;
        }

        private void OnDisable()
        {
            climbRequested.Raised -= OnClimbRequested;
            input.InteractPressed -= OnLetGoPressed;
            input.JumpPressed -= OnLetGoPressed;
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
            if (_phase != Phase.None) End(push: false);
        }

        private void OnClimbRequested(ClimbPoint rope)
        {
            if (_phase != Phase.None || rope == null || rope.Top == null || motor.IsExternallyControlled) return;
            _rope = rope;
            _facing = rope.Facing;
            _facingYaw = Quaternion.LookRotation(_facing).eulerAngles.y;
            _pulls = 0f;
            _timer = 0f;

            motor.SetExternalControl(true);
            interactor.enabled = false;
            _armsInUse = arms != null && arms.SupportsRituals;
            weapons.SetHolstered(true, keepArms: _armsInUse);
            if (_armsInUse) arms.SetRitual(ArmsRitual.Climb);

            _grabFrom = transform.position;
            _grabTo = HangPoint(Mathf.Clamp(transform.position.y, rope.RopeBase.y, MantleStartHeight));
            look.GuideTowards(_grabTo + Vector3.up * 1.6f + _facing * standOff, 12f);
            _phase = Phase.Grabbing;
            Play(grabCue);
            if (focusHud != null) focusHud.Raise(new FocusHudState("Urgan", "Tırmanırken ateş edemezsin", "[W] Çek    [Shift] Hızlı    [S] Kay    [E] Bırak"));
        }

        private void OnStateChanged(GameStateChange change)
        {
            if (_phase == Phase.None || change.Paused) return;
            if (change.Current != GameState.Prep && change.Current != GameState.Night) End(push: false);
        }

        private void OnLetGoPressed()
        {
            if (_phase == Phase.Climbing) End(push: true);
        }

        private float MantleStartHeight => _rope.Top.position.y - mantleReach;

        private Vector3 HangPoint(float y)
        {
            Vector3 p = _rope.RopeBase - _facing * standOff;
            p.y = y;
            return p;
        }

        private void Update()
        {
            switch (_phase)
            {
                case Phase.Grabbing: UpdateGrab(); break;
                case Phase.Climbing: UpdateClimb(); break;
                case Phase.Mantling: UpdateMantle(); break;
            }
        }

        private void UpdateGrab()
        {
            _timer += Time.deltaTime / grabDuration;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, _timer));
            motor.Warp(Vector3.Lerp(_grabFrom, _grabTo, k));
            if (_timer < 1f) return;
            look.StopGuide();
            look.ClampYaw(_facingYaw, yawHalfRange);
            _phase = Phase.Climbing;
        }

        private void UpdateClimb()
        {
            float dt = Time.deltaTime;
            float move = input.Move.y;
            float strength = cameraMotion != null ? cameraMotion.Strength : 1f;
            bool sliding = move < -0.3f;
            bool hurry = input.SprintHeld;

            if (move > 0.3f)
            {
                float before = _pulls;
                _pulls += pullsPerSecond * (hurry ? sprintPullMultiplier : 1f) * dt;
                float gain = (HaulCurve(_pulls) - HaulCurve(before)) * pullLength;
                if (Mathf.FloorToInt(_pulls - reachFraction) != Mathf.FloorToInt(before - reachFraction)) Play(pullCue); // the haul starts
                CollisionFlags flags = motor.MoveExternally(Vector3.up * gain);
                if ((flags & CollisionFlags.Above) != 0) _pulls = before; // something overhead: hold on
            }
            else if (sliding)
            {
                CollisionFlags flags = motor.MoveExternally(Vector3.down * (slideSpeed * (hurry ? sprintSlideMultiplier : 1f) * dt));
                if ((flags & CollisionFlags.Below) != 0 || transform.position.y <= _rope.RopeBase.y + 0.01f)
                {
                    End(push: false); // feet on the ground
                    return;
                }
            }

            // Keep the body on the rope line however the collisions pushed it.
            Vector3 hang = HangPoint(transform.position.y);
            Vector3 drift = hang - transform.position;
            drift.y = 0f;
            if (drift.sqrMagnitude > 0.0001f) motor.MoveExternally(drift);

            if (slideSource != null)
            {
                slideSource.volume = Mathf.MoveTowards(slideSource.volume, sliding ? slideVolume : 0f, dt * 6f);
                if (sliding && !slideSource.isPlaying) slideSource.Play();
                else if (!sliding && slideSource.isPlaying && slideSource.volume <= 0.001f) slideSource.Stop();
            }

            // Hands follow the pulls exactly: one Animator cycle = a pull with each hand.
            if (_armsInUse) arms.SetClimbPhase(_pulls * 0.5f);

            // Camera: lean into the hauling hand, nod on each haul, shiver while sliding.
            float frac = Mathf.Repeat(_pulls, 1f);
            float haul = frac > reachFraction ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(reachFraction, 1f, frac)) : 0f;
            float side = Mathf.FloorToInt(_pulls) % 2 == 0 ? 1f : -1f; // left hand first
            float hurryShake = hurry && move > 0.3f ? 1.5f : 1f; // a frantic climb rocks the view more
            Vector3 offset = new Vector3(haul * pullNod, 0f, haul * pullRoll * side) * (strength * hurryShake);
            if (sliding) offset += Random.insideUnitSphere * (slideShake * strength);
            look.SetViewOffset(offset);

            if (transform.position.y >= MantleStartHeight) BeginMantle();
        }

        /// <summary>Height progress (in pulls) for a pull count: flat while reaching, then a strong haul that eases out.</summary>
        private float HaulCurve(float pulls)
        {
            float whole = Mathf.Floor(pulls);
            float f = pulls - whole;
            float t = f <= reachFraction ? 0f : (f - reachFraction) / (1f - reachFraction);
            float eased = 1f - (1f - t) * (1f - t); // fast start, slow finish
            return whole + eased;
        }

        private void BeginMantle()
        {
            _phase = Phase.Mantling;
            _timer = 0f;
            _mantleFrom = transform.position;
            _mantleMid = HangPoint(_rope.Top.position.y + mantleClearance);
            _hurriedMantle = input.SprintHeld;
            if (_armsInUse) arms.PlayMantle();
            Play(mantleCue);
            if (slideSource != null) slideSource.Stop();
            look.SetViewOffset(Vector3.zero);
        }

        private void UpdateMantle()
        {
            _timer += Time.deltaTime * (_hurriedMantle ? sprintMantleMultiplier : 1f) / mantleDuration;
            float t = Mathf.Min(1f, _timer);
            // Up first (hands pushing on the stone), then over and down onto the wall walk.
            Vector3 p = t < 0.55f
                ? Vector3.Lerp(_mantleFrom, _mantleMid, Mathf.SmoothStep(0f, 1f, t / 0.55f))
                : Vector3.Lerp(_mantleMid, _rope.Top.position, Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.45f));
            motor.Warp(p);
            float strength = cameraMotion != null ? cameraMotion.Strength : 1f;
            look.SetViewOffset(new Vector3(Mathf.Sin(Mathf.PI * t) * 8f * strength, 0f, 0f)); // head dips as the body rolls over
            if (t >= 1f) End(push: false);
        }

        private void End(bool push)
        {
            _phase = Phase.None;
            look.StopGuide();
            look.ReleaseYaw();
            look.SetViewOffset(Vector3.zero);
            if (slideSource != null) slideSource.Stop();
            motor.SetExternalControl(false);
            if (push) motor.AddImpulse(-_facing * releasePush.x + Vector3.up * releasePush.y);
            if (_armsInUse) arms.SetRitual(ArmsRitual.None);
            weapons.SetHolstered(false);
            if (input.AttackHeld) weapons.ConsumeAttackPress();
            interactor.enabled = true;
            if (focusHud != null) focusHud.Raise(FocusHudState.Hidden);
            _rope = null;
        }

        private void Play(SoundCue cue)
        {
            if (soundChannel != null) soundChannel.Play(cue, transform.position + Vector3.up * 1.5f);
        }
    }
}

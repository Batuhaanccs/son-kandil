using System;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// First-person movement on a CharacterController: acceleration curves, sprint, crouch,
    /// jump with coyote time, jump buffering and variable height, slope sticking and steep-slope
    /// sliding. Movement only; looking and camera effects live in their own components.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerMovementSettings settings;
        [Tooltip("Pitch pivot that carries the camera; moved down when crouching.")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private LayerMask groundMask = ~0;
        [Tooltip("Recover at the spawn point if a collision fault drops the player below the level.")]
        [SerializeField] private float recoveryHeight = -8f;
        private Vector3 _spawn;

        /// <summary>Raised on touchdown with the downward speed at impact (m/s, positive).</summary>
        public event Action<float> Landed;
        public event Action Jumped;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public Vector3 Velocity => _horizontalVelocity + Vector3.up * _verticalVelocity;
        /// <summary>Horizontal speed relative to sprint speed, 0..1. Used for head bob and weapon sway.</summary>
        public float SpeedRatio => settings.sprintSpeed > 0f ? Mathf.Clamp01(_horizontalVelocity.magnitude / settings.sprintSpeed) : 0f;

        private CharacterController _controller;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpPressedTime = float.NegativeInfinity;
        private float _currentHeight;
        private Vector3 _groundNormal = Vector3.up;
        private bool _onSteepSlope;
        private readonly Collider[] _overlapBuffer = new Collider[4];
        private Vector3 _forcedVelocity;
        private float _forcedDistanceLeft;
        private float _forcedUntil;
        private bool _forcedActive;

        /// <summary>True while a forced move (dash) overrides the player's steering.</summary>
        public bool IsForcedMoving => _forcedDistanceLeft > 0.001f && Time.time < _forcedUntil;

        /// <summary>
        /// True while something else moves the body (climbing a rope, working at the kandil): no walking,
        /// jumping, gravity or dashing; the owner moves it with <see cref="MoveExternally"/> / <see cref="Warp"/>.
        /// </summary>
        public bool IsExternallyControlled { get; private set; }

        public void SetExternalControl(bool external)
        {
            if (IsExternallyControlled == external) return;
            IsExternallyControlled = external;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _forcedDistanceLeft = 0f;
            _forcedActive = false;
            _lastJumpPressedTime = float.NegativeInfinity;
            IsSprinting = false;
            if (external) IsGrounded = false;
        }

        /// <summary>Moves with collisions while externally controlled. Returns the collision flags.</summary>
        public CollisionFlags MoveExternally(Vector3 delta) => _controller.Move(delta);

        /// <summary>Places the body exactly (no collision); used for short scripted paths like pulling over a parapet.</summary>
        public void Warp(Vector3 position)
        {
            _controller.enabled = false;
            transform.position = position;
            _controller.enabled = true;
        }

        /// <summary>The body's capsule, for clearance checks by whoever moves it externally.</summary>
        public float Radius => _controller.radius;
        public float Height => _controller.height;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _spawn = transform.position;
            _currentHeight = settings.standingHeight;
            ApplyHeight(_currentHeight);
        }

        private void OnEnable()
        {
            input.JumpPressed += OnJumpPressed;
            input.JumpReleased += OnJumpReleased;
        }

        private void OnDisable()
        {
            input.JumpPressed -= OnJumpPressed;
            input.JumpReleased -= OnJumpReleased;
        }

        private void OnJumpPressed() => _lastJumpPressedTime = Time.time;

        private void OnJumpReleased()
        {
            // Variable jump height: letting go early cuts the rise short.
            if (_verticalVelocity > 0f) _verticalVelocity *= settings.jumpCutMultiplier;
        }

        private void Update()
        {
            if (transform.position.y < recoveryHeight)
            {
                _controller.enabled = false;
                transform.position = _spawn;
                _controller.enabled = true;
                _horizontalVelocity = Vector3.zero;
                _verticalVelocity = 0f;
                _forcedDistanceLeft = 0f;
                _forcedActive = false;
            }
            if (IsExternallyControlled) return;
            float dt = Time.deltaTime;
            bool wasGrounded = IsGrounded;

            UpdateGroundState();
            UpdateCrouch(dt);
            UpdateHorizontal(dt);
            TryJump();
            UpdateVertical(dt);

            float verticalBeforeMove = _verticalVelocity;
            CollisionFlags flags = _controller.Move(BuildMotion() * dt);

            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;

            // Re-check after moving so landing is detected on the same frame it happens.
            UpdateGroundState();
            if (!wasGrounded && IsGrounded && verticalBeforeMove < -1f) Landed?.Invoke(-verticalBeforeMove);
        }

        private void UpdateGroundState()
        {
            float radius = _controller.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (_controller.radius + 0.05f);
            bool hit = Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit info,
                0.1f + _controller.skinWidth, groundMask, QueryTriggerInteraction.Ignore);

            _groundNormal = hit ? info.normal : Vector3.up;
            _onSteepSlope = hit && Vector3.Angle(Vector3.up, _groundNormal) > _controller.slopeLimit;
            IsGrounded = (_controller.isGrounded || hit) && _verticalVelocity <= 0.01f;
            if (IsGrounded && !_onSteepSlope) _lastGroundedTime = Time.time;
        }

        private void UpdateCrouch(float dt)
        {
            bool wantsCrouch = input.CrouchHeld;
            // Can't stand up under a low ceiling.
            if (!wantsCrouch && IsCrouching && !HasHeadroom(settings.standingHeight)) wantsCrouch = true;
            IsCrouching = wantsCrouch;

            float target = IsCrouching ? settings.crouchHeight : settings.standingHeight;
            if (!Mathf.Approximately(_currentHeight, target))
            {
                _currentHeight = Mathf.MoveTowards(_currentHeight, target,
                    settings.crouchTransitionSpeed * (settings.standingHeight - settings.crouchHeight) * dt);
                ApplyHeight(_currentHeight);
            }
        }

        private bool HasHeadroom(float height)
        {
            float r = _controller.radius * 0.95f;
            Vector3 bottom = transform.position + Vector3.up * (_currentHeight - r);
            Vector3 top = transform.position + Vector3.up * (height - r);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, r, _overlapBuffer, groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (_overlapBuffer[i] != _controller) return false;
            return true;
        }

        private void ApplyHeight(float height)
        {
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);
            if (cameraRoot != null)
                cameraRoot.localPosition = new Vector3(0f, height - settings.eyeOffsetFromTop, 0f);
        }

        private void UpdateHorizontal(float dt)
        {
            if (IsForcedMoving)
            {
                // Distance based, so the dash covers the same ground at any frame rate.
                float step = Mathf.Min(_forcedVelocity.magnitude * dt, _forcedDistanceLeft);
                _forcedDistanceLeft -= step;
                _horizontalVelocity = dt > 0f ? _forcedVelocity.normalized * (step / dt) : Vector3.zero;
                IsSprinting = false;
                return;
            }
            if (_forcedActive)
            {
                // Forced move over: drop to walking speed so a dash stops where it should instead of sliding on.
                _forcedActive = false;
                _horizontalVelocity = Vector3.ClampMagnitude(_horizontalVelocity, settings.walkSpeed);
            }

            Vector2 move = Vector2.ClampMagnitude(input.Move, 1f);
            bool wantsSprint = input.SprintHeld && move.y > 0.1f && !IsCrouching;
            IsSprinting = IsGrounded ? wantsSprint : (IsSprinting && wantsSprint);

            float targetSpeed = IsCrouching ? settings.crouchSpeed : IsSprinting ? settings.sprintSpeed : settings.walkSpeed;
            Vector3 wish = transform.TransformDirection(new Vector3(move.x, 0f, move.y)) * targetSpeed;

            float accel;
            if (!IsGrounded)
                accel = settings.airAcceleration;
            else if (move.sqrMagnitude > 0.0001f)
                accel = settings.groundAcceleration *
                        settings.accelerationCurve.Evaluate(targetSpeed > 0f ? _horizontalVelocity.magnitude / targetSpeed : 1f);
            else
                accel = settings.groundDeceleration;

            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, wish, accel * dt);
        }

        private void TryJump()
        {
            bool buffered = Time.time - _lastJumpPressedTime <= settings.jumpBufferTime;
            bool coyote = Time.time - _lastGroundedTime <= settings.coyoteTime;
            if (!buffered || !coyote || IsCrouching) return;

            _verticalVelocity = Mathf.Sqrt(2f * settings.jumpHeight * -settings.gravity);
            _lastJumpPressedTime = float.NegativeInfinity;
            _lastGroundedTime = float.NegativeInfinity; // no double jump from the same coyote window
            IsGrounded = false;
            Jumped?.Invoke();
        }

        private void UpdateVertical(float dt)
        {
            if (IsGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = -settings.groundStickSpeed;
                return;
            }

            float g = settings.gravity * (_verticalVelocity < 0f ? settings.fallGravityMultiplier : 1f);
            _verticalVelocity = Mathf.Max(_verticalVelocity + g * dt, -settings.terminalFallSpeed);
        }

        private Vector3 BuildMotion()
        {
            Vector3 horizontal = _horizontalVelocity;

            if (IsGrounded && _onSteepSlope)
            {
                // Too steep to stand on: slide down it.
                horizontal += Vector3.ProjectOnPlane(Vector3.down, _groundNormal).normalized * settings.steepSlopeSlideSpeed;
            }
            else if (IsGrounded && horizontal.sqrMagnitude > 0.0001f)
            {
                // Follow the slope surface at the same speed instead of bouncing down it.
                float speed = horizontal.magnitude;
                horizontal = Vector3.ProjectOnPlane(horizontal, _groundNormal).normalized * speed;
            }

            return horizontal + Vector3.up * _verticalVelocity;
        }

        /// <summary>
        /// Moves horizontally at exactly this velocity for the given time, ignoring input (dash).
        /// Collisions still apply; afterwards the speed drops to walking and normal control resumes.
        /// </summary>
        public void ForceMove(Vector3 velocity, float seconds)
        {
            if (IsExternallyControlled) return;
            _forcedVelocity = new Vector3(velocity.x, 0f, velocity.z);
            _forcedDistanceLeft = _forcedVelocity.magnitude * seconds;
            _forcedUntil = Time.time + seconds * 2f + 0.1f; // safety cap if something stalls it
            _forcedActive = true;
        }

        /// <summary>Instant velocity change from outside (explosion knockback, jump pads).</summary>
        public void AddImpulse(Vector3 velocityChange)
        {
            _horizontalVelocity += new Vector3(velocityChange.x, 0f, velocityChange.z);
            _verticalVelocity += velocityChange.y;
            if (velocityChange.y > 0f) IsGrounded = false;
        }
    }
}

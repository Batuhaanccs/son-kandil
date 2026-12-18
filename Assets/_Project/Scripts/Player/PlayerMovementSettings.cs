using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>All movement tuning for the first-person controller, editable without code changes.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Player/Movement Settings", fileName = "PlayerMovementSettings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [Header("Speeds (m/s)")]
        [Min(0)] public float walkSpeed = 4.5f;
        [Min(0)] public float sprintSpeed = 7f;
        [Min(0)] public float crouchSpeed = 2.2f;

        [Header("Acceleration (m/s²)")]
        [Min(0)] public float groundAcceleration = 55f;
        [Min(0)] public float groundDeceleration = 70f;
        [Min(0)] public float airAcceleration = 14f;
        [Tooltip("Multiplier on acceleration by current speed / target speed (0..1). " +
                 "A curve that starts high and falls off gives a snappy start that eases into top speed.")]
        public AnimationCurve accelerationCurve = new AnimationCurve(
            new Keyframe(0f, 1.4f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0.6f));

        [Header("Jump & gravity")]
        [Min(0)] public float jumpHeight = 1.15f;
        [Tooltip("Negative value, m/s².")]
        public float gravity = -24f;
        [Tooltip("Gravity multiplier while falling: heavier falls feel less floaty.")]
        [Min(1)] public float fallGravityMultiplier = 1.7f;
        [Tooltip("Upward velocity is multiplied by this when jump is released early (variable jump height).")]
        [Range(0, 1)] public float jumpCutMultiplier = 0.5f;
        [Tooltip("Seconds after walking off a ledge during which a jump still works.")]
        [Min(0)] public float coyoteTime = 0.12f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        [Min(0)] public float jumpBufferTime = 0.12f;
        [Min(0)] public float terminalFallSpeed = 40f;
        [Tooltip("Small downward velocity while grounded so the controller stays glued to slopes and steps.")]
        [Min(0)] public float groundStickSpeed = 2f;

        [Header("Slopes")]
        [Tooltip("Slide speed on slopes steeper than the CharacterController slope limit.")]
        [Min(0)] public float steepSlopeSlideSpeed = 7f;

        [Header("Crouch")]
        [Min(0.5f)] public float standingHeight = 1.8f;
        [Min(0.5f)] public float crouchHeight = 1.1f;
        [Min(0)] public float crouchTransitionSpeed = 10f;
        [Tooltip("Camera distance below the top of the capsule.")]
        [Min(0)] public float eyeOffsetFromTop = 0.12f;
    }
}

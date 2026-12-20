using SonKandil.Combat;
using SonKandil.Core;
using SonKandil.Core.Events;
using Unity.Cinemachine;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Camera feel: head bob driven by movement speed (Cinemachine Perlin noise), dynamic FOV
    /// for sprint, dash punch and scope magnification, a landing thud, and screen shake requested
    /// by other systems through <see cref="ScreenShakeEventChannel"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCameraEffects : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook playerLook;
        [SerializeField] private Health playerHealth;
        [SerializeField] private PlayerDash dash;
        [SerializeField] private CinemachineCamera fpsCamera;
        [SerializeField] private CinemachineBasicMultiChannelPerlin headBobNoise;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private CameraMotion motion;
        private float _strength = 1f;

        [Header("Head bob")]
        [SerializeField, Min(0)] private float idleAmplitude = 0.15f;
        [SerializeField, Min(0)] private float moveAmplitude = 1.1f;
        [SerializeField, Min(0)] private float idleFrequency = 0.4f;
        [SerializeField, Min(0)] private float moveFrequency = 2.2f;
        [SerializeField, Min(0)] private float bobSmoothing = 8f;

        [Header("Dynamic FOV")]
        [SerializeField, Min(0)] private float sprintFovBoost = 4.5f;
        [SerializeField, Min(0)] private float dashFovPunch = 9.5f;
        [SerializeField, Min(1f)] private float fovSmoothing = 10f;
        [SerializeField, Min(1f)] private float fovPunchDecay = 6.5f;

        [Header("Damage Tilt")]
        [SerializeField, Min(0f)] private float maxDamageRoll = 5.5f;
        [SerializeField, Min(0f)] private float maxDamagePitch = 2.4f;

        [Header("Landing")]
        [Tooltip("Fall speed (m/s) below which landing produces no thud.")]
        [SerializeField, Min(0)] private float minLandingSpeed = 4f;
        [SerializeField, Min(0)] private float landingShakePerMs = 0.04f;

        [Header("Screen shake")]
        [Tooltip("Beyond this distance a non-global shake is not felt.")]
        [SerializeField, Min(0.1f)] private float shakeFalloffDistance = 30f;
        [SerializeField, Min(0)] private float maxShake = 2.5f;

        private float _baseFov = -1f;
        private float _sprintFovOffset;
        private float _fovPunch;
        private float _scopePower = 1f;

        public float MotionStrength => _strength;
        public bool OwnsFov => fpsCamera != null;

        private void Awake()
        {
            if (playerLook == null) TryGetComponent(out playerLook);
            if (playerHealth == null) TryGetComponent(out playerHealth);
            if (dash == null) TryGetComponent(out dash);
            if (fpsCamera == null && headBobNoise != null) headBobNoise.TryGetComponent(out fpsCamera);
            if (fpsCamera != null) _baseFov = fpsCamera.Lens.FieldOfView;
        }

        private void OnEnable()
        {
            if (motion != null)
            {
                ApplyMotion(motion.Strength);
                motion.Changed += ApplyMotion;
            }
            if (motor != null) motor.Landed += OnLanded;
            if (dash != null) dash.Dashed += OnDashed;
            if (playerHealth != null) playerHealth.Damaged += OnPlayerDamaged;
            if (screenShakeChannel != null) screenShakeChannel.Raised += OnShakeRequested;
        }

        private void OnDisable()
        {
            if (motion != null) motion.Changed -= ApplyMotion;
            if (motor != null) motor.Landed -= OnLanded;
            if (dash != null) dash.Dashed -= OnDashed;
            if (playerHealth != null) playerHealth.Damaged -= OnPlayerDamaged;
            if (screenShakeChannel != null) screenShakeChannel.Raised -= OnShakeRequested;
            if (fpsCamera != null && _baseFov > 0f) fpsCamera.Lens.FieldOfView = _baseFov;
        }

        /// <summary>Called by <see cref="RifleScope"/> so zoom composes cleanly with sprint/dash FOV.</summary>
        public void SetScopePower(float power)
        {
            _scopePower = Mathf.Max(1f, power);
            ApplyFov();
        }

        /// <summary>Adds a short FOV kick (e.g. double-barrel shock blast or dash).</summary>
        public void AddFovPunch(float degrees)
        {
            if (_strength <= 0f) return;
            _fovPunch = Mathf.Clamp(_fovPunch + degrees * _strength, -8f, 16f);
        }

        private void ApplyMotion(float value)
        {
            _strength = value;
            if (value == 0f && headBobNoise != null) headBobNoise.AmplitudeGain = 0f;
        }

        private void OnDashed(Vector3 _) => AddFovPunch(dashFovPunch);

        private void OnPlayerDamaged(DamageInfo info)
        {
            if (playerLook == null || _strength <= 0f) return;
            float maxHp = playerHealth != null && playerHealth.Max > 0f ? playerHealth.Max : 100f;
            float ratio = Mathf.Clamp01(info.Amount / (maxHp * 0.35f));
            Vector3 threatPos = info.Source != null ? info.Source.transform.position : info.Point;
            Vector3 toThreat = threatPos - transform.position;
            toThreat.y = 0f;
            float side = toThreat.sqrMagnitude > 0.01f
                ? Vector3.Dot(transform.right, toThreat.normalized)
                : (Random.value > 0.5f ? 1f : -1f);
            if (Mathf.Abs(side) < 0.2f) side = side >= 0f ? 0.5f : -0.5f;
            float scale = Mathf.Lerp(0.5f, 1f, ratio) * _strength;
            playerLook.AddViewPunch(new Vector3(-maxDamagePitch * scale, 0f, side * maxDamageRoll * scale));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (headBobNoise != null && motor != null)
            {
                float t = motor.IsGrounded ? motor.SpeedRatio : 0f;
                float k = 1f - Mathf.Exp(-bobSmoothing * dt);
                headBobNoise.AmplitudeGain = Mathf.Lerp(headBobNoise.AmplitudeGain, Mathf.Lerp(idleAmplitude, moveAmplitude, t) * _strength, k);
                headBobNoise.FrequencyGain = Mathf.Lerp(headBobNoise.FrequencyGain, Mathf.Lerp(idleFrequency, moveFrequency, t), k);
            }

            if (fpsCamera != null && _baseFov > 0f)
            {
                bool sprinting = motor != null && motor.IsSprinting && motor.SpeedRatio > 0.55f && _scopePower <= 1.05f;
                float targetSprint = sprinting ? sprintFovBoost * _strength : 0f;
                _sprintFovOffset = Mathf.Lerp(_sprintFovOffset, targetSprint, 1f - Mathf.Exp(-fovSmoothing * dt));
                _fovPunch = Mathf.Lerp(_fovPunch, 0f, 1f - Mathf.Exp(-fovPunchDecay * dt));
                ApplyFov();
            }
        }

        private void ApplyFov()
        {
            if (fpsCamera == null || _baseFov <= 0f) return;
            float baseWithMotion = _baseFov + _sprintFovOffset + _fovPunch;
            if (_scopePower > 1.001f)
            {
                float halfAngle = baseWithMotion * Mathf.Deg2Rad * 0.5f;
                fpsCamera.Lens.FieldOfView = 2f * Mathf.Atan(Mathf.Tan(halfAngle) / _scopePower) * Mathf.Rad2Deg;
            }
            else
            {
                fpsCamera.Lens.FieldOfView = baseWithMotion;
            }
        }

        private void OnLanded(float fallSpeed)
        {
            if (fallSpeed < minLandingSpeed) return;
            Shake(Vector3.down * ((fallSpeed - minLandingSpeed) * landingShakePerMs + 0.1f));
        }

        private void OnShakeRequested(ScreenShakeRequest request)
        {
            float strength = request.Strength;
            if (!request.Global)
            {
                float distance = Vector3.Distance(transform.position, request.Origin);
                strength *= Mathf.Clamp01(1f - distance / shakeFalloffDistance);
            }
            if (strength <= 0.001f) return;
            Shake(Random.onUnitSphere * strength);
        }

        private void Shake(Vector3 velocity)
        {
            if (impulseSource == null || _strength <= 0f) return;
            impulseSource.GenerateImpulseWithVelocity(Vector3.ClampMagnitude(velocity, maxShake) * _strength);
        }
    }
}

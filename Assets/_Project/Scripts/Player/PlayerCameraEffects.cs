using SonKandil.Core.Events;
using Unity.Cinemachine;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Camera feel: head bob driven by movement speed (Cinemachine Perlin noise), a landing thud
    /// and screen shake requested by other systems through <see cref="ScreenShakeEventChannel"/>.
    /// Shake is attenuated here by distance so gameplay code only says "how strong, where".
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCameraEffects : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private CinemachineBasicMultiChannelPerlin headBobNoise;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;

        [Header("Head bob")]
        [SerializeField, Min(0)] private float idleAmplitude = 0.15f;
        [SerializeField, Min(0)] private float moveAmplitude = 1.1f;
        [SerializeField, Min(0)] private float idleFrequency = 0.4f;
        [SerializeField, Min(0)] private float moveFrequency = 2.2f;
        [SerializeField, Min(0)] private float bobSmoothing = 8f;

        [Header("Landing")]
        [Tooltip("Fall speed (m/s) below which landing produces no thud.")]
        [SerializeField, Min(0)] private float minLandingSpeed = 4f;
        [SerializeField, Min(0)] private float landingShakePerMs = 0.04f;

        [Header("Screen shake")]
        [Tooltip("Beyond this distance a non-global shake is not felt.")]
        [SerializeField, Min(0.1f)] private float shakeFalloffDistance = 30f;
        [SerializeField, Min(0)] private float maxShake = 2.5f;

        private void OnEnable()
        {
            motor.Landed += OnLanded;
            if (screenShakeChannel != null) screenShakeChannel.Raised += OnShakeRequested;
        }

        private void OnDisable()
        {
            motor.Landed -= OnLanded;
            if (screenShakeChannel != null) screenShakeChannel.Raised -= OnShakeRequested;
        }

        private void Update()
        {
            if (headBobNoise == null) return;

            float t = motor.IsGrounded ? motor.SpeedRatio : 0f;
            float k = 1f - Mathf.Exp(-bobSmoothing * Time.deltaTime);
            headBobNoise.AmplitudeGain = Mathf.Lerp(headBobNoise.AmplitudeGain, Mathf.Lerp(idleAmplitude, moveAmplitude, t), k);
            headBobNoise.FrequencyGain = Mathf.Lerp(headBobNoise.FrequencyGain, Mathf.Lerp(idleFrequency, moveFrequency, t), k);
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
            if (impulseSource == null) return;
            impulseSource.GenerateImpulseWithVelocity(Vector3.ClampMagnitude(velocity, maxShake));
        }
    }
}

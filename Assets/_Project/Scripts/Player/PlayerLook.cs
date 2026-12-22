using SonKandil.Core;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Mouse / stick look. Yaw turns the whole body, pitch turns the camera root. Weapon recoil
    /// is added as a separate offset that recovers on its own, so it never fights the player's aim.
    /// The Cinemachine camera follows <see cref="cameraRoot"/> with hard lock + rotate-with-target.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerLook : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private PlayerLookSettings settings;
        [SerializeField] private Transform cameraRoot;
        [Tooltip("The player's own factor on both sensitivities, set in the menus.")]
        [SerializeField] private PreferenceValue lookSpeed;

        private float _pitch;
        private Vector2 _recoil;   // x = pitch (up is negative), y = yaw
        private bool _yawClamped;
        private float _yawCenter, _yawHalfRange;
        private Vector3 _viewOffset; // extra pitch / yaw / roll in degrees (climbing sway)
        private Vector3 _viewPunch;  // decaying punch (damage tilt, blast jolt)
        private bool _guided;
        private Vector3 _guideTarget;
        private float _guideSharpness;

        public Transform CameraRoot => cameraRoot;
        internal float AimSensitivity { get; set; } = 1f;

        private void Update()
        {
            Vector2 look = input.Surveying ? Vector2.zero : input.Look * (AimSensitivity * (lookSpeed != null ? lookSpeed.Value : 1f));
            Vector2 delta = input.LookIsDelta
                ? look * settings.mouseSensitivity
                : look * (settings.gamepadSensitivity * Time.deltaTime);
            if (settings.invertY) delta.y = -delta.y;

            if (_guided)
            {
                // Ease the view onto a point (the kandil's wick); the player's own input still adds on top.
                Vector3 to = _guideTarget - cameraRoot.position;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.sqrMagnitude > 0.0001f)
                {
                    float k = 1f - Mathf.Exp(-_guideSharpness * Time.deltaTime);
                    float targetYaw = Quaternion.LookRotation(flat).eulerAngles.y;
                    float targetPitch = -Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg;
                    float yaw = Mathf.LerpAngle(transform.eulerAngles.y, targetYaw, k);
                    transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    _pitch = Mathf.Lerp(_pitch, targetPitch, k);
                }
            }

            transform.Rotate(0f, delta.x, 0f, Space.Self);
            if (_yawClamped)
            {
                float off = Mathf.Clamp(Mathf.DeltaAngle(_yawCenter, transform.eulerAngles.y), -_yawHalfRange, _yawHalfRange);
                transform.rotation = Quaternion.Euler(0f, _yawCenter + off, 0f);
            }
            _pitch = Mathf.Clamp(_pitch - delta.y, -settings.maxPitch, settings.maxPitch);

            // Exponential recovery is frame-rate independent.
            _recoil = Vector2.Lerp(_recoil, Vector2.zero, 1f - Mathf.Exp(-settings.recoilRecoverySpeed * Time.deltaTime));
            _viewPunch = Vector3.Lerp(_viewPunch, Vector3.zero, 1f - Mathf.Exp(-10f * Time.deltaTime));

            float pitch = Mathf.Clamp(_pitch + _recoil.x, -settings.maxPitch, settings.maxPitch);
            cameraRoot.localRotation = Quaternion.Euler(
                pitch + _viewOffset.x + _viewPunch.x,
                _recoil.y + _viewOffset.y + _viewPunch.y,
                _viewOffset.z + _viewPunch.z);
        }

        /// <summary>Keeps the body's yaw within ±<paramref name="halfRange"/> degrees of <paramref name="centerYaw"/>.</summary>
        public void ClampYaw(float centerYaw, float halfRange)
        {
            _yawClamped = true;
            _yawCenter = centerYaw;
            _yawHalfRange = Mathf.Max(0f, halfRange);
        }

        public void ReleaseYaw() => _yawClamped = false;

        /// <summary>Extra view rotation (pitch, yaw, roll in degrees) on top of the aim, e.g. sway while climbing.</summary>
        public void SetViewOffset(Vector3 degrees) => _viewOffset = degrees;

        /// <summary>Turns the view smoothly towards a world point until <see cref="StopGuide"/>.</summary>
        public void GuideTowards(Vector3 point, float sharpness)
        {
            _guided = true;
            _guideTarget = point;
            _guideSharpness = sharpness;
        }

        public void StopGuide() => _guided = false;

        /// <summary>Turns the body to face this yaw at once (when taking hold of something).</summary>
        public void SetYaw(float yaw) => transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        /// <summary>Kick the view. <paramref name="degrees"/>.x is upward kick, .y is sideways kick.</summary>
        public void AddRecoil(Vector2 degrees)
        {
            _recoil.x -= degrees.x;
            _recoil.y += degrees.y;
        }

        /// <summary>Adds a decaying rotational punch (pitch, yaw, roll in degrees), e.g. directional damage tilt.</summary>
        public void AddViewPunch(Vector3 degrees)
        {
            _viewPunch += degrees;
            _viewPunch.x = Mathf.Clamp(_viewPunch.x, -12f, 12f);
            _viewPunch.y = Mathf.Clamp(_viewPunch.y, -10f, 10f);
            _viewPunch.z = Mathf.Clamp(_viewPunch.z, -12f, 12f);
        }
    }
}

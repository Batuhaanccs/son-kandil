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

        private float _pitch;
        private Vector2 _recoil;   // x = pitch (up is negative), y = yaw

        public Transform CameraRoot => cameraRoot;
        internal float AimSensitivity { get; set; } = 1f;

        private void Update()
        {
            Vector2 look = input.Look * AimSensitivity;
            Vector2 delta = input.LookIsDelta
                ? look * settings.mouseSensitivity
                : look * (settings.gamepadSensitivity * Time.deltaTime);
            if (settings.invertY) delta.y = -delta.y;

            transform.Rotate(0f, delta.x, 0f, Space.Self);
            _pitch = Mathf.Clamp(_pitch - delta.y, -settings.maxPitch, settings.maxPitch);

            // Exponential recovery is frame-rate independent.
            _recoil = Vector2.Lerp(_recoil, Vector2.zero, 1f - Mathf.Exp(-settings.recoilRecoverySpeed * Time.deltaTime));

            float pitch = Mathf.Clamp(_pitch + _recoil.x, -settings.maxPitch, settings.maxPitch);
            cameraRoot.localRotation = Quaternion.Euler(pitch, _recoil.y, 0f);
        }

        /// <summary>Kick the view. <paramref name="degrees"/>.x is upward kick, .y is sideways kick.</summary>
        public void AddRecoil(Vector2 degrees)
        {
            _recoil.x -= degrees.x;
            _recoil.y += degrees.y;
        }
    }
}

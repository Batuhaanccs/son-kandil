using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Input;
using Unity.Cinemachine;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>Hold alternate fire to aim. The scope changes the projection of the FPS camera itself.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerWeaponController), typeof(PlayerLook))]
    [DefaultExecutionOrder(-50)] // Resolve sensitivity and spread before looking or firing.
    public sealed class RifleScope : MonoBehaviour
    {
        [SerializeField] private WeaponData rifle;
        [SerializeField] private InputReader input;
        [SerializeField] private CinemachineCamera fpsCamera;
        [SerializeField] private Camera viewmodelCamera;
        [Tooltip("The HUD receives the optical power when the lens takes over, 1 when it closes.")]
        [SerializeField] private FloatEventChannel scopePower;

        [Header("Optics")]
        [SerializeField, Range(1.1f, 8f)] private float magnification = 3f;
        [SerializeField, Min(0.01f)] private float aimSeconds = 0.18f;
        [Tooltip("1 preserves the speed of targets crossing the screen under the reticle.")]
        [SerializeField, Range(0.2f, 2f)] private float sensitivity = 1f;
        [SerializeField, Range(0f, 1f)] private float spreadMultiplier = 0.35f;

        private PlayerWeaponController _weapons;
        private PlayerLook _look;
        private PlayerCameraEffects _cameraEffects;
        private float _normalFov;
        private float _blend;
        private bool _throughLens;
        private bool _restoreArms;

        private void Awake()
        {
            _weapons = GetComponent<PlayerWeaponController>();
            _look = GetComponent<PlayerLook>();
            TryGetComponent(out _cameraEffects);
        }

        private bool CanAim => Time.timeScale > 0f && rifle != null && input != null && fpsCamera != null
            && _weapons.CanAim && _weapons.CurrentWeapon == rifle;

        private void Update()
        {
            if (!CanAim)
            {
                Release();
                return;
            }

            float goal = input.AltFireHeld ? 1f : 0f;
            if (_blend == goal) return;
            if (_blend == 0f) _normalFov = fpsCamera.Lens.FieldOfView;

            _blend = Mathf.MoveTowards(_blend, goal, Time.deltaTime / aimSeconds);
            float t = Mathf.SmoothStep(0f, 1f, _blend);
            float power = Mathf.Lerp(1f, magnification, t);
            if (_cameraEffects != null && _cameraEffects.OwnsFov)
            {
                _cameraEffects.SetScopePower(power);
            }
            else
            {
                // Magnification is a ratio of focal lengths, not a ratio of angles.
                float halfAngle = _normalFov * Mathf.Deg2Rad * 0.5f;
                fpsCamera.Lens.FieldOfView = t > 0f
                    ? 2f * Mathf.Atan(Mathf.Tan(halfAngle) / power) * Mathf.Rad2Deg
                    : _normalFov;
            }
            _look.AimSensitivity = Mathf.Lerp(1f, sensitivity, t) / power;
            _weapons.AimSpread = Mathf.Lerp(1f, spreadMultiplier, t);
            SetLensVisible(t >= 0.5f);
        }

        // Auto-reload and holstering can start later in this same frame.
        private void LateUpdate()
        {
            if (_blend > 0f && !CanAim) Release();
        }

        private void OnDisable() => Release();

        private void Release()
        {
            if (_blend <= 0f) return;
            _blend = 0f;
            if (_cameraEffects != null && _cameraEffects.OwnsFov) _cameraEffects.SetScopePower(1f);
            else if (fpsCamera != null) fpsCamera.Lens.FieldOfView = _normalFov;
            if (_look != null) _look.AimSensitivity = 1f;
            if (_weapons != null) _weapons.AimSpread = 1f;
            SetLensVisible(false);
        }

        private void SetLensVisible(bool visible)
        {
            if (_throughLens == visible) return;
            _throughLens = visible;
            // Hide only the overlay camera. Animators, muzzle and reload triggers keep running.
            if (viewmodelCamera != null)
            {
                if (visible) _restoreArms = viewmodelCamera.enabled;
                viewmodelCamera.enabled = !visible && _restoreArms;
            }
            if (scopePower != null) scopePower.Raise(visible ? magnification : 1f);
        }
    }
}

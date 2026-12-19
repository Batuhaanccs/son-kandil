using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// The first-person weapon model, animated procedurally: look sway, walk bob, fire kick,
    /// reload dip and equip raise are layered offsets, so no hand-made animation clips are
    /// needed and every amount is tunable here. Rendered by an overlay camera on the
    /// Viewmodel layer so the weapon never clips into walls.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponViewmodel : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private InputReader input;
        [SerializeField] private string viewmodelLayer = "Viewmodel";
        [Tooltip("Rigged first-person arms. Weapons they hold are animated by their Animator; others fall back to a floating model.")]
        [SerializeField] private ViewmodelArms arms;

        [Header("Look sway")]
        [SerializeField, Min(0)] private float swayPerMousePixel = 0.0012f;
        [SerializeField, Min(0)] private float swayPerStick = 0.03f;
        [SerializeField, Min(0)] private float maxSway = 0.05f;
        [SerializeField, Min(0)] private float swayRotation = 40f;
        [SerializeField, Min(0)] private float swaySmoothing = 10f;

        [Header("Walk bob")]
        [SerializeField] private Vector2 bobAmplitude = new Vector2(0.018f, 0.012f);
        [SerializeField, Min(0)] private float bobFrequency = 11f;

        [Header("Fire kick")]
        [SerializeField, Min(0)] private float kickReturnSpeed = 14f;
        [Tooltip("Degrees of upward tilt per metre of kick.")]
        [SerializeField, Min(0)] private float kickTiltPerMetre = 120f;

        [Header("Reload / equip")]
        [SerializeField, Min(0)] private float reloadDip = 0.2f;
        [SerializeField, Min(0)] private float reloadTilt = 35f;
        [SerializeField, Min(0)] private float equipDrop = 0.35f;
        [Tooltip("0..1 progress → 0..1 pose weight; default is a smooth bump.")]
        [SerializeField] private AnimationCurve reloadCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f));

        private readonly Dictionary<WeaponData, ViewmodelModel> _models = new();
        private ViewmodelModel _active;
        private bool _usingArms;
        private bool _hidden;
        private Vector3 _sway;
        private float _bobPhase;
        private float _bobWeight;
        private float _kick;
        private float _reloadStart, _reloadDuration;
        private float _equipStart, _equipDuration;
        private int _layer;

        public ViewmodelModel Active => _active;
        public Vector3 MuzzlePosition => _active != null ? _active.Muzzle.position : transform.position;

        private void Awake()
        {
            _layer = LayerMask.NameToLayer(viewmodelLayer);
        }

        public ViewmodelModel Equip(WeaponData data, float duration)
        {
            if (_active != null && !_usingArms) _active.gameObject.SetActive(false);
            _active = null;
            CancelReload();

            if (arms != null && arms.TryEquip(data, out ViewmodelModel held))
            {
                _usingArms = true;
                _active = held;
                arms.gameObject.SetActive(!_hidden);
                _equipStart = Time.time;
                _equipDuration = Mathf.Max(0.01f, duration);
                return _active;
            }
            _usingArms = false;
            if (arms != null) arms.gameObject.SetActive(false);

            if (data != null && data.viewmodelPrefab != null)
            {
                if (!_models.TryGetValue(data, out _active))
                {
                    GameObject go = Instantiate(data.viewmodelPrefab, transform);
                    if (_layer >= 0) SetLayerRecursively(go.transform, _layer);
                    _active = go.GetComponent<ViewmodelModel>();
                    if (_active == null) _active = go.AddComponent<ViewmodelModel>();
                    _models.Add(data, _active);
                }
                _active.gameObject.SetActive(true);
            }

            _equipStart = Time.time;
            _equipDuration = Mathf.Max(0.01f, duration);
            return _active;
        }

        /// <summary>Hides the held weapon model (hands busy) without forgetting which one it is.</summary>
        public void SetHidden(bool hidden)
        {
            _hidden = hidden;
            if (_usingArms) arms.gameObject.SetActive(!hidden);
            else if (_active != null) _active.gameObject.SetActive(!hidden);
        }

        public void Kick(float metres)
        {
            if (_usingArms) arms.Fire(); // the fire clip has its own recoil
            else _kick += metres;
        }

        public void PlayReload(float duration)
        {
            if (_usingArms) { arms.Reload(duration); return; }
            _reloadStart = Time.time;
            _reloadDuration = Mathf.Max(0.01f, duration);
        }

        public void CancelReload()
        {
            _reloadDuration = 0f;
            if (_usingArms && arms.isActiveAndEnabled) arms.CancelReload();
        }

        public void PlayMuzzleFlash()
        {
            if (_active != null && _active.MuzzleFlash != null) _active.MuzzleFlash.Play();
        }

        private void LateUpdate()
        {
            if (_active == null) return;
            float dt = Time.deltaTime;

            // Look sway: the weapon lags behind the view direction.
            Vector2 look = input.Look * (input.LookIsDelta ? swayPerMousePixel : swayPerStick);
            Vector3 targetSway = Vector3.ClampMagnitude(new Vector3(-look.x, -look.y, 0f), maxSway);
            _sway = Vector3.Lerp(_sway, targetSway, 1f - Mathf.Exp(-swaySmoothing * dt));

            if (_usingArms)
            {
                // The arms' Animator does bob, recoil, reload and draw; only mouse-look sway is added here.
                Quaternion swayRot = Quaternion.Euler(0f, _sway.x * swayRotation, _sway.x * swayRotation * 0.5f);
                arms.transform.SetLocalPositionAndRotation(arms.BasePosition + _sway, swayRot * arms.BaseRotation);
                return;
            }

            // Walk bob: figure-eight, scaled by speed, faded out in the air.
            float speed = motor.IsGrounded ? motor.SpeedRatio : 0f;
            _bobWeight = Mathf.Lerp(_bobWeight, speed, 1f - Mathf.Exp(-8f * dt));
            _bobPhase += dt * bobFrequency * Mathf.Max(0.2f, speed);
            Vector3 bob = new Vector3(Mathf.Sin(_bobPhase) * bobAmplitude.x, Mathf.Sin(_bobPhase * 2f) * bobAmplitude.y, 0f) * _bobWeight;

            // Fire kick recovers exponentially.
            _kick = Mathf.Lerp(_kick, 0f, 1f - Mathf.Exp(-kickReturnSpeed * dt));

            float reload = 0f;
            if (_reloadDuration > 0f)
            {
                float t = (Time.time - _reloadStart) / _reloadDuration;
                if (t >= 1f) _reloadDuration = 0f;
                else reload = reloadCurve.Evaluate(t);
            }

            float equip = Mathf.Clamp01((Time.time - _equipStart) / _equipDuration);
            float equipOffset = (1f - equip * equip * (3f - 2f * equip)) * equipDrop; // smoothstep up

            Vector3 position = _active.HoldOffset + _sway + bob
                               + new Vector3(0f, -reload * reloadDip - equipOffset, -_kick);
            Quaternion rotation = Quaternion.Euler(
                -_kick * kickTiltPerMetre + reload * reloadTilt + equipOffset * 60f,
                _sway.x * swayRotation,
                _sway.x * swayRotation * 0.5f + reload * 15f);

            _active.transform.SetLocalPositionAndRotation(position, rotation);
        }

        private static void SetLayerRecursively(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursively(t.GetChild(i), layer);
        }
    }
}

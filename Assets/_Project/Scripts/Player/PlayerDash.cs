using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Escape move (F): a short dash in the movement direction (forward if standing still). Enemies
    /// in the way are thrown aside and staggered, and the player cannot be hurt during the dash,
    /// so it cuts a path out of a surrounding swarm. On a cooldown; distance, damage and cooldown
    /// are shop upgrades later.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor), typeof(Health), typeof(CharacterController))]
    public sealed class PlayerDash : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private FloatEventChannel cooldownChannel;
        [SerializeField] private SonKandil.Core.Audio.SoundEventChannel soundChannel;
        [SerializeField] private SonKandil.Core.Audio.SoundCue dashCue;
        [SerializeField] private LayerMask targets;
        [Tooltip("Dash on the sprint key instead of the shove key (the journey uses the shove key for the blade).")]
        [SerializeField] private bool useSprintKey;

        [Header("Dash")]
        [SerializeField, Min(0.5f)] private float distance = 4f;
        [SerializeField, Min(0.05f)] private float duration = 0.18f;
        [Tooltip("Extra invulnerable time after the dash ends.")]
        [SerializeField, Min(0)] private float graceSeconds = 0.15f;
        [SerializeField, Min(0.1f)] private float cooldown = 3f;

        [Header("Bodies in the way")]
        [Tooltip("Enemies within this distance of the dash path are thrown aside.")]
        [SerializeField, Min(0.3f)] private float radius = 1.3f;
        [SerializeField, Min(0)] private float knockbackSpeed = 9f;
        [SerializeField, Min(0)] private float stunSeconds = 0.8f;
        [SerializeField, Min(0)] private float damage = 8f;
        [SerializeField, Min(0)] private float shakeStrength = 0.4f;

        private static readonly Collider[] Hits = new Collider[64];
        private readonly HashSet<Object> _hitThisDash = new();
        private PlayerMotor _motor;
        private Health _health;
        private CharacterController _controller;
        private LayerMask _normalExclude;
        private Vector3 _direction;
        private float _dashEnd = float.NegativeInfinity;
        private float _readyAt;
        private bool _reportedReady = true;
        private bool _ownsInvulnerability; // false if something else (e.g. the test god mode) had already set it
        private bool _graceRunning;

        public event System.Action<Vector3> Dashed;

        public bool IsDashing => Time.time < _dashEnd;
        public float Cooldown => cooldown;
        public float CooldownRemaining => Mathf.Max(0f, _readyAt - Time.time);
        public float CooldownProgress => cooldown > 0f ? Mathf.Clamp01(1f - CooldownRemaining / cooldown) : 1f;

        /// <summary>Shop upgrade: shorter cooldown, never below the floor.</summary>
        public void ReduceCooldown(float seconds, float floor = 1f) => cooldown = Mathf.Max(floor, cooldown - seconds);

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _health = GetComponent<Health>();
            _controller = GetComponent<CharacterController>();
            _normalExclude = _controller.excludeLayers;
        }

        private void OnEnable()
        {
            if (useSprintKey) input.SprintPressed += OnDashPressed;
            else input.ShovePressed += OnDashPressed;
        }

        private void OnDisable()
        {
            input.ShovePressed -= OnDashPressed;
            input.SprintPressed -= OnDashPressed;
            if (_graceRunning && _ownsInvulnerability) _health.Invulnerable = false;
            _graceRunning = false;
            _controller.excludeLayers = _normalExclude;
        }

        private void OnDashPressed()
        {
            if (Time.time < _readyAt || _motor.IsExternallyControlled) return; // hands on the rope or the kandil
            if (!_graceRunning) _ownsInvulnerability = !_health.Invulnerable; // only clear it later if we set it
            _readyAt = Time.time + cooldown;
            _reportedReady = false;
            if (cooldownChannel != null) cooldownChannel.Raise(cooldown);
            if (soundChannel != null) soundChannel.Play(dashCue, transform.position);

            Vector2 move = input.Move;
            _direction = move.sqrMagnitude > 0.01f
                ? transform.TransformDirection(new Vector3(move.x, 0f, move.y)).normalized
                : transform.forward;
            _dashEnd = Time.time + duration;
            _motor.ForceMove(_direction * (distance / duration), duration);
            _health.Invulnerable = true;
            _graceRunning = true;
            _controller.excludeLayers = _normalExclude | targets; // pass through the bodies it throws aside
            _hitThisDash.Clear();

            if (screenShakeChannel != null)
                screenShakeChannel.Raise(new ScreenShakeRequest(transform.position, shakeStrength, global: true));
            Dashed?.Invoke(_direction);
        }

        private void Update()
        {
            if (IsDashing) ThrowAside();
            else if (_graceRunning && Time.time >= _dashEnd + graceSeconds)
            {
                _graceRunning = false;
                if (_ownsInvulnerability) _health.Invulnerable = false;
                _controller.excludeLayers = _normalExclude;
            }

            if (_reportedReady || Time.time < _readyAt) return;
            _reportedReady = true;
            if (cooldownChannel != null) cooldownChannel.Raise(0f);
        }

        /// <summary>Every body near the player this frame is pushed sideways, off the dash line, once per dash.</summary>
        private void ThrowAside()
        {
            Vector3 center = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(center, radius, Hits, targets, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IShovable body = Hits[i].GetComponentInParent<IShovable>();
                if (body == null || !_hitThisDash.Add((Component)body)) continue; // once per body, not per collider

                Vector3 offset = ((Component)body).transform.position - transform.position;
                Vector3 side = Vector3.Cross(Vector3.up, _direction);
                if (Vector3.Dot(offset, side) < 0f) side = -side;
                Vector3 away = (side + _direction * 0.3f).normalized;
                body.Shove(away, knockbackSpeed, stunSeconds);

                if (damage > 0f && Hits[i].GetComponentInParent<IDamageable>() is { CanTakeDamage: true } d)
                    d.TakeDamage(new DamageInfo(damage, DamageType.Melee, Hits[i].transform.position, away, gameObject));
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            Vector3 from = transform.position + Vector3.up;
            Gizmos.DrawWireSphere(from, radius);
            Gizmos.DrawLine(from, from + transform.forward * distance);
            Gizmos.DrawWireSphere(from + transform.forward * distance, radius);
        }
    }
}

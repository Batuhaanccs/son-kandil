using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Escape move (F): knocks back and staggers every shovable body around the player, with a little
    /// damage, on a cooldown. Lets the player break out when the swarm closes in.
    /// </summary>
    public sealed class PlayerShove : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private FloatEventChannel cooldownChannel;
        [SerializeField] private LayerMask targets;

        [Header("Tuning")]
        [SerializeField, Min(0.5f)] private float radius = 2.5f;
        [SerializeField, Min(0)] private float knockbackSpeed = 9f;
        [SerializeField, Min(0)] private float stunSeconds = 0.8f;
        [SerializeField, Min(0)] private float damage = 8f;
        [SerializeField, Min(0.1f)] private float cooldown = 3f;
        [SerializeField, Min(0)] private float shakeStrength = 0.6f;

        private static readonly Collider[] Hits = new Collider[64];
        private readonly HashSet<Object> _done = new();
        private float _readyAt;
        private bool _reportedReady = true;

        private void OnEnable() => input.ShovePressed += OnShove;
        private void OnDisable() => input.ShovePressed -= OnShove;

        private void Update()
        {
            if (_reportedReady || Time.time < _readyAt) return;
            _reportedReady = true;
            if (cooldownChannel != null) cooldownChannel.Raise(0f);
        }

        private void OnShove()
        {
            if (Time.time < _readyAt) return;
            _readyAt = Time.time + cooldown;
            _reportedReady = false;
            if (cooldownChannel != null) cooldownChannel.Raise(cooldown);

            Vector3 center = transform.position;
            int count = Physics.OverlapSphereNonAlloc(center + Vector3.up, radius, Hits, targets, QueryTriggerInteraction.Ignore);
            _done.Clear();
            for (int i = 0; i < count; i++)
            {
                IShovable body = Hits[i].GetComponentInParent<IShovable>();
                if (body == null || !_done.Add((Component)body)) continue; // once per body, not per collider
                Vector3 away = ((Component)body).transform.position - center;
                away.y = 0f;
                away = away.sqrMagnitude > 0.0001f ? away.normalized : transform.forward;
                body.Shove(away, knockbackSpeed, stunSeconds);
                if (damage > 0f && Hits[i].GetComponentInParent<IDamageable>() is { CanTakeDamage: true } d)
                    d.TakeDamage(new DamageInfo(damage, DamageType.Melee, Hits[i].transform.position, away, gameObject));
            }

            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(center, shakeStrength, global: true));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, radius);
        }
    }
}

using System;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Input;
using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The blade on a quick key: a wide slash that swats bolts back, and lunges to finish creatures that
    /// are reeling. A finished creature gives back health, so the way out of trouble is forward.
    /// </summary>
    public sealed class Yatagan : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private JourneyContext context;
        [SerializeField] private Health owner;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private Arsenal arsenal;
        [SerializeField] private JourneyArms arms;
        [SerializeField] private Transform aim;

        [SerializeField, Min(0)] private float damage = 30f;
        [SerializeField, Min(.5f)] private float reach = 2.6f;
        [SerializeField, Min(.5f)] private float lungeReach = 5.5f;
        [SerializeField, Range(0, 1)] private float minDot = .5f;
        [SerializeField, Min(.1f)] private float swingSeconds = .34f;
        [SerializeField, Min(0)] private float cooldown = .5f;
        [SerializeField, Min(0)] private float finishHeal = 12f;
        [SerializeField] private SoundCue swingCue, hitCue, finishCue, reflectCue;

        private static readonly Collider[] Hits = new Collider[64];
        private float _swingStart = -9f, _ready;
        private bool _landed, _swinging;
        private Fiend _prey;

        public event Action Finished;
        public event Action Swung;

        private void OnEnable() => input.ShovePressed += Swing;
        private void OnDisable() => input.ShovePressed -= Swing;

        private void Swing()
        {
            if (!owner.IsAlive || Time.time < _ready) return;
            _ready = Time.time + cooldown;
            _swingStart = Time.time;
            _landed = false;
            arsenal.BusyUntil = Time.time + swingSeconds;
            _swinging = true;
            arms.DrawBlade();
            context.Play(swingCue, aim.position);
            look.AddViewPunch(new Vector3(1.2f, -2.4f, 2.2f));

            _prey = FindPrey();
            if (_prey != null)
            {
                Vector3 to = _prey.transform.position - transform.position;
                to.y = 0f;
                float gap = to.magnitude - 1.3f;
                if (gap > .2f) motor.ForceMove(to.normalized * (gap / .11f), .11f);
            }
            Swung?.Invoke();
        }

        private void Update()
        {
            if (!_swinging) return;
            float t = (Time.time - _swingStart) / swingSeconds;
            if (t > 1f)
            {
                _swinging = false;
                arms.SheatheBlade();
                return;
            }
            if (t >= .3f && !_landed) { _landed = true; Land(); }
        }

        private Fiend FindPrey()
        {
            Fiend best = null;
            float bestDistance = lungeReach;
            foreach (Fiend f in context.Fiends)
            {
                if (!f.IsReeling) continue;
                Vector3 to = f.Muzzle - aim.position;
                float d = to.magnitude;
                if (d >= bestDistance || Vector3.Dot(aim.forward, to.normalized) < .7f) continue;
                if (Physics.Linecast(aim.position, f.Muzzle, 1 << 6, QueryTriggerInteraction.Ignore)) continue;
                best = f;
                bestDistance = d;
            }
            return best;
        }

        private void Land()
        {
            if (_prey != null && _prey.TryExecute(aim.forward))
            {
                owner.Heal(finishHeal * context.Boons.FinishHeal);
                context.Play(finishCue, aim.position);
                context.Shake(aim.position, .8f, true);
                Finished?.Invoke();
            }

            bool hit = false;
            int n = Physics.OverlapSphereNonAlloc(aim.position + aim.forward * (reach * .5f), reach * .75f, Hits,
                (1 << 8) | (1 << 10) | (1 << 11), QueryTriggerInteraction.Collide);
            int last = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3 to = Hits[i].bounds.center - aim.position;
                if (Vector3.Dot(aim.forward, to.normalized) < minDot) continue;
                if (Hits[i].TryGetComponent(out EnemyBolt bolt))
                {
                    if (bolt.Reflect(aim.forward)) context.Play(reflectCue, aim.position);
                    continue;
                }
                IDamageable d = Hits[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.CanTakeDamage || d.OwnerId == last) continue;
                last = d.OwnerId;
                d.TakeDamage(new DamageInfo(damage, DamageType.Melee, Hits[i].ClosestPoint(aim.position), aim.forward, gameObject));
                Vector3 push = aim.forward;
                push.y = 0f;
                Hits[i].GetComponentInParent<IShovable>()?.Shove(push.normalized, 7f, .3f);
                hit = true;
            }
            if (hit) context.Play(hitCue, aim.position);
        }
    }
}

using System;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Input;
using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// Weapons of the journey: no magazines, one pool per kind of ammunition, instant switching. Drives
    /// the same rigged 3D arms as the watch mode through <see cref="WeaponViewmodel"/>.
    /// </summary>
    public sealed class Arsenal : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private JourneyContext context;
        [SerializeField] private Health owner;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerCameraEffects cameraEffects;
        [SerializeField] private WeaponViewmodel viewmodel;
        [SerializeField] private Transform aim;
        [Tooltip("Below this share of its maximum a weapon asks fallen creatures for ammunition.")]
        [SerializeField, Range(0, 1)] private float lowShare = .22f;
        [Tooltip("Every owned weapon wakes at a hearth with at least this share.")]
        [SerializeField, Range(0, 1)] private float wakeShare = .3f;
        [Tooltip("All weapons, in slot order.")]
        [SerializeField] private ArmData[] arms = Array.Empty<ArmData>();
        [SerializeField, Min(0)] private int startingArms = 1;
        [SerializeField, Min(0)] private int startingAmmo = 50;
        [SerializeField, Min(0)] private float switchSeconds = .22f;
        [SerializeField] private TracerEffect lightning;

        [Header("Dry")]
        [Tooltip("With nothing left to fire he casts bullets for the first weapon from the embers of the kandil, up to this many.")]
        [SerializeField, Min(0)] private int castReserve = 14;
        [SerializeField, Min(.05f)] private float castSeconds = .4f;
        [SerializeField, Min(0)] private float castDelay = .8f;
        [SerializeField] private SoundCue castCue;

        private readonly Dictionary<PickupKind, int> _ammo = new();
        private readonly List<Vector3> _points = new();
        private readonly HashSet<Fiend> _chained = new();
        private bool[] _owned;
        private int _current = -1, _previous = -1;
        private float _nextShot, _nextCast;
        private bool _casting;

        public event Action Changed;
        public event Action<ArmData> Fired;
        public event Action<bool> HitConfirmed;
        /// <summary>Everything ran dry and he began to cast bullets.</summary>
        public event Action CastBegan;

        public ArmData Current => _current >= 0 ? arms[_current] : null;
        public int CurrentIndex => _current;
        public IReadOnlyList<ArmData> Arms => arms;
        public int CurrentAmmo => Current != null ? AmmoOf(Current.ammo) : 0;
        public bool Owns(int slot) => slot >= 0 && slot < arms.Length && _owned[slot];
        public int MaxAmmo(ArmData arm) => Mathf.CeilToInt(arm.maxAmmo * context.Boons.AmmoCapacity);
        public int AmmoOf(PickupKind kind) => _ammo.TryGetValue(kind, out int n) ? n : 0;
        /// <summary>Set while the blade is swinging so a shot cannot interrupt it.</summary>
        public float BusyUntil { get; set; }

        private void Awake()
        {
            _owned = new bool[arms.Length];
            for (int i = 0; i < Mathf.Min(startingArms, arms.Length); i++)
            {
                _owned[i] = true;
                _ammo[arms[i].ammo] = Mathf.CeilToInt(MaxAmmo(arms[i]) * wakeShare);
            }
            if (arms.Length > 0) _ammo[arms[0].ammo] = startingAmmo;
        }

        private void OnEnable()
        {
            input.WeaponSlotPressed += Select;
            input.WeaponCyclePressed += Cycle;
        }

        private void OnDisable()
        {
            input.WeaponSlotPressed -= Select;
            input.WeaponCyclePressed -= Cycle;
        }

        private void Start()
        {
            if (_current < 0) Select(0);
        }

        private void Update()
        {
            CastWhenDry();
            ArmData arm = Current;
            if (arm == null || !owner.IsAlive || !input.AttackHeld || Time.time < _nextShot || Time.time < BusyUntil) return;
            if (AmmoOf(arm.ammo) < arm.ammoPerShot)
            {
                SelectBest();
                return;
            }
            Fire(arm);
        }

        /// <summary>No fight can be left without a shot: the first weapon refills slowly once every other one is empty.</summary>
        private void CastWhenDry()
        {
            if (!owner.IsAlive || arms.Length == 0) return;
            if (!_casting)
            {
                for (int i = 0; i < arms.Length; i++) if (Owns(i) && AmmoOf(arms[i].ammo) >= arms[i].ammoPerShot) return;
                _casting = true;
                _nextCast = Time.time + castDelay;
                CastBegan?.Invoke();
                return;
            }
            for (int i = 1; i < arms.Length; i++)
                if (Owns(i) && AmmoOf(arms[i].ammo) >= arms[i].ammoPerShot) { _casting = false; return; }
            if (Time.time < _nextCast) return;
            _nextCast = Time.time + castSeconds;
            if (AmmoOf(arms[0].ammo) >= castReserve || !AddAmmo(arms[0].ammo, 1)) { _casting = false; return; }
            context.Play(castCue, aim.position, .5f);
            if (AmmoOf(Current.ammo) < Current.ammoPerShot) Select(0);
        }

        private void Fire(ArmData arm)
        {
            WeaponData w = arm.weapon;
            _nextShot = Time.time + w.FireInterval;
            _ammo[arm.ammo] = AmmoOf(arm.ammo) - arm.ammoPerShot;

            bool hit = arm.shot switch
            {
                ArmShot.Shell => Lob(arm),
                ArmShot.Chain => Chain(arm),
                _ => Scan(arm)
            };

            viewmodel.Kick(w.viewmodelKick);
            viewmodel.PlayMuzzleFlash();
            if (arm.worksTheAction) viewmodel.PlayReload(w.FireInterval * .92f);
            look.AddRecoil(new Vector2(w.recoil.x, UnityEngine.Random.Range(-w.recoil.y, w.recoil.y)));
            look.AddViewPunch(new Vector3(-arm.viewPunch, 0f, UnityEngine.Random.Range(-1f, 1f) * arm.viewPunch * .5f));
            cameraEffects.AddFovPunch(arm.fovPunch);
            if (arm.selfPush > 0f) motor.AddImpulse(-aim.forward * arm.selfPush);
            context.Play(arm.fireCue, aim.position);
            context.Play(arm.workCue, aim.position);
            context.Shake(aim.position, w.screenShake);
            context.MakeNoise(transform.position, w.noiseRadius, gameObject);
            if (hit) HitConfirmed?.Invoke(false);
            Fired?.Invoke(arm);
            Changed?.Invoke();
        }

        private bool Scan(ArmData arm)
        {
            WeaponData w = arm.weapon;
            bool any = false;
            Vector3 muzzle = viewmodel.MuzzlePosition;
            for (int i = 0; i < w.pellets; i++)
            {
                Vector2 s = UnityEngine.Random.insideUnitCircle * w.baseSpread;
                Vector3 dir = aim.rotation * Quaternion.Euler(s.y, s.x, 0f) * Vector3.forward;
                ShotResult r = HitscanResolver.Fire(aim.position, dir, w, gameObject, context.Boons.WeaponDamage, 0, _points);
                any |= r.HitDamageable;
                foreach (Vector3 p in _points) context.Effect(w.fleshImpactEffect, p, Quaternion.LookRotation(-dir));
                if (r.HitSurface) context.Effect(w.impactEffect, r.EndPoint, Quaternion.LookRotation(r.Normal));
                if (w.tracerEffect != null && (w.pellets == 1 || i % 3 == 0))
                    context.Effect(w.tracerEffect, muzzle, Quaternion.identity).GetComponent<TracerEffect>().Play(muzzle, r.EndPoint);
            }
            return any;
        }

        private bool Lob(ArmData arm)
        {
            // Start at the eye, so a bomb never begins inside a wall the barrel pokes through.
            ArmShell shell = context.Pool.Spawn(arm.shell, aim.position + aim.forward * .35f, aim.rotation);
            shell.Launch(context, aim.forward * arm.shellSpeed + Vector3.up * arm.shellLift + motor.Velocity * .35f, arm.weapon.damage * context.Boons.WeaponDamage);
            return false;
        }

        /// <summary>Lightning: takes the creature nearest the crosshair, then leaps from body to body.</summary>
        private bool Chain(ArmData arm)
        {
            WeaponData w = arm.weapon;
            Vector3 from = viewmodel.MuzzlePosition;
            _chained.Clear();
            Fiend next = Nearest(aim.position, w.range, .9f);
            if (next == null)
            {
                bool met = Physics.Raycast(aim.position, aim.forward, out RaycastHit first, w.range, (1 << 6) | (1 << 8), QueryTriggerInteraction.Ignore);
                Arc(from, met ? first.point : aim.position + aim.forward * w.range);
                IDamageable body = met ? first.collider.GetComponentInParent<IDamageable>() : null;
                if (body == null || !body.CanTakeDamage) return false;
                context.Effect(w.fleshImpactEffect, first.point, Quaternion.identity);
                body.TakeDamage(new DamageInfo(w.damage * context.Boons.WeaponDamage, DamageType.Sunlight, first.point, aim.forward, gameObject));
                return true;
            }
            float damage = w.damage * context.Boons.WeaponDamage;
            for (int i = 0; i < arm.chainJumps && next != null; i++)
            {
                _chained.Add(next);
                Vector3 at = next.Muzzle;
                Arc(from, at);
                context.Effect(w.fleshImpactEffect, at, Quaternion.identity);
                next.Health.TakeDamage(new DamageInfo(damage, DamageType.Sunlight, at, (at - from).normalized, gameObject));
                damage *= .85f;
                from = at;
                next = Nearest(from, arm.chainReach, -1f);
            }
            return true;
        }

        private Fiend Nearest(Vector3 from, float reach, float minDot)
        {
            Fiend best = null;
            float bestScore = float.MaxValue;
            foreach (Fiend f in context.Fiends)
            {
                if (!f.IsAlive || _chained.Contains(f)) continue;
                Vector3 to = f.Muzzle - from;
                float distance = to.magnitude;
                if (distance > reach) continue;
                float dot = minDot > 0f ? Vector3.Dot(aim.forward, to / Mathf.Max(.01f, distance)) : 1f;
                if (dot < minDot || Physics.Linecast(from, f.Muzzle, 1 << 6, QueryTriggerInteraction.Ignore)) continue;
                float score = distance * (minDot > 0f ? 1f + (1f - dot) * 40f : 1f);
                if (score >= bestScore) continue;
                bestScore = score;
                best = f;
            }
            return best;
        }

        private void Arc(Vector3 a, Vector3 b)
        {
            if (lightning == null) return;
            Vector3 previous = a;
            int parts = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(a, b) / 1.4f), 2, 14);
            for (int i = 1; i <= parts; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)parts);
                if (i < parts) p += UnityEngine.Random.insideUnitSphere * .45f;
                context.Pool.Spawn(lightning, previous, Quaternion.identity).Play(previous, p);
                previous = p;
            }
        }

        public bool Give(ArmData arm, int ammo)
        {
            int slot = Array.IndexOf(arms, arm);
            if (slot < 0) return false;
            bool isNew = !_owned[slot];
            bool took = AddAmmo(arm.ammo, ammo);
            if (!isNew) return took;
            _owned[slot] = true;
            Select(slot);
            return true;
        }

        public bool AddAmmo(PickupKind kind, int amount)
        {
            int max = 0;
            foreach (ArmData a in arms) if (a.ammo == kind) max = Mathf.Max(max, MaxAmmo(a));
            int now = AmmoOf(kind);
            if (now >= max) return false;
            _ammo[kind] = Mathf.Min(max, now + amount);
            Changed?.Invoke();
            return true;
        }

        /// <summary>The owned weapon that is closest to running dry, if any is.</summary>
        public bool TryGetNeed(out PickupKind kind)
        {
            kind = default;
            float worst = lowShare;
            for (int i = 0; i < arms.Length; i++)
            {
                if (!Owns(i)) continue;
                float share = AmmoOf(arms[i].ammo) / (float)MaxAmmo(arms[i]);
                if (share >= worst) continue;
                worst = share;
                kind = arms[i].ammo;
            }
            return worst < lowShare;
        }

        /// <summary>Ammunition for one of the weapons in hand, picked at random.</summary>
        public PickupKind AnyAmmo()
        {
            int start = UnityEngine.Random.Range(0, arms.Length);
            for (int i = 0; i < arms.Length; i++)
                if (Owns((start + i) % arms.Length)) return arms[(start + i) % arms.Length].ammo;
            return arms[0].ammo;
        }

        public void Select(int slot)
        {
            if (!Owns(slot) || slot == _current) return;
            _previous = _current;
            _current = slot;
            viewmodel.Equip(arms[slot].weapon, switchSeconds);
            _nextShot = Mathf.Max(_nextShot, Time.time + switchSeconds);
            Changed?.Invoke();
        }

        private void Cycle(int step)
        {
            for (int i = 1; i <= arms.Length; i++)
            {
                int slot = ((_current + step * i) % arms.Length + arms.Length) % arms.Length;
                if (!Owns(slot)) continue;
                Select(slot);
                return;
            }
        }

        private void SelectBest()
        {
            for (int i = arms.Length - 1; i >= 0; i--)
                if (i != _current && Owns(i) && AmmoOf(arms[i].ammo) >= arms[i].ammoPerShot) { Select(i); return; }
        }

        // ---- Checkpoints -----------------------------------------------------------------------

        /// <summary>An older set of weapons plus whatever has been found since.</summary>
        public bool[] WithFound(bool[] older)
        {
            var all = (bool[])older.Clone();
            for (int i = 0; i < all.Length; i++) all[i] |= Owns(i);
            return all;
        }

        public (bool[] owned, Dictionary<PickupKind, int> ammo, int current) Snapshot() =>
            ((bool[])_owned.Clone(), new Dictionary<PickupKind, int>(_ammo), _current);

        public void Restore((bool[] owned, Dictionary<PickupKind, int> ammo, int current) s)
        {
            _owned = (bool[])s.owned.Clone();
            _ammo.Clear();
            foreach (KeyValuePair<PickupKind, int> p in s.ammo) _ammo[p.Key] = p.Value;
            // Waking with empty hands would only repeat the defeat.
            for (int i = 0; i < arms.Length; i++)
                if (Owns(i)) _ammo[arms[i].ammo] = Mathf.Max(AmmoOf(arms[i].ammo), Mathf.CeilToInt(MaxAmmo(arms[i]) * wakeShare));
            _casting = false;
            _current = -1;
            Select(s.current);
            Changed?.Invoke();
        }
    }
}

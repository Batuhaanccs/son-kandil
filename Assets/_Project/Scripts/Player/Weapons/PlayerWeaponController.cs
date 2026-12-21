using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Noise;
using SonKandil.Core.Pooling;
using SonKandil.Input;
using UnityEngine;

namespace SonKandil.Player
{
    /// <summary>
    /// Turns input into shots for the player's loadout: fire rate, semi/auto trigger, magazine
    /// and reserve ammo, reload, weapon switching, spread that grows with movement, and the
    /// feedback for each shot (recoil, kick, shake, flash, tracer, impact, sound, AI noise).
    /// Limited weapons get part of their spare ammo back every new day; the rest comes from the shop.
    /// Damage itself is resolved by <see cref="HitscanResolver"/>, shared with allied guards.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerWeaponController : MonoBehaviour
    {
        private sealed class Slot
        {
            public WeaponData Data;
            public int Magazine;
            public int Reserve;
            public bool Unlocked;
            public int UpgradeLevel;
            public float DamageMultiplier = 1f;
            public float ReloadMultiplier = 1f;
            public int ExtraPenetration;
            public float IntervalMultiplier = 1f;
            public float SpreadMultiplier = 1f;
        }

        [SerializeField] private InputReader input;
        [SerializeField] private WeaponData[] loadout;

        [Header("References")]
        [Tooltip("Shots originate here (the camera pivot), so bullets go where the crosshair is.")]
        [SerializeField] private Transform aimOrigin;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerCameraEffects cameraEffects;
        [SerializeField] private WeaponViewmodel viewmodel;
        [SerializeField] private PrefabPool effectPool;
        [SerializeField] private AudioSource audioSource;

        [Header("Event channels (optional)")]
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private NoiseEventChannel noiseChannel;
        [SerializeField] private AmmoEventChannel ammoChannel;
        [SerializeField] private WeaponEventChannel weaponChannel;
        [Tooltip("Used to refill limited ammo when a new day begins.")]
        [SerializeField] private GameStateEventChannel stateChannel;
        [Tooltip("Optional: Kandil Har (0..1) speeds up weapon reload.")]
        [SerializeField] private FloatEventChannel kandilHarChannel;
        [SerializeField, Range(0f, 0.5f)] private float maxHarReloadReduction = 0.25f;

        [Header("Audio")]
        [SerializeField] private Vector2 pitchVariation = new Vector2(0.94f, 1.06f);

        private Slot[] _slots;
        private int _current = -1;
        private float _nextFireTime;
        private float _reloadEndTime;
        private float _equipEndTime;
        private bool _reloading;
        private bool _firedThisPress;
        private bool _altFiredThisPress;
        private bool _fireBlocked;
        private int _fanShotIndex;
        private float _harLevel;
        private readonly List<Vector3> _damagePoints = new(8);
        private static readonly Collider[] ShockHits = new Collider[48];
        private readonly HashSet<IShovable> _shockedBodies = new();

        public WeaponData CurrentWeapon => _current >= 0 ? _slots[_current].Data : null;
        public ShotBlessings Blessings { get; } = new();
        public int CurrentUpgradeLevel => _current >= 0 ? _slots[_current].UpgradeLevel : 0;
        public event System.Action<WeaponData, int> WeaponUpgraded;
        public bool IsReloading => _reloading;
        internal bool CanAim => isActiveAndEnabled && !Holstered && !_reloading && Time.time >= _equipEndTime;
        internal float AimSpread { get; set; } = 1f;
        /// <summary>True while the hands are busy (carrying something): no firing, reloading or switching.</summary>
        public bool Holstered { get; private set; }

        private void Awake()
        {
            if (cameraEffects == null) TryGetComponent(out cameraEffects);
            _slots = new Slot[loadout.Length];
            for (int i = 0; i < loadout.Length; i++)
            {
                WeaponData data = loadout[i];
                _slots[i] = new Slot
                {
                    Data = data,
                    Unlocked = data.unlockedAtStart,
                    Magazine = data.magazineSize,
                    Reserve = data.InfiniteReserve ? -1 : data.startingReserve
                };
            }
        }

        private void OnEnable()
        {
            input.AttackPressed += OnAttackPressed;
            input.AttackReleased += OnAttackReleased;
            input.AltFirePressed += OnAltFirePressed;
            input.AltFireReleased += OnAltFireReleased;
            input.ReloadPressed += StartReload;
            input.WeaponSlotPressed += Equip;
            input.WeaponCyclePressed += Cycle;
            if (stateChannel != null) stateChannel.Raised += OnStateChanged;
            if (kandilHarChannel != null) kandilHarChannel.Raised += OnHarChanged;
        }

        private void OnDisable()
        {
            input.AttackPressed -= OnAttackPressed;
            input.AttackReleased -= OnAttackReleased;
            input.AltFirePressed -= OnAltFirePressed;
            input.AltFireReleased -= OnAltFireReleased;
            input.ReloadPressed -= StartReload;
            input.WeaponSlotPressed -= Equip;
            input.WeaponCyclePressed -= Cycle;
            if (stateChannel != null) stateChannel.Raised -= OnStateChanged;
            if (kandilHarChannel != null) kandilHarChannel.Raised -= OnHarChanged;
        }

        private void OnHarChanged(float har) => _harLevel = Mathf.Clamp01(har);

        private void OnStateChanged(GameStateChange change)
        {
            if (!change.Paused && change.Previous == GameState.Dawn && change.Current == GameState.Prep) DawnRefill();
        }

        /// <summary>Tops each limited weapon's spare ammo up to its dawn fraction (never takes ammo away).</summary>
        private void DawnRefill()
        {
            foreach (Slot slot in _slots)
            {
                if (slot.Reserve < 0) continue;
                int floor = Mathf.CeilToInt(slot.Data.maxReserve * slot.Data.dawnRefillFraction);
                slot.Reserve = Mathf.Max(slot.Reserve, floor);
            }
            RaiseAmmo();
        }

        private void Start()
        {
            if (_slots.Length > 0) Equip(0);
        }

        private void OnAttackPressed() => _firedThisPress = false;
        private void OnAttackReleased() => _fireBlocked = false;
        private void OnAltFirePressed() { _altFiredThisPress = false; _fanShotIndex = 0; }
        private void OnAltFireReleased() => _fanShotIndex = 0;

        /// <summary>The fire button held right now was used for something else (striking flint): no shot until it is released.</summary>
        public void ConsumeAttackPress()
        {
            _firedThisPress = true;
            _fireBlocked = true;
        }

        private void Update()
        {
            if (_current < 0 || Holstered) return;
            Slot slot = _slots[_current];

            if (_reloading && Time.time >= _reloadEndTime) FinishReload(slot);

            if (input.Surveying) { _fireBlocked = true; return; }
            if (!input.AttackHeld) _fireBlocked = false;

            if (_reloading || Time.time < _equipEndTime || Time.time < _nextFireTime) return;

            bool wantsAlt = input.AltFireHeld && slot.Data.altFireMode != WeaponAltFireMode.None;
            if (wantsAlt)
            {
                if (slot.Data.altFireMode == WeaponAltFireMode.DoubleShock && _altFiredThisPress) return;
                if (slot.Magazine <= 0)
                {
                    _altFiredThisPress = true;
                    _nextFireTime = Time.time + slot.Data.FireInterval * slot.IntervalMultiplier;
                    PlayClip(slot.Data.dryFireSound);
                    StartReload();
                    return;
                }

                if (slot.Data.altFireMode == WeaponAltFireMode.RapidFan)
                {
                    _nextFireTime = Time.time + slot.Data.FireInterval * slot.IntervalMultiplier * slot.Data.altFireIntervalMultiplier;
                    FireRapidFan(slot);
                    return;
                }

                if (slot.Data.altFireMode == WeaponAltFireMode.DoubleShock)
                {
                    _altFiredThisPress = true;
                    _nextFireTime = Time.time + slot.Data.FireInterval * slot.IntervalMultiplier * 1.25f;
                    FireDoubleShock(slot);
                    return;
                }
            }

            if (!input.AttackHeld || _fireBlocked) return;
            if (!slot.Data.automatic && _firedThisPress) return;

            _firedThisPress = true;
            _nextFireTime = Time.time + slot.Data.FireInterval * slot.IntervalMultiplier;

            if (slot.Magazine <= 0)
            {
                PlayClip(slot.Data.dryFireSound);
                StartReload();
                return;
            }

            Fire(slot);
        }

        private bool FireVolley(Slot slot, Vector3 origin, Vector3 forward, Vector3 muzzle, float spread,
            float damageMultiplier, int pellets)
        {
            WeaponData data = slot.Data;
            ShotBlessings volley = Blessings.BeginVolley();
            for (int i = 0; i < pellets; i++)
            {
                Vector3 direction = ApplySpread(forward, spread);
                ShotResult shot = HitscanResolver.Fire(origin, direction, data, gameObject,
                    damageMultiplier, slot.ExtraPenetration, _damagePoints, volley);
                SpawnShotEffects(data, shot, muzzle, _damagePoints);
            }
            int rounds = volley == null ? 0 : volley.FinishVolley(data, gameObject, effectPool);
            if (rounds <= 0) return false;
            slot.Magazine = Mathf.Min(slot.Magazine + rounds, data.magazineSize);
            return true;
        }

        private void Fire(Slot slot)
        {
            WeaponData data = slot.Data;
            slot.Magazine--;

            Vector3 origin = aimOrigin.position;
            Vector3 forward = aimOrigin.forward;
            float spread = CurrentSpread(data) * slot.SpreadMultiplier;
            Vector3 muzzle = viewmodel != null ? viewmodel.MuzzlePosition : origin;
            bool recovered = FireVolley(slot, origin, forward, muzzle, spread, slot.DamageMultiplier, data.pellets);

            // Feedback
            look.AddRecoil(new Vector2(data.recoil.x, Random.Range(-data.recoil.y, data.recoil.y)));
            if (viewmodel != null)
            {
                viewmodel.Kick(data.viewmodelKick);
                viewmodel.PlayMuzzleFlash();
            }
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(origin, data.screenShake, global: true));
            if (noiseChannel != null) noiseChannel.Raise(new NoiseEvent(origin, data.noiseRadius, NoiseType.Gunshot, gameObject));
            PlayFireAudio(data, 1f, 0f);
            RaiseAmmo(recovered);

            if (slot.Magazine == 0) StartReload();
        }

        private void FireRapidFan(Slot slot)
        {
            WeaponData data = slot.Data;
            slot.Magazine--;

            Vector3 origin = aimOrigin.position;
            Vector3 forward = aimOrigin.forward;
            float spread = CurrentSpread(data) * slot.SpreadMultiplier * data.altFireSpreadMultiplier;
            Vector3 muzzle = viewmodel != null ? viewmodel.MuzzlePosition : origin;
            float dmgMult = slot.DamageMultiplier * data.altFireDamageMultiplier;

            bool recovered = FireVolley(slot, origin, forward, muzzle, spread, dmgMult, data.pellets);

            float recMult = data.altFireRecoilMultiplier;
            look.AddRecoil(new Vector2(data.recoil.x * recMult, Random.Range(-data.recoil.y, data.recoil.y) * recMult * 1.35f));
            if (viewmodel != null)
            {
                viewmodel.Kick(data.viewmodelKick * recMult);
                viewmodel.PlayMuzzleFlash();
            }
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(origin, data.screenShake * recMult, global: true));
            if (noiseChannel != null) noiseChannel.Raise(new NoiseEvent(origin, data.noiseRadius * 1.1f, NoiseType.Gunshot, gameObject));
            // Rising hammer-fan pitch across consecutive shots in the burst.
            float pitchBoost = Mathf.Min(0.18f, _fanShotIndex * 0.035f);
            _fanShotIndex++;
            PlayFireAudio(data, 1f, pitchBoost);
            RaiseAmmo(recovered);

            if (slot.Magazine == 0) StartReload();
        }

        private void FireDoubleShock(Slot slot)
        {
            WeaponData data = slot.Data;
            int shells = Mathf.Min(2, slot.Magazine);
            slot.Magazine -= shells;

            Vector3 origin = aimOrigin.position;
            Vector3 forward = aimOrigin.forward;
            float spread = CurrentSpread(data) * slot.SpreadMultiplier * data.altFireSpreadMultiplier;
            Vector3 muzzle = viewmodel != null ? viewmodel.MuzzlePosition : origin;
            int totalPellets = data.pellets * shells;
            float dmgMult = slot.DamageMultiplier * data.altFireDamageMultiplier;

            bool recovered = FireVolley(slot, origin, forward, muzzle, spread, dmgMult, totalPellets);

            // Close-range shockwave cone shoves and stuns surrounding enemies.
            if (data.altFireShockRange > 0f && data.altFireShockForce > 0f)
            {
                float powerScale = shells >= 2 ? 1f : 0.65f;
                int hitCount = Physics.OverlapSphereNonAlloc(origin, data.altFireShockRange, ShockHits, data.hitMask, QueryTriggerInteraction.Ignore);
                _shockedBodies.Clear();
                float cosLimit = Mathf.Cos(data.altFireShockAngle * Mathf.Deg2Rad);
                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = ShockHits[i];
                    if (col == null || col.transform.root == transform.root) continue;
                    IShovable body = col.GetComponentInParent<IShovable>();
                    if (body == null || !_shockedBodies.Add(body)) continue;
                    Vector3 toBody = ((Component)body).transform.position + Vector3.up * 0.8f - origin;
                    float dist = toBody.magnitude;
                    if (dist < 0.01f || dist > data.altFireShockRange) continue;
                    Vector3 dir = toBody / dist;
                    if (Vector3.Dot(forward, dir) < cosLimit) continue;
                    float falloff = Mathf.Lerp(0.5f, 1f, 1f - dist / data.altFireShockRange);
                    Vector3 pushDir = new Vector3(dir.x, 0f, dir.z);
                    if (pushDir.sqrMagnitude < 0.001f) pushDir = new Vector3(forward.x, 0f, forward.z);
                    body.Shove(pushDir.normalized, data.altFireShockForce * powerScale * falloff, data.altFireShockStun * powerScale);
                }
            }

            float recMult = data.altFireRecoilMultiplier * (shells >= 2 ? 1f : 0.7f);
            look.AddRecoil(new Vector2(data.recoil.x * recMult, Random.Range(-data.recoil.y, data.recoil.y) * recMult));
            look.AddViewPunch(new Vector3(-3.5f * (shells >= 2 ? 1f : 0.6f), 0f, Random.Range(-2.5f, 2.5f)));
            if (motor != null && data.altFireSelfImpulse > 0f)
            {
                Vector3 back = new Vector3(-forward.x, 0f, -forward.z);
                if (back.sqrMagnitude > 0.001f)
                    motor.AddImpulse(back.normalized * (data.altFireSelfImpulse * (shells >= 2 ? 1f : 0.55f)));
            }
            if (cameraEffects != null) cameraEffects.AddFovPunch(shells >= 2 ? 6.5f : 3.5f);
            if (viewmodel != null)
            {
                viewmodel.Kick(data.viewmodelKick * recMult);
                viewmodel.PlayMuzzleFlash();
            }
            if (screenShakeChannel != null) screenShakeChannel.Raise(new ScreenShakeRequest(origin, data.screenShake * recMult, global: true));
            if (noiseChannel != null) noiseChannel.Raise(new NoiseEvent(origin, data.noiseRadius * 1.35f, NoiseType.Explosion, gameObject));
            // Layered booming report for both barrels firing together.
            PlayFireAudio(data, 1.15f, -0.14f);
            if (shells >= 2) PlayFireAudio(data, 0.85f, -0.26f);
            RaiseAmmo(recovered);

            if (slot.Magazine == 0) StartReload();
        }

        private void PlayFireAudio(WeaponData data, float volumeScale, float pitchOffset)
        {
            var cue = data.fireCue;
            if (cue != null)
                PlayClip(cue.PickClip(), Random.Range(cue.volume.x, cue.volume.y) * volumeScale, pitchOffset);
            else
                PlayClip(data.fireSound, volumeScale, pitchOffset);
        }

        private float CurrentSpread(WeaponData data)
        {
            float spread = data.baseSpread * (1f + motor.SpeedRatio * data.movingSpreadMultiplier);
            if (!motor.IsGrounded) spread *= data.airborneSpreadMultiplier;
            return spread * AimSpread;
        }

        private static Vector3 ApplySpread(Vector3 forward, float degrees)
        {
            if (degrees <= 0f) return forward;
            // Uniform within a cone: random point in a unit disc mapped to an angle.
            Vector2 disc = Random.insideUnitCircle * Mathf.Tan(degrees * Mathf.Deg2Rad);
            Quaternion basis = Quaternion.LookRotation(forward);
            return (forward + basis * new Vector3(disc.x, disc.y, 0f)).normalized;
        }

        private void SpawnShotEffects(WeaponData data, in ShotResult shot, Vector3 muzzle, List<Vector3> damagePoints)
        {
            if (effectPool == null) return;

            if (data.tracerEffect != null)
            {
                var tracer = effectPool.Spawn(data.tracerEffect, muzzle, Quaternion.identity).GetComponent<TracerEffect>();
                if (tracer != null) tracer.Play(muzzle, shot.EndPoint);
            }

            Quaternion facing = Quaternion.LookRotation(shot.Normal);
            if (shot.HitSurface && data.impactEffect != null)
                effectPool.Spawn(data.impactEffect, shot.EndPoint + shot.Normal * 0.01f, facing);
            if (shot.HitDamageable && data.fleshImpactEffect != null)
            {
                if (damagePoints != null && damagePoints.Count > 0)
                {
                    for (int i = 0; i < damagePoints.Count; i++)
                        effectPool.Spawn(data.fleshImpactEffect, damagePoints[i], facing);
                }
                else
                {
                    effectPool.Spawn(data.fleshImpactEffect, shot.LastDamagePoint, facing);
                }
            }
        }

        /// <summary>Puts the weapon away (hides the viewmodel) or takes it out again with its equip delay.</summary>
        public void SetHolstered(bool holstered) => SetHolstered(holstered, keepArms: false);

        /// <summary>
        /// Same, but with <paramref name="keepArms"/> the arms stay on screen (empty-handed): the rope and
        /// the kandil animate them with their own poses while the weapon is put away.
        /// </summary>
        public void SetHolstered(bool holstered, bool keepArms)
        {
            if (Holstered == holstered) return;
            Holstered = holstered;
            bool wasReloading = _reloading;
            _reloading = false;
            if (wasReloading && viewmodel != null) viewmodel.CancelReload();
            if (wasReloading) RaiseAmmo(); // the HUD stops showing "reloading"
            if (viewmodel != null) viewmodel.SetHidden(holstered && !keepArms);
            if (!holstered && _current >= 0)
            {
                WeaponData data = _slots[_current].Data;
                _equipEndTime = Time.time + data.equipTime;
                if (viewmodel != null) viewmodel.Equip(data, data.equipTime);
                RaiseAmmo();
            }
        }

        public void StartReload()
        {
            if (_current < 0 || _reloading || Holstered) return;
            Slot slot = _slots[_current];
            if (slot.Magazine >= slot.Data.magazineSize || slot.Reserve == 0) return;

            _reloading = true;
            float harFactor = 1f - _harLevel * maxHarReloadReduction;
            float reloadTime = slot.Data.reloadTime * slot.ReloadMultiplier * harFactor;
            _reloadEndTime = Time.time + reloadTime;
            if (viewmodel != null) viewmodel.PlayReload(reloadTime);
            PlayClip(slot.Data.reloadSound);
            RaiseAmmo();
        }

        private void FinishReload(Slot slot)
        {
            _reloading = false;
            int needed = slot.Data.magazineSize - slot.Magazine;
            int taken = slot.Reserve < 0 ? needed : Mathf.Min(needed, slot.Reserve);
            slot.Magazine += taken;
            if (slot.Reserve >= 0) slot.Reserve -= taken;
            RaiseAmmo();
        }

        public void Equip(int index)
        {
            if (index < 0 || index >= _slots.Length || index == _current || !_slots[index].Unlocked || Holstered) return;

            _reloading = false;
            _current = index;
            WeaponData data = _slots[index].Data;
            _equipEndTime = Time.time + data.equipTime;
            if (viewmodel != null) viewmodel.Equip(data, data.equipTime);
            PlayClip(data.equipSound);

            if (weaponChannel != null) weaponChannel.Raise(data);
            RaiseAmmo();
        }

        private void Cycle(int direction)
        {
            if (_slots.Length < 2) return;
            // Skip weapons not bought yet.
            for (int step = 1; step < _slots.Length; step++)
            {
                int i = ((_current + direction * step) % _slots.Length + _slots.Length) % _slots.Length;
                if (_slots[i].Unlocked) { Equip(i); return; }
            }
        }

        public bool IsUnlocked(WeaponData weapon)
        {
            foreach (Slot slot in _slots) if (slot.Data == weapon) return slot.Unlocked;
            return false;
        }

        /// <summary>Upgrade tier of a carried weapon (0 = stock, -1 = not carried).</summary>
        public int UpgradeLevel(WeaponData weapon)
        {
            foreach (Slot s in _slots) if (s.Data == weapon) return s.UpgradeLevel;
            return -1;
        }

        /// <summary>Raises a weapon's damage and shortens its reload (multiplicative per tier).</summary>
        public bool UpgradeWeapon(WeaponData weapon, float damageBonus, float reloadReduction)
        {
            foreach (Slot s in _slots)
            {
                if (s.Data != weapon) continue;
                s.UpgradeLevel++;
                s.DamageMultiplier *= 1f + damageBonus;
                s.ReloadMultiplier *= 1f - reloadReduction;
                WeaponUpgraded?.Invoke(weapon, s.UpgradeLevel);
                return true;
            }
            return false;
        }

        /// <summary>Engraving adds base damage linearly. Handling bonuses are absolute, per carried weapon.</summary>
        public void EngraveWeapon(WeaponData weapon, float damageBonus, int penetration, float interval, float spread)
        {
            foreach (Slot slot in _slots)
            {
                if (slot.Data != weapon) continue;
                slot.UpgradeLevel++;
                slot.DamageMultiplier += damageBonus;
                slot.ExtraPenetration = penetration;
                slot.IntervalMultiplier = interval;
                slot.SpreadMultiplier = spread;
                WeaponUpgraded?.Invoke(weapon, slot.UpgradeLevel);
                return;
            }
        }

        /// <summary>Shop: the weapon becomes usable (it was always in the loadout, just locked) and is equipped.</summary>
        public bool UnlockWeapon(WeaponData weapon)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].Data != weapon || _slots[i].Unlocked) continue;
                _slots[i].Unlocked = true;
                Equip(i);
                return true;
            }
            return false;
        }

        /// <summary>Spare ammo of a carried limited weapon (-1 if infinite or not carried).</summary>
        public int ReserveOf(WeaponData weapon)
        {
            foreach (Slot slot in _slots) if (slot.Data == weapon) return slot.Reserve;
            return -1;
        }

        /// <summary>
        /// Shop and pickups call this. Returns false if the weapon is not carried, its ammo is
        /// infinite, or it is already full. Never goes above the weapon's maximum.
        /// </summary>
        public bool AddReserveAmmo(WeaponData weapon, int amount)
        {
            foreach (Slot slot in _slots)
            {
                if (slot.Data != weapon || slot.Reserve < 0 || slot.Reserve >= weapon.maxReserve) continue;
                slot.Reserve = Mathf.Min(weapon.maxReserve, slot.Reserve + amount);
                if (slot == _slots[_current]) RaiseAmmo();
                return true;
            }
            return false;
        }

        private void RaiseAmmo(bool recovered = false)
        {
            if (ammoChannel == null || _current < 0) return;
            Slot s = _slots[_current];
            ammoChannel.Raise(new AmmoState(s.Magazine, s.Data.magazineSize, s.Reserve, _reloading, recovered));
        }

        private void PlayClip(AudioClip clip, float volume = 1f, float pitchOffset = 0f)
        {
            if (clip == null || audioSource == null) return;
            audioSource.pitch = Mathf.Clamp(Random.Range(pitchVariation.x, pitchVariation.y) + pitchOffset, 0.5f, 1.8f);
            audioSource.PlayOneShot(clip, volume);
        }
    }
}

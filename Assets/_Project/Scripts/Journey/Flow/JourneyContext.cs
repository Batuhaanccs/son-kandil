using System;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Events;
using SonKandil.Core.Noise;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The services a chapter shares: who the player is, pools, channels and the attack tokens that
    /// keep a crowd from striking on the same frame. Handed to creatures when they are spawned, so
    /// nothing has to search the scene.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class JourneyContext : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private Transform player;
        [SerializeField] private Health playerHealth;
        [SerializeField] private HandLamp lamp;

        [Header("Services")]
        [SerializeField] private PrefabPool pool;
        [SerializeField] private Arsenal arsenal;
        [SerializeField, Range(0, 1)] private float needDropChance = .55f;
        [SerializeField] private SoundEventChannel sound;
        [SerializeField] private ScreenShakeEventChannel shake;
        [SerializeField] private NoiseEventChannel noise;
        [SerializeField] private EmberMote emberPrefab;
        [SerializeField] private Pickup[] dropPrefabs = Array.Empty<Pickup>();

        [Header("Fairness")]
        [SerializeField] private HardshipChoice hardship;
        [SerializeField] private Boons boons;
        [Tooltip("How many creatures may wind up a melee strike / a ranged shot at the same time.")]
        [SerializeField, Min(1)] private int meleeTokens = 3;
        [SerializeField, Min(1)] private int rangedTokens = 3;

        public Transform Player => player;
        public Health PlayerHealth => playerHealth;
        public HandLamp Lamp => lamp;
        public PrefabPool Pool => pool;
        public Vector3 PlayerChest => player.position + Vector3.up * 1.15f;
        public Vector3 PlayerVelocity { get; private set; }
        public int Alive => _alive.Count;
        public HardshipChoice Hardship => hardship;
        public Boons Boons => boons;
        public IReadOnlyList<Fiend> Fiends => _alive;

        public event Action<Fiend> FiendDied;
        public event Action<Fiend> FiendSpawned;
        public event Action<Lord> LordRose, LordFell;
        public event Action<Lord, int> LordTurned;

        public void AnnounceLord(Lord lord) => LordRose?.Invoke(lord);
        public void AnnounceTurn(Lord lord, int phase) => LordTurned?.Invoke(lord, phase);
        public void AnnounceFall(Lord lord) => LordFell?.Invoke(lord);

        private readonly List<Fiend> _alive = new();
        private readonly HashSet<Fiend> _meleeHolders = new(), _rangedHolders = new();
        [Tooltip("Creatures this near a fallen lord fall with him.")]
        [SerializeField, Min(0)] private float hallReach = 70f;
        public float HallReach => hallReach;

        private Vector3 _lastPlayer;
        private readonly List<Pickup> _spoils = new(), _drops = new();

        [Tooltip("Layers a blast on the ground cannot pass.")]
        [SerializeField] private LayerMask stone = 1 << 6;

        /// <summary>Stone stands between a blast on the ground and the player.</summary>
        public bool IsSheltered(Vector3 blast) => Physics.Linecast(blast + Vector3.up * 1.2f, PlayerChest, stone, QueryTriggerInteraction.Ignore);

        /// <summary>Every blow to the player comes through here. The frame in which a page opens hurts nobody.</summary>
        public void HurtPlayer(in DamageInfo blow)
        {
            if (Time.timeScale > 0f) PlayerHealth.TakeDamage(blow);
        }

        /// <summary>Goes up whenever the player wakes at a checkpoint; fire launched before that is void.</summary>
        public int Attempt { get; private set; }

        private void OnEnable() => _lastPlayer = player.position;

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 v = (player.position - _lastPlayer) / Time.deltaTime;
            _lastPlayer = player.position;
            // Smoothed, so ranged creatures lead a steady run but not a single dash frame.
            PlayerVelocity = Vector3.Lerp(PlayerVelocity, Vector3.ClampMagnitude(v, 14f), 1f - Mathf.Exp(-8f * Time.deltaTime));
        }

        private void Awake()
        {
            // Shots skip everything under the shooter's root, so the creatures (born under this object)
            // and pooled things must not share it with the player.
            transform.SetParent(null, true);
            pool.transform.SetParent(null, true);
        }

        public Fiend Spawn(FiendData data, Vector3 position, Quaternion rotation, bool alerted)
        {
            Fiend fiend = Instantiate(data.prefab, position, rotation, transform);
            fiend.name = data.name;
            fiend.Initialise(this, data, alerted);
            _alive.Add(fiend);
            FiendSpawned?.Invoke(fiend);
            return fiend;
        }

        public void ReportDeath(Fiend fiend)
        {
            if (!_alive.Remove(fiend)) return;
            ReleaseToken(fiend);
            FiendDied?.Invoke(fiend);
        }

        /// <summary>Removes every creature without a death (checkpoint reload).</summary>
        public void ClearFiends()
        {
            Attempt++;
            foreach (Pickup p in _spoils) if (p != null) Destroy(p.gameObject);
            _spoils.Clear();
            foreach (Fiend f in _alive) if (f != null) Destroy(f.gameObject);
            _alive.Clear();
            _meleeHolders.Clear();
            _rangedHolders.Clear();
        }

        public bool TryTakeToken(Fiend fiend, bool ranged)
        {
            HashSet<Fiend> set = ranged ? _rangedHolders : _meleeHolders;
            if (set.Contains(fiend)) return true;
            if (set.Count >= Mathf.Max(1, (ranged ? rangedTokens : meleeTokens) + hardship.Current.extraAttackers)) return false;
            set.Add(fiend);
            return true;
        }

        public void ReleaseToken(Fiend fiend)
        {
            _meleeHolders.Remove(fiend);
            _rangedHolders.Remove(fiend);
        }

        public void DropEmbers(Vector3 from, int count, float flameEach)
        {
            for (int i = 0; i < count; i++)
            {
                EmberMote mote = pool.Spawn(emberPrefab, from, Quaternion.identity);
                mote.Launch(this, lamp, flameEach);
            }
        }

        /// <summary>Ammunition the player is short of; creatures drop it more readily than anything else.</summary>
        public bool TryGetNeed(out PickupKind kind)
        {
            kind = default;
            return UnityEngine.Random.value < needDropChance * hardship.Current.spoils && arsenal.TryGetNeed(out kind);
        }

        public void DropAmmo(Vector3 from) => DropItem(arsenal.AnyAmmo(), from, true);

        /// <param name="spoils">Shed during a fight that may start over: taken back when it does.</param>
        public void DropItem(PickupKind kind, Vector3 from, bool spoils = false)
        {
            foreach (Pickup p in dropPrefabs)
            {
                if (p.Kind != kind) continue;
                Pickup item = Instantiate(p, from, Quaternion.identity, transform);
                item.Toss();
                _drops.Add(item);
                if (spoils) _spoils.Add(item);
                return;
            }
        }

        /// <summary>Takes away what creatures dropped at these places.</summary>
        public void ClearDrops(Predicate<Vector3> where)
        {
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                if (_drops[i] != null && !where(_drops[i].transform.position)) continue;
                if (_drops[i] != null) Destroy(_drops[i].gameObject);
                _drops.RemoveAt(i);
            }
        }

        public void Play(SoundCue cue, Vector3 at, float volume = 1f)
        {
            if (cue != null && sound != null) sound.Play(cue, at, volume);
        }

        public void Shake(Vector3 at, float strength, bool global = false)
        {
            if (shake != null) shake.Raise(new ScreenShakeRequest(at, strength, global));
        }

        public void MakeNoise(Vector3 at, float radius, GameObject source)
        {
            if (noise != null) noise.Raise(new NoiseEvent(at, radius, NoiseType.Gunshot, source));
        }

        public PooledObject Effect(PooledObject prefab, Vector3 at, Quaternion rotation) =>
            prefab != null ? pool.Spawn(prefab, at, rotation) : null;
    }
}

using System.Collections.Generic;
using SonKandil.AI.Horde;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Core.Pooling;
using UnityEngine;

namespace SonKandil.AI.Agents.Guard
{
    /// <summary>
    /// The scene side of the guards: where they stand, where they hide and repair, what they shoot
    /// at, and how many are hired. The shop hires through <see cref="Hire"/>; guards are prefabs and
    /// get these scene references from here.
    /// </summary>
    public sealed class GuardRoster : MonoBehaviour
    {
        [SerializeField] private GuardBrain guardPrefab;
        [Tooltip("Posts behind the gate, one guard each, filled in order.")]
        [SerializeField] private Transform[] posts;
        [Tooltip("Where a guard runs to when in danger (by the kandil).")]
        [SerializeField] private Transform safeSpot;
        [Tooltip("Inside the gate, where guards stand to repair it.")]
        [SerializeField] private Transform repairSpot;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Health gateHealth;
        [SerializeField] private HordeManager horde;
        [SerializeField] private PrefabPool effectPool;
        [Tooltip("Flash and powder smoke at the muzzle for each guard shot.")]
        [SerializeField] private PooledObject muzzleSmoke;
        [Tooltip("Guards only repair the gate at night; by day repairs cost gold (the player's job).")]
        [SerializeField] private GameStateEventChannel stateChannel;

        [Header("Endless reinforcements")]
        [SerializeField] private Transform[] reservePosts = System.Array.Empty<Transform>();
        [SerializeField, Min(1)] private int firstReinforcement = 6;
        [SerializeField, Min(1)] private int reinforcementInterval = 10;
        [SerializeField, Min(1)] private int platingInterval = 5;
        [SerializeField, Range(0, .1f)] private float platingStep = .02f;
        [SerializeField, Range(0, .5f)] private float maxPlating = .4f;

        private readonly List<GuardBrain> _guards = new();
        private readonly Dictionary<GuardBrain, Transform> _postOf = new();

        public Transform SafeSpot => safeSpot;
        public Transform RepairSpot => repairSpot;
        public Health GateHealth => gateHealth;
        public HordeManager Horde => horde;
        public int Count => _guards.Count;
        public int Capacity => posts.Length + _reserves;
        public float GatePlating { get; private set; }
        private int _reserves;

        private void OnEnable()
        {
            if (stateChannel == null) return;
            stateChannel.Raised += PrepareWatch;
            if (stateChannel.HasValue) PrepareWatch(stateChannel.Last);
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= PrepareWatch;
        }

        private void PrepareWatch(GameStateChange change)
        {
            if (change.Current != GameState.Prep || change.Paused) return;
            int night = change.Endless ? change.NightIndex + 1 : 0;
            int elapsed = night - firstReinforcement;
            _reserves = elapsed < 0 ? 0 : Mathf.Min(reservePosts.Length, 1 + elapsed / reinforcementInterval);
            GatePlating = elapsed < 0 ? 0f : Mathf.Min(maxPlating, (1 + elapsed / platingInterval) * platingStep);
            if (gateHealth != null) gateHealth.ArmorReduction = GatePlating;
        }

        public bool CanHire => _guards.Count < Capacity && guardPrefab != null;
        public IReadOnlyList<GuardBrain> Guards => _guards;
        /// <summary>Shop upgrade tier for all guards (current and future hires).</summary>
        public int UpgradeLevel { get; private set; }
        public float HealthMultiplier { get; private set; } = 1f;
        public float FireIntervalMultiplier { get; private set; } = 1f;

        /// <summary>Tougher, faster-shooting guards; existing guards get the extra health at once.</summary>
        public void Upgrade(float healthBonus, float fireIntervalReduction)
        {
            UpgradeLevel++;
            HealthMultiplier *= 1f + healthBonus;
            FireIntervalMultiplier *= 1f - fireIntervalReduction;
            foreach (GuardBrain g in _guards) if (g != null) g.ApplyUpgrades();
        }

        public bool IsNight => stateChannel != null && stateChannel.HasValue && stateChannel.Last.Current == GameState.Night;

        public bool Hire()
        {
            if (!CanHire) return false;
            Transform post = FreePost();
            Vector3 at = spawnPoint != null ? spawnPoint.position : post.position;
            GuardBrain guard = Instantiate(guardPrefab, at, Quaternion.identity);
            guard.Motor.Warp(at);
            _guards.Add(guard);
            _postOf[guard] = post;
            guard.Initialise(this, post);
            return true;
        }

        public void Remove(GuardBrain guard)
        {
            _guards.Remove(guard);
            _postOf.Remove(guard);
        }

        private Transform FreePost()
        {
            foreach (Transform p in posts) if (!_postOf.ContainsValue(p)) return p;
            for (int i = 0; i < _reserves; i++)
                if (!_postOf.ContainsValue(reservePosts[i])) return reservePosts[i];
            return posts[0];
        }

        public void ShowTracer(WeaponData weapon, Vector3 from, Vector3 to)
        {
            if (effectPool == null) return;
            if (muzzleSmoke != null && to != from)
                effectPool.Spawn(muzzleSmoke, from, Quaternion.LookRotation(to - from));
            if (weapon.tracerEffect == null) return;
            var tracer = effectPool.Spawn(weapon.tracerEffect, from, Quaternion.identity).GetComponent<SonKandil.Combat.TracerEffect>();
            if (tracer != null) tracer.Play(from, to);
        }
    }
}

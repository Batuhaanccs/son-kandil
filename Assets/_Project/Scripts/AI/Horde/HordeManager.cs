using System;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.Omens;
using SonKandil.Core.Pooling;
using SonKandil.Interaction;
using UnityEngine;

namespace SonKandil.AI.Horde
{
    /// <summary>
    /// Runs the whole swarm in one loop per frame:
    /// target choice (gate or nearby player, with hysteresis) → flow-field direction →
    /// separation from neighbours (spatial hash) → acceleration → wall sliding on the grid →
    /// melee attack with wind-up → death fade and return to pool.
    /// No NavMeshAgent and no per-agent Update, so hundreds of agents stay cheap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HordeManager : MonoBehaviour
    {
        [SerializeField] private FlowFieldManager flowFields;
        [SerializeField] private PrefabPool pool;
        [Header("Targets")]
        [SerializeField] private Transform player;
        [SerializeField] private Health playerHealth;
        [Tooltip("Health of the current siege target (the gate).")]
        [SerializeField] private Health siegeHealth;
        [Tooltip("Max height difference for the player to count as reachable on the ground (m).")]
        [SerializeField, Min(0)] private float playerReachableHeight = 1.5f;
        [SerializeField] private float groundHeight;
        [Tooltip("Search distance in grid cells when a spawn disc overlaps a wall or isolated pocket.")]
        [SerializeField, Min(1)] private int spawnSearchRadius = 12;
        [SerializeField, Min(16)] private int initialCapacity = 256;
        [Tooltip("Below this fraction of its speed an agent shows its standing frame instead of walking.")]
        [SerializeField, Range(0, 1)] private float standStillRatio = 0.2f;
        [Header("Attack slots")]
        [Tooltip("Max agents engaging the siege target (front row). The rest crowd behind them. " +
                 "Siege DPS ~= slots x attackDamage / attackCooldown.")]
        [SerializeField, Min(1)] private int siegeAttackSlots = 10;
        [Tooltip("Max agents engaging the player at once.")]
        [SerializeField, Min(1)] private int playerAttackSlots = 4;

        [Header("Snuffed kandil & Blood Moon eclipse")]
        [Tooltip("Raised by the kandil when it is blown out (true) or relit (false).")]
        [SerializeField] private BoolEventChannel kandilSnuffed;
        [Tooltip("While the kandil is out the swarm runs this much faster...")]
        [SerializeField, Min(1)] private float snuffedSpeedMultiplier = 1.25f;
        [Tooltip("...and hits this much harder.")]
        [SerializeField, Min(1)] private float snuffedDamageMultiplier = 1.25f;
        [Tooltip("Listens to eclipse peak signals (Omen_KanliAy) to enrage the swarm.")]
        [SerializeField] private OmenEventChannel omenChannel;
        [SerializeField, Min(1)] private float eclipseSpeedMultiplier = 1.25f;
        [SerializeField, Min(1)] private float eclipseDamageMultiplier = 1.25f;

        [Header("Archetype Death Blast")]
        [SerializeField] private PooledObject deathBlastEffect;
        [SerializeField] private ScreenShakeEventChannel screenShakeChannel;
        [SerializeField] private LayerMask blastBarrelMask = ~0;
        [Tooltip("Layers that stop fire breath aimed at the player (Environment, Gate).")]
        [SerializeField] private LayerMask breathBlockers = (1 << 6) | (1 << 12);

        private bool _kandilSnuffed;
        private bool _eclipseFrenzy;
        private float _speedMultiplier = 1f;
        private float _damageMultiplier = 1f;
        private readonly Collider[] _blastHits = new Collider[24];
        public bool Emboldened => _speedMultiplier > 1f;
        public bool EclipseFrenzy => _eclipseFrenzy;

        public event Action<HordeAgent, DamageInfo> AgentKilled;
        public event Action<HordeAgent> AgentRevealed;
        public event Action<HordeAgent> AgentBreathedFire;

        public int AliveCount { get; private set; }
        public IReadOnlyList<HordeAgent> Agents => _agents;

        private readonly List<HordeAgent> _agents = new();
        private AgentSpatialHash _hash;
        private Collider _siegeCollider;

        private void Start()
        {
            _hash = new AgentSpatialHash(flowFields.Grid, initialCapacity);
            _siegeCollider = flowFields.SiegeTarget;
        }

        private void OnEnable()
        {
            if (kandilSnuffed != null) kandilSnuffed.Raised += OnKandilSnuffed;
            if (omenChannel != null) omenChannel.Raised += OnOmenSignal;
        }

        private void OnDisable()
        {
            if (kandilSnuffed != null) kandilSnuffed.Raised -= OnKandilSnuffed;
            if (omenChannel != null) omenChannel.Raised -= OnOmenSignal;
            _eclipseFrenzy = false;
            _kandilSnuffed = false;
            RecomputeFrenzy();
        }

        // The last light is out: the swarm grows bold until it is relit.
        private void OnKandilSnuffed(bool snuffed)
        {
            _kandilSnuffed = snuffed;
            RecomputeFrenzy();
        }

        private void OnOmenSignal(OmenSignal signal)
        {
            if (signal.Type == OmenSignalType.PeakBegin) _eclipseFrenzy = true;
            else if (signal.Type == OmenSignalType.PeakEnd || signal.Type == OmenSignalType.End || signal.Type == OmenSignalType.Begin)
                _eclipseFrenzy = false;
            RecomputeFrenzy();
        }

        private void RecomputeFrenzy()
        {
            float spd = 1f;
            float dmg = 1f;
            if (_kandilSnuffed) { spd *= snuffedSpeedMultiplier; dmg *= snuffedDamageMultiplier; }
            if (_eclipseFrenzy) { spd *= eclipseSpeedMultiplier; dmg *= eclipseDamageMultiplier; }
            _speedMultiplier = Mathf.Min(1.5f, spd);
            _damageMultiplier = Mathf.Min(1.5f, dmg);
        }

        public HordeAgent Spawn(HordeAgent prefab, EnemyData data, Vector3 position)
        {
            // Preserve the random offset on open ground. Only project bad samples onto the field.
            if (flowFields.SiegeField.CostAt(position) >= FlowField.Unreachable)
            {
                var grid = flowFields.Grid;
                int cell = grid.NearestWalkable(position, spawnSearchRadius, flowFields.SiegeField);
                if (cell < 0)
                {
                    Debug.LogWarning($"No route from spawn near {position} to the siege target.", this);
                    return null;
                }
                position = grid.CellCenter(cell);
            }
            position.y = groundHeight;
            HordeAgent agent = pool.Spawn(prefab, position, Quaternion.identity);
            if (agent == null) return null;
            agent.Initialise(data);
            agent.Killed += OnAgentKilled;
            _agents.Add(agent);
            AliveCount++;
            return agent;
        }

        /// <summary>Called when the gate falls: the swarm switches to a new target.</summary>
        public void SetSiegeTarget(Health health, Collider targetCollider)
        {
            siegeHealth = health;
            _siegeCollider = targetCollider;
            flowFields.SetSiegeTarget(targetCollider);
        }

        private void OnAgentKilled(HordeAgent agent, DamageInfo info)
        {
            AliveCount--;
            AgentKilled?.Invoke(agent, info);
            if (agent != null && agent.Data != null && agent.Data.deathBlastRadius > 0f && info.Type != DamageType.Sunlight)
                DetonateDeathBlast(agent, info);
        }

        private void DetonateDeathBlast(HordeAgent dead, DamageInfo lethalHit)
        {
            EnemyData data = dead.Data;
            float r = data.deathBlastRadius;
            float rSq = r * r;
            Vector3 center = dead.transform.position + Vector3.up * 0.6f;
            GameObject source = lethalHit.Source != null ? lethalHit.Source : dead.gameObject;

            if (pool != null && deathBlastEffect != null)
                pool.Spawn(deathBlastEffect, center, Quaternion.identity);
            if (screenShakeChannel != null)
                screenShakeChannel.Raise(new ScreenShakeRequest(center, 0.48f, global: false));

            // Blast neighboring swarm agents (chain-kills credit the player who popped the ember fiend).
            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                HordeAgent other = _agents[i];
                if (other == null || other == dead || other.State == HordeAgent.AgentState.Dying) continue;
                Vector3 to = other.transform.position - dead.transform.position;
                to.y = 0f;
                float dSq = to.sqrMagnitude;
                if (dSq >= rSq) continue;
                float k = data.BlastAt(Mathf.Sqrt(dSq), 1f);
                Vector3 dir = dSq > 0.0001f ? to.normalized : Vector3.forward;
                if (data.deathBlastKnockback > 0f)
                    other.Shove(dir, data.deathBlastKnockback * k, 0.25f * k);
                if (data.deathBlastDamage > 0f && other.Health.CanTakeDamage)
                    other.Health.TakeDamage(new DamageInfo(data.deathBlastDamage * data.deathBlastAllyScale * k,
                        DamageType.Explosion, other.transform.position + Vector3.up * 0.7f, dir, source));
            }

            if (player != null && playerHealth != null && playerHealth.CanTakeDamage)
            {
                Vector3 toP = player.position - dead.transform.position;
                float damage = data.BlastAt(toP.magnitude, data.deathBlastDamage * data.deathBlastPlayerScale);
                if (damage > 0f)
                    playerHealth.TakeDamage(new DamageInfo(damage, DamageType.Explosion,
                        player.position + Vector3.up, toP.normalized, dead.gameObject));
            }
            if (_siegeCollider != null && siegeHealth != null && siegeHealth.CanTakeDamage)
            {
                Vector3 pt = _siegeCollider.ClosestPointOnBounds(dead.transform.position);
                Vector3 toG = pt - dead.transform.position;
                toG.y = 0f;
                float damage = data.BlastAt(toG.magnitude, data.deathBlastGateDamage);
                if (damage > 0f)
                    siegeHealth.TakeDamage(new DamageInfo(damage, DamageType.Explosion, pt, toG.normalized, dead.gameObject));
            }

            // A barrel can synchronously kill another fiend. Keep each detonation's pending kegs separate.
            HashSet<ExplosiveBarrel> barrels = null;
            int n = Physics.OverlapSphereNonAlloc(center, r, _blastHits, blastBarrelMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _blastHits[i];
                if (c == null) continue;
                ExplosiveBarrel keg = c.GetComponentInParent<ExplosiveBarrel>();
                if (keg != null) (barrels ??= new HashSet<ExplosiveBarrel>()).Add(keg);
            }
            if (barrels == null) return;
            foreach (var keg in barrels)
                if (keg != null) keg.Explode(source);
        }

        private void Update()
        {
            if (_agents.Count == 0) return;
            float dt = Time.deltaTime;

            _hash.Clear();
            for (int i = 0; i < _agents.Count; i++) _hash.Insert(_agents[i].transform.position);

            bool playerAlive = playerHealth == null || playerHealth.IsAlive;
            Vector3 playerPos = player != null ? player.position : Vector3.zero;
            bool playerOnGround = player != null && Mathf.Abs(playerPos.y - groundHeight) <= playerReachableHeight;
            bool siegeAlive = siegeHealth != null && siegeHealth.IsAlive;

            // Attack slots: an agent in range takes a slot and keeps it while it stays engaged, so the
            // damage rate is capped by the front row, not by how many agents pile up behind it.
            int siegeAttackers = 0, playerAttackers = 0;
            for (int i = 0; i < _agents.Count; i++)
            {
                if (!_agents[i].HasAttackSlot) continue;
                if (_agents[i].AttackingPlayer) playerAttackers++; else siegeAttackers++;
            }

            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                HordeAgent a = _agents[i];
                if (a.State == HordeAgent.AgentState.Dying)
                {
                    if (UpdateDying(a, dt)) Remove(i);
                    continue;
                }

                Vector3 pos = a.transform.position;
                EnemyData data = a.Data;

                // --- Target choice with hysteresis
                // Chase only a player the swarm can actually walk to: straight-line distance alone would
                // pull agents outside a closed wall towards a player standing just behind it.
                float playerDist2 = (playerPos - pos).sqrMagnitude;
                bool playerReachable = flowFields.PlayerField.CostAt(pos) < FlowField.Unreachable;
                if (a.ChasingPlayer)
                    a.ChasingPlayer = playerAlive && playerOnGround && playerReachable && playerDist2 < data.loseAggroRadius * data.loseAggroRadius;
                else
                    a.ChasingPlayer = playerAlive && playerOnGround && playerReachable && playerDist2 < data.aggroRadius * data.aggroRadius;
                if (!siegeAlive && playerAlive && playerOnGround && playerReachable) a.ChasingPlayer = true;

                IDamageable target = a.ChasingPlayer ? playerHealth : siegeAlive ? siegeHealth : null;
                Vector3 targetPoint = a.ChasingPlayer ? playerPos
                    // Bounds, not Collider.ClosestPoint: the latter is unsupported on concave mesh
                    // colliders (ProBuilder geometry) and logs a warning per call.
                    : _siegeCollider != null ? _siegeCollider.ClosestPointOnBounds(pos) : pos;
                Vector3 toTarget = targetPoint - pos;
                toTarget.y = 0f;
                float distToTarget = toTarget.magnitude;
                // A blocked breath keeps walking around the wall instead of burning through it.
                bool breathBlocked = data.breathesFire && a.ChasingPlayer && distToTarget <= data.attackRange * 1.3f &&
                    Physics.Linecast(pos + Vector3.up * a.AimHeight, playerPos + Vector3.up, breathBlockers,
                        QueryTriggerInteraction.Ignore);
                if (a.Disguised && (distToTarget <= data.revealDistance ||
                    playerDist2 <= data.revealDistance * data.revealDistance || a.Health.Current < a.Health.Max))
                {
                    a.Reveal();
                    AgentRevealed?.Invoke(a);
                }

                if (a.HasAttackSlot && a.State != HordeAgent.AgentState.Attacking &&
                    (a.StunTimer > 0f || target == null || breathBlocked || a.AttackingPlayer != a.ChasingPlayer || distToTarget > data.attackRange * 1.3f))
                    ReleaseSlot(a, ref siegeAttackers, ref playerAttackers);

                a.AttackCooldown -= dt;
                a.FlashTimer = Mathf.Max(0f, a.FlashTimer - dt);
                if (a.SlowTimer > 0f) a.SlowTimer = Mathf.Max(0f, a.SlowTimer - dt);

                // --- Shove stagger: slide with the knock-back, no steering or attacking
                if (a.StunTimer > 0f)
                {
                    a.StunTimer -= dt;
                    a.Velocity = Vector3.MoveTowards(a.Velocity, Vector3.zero, data.acceleration * 0.6f * dt);
                }
                // --- Attack
                else if (a.State == HordeAgent.AgentState.Attacking)
                {
                    a.StateTimer += dt;
                    if (!a.AttackLanded && a.StateTimer >= data.attackWindup)
                    {
                        a.AttackLanded = true;
                        if (target != null && target.CanTakeDamage && !breathBlocked && a.AttackingPlayer == a.ChasingPlayer &&
                            distToTarget <= data.attackRange * 1.3f)
                        {
                            if (data.breathesFire)
                            {
                                a.BreatheFire(toTarget);
                                AgentBreathedFire?.Invoke(a);
                            }
                            target.TakeDamage(new DamageInfo(data.attackDamage * _damageMultiplier *
                                (a.ChasingPlayer ? 1f : data.siegeDamageScale),
                                data.breathesFire ? DamageType.Fire : DamageType.Melee, targetPoint,
                                toTarget.normalized, a.gameObject));
                        }
                    }
                    if (a.StateTimer >= data.attackWindup + 0.2f) a.State = HordeAgent.AgentState.Moving;
                    a.Velocity = Vector3.MoveTowards(a.Velocity, Vector3.zero, data.acceleration * dt);
                }
                else if (target != null && !breathBlocked && distToTarget <= data.attackRange && TryHoldSlot(a, ref siegeAttackers, ref playerAttackers))
                {
                    if (a.AttackCooldown <= 0f)
                    {
                        a.State = HordeAgent.AgentState.Attacking;
                        a.StateTimer = 0f;
                        a.AttackLanded = false;
                        a.AttackCooldown = data.attackCooldown;
                    }
                    a.Velocity = Vector3.MoveTowards(a.Velocity, Vector3.zero, data.acceleration * dt);
                }
                else if (target != null && !breathBlocked && distToTarget <= data.attackRange)
                {
                    // No free slot: hold position but keep jostling so the crowd spreads out behind the front row.
                    Vector3 separation = _hash.Separation(i, data.radius * 2f) * data.separationStrength;
                    a.Velocity = Vector3.MoveTowards(a.Velocity, Vector3.ClampMagnitude(separation, a.Speed * _speedMultiplier * 0.5f), data.acceleration * dt);
                }
                else
                {
                    // --- Steering: flow field + separation
                    FlowField field = a.ChasingPlayer ? flowFields.PlayerField : flowFields.SiegeField;
                    Vector3 flow = field.DirectionAt(pos);
                    if (flow == Vector3.zero && distToTarget > 0.01f) flow = toTarget / distToTarget; // at goal cell
                    Vector3 separation = _hash.Separation(i, data.radius * 2f) * data.separationStrength;
                    float moveSpeed = a.Speed * _speedMultiplier * a.SlowFactor;
                    if (a.Disguised) moveSpeed *= data.disguisedSpeed;
                    else if (a.ChasingPlayer) moveSpeed *= data.pursuitSpeedScale;
                    Vector3 desired = flow * moveSpeed + separation;
                    a.Velocity = Vector3.MoveTowards(a.Velocity, Vector3.ClampMagnitude(desired, moveSpeed * 1.3f), data.acceleration * dt);
                }

                // --- Move with wall sliding against blocked grid cells
                Vector3 next = pos + a.Velocity * dt;
                if (!IsWalkable(next))
                {
                    Vector3 slideX = new Vector3(next.x, pos.y, pos.z);
                    Vector3 slideZ = new Vector3(pos.x, pos.y, next.z);
                    if (IsWalkable(slideX)) next = slideX;
                    else if (IsWalkable(slideZ)) next = slideZ;
                    else next = pos;
                }
                next.y = groundHeight;
                Vector3 moved = next - pos; moved.y = 0f;
                a.transform.position = next;

                // --- Animation. The walk cycle follows how far the agent really moved, not how fast it
                // wants to go: agents pressed against the crowd stand still instead of walking on the spot.
                float flash = a.FlashTimer > 0f ? 1f : 0f;
                float eyeBoost = Emboldened ? 2.15f : 1f;
                a.MovedSpeed = Mathf.Lerp(a.MovedSpeed, moved.magnitude / Mathf.Max(dt, 0.0001f), 1f - Mathf.Exp(-10f * dt));
                if (a.State == HordeAgent.AgentState.Attacking)
                {
                    if (data.breathesFire) eyeBoost *= 1f + 2f * Mathf.Clamp01(a.StateTimer / Mathf.Max(.01f, data.attackWindup));
                    a.AnimTime = a.StateTimer;
                    a.SetVisuals(PickFrame(data.attackFrames, a.AnimTime, data.attackFrames.Length / Mathf.Max(0.05f, data.attackWindup + 0.2f)), flash, 0f, eyeBoost);
                }
                else
                {
                    float ratio = Mathf.Clamp01(a.MovedSpeed / Mathf.Max(0.01f, a.Speed * _speedMultiplier));
                    if (ratio < standStillRatio)
                        a.SetVisuals(data.walkFrames.Length > 0 ? data.walkFrames[0] : 0, flash, 0f, eyeBoost);
                    else
                    {
                        a.AnimTime += dt * ratio; // phase advances with speed: no frame jumps when it changes
                        a.SetVisuals(PickFrame(data.walkFrames, a.AnimTime, data.walkFps), flash, 0f, eyeBoost);
                    }
                }
            }
        }

        private bool TryHoldSlot(HordeAgent a, ref int siegeAttackers, ref int playerAttackers)
        {
            if (a.HasAttackSlot) return a.AttackingPlayer == a.ChasingPlayer;
            if (a.ChasingPlayer ? playerAttackers >= playerAttackSlots : siegeAttackers >= siegeAttackSlots) return false;
            a.HasAttackSlot = true;
            a.AttackingPlayer = a.ChasingPlayer;
            if (a.ChasingPlayer) playerAttackers++; else siegeAttackers++;
            return true;
        }

        private static void ReleaseSlot(HordeAgent a, ref int siegeAttackers, ref int playerAttackers)
        {
            a.HasAttackSlot = false;
            if (a.AttackingPlayer) playerAttackers--; else siegeAttackers--;
        }

        private bool UpdateDying(HordeAgent a, float dt)
        {
            a.StateTimer += dt;
            float t = a.StateTimer / a.Data.deathDuration;
            float dissolve = a.BurnedBySunlight ? Mathf.Clamp01(t * 1.15f) : Mathf.InverseLerp(0.32f, 1f, t);
            float eyeBoost = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t * 2.5f));
            a.SetVisuals(PickFrame(a.Data.deathFrames, t, a.Data.deathFrames.Length, loop: false), Mathf.Clamp01(1f - t * 4f), dissolve, eyeBoost);
            if (!a.BurnedBySunlight && t > 0.72f) a.transform.position += Vector3.down * (dt * 0.75f);
            return t >= 1f;
        }

        private void Remove(int index)
        {
            HordeAgent a = _agents[index];
            a.Killed -= OnAgentKilled;
            int last = _agents.Count - 1;
            _agents[index] = _agents[last];
            _agents.RemoveAt(last);
            a.Pooled.Release();
        }

        /// <summary>Kills every living agent with the given damage type; they play their death animation.</summary>
        public void KillAll(DamageType type)
        {
            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                HordeAgent a = _agents[i];
                if (a.State == HordeAgent.AgentState.Dying) continue;
                Vector3 p = a.transform.position;
                a.Health.TakeDamage(new DamageInfo(a.Health.Current, type, p, Vector3.up, gameObject));
            }
        }

        /// <summary>Instantly removes every agent (restart, debug).</summary>
        public void DespawnAll()
        {
            for (int i = _agents.Count - 1; i >= 0; i--) Remove(i);
            AliveCount = 0;
        }

        private bool IsWalkable(Vector3 position)
        {
            int cell = flowFields.Grid.WorldToIndex(position);
            return cell >= 0 && flowFields.Grid.IsWalkable(cell);
        }

        private static float PickFrame(int[] frames, float time, float fps, bool loop = true)
        {
            if (frames == null || frames.Length == 0) return 0f;
            int f = Mathf.FloorToInt(time * fps);
            f = loop ? f % frames.Length : Mathf.Min(f, frames.Length - 1);
            return frames[Mathf.Max(0, f)];
        }
    }
}

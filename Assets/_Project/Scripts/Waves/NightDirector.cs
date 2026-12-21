using System.Collections.Generic;
using SonKandil.AI.Agents;
using SonKandil.AI.Horde;
using SonKandil.AI.Agents.Tepegoz;
using SonKandil.Combat;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using SonKandil.Economy;
using UnityEngine;

using SonKandil.Core.Omens;

namespace SonKandil.Waves
{
    /// <summary>
    /// Runs a night while the game is in the Night state: spawns the night's groups on a schedule
    /// (scaled by the kandil level), counts down to dawn, and ends the night either at dawn (the
    /// remaining swarm burns) or early when everything is dead (bonus gold for the time left).
    /// Every kill adds that enemy's gold; the total is paid into the wallet at dawn, so fighting
    /// pays more than hiding until sunrise. It never changes the game state itself: it raises
    /// "night completed" / "run won".
    /// </summary>
    public sealed class NightDirector : MonoBehaviour
    {
        [SerializeField] private RunData run;
        [SerializeField] private Kandil kandil;
        [SerializeField] private HordeManager horde;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0)] private float spawnRadius = 4f;
        [Tooltip("Entry/patrol points and player anchor handed to elite enemies.")]
        [SerializeField] private EliteSceneContext eliteContext;
        [SerializeField] private GoldWallet wallet;
        [Tooltip("Kill gold is multiplied by this while the Al karısı has blown the kandil out.")]
        [SerializeField, Range(0, 1)] private float snuffedGoldFactor = 0.5f;

        [Header("Channels")]
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private VoidEventChannel nightCompleted;
        [SerializeField] private VoidEventChannel runWon;
        [SerializeField] private NightResultEventChannel nightResult;
        [SerializeField] private NightProgressEventChannel nightProgress;
        [Tooltip("Announces the night's omen at nightfall and clears it when the night ends.")]
        [SerializeField] private OmenEventChannel omenChannel;
        [Tooltip("Optional test hook: runs the clock out so dawn arrives the normal way.")]
        [SerializeField] private VoidEventChannel skipToDawn;

        private struct ScheduledSpawn
        {
            public float Time;
            public NightData.SpawnGroup Group;
            public int Approach;
        }

        private readonly List<ScheduledSpawn> _schedule = new();
        private readonly List<IEliteAgent> _elites = new();
        private readonly HashSet<IEliteAgent> _countedElites = new();
        private readonly List<NightData.EliteSpawn> _eliteSchedule = new();
        private int _nextElite, _giants;
        private bool _twins;
        private NightData _night;
        private RunData.KandilLevel _level;
        private int _nightIndex;
        private bool _endless;
        private float _swarmMultiplier, _healthMultiplier;
        private int _nextSpawn;
        private float _elapsed;
        private int _kills;
        private float _killGold; // before the kandil multiplier; fractional while the kandil is out
        private bool _running;
        private NightProgress _lastProgress;

        public bool Running => _running;
        public IReadOnlyList<IEliteAgent> Elites => _elites;
        public float SecondsLeft => _night != null ? Mathf.Max(0f, _night.duration - _elapsed) : 0f;

        private void OnEnable()
        {
            stateChannel.Raised += OnStateChanged;
            horde.AgentKilled += OnAgentKilled;
            TepegozBrain.AnyEnraged += OnGiantEnraged;
            if (skipToDawn != null) skipToDawn.Raised += OnSkipToDawn;
        }

        private void OnDisable()
        {
            stateChannel.Raised -= OnStateChanged;
            horde.AgentKilled -= OnAgentKilled;
            TepegozBrain.AnyEnraged -= OnGiantEnraged;
            if (skipToDawn != null) skipToDawn.Raised -= OnSkipToDawn;
        }

        private void OnGiantEnraged(TepegozBrain giant)
        {
            if (!_running || _night == null || _night.groups == null || _night.groups.Length == 0 || giant == null) return;
            int count = giant.Data != null ? giant.Data.enrageReinforcements : 0;
            if (count <= 0) return;
            // Call a swift reinforcement burst from the night's active archetype groups.
            for (int i = 0; i < count; i++)
            {
                NightData.SpawnGroup group = _night.groups[i % _night.groups.Length];
                SpawnOne(group);
            }
            PublishProgress();
        }

        private void OnSkipToDawn()
        {
            if (_running && _night != null) _elapsed = Mathf.Max(_elapsed, _night.duration);
        }

        private void OnStateChanged(GameStateChange change)
        {
            if (change.Paused || change.Previous == change.Current) return;
            if (change.Current == GameState.Night) BeginNight(change.NightIndex, change.Endless);
            else
            {
                _running = false; // Lose, Win, etc.: stop spawning, leave the swarm as it is
                if (omenChannel != null && omenChannel.Current != null) omenChannel.Send(omenChannel.Current, OmenSignalType.End);
            }
        }

        private void BeginNight(int index, bool endless)
        {
            if (run == null || run.nights.Length == 0) { Debug.LogError("NightDirector: RunData has no nights.", this); return; }
            _nightIndex = index;
            _endless = endless;
            _night = run.nights[run.TemplateIndex(index, endless)];
            int cycle = run.RepeatCycle(index, endless);
            _swarmMultiplier = run.SwarmMultiplier(cycle);
            _healthMultiplier = run.HealthMultiplier(cycle);
            _level = run.GetLevel(kandil != null ? kandil.SelectedLevel : run.defaultKandilLevel);
            _elapsed = 0f;
            _kills = 0;
            _killGold = 0f;
            _nextSpawn = 0;
            _nextElite = 0;
            _elites.Clear();
            _countedElites.Clear();
            BuildSchedule();
            _running = true;
            _lastProgress = default;
            PublishProgress();
            if (omenChannel != null) omenChannel.Send(_night.omen, OmenSignalType.Begin);
        }

        /// <summary>Every enemy gets a spawn time up front; Update just walks the sorted list.</summary>
        private void BuildSchedule()
        {
            _eliteSchedule.Clear();
            _eliteSchedule.AddRange(_night.elites);
            _giants = 0;
            _twins = run.HasTwinGiants(_nightIndex, _endless);
            if (_twins)
            {
                foreach (var entry in _night.elites)
                {
                    if (!entry.prefab || !entry.prefab.TryGetComponent<TepegozBrain>(out _)) continue;
                    _eliteSchedule.Add(new NightData.EliteSpawn
                    {
                        prefab = entry.prefab,
                        time = Mathf.Max(entry.time, run.secondArrival * _night.duration)
                    });
                    _eliteSchedule.Sort((a, b) => a.time.CompareTo(b.time));
                    break;
                }
            }
            _schedule.Clear();
            for (int g = 0; g < _night.groups.Length; g++)
            {
                NightData.SpawnGroup group = _night.groups[g];
                int count = Mathf.RoundToInt(group.count * _level.enemyMultiplier * _swarmMultiplier);
                for (int k = 0; k < count; k++)
                {
                    float t = group.startTime + (count > 1 ? group.spreadDuration * k / (count - 1) : 0f);
                    _schedule.Add(new ScheduledSpawn { Time = t, Group = group, Approach = -1 });
                }
            }
            int columns = run.ColumnCount(_nightIndex, _endless);
            for (int c = 0; c < columns && spawnPoints.Length > 0; c++)
            {
                float phase = columns == 1 ? .5f : c / (columns - 1f);
                float time = _night.duration * Mathf.Lerp(run.firstColumn, run.lastColumn, phase);
                int approach = (c + _nightIndex) % spawnPoints.Length;
                foreach (var group in run.column)
                {
                    int count = Mathf.RoundToInt(group.count * _level.enemyMultiplier);
                    for (int k = 0; k < count && time < _night.duration; k++)
                    {
                        _schedule.Add(new ScheduledSpawn { Time = time, Group = group, Approach = approach });
                        time += run.columnSpacing;
                    }
                }
            }
            _schedule.Sort((a, b) => a.Time.CompareTo(b.Time));
        }

        private void Update()
        {
            if (!_running || Time.deltaTime <= 0) return;
            _elapsed += Time.deltaTime;

            while (_nextSpawn < _schedule.Count && _schedule[_nextSpawn].Time <= _elapsed)
            {
                ScheduledSpawn spawn = _schedule[_nextSpawn++];
                SpawnOne(spawn.Group, spawn.Approach);
            }

            while (_nextElite < _eliteSchedule.Count && _eliteSchedule[_nextElite].time <= _elapsed)
                SpawnElite(_eliteSchedule[_nextElite++]);

            bool allSpawned = _nextSpawn >= _schedule.Count && _nextElite >= _eliteSchedule.Count;
            if (_elapsed >= _night.duration) EndNight(early: false);
            else if (allSpawned && horde.AliveCount == 0 && AliveElites() == 0) EndNight(early: true);
            else PublishProgress();
        }

        private void SpawnOne(in NightData.SpawnGroup group, int approach = -1)
        {
            if (spawnPoints.Length == 0 || group.prefab == null || group.enemy == null) return;
            int index = approach >= 0 ? approach : group.spawnPoints != null && group.spawnPoints.Length > 0
                ? group.spawnPoints[Random.Range(0, group.spawnPoints.Length)]
                : Random.Range(0, spawnPoints.Length);
            Transform p = spawnPoints[Mathf.Clamp(index, 0, spawnPoints.Length - 1)];
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            var agent = horde.Spawn(group.prefab, group.enemy, p.position + new Vector3(offset.x, 0f, offset.y));
            if (_healthMultiplier > 1f && agent != null) agent.Health.SetMax(group.enemy.maxHealth * _healthMultiplier);
        }

        private void SpawnElite(in NightData.EliteSpawn spawn)
        {
            if (spawn.prefab == null || eliteContext == null) return;
            GameObject go = Instantiate(spawn.prefab, eliteContext.RandomEntry().position, Quaternion.identity);
            if (!go.TryGetComponent(out IEliteAgent elite)) { Destroy(go); return; }
            elite.Health.Died += OnEliteDied;
            elite.Initialise(eliteContext);
            if (_healthMultiplier > 1f) elite.Health.SetMax(elite.Health.Max * _healthMultiplier);
            if (_twins && elite is TepegozBrain giant)
            {
                Vector3 side = _giants++ == 0 ? Vector3.left : Vector3.right;
                giant.SetGateOffset(side * (.5f * run.gateSeparation));
                // The original warp remains valid if the lateral point is off the mesh.
                giant.Motor.Warp(giant.transform.position + side * (.5f * run.approachSeparation), 2f);
            }
            _elites.Add(elite);
        }

        private void OnEliteDied(DamageInfo info)
        {
            if (!_running || info.Type == DamageType.Sunlight) return;
            // Died does not say which elite: the one that just died is the one with no health left.
            foreach (IEliteAgent e in _elites)
                if (e.Health != null && !e.Health.IsAlive && _countedElites.Add(e)) { CountKill(e.GoldReward); return; }
        }

        private void CountKill(int gold)
        {
            _kills++;
            _killGold += kandil != null && kandil.IsSnuffed ? gold * snuffedGoldFactor : gold; // rounded only in the total
        }

        private int KillGoldNow => Mathf.RoundToInt(_killGold * _level.rewardMultiplier * (wallet != null ? wallet.KillGoldMultiplier : 1f));

        private int AliveElites()
        {
            int n = 0;
            foreach (IEliteAgent e in _elites) if (e.Health != null && e.Health.IsAlive) n++;
            return n;
        }

        private void OnAgentKilled(HordeAgent agent, DamageInfo info)
        {
            if (_running && info.Type != DamageType.Sunlight) CountKill(agent.Data != null ? agent.Data.goldReward : 0);
        }

        private void EndNight(bool early)
        {
            _running = false;
            float secondsLeft = SecondsLeft;
            if (!early)
            {
                horde.KillAll(DamageType.Sunlight); // dawn: the rest of the swarm burns
                foreach (IEliteAgent e in _elites) if (e.Health != null && e.Health.IsAlive) e.BurnAtDawn();
            }
            foreach (IEliteAgent e in _elites) if (e.Health != null) e.Health.Died -= OnEliteDied;

            int baseGold = Mathf.RoundToInt(_night.baseGold * _level.rewardMultiplier);
            int bonus = early ? Mathf.RoundToInt(secondsLeft * _night.earlyFinishGoldPerSecond * _level.rewardMultiplier) : 0;
            var result = new NightResult(_nightIndex, _level.displayName, _kills, early, secondsLeft, baseGold, KillGoldNow, bonus);
            if (wallet != null) wallet.Add(result.TotalGold);
            nightResult.Raise(result);

            bool last = !_endless && _nightIndex >= run.nights.Length - 1;
            if (last) runWon.Raise();
            else nightCompleted.Raise();
        }

        private void PublishProgress()
        {
            var p = new NightProgress(_nightIndex, _endless ? 0 : run.nights.Length, Mathf.CeilToInt(SecondsLeft), horde.AliveCount + AliveElites(),
                _schedule.Count - _nextSpawn + _eliteSchedule.Count - _nextElite, KillGoldNow,
                kandil != null && kandil.IsSnuffed);
            if (p.SameAs(_lastProgress)) return;
            _lastProgress = p;
            if (nightProgress != null) nightProgress.Raise(p);
        }
    }
}

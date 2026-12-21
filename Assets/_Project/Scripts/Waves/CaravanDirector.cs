using System.Collections.Generic;
using SonKandil.AI.Agents.Traveler;
using SonKandil.Core.Events;
using SonKandil.Core.GameFlow;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Waves
{
    public sealed class CaravanDirector : MonoBehaviour
    {
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private CaravanSchedule schedule;
        [SerializeField] private TravelerSceneContext context;
        [SerializeField] private TravelerBrain prefab;
        [SerializeField] private Kandil kandil;
        [SerializeField] private RunData run;
        [SerializeField] private TravelerEventChannel travelerArrived, travelerRescued, travelerLost;
        [SerializeField] private ProfileEventChannel profileRescued;
        [Tooltip("Raised when a named traveler is lost a second time: they never come again.")]
        [SerializeField] private ProfileEventChannel profileLostForGood;
        [Tooltip("A named traveler lost once sets out again the next night, this many seconds after nightfall.")]
        [SerializeField, Min(0f)] private float retryDelaySeconds = 8f;
        [SerializeField] private IntEventChannel arrivedCount, rescuedCount, lostCount;
        [SerializeField] private CourtyardWalk courtyardWalk = new();

        private readonly List<TravelerBrain> _active = new();
        private readonly List<CaravanSchedule.Entry> _queue = new();
        // Named travelers appear once per run. A first loss earns one more attempt the next night
        // (_retry); a traveler the night ended before could set out also waits there.
        private readonly HashSet<TravelerProfile> _seen = new();
        private readonly HashSet<TravelerProfile> _lostOnce = new();
        private readonly List<TravelerProfile> _retry = new();
        private int _index;
        private float _start;
        private bool _running;
        public int Arrived { get; private set; }
        public int Rescued { get; private set; }
        public int Lost { get; private set; }

        private void OnEnable()
        {
            if (stateChannel != null) stateChannel.Raised += OnState;
        }

        private void OnDisable()
        {
            if (stateChannel != null) stateChannel.Raised -= OnState;
            courtyardWalk.Close();
            Clear();
        }

        private void OnState(GameStateChange change)
        {
            if (change.Paused || change.Previous == change.Current) return;
            _running = false;
            courtyardWalk.Close(change.Current == GameState.MainMenu || change.Previous is GameState.Boot or GameState.MainMenu);
            switch (change.Current)
            {
                case GameState.Prep:
                    Sunrise(); // anyone still inside but short of a shelter slot made it
                    Clear();
                    if (change.Previous is GameState.MainMenu or GameState.Boot)
                    {
                        _seen.Clear();
                        _lostOnce.Clear();
                        _retry.Clear();
                        Arrived = Rescued = Lost = 0;
                        if (arrivedCount != null) arrivedCount.Raise(0);
                        if (rescuedCount != null) rescuedCount.Raise(0);
                        if (lostCount != null) lostCount.Raise(0);
                    }
                    else courtyardWalk.Open(prefab, change.NightIndex);
                    break;
                case GameState.Night:
                    Begin(change);
                    break;
                case GameState.Dawn:
                    KeepUnspawned();
                    foreach (TravelerBrain t in _active)
                    {
                        // Sheltered ones are already counted; inside but short of a slot still made it.
                        if (t == null || !t.isActiveAndEnabled || t.IsSheltered) continue;
                        if (!t.IsInside && schedule.walkHomeAtDawn) t.WalkHome();
                        else t.ArriveAtDawn();
                    }
                    break;
                case GameState.Win:
                    Sunrise(); // the last night also ends at sunrise
                    Clear();
                    break;
                case GameState.Lose:
                case GameState.MainMenu:
                    Clear();
                    break;
            }
        }

        private void Begin(GameStateChange change)
        {
            if (schedule == null || prefab == null || prefab.Data == null || context == null ||
                context.spawnPoints == null || context.spawnPoints.Length == 0)
            {
                Debug.LogError("CaravanDirector: missing schedule, prefab, data or spawn points.", this);
                return;
            }
            _queue.Clear();
            int night = change.NightIndex;
            if (run != null && run.nights != null && run.nights.Length > 0) night = run.TemplateIndex(night, change.Endless);
            if (schedule.nights != null && night >= 0 && night < schedule.nights.Length)
            {
                var entries = schedule.nights[night].travelers;
                if (entries != null)
                    foreach (var entry in entries)
                        if (Anonymous(entry.profile) || _seen.Add(entry.profile)) _queue.Add(entry);
            }
            for (int i = 0; i < _retry.Count; i++)
                _queue.Add(new CaravanSchedule.Entry
                {
                    profile = _retry[i],
                    seconds = retryDelaySeconds,
                    spawnIndex = i % context.spawnPoints.Length
                });
            int level = kandil != null ? kandil.SelectedLevel : 0;
            int[] counts = schedule.extraByLevel;
            int extras = counts != null && counts.Length > 0 ? counts[Mathf.Clamp(level, 0, counts.Length - 1)] : 0;
            for (int i = 0; i < extras; i++)
                _queue.Add(new CaravanSchedule.Entry
                {
                    profile = schedule.anonymousProfile,
                    seconds = schedule.firstExtraSeconds + i * schedule.extraSpacing,
                    spawnIndex = i % context.spawnPoints.Length
                });
            _queue.Sort((a, b) => a.seconds.CompareTo(b.seconds));
            _index = 0;
            _start = Time.time;
            _running = true;
        }

        private void Update()
        {
            if (courtyardWalk.Active) courtyardWalk.Tick(context && context.player ? context.player.Value : null);
            if (!_running || Time.deltaTime <= 0f) return;
            while (_running && _index < _queue.Count && Time.time - _start >= _queue[_index].seconds)
                Spawn(_queue[_index++]);
        }

        private bool Anonymous(TravelerProfile profile) =>
            profile == null || profile.anonymous || profile == schedule.anonymousProfile;

        private void Spawn(CaravanSchedule.Entry entry)
        {
            Transform[] points = context.spawnPoints;
            for (int i = 0; i < points.Length; i++)
            {
                Transform point = points[(Mathf.Clamp(entry.spawnIndex, 0, points.Length - 1) + i) % points.Length];
                if (point == null || !NavMesh.SamplePosition(point.position, out NavMeshHit hit,
                    prefab.Data.sampleRadius, NavMesh.AllAreas)) continue;
                _retry.Remove(entry.profile);
                TravelerBrain t = Instantiate(prefab, hit.position, point.rotation);
                t.gameObject.SetActive(true);
                _active.Add(t);
                t.Finished += OnFinished;
                t.Initialise(context, entry.profile, Anonymous(entry.profile));
                Arrived++;
                if (arrivedCount != null) arrivedCount.Raise(Arrived);
                if (travelerArrived != null) travelerArrived.Raise(t);
                return;
            }
            RetryUnspawned(entry.profile);
            Debug.LogWarning("CaravanDirector: no valid spawn point on the navigation mesh.", this);
        }

        private void OnFinished(TravelerBrain t, bool rescued)
        {
            t.Finished -= OnFinished;
            if (rescued)
            {
                courtyardWalk.Remember(t);
                Rescued++;
                if (rescuedCount != null) rescuedCount.Raise(Rescued);
                if (travelerRescued != null) travelerRescued.Raise(t);
                if (profileRescued != null && !t.IsAnonymous)
                    profileRescued.Raise(t.Profile);
            }
            else
            {
                Lost++;
                if (lostCount != null) lostCount.Raise(Lost);
                if (travelerLost != null) travelerLost.Raise(t);
                if (t.IsAnonymous) return;
                if (_lostOnce.Add(t.Profile)) _retry.Add(t.Profile);
                else if (profileLostForGood != null) profileLostForGood.Raise(t.Profile);
            }
        }

        /// <summary>Named travelers the night ended before could set out try again the next night.</summary>
        private void KeepUnspawned()
        {
            for (int i = _index; i < _queue.Count; i++)
                RetryUnspawned(_queue[i].profile);
            _index = _queue.Count;
        }

        private void RetryUnspawned(TravelerProfile profile)
        {
            if (!Anonymous(profile) && !_retry.Contains(profile)) _retry.Add(profile);
        }

        /// <summary>Every traveler still out there and alive counts as rescued (no-op for finished ones).</summary>
        private void Sunrise()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                TravelerBrain t = _active[i];
                if (t != null && t.isActiveAndEnabled) t.ArriveAtDawn();
            }
        }

        private void Clear()
        {
            _running = false;
            foreach (TravelerBrain t in _active)
            {
                if (t == null) continue;
                t.Finished -= OnFinished;
                t.gameObject.SetActive(false);
                Destroy(t.gameObject);
            }
            _active.Clear();
        }
    }
}

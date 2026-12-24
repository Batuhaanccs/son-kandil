using System;
using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The lights of everyone who was lost. A freed one rises, finds the watchman and circles around him from
    /// then on; at the end each of them flies up into the world tree and stays there as a lamp.
    /// Positions are written straight into one particle system.
    /// </summary>
    public sealed class SoulFlock : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [Tooltip("The crowd whose creatures are lost ones too.")]
        [SerializeField] private Encounter crowd;
        [Tooltip("Everyone who can be found in this chapter.")]
        [SerializeField, Min(0)] private int total;
        [SerializeField] private ParticleSystem lights;
        [SerializeField, Min(1)] private int most = 120;
        [Tooltip("Names that come back to them, in the order in which they are freed.")]
        [SerializeField] private string[] names = Array.Empty<string>();

        [Header("Around the watchman")]
        [SerializeField] private Vector2 distance = new(3.2f, 8f), height = new(1.7f, 4.6f), size = new(.34f, .52f);
        [SerializeField, Min(0)] private float circling = .22f, pull = 2.4f, fastest = 24f;
        [SerializeField, Min(0)] private float riseSeconds = 1.3f;
        [SerializeField] private Gradient tone = new();
        [Tooltip("The flame it becomes in its lamp.")]
        [SerializeField] private Color home = new(1f, .56f, .16f);
        [SerializeField, Min(.1f)] private float homeSize = 2f;

        private enum Way { Rising, Following, Homing, Home }
        private struct Soul
        {
            public Way Way;
            public Vector3 At, Speed;
            public float Phase, Far, High, Size, Age;
            public int Lamp;
            public bool FromFight;
        }

        private readonly List<Soul> _souls = new();
        private ParticleSystem.Particle[] _drawn;
        private Vector3[] _lamps = Array.Empty<Vector3>();

        private bool _settled, _fought;

        public int Count => _souls.Count;
        /// <summary>A soul has reached this lamp of the tree.</summary>
        public event Action<int> CameHome;

        private void Awake()
        {
            _drawn = new ParticleSystem.Particle[most];
            lights.Pause();
        }

        private void OnEnable()
        {
            context.FiendDied += OnFiendDied;
            crowd.Prepared += OnCrowdPrepared;
            crowd.Began += OnCrowdBegan;
            director.Risen += OnRisen;
            crowd.Won += OnCrowdWon;
        }

        private void OnDisable()
        {
            context.FiendDied -= OnFiendDied;
            crowd.Prepared -= OnCrowdPrepared;
            crowd.Began -= OnCrowdBegan;
            director.Risen -= OnRisen;
            crowd.Won -= OnCrowdWon;
        }

        private void Start() => director.CountFreed(0, total);

        private void OnFiendDied(Fiend fiend)
        {
            if ((_settled || crowd.Started && !crowd.Cleared) && Count < total) Join(fiend.Muzzle, true);
        }

        private void OnCrowdBegan(Encounter e) => _fought = true;

        // Whoever wakes beyond the place where the fight begins would never meet it again.
        private void OnRisen()
        {
            if (_fought && !crowd.Cleared && context.Player.position.z < crowd.transform.position.z) crowd.Begin();
        }

        // The fight starts over: those it had freed are lost again.
        private void OnCrowdPrepared(Encounter e)
        {
            if (!e.Cleared && _souls.RemoveAll(s => s.FromFight) > 0) director.CountFreed(Count, total);
        }

        // Nobody can lose them any more.
        private void OnCrowdWon(Encounter e)
        {
            for (int i = 0; i < _souls.Count; i++)
            {
                Soul s = _souls[i];
                s.FromFight = false;
                _souls[i] = s;
            }
        }

        /// <summary>From here on the morning frees them, not the watchman: they come, but they no longer count.</summary>
        public void Settle() => _settled = true;

        public void Join(Vector3 at, bool fromFight = false)
        {
            if (_souls.Count >= most) return;
            string called = names.Length > 0 ? names[_souls.Count % names.Length] : "";
            _souls.Add(new Soul
            {
                Way = Way.Rising, At = at, Speed = Vector3.up * .6f, Phase = _souls.Count * 2.399f, // the golden angle keeps them apart
                Far = UnityEngine.Random.Range(distance.x, distance.y), High = UnityEngine.Random.Range(height.x, height.y),
                Size = UnityEngine.Random.Range(size.x, size.y), Lamp = -1, FromFight = fromFight
            });
            if (_settled) return;
            director.Note(called + "   <color=#FFC46B>" + Count + " / " + total + "</color>");
            director.CountFreed(Count, total);
        }

        /// <summary>Sends the next one that still follows to a lamp. False when nobody is left.</summary>
        public bool SendHome(int lamp, Vector3 place)
        {
            if (_lamps.Length <= lamp) Array.Resize(ref _lamps, lamp + 1);
            _lamps[lamp] = place;
            for (int i = 0; i < _souls.Count; i++)
            {
                Soul s = _souls[i];
                if (s.Way is Way.Homing or Way.Home) continue;
                s.Way = Way.Homing;
                s.Lamp = lamp;
                s.Age = 0f;
                _souls[i] = s;
                return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 middle = context.Player.position, eye = middle + Vector3.up * 1.6f;
            for (int i = 0; i < _souls.Count; i++)
            {
                Soul s = _souls[i];
                s.Age += dt;
                Vector3 goal;
                float strength = pull;
                switch (s.Way)
                {
                    case Way.Rising:
                        goal = s.At + Vector3.up * 1.6f;
                        strength = .8f;
                        if (s.Age > riseSeconds) s.Way = Way.Following;
                        break;
                    case Way.Following:
                        float turn = s.Phase + Time.time * circling * (i % 2 == 0 ? 1f : -1f);
                        goal = middle + new Vector3(Mathf.Cos(turn) * s.Far, s.High + Mathf.Sin(Time.time * .9f + s.Phase) * .45f, Mathf.Sin(turn) * s.Far);
                        break;
                    default:
                        goal = _lamps[s.Lamp];
                        strength = pull * Mathf.Lerp(.35f, 1.5f, s.Age / 2.2f);
                        break;
                }
                if (s.Way == Way.Home) s.At = goal;
                else
                {
                    Vector3 wish = Vector3.ClampMagnitude((goal - s.At) * strength, fastest);
                    s.Speed = Vector3.Lerp(s.Speed, wish, 1f - Mathf.Exp(-3f * dt));
                    s.At += s.Speed * dt;
                    if (s.Way == Way.Homing && (goal - s.At).sqrMagnitude < .5f)
                    {
                        s.Way = Way.Home;
                        CameHome?.Invoke(s.Lamp);
                    }
                }
                _souls[i] = s;

                float beat = .85f + .15f * Mathf.Sin(Time.time * 7f + s.Phase * 3f);
                Color c = s.Way == Way.Home ? home : tone.Evaluate(Mathf.Repeat(s.Phase, 1f));
                c.a = Mathf.Clamp01(s.Age * 2f + (s.Way == Way.Rising ? 0f : 1f)) * Mathf.InverseLerp(.9f, 2.4f, Vector3.Distance(s.At, eye)); // never right in his eyes
                _drawn[i].position = s.At;
                _drawn[i].velocity = Vector3.zero;
                _drawn[i].startSize = s.Size * beat * (s.Way == Way.Home ? homeSize : 1f);
                _drawn[i].startColor = c;
                _drawn[i].startLifetime = 2f;
                _drawn[i].remainingLifetime = 1f;
                _drawn[i].randomSeed = (uint)(i + 1);
            }
            lights.SetParticles(_drawn, _souls.Count);
        }
    }
}

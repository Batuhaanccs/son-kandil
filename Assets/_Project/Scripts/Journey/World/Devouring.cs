using System;
using System.Collections;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Player;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The underworld burns away from its far end: a ragged line moves along world Z, the shaders drop
    /// everything beyond it, lights go out as it passes and whoever it reaches burns.
    /// </summary>
    public sealed class Devouring : MonoBehaviour
    {
        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField] private AudioSource roar;
        [Tooltip("Burning flakes that fly up along the line, and the light it throws ahead.")]
        [SerializeField] private ParticleSystem flakes;
        [SerializeField] private Light blaze;
        [SerializeField, Min(0)] private float blazePower = 90f;
        [Tooltip("Lights, fires, murals: switched off when the line reaches them.")]
        [SerializeField] private GameObject[] swallowed = Array.Empty<GameObject>();
        [Tooltip("Pieces of the level: no longer drawn once nothing of them is left.")]
        [SerializeField] private Renderer[] stone = Array.Empty<Renderer>();
        [SerializeField, Range(0, 1)] private float roarVolume = .9f;

        [Header("Whoever is caught")]
        [SerializeField, Min(0)] private float damage = 13f;
        [SerializeField, Min(.05f)] private float every = .4f;
        [SerializeField, Min(0)] private float push = 9f;
        [Tooltip("The fire bites this many metres before the line itself.")]
        [SerializeField] private float reach = 1.5f;

        private const string Keyword = "_DEVOUR";
        private static readonly int FrontId = Shader.PropertyToID("_DevourFront");
        private readonly List<Fiend> _caught = new();
        private float[] _places, _ends;
        private bool[] _taken, _hidden; // only what the fire put out may come back after a fall
        private float _next, _nextRumble, _loud;

        /// <summary>World Z of the line. Everything beyond it is gone.</summary>
        public float Front { get; private set; }
        public bool IsBurning { get; private set; }

        private void Awake()
        {
            _places = Array.ConvertAll(swallowed, g => g.transform.position.z);
            _ends = Array.ConvertAll(stone, r => r.bounds.min.z);
            _taken = new bool[swallowed.Length];
            _hidden = new bool[stone.Length];
        }

        // The first sight of a burning wall must not wait for its shader: everything is drawn once that way behind the curtain.
        private IEnumerator Start()
        {
            blaze.enabled = false;
            Shader.SetGlobalFloat(FrontId, 1e5f);
            Shader.EnableKeyword(Keyword);
            while (director.Phase != JourneyPhase.Playing) yield return null;
            if (!IsBurning) Shader.DisableKeyword(Keyword);
        }

        private void OnDisable() => Shader.DisableKeyword(Keyword);

        /// <summary>Starts the fire at this line, or takes it back there after a fall.</summary>
        public void Place(float front)
        {
            Front = front;
            IsBurning = true;
            blaze.enabled = true;
            flakes.Clear();
            if (!flakes.isPlaying) flakes.Play();
            Shader.EnableKeyword(Keyword);
            Shader.SetGlobalFloat(FrontId, front);
            Sweep();
        }

        public void Advance(float metres)
        {
            Front -= metres;
            Shader.SetGlobalFloat(FrontId, Front);
            Sweep();
        }

        private void Sweep()
        {
            for (int i = 0; i < swallowed.Length; i++)
            {
                bool gone = _places[i] >= Front - 3f;
                if (gone == _taken[i] || swallowed[i] == null || gone && !swallowed[i].activeSelf) continue;
                _taken[i] = gone;
                swallowed[i].SetActive(!gone);
            }
            for (int i = 0; i < stone.Length; i++)
            {
                bool gone = _ends[i] >= Front + 9f;
                if (gone == _hidden[i] || stone[i] == null || gone && !stone[i].enabled) continue;
                _hidden[i] = gone;
                stone[i].enabled = !gone;
            }
        }

        private void Update()
        {
            _loud = Mathf.MoveTowards(_loud, IsBurning && Time.timeScale > 0f ? 1f : 0f, Time.unscaledDeltaTime * .8f);
            if (roar != null)
            {
                if (_loud > 0f && !roar.isPlaying) roar.Play();
                else if (_loud <= 0f && roar.isPlaying) roar.Stop();
                roar.volume = roarVolume * _loud;
                Vector3 ear = context.Player.position;
                roar.transform.position = new Vector3(ear.x * .6f, ear.y + 3f, Mathf.Max(Front + 1f, ear.z));
            }
            if (!IsBurning || Time.deltaTime <= 0f) return;
            Vector3 me = context.Player.position;
            flakes.transform.position = new Vector3(me.x * .5f, me.y + 4f, Front - 2f);
            blaze.transform.position = new Vector3(me.x * .5f, me.y + 6f, Front - 4f);
            blaze.intensity = blazePower * (.75f + .25f * Mathf.PerlinNoise(Time.time * 6f, 0f)) * _loud;
            if (Time.time >= _nextRumble)
            {
                _nextRumble = Time.time + .4f;
                context.Shake(me, Mathf.Lerp(.05f, .34f, Mathf.InverseLerp(34f, 6f, Front - me.z)), true);
            }
            if (Time.time < _next) return;
            _next = Time.time + every;
            _caught.Clear();
            for (int i = 0; i < context.Fiends.Count; i++) if (context.Fiends[i].transform.position.z > Front - 1f) _caught.Add(context.Fiends[i]);
            foreach (Fiend f in _caught) f.Health.TakeDamage(new DamageInfo(f.Health.Max * 4f, DamageType.Fire, f.Muzzle, Vector3.back, context.Player.gameObject));
            context.ClearDrops(p => p.z > Front - 1f);
            if (director.Phase != JourneyPhase.Playing || context.Player.position.z < Front - reach) return;
            context.HurtPlayer(new DamageInfo(damage, DamageType.Fire, context.PlayerChest, Vector3.back, blaze.gameObject)); // the blaze stands where the line is
            // Whoever falls stays where they fell: a last push must not carry them out of the chapter.
            if (context.PlayerHealth.IsAlive && context.Player.TryGetComponent(out PlayerMotor motor)) motor.AddImpulse(new Vector3(0f, .25f, -1f) * push);
        }
    }
}

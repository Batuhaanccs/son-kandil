using System;
using System.Collections;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// The end of the underworld. When its lord falls the black sun cracks and pours into the kandil; then
    /// the palace burns away from the throne on, and the only way out is the way the player came in.
    /// </summary>
    public sealed class SunEscape : MonoBehaviour
    {
        /// <summary>Something that happens when the player has come this far back.</summary>
        [Serializable]
        public struct Beat
        {
            [Tooltip("World Z the player has to reach.")]
            public float z;
            [TextArea] public string words;
            public SoundCue cue;
            [Tooltip("Where the sound comes from. Empty = the player.")]
            public Transform from;
            [Min(0)] public float shake;
            [Tooltip("Whoever falls after this wakes here.")]
            public Transform wake;
        }

        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField] private JourneyMusic music;
        [SerializeField] private Encounter lordFight;
        [SerializeField] private StolenSun sun;
        [SerializeField] private SunLamp lamp;
        [SerializeField] private Devouring fire;
        [SerializeField] private SoulStream souls;
        [SerializeField] private RockFall rocks;
        [Tooltip("The way up: exists only once the sun is free.")]
        [SerializeField] private GameObject wayUp;
        [SerializeField] private Beat[] beats = Array.Empty<Beat>();

        [Header("Before the run")]
        [SerializeField, Min(0)] private float breath = 2.4f, lookAround = 1.6f;
        [SerializeField, TextArea] private string crackWords, sunWords, runWords;

        [Header("The fire behind")]
        [Tooltip("World Z where it starts.")]
        [SerializeField] private float origin = 290f;
        [Tooltip("Distance to the player at which it is slowest / fastest, and those speeds in m/s.")]
        [SerializeField] private Vector2 distance = new(9f, 34f), pace = new(3.4f, 10.5f);
        [Tooltip("After a fall it starts this far behind the player.")]
        [SerializeField, Min(1)] private float headStart = 27f;

        [Header("Air")]
        [SerializeField] private Color fog = new(.44f, .13f, .05f);
        [SerializeField, Min(0)] private float density = .0068f, airSeconds = 7f;
        [SerializeField, Min(0)] private float skyExposure = 2f;

        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private Coroutine _opening;
        private Material _sky;
        private Color _fogBefore;
        private float _densityBefore, _air, _exposure;
        private int _beat;
        private bool _running;

        private void OnEnable()
        {
            lordFight.Won += OnLordFell;
            director.PhaseChanged += OnPhase;
            director.Risen += Again;
        }

        private void OnDisable()
        {
            lordFight.Won -= OnLordFell;
            director.PhaseChanged -= OnPhase;
            director.Risen -= Again;
        }

        private void Start() => wayUp.SetActive(false);

        private void OnDestroy()
        {
            if (_sky != null) Destroy(_sky);
        }

        private void OnLordFell(Encounter fight) => _opening = StartCoroutine(FreeTheSun());

        // Nothing pours into the lamp of a watchman who has fallen.
        private void OnPhase(JourneyPhase phase)
        {
            if (phase != JourneyPhase.Fallen || _opening == null) return;
            StopCoroutine(_opening);
            _opening = null;
            sun.Close();
            lamp.PutOut();
        }

        private IEnumerator FreeTheSun()
        {
            yield return new WaitForSeconds(breath);
            director.Tell(crackWords);
            yield return sun.Crack();
            yield return sun.Pour(context.Lamp, lamp.Fill);
            lamp.Kindle();
            director.Tell(sunWords);
            yield return new WaitForSeconds(lookAround);
            _opening = null;
            _running = true;
            _beat = 0;
            _fogBefore = RenderSettings.fogColor;
            _densityBefore = RenderSettings.fogDensity;
            if (RenderSettings.skybox != null)
            {
                _sky = new Material(RenderSettings.skybox); // the asset itself stays as it is
                _exposure = _sky.GetFloat(ExposureId);
                RenderSettings.skybox = _sky;
            }
            wayUp.SetActive(true);
            fire.Place(origin);
            director.Tell(runWords);
            Go();
        }

        private void Go()
        {
            souls.Flow(true);
            rocks.IsFalling = true;
            music.Chase = true;
        }

        private void Update()
        {
            if (!_running || Time.deltaTime <= 0f || director.Phase != JourneyPhase.Playing) return;
            float z = context.Player.position.z, dt = Time.deltaTime;
            fire.Advance(Mathf.Lerp(pace.x, pace.y, Mathf.InverseLerp(distance.x, distance.y, fire.Front - z)) * dt);
            while (_beat < beats.Length && z <= beats[_beat].z) Happen(beats[_beat++]);
            if (_air >= 1f) return;
            _air = Mathf.MoveTowards(_air, 1f, dt / airSeconds);
            RenderSettings.fogColor = Color.Lerp(_fogBefore, fog, _air);
            RenderSettings.fogDensity = Mathf.Lerp(_densityBefore, density, _air);
            if (_sky != null) _sky.SetFloat(ExposureId, Mathf.Lerp(_exposure, _exposure * skyExposure, _air));
        }

        /// <summary>The player fell and woke up again.</summary>
        private void Again()
        {
            if (_running)
            {
                float z = context.Player.position.z;
                fire.Place(Mathf.Min(origin, z + headStart));
                _beat = 0;
                while (_beat < beats.Length && z <= beats[_beat].z + 1f) _beat++;
                souls.Scatter();
                Go();
            }
            else if (lordFight.Cleared) _opening = StartCoroutine(FreeTheSun());
        }

        private void Happen(Beat beat)
        {
            if (beat.wake != null) director.Mark(beat.wake.position, beat.wake.eulerAngles.y);
            if (!string.IsNullOrEmpty(beat.words)) director.Tell(beat.words);
            Vector3 at = beat.from != null ? beat.from.position : context.Player.position;
            context.Play(beat.cue, at);
            if (beat.shake > 0f) context.Shake(at, beat.shake, true);
        }
    }
}

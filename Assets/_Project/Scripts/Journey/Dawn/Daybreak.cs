using System;
using System.Collections;
using System.Collections.Generic;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Player;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Journey
{
    /// <summary>
    /// The end of the journey. The lamp is set down, the world tree grows out of it, the freed lights become its
    /// lamps, the sun comes up over the steppe and wakes everything it touches; then the gate of the inn opens
    /// and the watchman may walk home.
    /// </summary>
    public sealed class Daybreak : MonoBehaviour
    {
        /// <summary>The air of one hour of the day.</summary>
        [Serializable]
        public struct Hour
        {
            public Color sun, fog, skyAbove, skyAside, skyBelow;
            [Min(0)] public float strength, density;
            public Vector2 pitchYaw;
        }

        [SerializeField] private JourneyContext context;
        [SerializeField] private JourneyDirector director;
        [SerializeField] private JourneyMusic music;
        [SerializeField] private Altar altar;
        [SerializeField] private WorldTree tree;
        [SerializeField] private LivingLand land;
        [SerializeField] private SoulFlock flock;
        [SerializeField] private SunLamp lamp;
        [Tooltip("The last crowd: it is over once the lamp is laid down, won or not.")]
        [SerializeField] private Encounter crowd;
        [SerializeField] private WolfGuide wolf;
        [SerializeField] private InnGate gate;
        [SerializeField] private Transform gatePlace;
        [SerializeField] private FlyingDrawing umay;
        [SerializeField] private FlyingDrawing[] cranes = Array.Empty<FlyingDrawing>();

        [Header("What he lays down")]
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerLook look;
        [SerializeField] private MonoBehaviour[] arms = Array.Empty<MonoBehaviour>();
        [SerializeField] private Camera hands;
        [SerializeField] private Light glow;
        [SerializeField] private JourneyHud hud;

        [Header("What he sees")]
        [Tooltip("He steps back to this place while the tree grows, to see all of it, and then looks that way.")]
        [SerializeField] private Transform viewPlace;
        [SerializeField] private Transform vista;
        [SerializeField, Min(.1f)] private float stepSeconds = 10f;

        [Header("Sky")]
        [SerializeField] private Light sun;
        [SerializeField] private Renderer disc;
        [Tooltip("Direction and distance of the sun, and how it climbs (degrees above the horizon).")]
        [SerializeField] private float azimuth = 158f, away = 300f;
        [SerializeField] private Vector2 climb = new(-15f, 24f);
        [SerializeField] private Hour morning;
        [SerializeField] private AudioSource birds;
        [SerializeField, Range(0, 1)] private float birdVolume = .6f;

        [Header("Time")]
        [SerializeField, Min(1)] private float growSeconds = 13f, riseAt = 8.5f, riseSeconds = 11f, waveSeconds = 9f, waveReach = 330f;
        [SerializeField, Min(0)] private float homeEvery = .11f;
        [Tooltip("Creatures this near burn the moment the lamp stands on the hearth; the rest under the wave of the morning.")]
        [SerializeField, Min(0)] private float flareReach = 40f;
        [SerializeField] private SoundCue giveCue, growCue, sunCue, wingCue;
        [SerializeField, TextArea] private string giveWords, treeWords, sunWords, umayWords, gateWords;

        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private Material _sky;
        private Hour _night;
        private readonly List<Fiend> _caught = new();
        private float _nextHome, _nextShake, _height;

        public bool HasBegun { get; private set; }
        public bool IsDay { get; private set; }

        private void OnEnable() => altar.Given += Begin;
        private void OnDisable() => altar.Given -= Begin;

        private void Start()
        {
            // The asset itself keeps the night.
            _sky = new Material(RenderSettings.skybox);
            _sky.SetFloat(BlendId, 0f);
            RenderSettings.skybox = _sky;
            Vector3 e = sun.transform.eulerAngles;
            _night = new Hour
            {
                sun = sun.color, strength = sun.intensity, fog = RenderSettings.fogColor, density = RenderSettings.fogDensity, pitchYaw = new Vector2(e.x, e.y),
                skyAbove = RenderSettings.ambientSkyColor, skyAside = RenderSettings.ambientEquatorColor, skyBelow = RenderSettings.ambientGroundColor
            };
            _height = climb.x;
            birds.volume = 0f;
        }

        private void OnDestroy()
        {
            if (_sky != null) Destroy(_sky);
        }

        private void Begin()
        {
            if (HasBegun) return;
            HasBegun = true;
            StartCoroutine(Tell());
        }

        private IEnumerator Tell()
        {
            // Hands empty. From here on nothing can hurt him and nothing has to be fought.
            foreach (MonoBehaviour a in arms) a.enabled = false;
            context.PlayerHealth.Invulnerable = true; // after the dash has let go of it
            motor.SetExternalControl(true);
            flock.Settle();
            crowd.Yield();
            Burn(flareReach);
            hands.enabled = false;
            hud.LayDown();
            context.Lamp.Sheltered = true;
            lamp.PutOut();
            context.Lamp.enabled = false;
            glow.enabled = false;
            context.Play(giveCue, altar.Flame);
            director.Tell(giveWords);
            look.GuideTowards(altar.Flame, 3f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                motor.MoveExternally(Vector3.down * (9f * Time.deltaTime)); // whoever leapt still lands
                yield return null;
            }

            context.Play(growCue, tree.transform.position);
            StartCoroutine(Rise());
            StartCoroutine(StepBack());
            bool told = false;
            for (float t = 0f; t < growSeconds; t += Time.deltaTime)
            {
                float k = t / growSeconds;
                tree.Grow(Mathf.Lerp(k, Mathf.SmoothStep(0f, 1f, k), .5f));
                if (k < .55f && Time.time >= _nextShake && Time.deltaTime > 0f)
                {
                    _nextShake = Time.time + .08f;
                    context.Shake(context.Player.position, .24f * Mathf.Sin(k / .55f * Mathf.PI), true);
                }
                Vector3 crown = tree.transform.position + Vector3.up * Mathf.Lerp(1f, 15f, Mathf.SmoothStep(0f, 1f, t / 6f));
                look.GuideTowards(Vector3.Lerp(crown, vista.position, Mathf.SmoothStep(0f, 1f, (t - riseAt + 1f) / 5f)), 1.8f);
                if (!told && k > .3f)
                {
                    told = true;
                    director.Tell(treeWords);
                }
                CallHome();
                yield return null;
            }
            tree.Grow(1f);
            look.StopGuide();
        }

        // Backwards down the flagged way, his eyes on the tree.
        private IEnumerator StepBack()
        {
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(context.Player.position, out NavMeshHit from, 3f, NavMesh.AllAreas) || !NavMesh.SamplePosition(viewPlace.position, out NavMeshHit to, 3f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.corners.Length < 2) yield break;
            var way = new Road(path.corners);
            for (float t = 0f; t < stepSeconds; t += Time.deltaTime)
            {
                Vector3 step = way.At(Mathf.SmoothStep(0f, 1f, t / stepSeconds) * way.Length) - context.Player.position;
                step.y = -6f * Time.deltaTime; // stays on the slope
                motor.MoveExternally(step);
                yield return null;
            }
        }

        private void CallHome()
        {
            if (Time.time < _nextHome || !tree.Invite()) return;
            _nextHome = Time.time + homeEvery;
        }

        private void Update()
        {
            if (HasBegun && tree.Growth >= 1f && Time.deltaTime > 0f) CallHome();
            Place();
        }

        // The sun is there all night, below the horizon, and too far away to be walked towards.
        private void Place()
        {
            Vector3 eye = context.Player.position;
            Vector3 way = Quaternion.Euler(-_height, azimuth, 0f) * Vector3.forward;
            disc.transform.position = eye + way * away;
        }

        private IEnumerator Rise()
        {
            yield return new WaitForSeconds(Mathf.Max(0f, riseAt - 3.7f));
            context.Play(sunCue, context.Player.position); // the sound opens up 3.7 seconds in
            yield return new WaitForSeconds(3.7f);
            music.Morning = true;
            birds.Play();
            bool wave = false, called = false;
            for (float t = 0f; t < riseSeconds; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / riseSeconds);
                _height = Mathf.Lerp(climb.x, climb.y, 1f - (1f - k) * (1f - k));
                Mix(Mathf.SmoothStep(0f, 1f, k));
                birds.volume = birdVolume * k;
                if (!wave && k > .22f)
                {
                    wave = true;
                    director.Tell(sunWords);
                    StartCoroutine(Wake());
                }
                if (!called && k > .5f)
                {
                    called = true;
                    foreach (FlyingDrawing c in cranes) c.Fly();
                }
                yield return null;
            }
            Mix(1f);
            IsDay = true;
            motor.SetExternalControl(false);
            umay.Fly();
            context.Play(wingCue, context.Player.position);
            director.Tell(umayWords);
            yield return new WaitForSeconds(5.5f);
            gate.Open();
            director.Tell(gateWords);
            wolf.Call(gatePlace);
        }

        private IEnumerator Wake()
        {
            for (float t = 0f; t < waveSeconds; t += Time.deltaTime)
            {
                float k = t / waveSeconds;
                float reach = Mathf.Lerp(6f, waveReach, k * k);
                land.Wave(tree.transform.position, reach);
                Burn(reach);
                yield return null;
            }
            land.Wave(tree.transform.position, waveReach * 2f);
        }

        // No creature sees the morning as a creature.
        private void Burn(float reach)
        {
            _caught.Clear();
            foreach (Fiend f in context.Fiends)
                if (f != null && f.IsAlive && Vector3.Distance(f.transform.position, tree.transform.position) < reach) _caught.Add(f);
            foreach (Fiend f in _caught)
                f.Health.TakeDamage(new DamageInfo(9999f, DamageType.Fire, f.Muzzle, Vector3.up, context.Player.gameObject));
        }

        private void Mix(float k)
        {
            _sky.SetFloat(BlendId, k);
            // The moon goes out before the sun comes up on the other side.
            bool day = k > .22f;
            Hour of = day ? morning : _night;
            sun.color = of.sun;
            sun.intensity = day ? morning.strength * Mathf.InverseLerp(.22f, 1f, k) : _night.strength * Mathf.InverseLerp(.22f, 0f, k);
            sun.transform.rotation = Quaternion.Euler(day ? Mathf.Lerp(3f, morning.pitchYaw.x, Mathf.InverseLerp(.22f, 1f, k)) : _night.pitchYaw.x, of.pitchYaw.y, 0f);
            RenderSettings.fogColor = Color.Lerp(_night.fog, morning.fog, k);
            RenderSettings.fogDensity = Mathf.Lerp(_night.density, morning.density, k);
            RenderSettings.ambientSkyColor = Color.Lerp(_night.skyAbove, morning.skyAbove, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(_night.skyAside, morning.skyAside, k);
            RenderSettings.ambientGroundColor = Color.Lerp(_night.skyBelow, morning.skyBelow, k);
        }
    }
}

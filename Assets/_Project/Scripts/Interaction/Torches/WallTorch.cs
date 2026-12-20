using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEngine;

namespace SonKandil.Interaction
{
    /// <summary>
    /// A wall torch the wind can blow out. Snuffed, its light fades, the flame stops and smoke
    /// curls up; the player holds the interact key next to it to light it again. Its light still
    /// flickers through whatever flicker component it carries, which is switched off while dark.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WallTorch : MonoBehaviour, IInteractable, IAnchoredInteractable
    {
        [SerializeField] private WallTorchSet set;
        [SerializeField] private Light fireLight;
        [Tooltip("Flicker driver on the light (disabled while the torch is dark).")]
        [SerializeField] private Behaviour flicker;
        [Tooltip("Flame and ember particles, stopped while dark.")]
        [SerializeField] private ParticleSystem[] flames = System.Array.Empty<ParticleSystem>();
        [Tooltip("Flame meshes or sprites hidden while dark.")]
        [SerializeField] private Renderer[] flameRenderers = System.Array.Empty<Renderer>();
        [Tooltip("One-shot smoke puff played when the torch goes out.")]
        [SerializeField] private ParticleSystem smokePuff;

        [Header("Feel")]
        [SerializeField, Min(0.01f)] private float fadeOutSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float fadeInSeconds = 0.5f;
        [SerializeField, Min(0f)] private float relightHoldSeconds = 0.7f;
        [Tooltip("Fraction of the light left glowing in the embers, so a dark torch can still be found.")]
        [SerializeField, Range(0f, 0.3f)] private float emberLevel = 0.07f;
        [SerializeField] private string prompt = "Meşaleyi yak\nRüzgâr söndürdü";

        [Header("Sound")]
        [SerializeField] private SoundEventChannel soundChannel;
        [SerializeField] private SoundCue snuffCue;
        [SerializeField] private SoundCue relightCue;

        [Header("Relight Burst")]
        [SerializeField, Min(0f)] private float relightFlareBonus = 3.5f;
        [SerializeField, Min(0.1f)] private float relightFlareFade = 4.5f;
        [SerializeField, Min(0f)] private float relightRepelRadius = 4.5f;
        [SerializeField, Min(0f)] private float relightRepelSpeed = 7.5f;

        private float _baseIntensity;
        private float _level = 1f;
        private float _target = 1f;
        private float _relightFlare;
        private static readonly Collider[] RepelHits = new Collider[24];

        public event System.Action<WallTorch> RelitByPlayer;

        public bool IsLit { get; private set; } = true;

        public bool CanInteract => !IsLit;
        public string Prompt => prompt;
        public float HoldDuration => relightHoldSeconds;
        public bool RepeatHold => false;

        private void Awake()
        {
            if (fireLight != null) _baseIntensity = fireLight.intensity;
        }

        private void OnEnable() { if (set != null) set.Add(this); }
        private void OnDisable() { if (set != null) set.Remove(this); }

        public void Interact() { }

        public Vector3 PromptAnchor(Vector3 viewPoint) =>
            fireLight != null ? fireLight.transform.position : transform.position;

        public void CompleteHold() => Relight(false);

        public void Snuff()
        {
            if (!IsLit) return;
            IsLit = false;
            _target = emberLevel;
            if (flicker != null) flicker.enabled = false;
            foreach (ParticleSystem p in flames) if (p != null) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (Renderer r in flameRenderers) if (r != null) r.enabled = false;
            if (smokePuff != null) smokePuff.Play(true);
            if (soundChannel != null) soundChannel.Play(snuffCue, transform.position);
        }

        public void Relight(bool instant)
        {
            if (IsLit) return;
            IsLit = true;
            _target = 1f;
            if (instant) _level = 1f;
            foreach (ParticleSystem p in flames) if (p != null) p.Play(true);
            foreach (Renderer r in flameRenderers) if (r != null) r.enabled = true;
            if (!instant)
            {
                _relightFlare = relightFlareBonus;
                if (soundChannel != null) soundChannel.Play(relightCue, transform.position);
                RepelNearbyEnemies();
                RelitByPlayer?.Invoke(this);
                if (set != null) set.NotifyRelitByPlayer(this);
            }
            if (instant) ApplyLevel();
        }

        /// <summary>Relights the torch from the Kandil Flare wave without double-crediting player Har/gold.</summary>
        public void RelightByFlare()
        {
            if (IsLit) return;
            IsLit = true;
            _target = 1f;
            _relightFlare = relightFlareBonus;
            foreach (ParticleSystem p in flames) if (p != null) p.Play(true);
            foreach (Renderer r in flameRenderers) if (r != null) r.enabled = true;
            if (soundChannel != null) soundChannel.Play(relightCue, transform.position, 0.7f);
            RepelNearbyEnemies();
            ApplyLevel();
        }

        private void RepelNearbyEnemies()
        {
            if (relightRepelRadius <= 0f || relightRepelSpeed <= 0f) return;
            Vector3 origin = transform.position;
            int n = Physics.OverlapSphereNonAlloc(origin, relightRepelRadius, RepelHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = RepelHits[i];
                if (c == null) continue;
                IShovable body = c.GetComponentInParent<IShovable>();
                if (body == null) continue;
                Vector3 away = ((Component)body).transform.position - origin;
                away.y = 0f;
                if (away.sqrMagnitude < 0.001f) away = transform.forward;
                body.Shove(away.normalized, relightRepelSpeed, 0.55f);
            }
        }

        private void Update()
        {
            bool changed = false;
            if (!Mathf.Approximately(_level, _target))
            {
                float seconds = _target > _level ? fadeInSeconds : fadeOutSeconds;
                _level = Mathf.MoveTowards(_level, _target, Time.deltaTime / seconds);
                changed = true;
            }
            if (_relightFlare > 0.01f)
            {
                _relightFlare *= Mathf.Exp(-relightFlareFade * Time.deltaTime);
                if (_relightFlare < 0.01f) _relightFlare = 0f;
                changed = true;
            }
            if (changed) ApplyLevel();
        }

        private void ApplyLevel()
        {
            if (fireLight == null) return;
            // Hand the light back to the flicker once fully lit and flare has settled.
            bool full = IsLit && _level >= 1f && _relightFlare <= 0.01f;
            if (flicker != null) flicker.enabled = full;
            if (!full || flicker == null) fireLight.intensity = _baseIntensity * _level + _relightFlare;
            fireLight.enabled = (_level > 0.001f) || (_relightFlare > 0.01f);
        }
    }
}

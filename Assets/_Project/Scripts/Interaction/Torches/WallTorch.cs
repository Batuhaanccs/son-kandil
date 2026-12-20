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

        private float _baseIntensity;
        private float _level = 1f;
        private float _target = 1f;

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
            if (!instant && soundChannel != null) soundChannel.Play(relightCue, transform.position);
            if (instant) ApplyLevel();
        }

        private void Update()
        {
            if (Mathf.Approximately(_level, _target)) return;
            float seconds = _target > _level ? fadeInSeconds : fadeOutSeconds;
            _level = Mathf.MoveTowards(_level, _target, Time.deltaTime / seconds);
            ApplyLevel();
        }

        private void ApplyLevel()
        {
            if (fireLight == null) return;
            // Hand the light back to the flicker once fully lit; drive it ourselves while fading.
            bool full = IsLit && _level >= 1f;
            if (flicker != null) flicker.enabled = full;
            // Without a flicker driver the torch sets its own full brightness too.
            if (!full || flicker == null) fireLight.intensity = _baseIntensity * _level;
            fireLight.enabled = _level > 0.001f;
        }
    }
}

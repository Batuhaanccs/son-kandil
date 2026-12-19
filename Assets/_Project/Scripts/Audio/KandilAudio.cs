using SonKandil.Core.Audio;
using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// The kandil's sounds: the flame's crackle follows its light, the wick clicks when raised or
    /// lowered, the oil catches with a whoosh, distant drums answer the lit lamp, and during Prep a
    /// low murmur from beyond the walls grows with the chosen wick (the risk you are choosing).
    /// </summary>
    public sealed class KandilAudio : MonoBehaviour
    {
        [SerializeField] private Kandil kandil;
        [SerializeField] private Light flameLight;
        [SerializeField] private AudioSource crackle;
        [SerializeField] private GameStateEventChannel stateChannel;
        [SerializeField] private SoundEventChannel channel;
        [SerializeField] private SoundCue igniteCue;
        [SerializeField] private SoundCue snuffCue;
        [SerializeField] private SoundCue wickClickCue;
        [Tooltip("Sparks landing on the wick (played at the wick on every strike that does not catch).")]
        [SerializeField] private SoundCue sparkCue;
        [Tooltip("Distant drums and the swarm stirring, when the flame catches before the night.")]
        [SerializeField] private SoundCue nightCallCue;
        [Tooltip("Light intensity that maps to full crackle volume.")]
        [SerializeField, Min(0.01f)] private float fullIntensity = 80f;
        [SerializeField, Range(0f, 1f)] private float maxCrackleVolume = 0.8f;

        [Header("Murmur beyond the walls (Prep)")]
        [SerializeField] private AudioSource murmur;
        [Tooltip("Murmur volume for each wick level (index = level).")]
        [SerializeField] private float[] murmurByLevel = { 0.08f, 0.22f, 0.45f };
        [SerializeField, Min(0.1f)] private float murmurFade = 1.5f;

        private bool _prep;

        private void OnEnable()
        {
            if (kandil != null)
            {
                kandil.SnuffedChanged += OnSnuffed;
                kandil.LevelChanged += OnLevelChanged;
                kandil.Struck += OnStruck;
            }
            if (stateChannel != null)
            {
                stateChannel.Raised += OnState;
                if (stateChannel.HasValue) _prep = stateChannel.Last.Current == GameState.Prep;
            }
        }

        private void OnDisable()
        {
            if (kandil != null)
            {
                kandil.SnuffedChanged -= OnSnuffed;
                kandil.LevelChanged -= OnLevelChanged;
                kandil.Struck -= OnStruck;
            }
            if (stateChannel != null) stateChannel.Raised -= OnState;
        }

        // Relighting has its own catch sound in OnStruck; the snuff is heard here.
        private void OnSnuffed(bool snuffed)
        {
            if (snuffed) channel.Play(snuffCue, transform.position);
        }

        private void OnLevelChanged(int level) => channel.Play(wickClickCue, transform.position);

        private void OnStruck(bool caught)
        {
            if (!caught) { channel.Play(sparkCue, transform.position); return; }
            channel.Play(igniteCue, transform.position);
            if (_prep) channel.Play(nightCallCue, transform.position);
        }

        private void OnState(GameStateChange c)
        {
            if (!c.Paused) _prep = c.Current == GameState.Prep;
        }

        private void Update()
        {
            if (crackle != null && flameLight != null)
                crackle.volume = maxCrackleVolume * Mathf.Sqrt(Mathf.Clamp01(flameLight.intensity / fullIntensity));

            if (murmur == null) return;
            float target = 0f;
            if (_prep && kandil != null && murmurByLevel.Length > 0)
                target = murmurByLevel[Mathf.Clamp(kandil.SelectedLevel, 0, murmurByLevel.Length - 1)];
            murmur.volume = Mathf.MoveTowards(murmur.volume, target, Time.deltaTime / murmurFade);
            if (murmur.volume > 0.001f && !murmur.isPlaying) murmur.Play();
            else if (murmur.volume <= 0.001f && murmur.isPlaying) murmur.Stop();
        }
    }
}

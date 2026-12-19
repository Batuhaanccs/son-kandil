using SonKandil.Core.Audio;
using SonKandil.Core.GameFlow;
using SonKandil.Waves;
using UnityEngine;

namespace SonKandil.Audio
{
    /// <summary>
    /// The kandil's sound: a whoosh when it is lit for the night or relit, a hiss when the Al karısı
    /// blows it out, and a fire crackle loop on the lamp whose volume follows the flame light.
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
        [Tooltip("Light intensity that maps to full crackle volume.")]
        [SerializeField, Min(0.01f)] private float fullIntensity = 45f;
        [SerializeField, Range(0f, 1f)] private float maxCrackleVolume = 0.8f;

        private void OnEnable()
        {
            if (kandil != null) kandil.SnuffedChanged += OnSnuffed;
            if (stateChannel != null) stateChannel.Raised += OnState;
        }

        private void OnDisable()
        {
            if (kandil != null) kandil.SnuffedChanged -= OnSnuffed;
            if (stateChannel != null) stateChannel.Raised -= OnState;
        }

        private void OnSnuffed(bool snuffed) => channel.Play(snuffed ? snuffCue : igniteCue, transform.position);

        private void OnState(GameStateChange c)
        {
            if (c.Current == GameState.Night && c.Previous != GameState.Night && !c.Paused) channel.Play(igniteCue, transform.position);
        }

        private void Update()
        {
            if (crackle == null || flameLight == null) return;
            crackle.volume = maxCrackleVolume * Mathf.Sqrt(Mathf.Clamp01(flameLight.intensity / fullIntensity));
        }
    }
}

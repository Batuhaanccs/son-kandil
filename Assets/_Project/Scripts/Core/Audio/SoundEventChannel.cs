using SonKandil.Core.Events;
using UnityEngine;

namespace SonKandil.Core.Audio
{
    /// <summary>
    /// Every one-shot sound in the game goes through this channel; the AudioService in the scene
    /// plays it from a pool of voices. Senders never own AudioSources.
    /// </summary>
    [CreateAssetMenu(menuName = "Son Kandil/Events/Sound Event Channel", fileName = "SoundEvent")]
    public sealed class SoundEventChannel : EventChannel<SoundRequest>
    {
        /// <summary>Convenience: play <paramref name="cue"/> at <paramref name="position"/> (no-op for a null cue).</summary>
        public void Play(SoundCue cue, Vector3 position, float volumeScale = 1f)
        {
            if (cue != null) Raise(new SoundRequest(cue, position, volumeScale));
        }
    }
}

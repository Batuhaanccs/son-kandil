using UnityEngine;

namespace SonKandil.Core.Audio
{
    /// <summary>Payload of the sound channel: which cue, where, and an optional volume scale.</summary>
    public readonly struct SoundRequest
    {
        public readonly SoundCue Cue;
        public readonly Vector3 Position;
        public readonly float VolumeScale;

        public SoundRequest(SoundCue cue, Vector3 position, float volumeScale = 1f)
        {
            Cue = cue;
            Position = position;
            VolumeScale = volumeScale;
        }
    }
}

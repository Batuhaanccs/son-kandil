using UnityEngine;

namespace SonKandil.Core.Noise
{
    /// <summary>
    /// A sound that AI can hear: where it happened, how far it carries and who made it.
    /// Gameplay systems raise it on a <see cref="NoiseEventChannel"/>; hearing sensors listen.
    /// </summary>
    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly NoiseType Type;
        public readonly GameObject Source;

        public NoiseEvent(Vector3 position, float radius, NoiseType type, GameObject source)
        {
            Position = position;
            Radius = radius;
            Type = type;
            Source = source;
        }
    }
}

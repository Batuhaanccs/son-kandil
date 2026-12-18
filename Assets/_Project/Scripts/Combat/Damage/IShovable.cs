using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>A body the player's shove can knock back and stagger (swarm creatures, elites).</summary>
    public interface IShovable
    {
        /// <param name="direction">Horizontal, normalised, away from the shover.</param>
        /// <param name="speed">Knock-back speed in m/s.</param>
        /// <param name="stunSeconds">Time the body cannot attack or steer.</param>
        void Shove(Vector3 direction, float speed, float stunSeconds);
    }
}

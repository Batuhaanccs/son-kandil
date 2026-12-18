using UnityEngine;

namespace SonKandil.Core.Events
{
    /// <summary>
    /// A request for camera shake. Combat, explosions and the gate raise these without knowing
    /// anything about Cinemachine; a listener on the player turns them into impulses.
    /// </summary>
    public readonly struct ScreenShakeRequest
    {
        public readonly Vector3 Origin;
        public readonly float Strength;
        /// <summary>When true the shake is felt equally everywhere; otherwise it fades with distance.</summary>
        public readonly bool Global;

        public ScreenShakeRequest(Vector3 origin, float strength, bool global = false)
        {
            Origin = origin;
            Strength = strength;
            Global = global;
        }
    }
}

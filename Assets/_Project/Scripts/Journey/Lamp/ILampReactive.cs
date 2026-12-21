using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>Something in the world that answers the kandil's burst: braziers, shadow wards, hidden marks.</summary>
    public interface ILampReactive
    {
        void OnLampBurst(Vector3 from);
    }
}

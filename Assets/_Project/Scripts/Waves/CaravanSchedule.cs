using System;
using SonKandil.AI.Agents.Traveler;
using UnityEngine;

namespace SonKandil.Waves
{
    [CreateAssetMenu(menuName = "Son Kandil/Waves/Caravan Schedule")]
    public sealed class CaravanSchedule : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public TravelerProfile profile;
            [Min(0)] public float seconds;
            [Min(0)] public int spawnIndex;
        }

        [Serializable]
        public struct Night
        {
            public Entry[] travelers;
        }

        public Night[] nights;
        public TravelerProfile anonymousProfile;
        public int[] extraByLevel = { 0, 1, 2 };
        [Min(0)] public float firstExtraSeconds = 12f;
        [Min(0)] public float extraSpacing = 20f;
        [Tooltip("Off: travelers still alive outside at sunrise walk in and count as rescued. On: they turn back to the steppe (not counted).")]
        public bool walkHomeAtDawn;
    }
}

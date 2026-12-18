using System;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>A whole run: the nights in order and the kandil's risk/reward levels.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Waves/Run Data", fileName = "RunData")]
    public sealed class RunData : ScriptableObject
    {
        public NightData[] nights = Array.Empty<NightData>();
        public KandilLevel[] kandilLevels = Array.Empty<KandilLevel>();
        [Min(0)] public int defaultKandilLevel = 1;

        [Serializable]
        public struct KandilLevel
        {
            public string displayName;
            [Tooltip("Brighter kandil draws more of the swarm.")]
            [Min(0)] public float enemyMultiplier;
            [Min(0)] public float rewardMultiplier;
            [Header("Look")]
            [Min(0)] public float lightIntensity;
            [Min(0)] public float lightRange;
        }

        public KandilLevel GetLevel(int index) =>
            kandilLevels.Length == 0 ? default : kandilLevels[Mathf.Clamp(index, 0, kandilLevels.Length - 1)];
    }
}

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

        [Header("Endless mode")]
        [Tooltip("After the campaign sequence, repeat this many of its final nights, including the boss.")]
        [Min(1)] public int repeatLastNights = 3;
        [Tooltip("Extra swarm size per repeat, as a fraction of the original group size.")]
        [Min(0f)] public float swarmGrowthPerCycle = 0.2f;
        [Min(1f)] public float maxSwarmMultiplier = 1.6f;
        [Tooltip("Extra health per repeat for all enemies, including elites.")]
        [Min(0f)] public float healthGrowthPerCycle = 0.15f;
        [Min(1f)] public float maxHealthMultiplier = 2.5f;

        [Header("Endless siege columns")]
        [Min(1)] public int siegeInterval = 10;
        [Min(1)] public int maxColumns = 10;
        [Range(0f, .5f)] public float firstColumn = .18f;
        [Range(.5f, .9f)] public float lastColumn = .76f;
        [Min(0f)] public float columnSpacing = .45f;
        [Tooltip("Members in arrival order. Each column enters through a single approach.")]
        public NightData.SpawnGroup[] column = Array.Empty<NightData.SpawnGroup>();

        public int ColumnCount(int nightIndex, bool endless)
        {
            int number = nightIndex + 1;
            if (!endless || column.Length == 0 || number % siegeInterval != 0) return 0;
            return Mathf.Min(maxColumns, number / siegeInterval);
        }

        [Header("Twin giants")]
        [Min(1)] public int twinStartCycle = 1;
        [Range(.25f, .85f)] public float secondArrival = .49f;
        [Min(0)] public float approachSeparation = 14f;
        [Min(0)] public float gateSeparation = 3f;

        public bool HasTwinGiants(int nightIndex, bool endless) =>
            endless && RepeatCycle(nightIndex, true) >= twinStartCycle &&
            TemplateIndex(nightIndex, true) == nights.Length - 1;

        private int CycleLength => Mathf.Clamp(repeatLastNights, 1, Mathf.Max(1, nights.Length));

        /// <summary>Keep the real night number for records and UI. Only loop the authored content.</summary>
        public int TemplateIndex(int nightIndex, bool endless)
        {
            if (nights.Length == 0) return -1;
            if (!endless || nightIndex < nights.Length) return Mathf.Clamp(nightIndex, 0, nights.Length - 1);
            int length = CycleLength;
            return nights.Length - length + (nightIndex - nights.Length) % length;
        }

        public int RepeatCycle(int nightIndex, bool endless) =>
            !endless || nights.Length == 0 || nightIndex < nights.Length ? 0 : 1 + (nightIndex - nights.Length) / CycleLength;

        public float SwarmMultiplier(int cycle) => Mathf.Min(maxSwarmMultiplier, 1f + swarmGrowthPerCycle * cycle);
        public float HealthMultiplier(int cycle) => Mathf.Min(maxHealthMultiplier, 1f + healthGrowthPerCycle * cycle);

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

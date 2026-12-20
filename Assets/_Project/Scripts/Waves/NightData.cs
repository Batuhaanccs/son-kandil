using System;
using SonKandil.AI.Horde;
using SonKandil.Core.Omens;
using UnityEngine;

namespace SonKandil.Waves
{
    /// <summary>One night: how long until dawn, what comes and when, and what it pays.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Waves/Night Data", fileName = "Night_")]
    public sealed class NightData : ScriptableObject
    {
        public string displayName = "Birinci Gece";

        [Tooltip("Seconds from lighting the kandil until dawn.")]
        [Min(10)] public float duration = 120f;

        [Tooltip("The sign this night comes under (weather, senses, gusts, lightning, eclipse). Empty = a calm night.")]
        public NightOmen omen;

        [Header("Reward (gold, before the kandil multiplier)")]
        [Tooltip("Paid at dawn for surviving. Each kill adds its enemy's gold on top.")]
        [Min(0)] public int baseGold = 50;
        [Tooltip("Paid for every second left on the clock when the last enemy dies before dawn.")]
        [Min(0)] public float earlyFinishGoldPerSecond = 0.5f;

        public SpawnGroup[] groups = Array.Empty<SpawnGroup>();

        [Tooltip("Elite enemies (NavMesh agents) that join this night, in time order. Not scaled by the kandil.")]
        public EliteSpawn[] elites = Array.Empty<EliteSpawn>();

        [Serializable]
        public struct EliteSpawn
        {
            [Tooltip("Prefab with an IEliteAgent component (e.g. Gulyabani).")]
            public GameObject prefab;
            [Tooltip("Seconds after nightfall.")]
            [Min(0)] public float time;
        }

        [Serializable]
        public struct SpawnGroup
        {
            public EnemyData enemy;
            public HordeAgent prefab;
            [Tooltip("Count at the medium kandil level; scaled by the kandil's enemy multiplier.")]
            [Min(0)] public int count;
            [Tooltip("Seconds after nightfall when this group starts arriving.")]
            [Min(0)] public float startTime;
            [Tooltip("The group's members arrive spread over this many seconds (0 = all at once).")]
            [Min(0)] public float spreadDuration;
            [Tooltip("Indices into the director's spawn points. Empty = any.")]
            public int[] spawnPoints;
        }

        /// <summary>Total enemies at the given multiplier (for UI and validation).</summary>
        public int TotalCount(float multiplier)
        {
            int total = 0;
            foreach (SpawnGroup g in groups) total += Mathf.RoundToInt(g.count * multiplier);
            return total;
        }

        private void OnValidate()
        {
            foreach (EliteSpawn e in elites)
                if (e.prefab != null && e.prefab.GetComponent<SonKandil.AI.Agents.IEliteAgent>() == null)
                    Debug.LogWarning($"{name}: elite prefab {e.prefab.name} has no IEliteAgent component.", this);
            foreach (SpawnGroup g in groups)
                if (g.startTime + g.spreadDuration > duration)
                    Debug.LogWarning($"{name}: a group still spawns after dawn ({g.startTime + g.spreadDuration:0}s > {duration:0}s).", this);
        }
    }
}

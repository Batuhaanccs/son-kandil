using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>How hard the road is. Every number is a factor on the normal game.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Hardship")]
    public sealed class Hardship : ScriptableObject
    {
        public string title = "Bekçi";
        [TextArea] public string line;
        [Tooltip("Share of every blow that reaches the player.")]
        [Min(0)] public float damageTaken = 1f;
        [Tooltip("Time creatures wait between two attacks.")]
        [Min(.1f)] public float attackPause = 1f;
        [Tooltip("Added to how many creatures may strike at once.")]
        public int extraAttackers;
        [Tooltip("How readily creatures drop the ammunition the player is short of.")]
        [Min(0)] public float spoils = 1f;
    }
}

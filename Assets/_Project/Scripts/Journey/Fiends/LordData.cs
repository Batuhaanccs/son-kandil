using System;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>A lord's fight: the phases, the moves of each and who answers the call between them.</summary>
    [CreateAssetMenu(menuName = "Son Kandil/Journey/Lord", fileName = "Lord_")]
    public sealed class LordData : ScriptableObject
    {
        [Serializable]
        public sealed class Phase
        {
            [Tooltip("Begins when health falls to this share.")]
            [Range(0, 1)] public float belowHealth = 1f;
            [Tooltip("Attacks of this phase. Each one is ordinary creature data; only its attack part is read.")]
            public FiendData[] moves = Array.Empty<FiendData>();
            public FiendData helper;
            [Min(0)] public int helperCount;
            [Tooltip("Ammunition for the player's weapons, torn loose by the roar that opens this phase.")]
            [Min(0)] public int spoils;
            [Tooltip("Healing shed by the same roar: one flask first, then smaller cures.")]
            [Min(0)] public int remedies;
            [Tooltip("Embers for the lamp, shed by the same roar.")]
            [Min(0)] public int embers;
            [TextArea] public string words;
        }

        public string title = "Erlik Han";
        public Phase[] phases = Array.Empty<Phase>();
        [Min(1)] public int helperLimit = 12;

        [Header("Kneeling between phases")]
        [Min(.2f)] public float kneelSeconds = 1.5f;
        [Min(.2f)] public float roarSeconds = 1.2f;
        public int kneelFrame = 8, roarFrame = 7;
        [Min(0)] public float roarRadius = 24f, roarSpeed = 15f, roarDamage = 14f;
        public ShockRing roarRing;
    }
}

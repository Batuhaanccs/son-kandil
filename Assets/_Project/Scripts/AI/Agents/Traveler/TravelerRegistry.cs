using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.AI.Agents.Traveler
{
    public static class TravelerRegistry
    {
        private static readonly List<TravelerBrain> Travelers = new();
        public static IReadOnlyList<TravelerBrain> All => Travelers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Travelers.Clear();

        internal static void Add(TravelerBrain traveler)
        {
            if (!Travelers.Contains(traveler)) Travelers.Add(traveler);
        }

        internal static void Remove(TravelerBrain traveler) => Travelers.Remove(traveler);
    }
}

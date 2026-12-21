using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>What the watchman brings from one chapter to the next. Lives only while the game runs.</summary>
    public static class JourneyCarryOver
    {
        public static bool HasLoad { get; private set; }
        public static (bool[] owned, Dictionary<PickupKind, int> ammo, int current) Arms { get; private set; }
        public static float Health { get; private set; }
        public static int Ward { get; private set; }
        public static int Relics { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => HasLoad = false;

        public static void Store((bool[], Dictionary<PickupKind, int>, int) arms, float health, int ward, int relics)
        {
            Arms = arms;
            Health = health;
            Ward = ward;
            Relics = relics;
            HasLoad = true;
        }
    }
}

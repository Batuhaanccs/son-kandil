using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SonKandil.Journey
{
    /// <summary>
    /// What the watchman brings from one chapter to the next. It is also written down when a chapter
    /// ends, so the journey can be picked up on another day.
    /// </summary>
    public static class JourneyCarryOver
    {
        private const string Key = "journey.road";

        [Serializable]
        private sealed class Page
        {
            public string scene;
            public bool[] owned;
            public int[] kinds, counts;
            public string[] boons;
            public int current, ward, relics, gifts;
            public float health;
        }

        /// <summary>The chapter was picked on the map while another journey waits: nothing is written over it.</summary>
        public static bool Visiting { get; set; }
        public static bool HasLoad { get; private set; }
        public static (bool[] owned, Dictionary<PickupKind, int> ammo, int current) Arms { get; private set; }
        public static float Health { get; private set; }
        public static int Ward { get; private set; }
        public static int Relics { get; private set; }
        public static string[] Boons { get; private set; }
        /// <summary>Boons earned in the last chapter that have not been chosen yet.</summary>
        public static int Gifts { get; private set; }
        /// <summary>A journey is written down, even if this version cannot open it.</summary>
        public static bool AnyWritten => PlayerPrefs.HasKey(Key);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart() => HasLoad = Visiting = false;

        public static void Clear() => HasLoad = false;

        public static void Store((bool[], Dictionary<PickupKind, int>, int) arms, float health, int ward, int relics, string[] boons, int gifts)
        {
            Arms = arms;
            Health = health;
            Ward = ward;
            Relics = relics;
            Boons = boons;
            Gifts = gifts;
            HasLoad = true;
        }

        /// <summary>Writes down the chapter that comes next, with everything stored for it.</summary>
        public static void Write(string nextScene)
        {
            if (Visiting) return;
            var page = new Page
            {
                scene = nextScene, owned = Arms.owned, current = Arms.current, health = Health, ward = Ward, relics = Relics, boons = Boons, gifts = Gifts,
                kinds = Arms.ammo.Keys.Select(k => (int)k).ToArray(), counts = Arms.ammo.Values.ToArray()
            };
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(page));
            PlayerPrefs.Save();
        }

        public static void Forget()
        {
            if (Visiting) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        /// <summary>The chapter an unfinished journey waits at.</summary>
        public static bool TryPeek(out string scene)
        {
            scene = Read()?.scene;
            return !string.IsNullOrEmpty(scene) && Application.CanStreamedLevelBeLoaded(scene);
        }

        /// <summary>Takes the written journey in hand again.</summary>
        public static bool TryResume(out string scene)
        {
            if (!TryPeek(out scene)) return false;
            Page p = Read();
            var ammo = new Dictionary<PickupKind, int>();
            for (int i = 0; i < Mathf.Min(p.kinds.Length, p.counts.Length); i++) ammo[(PickupKind)p.kinds[i]] = p.counts[i];
            Store((p.owned, ammo, p.current), p.health, p.ward, p.relics, p.boons, p.gifts);
            return true;
        }

        private static Page Read()
        {
            string text = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                Page p = JsonUtility.FromJson<Page>(text);
                return p?.owned == null || p.kinds == null || p.counts == null ? null : p;
            }
            catch (ArgumentException) { return null; }
        }
    }
}

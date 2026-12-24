using UnityEditor;
using UnityEngine;
using F = SonKandil.Journey.EditorTools.JourneyForge;
using Item = SonKandil.Journey.EditorTools.LevelAssembler.Item;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Puts Evren under the floor of the shaft and ties it to the threshold above and the fight below.</summary>
    public static class SerpentBuilder
    {
        public static void Place(Item i, Vector3 at, Transform parent, JourneyContext context, Encounter pit)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(F.Load<GameObject>(F.Prefabs + "Evren.prefab"), parent);
            root.transform.position = at;

            var line = new GameObject("Threshold") { layer = 2 };
            line.transform.SetParent(parent, false);
            line.transform.position = new Vector3(i.rx, i.ry, i.rz);
            var box = line.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(i.w, i.h, i.d);

            var lord = root.GetComponent<SerpentLord>();
            var body = root.GetComponent<SerpentBody>();
            F.Set(lord, "context", context, "threshold", line.AddComponent<Threshold>(), "pit", pit);
            F.Set(body, "eye", context.transform.root.GetComponentInChildren<Camera>(true).transform);
            foreach (Component c in new Component[] { lord, body }) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            F.Set(pit, "lord", lord);
        }
    }
}

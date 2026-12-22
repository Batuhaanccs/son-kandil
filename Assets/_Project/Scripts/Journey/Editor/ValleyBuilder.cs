using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using F = SonKandil.Journey.EditorTools.JourneyForge;
using Item = SonKandil.Journey.EditorTools.LevelAssembler.Item;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Things only the snow valley has: forges, the iron gate, the sleeping giant, the wolf, pines and snow.</summary>
    public static class ValleyBuilder
    {
        private const int Environment = 6, Reactive = 10, Unseen = 2;

        public static Material GateIron() => F.Mat("J_Gate", "SonKandil/Molten Iron", m =>
        {
            m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + "t_iron.png"));
            m.SetColor("_BaseColor", new Color(1.15f, 1.2f, 1.35f));
            m.SetVector("_Middle", new Vector4(0f, 5.5f, 6.5f, 6.2f));
        });

        /// <summary>A cold furnace. Its fire and the channel of molten iron stay hidden until the kandil lights it.</summary>
        public static void Furnace(Item i, Vector3 at, Quaternion turn, Transform parent, JourneyContext context, Encounter fight)
        {
            GameObject body = LevelAssembler.Model("forge", parent, at, turn, 1.25f);
            foreach (MeshFilter f in body.GetComponentsInChildren<MeshFilter>())
            {
                f.gameObject.layer = Environment;
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            // The lamp's fire is stopped by walls, so the spot it has to reach lies in front of the mouth.
            var mouth = new GameObject("Forge_" + i.id) { layer = Reactive };
            mouth.transform.SetParent(parent, false);
            mouth.transform.SetPositionAndRotation(at + turn * new Vector3(0f, 1.5f, 2.6f), turn);
            var reach = mouth.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.radius = 1.6f;
            var lit = new GameObject("Lit");
            lit.transform.SetParent(mouth.transform, false);
            foreach (float side in new[] { -.6f, 0f, .6f }) LevelAssembler.Fire(lit.transform, at + turn * new Vector3(side, 1.15f, 1.25f), side == 0f ? 3.4f : 2.2f);
            LevelAssembler.Fire(lit.transform, at + turn * new Vector3(0f, 10.5f, -1.2f), 3.4f);
            var pieces = new List<GameObject>();
            Material iron = F.Mat("MoltenRun", "SonKandil/Still Water", m =>
            {
                m.SetColor("_Deep", new Color(.5f, .1f, .02f, 1f));
                m.SetColor("_Shine", new Color(.6f, .2f, .05f));
                m.SetColor("_Heat", new Color(4.2f, 1.35f, .22f));
                m.SetFloat("_Texel", 10f);
                m.SetFloat("_Flow", .9f);
            });
            GameObject bed = F.Quad(lit, "Bed", iron, Vector3.zero, new Vector2(2.1f, 2.3f), 0);
            bed.transform.SetPositionAndRotation(at + turn * new Vector3(0f, 1.7f, .93f), turn * Quaternion.Euler(0f, 180f, 0f));
            foreach (LevelAssembler.Point p in i.points ?? System.Array.Empty<LevelAssembler.Point>())
            {
                GameObject piece = F.Quad(parent.gameObject, "Run", iron, Vector3.zero, new Vector2(1.5f, p.delay), 0);
                piece.transform.SetPositionAndRotation(new Vector3(p.x, p.y, p.z), Quaternion.Euler(90f, p.yaw, 0f));
                piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (pieces.Count % 4 == 2)
                {
                    var glow = F.Child(piece, "Glow", new Vector3(0f, 0f, -1.1f), 0).AddComponent<Light>();
                    glow.type = LightType.Point;
                    glow.color = new Color(1f, .45f, .14f);
                    glow.intensity = 9f;
                    glow.range = 9f;
                    glow.shadows = LightShadows.None;
                }
                pieces.Add(piece);
            }
            F.Set(mouth.AddComponent<Forge>(), "context", context, "encounter", fight, "lit", lit, "channel", pieces.ToArray(),
                "lightCue", F.Cue("SFX_Keg_Explode"), "runCue", F.Voice("SFX_Gate_Melt", 0, 20f, 160f));
        }

        /// <summary>Turns a shut door into the iron gate: heated by the forges, melted by its reward.</summary>
        public static void Melting(GameObject root, GameObject leaf, Item i)
        {
            var glow = F.Child(root, "Glow", new Vector3(0f, i.hgt * .5f, -3.5f), 0).AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .42f, .12f);
            glow.range = 34f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
            ParticleSystem drips = F.Flames(root, new Vector3(0f, i.hgt * .62f, -.9f), i.w * .3f, i.hgt * .5f);
            ParticleSystem.MainModule main = drips.main;
            main.loop = true;
            main.maxParticles = 260;
            main.startSpeed = new ParticleSystem.MinMaxCurve(.2f, 1.4f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.7f, 1.5f);
            main.gravityModifier = 1.1f;
            ParticleSystem.EmissionModule emission = drips.emission;
            emission.rateOverTime = 130f;
            F.Set(root.AddComponent<MoltenGate>(), "iron", leaf.GetComponentsInChildren<MeshRenderer>(), "body", leaf.GetComponent<BoxCollider>(), "glow", glow, "drips", drips);
        }

        public static void Sleeper(Vector3 at, Transform parent, JourneyContext context, Encounter fight)
        {
            var root = new GameObject("SleepingGiant") { layer = Unseen };
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            Material drawing = Object.Instantiate(F.GiantDrawing());
            Material asleep = F.Mat("Sprite_TepegozAsleep", "SonKandil/Billboard Sprite", m =>
            {
                m.CopyPropertiesFromMaterial(drawing);
                m.SetFloat("_Frame", 11f);
                m.SetFloat("_MinLight", .34f);
                m.SetColor("_OutlineColor", Color.clear);
                m.enableInstancing = true;
            });
            Object.DestroyImmediate(drawing);
            GameObject lift = F.Child(root, "Lift", Vector3.zero, Unseen);
            F.Quad(lift, "Sprite", asleep, new Vector3(0f, F.GiantCell * .5f, 0f), Vector2.one * F.GiantCell, Unseen);
            F.Set(root.AddComponent<Slumber>(), "context", context, "encounter", fight, "sleeper", lift);
        }

        public static void Wolf(Item i, Vector3 at, Transform parent, JourneyContext context, JourneyDirector director, Dictionary<string, Encounter> fights)
        {
            var root = new GameObject("Bozkurt") { layer = Unseen };
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = .45f;
            agent.height = 1.4f;
            agent.acceleration = 40f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = .6f;
            agent.autoBraking = true;
            const float cell = 3.1f;
            GameObject drawing = F.Quad(root, "Sprite", F.Sprite("Kurt", "kurt", new Vector2(4f, 2f), new Color(.5f, .85f, 1f) * 3f, .62f), new Vector3(0f, cell * .5f, 0f), Vector2.one * cell, Unseen);
            var glow = F.Child(root, "Glow", new Vector3(0f, 1.3f, 0f), 0).AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(.55f, .8f, 1f);
            glow.intensity = 5f;
            glow.range = 7f;
            glow.shadows = LightShadows.None;
            var wolf = root.AddComponent<WolfGuide>();
            F.Set(wolf, "context", context, "director", director, "sprite", drawing.GetComponent<MeshRenderer>(),
                "howlCue", F.Voice("SFX_Wolf_Howl", 2, 14f, 150f), "biteCue", F.Voice("SFX_Wolf_Bite", 2, 5f, 40f));
            var o = new SerializedObject(wolf);
            SerializedProperty stops = o.FindProperty("stops");
            stops.arraySize = i.stops.Length;
            for (int k = 0; k < i.stops.Length; k++)
            {
                LevelAssembler.Stop s = i.stops[k];
                var place = new GameObject("Stop" + k).transform;
                place.SetParent(parent, false);
                place.position = new Vector3(s.x, s.y, s.z);
                SerializedProperty e = stops.GetArrayElementAtIndex(k);
                e.FindPropertyRelative("place").objectReferenceValue = place;
                e.FindPropertyRelative("until").objectReferenceValue = string.IsNullOrEmpty(s.until) ? null : fights[s.until];
                e.FindPropertyRelative("words").stringValue = s.words ?? "";
            }
            o.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A drawn pine, twice as tall as wide. The ones on the valley floor stop bullets and bodies.</summary>
        public static void Pine(Item i, Vector3 at, Transform parent)
        {
            int cell = int.Parse(i.kind);
            Material drawing = F.Mat("Pine_" + cell, "SonKandil/Billboard Sprite", m =>
            {
                m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + "pines.png"));
                m.SetVector("_Frames", new Vector4(4f, 1f));
                m.SetFloat("_Frame", cell);
                m.SetFloat("_MinLight", .16f);
                m.SetFloat("_MaxLight", 1.1f);
                m.enableInstancing = true;
            });
            F.Quad(parent.gameObject, "Pine", drawing, at + Vector3.up * (i.s * .5f - .15f), new Vector2(i.s * .5f, i.s), 0);
            if (!i.big) return;
            var trunk = new GameObject("Trunk") { layer = Environment };
            trunk.transform.SetParent(parent, false);
            trunk.transform.position = at + Vector3.up * 1.6f;
            var capsule = trunk.AddComponent<CapsuleCollider>();
            capsule.radius = i.s * .045f;
            capsule.height = 4f;
        }

        public static void Snow(Transform player)
        {
            var root = new GameObject("Snowfall");
            root.transform.position = player.position + Vector3.up * 9f;
            var ps = root.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = main.playOnAwake = main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .085f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.86f, .92f, 1f, 1f), new Color(.62f, .74f, .95f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 210f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(38f, 1f, 38f);
            ParticleSystem.VelocityOverLifetimeModule drift = ps.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(-1.5f, -.4f);
            drift.y = new ParticleSystem.MinMaxCurve(-2.4f, -1.5f);
            drift.z = new ParticleSystem.MinMaxCurve(-.5f, .5f);
            ParticleSystem.NoiseModule swirl = ps.noise;
            swirl.enabled = true;
            swirl.strength = .5f;
            swirl.frequency = .3f;
            var flakes = root.GetComponent<ParticleSystemRenderer>();
            flakes.maxParticleSize = .011f; // a flake at the lens stays a flake
            flakes.sharedMaterial = F.Mat("Snowflake", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.CopyPropertiesFromMaterial(F.Load<Material>("Assets/_Project/Materials/FX_Fire.mat"));
                m.SetTexture("_BaseMap", null);
                m.SetColor("_BaseColor", new Color(.8f, .88f, 1f, 1f));
            });
            F.Set(root.AddComponent<Snowfall>(), "target", player);
        }
    }
}

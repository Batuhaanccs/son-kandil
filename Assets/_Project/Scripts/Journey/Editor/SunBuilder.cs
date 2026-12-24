using System.Collections.Generic;
using System.Linq;
using SonKandil.Core.Pooling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using F = SonKandil.Journey.EditorTools.JourneyForge;
using Item = SonKandil.Journey.EditorTools.LevelAssembler.Item;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Everything the stolen sun needs: the glory around the wick, the black disc that cracks, the burning palace and the way out.</summary>
    public static partial class SunBuilder
    {
        private const int Projectile = 11;
        public static readonly Color Gold = new(1f, .80f, .42f);

        /// <summary>One coloured gradient from birth to end, opaque all along.</summary>
        public static Gradient Tones(params Color[] colors)
        {
            var g = new Gradient();
            g.SetKeys(colors.Select((c, i) => new GradientColorKey(c, colors.Length > 1 ? i / (colors.Length - 1f) : 0f)).ToArray(),
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }

        /// <summary>Material of a small flying light. `shape`: fx_soul (a comet) or fx_flame.</summary>
        public static Material Spark(string shape, float power) => F.Mat("Light_" + shape, "SonKandil/Soul Light", m =>
        {
            m.SetTexture("_MainTex", F.Load<Texture2D>(F.Art + shape + ".png"));
            m.SetColor("_Tint", Color.white * power);
        });

        public static Material Disc(string name, float size, float crack, float reach, float rays, float rayPower, float grid) =>
            F.Mat(name, "SonKandil/Sun Disc", m =>
            {
                m.SetFloat("_Size", size);
                m.SetFloat("_Crack", crack);
                m.SetFloat("_Reach", reach);
                m.SetFloat("_Rays", rays);
                m.SetFloat("_RayPower", rayPower);
                m.SetFloat("_Grid", grid);
            });

        /// <summary>A particle system whose particles are placed by a script, drawn as streaks along their way.</summary>
        public static ParticleSystem Streaks(GameObject parent, string name, int most, float stretch)
        {
            GameObject go = F.Child(parent, name, Vector3.zero, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;
            var draw = go.GetComponent<ParticleSystemRenderer>();
            draw.sharedMaterial = Spark("fx_soul", 2.4f);
            draw.renderMode = ParticleSystemRenderMode.Stretch;
            draw.lengthScale = 2f;
            draw.velocityScale = stretch;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Lights that fly up once, when something lets them go.</summary>
        public static ParticleSystem Freed(GameObject parent, Vector3 at, float radius, int count, float speed)
        {
            GameObject go = F.Child(parent, "Freed", at, 0);
            var ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .3f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(.22f, .5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.62f, .95f, 1f), new Color(1f, .86f, .5f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(count / 2)), new ParticleSystem.Burst(.25f, (short)(count / 4)), new ParticleSystem.Burst(.6f, (short)(count / 4)) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            ParticleSystem.VelocityOverLifetimeModule rise = ps.velocityOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.x = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            rise.y = new ParticleSystem.MinMaxCurve(1.6f, 4.2f);
            rise.z = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            ParticleSystem.NoiseModule sway = ps.noise;
            sway.enabled = true;
            sway.strength = 1.1f;
            sway.frequency = .35f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(.08f, 1f), new Keyframe(.7f, .8f), new Keyframe(1f, 0f)));
            var draw = go.GetComponent<ParticleSystemRenderer>();
            draw.sharedMaterial = Spark("fx_flame", 2.4f);
            draw.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>Gives the lamp in his hand its glory. Dark until a chapter fills it.</summary>
        public static SunLamp Kindling(HandLamp lamp, JourneyContext context, Transform flame)
        {
            if (!lamp.TryGetComponent(out SunLamp sun)) sun = lamp.gameObject.AddComponent<SunLamp>();
            Transform old = flame.Find("Halo");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            int hands = flame.GetComponentInChildren<MeshRenderer>(true).gameObject.layer;
            GameObject halo = F.Quad(flame.gameObject, "Halo", Disc("SunHalo", .07f, 1f, .5f, 9f, 1.1f, 60f), Vector3.up * .035f, Vector2.one * .26f, hands);
            halo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            halo.GetComponent<MeshRenderer>().enabled = false;
            if (!lamp.TryGetComponent(out AudioSource hum)) hum = lamp.gameObject.AddComponent<AudioSource>();
            hum.clip = F.Load<AudioClip>("Assets/_Project/Audio/SFX/Journey/SFX_Sun_Hum_Loop.wav");
            hum.outputAudioMixerGroup = F.Mixer("Ambience");
            hum.playOnAwake = false;
            hum.loop = true;
            hum.spatialBlend = 0f;
            hum.volume = 0f;
            Transform rig = context.transform.root;
            Camera hand = rig.GetComponentsInChildren<Camera>(true).First(c => c.name == "ViewmodelCamera");
            F.Set(lamp, "view", hand.transform.parent.GetComponent<Camera>(), "hands", hand);
            F.Set(sun, "context", context, "lamp", lamp, "halo", halo.GetComponent<MeshRenderer>(), "hum", hum, "burnCue", F.Voice("SFX_Sun_Burn", 3, 4f, 45f));
            return sun;
        }

        private static FallingSlab[] Slabs()
        {
            var all = new List<FallingSlab>();
            for (int n = 1; n <= 3; n++)
            {
                var root = new GameObject("Slab" + n) { layer = Projectile };
                root.AddComponent<PooledObject>();
                GameObject sign = F.Quad(root, "Sign", F.Mat("GroundSigil", "SonKandil/Ground Sigil", _ => { }), Vector3.up * .1f, Vector2.one, Projectile);
                sign.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var body = F.Child(root, "Body", Vector3.up * 20f, 0).transform;
                LevelAssembler.Model("slab" + n, body, body.position, Quaternion.identity, 1.15f);
                F.Set(root.AddComponent<FallingSlab>(), "sign", sign.GetComponent<MeshRenderer>(), "body", body, "burst", F.Fx("FX_GateHit"), "landCue", F.Voice("SFX_Palace_Rock", 3, 9f, 90f));
                F.Save(root, "Slab" + n);
                all.Add(F.Load<GameObject>(F.Prefabs + "Slab" + n + ".prefab").GetComponent<FallingSlab>());
            }
            return all.ToArray();
        }

        /// <summary>Called last: everything that can go out in the fire is already in the scene.</summary>
        public static void Escape(Item i, Transform parent, JourneyContext context, JourneyDirector director, JourneyMusic music, Encounter lordFight, ChapterExit exit, Transform[] keep)
        {
            var root = new GameObject("Escape").transform;
            root.SetParent(parent, false);
            Transform rig = context.transform.root;
            var sunLamp = rig.GetComponentInChildren<SunLamp>(true);

            // What the line swallows: every light, flame, voice and picture of the level.
            var gone = new HashSet<GameObject>();
            bool Mine(Component c) => c.transform.IsChildOf(rig) || keep.Any(k => c.transform.IsChildOf(k));
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type != LightType.Directional && !Mine(l)) gone.Add(l.gameObject);
            foreach (ParticleSystem p in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (!Mine(p)) gone.Add(p.gameObject);
            foreach (AudioSource a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (!Mine(a)) gone.Add(a.gameObject);
            foreach (Pickup p in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) if (!Mine(p)) gone.Add(p.gameObject);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith("Mural_")) gone.Add(r.gameObject);
            Renderer[] stone = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => !Mine(r) && !gone.Contains(r.gameObject) && r.GetComponentInParent<Pickup>() == null).ToArray();

            // The black sun.
            GameObject sunGo = F.Child(root.gameObject, "StolenSun", new Vector3(i.x, i.y, i.z), 0);
            GameObject disc = F.Quad(sunGo, "Disc", Disc("SunStolen", .42f, 0f, .5f, 13f, .8f, 150f), Vector3.zero, Vector2.one * i.w, 0);
            disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Light glow = F.Child(sunGo, "Glow", Vector3.back * 2.5f, 0).AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Gold;
            glow.range = 95f;
            glow.intensity = 170f;
            glow.shadows = LightShadows.Hard;
            ParticleSystem splinters = F.Flames(sunGo, Vector3.zero, 3.4f, 5f);
            ParticleSystem.MainModule sparks = splinters.main;
            sparks.maxParticles = 400;
            sparks.startSpeed = new ParticleSystem.MinMaxCurve(4f, 15f);
            sparks.startSize = new ParticleSystem.MinMaxCurve(.25f, .9f);
            sparks.startLifetime = new ParticleSystem.MinMaxCurve(.7f, 1.8f);
            sparks.gravityModifier = .7f;
            ParticleSystem.EmissionModule none = splinters.emission;
            none.rateOverTime = 0f;
            ParticleSystem.ShapeModule ball = splinters.shape;
            ball.shapeType = ParticleSystemShapeType.Sphere;
            ball.radius = 3f;
            var sun = sunGo.AddComponent<StolenSun>();
            F.Set(sun, "context", context, "disc", disc.GetComponent<MeshRenderer>(), "glow", glow, "splinters", splinters, "stream", Streaks(sunGo, "Stream", 440, .05f),
                "crackCue", F.Voice("SFX_Sun_Crack", 0, 30f, 200f), "pourCue", F.Voice("SFX_Sun_Fill", 0, 30f, 200f), "tone", Tones(new Color(1f, .62f, .2f), new Color(1f, .86f, .5f), new Color(1f, .97f, .82f)));

            // The fire that follows.
            GameObject fireGo = F.Child(root.gameObject, "Devouring", Vector3.zero, 0);
            GameObject roarGo = F.Child(fireGo, "Roar", Vector3.zero, 0);
            F.Hum(roarGo, "SFX/Journey/SFX_Palace_Devour_Loop.wav", .9f, 9f, 75f);
            var roar = roarGo.GetComponent<AudioSource>();
            roar.playOnAwake = false;
            roar.priority = 30;
            ParticleSystem flakes = F.Flames(fireGo, Vector3.zero, 1f, 1f);
            flakes.name = "Flakes";
            ParticleSystem.MainModule ash = flakes.main;
            ash.maxParticles = 420;
            ash.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            ash.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 2f);
            ash.startSize = new ParticleSystem.MinMaxCurve(.08f, .34f);
            ParticleSystem.EmissionModule many = flakes.emission;
            many.rateOverTime = 130f;
            ParticleSystem.ShapeModule band = flakes.shape;
            band.shapeType = ParticleSystemShapeType.Box;
            band.scale = new Vector3(44f, 16f, 7f);
            band.rotation = Vector3.zero;
            ParticleSystem.VelocityOverLifetimeModule draught = flakes.velocityOverLifetime;
            draught.enabled = true;
            draught.space = ParticleSystemSimulationSpace.World;
            draught.x = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            draught.y = new ParticleSystem.MinMaxCurve(1f, 5f);
            draught.z = new ParticleSystem.MinMaxCurve(-7f, -1f);
            ParticleSystem.NoiseModule whirl = flakes.noise;
            whirl.enabled = true;
            whirl.strength = 1.6f;
            whirl.frequency = .4f;
            Light blaze = F.Child(fireGo, "Blaze", Vector3.zero, 0).AddComponent<Light>();
            blaze.type = LightType.Point;
            blaze.color = new Color(1f, .47f, .14f);
            blaze.range = 46f;
            blaze.shadows = LightShadows.None;
            var fire = fireGo.AddComponent<Devouring>();
            F.Set(fire, "context", context, "director", director, "flakes", flakes, "blaze", blaze, "roar", roar, "swallowed", gone.ToArray(), "stone", stone);

            // The lights that know the way.
            GameObject streamGo = F.Child(root.gameObject, "Souls", Vector3.zero, 0);
            var souls = streamGo.AddComponent<SoulStream>();
            Vector3[] way = i.stops.Select(s => new Vector3(s.x, s.y, s.z)).ToArray();
            F.Set(souls, "context", context, "lights", Streaks(streamGo, "Lights", 180, .03f), "road.points", way,
                "tone", Tones(new Color(1f, .78f, .36f), new Color(1f, .93f, .7f), new Color(.66f, .95f, 1f), new Color(1f, .82f, .45f)));
            var rocks = F.Child(root.gameObject, "RockFall", Vector3.zero, 0).AddComponent<RockFall>();
            F.Set(rocks, "context", context, "way", souls, "slabs", Slabs());

            // The way up.
            GameObject up = F.Child(root.gameObject, "WayUp", Vector3.zero, 0);
            exit.transform.SetParent(up.transform, true);
            Vector3 foot = exit.transform.position;
            GameObject shaft = F.Quad(up, "Shaft", F.Mat("LightShaft", "SonKandil/Light Shaft", _ => { }), new Vector3(foot.x, i.ry, foot.z), new Vector2(6.4f, 27f), 0);
            shaft.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Light day = F.Child(up, "Day", new Vector3(foot.x, i.ry + 7f, foot.z), 0).AddComponent<Light>();
            day.type = LightType.Point;
            day.color = Gold;
            day.range = 34f;
            day.intensity = 60f;
            day.shadows = LightShadows.None;

            // Beats along the road: words, voices, and places to wake up at.
            var escape = root.gameObject.AddComponent<SunEscape>();
            F.Set(escape, "context", context, "director", director, "music", music, "lordFight", lordFight, "sun", sun, "lamp", sunLamp, "fire", fire, "souls", souls,
                "rocks", rocks, "wayUp", up, "origin", i.rz);
            var o = new SerializedObject(escape);
            string[] lines = i.text.Split('|');
            o.FindProperty("crackWords").stringValue = lines[0];
            o.FindProperty("sunWords").stringValue = lines[1];
            o.FindProperty("runWords").stringValue = lines[2];
            LevelAssembler.Stop[] marked = i.stops.Where(s => !string.IsNullOrEmpty(s.words) || !string.IsNullOrEmpty(s.until)).ToArray();
            SerializedProperty beats = o.FindProperty("beats");
            beats.arraySize = marked.Length;
            for (int k = 0; k < marked.Length; k++)
            {
                LevelAssembler.Stop s = marked[k];
                SerializedProperty b = beats.GetArrayElementAtIndex(k);
                b.FindPropertyRelative("z").floatValue = s.z;
                b.FindPropertyRelative("words").stringValue = s.words ?? "";
                b.FindPropertyRelative("shake").floatValue = 0f;
                b.FindPropertyRelative("cue").objectReferenceValue = null;
                b.FindPropertyRelative("from").objectReferenceValue = null;
                b.FindPropertyRelative("wake").objectReferenceValue = null;
                if (s.until == "wake")
                {
                    Transform wake = F.Child(root.gameObject, "Wake" + k, new Vector3(s.x, s.y + .1f, s.z), 0).transform;
                    wake.rotation = Quaternion.Euler(0f, 180f, 0f);
                    b.FindPropertyRelative("wake").objectReferenceValue = wake;
                }
                else if (s.until == "scream") // the face of the palace cries out as it burns
                {
                    b.FindPropertyRelative("cue").objectReferenceValue = F.Voice("SFX_Erlik_Death", 0, 16f, 180f);
                    b.FindPropertyRelative("from").objectReferenceValue = F.Child(root.gameObject, "Mouth", new Vector3(0f, 14f, 121f), 0).transform;
                    b.FindPropertyRelative("shake").floatValue = 1.6f;
                }
            }
            o.ApplyModifiedPropertiesWithoutUndo();

            // Everything that keeps a stolen light lets it go.
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                bool tree = t.name == "Prop_poplar";
                if (!tree && t.name != "Prop_cage") continue;
                Bounds b = new(t.position, Vector3.zero);
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                GameObject keeper = F.Child(root.gameObject, "Kept", tree ? new Vector3(b.center.x, b.max.y - 4f, b.center.z) : b.center, 0);
                F.Set(keeper.AddComponent<SoulRelease>(), "context", context, "sun", sunLamp, "lights", Freed(keeper, Vector3.zero, tree ? 4f : .5f, tree ? 150 : 14, tree ? 5f : 2f),
                    "cue", tree ? F.Voice("SFX_Growth", 3, 12f, 70f) : null, "reach", tree ? 20f : 26f);
            }
        }
    }
}

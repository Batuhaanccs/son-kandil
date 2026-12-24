using System.Collections.Generic;
using System.Linq;
using SonKandil.Input;
using SonKandil.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using F = SonKandil.Journey.EditorTools.JourneyForge;
using Item = SonKandil.Journey.EditorTools.LevelAssembler.Item;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>The last chapter: the land that wakes, the lost ones, the world tree and the morning.</summary>
    public static class DawnBuilder
    {
        private const string Tree = "Assets/_Project/Art/Journey/Levels/UluKayin.skm";
        private static readonly Color Soul = new(1f, .84f, .5f);

        private static readonly string[] Names =
        {
            "Aybüke", "Kökbörü", "Selcen", "Tuğrul", "Burla", "Bamsı", "Banu", "Çiçek", "Yiğenek", "Umut", "Ece", "Alpagut", "Gökçe", "İlbilge", "Sungur", "Turna", "Aydoğdu", "Bengü",
            "Karaca", "Oğuz", "Asya", "Beyrek", "Sevinç", "Tomris", "Kaya", "Ayaz", "Güneş", "Bora", "Dirse", "Ilgın", "Mete", "Ayça", "Toygar", "Yıldız", "Barçın", "Emren", "Çağrı", "Sırma",
            "Begil", "Defne", "Kutlu", "Aslı", "Kerem", "Tolun", "Ulaş", "Nergis", "Sarp", "Elif", "Kazan", "Öykü", "Baybars", "İnci", "Göktuğ", "Hilal", "Aruz", "Zeynep", "Tekin", "Esen",
            "Boğaç", "Gülce", "Ertuğrul", "Suna", "Alp", "Deniz", "Uruz", "Ayla", "Dumrul", "Bahar", "Seyfi", "Pınar", "Korkut", "Ömür", "Yunus", "Umay", "Satı", "Hızır"
        };

        public static void Build(LevelAssembler.Plan plan, GameObject rig, JourneyContext context, JourneyDirector director, JourneyMusic music, Transform ground, Encounter crowd)
        {
            Item[] Of(string type) => plan.items.Where(i => i.type == type).ToArray();
            Transform player = context.Player;
            var root = new GameObject("Dawn").transform;
            var sun = rig.GetComponentInChildren<SunLamp>(true);
            F.Set(sun, "fromTheStart", true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sun);

            var land = F.Child(root.gameObject, "LivingLand", Vector3.zero, 0).AddComponent<LivingLand>();
            F.Set(land, "context", context, "sun", sun, "meadow", F.Load<Texture2D>(F.Art + "t_meadow.png"), "growCue", F.Voice("SFX_Growth", 3, 12f, 70f));
            SoulFlock flock = Flock(root, context, director, plan.items.Count(i => i.type == "lost") + crowd.CreatureCount, crowd);
            Sow(root, plan, ground);
            foreach (Item i in Of("lost")) Lost(i, root, context, land, sun, flock);
            foreach (Item i in Of("spring")) Water(i, root, context, land);
            foreach (Light cold in SceneManager.GetActiveScene().GetRootGameObjects().First(g => g.name == "Lights").GetComponentsInChildren<Light>())
                F.Set(cold.gameObject.AddComponent<ColdLight>(), "land", land);
            Finale(plan, root, rig, context, director, music, player, land, flock, sun, crowd);
        }

        private static SoulFlock Flock(Transform root, JourneyContext context, JourneyDirector director, int total, Encounter crowd)
        {
            GameObject go = F.Child(root.gameObject, "SoulFlock", Vector3.zero, 0);
            ParticleSystem lights = SunBuilder.Streaks(go, "Lights", 130, 0f);
            var draw = lights.GetComponent<ParticleSystemRenderer>();
            draw.sharedMaterial = SunBuilder.Spark("fx_flame", 2.4f);
            draw.renderMode = ParticleSystemRenderMode.Billboard;
            var flock = go.AddComponent<SoulFlock>();
            F.Set(flock, "context", context, "director", director, "lights", lights, "names", Names, "total", total, "crowd", crowd,
                "tone", SunBuilder.Tones(new Color(1f, .7f, .3f), new Color(1f, .9f, .6f), new Color(.75f, .95f, 1f), new Color(1f, .78f, .4f)));
            return flock;
        }

        // ---- What grows ---------------------------------------------------------------------------

        private static Material Plants(string name, string sheet, float through) => F.Mat(name, "SonKandil/Meadow", m =>
        {
            m.SetTexture("_MainTex", F.Load<Texture2D>(F.Art + sheet + ".png"));
            m.SetFloat("_Through", through);
        });

        private static void Sow(Transform root, LevelAssembler.Plan plan, Transform ground)
        {
            var meadow = F.Child(root.gameObject, "Meadow", Vector3.zero, 0).AddComponent<Meadow>();
            Item[] ways = plan.items.Where(i => i.type == "meadow").ToArray();
            Vector3[] Line(Item i) => i.stops.Select(s => new Vector3(s.x, 0f, s.z)).ToArray();
            var bare = plan.items.Where(i => i.type is "altar" or "hearth" || i.type == "prop" && i.kind == "hearth").Select(i => new Vector3(i.x, i.z, i.type == "altar" ? 2.6f : 1.6f)).ToList();
            bare.AddRange(plan.items.Where(i => i.type == "spring").Select(i => new Vector3(i.x, i.z, Mathf.Min(i.w, i.d) * .46f)));
            F.Set(meadow, "plants", Plants("Meadow", "plants", .7f), "blossoms", Plants("Blossom", "blossom", .9f), "ground", ground,
                "way.points", Line(ways.First(i => i.kind == "way")), "bare", bare.ToArray());

            var o = new SerializedObject(meadow);
            Item[] roads = ways.Where(i => i.kind == "road").ToArray();
            SerializedProperty paved = o.FindProperty("paved");
            paved.arraySize = roads.Length;
            for (int r = 0; r < roads.Length; r++)
            {
                SerializedProperty points = paved.GetArrayElementAtIndex(r).FindPropertyRelative("points");
                Vector3[] line = Line(roads[r]);
                points.arraySize = line.Length;
                for (int k = 0; k < line.Length; k++) points.GetArrayElementAtIndex(k).vector3Value = line[k];
            }
            // Cell of the sheet, how common, how strongly it keeps to its patches, height.
            (int cell, float share, float patchy, Vector2 height)[] kinds =
            {
                (0, 1f, 0f, new Vector2(.45f, .95f)), (1, .16f, .6f, new Vector2(.8f, 1.35f)), (2, .24f, .9f, new Vector2(.5f, .9f)), (3, .2f, .9f, new Vector2(.45f, .75f)),
                (4, .2f, .9f, new Vector2(.4f, .7f)), (5, .2f, .9f, new Vector2(.5f, .8f)), (6, .05f, .7f, new Vector2(.9f, 1.5f)), (7, .14f, .9f, new Vector2(.7f, 1.1f))
            };
            SerializedProperty all = o.FindProperty("kinds");
            all.arraySize = kinds.Length;
            for (int k = 0; k < kinds.Length; k++)
            {
                SerializedProperty e = all.GetArrayElementAtIndex(k);
                e.FindPropertyRelative("cell").intValue = kinds[k].cell;
                e.FindPropertyRelative("share").floatValue = kinds[k].share;
                e.FindPropertyRelative("patchy").floatValue = kinds[k].patchy;
                e.FindPropertyRelative("height").vector2Value = kinds[k].height;
            }
            Vector4[] twigs = Twigs();
            SerializedProperty tips = o.FindProperty("twigs");
            tips.arraySize = twigs.Length;
            for (int k = 0; k < twigs.Length; k++) tips.GetArrayElementAtIndex(k).vector4Value = twigs[k];
            o.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Places on the upper branches of every dead tree, as far from each other as they go.</summary>
        private static Vector4[] Twigs()
        {
            var all = new List<Vector4>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.InstanceID).Where(t => t.name == "Prop_deadtree"))
            {
                var tips = new List<Vector3>();
                foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 v in f.sharedMesh.vertices) tips.Add(f.transform.TransformPoint(v));
                float low = tips.Min(p => p.y), high = tips.Max(p => p.y), tall = high - low;
                tips = tips.Where(p => p.y > low + tall * .42f).ToList();
                if (tips.Count == 0) continue;
                var chosen = new List<Vector3> { tips.OrderByDescending(p => p.y).First() };
                int want = Mathf.Clamp(Mathf.RoundToInt(tall * 6f), 16, 46);
                while (chosen.Count < want)
                {
                    Vector3 next = tips.OrderByDescending(p => chosen.Min(c => (c - p).sqrMagnitude)).First();
                    if (chosen.Min(c => (c - next).sqrMagnitude) < .05f) break;
                    chosen.Add(next);
                }
                foreach (Vector3 p in chosen) all.Add(new Vector4(p.x, p.y + .1f, p.z, Mathf.Clamp(tall * .24f, .8f, 1.9f)));
            }
            return all.ToArray();
        }

        // ---- Who was lost -------------------------------------------------------------------------

        private static void Lost(Item i, Transform root, JourneyContext context, LivingLand land, SunLamp sun, SoulFlock flock)
        {
            GameObject body = F.Load<GameObject>(F.Prefabs + "Fiend_" + i.kind + ".prefab");
            var source = body.transform.Find("Lift/Sprite").GetComponent<MeshRenderer>();
            float cell = source.transform.localScale.y;
            Material shadow = Object.Instantiate(source.sharedMaterial);
            Material mat = F.Mat("Lost_" + i.kind, "SonKandil/Billboard Sprite", m =>
            {
                m.CopyPropertiesFromMaterial(shadow);
                m.SetColor("_BaseColor", new Color(.40f, .42f, .62f));
                m.SetColor("_EmissionColor", new Color(.35f, .75f, 1f) * .9f);
                m.SetFloat("_MinLight", .12f);
                m.SetFloat("_FarLift", 0f);
                m.SetColor("_RimColor", new Color(.5f, .7f, 1f));
                m.SetColor("_OutlineColor", new Color(.45f, .65f, 1f, .5f));
                m.SetColor("_FlashColor", new Color(2.4f, 1.5f, .6f));
                m.SetColor("_DissolveColor", new Color(4.2f, 2.5f, .7f));
                m.enableInstancing = true;
            });
            Object.DestroyImmediate(shadow);
            var go = new GameObject("Lost_" + i.kind) { layer = 2 };
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(new Vector3(i.x, i.y, i.z), Quaternion.Euler(0f, i.yaw, 0f));
            GameObject drawing = F.Quad(go, "Sprite", mat, new Vector3(0f, cell * .5f, 0f), Vector2.one * cell, 2);
            ParticleSystem flakes = F.Flames(go, Vector3.up * cell * .42f, cell * .24f, cell * .8f);
            F.Set(go.AddComponent<LostSoul>(), "context", context, "land", land, "sun", sun, "flock", flock, "drawing", drawing.GetComponent<MeshRenderer>(), "flakes", flakes,
                "burnCue", F.Voice("SFX_Sun_Burn", 3, 4f, 45f), "heart", cell * .45f);
        }

        private static void Water(Item i, Transform root, JourneyContext context, LivingLand land)
        {
            GameObject go = F.Child(root.gameObject, i.id, new Vector3(i.x, i.y, i.z), 0);
            GameObject sheet = F.Quad(go, "Water", F.Mat("SpringWater", "SonKandil/Still Water", m =>
            {
                m.SetColor("_Deep", new Color(.03f, .17f, .24f, .88f));
                m.SetColor("_Shine", new Color(.65f, .85f, .95f));
                m.SetFloat("_Flow", .3f);
            }), Vector3.zero, new Vector2(i.w * 1.5f, i.d * 1.5f), 0);
            sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sheet.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            F.Hum(go, "Ambience/AMB_Spring_Loop.wav", .5f, 4f, 26f);
            var murmur = go.GetComponent<AudioSource>();
            murmur.playOnAwake = false;
            F.Set(go.AddComponent<Spring>(), "context", context, "land", land, "water", sheet.transform, "murmur", murmur, "riseCue", F.Voice("SFX_Growth", 3, 12f, 70f));
        }

        // ---- The morning --------------------------------------------------------------------------

        private static void Finale(LevelAssembler.Plan plan, Transform root, GameObject rig, JourneyContext context, JourneyDirector director, JourneyMusic music, Transform player,
            LivingLand land, SoulFlock flock, SunLamp sun, Encounter crowd)
        {
            Item stone = plan.items.First(i => i.type == "altar"), place = plan.items.First(i => i.type == "tree"), inn = plan.items.First(i => i.kind == "han");
            Vector3 at = new(stone.x, stone.y, stone.z), foot = new(place.x, place.y, place.z);

            // The hearth and the lamp as it stands on it.
            GameObject altarGo = F.Child(root.gameObject, "Altar", at, 2);
            GameObject hearth = LevelAssembler.Model("altar", altarGo.transform, at, Quaternion.identity, 1f);
            foreach (MeshFilter f in hearth.GetComponentsInChildren<MeshFilter>())
            {
                f.gameObject.layer = 6;
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            float top = hearth.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y);
            GameObject standing = F.Child(altarGo, "Standing", Vector3.up * (top - at.y), 0);
            LevelAssembler.Model("kandil", standing.transform, standing.transform.position, Quaternion.identity, 1f);
            float wick = standing.GetComponentsInChildren<Renderer>().Max(r => r.bounds.max.y);
            LevelAssembler.Fire(standing.transform, new Vector3(at.x, wick - .08f, at.z), 1.5f);
            GameObject glory = F.Quad(standing, "Glory", SunBuilder.Disc("SunGlory", .05f, 1f, .5f, 9f, 1f, 72f), Vector3.up * (wick - top + .05f), Vector2.one * 3.2f, 0);
            glory.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var reach = altarGo.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.radius = 3.6f;
            var input = AssetDatabase.FindAssets("t:InputReader").Select(g => AssetDatabase.LoadAssetAtPath<InputReader>(AssetDatabase.GUIDToAssetPath(g))).First();
            var altar = altarGo.AddComponent<Altar>();
            F.Set(altar, "input", input, "context", context, "director", director, "standing", standing);

            WorldTree tree = Birch(root, foot, context, flock);

            // The inn at the end of the road.
            Transform han = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).First(t => t.name == "Prop_han");
            Transform left = han.GetComponentsInChildren<Transform>().First(t => t.name == "LeafL"), right = han.GetComponentsInChildren<Transform>().First(t => t.name == "LeafR");
            foreach (MeshFilter f in han.GetComponentsInChildren<MeshFilter>())
            {
                if (f.transform == left || f.transform == right) continue;
                f.gameObject.layer = 6;
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            Quaternion facing = Quaternion.Euler(0f, inn.yaw, 0f);
            Vector3 door = (left.position + right.position) * .5f;
            GameObject gateGo = F.Child(root.gameObject, "InnGate", door, 0);
            gateGo.transform.rotation = facing;
            GameObject shut = F.Child(gateGo, "Shut", Vector3.up * 3.5f, 6);
            var bar = shut.AddComponent<BoxCollider>();
            bar.size = new Vector3(5.4f, 7f, .6f);
            // The court is a painting at the end of the vaulted passage.
            GameObject court = F.Quad(gateGo, "Court", F.Mat("InnCourt", "Universal Render Pipeline/Unlit", m => m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + "han_avlu.png"))), new Vector3(0f, 4.55f, -8.4f), new Vector2(13.8f, 9.2f), 0);
            court.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            court.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Light Warm(string name, Vector3 place, float power, float range)
            {
                Light warm = F.Child(gateGo, name, place, 0).AddComponent<Light>();
                warm.type = LightType.Point;
                warm.color = new Color(1f, .74f, .40f);
                warm.range = range;
                warm.intensity = power;
                warm.shadows = LightShadows.None;
                return warm;
            }
            Light[] warms = { Warm("Threshold", new Vector3(0f, 3f, 2.6f), 16f, 17f), Warm("Passage", new Vector3(0f, 3.6f, -3.4f), 12f, 11f) };
            GameObject way = F.Child(gateGo, "Home", new Vector3(0f, 1.8f, -4.2f), 2);
            var zone = way.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(6f, 4f, 2f);
            F.Set(way.AddComponent<ChapterExit>(), "director", director);
            var gate = gateGo.AddComponent<InnGate>();
            F.Set(gate, "context", context, "left", left, "right", right, "court", court.GetComponent<MeshRenderer>(), "lights", warms, "exit", zone, "shut", bar, "openCue", F.Cue("SFX_Gate_Break"));
            Transform view = F.Child(root.gameObject, "ViewPlace", new Vector3(-1.2f, at.y - 3.6f, -66f), 0).transform, vista = F.Child(root.gameObject, "Vista", new Vector3(35f, 20f, -160f), 0).transform;
            Transform wait = F.Child(gateGo, "WolfPlace", new Vector3(3.4f, .2f, 5.5f), 0).transform;

            // The sky, and what flies in it.
            Material sky = RenderSettings.skybox;
            sky.SetTexture("_Second", F.Load<Texture2D>(F.Art + "s_dawn.png"));
            const float azimuth = 138f;
            sky.SetFloat("_Yaw", azimuth);
            sky.SetFloat("_Blend", 0f);
            EditorUtility.SetDirty(sky);
            GameObject disc = F.Quad(root.gameObject, "Sun", SunBuilder.Disc("SunRisen", .62f, 1f, .36f, 17f, .45f, 170f), Vector3.back * 300f, Vector2.one * 150f, 0);
            disc.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_Core", new Color(2.6f, 2.0f, 1.0f));
            disc.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_Corona", new Color(1.5f, .8f, .25f));
            disc.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Horizon", 1f);
            disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Material Bird(string name, string sheet, Vector2 frames, float light_) => F.Mat("Sprite_" + name, "SonKandil/Billboard Sprite", m =>
            {
                m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + sheet + ".png"));
                m.SetVector("_Frames", new Vector4(frames.x, frames.y));
                m.SetFloat("_MinLight", light_);
                m.SetFloat("_MaxLight", 1.15f);
                m.SetColor("_RimColor", new Color(1f, .85f, .55f));
                m.SetFloat("_RimStrength", .4f);
                m.SetColor("_DissolveColor", new Color(3.6f, 2.8f, 1.4f));
                m.enableInstancing = true;
            });
            FlyingDrawing Flyer(string name, Material m, Vector2 size, Vector3[] line, float seconds, int[] frames, float rate, float bob, bool dissolves, AnimationCurve pace)
            {
                GameObject go = F.Child(root.gameObject, name, line[0], 0);
                GameObject q = F.Quad(go, "Sprite", m, Vector3.zero, size, 0);
                q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var fly = go.AddComponent<FlyingDrawing>();
                F.Set(fly, "drawing", q.GetComponent<MeshRenderer>(), "road.points", line, "seconds", seconds, "frames", frames, "framesPerSecond", rate, "bob", bob, "dissolves", dissolves);
                var so = new SerializedObject(fly);
                so.FindProperty("pace").animationCurveValue = pace;
                so.ApplyModifiedPropertiesWithoutUndo();
                return fly;
            }
            var cranes = new List<FlyingDrawing>();
            Material crane = Bird("Turna", "turna", new Vector2(4f, 1f), .55f);
            for (int k = 0; k < 7; k++)
            {
                // A wedge, its point in front.
                int row = (k + 1) / 2, side = k % 2 == 0 ? 1 : -1;
                Vector3 off = new(row * 5.2f, side * row * 1.5f + (k % 3) * .4f, side * row * 3.4f);
                cranes.Add(Flyer("Turna" + k, crane, new Vector2(4.2f, 5.6f), new[] { new Vector3(105f, 24f, -128f) + off, new Vector3(35f, 31f, -140f) + off, new Vector3(-30f, 34f, -136f) + off, new Vector3(-120f, 44f, -110f) + off },
                    19f, new[] { 0, 1, 2, 3 }, 6.5f, .35f, false, AnimationCurve.Linear(0f, 0f, 1f, 1f)));
            }
            FlyingDrawing umay = Flyer("Umay", Bird("Umay", "umay", new Vector2(3f, 1f), .95f), Vector2.one * 15f,
                new[] { new Vector3(70f, 52f, -190f), new Vector3(42f, 24f, -138f), new Vector3(24f, 13f, -104f), new Vector3(16f, 14f, -88f), new Vector3(7f, 27f, -70f), new Vector3(-14f, 58f, -40f) },
                14f, new[] { 0, 1, 2, 1 }, 3.2f, .5f, true, new AnimationCurve(new Keyframe(0f, 0f, 1.7f, 1.7f), new Keyframe(.55f, .62f, .3f, .3f), new Keyframe(1f, 1f, 1.8f, 1.8f)));

            var birds = F.Child(root.gameObject, "Birds", Vector3.zero, 0).AddComponent<AudioSource>();
            birds.clip = F.Load<AudioClip>("Assets/_Project/Audio/Ambience/AMB_Dawn_Loop.wav");
            birds.outputAudioMixerGroup = F.Mixer("Ambience");
            birds.loop = true;
            birds.playOnAwake = false;
            birds.spatialBlend = 0f;

            var day = root.gameObject.AddComponent<Daybreak>();
            Camera hands = rig.GetComponentsInChildren<Camera>(true).First(c => c.name == "ViewmodelCamera");
            F.Set(day, "context", context, "director", director, "music", music, "altar", altar, "tree", tree, "land", land, "flock", flock, "lamp", sun, "crowd", crowd,
                "wolf", Object.FindFirstObjectByType<WolfGuide>(), "gate", gate, "gatePlace", wait, "viewPlace", view, "vista", vista, "umay", umay, "cranes", cranes.ToArray(),
                "motor", player.GetComponent<PlayerMotor>(), "look", player.GetComponent<PlayerLook>(), "arms", new MonoBehaviour[] { player.GetComponent<Arsenal>(), player.GetComponent<Yatagan>(), player.GetComponent<PlayerDash>() },
                "hands", hands, "glow", context.Lamp.GetComponent<Light>(), "hud", rig.GetComponentInChildren<JourneyHud>(true), "sun", RenderSettings.sun, "disc", disc.GetComponent<MeshRenderer>(), "azimuth", azimuth, "birds", birds,
                "giveCue", F.Cue("SFX_Kandil_Ignite"), "growCue", F.Voice("SFX_Tree_Rise", 0, 40f, 220f), "sunCue", F.Voice("SFX_Sunrise", 0, 60f, 300f), "wingCue", F.Voice("SFX_Umay_Wings", 0, 60f, 300f));
            string[] lines = stone.text.Split('|');
            var d = new SerializedObject(day);
            foreach ((string field, int n) in new[] { ("giveWords", 0), ("treeWords", 1), ("sunWords", 2), ("umayWords", 3), ("gateWords", 4) }) d.FindProperty(field).stringValue = lines[n];
            SerializedProperty h = d.FindProperty("morning");
            h.FindPropertyRelative("sun").colorValue = new Color(1f, .80f, .52f);
            h.FindPropertyRelative("fog").colorValue = new Color(.86f, .60f, .46f);
            h.FindPropertyRelative("skyAbove").colorValue = new Color(.62f, .66f, .76f);
            h.FindPropertyRelative("skyAside").colorValue = new Color(.74f, .58f, .48f);
            h.FindPropertyRelative("skyBelow").colorValue = new Color(.36f, .33f, .22f);
            h.FindPropertyRelative("strength").floatValue = 2.2f;
            h.FindPropertyRelative("density").floatValue = .0032f;
            h.FindPropertyRelative("pitchYaw").vector2Value = new Vector2(25f, azimuth - 180f);
            d.ApplyModifiedPropertiesWithoutUndo();
        }

        private static WorldTree Birch(Transform root, Vector3 foot, JourneyContext context, SoulFlock flock)
        {
            GameObject go = F.Child(root.gameObject, "UluKayin", foot, 0);
            var body = (GameObject)PrefabUtility.InstantiatePrefab(F.Load<GameObject>(Tree), go.transform);
            Material bark = F.Mat("Birch_Bark", "SonKandil/World Tree", m => m.SetTexture("_MainTex", F.Load<Texture2D>(F.Art + "t_birch.png")));
            Material leaves = F.Mat("Birch_Leaves", "SonKandil/World Tree", m =>
            {
                m.SetTexture("_MainTex", F.Load<Texture2D>(F.Art + "leaves.png"));
                m.SetFloat("_Leaves", 1f);
                m.EnableKeyword("_LEAVES");
            });
            foreach (MeshRenderer r in body.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = r.name == "Leaves" ? leaves : bark;
            var trunk = F.Child(go, "Trunk", Vector3.up * 6f, 6).AddComponent<CapsuleCollider>();
            trunk.radius = 2.3f;
            trunk.height = 16f;
            var heart = F.Child(go, "Heart", new Vector3(0f, 14f, 5f), 0).AddComponent<Light>();
            heart.type = LightType.Point;
            heart.color = new Color(1f, .74f, .38f);
            heart.range = 42f;
            heart.shadows = LightShadows.None;

            // One lamp for every place the tree offers: x, y, z, birth of its branch, length of its cord.
            Material cord = LevelAssembler.PropMaterial("J_Dark");
            var lamps = new List<GameObject>();
            var births = new List<float>();
            foreach (string line in F.Load<TextAsset>("Assets/_Project/Art/Journey/Levels/UluKayin_Lamps.txt").text.Split('\n'))
            {
                float[] v = line.Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                if (v.Length < 5) continue;
                GameObject lamp = F.Child(go, "Lamp", new Vector3(v[0], v[1], v[2]), 0);
                LevelAssembler.Model("hanginglamp", lamp.transform, lamp.transform.position, Quaternion.Euler(0f, v[0] * 40f, 0f), 1f);
                GameObject string_ = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(string_.GetComponent<Collider>());
                string_.name = "Cord";
                string_.transform.SetParent(lamp.transform, false);
                string_.transform.localPosition = Vector3.up * v[4] * .5f;
                string_.transform.localScale = new Vector3(.035f, v[4], .035f);
                string_.GetComponent<MeshRenderer>().sharedMaterial = cord;
                foreach (Renderer r in lamp.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                lamps.Add(lamp);
                births.Add(v[3]);
            }
            var tree = go.AddComponent<WorldTree>();
            F.Set(tree, "context", context, "flock", flock, "parts", body.GetComponentsInChildren<MeshRenderer>(), "trunk", trunk, "lamps", lamps.ToArray(), "births", births.ToArray(),
                "heart", heart, "lampCue", F.Cue("SFX_Wick_Catch"));
            return tree;
        }
    }
}

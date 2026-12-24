using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SonKandil.Combat;
using SonKandil.Input;
using SonKandil.Player;
using SonKandil.Rendering;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using F = SonKandil.Journey.EditorTools.JourneyForge;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Turns a level plan (JSON: placements, light, sky) and its carved mesh into a finished, baked scene.</summary>
    public static class LevelAssembler
    {
        [Serializable] public class Plan { public Meta meta; public Item[] items; }
        [Serializable] public class Meta
        {
            public string name, numeral, title, epigraph, next, mesh, music, calm, fight, bed; public float calmVolume, fightVolume, bedVolume;
            public RockPlan rock; public SkyPlan sky; public SunPlan sun; public FogPlan fog; public AmbientPlan ambient; public float killY; public int arms; public string painting, closing, closingPainting; public bool snow, noGift; public MoodPlan[] moods; public TalePlan[] prologue, ending;
        }
        [Serializable] public class TalePlan { public string art, words; }
        [Serializable] public class RockPlan { public string name, wall, floor, masonry, masonryFloor; public float[] scale, tint; }
        [Serializable] public class SkyPlan { public string name, painting; public float[] zenith, ground; public float arc, top; }
        [Serializable] public class SunPlan { public float yaw, pitch, intensity; public float[] color; }
        [Serializable] public class MoodPlan { public float[] light, fog; public float strength, blend, density, ambient; }
        [Serializable] public class FogPlan { public float[] color; public float density; }
        [Serializable] public class AmbientPlan { public float[] sky, equator, ground; }
        [Serializable] public class Point { public string fiend; public float x, y, z, yaw, delay; public int wave; public bool asleep; }
        [Serializable] public class Stop { public float x, y, z; public string until, words; }
        [Serializable] public class Item
        {
            public string type, kind, id, text, music, key;
            public float x, y, z, yaw, w, h, d, hgt, s, seconds, damage, rx, ry, rz;
            public bool open, big, auto, hand;
            public string[] seals, rewards, requires;
            public Stop[] stops;
            public float[] color;
            public Point[] points;
        }

        private const string Models = "Assets/_Project/Art/Journey/Models/Prop_";
        private const string RigPath = F.Prefabs + "JourneyRig.prefab";

        /// <summary>Building replaces the open scene, so it refuses to run while anything is unsaved.</summary>
        public static void RequireSavedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Unsaved changes in scene '" + SceneManager.GetSceneAt(i).name + "'. Save or discard them first.");
        }

        private static Color C(float[] a) => new(a[0], a[1], a[2]);
        private static T Prefab<T>(string name) where T : Component => F.Load<GameObject>(F.Prefabs + name + ".prefab").GetComponent<T>();

        // ---- Rig: player, cameras and services shared by every chapter ----------------------------

        /// <summary>Copies the player, cameras, audio and effects out of the watch scene with their links intact.</summary>
        public static void BuildRig()
        {
            RequireSavedScenes();
            Scene watch = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Kervansaray.unity", OpenSceneMode.Single);
            GameObject Root(string n) => watch.GetRootGameObjects().First(g => g.name == n);
            var holder = new GameObject("Hold");
            foreach (string n in new[] { "Main Camera", "Player", "FPS Camera", "Systems" })
            {
                GameObject g = Root(n);
                if (PrefabUtility.IsPartOfPrefabInstance(g)) PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                g.transform.SetParent(holder.transform, true);
            }
            GameObject rig = UnityEngine.Object.Instantiate(holder);
            rig.name = "JourneyRig";
            Transform player = rig.transform.Find("Player"), systems = rig.transform.Find("Systems");
            // Services the journey does not use.
            foreach (string n in new[] { "AI", "GameFlow", "Waves", "Economy", "Caravan", "Omens", "Audio/Music", "Audio/AmbienceCrickets", "Audio/AmbienceWind", "Rendering/Lightning" })
            {
                Transform t = systems.Find(n);
                if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
            string[] off = { "InputModeSwitcher", "OmenAtmosphereDriver", "CombatHitstop", "DayNightLighting", "HordeAudio", "WalletAudio",
                "RifleScope", "PlayerClimb", "PlayerRitual", "PlayerCarry", "WeaponEngravingVisual", "PlayerWeaponController", "DebugNightSkip", "HealthDeathRelay", "PlayerInteractor" };
            foreach (string type in off) // in this order: some of them require each other
                foreach (MonoBehaviour b in rig.GetComponentsInChildren<MonoBehaviour>(true))
                    if (b != null && b.GetType().Name == type) UnityEngine.Object.DestroyImmediate(b);

            Camera view = rig.transform.Find("Main Camera").GetComponent<Camera>();
            var motor = player.GetComponent<PlayerMotor>();
            var look = player.GetComponent<PlayerLook>();
            var health = player.GetComponent<Health>();
            var effects = player.GetComponent<PlayerCameraEffects>();
            var viewmodel = rig.GetComponentInChildren<WeaponViewmodel>(true);
            var input = AssetDatabase.FindAssets("t:InputReader").Select(g => AssetDatabase.LoadAssetAtPath<InputReader>(AssetDatabase.GUIDToAssetPath(g))).First();
            var movement = F.Asset<PlayerMovementSettings>("JourneyMovement", m => EditorUtility.CopySerialized(
                F.Load<PlayerMovementSettings>("Assets/_Project/Data/Player/PlayerMovementSettings.asset"), m));
            F.Set(movement, "walkSpeed", 8.2f, "sprintSpeed", 11.2f, "jumpHeight", 1.5f);
            F.Set(motor, "settings", movement, "recoveryHeight", -200f);
            F.Set(health, "invulnerabilityAfterHit", .05f);
            F.Set(player.GetComponent<PlayerDash>(), "cooldown", 1.1f, "distance", 5.5f, "damage", 0f, "knockbackSpeed", 4f, "stunSeconds", 0f);

            ArmData[] order = { F.Load<ArmData>(F.Data + "Arm_Kubur.asset"), F.Load<ArmData>(F.Data + "Arm_Alaybozan.asset"), F.Load<ArmData>(F.Data + "Arm_Zemberek.asset"),
                F.Load<ArmData>(F.Data + "Arm_Humbara.asset"), F.Load<ArmData>(F.Data + "Arm_Yada.asset") };
            var contextGo = new GameObject("Journey");
            contextGo.transform.SetParent(rig.transform, false);
            var context = contextGo.AddComponent<JourneyContext>();
            F.Set(context, "hardship", F.Hardships());
            var boons = player.gameObject.AddComponent<Boons>();
            F.Set(boons, "all", F.AllBoons(), "health", player.GetComponent<Health>(), "dash", player.GetComponent<PlayerDash>());
            F.Set(context, "boons", boons);
            F.Set(look, "lookSpeed", F.LookSpeed());
            Transform eye = look.CameraRoot;
            var lampGo = new GameObject("HandLamp");
            lampGo.transform.SetParent(eye, false);
            lampGo.transform.localPosition = new Vector3(-.4f, .05f, .7f);
            var glow = lampGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .73f, .45f);
            glow.shadows = LightShadows.None;
            glow.cullingMask = ~0;
            var lamp = lampGo.AddComponent<HandLamp>();
            F.Set(lamp, "input", input, "context", context, "owner", health, "glow", glow, "burstEffect", Prefab<SonKandil.Core.Pooling.PooledObject>("FX_LampBurst"),
                "burstCue", F.Cue("SFX_Kandil_Ignite"), "emptyCue", F.Cue("SFX_Wick_Click"), "emberCue", F.Cue("SFX_Wick_Catch"));

            Pickup P(string n) => Prefab<Pickup>("Pickup_" + n);
            F.Set(context, "player", player, "playerHealth", health, "lamp", lamp, "pool", rig.GetComponentInChildren<SonKandil.Core.Pooling.PrefabPool>(true),
                "sound", F.Channel<SonKandil.Core.Audio.SoundEventChannel>("SoundEvent"), "shake", F.Channel<SonKandil.Core.Events.ScreenShakeEventChannel>("ScreenShakeEvent"),
                "noise", F.Channel<SonKandil.Core.Noise.NoiseEventChannel>("NoiseEvent"), "emberPrefab", Prefab<EmberMote>("Ember"),
                "dropPrefabs", new UnityEngine.Object[] { P("Vigor"), P("Kimiz"), P("Bullets"), P("Shells"), P("Bolts"), P("Bombs"), P("Storm") });

            var arsenal = player.gameObject.AddComponent<Arsenal>();
            F.Set(context, "arsenal", arsenal);
            F.Set(player.gameObject.AddComponent<FallGuard>(), "motor", motor, "health", health);
            F.Set(arsenal, "castCue", F.Cue("SFX_Wick_Click"), "input", input, "context", context, "owner", health, "motor", motor, "look", look, "cameraEffects", effects, "viewmodel", viewmodel,
                "aim", eye, "arms", order, "lightning", F.Load<GameObject>("Assets/_Project/Prefabs/Effects/FX_Tracer.prefab").GetComponent<TracerEffect>());
            JourneyArms arms = JourneyArmsBuilder.Build(viewmodel, motor, order, lamp, glow);
            var yatagan = player.gameObject.AddComponent<Yatagan>();
            F.Set(yatagan, "input", input, "context", context, "owner", health, "motor", motor, "look", look, "arsenal", arsenal, "arms", arms, "aim", eye,
                "swingCue", F.Cue("SFX_Dash"), "hitCue", F.Cue("SFX_Impact_Flesh"), "finishCue", F.Cue("SFX_Contact_Kill"), "reflectCue", F.Cue("SFX_Contact_Critical"));
            var satchel = player.gameObject.AddComponent<Satchel>();
            F.Set(satchel, "context", context, "health", health, "lamp", lamp, "arsenal", arsenal);

            // The shove key now swings the blade; the dash moves to Shift.
            F.Set(player.GetComponent<PlayerDash>(), "useSprintKey", true);
            F.Set(rig.GetComponentInChildren<PixelatedRenderScale>(true), "targetVerticalResolution", 360);
            view.clearFlags = CameraClearFlags.Skybox;
            view.farClipPlane = 400f;

            JourneyHudBuilder.Build(rig, context, arsenal, satchel, yatagan, view);
            F.Folder(F.Prefabs);
            PrefabUtility.SaveAsPrefabAsset(rig, RigPath);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // drop the unpacked watch scene unsaved
            AssetDatabase.SaveAssets();
        }

        // ---- Chapter --------------------------------------------------------------------------------

        public static string Build(string planPath)
        {
            RequireSavedScenes();
            Plan plan = JsonUtility.FromJson<Plan>(File.ReadAllText(planPath));
            Meta m = plan.meta;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(F.Load<GameObject>(RigPath));
            var context = rig.GetComponentInChildren<JourneyContext>();
            var satchel = rig.GetComponentInChildren<Satchel>();
            var director = rig.GetComponentInChildren<JourneyDirector>();
            var music = rig.GetComponentInChildren<JourneyMusic>();
            Transform player = context.Player;

            // Weapons in hand when a chapter is entered on its own; arriving from the last one replaces them.
            var arsenal = player.GetComponent<Arsenal>();
            F.Set(arsenal, "startingArms", Mathf.Max(1, m.arms));
            PrefabUtility.RecordPrefabInstancePropertyModifications(arsenal);

            // Every chapter has its own songs and its own air.
            void Song(string track, string clip)
            {
                var source = music.transform.Find(track).GetComponent<AudioSource>();
                source.clip = F.Load<AudioClip>("Assets/_Project/Audio/" + clip);
                if (track == "Bed") source.volume = m.bedVolume;
                PrefabUtility.RecordPrefabInstancePropertyModifications(source);
            }
            Song("Calm", "Music/" + m.calm);
            Song("Fight", "Music/" + m.fight);
            Song("Bed", "Ambience/" + m.bed);
            F.Set(music, "calmVolume", m.calmVolume, "fightVolume", m.fightVolume);
            PrefabUtility.RecordPrefabInstancePropertyModifications(music);

            // Rock.
            var level = new GameObject("Level");
            var rock = (GameObject)PrefabUtility.InstantiatePrefab(F.Load<GameObject>(m.mesh));
            rock.transform.SetParent(level.transform, false);
            Material stone = F.Rock(m.rock.name, m.rock.wall, m.rock.floor, m.rock.masonry, m.rock.masonryFloor,
                new Vector4(m.rock.scale[0], m.rock.scale[1], m.rock.scale[2], m.rock.scale[3]), C(m.rock.tint));
            foreach (MeshRenderer r in rock.GetComponentsInChildren<MeshRenderer>())
            {
                r.sharedMaterial = stone;
                r.gameObject.layer = 6;
                r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            }

            // Light, sky, air.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = C(m.sun.color);
            sun.intensity = m.sun.intensity;
            sun.shadows = m.sun.intensity > 0f ? LightShadows.Soft : LightShadows.None;
            sun.transform.SetPositionAndRotation(Vector3.up * 40f, Quaternion.Euler(m.sun.pitch, m.sun.yaw, 0f));
            RenderSettings.sun = sun;
            RenderSettings.skybox = F.Sky(m.sky.name, m.sky.painting, C(m.sky.zenith), C(m.sky.ground), m.sky.arc > 0f ? m.sky.arc : 150f, m.sky.top > 0f ? m.sky.top : 43f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = C(m.fog.color);
            RenderSettings.fogDensity = m.fog.density;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C(m.ambient.sky);
            RenderSettings.ambientEquatorColor = C(m.ambient.equator);
            RenderSettings.ambientGroundColor = C(m.ambient.ground);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            var doors = new Dictionary<string, SlidingDoor>();
            var groups = new Dictionary<string, Transform>();
            Transform Group(string n)
            {
                if (!groups.TryGetValue(n, out Transform t)) groups[n] = t = new GameObject(n).transform;
                return t;
            }
            var encounters = new List<Encounter>();
            var fights = new Dictionary<string, Encounter>();
            var hearths = new List<Hearth>();
            var secrets = new List<SecretPlace>();
            Material fog = F.Mat("ShadowWard", "SonKandil/Shadow Ward", _ => { });

            foreach (Item i in plan.items.OrderBy(i => i.type switch { "door" => 0, "forge" or "wolf" or "sleeper" or "serpent" => 2, _ => 1 }))
            {
                Vector3 at = new(i.x, i.y, i.z);
                Quaternion turn = Quaternion.Euler(0f, i.yaw, 0f);
                switch (i.type)
                {
                    case "player":
                        player.SetPositionAndRotation(at + Vector3.up * .1f, turn);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(player);
                        break;
                    case "pickup":
                    {
                        var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefab<Pickup>("Pickup_" + i.kind).gameObject, Group("Pickups"));
                        g.transform.position = at;
                        break;
                    }
                    case "prop": Prop(i, at, turn, Group("Props")); break;
                    case "text":
                        F.Set(Zone<Inscription>(i, at, turn, Group("Tales")), "text", i.text, "seconds", i.seconds > 0f ? i.seconds : 5f);
                        break;
                    case "light": Glow(i, at, Group("Lights")); break;
                    case "panel": Panel(i, at, turn, Group("Murals")); break;
                    case "water": case "lava": case "lavafall": Water(i, at, Group("Water")); break;
                    case "secret": secrets.Add(Zone<SecretPlace>(i, at, turn, Group("Secrets"))); break;
                    case "exit": F.Set(Zone<ChapterExit>(i, at, turn, Group("Flow")), "director", director); break;
                    case "hurt":
                    {
                        var zone = Zone<HurtZone>(i, at, turn, Group("Hazards"));
                        F.Set(zone, "damage", i.damage);
                        if (i.id == "abyss")
                        {
                            var back = new GameObject("Return").transform;
                            back.SetParent(zone.transform, false);
                            back.position = new Vector3(i.rx, i.ry, i.rz);
                            F.Set(zone, "returnPoint", back);
                        }
                        break;
                    }
                    case "door": doors[i.id] = Door(i, at, turn, Group("Doors"), context); break;
                    case "hearth": hearths.Add(HearthAt(i, at, turn, Group("Hearths"), context)); break;
                    case "ward":
                    {
                        var ward = new GameObject("ShadowWard") { layer = 10 };
                        ward.transform.SetParent(Group("Wards"), false);
                        ward.transform.SetPositionAndRotation(at + Vector3.up * (i.hgt * .5f - .4f), turn);
                        ward.AddComponent<BoxCollider>().size = new Vector3(i.w, i.hgt, .6f);
                        var curtain = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        UnityEngine.Object.DestroyImmediate(curtain.GetComponent<Collider>());
                        curtain.transform.SetParent(ward.transform, false);
                        curtain.transform.localScale = new Vector3(i.w, i.hgt, 1f);
                        curtain.GetComponent<MeshRenderer>().sharedMaterial = fog;
                        F.Set(ward.AddComponent<ShadowWard>(), "context", context, "curtain", curtain.GetComponent<MeshRenderer>(), "tearCue", F.Cue("SFX_Kandil_Snuff"));
                        break;
                    }
                    case "encounter": encounters.Add(fights[i.id] = Fight(i, at, turn, Group("Encounters"), context, doors)); break;
                    case "pine": ValleyBuilder.Pine(i, at, Group("Pines")); break;
                    case "forge": ValleyBuilder.Furnace(i, at, turn, Group("Forges"), context, fights[i.key]); break;
                    case "sleeper": ValleyBuilder.Sleeper(at, Group("Forges"), context, fights[i.key]); break;
                    case "serpent": SerpentBuilder.Place(i, at, Group("Evren"), context, fights[i.key]); break;
                    case "wolf": ValleyBuilder.Wolf(i, at, Group("Flow"), context, director, fights); break;
                }
            }
            foreach (Item i in plan.items)
                if (i.type == "encounter" && (i.hand || i.requires is { Length: > 0 }))
                    F.Set(fights[i.id], "byHand", i.hand, "requires", (i.requires ?? Array.Empty<string>()).Select(n => fights[n]).ToArray());
            // A gate of iron listens to the fights that must be won before its own.
            foreach (Item i in plan.items)
                if (i.type == "encounter" && i.rewards != null)
                    foreach (string id in i.rewards)
                        if (doors[id].TryGetComponent(out MoltenGate gate)) F.Set(gate, "forges", (i.requires ?? Array.Empty<string>()).Select(n => fights[n]).ToArray());
            if (m.snow) ValleyBuilder.Snow(player);

            F.Set(director, "numeral", m.numeral, "title", m.title, "epigraph", m.epigraph, "nextScene", m.next ?? "",
                "painting", Picture(m.painting), "closing", m.closing ?? "", "closingPainting", Picture(m.closingPainting),
                "givesGift", !m.noGift, "encounters", encounters.ToArray(), "hearths", hearths.ToArray(), "secrets", secrets.ToArray());
            F.Set(music, "encounters", encounters.ToArray());
            Tale(director, "prologue", m.prologue);
            Tale(director, "ending", m.ending);
            foreach (Component c in new Component[] { director, music }) PrefabUtility.RecordPrefabInstancePropertyModifications(c);

            // A throne hall that changes with its lord: every light of the hall listens.
            if (m.moods is { Length: > 1 })
            {
                Encounter throne = encounters.First(e => e.GetComponentsInChildren<SpawnPoint>().Any(p => p.fiend.prefab.GetComponent<LordMind>() != null));
                Vector3 seat = throne.GetComponentsInChildren<SpawnPoint>()[0].transform.position;
                HallMood.Mood[] moods = m.moods.Select(p => new HallMood.Mood { light = C(p.light), fog = C(p.fog), strength = p.strength, ambient = p.ambient, blend = p.blend, density = p.density }).ToArray();
                var mood = new GameObject("HallMood").AddComponent<HallMood>();
                Light[] near = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                    .Where(l => l.type == LightType.Point && l.gameObject.scene == scene && !l.transform.IsChildOf(rig.transform) && (l.transform.position - seat).sqrMagnitude < 55f * 55f).ToArray();
                F.Set(mood, "context", context, "lights", near);
                Moods(mood, moods);
            }

            // Last, because it needs to know everything that can burn.
            foreach (Item i in plan.items)
                if (i.type == "escape")
                    SunBuilder.Escape(i, Group("Flow"), context, director, music, fights[i.key], Group("Flow").GetComponentInChildren<ChapterExit>(), new[] { Group("Flow") });

            if (plan.items.Any(i => i.type == "altar")) DawnBuilder.Build(plan, rig, context, director, music, rock.transform, encounters.First());

            // Navigation: only the rock and solid props count; doors carve it at run time.
            foreach (SlidingDoor d in doors.Values) d.gameObject.SetActive(false);
            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << 6;
            surface.BuildNavMesh();
            foreach (SlidingDoor d in doors.Values) d.gameObject.SetActive(true);
            F.Folder("Assets/_Project/Scenes/Journey");
            string nav = "Assets/_Project/Scenes/Journey/" + m.name + "_NavMesh.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);

            string path = "Assets/_Project/Scenes/Journey/" + m.name + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            if (EditorBuildSettings.scenes.All(s => s.path != path))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(path, true)).ToArray();

            // Report spawn points and items that ended up off the walkable ground.
            var lost = new List<string>();
            foreach (SpawnPoint p in UnityEngine.Object.FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
                if (!NavMesh.SamplePosition(p.transform.position, out _, 1.6f, NavMesh.AllAreas)) lost.Add(p.fiend.name + p.transform.position);
            return m.name + ": " + encounters.Count + " fights, " + plan.items.Length + " items, off the mesh: " + (lost.Count == 0 ? "none" : string.Join(", ", lost));
        }

        private static T Zone<T>(Item i, Vector3 at, Quaternion turn, Transform parent) where T : Component
        {
            var go = new GameObject(string.IsNullOrEmpty(i.id) ? typeof(T).Name : i.id) { layer = 2 };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at + Vector3.up * (i.h * .5f - .3f), turn);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(i.w, i.h, i.d);
            return go.AddComponent<T>();
        }

        public static GameObject Model(string kind, Transform parent, Vector3 at, Quaternion turn, float scale)
        {
            GameObject source = F.Load<GameObject>(Models + kind + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            go.transform.SetPositionAndRotation(at, turn * source.transform.rotation);
            go.transform.localScale = source.transform.localScale * (scale > 0f ? scale : 1f);
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++) if (mats[k] != null) mats[k] = PropMaterial(mats[k].name);
                r.sharedMaterials = mats;
            }
            return go;
        }

        public static Material PropMaterial(string slot)
        {
            slot = slot.Split('.')[0];
            if (slot == "J_Gate") return ValleyBuilder.GateIron();
            string texture = slot switch
            {
                "J_Stone" => "t_flag", "J_Tuff" => "t_tuff", "J_Wood" => "t_walnut", "J_Iron" => "t_steel", "J_Brass" => "t_brass",
                "J_Cloth" => "t_sleeve", "J_Marble" => "t_marble", "J_Root" => "t_root", "J_Tile" => "t_tile", "J_OldBone" => "t_bone", "J_Snow" => "t_snow", "J_Palace" => "t_iron", _ => null
            };
            return F.Mat(slot, "SonKandil/Held Metal", m =>
            {
                m.SetFloat("_Held", 0f);
                m.SetFloat("_Cull", slot == "J_Felt" ? 0f : 2f);
                if (texture != null) m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + texture + ".png"));
                m.SetColor("_BaseColor", slot switch
                {
                    "J_Bone" => new Color(.62f, .54f, .4f), "J_Felt" => new Color(.36f, .29f, .22f), "J_Coal" => new Color(.2f, .05f, .02f),
                    "J_Soul" => new Color(.05f, .2f, .25f), "J_Glow" => new Color(.3f, .16f, .05f), "J_Dark" => new Color(.05f, .04f, .05f), _ => Color.white
                });
                m.SetFloat("_Polish", slot switch { "J_Brass" => .6f, "J_Iron" => .45f, "J_Marble" => .25f, _ => 0f });
                m.SetColor("_Glint", slot == "J_Brass" ? new Color(1.2f, .85f, .4f) : new Color(.5f, .5f, .55f));
                m.SetColor("_Emission", slot switch
                {
                    "J_Coal" => new Color(1f, .3f, .05f) * 3.2f, "J_Glow" => new Color(1f, .4f, .09f) * 1.6f, "J_Soul" => new Color(.25f, .85f, 1f) * 2.4f, _ => Color.black
                });
            });
        }

        private static void Prop(Item i, Vector3 at, Quaternion turn, Transform parent)
        {
            float s = i.s > 0f ? i.s : 1f;
            GameObject go = Model(i.kind, parent, at, turn, s);
            (Vector3 at, float radius, float height)? solid = i.kind switch
            {
                "balbal" => (new Vector3(0, 1.1f, 0), .4f, 2.4f), "brazier" => (new Vector3(0, .6f, 0), .5f, 1.2f), "torch" => (new Vector3(0, 1f, 0), .12f, 2f),
                "root" => (new Vector3(0, 5f, 0), 1.3f, 12f), "deadtree" => (new Vector3(0, 1.4f, 0), .3f, 3f), "poplar" => (new Vector3(0, 3f, 0), 1.25f, 8f), "jars" => (new Vector3(.3f, .45f, .2f), .5f, 1f), _ => null
            };
            if (solid is { } c)
            {
                var stop = new GameObject("Solid") { layer = 6 };
                stop.transform.SetParent(parent, false);
                stop.transform.SetPositionAndRotation(at + c.at * s, turn);
                var capsule = stop.AddComponent<CapsuleCollider>();
                capsule.radius = c.radius * s;
                capsule.height = c.height * s;
            }
            if (i.kind is "yurt" or "sarcophagus" or "throne" or "ribs" or "skull" or "awning" or "cart")
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>())
                {
                    f.gameObject.layer = 6;
                    f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                }
            float flame = i.kind switch { "torch" => 2.05f, "brazier" => 1.15f, "chandelier" => .4f, _ => 0f };
            if (flame > 0f) Fire(parent, at + Vector3.up * flame * s, i.kind == "torch" ? 1f : 1.7f);
        }

        private static Texture2D Picture(string name) => string.IsNullOrEmpty(name) ? null : F.Load<Texture2D>(F.Art + name + ".png");

        private static void Tale(JourneyDirector director, string field, TalePlan[] plan)
        {
            var o = new SerializedObject(director);
            SerializedProperty pages = o.FindProperty(field);
            pages.arraySize = plan?.Length ?? 0;
            for (int i = 0; i < pages.arraySize; i++)
            {
                pages.GetArrayElementAtIndex(i).FindPropertyRelative("picture").objectReferenceValue = Picture(plan[i].art);
                pages.GetArrayElementAtIndex(i).FindPropertyRelative("words").stringValue = plan[i].words;
            }
            o.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Moods(HallMood target, HallMood.Mood[] moods)
        {
            var o = new SerializedObject(target);
            void Fill(SerializedProperty p, HallMood.Mood m)
            {
                p.FindPropertyRelative("light").colorValue = m.light;
                p.FindPropertyRelative("fog").colorValue = m.fog;
                p.FindPropertyRelative("strength").floatValue = m.strength;
                p.FindPropertyRelative("blend").floatValue = m.blend;
                p.FindPropertyRelative("ambient").floatValue = m.ambient;
                p.FindPropertyRelative("density").floatValue = m.density;
            }
            SerializedProperty phases = o.FindProperty("phases");
            phases.arraySize = moods.Length - 1; // the last one is the light after his fall
            for (int i = 0; i < moods.Length - 1; i++) Fill(phases.GetArrayElementAtIndex(i), moods[i]);
            Fill(o.FindProperty("after"), moods[^1]);
            o.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Coloured light without a source: wet stone, gold, a holy place.</summary>
        private static void Glow(Item i, Vector3 at, Transform parent)
        {
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = C(i.color);
            light.intensity = i.s;
            light.range = i.d;
            light.shadows = LightShadows.None;
        }

        /// <summary>A mural. Its own faint light keeps the tale readable in the dark.</summary>
        private static void Panel(Item i, Vector3 at, Quaternion turn, Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = i.kind;
            quad.transform.SetParent(parent, false);
            quad.transform.SetPositionAndRotation(at, turn);
            quad.transform.localScale = new Vector3(i.w, i.h, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = F.Mat("Mural_" + i.kind + (i.s < .5f ? "_Dim" : ""), "Universal Render Pipeline/Simple Lit", m =>
            {
                var picture = F.Load<Texture2D>(F.Art + i.kind + ".png");
                m.SetTexture("_BaseMap", picture);
                m.SetTexture("_EmissionMap", picture);
                m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // or URP switches the emission off again
                m.SetColor("_EmissionColor", Color.white * i.s);
            });
        }

        private static void Water(Item i, Vector3 at, Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Water";
            quad.transform.SetParent(parent, false);
            bool falls = i.type == "lavafall";
            quad.transform.SetPositionAndRotation(at, falls ? Quaternion.Euler(0f, i.yaw, 0f) : Quaternion.Euler(90f, 0f, 0f));
            quad.transform.localScale = new Vector3(i.w, falls ? i.h : i.d, 1f);
            quad.GetComponent<MeshRenderer>().sharedMaterial = i.type != "water"
                ? F.Mat(falls ? "LavaFall" : "Lava", "SonKandil/Still Water", m =>
                {
                    m.SetColor("_Deep", new Color(.09f, .015f, .01f, 1f));
                    m.SetColor("_Shine", new Color(.3f, .08f, .03f));
                    m.SetColor("_Heat", new Color(3.4f, .85f, .12f));
                    m.SetFloat("_Texel", 8f);
                    m.SetFloat("_Flow", falls ? 1.6f : .22f);
                    m.SetFloat("_Fall", falls ? 1f : 0f);
                })
                : F.Mat("Water", "SonKandil/Still Water", _ => { });
            if (i.type != "water") F.Hum(F.Child(quad, "Voice", Vector3.zero, 0), "Ambience/AMB_Lava_Loop.wav", falls ? .9f : .6f, falls ? 5f : Mathf.Max(3f, Mathf.Min(i.w, i.d) * .5f), falls ? 38f : 20f + Mathf.Min(i.w, i.d) * .5f);
        }

        public static void Fire(Transform parent, Vector3 at, float size)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            ParticleSystem ps = F.Flames(go, Vector3.zero, .16f * size, .35f * size);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startSize = new ParticleSystem.MinMaxCurve(.16f * size, .42f * size);
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 22f;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .52f, .2f);
            light.intensity = 8.5f * size;
            light.range = 11f * size;
            light.shadows = LightShadows.None;
            go.AddComponent<LightFlicker>();
            F.Hum(go, "SFX/Kandil/SFX_Fire_Loop.wav", .5f, 1.2f, 9f + 4f * size);
        }

        private static SlidingDoor Door(Item i, Vector3 at, Quaternion turn, Transform parent, JourneyContext context)
        {
            var root = new GameObject("Door_" + i.id);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, turn);
            var leaf = new GameObject("Leaf") { layer = 6 };
            leaf.transform.SetParent(root.transform, false);
            var box = leaf.AddComponent<BoxCollider>();
            box.center = Vector3.up * i.hgt * .5f;
            box.size = new Vector3(i.w, i.hgt, .9f);
            Vector3 offset;
            float roll = 0f;
            if (i.kind == "stone")
            {
                float r = i.hgt * .5f;
                box.center = Vector3.zero;
                box.size = new Vector3(i.w, i.hgt, .8f);
                leaf.transform.localPosition = Vector3.up * r;
                Model("stone", leaf.transform, leaf.transform.position, turn, Mathf.Max(i.hgt, i.w) / 7f);
                offset = new Vector3(i.w + 1f, 0f, 0f);
                roll = -(i.w + 1f) / r * Mathf.Rad2Deg;
            }
            else if (i.kind == "irongate")
            {
                GameObject slab = Model(i.kind, leaf.transform, root.transform.position, turn, 1f);
                slab.transform.localScale = Vector3.Scale(slab.transform.localScale, new Vector3(i.w / 12f, i.hgt / 11f, 1f));
                box.size = new Vector3(i.w, i.hgt, 1.5f);
                offset = Vector3.zero; // it does not move: MoltenGate melts it
            }
            else
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(i.w / 12f));
                for (int k = 0; k < n; k++)
                {
                    GameObject part = Model(i.kind, leaf.transform, root.transform.TransformPoint(new Vector3((k - (n - 1) * .5f) * i.w / n, 0f, 0f)), turn, 1f);
                    part.transform.localScale = Vector3.Scale(part.transform.localScale, new Vector3(i.w / n / 12f * 1.12f, i.hgt / 6f, 1f));
                }
                offset = Vector3.down * (i.hgt + 1.6f);
            }
            var obstacle = root.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.up * 1.5f;
            obstacle.size = new Vector3(i.w, 3f, 1f);
            obstacle.carving = true;
            var door = root.AddComponent<SlidingDoor>();
            F.Set(door, "context", context, "leaf", leaf.transform, "openOffset", offset, "roll", roll, "startsOpen", i.open, "automatic", i.auto,
                "needsKey", !string.IsNullOrEmpty(i.key), "key", i.key == "SkullKey" ? PickupKind.SkullKey : PickupKind.SunKey,
                "seconds", i.kind == "stone" ? 2.2f : i.kind == "irongate" ? 5.5f : .55f, "obstacle", obstacle,
                "moveCue", i.kind == "irongate" ? F.Voice("SFX_Gate_Melt", 0, 20f, 160f) : F.Cue(i.kind == "stone" ? "SFX_Tepegoz_Slam" : "SFX_Gate_Break"), "lockedCue", F.Cue("SFX_UI_Error"));
            if (i.kind == "irongate") ValleyBuilder.Melting(root, leaf, i);
            return door;
        }

        private static Hearth HearthAt(Item i, Vector3 at, Quaternion turn, Transform parent, JourneyContext context)
        {
            var root = new GameObject("Hearth_" + i.id) { layer = 2 };
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, turn);
            Model("hearth", root.transform, at, turn, 1f);
            var reach = root.AddComponent<SphereCollider>();
            reach.isTrigger = true;
            reach.radius = 3.4f;
            var lit = new GameObject("Lit");
            lit.transform.SetParent(root.transform, false);
            Fire(lit.transform, at + Vector3.up * .5f, 2f);
            var wake = new GameObject("Wake").transform;
            wake.SetParent(root.transform, false);
            wake.localPosition = new Vector3(0f, .3f, 2f);
            var hearth = root.AddComponent<Hearth>();
            F.Set(hearth, "id", i.id, "context", context, "wakePoint", wake, "lit", lit, "lightCue", F.Cue("SFX_Kandil_Ignite"));
            return hearth;
        }

        private static Encounter Fight(Item i, Vector3 at, Quaternion turn, Transform parent, JourneyContext context, Dictionary<string, SlidingDoor> doors)
        {
            var fight = Zone<Encounter>(i, at, turn, parent);
            var points = new List<SpawnPoint>();
            foreach (Point p in i.points)
            {
                var go = new GameObject("Spawn_" + p.fiend);
                go.transform.SetParent(fight.transform, false);
                Vector3 where = new(p.x, p.y, p.z);
                if (NavMesh.SamplePosition(where, out NavMeshHit hit, 3f, NavMesh.AllAreas)) where = hit.position;
                go.transform.SetPositionAndRotation(where, Quaternion.Euler(0f, p.yaw, 0f));
                var s = go.AddComponent<SpawnPoint>();
                s.fiend = F.Load<FiendData>(F.Data + "Fiend_" + p.fiend + ".asset");
                s.wave = p.wave;
                s.delay = p.delay;
                s.asleep = p.asleep;
                points.Add(s);
            }
            SlidingDoor[] Pick(string[] ids) => ids == null ? Array.Empty<SlidingDoor>() : ids.Select(n => doors[n]).ToArray();
            F.Set(fight, "id", i.id, "context", context, "points", points.ToArray(), "seals", Pick(i.seals), "rewards", Pick(i.rewards),
                "arrivalEffect", Prefab<SonKandil.Core.Pooling.PooledObject>("FX_Arrival"), "arrivalCue", F.Cue("SFX_Omen_TorchSnuff"),
                "startCue", F.Cue(i.big ? "SFX_Omen_EclipseSting" : "SFX_Night_Call"), "clearCue", F.Cue("SFX_Kandil_Ignite"));
            return fight;
        }
    }
}

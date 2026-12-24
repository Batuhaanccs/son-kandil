using System;
using System.Collections.Generic;
using System.Linq;
using SonKandil.AI.Perception;
using SonKandil.Combat;
using SonKandil.Core.Audio;
using SonKandil.Core.Noise;
using SonKandil.Core.Pooling;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>
    /// Builds the journey's materials, creatures, projectiles, pickups and weapon data. Values are only
    /// written when an asset is first created, so later tuning in the Inspector survives a rebuild.
    /// </summary>
    public static partial class JourneyForge
    {
        public const string Art = "Assets/_Project/Art/Journey/Textures/";
        public const string Mats = "Assets/_Project/Materials/Journey/";
        public const string Prefabs = "Assets/_Project/Prefabs/Journey/";
        public const string Data = "Assets/_Project/Data/Journey/";
        private const int Environment = 6, Enemy = 8, Projectile = 11;

        // ---- Small helpers ---------------------------------------------------------------------

        public static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new Exception("Missing asset: " + path);
            return asset;
        }

        public static SoundCue Cue(string name) => string.IsNullOrEmpty(name) ? null : Load<SoundCue>("Assets/_Project/Data/Audio/" + name + ".asset");
        public static UnityEngine.Audio.AudioMixerGroup Mixer(string group) => Load<UnityEngine.Audio.AudioMixer>("Assets/_Project/Audio/SonKandil.mixer").FindMatchingGroups(group)[0];

        /// <summary>A sound that never stops and lives at one place: fire, falling lava.</summary>
        public static void Hum(GameObject on, string clip, float volume, float near, float far)
        {
            var a = on.AddComponent<AudioSource>();
            a.clip = Load<AudioClip>("Assets/_Project/Audio/" + clip);
            a.outputAudioMixerGroup = Mixer("Ambience");
            a.loop = a.playOnAwake = true;
            a.spatialBlend = 1f;
            a.dopplerLevel = 0f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = near;
            a.maxDistance = far;
            a.volume = volume;
            a.priority = 200;
        }

        public static T Channel<T>(string name) where T : UnityEngine.Object => Load<T>("Assets/_Project/Data/Events/" + name + ".asset");
        public static PooledObject Fx(string name) => Load<GameObject>("Assets/_Project/Prefabs/Effects/" + name + ".prefab").GetComponent<PooledObject>();

        public static void Folder(string path)
        {
            path = path.TrimEnd('/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace((char)92, '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        /// <summary>Sets private serialized fields by name; fails loudly on a typo.</summary>
        public static void Set(UnityEngine.Object target, params object[] pairs)
        {
            var so = new SerializedObject(target);
            for (int i = 0; i < pairs.Length; i += 2) Write(so, target, (string)pairs[i], pairs[i + 1]);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void Write(SerializedObject so, UnityEngine.Object target, string name, object value)
        {
            SerializedProperty p = so.FindProperty(name);
            if (p == null) throw new Exception(target.GetType().Name + " has no field " + name);
            Assign(p, value);
        }

        private static void Assign(SerializedProperty p, object value)
        {
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case Array array:
                    p.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++) Assign(p.GetArrayElementAtIndex(i), array.GetValue(i));
                    break;
                case UnityEngine.Object o: p.objectReferenceValue = o; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case LayerMask m: p.intValue = m.value; break;
                case Enum e: p.intValue = Convert.ToInt32(e); break;
                case int n: if (p.propertyType == SerializedPropertyType.Float) p.floatValue = n; else p.intValue = n; break;
                case float f: p.floatValue = f; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Vector3 v3: p.vector3Value = v3; break;
                case Color c: p.colorValue = c; break;
                case Gradient g: p.gradientValue = g; break;
                default: throw new Exception("Unsupported value for " + p.name);
            }
        }

        public static Material Mat(string name, string shader, Action<Material> setup)
        {
            Folder(Mats);
            string path = Mats + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(shader) ?? throw new Exception("No shader " + shader));
                setup(m);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                // Same asset, fresh values: the code is the single source of the look.
                var clean = new Material(Shader.Find(shader));
                setup(clean);
                clean.name = m.name;
                EditorUtility.CopySerialized(clean, m);
                UnityEngine.Object.DestroyImmediate(clean);
                EditorUtility.SetDirty(m);
            }
            return m;
        }

        public static T Asset<T>(string name, Action<T> setup) where T : ScriptableObject
        {
            Folder(Data);
            string path = Data + name + ".asset";
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null)
            {
                a = ScriptableObject.CreateInstance<T>();
                setup(a);
                AssetDatabase.CreateAsset(a, path);
            }
            else if (Rewrite)
            {
                var clean = ScriptableObject.CreateInstance<T>();
                setup(clean);
                clean.name = a.name;
                EditorUtility.CopySerialized(clean, a);
                UnityEngine.Object.DestroyImmediate(clean);
                EditorUtility.SetDirty(a);
            }
            return a;
        }

        public static SonKandil.Core.PreferenceValue LookSpeed() => Asset<SonKandil.Core.PreferenceValue>("Preference_LookSpeed", a =>
            Set(a, "key", "SonKandil.LookSpeed", "defaultValue", 1f, "min", .2f, "max", 2.5f));

        public static HardshipChoice Hardships()
        {
            Hardship Make(string name, string title, string line, float damage, float pause, int extra, float spoils) => Asset<Hardship>("Hardship_" + name, h =>
            {
                h.title = title; h.line = line; h.damageTaken = damage; h.attackPause = pause; h.extraAttackers = extra; h.spoils = spoils;
            });
            var all = new[]
            {
                Make("Cirak", "Çırak", "Yaralar hafif, yaratıklar ağırdan alır.", .55f, 1.35f, -1, 1.35f),
                Make("Bekci", "Bekçi", "Yol olduğu gibi.", 1f, 1f, 0, 1f),
                Make("Alp", "Alp", "Daha sert, daha aç, daha kalabalık.", 1.5f, .72f, 2, .8f)
            };
            return Asset<HardshipChoice>("HardshipChoice", c => Set(c, "choices", all, "normal", 1));
        }

        public static Boon[] AllBoons()
        {
            int n = 0;
            Boon Make(string id, string title, string effect, string tale, Action<Boon> set)
            {
                int cell = n++;
                return Asset<Boon>("Boon_" + id, b =>
                {
                    b.id = id; b.title = title; b.effect = effect; b.tale = tale;
                    b.art = Load<Texture2D>(Art + "boons.png");
                    b.artCell = new Rect(cell % 4 * .25f, cell < 4 ? .5f : 0f, .25f, .5f);
                    set(b);
                });
            }
            return new[]
            {
                Make("umay", "Umay'ın Kanadı", "En yüksek can +40", "Doğanı da öleni de kanadının altında tutar.", b => b.health = 40f),
                Make("asena", "Asena'nın Dişi", "Yatağanla bitirince iki kat can", "Aç kurt avını yarım bırakmaz.", b => b.finishHeal = 2f),
                Make("ulgen", "Ülgen'in Közü", "Kandil yarı hızda söner", "Göğün ocağından kopmuş tek köz.", b => b.flameDrain = .5f),
                Make("alaz", "Alaz Han'ın Soluğu", "Alev savurmak daha ucuz, daha geniş", "Ateşin iyesi nefesini sana ödünç verdi.", b => { b.burstCost = .68f; b.burstRadius = 1.35f; }),
                Make("ergenekon", "Ergenekon Çekici", "Bütün silahlara yarı fazla mermi", "Demir dağı eriten ocakta dövüldü.", b => b.ammoCapacity = 1.5f),
                Make("tulpar", "Tulpar'ın Nalı", "Atılma yarı sürede dolar", "Rüzgâr onun ardından yetişemez.", b => b.dashCooldown = .5f),
                Make("korkut", "Korkut Ata'nın Duası", "Her darbe %20 hafif", "Kopuz susmadıkça sana kem göz değmez.", b => b.damageTaken = .8f),
                Make("tunga", "Alp Er Tunga'nın Öfkesi", "Silahlar %20 sert vurur", "Issız dünya onun kılıcını hâlâ arar.", b => b.weaponDamage = 1.2f)
            };
        }

        /// <summary>When set, existing generated prefabs and data are written again (references to them survive).</summary>
        public static bool Rewrite = true;
        private static bool Missing(string path) => Rewrite || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null;

        public static GameObject Save(GameObject go, string name)
        {
            Folder(Prefabs);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject Child(GameObject parent, string name, Vector3 at, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = at;
            return go;
        }

        public static GameObject Quad(GameObject parent, string name, Material material, Vector3 at, Vector2 size, int layer)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.layer = layer;
            q.transform.SetParent(parent.transform, false);
            q.transform.localPosition = at;
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            q.GetComponent<MeshRenderer>().sharedMaterial = material;
            return q;
        }

        // ---- Materials --------------------------------------------------------------------------

        public static Material Rock(string name, string wall, string floor, string masonry, string masonryFloor, Vector4 scale, Color tint) =>
            Mat("Rock_" + name, "SonKandil/Carved Rock", m =>
            {
                m.SetTexture("_WallTex", Load<Texture2D>(Art + wall + ".png"));
                m.SetTexture("_FloorTex", Load<Texture2D>(Art + floor + ".png"));
                m.SetTexture("_MasonryTex", Load<Texture2D>(Art + masonry + ".png"));
                m.SetTexture("_MasonryFloorTex", Load<Texture2D>(Art + masonryFloor + ".png"));
                m.SetVector("_Scale", scale);
                m.SetColor("_Tint", tint);
            });

        public static Material Sky(string name, string painting, Color zenith, Color ground, float arc = 150f, float top = 43f) =>
            Mat("Sky_" + name, "SonKandil/Panorama Sky", m =>
            {
                m.SetTexture("_MainTex", Load<Texture2D>(Art + painting + ".png"));
                m.SetColor("_Zenith", zenith);
                m.SetColor("_Ground", ground);
                m.SetFloat("_Arc", arc);
                m.SetFloat("_Top", top);
            });

        /// <summary>Lifts the darkest pixels, edges the silhouette and lets the drawing show through the hit flash.</summary>
        private static void Readable(Material m, float minLight)
        {
            m.SetFloat("_MinLight", minLight);
            m.SetFloat("_MaxLight", 1.25f);
            m.SetFloat("_RimStrength", .5f);
            m.SetColor("_RimColor", new Color(1f, .72f, .5f));
            m.SetColor("_FlashColor", new Color(1.55f, .98f, .55f));
            m.SetFloat("_FlashKeep", .85f);
            m.SetColor("_OutlineColor", new Color(1f, .86f, .62f, .85f));
            m.SetFloat("_FarLift", .7f);
        }

        public static Material Sprite(string name, string sheet, Vector2 frames, Color glow, float minLight = .32f) =>
            Mat("Sprite_" + name, "SonKandil/Billboard Sprite", m =>
            {
                m.SetTexture("_BaseMap", Load<Texture2D>(Art + sheet + ".png"));
                m.SetTexture("_EmissionMap", Load<Texture2D>(Art + sheet + "_Emission.png"));
                m.SetColor("_EmissionColor", glow);
                m.SetVector("_Frames", new Vector4(frames.x, frames.y));
                Readable(m, minLight);
                m.enableInstancing = true;
            });

        // ---- Creatures --------------------------------------------------------------------------

        private readonly struct Shape
        {
            public readonly Material Material;
            public readonly float Cell, Height, Radius, HeadY, HeadRadius, MuzzleY;
            public Shape(Material m, float cell, float height, float radius, float headY, float headRadius, float muzzleY)
            {
                Material = m; Cell = cell; Height = height; Radius = radius; HeadY = headY; HeadRadius = headRadius; MuzzleY = muzzleY;
            }
        }

        private static FiendData Creature(string name, Shape s, Action<FiendData> setup)
        {
            FiendData data = Asset("Fiend_" + name, setup);
            string path = Prefabs + "Fiend_" + name + ".prefab";
            if (Missing(path))
            {
                float hover = data.hover;
                var root = new GameObject("Fiend_" + name) { layer = Enemy };
                var agent = root.AddComponent<NavMeshAgent>();
                agent.radius = Mathf.Min(s.Radius, .6f);
                agent.height = s.Height;
                agent.stoppingDistance = .3f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                var health = root.AddComponent<Health>();
                Set(health, "maxHealth", data.maxHealth, "invulnerabilityAfterHit", 0f,
                    "damageReportChannel", Channel<DamageEventChannel>("DamageEvent"));
                var eye = Child(root, "Eye", new Vector3(0f, hover + s.HeadY, .1f), 0);
                var muzzle = Child(root, "Muzzle", new Vector3(0f, hover + s.MuzzleY, .35f), 0);
                var vision = root.AddComponent<VisionSensor>();
                Set(vision, "eye", eye.transform, "occluders", (LayerMask)((1 << Environment) | (1 << 12)));
                var hearing = root.AddComponent<HearingSensor>();
                Set(hearing, "noiseChannel", Channel<NoiseEventChannel>("NoiseEvent"));

                var fiend = root.AddComponent<Fiend>();
                var view = root.AddComponent<FiendView>();
                var body = Child(root, "Body", new Vector3(0f, hover + s.Height * .5f, 0f), Enemy);
                var capsule = body.AddComponent<CapsuleCollider>();
                capsule.radius = s.Radius;
                capsule.height = s.Height;
                Set(body.AddComponent<FiendBody>(), "fiend", fiend);
                var head = Child(root, "Head", new Vector3(0f, hover + s.HeadY, 0f), Enemy);
                var sphere = head.AddComponent<SphereCollider>();
                sphere.radius = s.HeadRadius;
                Set(head.AddComponent<FiendBody>(), "fiend", fiend, "multiplier", 2f, "critical", true);

                var lift = Child(root, "Lift", Vector3.zero, Enemy);
                GameObject quad = Quad(lift, "Sprite", s.Material, new Vector3(0f, s.Cell * .5f, 0f), new Vector2(s.Cell, s.Cell), Enemy);
                ParticleSystem flames = Flames(root, new Vector3(0f, hover + s.Height * .45f, 0f), s.Radius, s.Height);
                Set(view, "sprite", quad.GetComponent<MeshRenderer>(), "flames", flames);
                Set(fiend, "view", view, "vision", vision, "hearing", hearing,
                    "bodies", new Collider[] { capsule, sphere }, "muzzle", muzzle.transform,
                    "slamEffect", Fx("FX_GateHit"), "deathEffect", Fx("FX_ImpactIchor"), "shards", Shards(), "tearCue", Voice("SFX_Fiend_Tear", 3, 4f, 50f));
                if (_brain != null)
                {
                    Set(root.AddComponent<LordMind>(), "data", _brain);
                    Set(view, "flashStrength", .16f);
                }
                Save(root, "Fiend_" + name);
            }
            data.prefab = Load<GameObject>(path).GetComponent<Fiend>();
            EditorUtility.SetDirty(data);
            return data;
        }

        // ---- The lord of the underworld ----------------------------------------------------------

        private static T Floor<T>(string name, PooledObject burst, string cue) where T : Component
        {
            string path = Prefabs + name + ".prefab";
            if (Missing(path))
            {
                Material sigil = Mat("GroundSigil", "SonKandil/Ground Sigil", _ => { });
                var root = new GameObject(name) { layer = Projectile };
                root.AddComponent<PooledObject>();
                GameObject quad = Quad(root, "Drawing", sigil, new Vector3(0f, .1f, 0f), Vector2.one, Projectile);
                quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var part = root.AddComponent<T>();
                Set(part, "drawing", quad.GetComponent<MeshRenderer>());
                if (burst != null) Set(part, "burst", burst, "burstCue", Cue(cue));
                Save(root, name);
            }
            return Load<GameObject>(path).GetComponent<T>();
        }

        private static void Lord(FiendData imp, Color fire)
        {
            EnemyBolt skull = Bolt("Skull", new Color(1f, .3f, .12f), 1f, .34f, "SFX_Rock_Throw", "SFX_Omen_TorchSnuff", .3f);
            ShockRing ring = Floor<ShockRing>("ShockRing", null, null);
            FireMark mark = Floor<FireMark>("FireMark", Fx("FX_GateHit"), "SFX_Keg_Explode");
            FiendData winged = Load<FiendData>(Data + "Fiend_Kormos.asset"), clawed = Load<FiendData>(Data + "Fiend_DemirTirnak.asset");

            FiendData Move(string name, FiendAttack attack, float near, float far, float windup, float strike, float recover, float cooldown, float damage, int up, int down, Action<FiendData> more = null) =>
                Asset("Move_" + name, (FiendData d) =>
                {
                    d.displayName = name; d.attack = attack; d.minimumRange = near; d.attackRange = far; d.windup = windup; d.strike = strike; d.recover = recover;
                    d.cooldown = cooldown; d.damage = damage; d.windupFrame = up; d.strikeFrame = down; d.attackCue = Cue("SFX_Omen_WindGust");
                    more?.Invoke(d);
                });
            FiendData slash = Move("Slash", FiendAttack.Claw, 0f, 5.6f, .6f, .3f, .45f, .9f, 20f, 4, 5, d => d.attackCue = Cue("SFX_Dash"));
            FiendData fan = Move("Fan", FiendAttack.Bolt, 5f, 60f, .75f, .35f, .5f, 1.3f, 11f, 7, 6, d => { d.bolt = skull; d.boltCount = 7; d.boltSpread = 34f; d.boltSpeed = 15f; d.lead = .2f; });
            FiendData stream = Move("Stream", FiendAttack.Bolt, 6f, 60f, .9f, 1.9f, .6f, 1.5f, 8f, 7, 6, d => { d.bolt = skull; d.boltCount = 1; d.boltSpeed = 21f; d.lead = .55f; d.volleys = 14; d.volleySweep = 2.4f; });
            SoundCue roar = Voice("SFX_Erlik_Roar", 3, 12f, 150f), growl = Voice("SFX_Erlik_Growl", 3, 8f, 90f), blade = Voice("SFX_Erlik_Blade", 2, 7f, 60f),
                laugh = Voice("SFX_Erlik_Laugh", 0, 14f, 160f), fall = Voice("SFX_Erlik_Death", 0, 16f, 180f);
            slash.attackCue = blade;
            EditorUtility.SetDirty(slash);
            FiendData quake = Move("Quake", FiendAttack.Ring, 0f, 26f, .8f, .3f, .6f, 1.4f, 15f, 4, 5, d => { d.ring = ring; d.areaRadius = 30f; d.ringSpeed = 14f; d.attackCue = roar; });
            FiendData leap = Move("Leap", FiendAttack.Leap, 8f, 40f, .7f, .85f, .7f, 1.2f, 22f, 4, 5, d => { d.areaRadius = 5.5f; d.attackCue = growl; });
            FiendData rain = Move("Rain", FiendAttack.Rain, 0f, 60f, 1f, 1.8f, .5f, 1.4f, 16f, 7, 9, d => { d.mark = mark; d.boltCount = 5; d.volleys = 3; d.areaRadius = 2.6f; d.markDelay = 1.05f; d.markScatter = 8f; d.lead = .5f; });

            Asset("Lord_Erlik", (LordData l) =>
            {
                l.title = "Erlik Han";
                l.roarRing = ring;
                l.phases = new[]
                {
                    new LordData.Phase { belowHealth = 1f, moves = new[] { slash, fan, quake }, words = "Demirime mermi işlemez, bekçi. Ateşin varsa göster." },
                    new LordData.Phase { belowHealth = .66f, moves = new[] { slash, stream, leap, quake }, helper = winged, helperCount = 3, spoils = 5, embers = 12, remedies = 3, words = "Söndürün ışıkları!" },
                    new LordData.Phase { belowHealth = .33f, moves = new[] { slash, rain, stream, leap, quake }, helper = clawed, helperCount = 4, spoils = 6, embers = 14, remedies = 3, words = "Güneşimi yuttum. Seni de yutarım!" }
                };
            });
            _brain = Load<LordData>(Data + "Lord_Erlik.asset");
            Creature("Erlik", new Shape(Sprite("Erlik", "erlik", new Vector2(4f, 3f), fire * 3.4f, .55f), 7.6f, 6.2f, 1.5f, 5.9f, .85f, 4f), d =>
            {
                d.displayName = "Erlik Han"; d.maxHealth = 5400; d.flinchDamage = 100000; d.chaseSpeed = 5.2f; d.acceleration = 40f; d.damage = 26; d.attack = FiendAttack.Claw; d.attackRange = 5.6f;
                d.frontArmor = .65f; d.armorAllAround = true; d.sightRange = 90f; d.sightAngle = 360f; d.memorySeconds = 60f; d.reelAt = .05f; d.reelSeconds = 5f;
                d.framesPerMetre = .55f; d.hurtFrame = 10; d.deadFrame = 11; d.windupFrame = 4; d.strikeFrame = 5; d.corpseSeconds = 9f; d.tearAt = 0f; d.embers = 24; d.dropChance = 0f; d.voiceVolume = 1f;
                d.alertCue = laugh; d.attackCue = blade; d.hurtCue = growl; d.deathCue = fall;
            });
            _brain = null;
        }

        public static SoundCue Voice(string name, int takes, float near, float far) => Asset<SoundCue>(name, c =>
        {
            const string folder = "Assets/_Project/Audio/SFX/Journey/";
            c.clips = takes == 0 ? new[] { Load<AudioClip>(folder + name + ".wav") }
                : Enumerable.Range(1, takes).Select(n => Load<AudioClip>(folder + name + "_0" + n + ".wav")).ToArray();
            c.output = Mixer("SFX");
            c.volume = Vector2.one;
            c.pitch = new Vector2(.96f, 1.03f);
            c.spatialBlend = .8f;
            c.minDistance = near;
            c.maxDistance = far;
            c.priority = 10;
        });

        /// <summary>Seven torn pieces. Their middles are the same points the sprite shader cuts around.</summary>
        private static PooledObject Shards()
        {
            const string path = Prefabs + "FiendShards.prefab";
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (made != null) return made.GetComponent<PooledObject>();
            var middles = new[] { new Vector2(.50f, .80f), new Vector2(.27f, .62f), new Vector2(.73f, .62f), new Vector2(.50f, .55f), new Vector2(.36f, .33f), new Vector2(.64f, .33f), new Vector2(.50f, .12f) };
            var root = new GameObject("FiendShards");
            root.AddComponent<PooledObject>();
            var shards = root.AddComponent<FiendShards>();
            var pieces = new Renderer[middles.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = Quad(root, "Shard" + i, null, Vector3.zero, Vector2.one, 0).GetComponent<MeshRenderer>();
                pieces[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Set(shards, "pieces", pieces);
            var so = new SerializedObject(shards);
            SerializedProperty list = so.FindProperty("middles");
            list.arraySize = middles.Length;
            for (int i = 0; i < middles.Length; i++) list.GetArrayElementAtIndex(i).vector2Value = middles[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(root, "FiendShards");
            return Load<GameObject>(path).GetComponent<PooledObject>();
        }

        /// <summary>Set while a lord is being made: the creature gets this mind.</summary>
        private static LordData _brain;

        public static ParticleSystem Flames(GameObject parent, Vector3 at, float radius, float height)
        {
            var go = Child(parent, "Flames", at, 0);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.18f, .5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var tone = ps.colorOverLifetime;
            tone.enabled = true;
            var heat = new Gradient();
            heat.SetKeys(new[] { new GradientColorKey(new Color(1f, .85f, .45f), 0f), new GradientColorKey(new Color(1f, .45f, .1f), .35f), new GradientColorKey(new Color(.6f, .08f, .02f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .7f), new GradientAlphaKey(.6f, 1f) });
            tone.color = heat;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(radius * 1.6f, height * .6f, radius);
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Fade(ps);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Load<Material>("Assets/_Project/Materials/FX_Fire.mat");
            return ps;
        }

        private static void Fade(ParticleSystem ps)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        }

        // ---- Bolts, embers, effects ---------------------------------------------------------------

        private static EnemyBolt Bolt(string name, Color light, float size, float radius, string launch, string burst, float tail)
        {
            string path = Prefabs + "Bolt_" + name + ".prefab";
            if (Missing(path))
            {
                var root = new GameObject("Bolt_" + name) { layer = Projectile };
                root.AddComponent<PooledObject>();
                var hit = root.AddComponent<SphereCollider>();
                hit.isTrigger = true;
                hit.radius = radius * 1.8f;
                Material core = Mat("Bolt_" + name, "Universal Render Pipeline/Particles/Unlit", m =>
                {
                    m.CopyPropertiesFromMaterial(Load<Material>("Assets/_Project/Materials/FX_Fire.mat"));
                    m.SetColor("_BaseColor", light * 2.2f);
                });
                var orb = root.AddComponent<ParticleSystem>();
                var main = orb.main;
                main.startLifetime = .28f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(size * .7f, size * 1.2f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 40;
                var emission = orb.emission;
                emission.rateOverTime = 40f;
                emission.rateOverDistance = 2.5f;
                var shape = orb.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = .04f;
                Fade(orb);
                root.GetComponent<ParticleSystemRenderer>().sharedMaterial = core;
                var trail = root.AddComponent<TrailRenderer>();
                trail.time = tail;
                trail.startWidth = size * .55f;
                trail.endWidth = 0f;
                trail.sharedMaterial = core;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var lamp = root.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = light;
                lamp.intensity = 6f;
                lamp.range = 6f;
                lamp.shadows = LightShadows.None;
                Set(root.AddComponent<EnemyBolt>(), "radius", radius, "burst", Fx("FX_FlintSparks"), "trail", trail,
                    "launchCue", Cue(launch), "burstCue", Cue(burst));
                Save(root, "Bolt_" + name);
            }
            return Load<GameObject>(path).GetComponent<EnemyBolt>();
        }

        private static EmberMote Ember()
        {
            string path = Prefabs + "Ember.prefab";
            if (Missing(path))
            {
                var root = new GameObject("Ember");
                root.AddComponent<PooledObject>();
                Material fire = Load<Material>("Assets/_Project/Materials/FX_Fire.mat");
                var ps = root.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = .3f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(.1f, .2f);
                main.startColor = new Color(1f, .62f, .2f);
                main.maxParticles = 16;
                var emission = ps.emission;
                emission.rateOverTime = 26f;
                var shape = ps.shape;
                shape.radius = .02f;
                Fade(ps);
                root.GetComponent<ParticleSystemRenderer>().sharedMaterial = fire;
                var trail = root.AddComponent<TrailRenderer>();
                trail.time = .22f;
                trail.startWidth = .1f;
                trail.endWidth = 0f;
                trail.startColor = new Color(1f, .6f, .2f);
                trail.endColor = new Color(1f, .2f, 0f, 0f);
                trail.sharedMaterial = fire;
                Set(root.AddComponent<EmberMote>(), "trail", trail);
                Save(root, "Ember");
            }
            return Load<GameObject>(path).GetComponent<EmberMote>();
        }

        /// <summary>One-shot particle burst with a flash of light. Returns to the pool when it has burnt out.</summary>
        private static PooledObject Burst(string name, int count, Vector2 speed, Vector2 size, Vector2 life, Color tint, float light, float range, string material)
        {
            string path = Prefabs + name + ".prefab";
            if (Missing(path))
            {
                var root = new GameObject(name);
                root.AddComponent<PooledObject>();
                var ps = root.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = .5f;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
                main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startColor = tint;
                main.maxParticles = count;
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = .4f;
                var drag = ps.limitVelocityOverLifetime;
                drag.enabled = true;
                drag.limit = 1.5f;
                drag.dampen = .16f;
                Fade(ps);
                root.GetComponent<ParticleSystemRenderer>().sharedMaterial = Load<Material>("Assets/_Project/Materials/" + material + ".mat");
                var lamp = Child(root, "Flash", Vector3.up * .5f, 0).AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = tint;
                lamp.intensity = light;
                lamp.range = range;
                Set(root.AddComponent<TimedFlash>(), "flash", lamp, "seconds", Mathf.Max(life.y, .5f) + .1f);
                Save(root, name);
            }
            return Load<GameObject>(path).GetComponent<PooledObject>();
        }

        // ---- Pickups ------------------------------------------------------------------------------

        private static Pickup Item(string name, int cell, PickupKind kind, int amount, float size, string cue, ArmData arm = null)
        {
            string path = Prefabs + "Pickup_" + name + ".prefab";
            if (Missing(path))
            {
                Material m = Mat("Pickup_" + name, "SonKandil/Billboard Sprite", x =>
                {
                    x.SetTexture("_BaseMap", Load<Texture2D>(Art + "pickups.png"));
                    x.SetTexture("_EmissionMap", Load<Texture2D>(Art + "pickups_Emission.png"));
                    x.SetColor("_EmissionColor", Color.white * 1.4f);
                    x.SetVector("_Frames", new Vector4(4, 4));
                    x.SetFloat("_Frame", cell);
                    x.SetFloat("_MinLight", .55f);
                });
                var root = new GameObject("Pickup_" + name);
                var reach = root.AddComponent<SphereCollider>();
                reach.isTrigger = true;
                reach.radius = 1.1f;
                reach.center = Vector3.up * .7f;
                GameObject quad = Quad(root, "Sprite", m, Vector3.up * (size * .5f + .15f), Vector2.one * size, 0);
                Set(root.AddComponent<Pickup>(), "kind", kind, "amount", amount, "cue", Cue(cue), "visual", quad.transform);
                Save(root, "Pickup_" + name);
            }
            var pickup = Load<GameObject>(path).GetComponent<Pickup>();
            if (arm != null) Set(pickup, "arm", arm);
            return pickup;
        }

        // ---- Weapons ------------------------------------------------------------------------------

        private static WeaponData Gun(string name, string from, Action<WeaponData> tune)
        {
            Folder(Data);
            string path = Data + "Gun_" + name + ".asset";
            var w = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (w != null) return w;
            w = UnityEngine.Object.Instantiate(Load<WeaponData>("Assets/_Project/Data/Weapons/" + from + ".asset"));
            w.name = "Gun_" + name;
            tune(w);
            AssetDatabase.CreateAsset(w, path);
            return w;
        }

        private static ArmShell Shell(string name)
        {
            string path = Prefabs + name + ".prefab";
            if (Missing(path))
            {
                var root = new GameObject(name) { layer = Projectile };
                root.AddComponent<PooledObject>();
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                UnityEngine.Object.DestroyImmediate(ball.GetComponent<Collider>());
                ball.transform.SetParent(root.transform, false);
                ball.transform.localScale = Vector3.one * .26f;
                ball.GetComponent<MeshRenderer>().sharedMaterial = Load<Material>("Assets/_Project/Materials/Iron.mat");
                var trail = root.AddComponent<TrailRenderer>();
                trail.time = .3f;
                trail.startWidth = .16f;
                trail.endWidth = 0f;
                trail.startColor = new Color(1f, .6f, .2f);
                trail.endColor = new Color(.3f, .1f, .05f, 0f);
                trail.sharedMaterial = Load<Material>("Assets/_Project/Materials/FX_Fire.mat");
                Set(root.AddComponent<ArmShell>(), "blast", Fx("FX_KegBlast"), "blastCue", Cue("SFX_Keg_Explode"),
                    "bounceCue", Cue("SFX_Impact_Surface"), "trail", trail);
                Save(root, name);
            }
            return Load<GameObject>(path).GetComponent<ArmShell>();
        }

        [MenuItem("Son Kandil/Journey/Forge Assets")]
        public static void ForgeAll()
        {
            // Prefabs are put together in an empty scene of their own, never in the one being edited.
            LevelAssembler.RequireSavedScenes();
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            Color fire = new(1f, .5f, .16f), soul = new(.35f, 1f, .75f), hell = new(1f, .22f, .12f);
            Vector2 grid = new(4, 2);

            // Creatures. The swarm's drawings are shared with the watch, lit brighter here so they read against red rock.
            Material Old(string n) => Mat("Sprite_" + n, "SonKandil/Billboard Sprite", m =>
            {
                m.CopyPropertiesFromMaterial(Load<Material>("Assets/_Project/Materials/Enemy_" + n + ".mat"));
                Readable(m, .4f);
            });
            EnemyBolt fireBolt = Bolt("Fire", fire, .5f, .22f, "SFX_Rock_Throw", "SFX_Omen_TorchSnuff", .2f);
            EnemyBolt arrow = Bolt("Arrow", new Color(1f, .75f, .35f), .26f, .14f, "SFX_Rock_Throw", "SFX_Impact_Surface", .28f);

            FiendData imp = Creature("Karakoncolos", new Shape(Old("Karakoncolos"), 1.75f, 1.45f, .42f, 1.2f, .26f, 1f), d =>
            {
                d.displayName = "Karakoncolos"; d.maxHealth = 34; d.flinchDamage = 14; d.reelAt = 0; d.chaseSpeed = 5.6f; d.damage = 9;
                d.windup = .32f; d.cooldown = .8f; d.embers = 1; d.emberFlame = 4; d.hurtFrame = 6; d.dropChance = .22f;
                d.alertCue = d.attackCue = Cue("SFX_Karakoncolos_Bark"); d.deathCue = Cue("SFX_Karakoncolos_Death");
            });
            Creature("DemirTirnak", new Shape(Old("DemirTirnak"), 1.9f, 1.6f, .45f, 1.3f, .27f, 1f), d =>
            {
                d.displayName = "Demir Tırnak"; d.maxHealth = 55; d.flinchDamage = 24; d.chaseSpeed = 6.6f; d.damage = 13; d.attack = FiendAttack.Leap;
                d.attackRange = 7f; d.minimumRange = 2f; d.windup = .4f; d.strike = .45f; d.areaRadius = 1.6f; d.cooldown = 1.5f; d.embers = 2;
                d.alertCue = d.attackCue = Cue("SFX_DemirTirnak_Reveal"); d.deathCue = Cue("SFX_Karakoncolos_Death"); d.drop = PickupKind.Shells;
            });
            Creature("KilBarak", new Shape(Old("KilBarak"), 2.6f, 2.1f, .6f, 1.75f, .36f, 1.4f), d =>
            {
                d.displayName = "Kıl Barak"; d.maxHealth = 170; d.flinchDamage = 55; d.chaseSpeed = 4.4f; d.damage = 22; d.attack = FiendAttack.Charge;
                d.attackRange = 11f; d.minimumRange = 3f; d.windup = .6f; d.strike = .8f; d.recover = .6f; d.cooldown = 1.8f; d.frontArmor = .35f; d.embers = 4;
                d.alertCue = d.attackCue = Cue("SFX_KilBarak_Growl"); d.deathCue = Cue("SFX_Gulyabani_Death"); d.drop = PickupKind.Shells; d.dropChance = .6f;
            });
            Creature("Evren", new Shape(Old("Evren"), 2f, 1.6f, .45f, 1.35f, .28f, 1.2f), d =>
            {
                d.displayName = "Evren"; d.maxHealth = 60; d.flinchDamage = 26; d.chaseSpeed = 4.6f; d.damage = 9; d.attack = FiendAttack.Bolt; d.bolt = fireBolt;
                d.attackRange = 16f; d.preferredDistance = 7f; d.boltCount = 3; d.boltSpread = 13f; d.boltSpeed = 13f; d.windup = .5f; d.cooldown = 2f; d.embers = 2;
                d.alertCue = d.attackCue = Cue("SFX_Evren_Hiss"); d.deathCue = Cue("SFX_Karakoncolos_Death"); d.drop = PickupKind.Bolts;
            });
            Creature("Yek", new Shape(Sprite("Yek", "okcu", grid, fire * 3f), 2.25f, 2.05f, .4f, 1.82f, .24f, 1.45f), d =>
            {
                d.displayName = "Yek okçusu"; d.maxHealth = 48; d.flinchDamage = 20; d.chaseSpeed = 4.2f; d.damage = 12; d.attack = FiendAttack.Bolt; d.bolt = arrow;
                d.attackRange = 32f; d.sightRange = 38f; d.preferredDistance = 14f; d.boltSpeed = 27f; d.lead = .45f; d.windup = .75f; d.cooldown = 1.7f; d.embers = 2;
                d.alertCue = Cue("SFX_Gulyabani_Shriek"); d.attackCue = Cue("SFX_Rope_Pull"); d.deathCue = Cue("SFX_Rock_Shatter"); d.drop = PickupKind.Bolts; d.dropChance = .5f;
            });
            Creature("Kormos", new Shape(Sprite("Kormos", "kormos", grid, fire * 3f), 2.5f, 1.8f, .5f, 1.75f, .28f, 1.1f), d =>
            {
                d.displayName = "Körmös"; d.maxHealth = 44; d.flinchDamage = 18; d.chaseSpeed = 5.4f; d.hover = 1.7f; d.damage = 11; d.attack = FiendAttack.Bolt; d.bolt = fireBolt;
                d.attackRange = 24f; d.sightRange = 34f; d.preferredDistance = 10f; d.boltSpeed = 17f; d.windup = .55f; d.cooldown = 1.6f; d.embers = 2;
                d.alertCue = d.attackCue = Cue("SFX_AlKarisi_Shriek"); d.deathCue = Cue("SFX_AlKarisi_Death"); d.voiceVolume = .6f;
            });
            Creature("Abasi", new Shape(Sprite("Abasi", "abasi", grid, fire * 3.5f), 4.1f, 2.9f, .95f, 2.65f, .42f, 1.9f), d =>
            {
                d.displayName = "Abası"; d.maxHealth = 420; d.flinchDamage = 150; d.chaseSpeed = 4.6f; d.damage = 30; d.attack = FiendAttack.Leap;
                d.attackRange = 14f; d.minimumRange = 0f; d.windup = .7f; d.strike = .65f; d.recover = .75f; d.areaRadius = 4.6f; d.cooldown = 1.6f; d.frontArmor = .3f; d.embers = 8;
                d.reelAt = .2f; d.reelSeconds = 3f; d.framesPerMetre = .8f; d.alertCue = d.attackCue = Cue("SFX_Tepegoz_Roar"); d.deathCue = Cue("SFX_Tepegoz_Death"); d.voiceVolume = .7f;
                d.drop = PickupKind.Bombs; d.dropChance = 1f;
            });
            Creature("KaraKam", new Shape(Sprite("KaraKam", "kam", grid, soul * 3f), 3f, 2.4f, .6f, 2.2f, .3f, 1.6f), d =>
            {
                d.displayName = "Kara Kam"; d.maxHealth = 210; d.flinchDamage = 70; d.chaseSpeed = 4f; d.attack = FiendAttack.Drum; d.summon = imp; d.summonCount = 3;
                d.attackRange = 26f; d.sightRange = 34f; d.preferredDistance = 15f; d.windup = .9f; d.cooldown = 5f; d.embers = 6;
                d.alertCue = d.attackCue = Cue("SFX_Night_Call"); d.deathCue = Cue("SFX_Gulyabani_Death"); d.drop = PickupKind.Storm; d.dropChance = .5f;
            });

            Lord(imp, fire);
            Giant(imp);

            // Weapons.
            WeaponData kubur = Gun("Kubur", "Kubur", w => { w.damage = 20; w.roundsPerMinute = 330; w.baseSpread = .5f; w.recoil = new Vector2(1f, .4f); });
            WeaponData alaybozan = Gun("Alaybozan", "Alaybozan", w => { w.damage = 13; w.pellets = 16; w.roundsPerMinute = 62; w.baseSpread = 7f; w.recoil = new Vector2(5f, 1.5f); w.range = 34; });
            WeaponData zemberek = Gun("Zemberek", "Seshane", w => { w.displayName = "Zemberek"; w.damage = 17; w.roundsPerMinute = 540; w.baseSpread = 1.1f; w.penetration = 1; w.recoil = new Vector2(.55f, .35f); w.range = 90; w.screenShake = .12f; w.noiseRadius = 16; });
            WeaponData humbara = Gun("Humbara", "Alaybozan", w => { w.displayName = "Humbara"; w.damage = 150; w.roundsPerMinute = 78; w.recoil = new Vector2(4f, 1f); });
            WeaponData yada = Gun("Yada", "Kubur", w => { w.displayName = "Yada Taşı"; w.damage = 120; w.roundsPerMinute = 95; w.range = 45; w.recoil = new Vector2(2f, 1f); w.screenShake = .8f; });
            ArmData armKubur = Asset<ArmData>("Arm_Kubur", a => { a.displayName = "Kubur"; a.weapon = kubur; a.ammo = PickupKind.Bullets; a.maxAmmo = 200; a.fireCue = Cue("SFX_Kubur_Fire"); });
            ArmData armAlaybozan = Asset<ArmData>("Arm_Alaybozan", a => { a.displayName = "Alaybozan"; a.weapon = alaybozan; a.ammo = PickupKind.Shells; a.maxAmmo = 60; a.worksTheAction = true; a.viewPunch = 4f; a.fovPunch = 5f; a.selfPush = 3f; a.fireCue = Cue("SFX_Alaybozan_Fire"); });
            ArmData armZemberek = Asset<ArmData>("Arm_Zemberek", a => { a.displayName = "Zemberek"; a.weapon = zemberek; a.ammo = PickupKind.Bolts; a.maxAmmo = 240; a.viewPunch = .5f; a.fovPunch = .5f; a.fireCue = Cue("SFX_Rope_Pull"); });
            ArmData armHumbara = Asset<ArmData>("Arm_Humbara", a => { a.displayName = "Humbara"; a.weapon = humbara; a.ammo = PickupKind.Bombs; a.maxAmmo = 30; a.shot = ArmShot.Shell; a.shell = Shell("Shell_Humbara"); a.worksTheAction = true; a.viewPunch = 4f; a.fovPunch = 4f; a.fireCue = Cue("SFX_Guard_Fire"); });
            ArmData armYada = Asset<ArmData>("Arm_Yada", a => { a.displayName = "Yada Taşı"; a.weapon = yada; a.ammo = PickupKind.Storm; a.ammoPerShot = 5; a.maxAmmo = 100; a.shot = ArmShot.Chain; a.viewPunch = 3f; a.fovPunch = 7f; a.fireCue = Cue("SFX_Omen_Thunder"); });

            // Things to pick up (cell = place in the sheet).
            Item("Vigor", 0, PickupKind.Vigor, 6, .6f, "SFX_UI_Confirm");
            Item("Kimiz", 0, PickupKind.Kimiz, 20, .8f, "SFX_UI_Confirm");
            Item("KimizBuyuk", 1, PickupKind.Kimiz, 60, 1.05f, "SFX_UI_Confirm");
            Item("Nazarlik", 2, PickupKind.Nazarlik, 25, .8f, "SFX_Wick_Catch");
            Item("Kalkan", 3, PickupKind.Nazarlik, 75, 1.1f, "SFX_Wick_Catch");
            Item("Bullets", 4, PickupKind.Bullets, 20, .75f, "SFX_Coins_Gain");
            Item("Shells", 5, PickupKind.Shells, 6, .85f, "SFX_Coins_Gain");
            Item("Bolts", 6, PickupKind.Bolts, 25, .85f, "SFX_Coins_Gain");
            Item("Bombs", 7, PickupKind.Bombs, 3, .8f, "SFX_Coins_Gain");
            Item("Storm", 8, PickupKind.Storm, 20, .9f, "SFX_Wick_Catch");
            Item("Flame", 9, PickupKind.Flame, 35, .9f, "SFX_Wick_Catch");
            Item("SunKey", 10, PickupKind.SunKey, 1, 1f, "SFX_Coins_Spend");
            Item("SkullKey", 11, PickupKind.SkullKey, 1, 1f, "SFX_Coins_Spend");
            Item("Alaybozan", 13, PickupKind.Weapon, 12, 1.5f, "SFX_Coins_Spend", armAlaybozan);
            Item("Zemberek", 14, PickupKind.Weapon, 50, 1.5f, "SFX_Coins_Spend", armZemberek);
            Item("Humbara", 15, PickupKind.Weapon, 8, 1.4f, "SFX_Coins_Spend", armHumbara);
            Item("Yada", 8, PickupKind.Weapon, 40, 1.5f, "SFX_Coins_Spend", armYada);

            // Effects.
            Ember();
            Burst("FX_LampBurst", 130, new Vector2(12f, 26f), new Vector2(.25f, .95f), new Vector2(.35f, .8f), new Color(1f, .6f, .22f), 90f, 26f, "FX_Fire");
            Burst("FX_Arrival", 46, new Vector2(2f, 7f), new Vector2(.3f, .9f), new Vector2(.3f, .7f), hell, 26f, 9f, "FX_Fire");
            AssetDatabase.SaveAssets();
            // Leave a clean scene behind; the workbench scene holds nothing worth keeping.
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        }
    }
}

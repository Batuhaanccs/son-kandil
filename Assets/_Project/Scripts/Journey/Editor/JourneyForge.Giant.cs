using System;
using SonKandil.Core.Audio;
using UnityEditor;
using UnityEngine;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Tepegöz of the snow valley: the second creature with a lord's mind.</summary>
    public static partial class JourneyForge
    {
        public const float GiantCell = 9.6f;
        public static Material GiantDrawing() => Sprite("Tepegoz", "tepegoz", new Vector2(4f, 3f), new Color(1f, .62f, .2f) * 4.2f, .5f);

        private static void Giant(FiendData imp)
        {
            var frost = new Color(.62f, .82f, 1f);
            EnemyBolt boulder = Boulder("Boulder", 1.9f, .75f), shards = Bolt("Ice", frost, .42f, .2f, "SFX_Rock_Throw", "SFX_Rock_Shatter", .22f);
            ShockRing ring = Load<GameObject>(Prefabs + "ShockRing.prefab").GetComponent<ShockRing>();
            FireMark mark = Floor<FireMark>("RockMark", Fx("FX_GateHit"), "SFX_Tepegoz_Slam");
            SoundCue roar = Cue("SFX_Tepegoz_Roar"), slam = Cue("SFX_Tepegoz_Slam");
            FiendData charging = Load<FiendData>(Data + "Fiend_DemirTirnak.asset");

            FiendData Move(string name, FiendAttack attack, float near, float far, float windup, float strike, float recover, float cooldown, float damage, int up, int down, Action<FiendData> more) =>
                Asset("Move_Giant" + name, (FiendData d) =>
                {
                    d.displayName = name; d.attack = attack; d.minimumRange = near; d.attackRange = far; d.windup = windup; d.strike = strike; d.recover = recover;
                    d.cooldown = cooldown; d.damage = damage; d.windupFrame = up; d.strikeFrame = down;
                    more(d);
                });
            FiendData club = Move("Club", FiendAttack.Claw, 0f, 6.2f, .7f, .3f, .55f, .9f, 24f, 4, 5, d => d.attackCue = slam);
            FiendData stomp = Move("Stomp", FiendAttack.Ring, 0f, 30f, .95f, .3f, .7f, 2.2f, 16f, 4, 5, d => { d.ring = ring; d.areaRadius = 32f; d.ringSpeed = 13f; d.attackCue = slam; });
            FiendData hurl = Move("Hurl", FiendAttack.Bolt, 8f, 80f, .95f, .4f, .45f, 1.9f, 26f, 6, 10, d => { d.bolt = boulder; d.boltCount = 1; d.boltSpeed = 24f; d.lead = .75f; d.attackCue = roar; });
            FiendData hail = Move("Hail", FiendAttack.Bolt, 6f, 60f, .85f, .5f, .45f, 2.1f, 9f, 6, 10, d => { d.bolt = shards; d.boltCount = 9; d.boltSpread = 46f; d.boltSpeed = 17f; d.volleys = 2; d.volleySweep = 5f; d.lead = .15f; d.attackCue = roar; });
            FiendData jump = Move("Jump", FiendAttack.Leap, 10f, 46f, .8f, .95f, .9f, 1.6f, 26f, 4, 5, d => { d.areaRadius = 6.5f; d.attackCue = roar; });
            FiendData quarry = Move("Quarry", FiendAttack.Rain, 0f, 80f, 1.1f, 1.9f, .5f, 2.2f, 18f, 7, 5, d => { d.mark = mark; d.boltCount = 5; d.volleys = 3; d.areaRadius = 3f; d.markDelay = 1.15f; d.markScatter = 9f; d.lead = .5f; d.attackCue = roar; });

            _brain = Asset("Lord_Tepegoz", (LordData l) =>
            {
                l.title = "Tepegöz";
                l.roarRing = ring;
                l.phases = new[]
                {
                    new LordData.Phase { belowHealth = 1f, moves = new[] { club, hurl, stomp }, words = "Ocak kokusu bu. Kim yaktı benim uykumun üstüne ateşi?" },
                    new LordData.Phase { belowHealth = .66f, moves = new[] { club, hail, jump, hurl }, helper = imp, helperCount = 4, spoils = 5, embers = 12, remedies = 3, words = "Gözüme bakma, bekçi. Basat da bakmıştı!" },
                    new LordData.Phase { belowHealth = .33f, moves = new[] { club, quarry, hail, jump, stomp }, helper = charging, helperCount = 3, spoils = 6, embers = 14, remedies = 3, words = "Dağ üstüme yıkılsın, sen de altında kal!" }
                };
            });
            Creature("Tepegoz", new Shape(GiantDrawing(), GiantCell, 5.8f, 1.6f, 5.4f, 1.05f, 4.2f), d =>
            {
                d.displayName = "Tepegöz"; d.maxHealth = 4600; d.flinchDamage = 100000; d.chaseSpeed = 5.8f; d.acceleration = 34f; d.damage = 24; d.attack = FiendAttack.Claw; d.attackRange = 6.2f;
                d.frontArmor = .5f; d.armorAllAround = true; d.sightRange = 90f; d.sightAngle = 360f; d.memorySeconds = 60f; d.reelAt = .05f; d.reelSeconds = 5f;
                d.framesPerMetre = .5f; d.hurtFrame = 9; d.deadFrame = 11; d.windupFrame = 4; d.strikeFrame = 5; d.corpseSeconds = 14f; d.tearAt = 0f; d.embers = 20; d.dropChance = 0f; d.voiceVolume = 1f;
                d.alertCue = d.attackCue = roar; d.hurtCue = Cue("SFX_Tepegoz_Step"); d.deathCue = Cue("SFX_Tepegoz_Death");
            });
            _brain = null;
        }

        /// <summary>A bolt with a body: a lump of ice and rock instead of a flame.</summary>
        private static EnemyBolt Boulder(string name, float size, float radius)
        {
            string path = Prefabs + "Bolt_" + name + ".prefab";
            bool make = Missing(path);
            EnemyBolt bolt = Bolt(name, new Color(.55f, .75f, 1f), .5f, radius, "SFX_Rock_Throw", "SFX_Tepegoz_Slam", .3f);
            if (!make) return bolt;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            GameObject lump = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.DestroyImmediate(lump.GetComponent<Collider>());
            lump.name = "Lump";
            lump.layer = Projectile;
            lump.transform.SetParent(root.transform, false);
            lump.transform.localScale = new Vector3(size, size * .86f, size * .94f);
            lump.GetComponent<MeshRenderer>().sharedMaterial = Mat("Boulder", "SonKandil/Held Metal", m =>
            {
                m.SetFloat("_Held", 0f);
                m.SetFloat("_Polish", 0f);
                m.SetTexture("_BaseMap", Load<Texture2D>(Art + "t_ore.png"));
                m.SetTextureScale("_BaseMap", new Vector2(2f, 1f));
                m.SetColor("_BaseColor", new Color(1.25f, 1.35f, 1.5f));
            });
            Set(root.GetComponent<EnemyBolt>(), "spin", 420f, "burst", Fx("FX_GateHit"));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return Load<GameObject>(path).GetComponent<EnemyBolt>();
        }
    }
}

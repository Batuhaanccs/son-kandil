using SonKandil.Combat;
using SonKandil.Core.Audio;
using UnityEditor;
using UnityEngine;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Evren of the sinkhole: a chain of drawings with one mind.</summary>
    public static partial class JourneyForge
    {
        // Cells of the body sheet.
        private const int Spines = 0, Scar = 1, Wing = 2, Leg = 3, Slim = 4, TailHead = 6;

        public static GameObject Serpent()
        {
            var fire = new Color(1f, .55f, .16f);
            Material skull = Sprite("SerpentHead", "serpent_head", new Vector2(4f, 2f), fire * 4.6f, .5f);
            Material coat = Sprite("SerpentBody", "serpent_body", new Vector2(4f, 2f), fire * 2f, .42f);
            foreach (Material m in new[] { skull, coat })
            {
                m.SetFloat("_Free", 1f);
                m.SetVector("_OutlineFar", new Vector4(10f, 46f, 0f, 0f));
                m.SetFloat("_FarLift", .35f);
                // Pieces overlap: a drawn outline would show every seam.
                m.SetColor("_OutlineColor", new Color(1f, .8f, .55f, m == skull ? .55f : .0f));
                EditorUtility.SetDirty(m);
            }

            SerpentData data = Asset("Serpent_Evren", (SerpentData d) =>
            {
                d.title = "Evren";
                d.rising = "Göğün çarkını ben çeviririm, bekçi. Durdurdum.";
                d.fleeing = "Küllerin altı benim yuvam. İn de gör.";
                d.returning = "Yavrumun kemiklerine basıp geldin!";
                d.raging = "Çark kırılırsa gök de düşer!";
                d.bolt = Load<GameObject>(Prefabs + "Bolt_Fire.prefab").GetComponent<EnemyBolt>();
                d.mark = Load<GameObject>(Prefabs + "FireMark.prefab").GetComponent<FireMark>();
                d.ring = Load<GameObject>(Prefabs + "ShockRing.prefab").GetComponent<ShockRing>();
                d.dust = Fx("FX_GateHit");
                d.blast = Fx("FX_KegBlast");
                d.blood = Fx("FX_ImpactIchor");
                SoundCue Call(string name, int takes, float near, float far) => Voice("SFX_Serpent_" + name, takes, near, far);
                d.roarCue = Call("Roar", 3, 22f, 220f);
                d.inhaleCue = Call("Inhale", 0, 18f, 120f);
                d.breathCue = Call("Breath", 0, 18f, 140f);
                d.biteCue = Call("Bite", 0, 14f, 140f);
                d.chokeCue = Call("Choke", 0, 16f, 140f);
                d.hurtCue = Call("Hurt", 2, 12f, 110f);
                d.burrowCue = Call("Burrow", 0, 26f, 200f);
                d.deathCue = Call("Death", 0, 26f, 240f);
            });

            var root = new GameObject("Evren") { layer = 0 };
            var health = root.AddComponent<Health>();
            Set(health, "maxHealth", data.maxHealth, "invulnerabilityAfterHit", 0f, "damageReportChannel", Channel<DamageEventChannel>("DamageEvent"));
            var lord = root.AddComponent<SerpentLord>();
            var body = root.AddComponent<SerpentBody>();

            SerpentPiece Piece(string name, Material drawing, float cell, int frame, float radius, bool head)
            {
                GameObject go = Child(root, name, Vector3.zero, Enemy);
                var rigid = go.AddComponent<Rigidbody>();
                rigid.isKinematic = true;
                rigid.useGravity = false;
                var hide = go.AddComponent<SphereCollider>();
                hide.radius = radius;
                GameObject quad = Quad(go, "Drawing", drawing, Vector3.zero, new Vector2(cell, cell), Enemy);
                var piece = go.AddComponent<SerpentPiece>();
                Set(piece, "lord", lord, "drawing", quad.GetComponent<MeshRenderer>(), "hide", hide, "cell", cell, "frame", frame, "isHead", head);
                return piece;
            }

            SerpentPiece crown = Piece("Head", skull, 10f, 0, 2.8f, true);
            var neck = new SerpentPiece[4];
            for (int i = 0; i < neck.Length; i++) neck[i] = Piece("Neck" + i, coat, 6.2f + i * .55f, i == 0 ? Slim : Spines, 1.1f, false);
            var coils = new SerpentPiece[27];
            for (int i = 0; i < coils.Length; i++)
            {
                float k = i / (coils.Length - 1f), cell = 8.4f * (k < .55f ? 1f : Mathf.Lerp(1f, .5f, (k - .55f) / .45f));
                int frame = i == coils.Length - 1 ? TailHead : i is 1 or 10 ? Wing : i is 2 or 12 ? Leg : i is 6 or 15 ? Scar : k > .7f ? Slim : Spines;
                coils[i] = Piece("Coil" + i, coat, cell, frame, cell * .2f, false);
            }
            Set(body, "head", crown, "neck", neck, "coils", coils);

            GameObject breath = Child(root, "Breath", Vector3.zero, 0);
            Set(breath.AddComponent<FlameJet>(), "stream", Stream(breath), "scorch", Scorch(breath), "glow", Lamp(breath, "Glow", fire, 24f));
            Set(lord, "data", data, "body", body, "health", health, "jet", breath.GetComponent<FlameJet>(), "throat", Lamp(root, "Throat", fire, 18f));
            return Save(root, "Evren");
        }

        private static Light Lamp(GameObject parent, string name, Color color, float range)
        {
            var lamp = Child(parent, name, Vector3.zero, 0).AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = 0f;
            lamp.enabled = false;
            return lamp;
        }

        private static ParticleSystem Fire(GameObject parent, string name, int most)
        {
            var ps = Child(parent, name, Vector3.zero, 0).AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.maxParticles = most;
            ParticleSystem.ColorOverLifetimeModule tone = ps.colorOverLifetime;
            tone.enabled = true;
            var heat = new Gradient();
            heat.SetKeys(new[] { new GradientColorKey(new Color(1f, .93f, .62f), 0f), new GradientColorKey(new Color(1f, .5f, .1f), .4f), new GradientColorKey(new Color(.55f, .07f, .02f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(.95f, .7f), new GradientAlphaKey(.4f, 1f) });
            tone.color = heat;
            var drawing = ps.GetComponent<ParticleSystemRenderer>();
            drawing.sharedMaterial = Mat("SerpentFire", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                m.CopyPropertiesFromMaterial(Load<Material>("Assets/_Project/Materials/FX_Fire.mat"));
                m.SetColor("_BaseColor", new Color(3.2f, 2.1f, 1.3f, 1f));
            });
            drawing.maxParticleSize = .5f;
            return ps;
        }

        private static ParticleSystem Stream(GameObject parent)
        {
            ParticleSystem ps = Fire(parent, "Stream", 700);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startSize = new ParticleSystem.MinMaxCurve(.8f, 1.3f);
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 430f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3.4f;
            shape.radius = .5f;
            ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(2.9f, AnimationCurve.Linear(0f, .35f, 1f, 1f));
            return ps;
        }

        private static ParticleSystem Scorch(GameObject parent)
        {
            ParticleSystem ps = Fire(parent, "Scorch", 260);
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.8f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.6f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.45f, 1.3f);
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 1.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Fade(ps);
            return ps;
        }
    }
}

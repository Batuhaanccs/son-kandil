using System.Collections.Generic;
using System.Linq;
using SonKandil.Combat;
using SonKandil.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using F = SonKandil.Journey.EditorTools.JourneyForge;

namespace SonKandil.Journey.EditorTools
{
    /// <summary>Puts the journey's arms model in the player's hands: clips, controller, materials, muzzles, kandil flame.</summary>
    public static class JourneyArmsBuilder
    {
        private const string Model = "Assets/_Project/Art/Journey/Models/FP_JourneyArms.fbx";
        private const string ControllerPath = "Assets/_Project/Animation/FP_JourneyArms.controller";
        private const string MaskPath = "Assets/_Project/Animation/LeftArm.mask";
        private const int Hands = 13;

        private static AnimationClip Clip(string name) => AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__") && (c.name == name || c.name.EndsWith("|" + name)));

        private static void ImportClips()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation c in clips)
            {
                c.name = c.name.Split('|').Last();
                c.loopTime = c.name.EndsWith("_Idle") || c.name.EndsWith("_Walk") || c.name.EndsWith("_Run");
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static AvatarMask Mask(GameObject arms)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            if (mask != null) return mask;
            mask = new AvatarMask();
            mask.AddTransformPath(arms.transform, true);
            for (int i = 0; i < mask.transformCount; i++) mask.SetTransformActive(i, mask.GetTransformPath(i).Contains("shoulder.L"));
            AssetDatabase.CreateAsset(mask, MaskPath);
            return mask;
        }

        /// <summary>Same graph as the watch arms (locomotion blend trees per weapon type), with the journey's clips and two new moves.</summary>
        private static AnimatorController Controller(GameObject arms)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            AssetDatabase.CopyAsset("Assets/_Project/Animation/FP_Arms.controller", ControllerPath);
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            while (c.layers.Length > 1) c.RemoveLayer(1);
            c.AddParameter("Slash", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Thrust", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine root = c.layers[0].stateMachine;
            foreach (ChildAnimatorState child in root.states)
            {
                if (child.state.motion is BlendTree tree)
                {
                    ChildMotion[] kids = tree.children;
                    for (int i = 0; i < kids.Length; i++)
                    {
                        kids[i].motion = Clip(kids[i].motion.name);
                        kids[i].threshold = new[] { 0f, 5f, 9f }[Mathf.Min(i, 2)];
                    }
                    tree.useAutomaticThresholds = false;
                    tree.children = kids;
                }
                else if (child.state.motion != null) child.state.motion = Clip(child.state.motion.name);
            }
            AnimatorState slash = root.AddState("Slash");
            slash.motion = Clip("Slash");
            slash.speed = 1.12f;
            AnimatorStateTransition into = root.AddAnyStateTransition(slash);
            into.AddCondition(AnimatorConditionMode.If, 0f, "Slash");
            into.duration = .03f;
            into.hasExitTime = false;
            foreach ((string state, int type) in new[] { ("Pistol_Draw", 0), ("Long_Draw", 1) })
            {
                AnimatorStateTransition back = slash.AddTransition(root.states.First(s => s.state.name == state).state);
                back.hasExitTime = true;
                back.exitTime = .92f;
                back.duration = .04f;
                back.AddCondition(AnimatorConditionMode.Equals, type, "WeaponType");
            }

            var lampRoot = new AnimatorStateMachine { name = "Lamp", hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(lampRoot, c);
            AnimatorState rest = lampRoot.AddState("Rest"), thrust = lampRoot.AddState("Thrust");
            lampRoot.defaultState = rest;
            thrust.motion = Clip("Lamp_Thrust");
            AnimatorStateTransition go = lampRoot.AddAnyStateTransition(thrust);
            go.AddCondition(AnimatorConditionMode.If, 0f, "Thrust");
            go.duration = .04f;
            AnimatorStateTransition done = thrust.AddTransition(rest);
            done.hasExitTime = true;
            done.exitTime = .85f;
            done.duration = .12f;
            c.AddLayer(new AnimatorControllerLayer { name = "Lamp", defaultWeight = 1f, stateMachine = lampRoot, avatarMask = Mask(arms) });
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>Tone, dark band, glint and polish of everything he holds.</summary>
        private static Material Surface(string slot)
        {
            if (!slot.StartsWith("V_")) slot = "V_Skin";
            string texture = slot switch { "V_Wood" => "t_walnut", "V_Engrave" => "t_band", "V_Cloth" => "t_sleeve", _ => null };
            (Color tone, Color deep, Color glint, float polish) = slot switch
            {
                "V_Iron" => (new Color(.66f, .70f, .84f), new Color(.07f, .06f, .11f), new Color(1.3f, 1.25f, 1.25f), 1f),
                "V_Brass" => (new Color(1f, .70f, .30f), new Color(.15f, .045f, .03f), new Color(1.9f, 1.4f, .7f), 1f),
                "V_Engrave" => (new Color(1.15f, 1f, .85f), new Color(.14f, .05f, .03f), new Color(1.3f, .9f, .45f), .55f),
                "V_Wood" => (new Color(1.7f, 1.45f, 1.3f), new Color(.05f, .02f, .02f), new Color(.5f, .34f, .22f), .4f),
                "V_Bone" => (new Color(.80f, .70f, .52f), new Color(.24f, .14f, .10f), new Color(.5f, .42f, .3f), .35f),
                "V_Stone" => (new Color(.13f, .11f, .15f), new Color(.02f, .01f, .03f), new Color(.6f, .6f, .8f), .5f),
                "V_Crystal" => (new Color(.30f, .46f, .74f), new Color(.03f, .03f, .11f), new Color(.8f, 1.1f, 1.5f), .9f),
                "V_Storm" => (new Color(.35f, .75f, 1f), new Color(.06f, .20f, .42f), new Color(.8f, 1.3f, 1.6f), .7f),
                "V_Cloth" => (new Color(.62f, .52f, .58f), Color.black, Color.black, 0f),
                _ => (Color.white, Color.black, Color.black, 0f)
            };
            return F.Mat(slot, "SonKandil/Held Metal", m =>
            {
                if (texture != null) m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + texture + ".png"));
                if (slot == "V_Skin") m.SetTexture("_BaseMap", F.Load<Texture2D>("Assets/_Project/Art/FPArms/Arms_Skin.png"));
                m.SetColor("_BaseColor", tone);
                m.SetColor("_Deep", deep);
                m.SetColor("_Glint", glint);
                m.SetFloat("_Polish", polish);
                m.SetColor("_Emission", slot switch { "V_Glass" => new Color(2.4f, 1.05f, .2f), "V_Storm" => new Color(.10f, .52f, .95f), _ => Color.black });
            });
        }

        public static JourneyArms Build(WeaponViewmodel viewmodel, PlayerMotor motor, ArmData[] order, HandLamp lamp, Light glow)
        {
            ImportClips();
            var old = viewmodel.GetComponentInChildren<ViewmodelArms>(true);
            GameObject source = F.Load<GameObject>(Model);
            GameObject go = Object.Instantiate(source, viewmodel.transform);
            go.name = "FP_JourneyArms";
            go.transform.localPosition = old.transform.localPosition;
            go.transform.localRotation = old.transform.localRotation;
            go.transform.localScale = old.transform.localScale;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => Surface(m != null ? m.name.Split('.')[0] : "")).ToArray();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            }
            Transform Find(string n) => go.GetComponentsInChildren<Transform>(true).First(t => t.name == n);

            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = Controller(go);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var arms = go.AddComponent<ViewmodelArms>();
            MuzzleFlash flash = old.GetComponentsInChildren<MuzzleFlash>(true).First(f => f.transform.parent.name.Contains("Kubur"));
            Transform oldMuzzle = flash.transform.parent;
            F.Set(arms, "animator", animator, "motor", motor, "basePosition", old.BasePosition);
            var so = new SerializedObject(arms);
            so.FindProperty("baseRotation").quaternionValue = old.BaseRotation;
            SerializedProperty entries = so.FindProperty("entries");
            entries.arraySize = order.Length;
            for (int i = 0; i < order.Length; i++)
            {
                string gun = "Gun_" + order[i].name.Replace("Arm_", "");
                Transform body = Find(gun), muzzle = Find(gun + "_Muzzle");
                MuzzleFlash f = Object.Instantiate(flash, muzzle, false);
                f.name = "MuzzleFlash";
                if (order[i].shot == ArmShot.Chain) foreach (Light l in f.GetComponentsInChildren<Light>(true)) l.color = new Color(.5f, .85f, 1f);
                if (gun is "Gun_Alaybozan" or "Gun_Humbara") f.transform.localScale *= 1.8f;
                var model = body.gameObject.AddComponent<ViewmodelModel>();
                F.Set(model, "muzzle", muzzle, "muzzleFlash", f);
                SerializedProperty e = entries.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("weapon").objectReferenceValue = order[i].weapon;
                e.FindPropertyRelative("model").objectReferenceValue = model;
                e.FindPropertyRelative("weaponType").intValue = gun is "Gun_Kubur" or "Gun_Yada" ? 0 : 1;
                body.gameObject.SetActive(i == 0);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            F.Set(viewmodel, "arms", arms);

            // A living flame in the kandil.
            Transform wick = Find("Kandil_Flame");
            var holder = new GameObject("Flame");
            holder.transform.SetParent(wick, false);
            holder.transform.rotation = Quaternion.identity;
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.name = "Tongue";
            flame.transform.SetParent(holder.transform, false);
            var tongue = flame.GetComponent<MeshRenderer>();
            tongue.sharedMaterial = F.Mat("WickFlame", "SonKandil/Wick Flame", _ => { });
            tongue.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Sparks above it.
            ParticleSystem fire = F.Flames(holder, Vector3.up * .05f, .006f, .02f);
            ParticleSystem.MainModule main = fire.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startSize = new ParticleSystem.MinMaxCurve(.006f, .012f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.10f, .24f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .7f);
            ParticleSystem.EmissionModule emission = fire.emission;
            emission.rateOverTime = 7f;
            F.Set(lamp, "flameVisual", holder.transform);
            SunBuilder.Kindling(lamp, lamp.transform.root.GetComponentInChildren<JourneyContext>(true), holder.transform);

            var shield = lamp.gameObject.AddComponent<ViewmodelLightShield>();
            Camera hands = viewmodel.transform.root.GetComponentsInChildren<Camera>(true).First(c => c.name == "ViewmodelCamera");
            F.Set(shield, "lamp", glow, "viewmodelCamera", hands);
            if (!hands.TryGetComponent(out SteadyHands steady)) steady = hands.gameObject.AddComponent<SteadyHands>();
            F.Set(steady, "head", viewmodel.transform.parent, "picture", hands.transform.parent);

            var moves = go.AddComponent<JourneyArms>();
            F.Set(moves, "animator", animator, "lamp", lamp, "blade", Find("Gun_Yatagan").gameObject, "viewmodel", viewmodel);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Hands;
            Object.DestroyImmediate(old.gameObject);
            return moves;
        }
    }
}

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

        private static Material Surface(string slot)
        {
            string texture = slot switch { "V_Wood" => "t_walnut", "V_Iron" => "t_steel", "V_Brass" => "t_brass", "V_Cloth" => "t_sleeve", _ => null };
            if (!slot.StartsWith("V_")) return F.Load<Material>("Assets/_Project/Art/FPArms/FP_Arms_Skin.mat");
            return F.Mat(slot, "Universal Render Pipeline/Simple Lit", m =>
            {
                if (texture != null) m.SetTexture("_BaseMap", F.Load<Texture2D>(F.Art + texture + ".png"));
                m.SetColor("_BaseColor", slot switch
                {
                    "V_Iron" => new Color(1.5f, 1.5f, 1.6f), "V_Bone" => new Color(.75f, .66f, .5f), "V_Stone" => new Color(.13f, .11f, .15f),
                    "V_Glass" => new Color(1f, .5f, .15f), "V_Storm" => new Color(.3f, .8f, 1f), _ => Color.white
                });
                bool metal = slot is "V_Iron" or "V_Brass";
                m.SetFloat("_SpecularHighlights", metal ? 1f : 0f);
                if (metal)
                {
                    m.EnableKeyword("_SPECULAR_COLOR");
                    m.SetColor("_SpecColor", slot == "V_Brass" ? new Color(.7f, .5f, .25f, .45f) : new Color(.45f, .45f, .5f, .5f));
                }
                else m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                if (slot is not ("V_Glass" or "V_Storm")) return;
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", slot == "V_Glass" ? new Color(2.6f, 1.1f, .25f) : new Color(.5f, 1.8f, 2.6f));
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
            ParticleSystem fire = F.Flames(holder, Vector3.zero, .012f, .02f);
            ParticleSystem.MainModule main = fire.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .06f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.07f, .16f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .45f);
            ParticleSystem.EmissionModule emission = fire.emission;
            emission.rateOverTime = 26f;
            F.Set(lamp, "flameVisual", holder.transform);

            var shield = lamp.gameObject.AddComponent<ViewmodelLightShield>();
            Camera hands = viewmodel.transform.root.GetComponentsInChildren<Camera>(true).First(c => c.name == "ViewmodelCamera");
            F.Set(shield, "lamp", glow, "viewmodelCamera", hands);

            var moves = go.AddComponent<JourneyArms>();
            F.Set(moves, "animator", animator, "lamp", lamp, "blade", Find("Gun_Yatagan").gameObject, "viewmodel", viewmodel);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Hands;
            Object.DestroyImmediate(old.gameObject);
            return moves;
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubwayRunner.EditorTools
{
    /// <summary>
    /// Builds an authentic chubby/fat Tunisian National Police Officer (Al-Chorta / الشرطة)
    /// chaser prefab, custom heavy-waddle AnimatorController, whistle SFX wiring, and
    /// places him directly behind the player in GameScene.unity.
    /// </summary>
    public static class TunisianPoliceUpdater
    {
        private const string TexDir       = "Assets/Textures/TunisPolice";
        private const string MaterialsDir = "Assets/Materials";
        private const string AnimDir      = "Assets/Animations";
        private const string PrefabsDir   = "Assets/Prefabs";
        private const string AudioDir     = "Assets/Audio";

        private struct PoliceMats
        {
            public Material shirtFront;
            public Material shirtSolid;
            public Material navy;
            public Material capBandRed;
            public Material leather;
            public Material glossBlack;
            public Material gold;
            public Material silver;
            public Material skin;
            public Material cheekRosy;
            public Material mustache;
            public Material badgeChest;
            public Material patchArm;
            public Material badgeCap;
            public Material dust;
        }

        [MenuItem("Tools/Subway Runner/Add Tunisian Police Officer")]
        public static void ApplyAll()
        {
            Debug.Log("[TunisianPoliceUpdater] Building fat Tunisian Police Officer (Al-Chorta)...");
            AssetDatabase.Refresh();
            ConfigureTextures();

            PoliceMats mats = CreateMaterials();
            AnimatorController controller = CreatePoliceAnimator();
            GameObject prefab = BuildAndSavePolicePrefab(mats, controller);

            AudioClip whistle = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/police_whistle.wav");

            UpdateSceneAudio("Assets/Scenes/MainMenu.unity", whistle);
            UpdateGameScene(prefab, whistle);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TunisianPoliceUpdater] DONE! Fat Tunisian Police Officer added and wired into GameScene.");
        }

        private static void ConfigureTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }
        }

        private static PoliceMats CreateMaterials()
        {
            PoliceMats m = new PoliceMats();
            m.shirtFront = MakeLit("Mat_PoliceShirtFront", Color.white, 0f, 0.25f, TexDir + "/TunisPoliceShirt.png");
            m.shirtSolid = MakeLit("Mat_PoliceShirtSolid", Hex("#7CAED4"), 0f, 0.25f);
            m.navy       = MakeLit("Mat_PoliceNavy", Hex("#162640"), 0.05f, 0.28f);
            m.capBandRed = MakeLit("Mat_PoliceCapRed", Hex("#D61822"), 0.05f, 0.38f);
            m.leather    = MakeLit("Mat_PoliceLeather", Hex("#16171A"), 0.25f, 0.62f);
            m.glossBlack = MakeLit("Mat_PoliceGlossBlack", Hex("#0C0D10"), 0.45f, 0.88f);
            m.gold       = MakeLit("Mat_PoliceGold", Hex("#E8B836"), 0.90f, 0.78f);
            m.silver     = MakeLit("Mat_PoliceSilver", Hex("#D6DCE2"), 0.92f, 0.84f);
            m.skin       = MakeLit("Mat_PoliceSkin", Hex("#DDA67E"), 0f, 0.30f);
            m.cheekRosy  = MakeLit("Mat_PoliceCheek", Hex("#D98972"), 0f, 0.28f);
            m.mustache   = MakeLit("Mat_PoliceMustache", Hex("#1F1814"), 0f, 0.20f);
            m.badgeChest = MakeLit("Mat_PoliceBadgeChest", Color.white, 0.35f, 0.58f, TexDir + "/TunisPoliceBadge.png");
            m.patchArm   = MakeLit("Mat_PolicePatchArm", Color.white, 0.08f, 0.35f, TexDir + "/TunisPolicePatch.png");
            m.badgeCap   = MakeLit("Mat_PoliceBadgeCap", Color.white, 0.40f, 0.62f, TexDir + "/TunisPoliceCapBadge.png");

            m.dust = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_ParticleDust.mat");
            if (m.dust == null)
                m.dust = MakeLit("Mat_ParticleDust", new Color(0.76f, 0.74f, 0.70f, 0.45f), 0f, 0.1f);
            return m;
        }

        private static Material MakeLit(string name, Color color, float metallic, float smoothness, string texPath = null)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (!string.IsNullOrEmpty(texPath))
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }

        #region Animator & Heavy Waddle Clips

        private static AnimatorController CreatePoliceAnimator()
        {
            string path = AnimDir + "/PoliceAnimator.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
                AssetDatabase.DeleteAsset(path);

            AnimationClip idle  = CreatePoliceIdleClip();
            AnimationClip run   = CreatePoliceRunClip();
            AnimationClip jump  = CreatePoliceJumpClip();
            AnimationClip catchC = CreatePoliceCatchClip();

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Catch", AnimatorControllerParameterType.Trigger);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "SpeedMultiplier",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState sIdle  = sm.AddState("Idle", new Vector3(260, 40, 0));   sIdle.motion = idle;
            AnimatorState sRun   = sm.AddState("Run", new Vector3(260, 150, 0));   sRun.motion = run;
            sRun.speedParameterActive = true;
            sRun.speedParameter = "SpeedMultiplier";
            AnimatorState sJump  = sm.AddState("Jump", new Vector3(520, 110, 0));  sJump.motion = jump;
            AnimatorState sCatch = sm.AddState("Catch", new Vector3(260, 260, 0)); sCatch.motion = catchC;

            sm.defaultState = sIdle;

            var tIdleToRun = sIdle.AddTransition(sRun);
            tIdleToRun.hasExitTime = false;
            tIdleToRun.duration = 0.1f;
            tIdleToRun.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");

            var tRunToIdle = sRun.AddTransition(sIdle);
            tRunToIdle.hasExitTime = false;
            tRunToIdle.duration = 0.14f;
            tRunToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");

            var tRunToJump = sRun.AddTransition(sJump);
            tRunToJump.hasExitTime = false;
            tRunToJump.duration = 0.08f;
            tRunToJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");

            var tJumpToRun = sJump.AddTransition(sRun);
            tJumpToRun.hasExitTime = true;
            tJumpToRun.exitTime = 0.90f;
            tJumpToRun.duration = 0.1f;

            var tAnyToCatch = sm.AddAnyStateTransition(sCatch);
            tAnyToCatch.hasExitTime = false;
            tAnyToCatch.duration = 0.08f;
            tAnyToCatch.canTransitionToSelf = false;
            tAnyToCatch.AddCondition(AnimatorConditionMode.If, 0, "Catch");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip MakeClip(string fileName, bool loop)
        {
            string path = AnimDir + "/" + fileName;
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null)
                AssetDatabase.DeleteAsset(path);

            AnimationClip clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(fileName), frameRate = 60f };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static void SetCurve(AnimationClip clip, string path, string property, params Keyframe[] keys)
        {
            AnimationCurve curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
                AnimationUtility.SetKeyBroken(curve, i, false);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }

        private static AnimationClip CreatePoliceIdleClip()
        {
            AnimationClip c = MakeClip("PoliceIdle.anim", true);
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.90f), new Keyframe(0.6f, 0.95f), new Keyframe(1.2f, 0.90f));
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 2f), new Keyframe(0.6f, 6f), new Keyframe(1.2f, 2f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -15f), new Keyframe(0.6f, -22f), new Keyframe(1.2f, -15f));
            return c;
        }

        private static AnimationClip CreatePoliceRunClip()
        {
            AnimationClip c = MakeClip("PoliceRun.anim", true);
            float t = 0.62f; // Slightly heavier slower stride than the agile player!
            float q = t * 0.25f;
            float h = t * 0.5f;
            float q3 = t * 0.75f;

            // Heavy thumping waddle bounce
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.86f), new Keyframe(q, 0.98f), new Keyframe(h, 0.86f),
                new Keyframe(q3, 0.98f), new Keyframe(t, 0.86f));
            SetCurve(c, "Rig/Hips", "localEulerAnglesRaw.y",
                new Keyframe(0f, -10f), new Keyframe(h, 10f), new Keyframe(t, -10f));
            SetCurve(c, "Rig/Hips", "localEulerAnglesRaw.z",
                new Keyframe(0f, 5f), new Keyframe(h, -5f), new Keyframe(t, 5f));

            // Forward huffing puffing lean
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 18f), new Keyframe(q, 14f), new Keyframe(h, 18f),
                new Keyframe(q3, 14f), new Keyframe(t, 18f));

            // Thick legs churning hard
            SetCurve(c, "Rig/Hips/LeftUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, -38f), new Keyframe(h, 36f), new Keyframe(t, -38f));
            SetCurve(c, "Rig/Hips/RightUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 36f), new Keyframe(h, -38f), new Keyframe(t, 36f));
            SetCurve(c, "Rig/Hips/LeftUpperLeg/LeftLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 24f), new Keyframe(q, 62f), new Keyframe(h, 16f), new Keyframe(q3, 52f), new Keyframe(t, 24f));
            SetCurve(c, "Rig/Hips/RightUpperLeg/RightLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 16f), new Keyframe(q, 52f), new Keyframe(h, 24f), new Keyframe(q3, 62f), new Keyframe(t, 16f));

            // Wide pumping arms (holding baton in right hand!)
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, 52f), new Keyframe(h, -58f), new Keyframe(t, 52f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.z",
                new Keyframe(0f, 16f), new Keyframe(t, 16f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -55f), new Keyframe(h, 42f), new Keyframe(t, -55f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.z",
                new Keyframe(0f, -18f), new Keyframe(t, -18f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm/LeftLowerArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -76f), new Keyframe(t, -76f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm/RightLowerArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -68f), new Keyframe(t, -68f));

            return c;
        }

        private static AnimationClip CreatePoliceJumpClip()
        {
            AnimationClip c = MakeClip("PoliceJump.anim", false);
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.90f), new Keyframe(0.22f, 1.02f), new Keyframe(0.56f, 0.90f));
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 16f), new Keyframe(0.25f, -4f), new Keyframe(0.56f, 14f));
            SetCurve(c, "Rig/Hips/LeftUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, -48f), new Keyframe(0.56f, -25f));
            SetCurve(c, "Rig/Hips/RightUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 18f), new Keyframe(0.56f, 22f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -108f), new Keyframe(0.56f, -65f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -118f), new Keyframe(0.56f, -68f));
            return c;
        }

        private static AnimationClip CreatePoliceCatchClip()
        {
            AnimationClip c = MakeClip("PoliceCatch.anim", false);
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.88f), new Keyframe(0.18f, 0.92f), new Keyframe(0.45f, 0.90f));
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 18f), new Keyframe(0.22f, 24f), new Keyframe(0.45f, 8f));
            // Left arm grabs forward toward the player!
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -35f), new Keyframe(0.22f, -88f), new Keyframe(0.45f, -72f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm/LeftLowerArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -20f), new Keyframe(0.22f, -12f), new Keyframe(0.45f, -18f));
            // Right arm raises baton overhead dramatically!
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -40f), new Keyframe(0.22f, -145f), new Keyframe(0.45f, -125f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.z",
                new Keyframe(0f, -12f), new Keyframe(0.22f, -26f), new Keyframe(0.45f, -20f));
            return c;
        }

        #endregion

        #region Fat Tunisian Police Officer 3D Model

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject BuildAndSavePolicePrefab(PoliceMats m, AnimatorController controller)
        {
            GameObject root = new GameObject("TunisianPolice");

            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            Animator anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            Transform rig = new GameObject("Rig").transform;
            rig.SetParent(visual.transform, false);

            // Wide hips & heavy posterior
            Transform hips = new GameObject("Hips").transform;
            hips.SetParent(rig, false);
            hips.localPosition = new Vector3(0f, 0.90f, 0f);
            Part("Pelvis", PrimitiveType.Sphere, hips, new Vector3(0f, 0.04f, -0.02f), new Vector3(0.76f, 0.44f, 0.62f), m.navy);

            // Spine (wide stocky chest + unmistakable big round Tunisian pot belly!)
            Transform spine = new GameObject("Spine").transform;
            spine.SetParent(hips, false);
            spine.localPosition = new Vector3(0f, 0.14f, 0f);

            // Upper broad chest & shoulders (powder blue uniform shirt)
            Part("TorsoChest", PrimitiveType.Sphere, spine, new Vector3(0f, 0.40f, 0f), new Vector3(0.76f, 0.62f, 0.56f), m.shirtSolid);
            // Center button placket & breast pockets matching authentic Tunisian summer uniform
            Part("ShirtPlacket", PrimitiveType.Cube, spine, new Vector3(0f, 0.42f, 0.268f), new Vector3(0.085f, 0.36f, 0.03f), m.shirtFront);
            Part("PocketL", PrimitiveType.Cube, spine, new Vector3(-0.18f, 0.43f, 0.246f), new Vector3(0.14f, 0.13f, 0.03f), m.shirtSolid, new Vector3(0f, 12f, 0f));
            Part("PocketR", PrimitiveType.Cube, spine, new Vector3(0.18f, 0.43f, 0.246f), new Vector3(0.14f, 0.13f, 0.03f), m.shirtSolid, new Vector3(0f, -12f, 0f));
            Part("PocketFlapL", PrimitiveType.Cube, spine, new Vector3(-0.18f, 0.48f, 0.256f), new Vector3(0.148f, 0.042f, 0.034f), m.navy, new Vector3(0f, 12f, 0f));
            Part("PocketFlapR", PrimitiveType.Cube, spine, new Vector3(0.18f, 0.48f, 0.256f), new Vector3(0.148f, 0.042f, 0.034f), m.navy, new Vector3(0f, -12f, 0f));

            // BIG ROUND BELLY (referenced by PoliceChaser.bellyTransform for comedic bounce & panting!)
            Transform belly = new GameObject("Belly").transform;
            belly.SetParent(spine, false);
            belly.localPosition = new Vector3(0f, 0.18f, 0.16f);
            Part("BellySphere", PrimitiveType.Sphere, belly, Vector3.zero, new Vector3(0.84f, 0.64f, 0.72f), m.shirtSolid);
            // Lower navy trouser waist bulging snugly under the belly
            Part("BellyButtonLine", PrimitiveType.Cylinder, belly, new Vector3(0f, 0.0f, 0.34f), new Vector3(0.045f, 0.02f, 0.045f), m.navy, new Vector3(90f, 0f, 0f));
            Part("BellyButtonTop", PrimitiveType.Cylinder, belly, new Vector3(0f, 0.12f, 0.32f), new Vector3(0.045f, 0.02f, 0.045f), m.navy, new Vector3(90f, 0f, 0f));

            // Thick black leather duty belt circling the wide belly!
            Part("DutyBelt", PrimitiveType.Cylinder, spine, new Vector3(0f, 0.02f, 0.06f), new Vector3(0.86f, 0.058f, 0.74f), m.leather);
            // Shiny gold brass belt buckle right in front
            Part("BeltBuckle", PrimitiveType.Cube, spine, new Vector3(0f, 0.02f, 0.43f), new Vector3(0.16f, 0.11f, 0.05f), m.gold);
            // Police radio holster + antenna on left hip
            Part("RadioPouch", PrimitiveType.Cube, spine, new Vector3(-0.42f, 0.04f, 0.06f), new Vector3(0.12f, 0.20f, 0.14f), m.leather);
            Part("RadioAntenna", PrimitiveType.Cylinder, spine, new Vector3(-0.44f, 0.22f, 0.06f), new Vector3(0.025f, 0.14f, 0.025f), m.glossBlack);
            // Handcuffs pouch on right hip
            Part("CuffPouch", PrimitiveType.Cube, spine, new Vector3(0.42f, 0.03f, 0.08f), new Vector3(0.12f, 0.14f, 0.12f), m.leather);
            // Back utility pouch (visible directly to the player camera!)
            Part("BackPouch", PrimitiveType.Cube, spine, new Vector3(0f, 0.03f, -0.32f), new Vector3(0.28f, 0.14f, 0.12f), m.leather);
            // Back crisp navy shirt yoke stripe + gold embroidered detail so officer reads unmistakably from behind too!
            Part("BackPatch", PrimitiveType.Quad, spine, new Vector3(0f, 0.44f, -0.282f), new Vector3(0.32f, 0.30f, 1f), m.patchArm, Vector3.zero);

            // Collar + Epaulettes with gold Tunisian officer stripes
            Part("Collar", PrimitiveType.Cylinder, spine, new Vector3(0f, 0.69f, 0.02f), new Vector3(0.32f, 0.05f, 0.28f), m.shirtSolid);
            Part("EpauletteL", PrimitiveType.Cube, spine, new Vector3(-0.28f, 0.66f, 0.0f), new Vector3(0.16f, 0.035f, 0.09f), m.navy, new Vector3(0f, 0f, 10f));
            Part("EpauletteR", PrimitiveType.Cube, spine, new Vector3(0.28f, 0.66f, 0.0f), new Vector3(0.16f, 0.035f, 0.09f), m.navy, new Vector3(0f, 0f, -10f));
            Part("RankStripeL", PrimitiveType.Cube, spine, new Vector3(-0.30f, 0.68f, 0.0f), new Vector3(0.05f, 0.015f, 0.095f), m.gold, new Vector3(0f, 0f, 10f));
            Part("RankStripeR", PrimitiveType.Cube, spine, new Vector3(0.30f, 0.68f, 0.0f), new Vector3(0.05f, 0.015f, 0.095f), m.gold, new Vector3(0f, 0f, -10f));

            // Tunisian Gold Shield Chest Badge + Silver Pea-Whistle on lanyard
            Part("ChestBadge", PrimitiveType.Quad, spine, new Vector3(-0.18f, 0.42f, 0.285f), new Vector3(0.125f, 0.125f, 1f), m.badgeChest, new Vector3(6f, 192f, 0f));
            Part("Whistle", PrimitiveType.Sphere, spine, new Vector3(0.08f, 0.56f, 0.27f), new Vector3(0.06f, 0.05f, 0.09f), m.silver);

            // Thick Neck & Round Chubby Head + Mustache + Sunglasses + Tunisian Peaked Cap (Képi)
            Transform head = new GameObject("Head").transform;
            head.SetParent(spine, false);
            head.localPosition = new Vector3(0f, 0.72f, 0.02f);

            Part("Neck", PrimitiveType.Cylinder, head, new Vector3(0f, 0.04f, 0f), new Vector3(0.28f, 0.09f, 0.26f), m.skin);
            Part("Skull", PrimitiveType.Sphere, head, new Vector3(0f, 0.22f, 0f), new Vector3(0.42f, 0.40f, 0.42f), m.skin);
            // Double chin & rosy chubby cheeks!
            Part("DoubleChin", PrimitiveType.Sphere, head, new Vector3(0f, 0.09f, 0.11f), new Vector3(0.28f, 0.13f, 0.22f), m.skin);
            Part("CheekL", PrimitiveType.Sphere, head, new Vector3(-0.15f, 0.18f, 0.14f), new Vector3(0.14f, 0.12f, 0.12f), m.cheekRosy);
            Part("CheekR", PrimitiveType.Sphere, head, new Vector3(0.15f, 0.18f, 0.14f), new Vector3(0.14f, 0.12f, 0.12f), m.cheekRosy);
            Part("Nose", PrimitiveType.Sphere, head, new Vector3(0f, 0.21f, 0.20f), new Vector3(0.08f, 0.07f, 0.09f), m.cheekRosy);
            Part("EarL", PrimitiveType.Sphere, head, new Vector3(-0.21f, 0.22f, 0f), new Vector3(0.07f, 0.11f, 0.08f), m.skin);
            Part("EarR", PrimitiveType.Sphere, head, new Vector3(0.21f, 0.22f, 0f), new Vector3(0.07f, 0.11f, 0.08f), m.skin);

            // Bold classic dark Tunisian mustache!
            Part("MustacheL", PrimitiveType.Capsule, head, new Vector3(-0.06f, 0.15f, 0.195f), new Vector3(0.05f, 0.08f, 0.045f), m.mustache, new Vector3(0f, 0f, 76f));
            Part("MustacheR", PrimitiveType.Capsule, head, new Vector3(0.06f, 0.15f, 0.195f), new Vector3(0.05f, 0.08f, 0.045f), m.mustache, new Vector3(0f, 0f, -76f));

            // Dark Aviator Sunglasses
            Part("ShadeL", PrimitiveType.Cube, head, new Vector3(-0.085f, 0.255f, 0.195f), new Vector3(0.12f, 0.068f, 0.03f), m.glossBlack);
            Part("ShadeR", PrimitiveType.Cube, head, new Vector3(0.085f, 0.255f, 0.195f), new Vector3(0.12f, 0.068f, 0.03f), m.glossBlack);
            Part("ShadeBridge", PrimitiveType.Cube, head, new Vector3(0f, 0.268f, 0.198f), new Vector3(0.06f, 0.018f, 0.025f), m.gold);

            // Iconic Tunisian Police Peaked Cap (Képi) with red band, gold strap, glossy visor & Tunisian emblem!
            Part("CapBase", PrimitiveType.Cylinder, head, new Vector3(0f, 0.35f, 0.01f), new Vector3(0.43f, 0.055f, 0.43f), m.navy);
            Part("CapRedBand", PrimitiveType.Cylinder, head, new Vector3(0f, 0.385f, 0.01f), new Vector3(0.445f, 0.022f, 0.445f), m.capBandRed);
            Part("CapCrown", PrimitiveType.Cylinder, head, new Vector3(0f, 0.45f, 0.0f), new Vector3(0.51f, 0.06f, 0.50f), m.navy, new Vector3(-6f, 0f, 0f));
            Part("CapVisor", PrimitiveType.Cylinder, head, new Vector3(0f, 0.335f, 0.17f), new Vector3(0.40f, 0.018f, 0.24f), m.glossBlack, new Vector3(14f, 0f, 0f));
            Part("CapChinStrap", PrimitiveType.Cube, head, new Vector3(0f, 0.365f, 0.215f), new Vector3(0.32f, 0.022f, 0.022f), m.gold);
            Part("CapEmblem", PrimitiveType.Quad, head, new Vector3(0f, 0.445f, 0.260f), new Vector3(0.11f, 0.11f, 1f), m.badgeCap, new Vector3(6f, 180f, 0f));

            // Thick stocky arms with الشرطة / POLICE shoulder patches + baton in right hand!
            BuildPoliceArm(spine, "Left", -0.44f, m, false);
            BuildPoliceArm(spine, "Right", 0.44f, m, true);

            // Sturdy thick legs in dark navy trousers & chunky black duty boots
            BuildPoliceLeg(hips, "Left", -0.20f, m);
            BuildPoliceLeg(hips, "Right", 0.20f, m);

            // Boot dust particle system
            GameObject dustGO = new GameObject("PoliceDust");
            dustGO.transform.SetParent(root.transform, false);
            dustGO.transform.localPosition = new Vector3(0f, 0.08f, -0.25f);
            ParticleSystem ps = dustGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startColor = new Color(0.76f, 0.72f, 0.65f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 18f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 0f));
            dustGO.GetComponent<ParticleSystemRenderer>().sharedMaterial = m.dust;

            // Attach PoliceChaser component & wire references
            PoliceChaser chaser = root.AddComponent<PoliceChaser>();
            SerializedObject so = new SerializedObject(chaser);
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            so.FindProperty("bellyTransform").objectReferenceValue = belly;
            so.FindProperty("runDustParticles").objectReferenceValue = ps;
            so.ApplyModifiedPropertiesWithoutUndo();

            string prefabPath = PrefabsDir + "/TunisianPolice.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildPoliceArm(Transform spine, string side, float xOffset, PoliceMats m, bool holdBaton)
        {
            Transform upper = new GameObject(side + "UpperArm").transform;
            upper.SetParent(spine, false);
            upper.localPosition = new Vector3(xOffset, 0.56f, 0f);
            Part("Sleeve", PrimitiveType.Capsule, upper, new Vector3(0f, -0.14f, 0f), new Vector3(0.24f, 0.19f, 0.24f), m.shirtSolid);
            // Dark navy cuff trim + authentic Tunisian POLICE / الشرطة shoulder patch!
            Part("SleeveTrim", PrimitiveType.Cylinder, upper, new Vector3(0f, -0.25f, 0f), new Vector3(0.24f, 0.025f, 0.24f), m.navy);
            float outwardX = xOffset < 0f ? -0.125f : 0.125f;
            float yaw = xOffset < 0f ? 90f : -90f;
            Part("ArmPatch", PrimitiveType.Quad, upper, new Vector3(outwardX, -0.13f, 0f), new Vector3(0.13f, 0.13f, 1f), m.patchArm, new Vector3(0f, yaw, 0f));

            Transform lower = new GameObject(side + "LowerArm").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(0f, -0.28f, 0f);
            Part("Forearm", PrimitiveType.Capsule, lower, new Vector3(0f, -0.14f, 0f), new Vector3(0.18f, 0.16f, 0.18f), m.skin);
            Part("Hand", PrimitiveType.Sphere, lower, new Vector3(0f, -0.28f, 0f), Vector3.one * 0.15f, m.skin);

            if (holdBaton)
            {
                // Classic black rubber police baton!
                Part("Baton", PrimitiveType.Cylinder, lower, new Vector3(0.02f, -0.32f, 0.20f), new Vector3(0.055f, 0.30f, 0.055f), m.leather, new Vector3(78f, 0f, 0f));
                Part("BatonGuard", PrimitiveType.Cylinder, lower, new Vector3(0.02f, -0.28f, 0.08f), new Vector3(0.09f, 0.02f, 0.09f), m.glossBlack, new Vector3(78f, 0f, 0f));
            }
        }

        private static void BuildPoliceLeg(Transform hips, string side, float xOffset, PoliceMats m)
        {
            Transform upper = new GameObject(side + "UpperLeg").transform;
            upper.SetParent(hips, false);
            upper.localPosition = new Vector3(xOffset, -0.06f, 0f);
            Part("Thigh", PrimitiveType.Capsule, upper, new Vector3(0f, -0.21f, 0f), new Vector3(0.28f, 0.24f, 0.28f), m.navy);

            Transform lower = new GameObject(side + "LowerLeg").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(0f, -0.40f, 0f);
            Part("Calf", PrimitiveType.Capsule, lower, new Vector3(0f, -0.19f, 0f), new Vector3(0.23f, 0.22f, 0.23f), m.navy);
            // Heavy black leather duty boots
            Part("Boot", PrimitiveType.Cube, lower, new Vector3(0f, -0.40f, 0.09f), new Vector3(0.23f, 0.16f, 0.38f), m.leather);
            Part("BootSole", PrimitiveType.Cube, lower, new Vector3(0f, -0.48f, 0.09f), new Vector3(0.24f, 0.045f, 0.39f), m.glossBlack);
        }

        #endregion

        #region Scene Wiring

        private static void UpdateSceneAudio(string scenePath, AudioClip whistle)
        {
            if (whistle == null) return;
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            AudioManager am = Object.FindAnyObjectByType<AudioManager>();
            if (am != null)
            {
                am.policeWhistleClip = whistle;
                EditorUtility.SetDirty(am);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void UpdateGameScene(GameObject policePrefab, AudioClip whistle)
        {
            string scenePath = "Assets/Scenes/GameScene.unity";
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Wire police whistle clip
            AudioManager am = Object.FindAnyObjectByType<AudioManager>();
            if (am != null && whistle != null)
            {
                am.policeWhistleClip = whistle;
                EditorUtility.SetDirty(am);
            }

            // Remove old TunisianPolice instance if re-running
            GameObject existing = GameObject.Find("TunisianPolice");
            if (existing != null) Object.DestroyImmediate(existing);

            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            Vector3 spawnPos = player != null ? player.transform.position + new Vector3(0f, 0f, -2.3f) : new Vector3(0f, 0f, -2.3f);

            GameObject policeGO = (GameObject)PrefabUtility.InstantiatePrefab(policePrefab);
            policeGO.name = "TunisianPolice";
            policeGO.transform.position = spawnPos;
            policeGO.transform.rotation = Quaternion.identity;

            PoliceChaser chaser = policeGO.GetComponent<PoliceChaser>();
            if (chaser != null && player != null)
            {
                SerializedObject so = new SerializedObject(chaser);
                so.FindProperty("player").objectReferenceValue = player;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Pull CameraFollow slightly back so BOTH the player and the fat Tunisian officer chasing behind are clearly visible!
            CameraFollow cam = Object.FindAnyObjectByType<CameraFollow>();
            if (cam != null)
            {
                SerializedObject cso = new SerializedObject(cam);
                cso.FindProperty("offset").vector3Value = new Vector3(0f, 5.15f, -9.2f);
                cso.FindProperty("lookAheadDistance").floatValue = 10.5f;
                cso.FindProperty("lookHeightOffset").floatValue = 1.45f;
                cso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(cam);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        #endregion
    }
}

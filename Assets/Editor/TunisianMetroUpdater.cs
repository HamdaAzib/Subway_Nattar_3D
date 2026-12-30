using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SubwayRunner.EditorTools
{
    /// <summary>
    /// Upgrades the project's train prefabs and MainMenu showcase to authentic
    /// Tunisian Metro Léger (Transtu) designs — both the classic boxy green Transtu
    /// metro and the modern white-and-green Citadis tram — with real line numbers (1-6)
    /// and Tunisian destinations (Ben Arous, Ariana, Ibn Khaldoun, Kheireddine, Tunis Marine, El Mourouj 4).
    /// Preserves existing prefab GUIDs so GameScene and MainMenu references stay intact.
    /// </summary>
    public static class TunisianMetroUpdater
    {
        private const string TunisTexDir  = "Assets/Textures/TunisMetro";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir   = "Assets/Prefabs";

        private static readonly string[] LineKeys =
        {
            "Line1_BenArous",
            "Line2_Ariana",
            "Line3_IbnKhaldoun",
            "Line4_Kheireddine",
            "Line5_TunisMarine",
            "Line6_ElMourouj4"
        };

        private struct TunisMaterials
        {
            public Material classicGreen;
            public Material classicFront;
            public Material modernWhite;
            public Material greenSolid;
            public Material greenDark;
            public Material whiteSolid;
            public Material navy;
            public Material glossBlack;
            public Material turnAmber;
            public Material metalTrim;
            public Material window;
            public Material underbody;
            public Material headlight;
            public Material taillight;
            public Material safetyYellow;
            public Material hazardStripes;
            public Material railSteel;
            public Material darkMetal;
            public Material[] ledMats;
            public Material[] plaqueMats;
            public Material[] sideMats;
        }

        [MenuItem("Tools/Subway Runner/Apply Tunisian Metros")]
        public static void ApplyAll()
        {
            Debug.Log("[TunisianMetroUpdater] Importing Tunisian metro textures and building Transtu prefabs...");
            AssetDatabase.Refresh();
            ConfigureTextures();

            TunisMaterials tm = CreateMaterials();

            // Rebuild existing prefab paths in-place to preserve GUIDs wired into GameScene & MainMenu!
            SaveInPlace(BuildModernCitadis("Train_Blue", tm), PrefabsDir + "/Train_Blue.prefab");
            SaveInPlace(BuildClassicTranstu("Train_Green", tm, false, false), PrefabsDir + "/Train_Green.prefab");
            SaveInPlace(BuildClassicTranstu("Train_Red", tm, false, true), PrefabsDir + "/Train_Red.prefab");
            SaveInPlace(BuildClassicTranstu("Train_Ramp", tm, true, false), PrefabsDir + "/Train_Ramp.prefab");

            UpdateMainMenuShowcase();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TunisianMetroUpdater] DONE! Tunisian Transtu metros with lines 1-6 applied cleanly.");
        }

        private static void ConfigureTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TunisTexDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.anisoLevel = 8;
                imp.maxTextureSize = 512;
                imp.SaveAndReimport();
            }
        }

        private static TunisMaterials CreateMaterials()
        {
            TunisMaterials tm = new TunisMaterials();
            tm.classicGreen  = MakeOrUpdateLit("Mat_TunisClassicGreen", Color.white, 0.22f, 0.58f, TunisTexDir + "/TunisClassicGreen.png");
            tm.classicFront  = MakeOrUpdateLit("Mat_TunisClassicFront", Color.white, 0.22f, 0.58f, TunisTexDir + "/TunisClassicFront.png");
            tm.modernWhite   = MakeOrUpdateLit("Mat_TunisModernWhite", Color.white, 0.18f, 0.68f, TunisTexDir + "/TunisModernWhite.png");
            tm.greenSolid    = MakeOrUpdateLit("Mat_TunisGreenSolid", SubwayPalette.TrainGreen, 0.22f, 0.58f);
            tm.greenDark     = MakeOrUpdateLit("Mat_TunisGreenDark", SubwayPalette.TrainGreenDark, 0.25f, 0.52f);
            tm.whiteSolid    = MakeOrUpdateLit("Mat_TunisWhiteSolid", SubwayPalette.TrainWhite, 0.16f, 0.66f);
            tm.navy          = MakeOrUpdateLit("Mat_TunisNavy", SubwayPalette.TrainBlue, 0.2f, 0.55f);
            tm.glossBlack    = MakeOrUpdateLit("Mat_TunisGlossBlack", new Color(0.06f, 0.08f, 0.10f), 0.35f, 0.88f);
            tm.turnAmber     = MakeOrUpdateEmissive("Mat_TunisTurnAmber", SubwayPalette.TrainRed, 0.1f, 0.7f, SubwayPalette.TrainRed * 1.4f);

            tm.metalTrim     = LoadExistingMat("Mat_TrainTrim", SubwayPalette.TrainMetalTrim);
            tm.window        = LoadExistingMat("Mat_TrainWindow", SubwayPalette.TrainWindow);
            tm.underbody     = LoadExistingMat("Mat_TrainUnderbody", SubwayPalette.TrainUnderbody);
            tm.headlight     = LoadExistingMat("Mat_Headlight", SubwayPalette.HeadlightGlow);
            tm.taillight     = LoadExistingMat("Mat_Taillight", SubwayPalette.TaillightRed);
            tm.safetyYellow  = LoadExistingMat("Mat_SafetyYellow", SubwayPalette.SafetyYellow);
            tm.hazardStripes = LoadExistingMat("Mat_HazardStripes", SubwayPalette.SafetyYellow);
            tm.railSteel     = LoadExistingMat("Mat_RailSteel", SubwayPalette.RailSteel);
            tm.darkMetal     = LoadExistingMat("Mat_DarkMetal", SubwayPalette.HazardDark);

            tm.ledMats    = new Material[LineKeys.Length];
            tm.plaqueMats = new Material[LineKeys.Length];
            tm.sideMats   = new Material[LineKeys.Length];

            for (int i = 0; i < LineKeys.Length; i++)
            {
                string key = LineKeys[i];
                tm.ledMats[i]    = MakeOrUpdateEmissiveTex("Mat_LED_" + key, TunisTexDir + "/LED_" + key + ".png", new Color(1.0f, 0.78f, 0.32f) * 1.45f);
                tm.plaqueMats[i] = MakeOrUpdateEmissiveTex("Mat_Num_" + key, TunisTexDir + "/Num_" + key + ".png", new Color(0.35f, 0.38f, 0.36f));
                tm.sideMats[i]   = MakeOrUpdateEmissiveTex("Mat_Side_" + key, TunisTexDir + "/Side_" + key + ".png", new Color(1.0f, 0.78f, 0.32f) * 1.15f);
            }

            return tm;
        }

        private static Material LoadExistingMat(string name, Color fallback)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            return MakeOrUpdateLit(name, fallback, 0.3f, 0.5f);
        }

        private static Material MakeOrUpdateLit(string name, Color baseColor, float metallic, float smoothness, string texPath = null)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", baseColor);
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

        private static Material MakeOrUpdateEmissive(string name, Color baseColor, float metallic, float smoothness, Color emission)
        {
            Material mat = MakeOrUpdateLit(name, baseColor, metallic, smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeOrUpdateEmissiveTex(string name, string texPath, Color emissionTint)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.25f);
            if (tex != null)
            {
                mat.SetTexture("_BaseMap", tex);
                mat.SetTexture("_EmissionMap", tex);
            }
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionTint);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject SaveInPlace(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null, bool keepCol = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCol) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject SignQuad(string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 rot, Material mat)
        {
            GameObject q = Part(name, PrimitiveType.Quad, parent, pos, scale, mat, rot, false);
            return q;
        }

        private static void AddUndercarriage(Transform root, TunisMaterials tm, float length)
        {
            Part("Chassis", PrimitiveType.Cube, root, new Vector3(0f, 0.36f, 0f), new Vector3(1.88f, 0.38f, length - 0.6f), tm.underbody);
            float[] wheelZ = { -4.1f, -2.9f, 2.9f, 4.1f };
            foreach (float wz in wheelZ)
            {
                Part("WheelL", PrimitiveType.Cylinder, root, new Vector3(-0.78f, 0.28f, wz), new Vector3(0.54f, 0.12f, 0.54f), tm.railSteel, new Vector3(0f, 0f, 90f));
                Part("WheelR", PrimitiveType.Cylinder, root, new Vector3(0.78f, 0.28f, wz), new Vector3(0.54f, 0.12f, 0.54f), tm.railSteel, new Vector3(0f, 0f, 90f));
            }
            // Front coupler
            Part("Coupler", PrimitiveType.Cube, root, new Vector3(0f, 0.44f, -length * 0.5f - 0.18f), new Vector3(0.46f, 0.22f, 0.42f), tm.darkMetal);
        }

        private static void AddPantograph(Transform root, TunisMaterials tm, float roofY)
        {
            Part("PantoBase", PrimitiveType.Cube, root, new Vector3(0f, roofY + 0.20f, -0.3f), new Vector3(0.8f, 0.12f, 0.9f), tm.darkMetal);
            Part("PantoArm1", PrimitiveType.Cube, root, new Vector3(0f, roofY + 0.55f, 0.25f), new Vector3(0.08f, 0.08f, 1.35f), tm.darkMetal, new Vector3(-28f, 0f, 0f));
            Part("PantoArm2", PrimitiveType.Cube, root, new Vector3(0f, roofY + 0.95f, -0.15f), new Vector3(0.08f, 0.08f, 1.1f), tm.darkMetal, new Vector3(26f, 0f, 0f));
            Part("PantoBar", PrimitiveType.Cube, root, new Vector3(0f, roofY + 1.18f, -0.55f), new Vector3(1.45f, 0.06f, 0.12f), tm.railSteel);
        }

        /// <summary>
        /// Classic boxy emerald-green Tunisian Transtu Metro (right train in reference photo).
        /// </summary>
        private static GameObject BuildClassicTranstu(string name, TunisMaterials tm, bool includeRamp, bool darkRoofVariant)
        {
            GameObject root = new GameObject(name);
            root.AddComponent<SubwayObstacle>().kind = ObstacleKind.Train;

            const float length = 11.2f;
            const float width = 2.26f;
            const float bodyBottom = 0.54f;
            const float bodyHeight = 2.68f;
            const float roofY = bodyBottom + bodyHeight; // 3.22f

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, roofY * 0.5f, 0f);
            col.size = new Vector3(width, roofY, length);

            AddUndercarriage(root.transform, tm, length);

            // Boxy emerald green body + crisp white/navy stripes
            Part("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, bodyBottom + bodyHeight * 0.5f, 0f), new Vector3(width, bodyHeight, length), tm.classicGreen);
            // Textured front cab plate with white/navy horizontal stripe & subtle Transtu emblem
            SignQuad("FrontPlate", root.transform, new Vector3(0f, bodyBottom + bodyHeight * 0.5f, -length * 0.5f - 0.015f), new Vector3(width, bodyHeight, 1f), Vector3.zero, tm.classicFront);
            SignQuad("RearPlate", root.transform, new Vector3(0f, bodyBottom + bodyHeight * 0.5f, length * 0.5f + 0.015f), new Vector3(width, bodyHeight, 1f), new Vector3(0f, 180f, 0f), tm.classicFront);

            // Roof & HVAC units + pantograph
            Part("Roof", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.07f, 0f), new Vector3(width - 0.12f, 0.16f, length - 0.06f), darkRoofVariant ? tm.greenDark : tm.greenSolid);
            Part("AC_Front", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.25f, -2.8f), new Vector3(1.52f, 0.26f, 2.2f), tm.darkMetal);
            Part("AC_Rear", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.25f, 2.8f), new Vector3(1.52f, 0.26f, 2.2f), tm.darkMetal);
            AddPantograph(root.transform, tm, roofY);

            // Side recessed passenger windows + vertical dark door frames
            float[] winZ = { -3.8f, -2.1f, -0.4f, 1.3f, 3.0f, 4.4f };
            foreach (float wz in winZ)
            {
                bool isDoor = (Mathf.Abs(wz - (-2.1f)) < 0.1f || Mathf.Abs(wz - 3.0f) < 0.1f);
                float wh = isDoor ? 1.85f : 0.96f;
                float wy = isDoor ? 1.72f : 2.18f;
                Part("WinL", PrimitiveType.Cube, root.transform, new Vector3(-width * 0.5f - 0.01f, wy, wz), new Vector3(0.05f, wh, 1.15f), tm.window);
                Part("WinR", PrimitiveType.Cube, root.transform, new Vector3(width * 0.5f + 0.01f, wy, wz), new Vector3(0.05f, wh, 1.15f), tm.window);
            }

            // Front facing player (-Z)
            float fz = -length * 0.5f - 0.03f;
            // Big rectangular cab windshield with black rubber surround
            Part("WindshieldFrame", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.08f, fz + 0.01f), new Vector3(2.04f, 1.18f, 0.05f), tm.glossBlack);
            Part("WindshieldGlass", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.08f, fz - 0.005f), new Vector3(1.90f, 1.04f, 0.04f), tm.window);
            // Wiper bar
            Part("Wiper", PrimitiveType.Cube, root.transform, new Vector3(-0.18f, 1.78f, fz - 0.03f), new Vector3(0.05f, 0.52f, 0.03f), tm.darkMetal, new Vector3(0f, 0f, -18f));

            // Iconic square white line-number plaque in top-left of windshield (just like "3" in photo!)
            Renderer plaqueFront = SignQuad("FrontNumPlaque", root.transform, new Vector3(-0.66f, 2.32f, fz - 0.04f), new Vector3(0.42f, 0.42f, 1f), Vector3.zero, tm.plaqueMats[2]).GetComponent<Renderer>();

            // Glowing orange/amber LED destination board above windshield (line number + Arabic & French name!)
            Part("LedHousing", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.94f, fz - 0.01f), new Vector3(1.88f, 0.54f, 0.10f), tm.glossBlack);
            Renderer ledFront = SignQuad("FrontLED", root.transform, new Vector3(0f, 2.94f, fz - 0.068f), new Vector3(1.78f, 0.48f, 1f), Vector3.zero, tm.ledMats[2]).GetComponent<Renderer>();

            // Twin rectangular headlights + amber corner turn signals (classic Transtu look!)
            Part("HeadlightBoxL", PrimitiveType.Cube, root.transform, new Vector3(-0.76f, 0.90f, fz - 0.02f), new Vector3(0.48f, 0.24f, 0.08f), tm.metalTrim);
            Part("HeadlightL", PrimitiveType.Cube, root.transform, new Vector3(-0.70f, 0.90f, fz - 0.06f), new Vector3(0.24f, 0.17f, 0.04f), tm.headlight);
            Part("TurnL", PrimitiveType.Cube, root.transform, new Vector3(-0.91f, 0.90f, fz - 0.06f), new Vector3(0.11f, 0.17f, 0.04f), tm.turnAmber);

            Part("HeadlightBoxR", PrimitiveType.Cube, root.transform, new Vector3(0.76f, 0.90f, fz - 0.02f), new Vector3(0.48f, 0.24f, 0.08f), tm.metalTrim);
            Part("HeadlightR", PrimitiveType.Cube, root.transform, new Vector3(0.70f, 0.90f, fz - 0.06f), new Vector3(0.24f, 0.17f, 0.04f), tm.headlight);
            Part("TurnR", PrimitiveType.Cube, root.transform, new Vector3(0.91f, 0.90f, fz - 0.06f), new Vector3(0.11f, 0.17f, 0.04f), tm.turnAmber);

            Part("BumperFront", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.56f, fz - 0.06f), new Vector3(2.24f, 0.24f, 0.18f), tm.underbody);

            // Rear (+Z)
            float rz = length * 0.5f + 0.03f;
            Part("RearWindshield", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.08f, rz), new Vector3(1.90f, 1.04f, 0.05f), tm.window);
            Renderer ledRear = SignQuad("RearLED", root.transform, new Vector3(0f, 2.94f, rz + 0.04f), new Vector3(1.78f, 0.48f, 1f), new Vector3(0f, 180f, 0f), tm.ledMats[2]).GetComponent<Renderer>();
            Part("TaillightL", PrimitiveType.Cube, root.transform, new Vector3(-0.78f, 0.92f, rz + 0.02f), new Vector3(0.32f, 0.18f, 0.06f), tm.taillight);
            Part("TaillightR", PrimitiveType.Cube, root.transform, new Vector3(0.78f, 0.92f, rz + 0.02f), new Vector3(0.32f, 0.18f, 0.06f), tm.taillight);

            // Side destination banners on both flanks so players see them as they pass!
            Renderer sideL = SignQuad("SideBannerL", root.transform, new Vector3(-width * 0.5f - 0.04f, 2.88f, -2.5f), new Vector3(2.45f, 0.42f, 1f), new Vector3(0f, 90f, 0f), tm.sideMats[2]).GetComponent<Renderer>();
            Renderer sideR = SignQuad("SideBannerR", root.transform, new Vector3(width * 0.5f + 0.04f, 2.88f, -2.5f), new Vector3(2.45f, 0.42f, 1f), new Vector3(0f, -90f, 0f), tm.sideMats[2]).GetComponent<Renderer>();

            // Wire TunisianMetroSign component
            TunisianMetroSign sign = root.AddComponent<TunisianMetroSign>();
            sign.frontLedRenderers = new[] { ledFront, ledRear };
            sign.numberPlaqueRenderers = new[] { plaqueFront };
            sign.sideBannerRenderers = new[] { sideL, sideR };
            sign.ledMaterials = tm.ledMats;
            sign.plaqueMaterials = tm.plaqueMats;
            sign.sideMaterials = tm.sideMats;
            sign.fixedLineIndex = -1;

            if (includeRamp)
            {
                GameObject rampHolder = new GameObject("ClimbRamp");
                rampHolder.transform.SetParent(root.transform, false);
                rampHolder.transform.localPosition = new Vector3(0f, 1.56f, -length * 0.5f - 2.35f);
                rampHolder.transform.localEulerAngles = new Vector3(-31f, 0f, 0f);
                rampHolder.AddComponent<SubwayObstacle>().kind = ObstacleKind.Ramp;

                GameObject deck = Part("RampDeck", PrimitiveType.Cube, rampHolder.transform, Vector3.zero, new Vector3(2.1f, 0.22f, 6.2f), tm.hazardStripes, null, true);
                deck.AddComponent<SubwayObstacle>().kind = ObstacleKind.Ramp;
                Part("RampRailL", PrimitiveType.Cube, rampHolder.transform, new Vector3(-1.02f, 0.28f, 0f), new Vector3(0.10f, 0.36f, 6.2f), tm.safetyYellow);
                Part("RampRailR", PrimitiveType.Cube, rampHolder.transform, new Vector3(1.02f, 0.28f, 0f), new Vector3(0.10f, 0.36f, 6.2f), tm.safetyYellow);
            }

            return root;
        }

        /// <summary>
        /// Modern sleek white & green Tunisian Citadis Tram (left train in reference photo).
        /// Features the iconic black tear-drop front mask framed by emerald green cheeks
        /// and a bright amber LED destination board inside the upper windshield!
        /// </summary>
        private static GameObject BuildModernCitadis(string name, TunisMaterials tm)
        {
            GameObject root = new GameObject(name);
            root.AddComponent<SubwayObstacle>().kind = ObstacleKind.Train;

            const float length = 11.2f;
            const float width = 2.26f;
            const float bodyBottom = 0.44f;
            const float bodyHeight = 2.78f;
            const float roofY = bodyBottom + bodyHeight; // 3.22f

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, roofY * 0.5f, 0f);
            col.size = new Vector3(width, roofY, length);

            AddUndercarriage(root.transform, tm, length);

            // Clean white aerodynamic carriage body with green roofline & navy pinstripe
            Part("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, bodyBottom + bodyHeight * 0.5f, 0f), new Vector3(width, bodyHeight, length), tm.modernWhite);
            // Smooth rounded green roof crown
            Part("Roof", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.09f, 0f), new Vector3(width - 0.14f, 0.18f, length - 0.1f), tm.whiteSolid);
            Part("RoofTrimL", PrimitiveType.Cube, root.transform, new Vector3(-width * 0.5f + 0.1f, roofY + 0.08f, 0f), new Vector3(0.22f, 0.22f, length - 0.1f), tm.greenSolid);
            Part("RoofTrimR", PrimitiveType.Cube, root.transform, new Vector3(width * 0.5f - 0.1f, roofY + 0.08f, 0f), new Vector3(0.22f, 0.22f, length - 0.1f), tm.greenSolid);
            Part("AC_Center", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.24f, 0f), new Vector3(1.55f, 0.22f, 4.4f), tm.whiteSolid);
            AddPantograph(root.transform, tm, roofY);

            // Sleek large panoramic side windows
            float[] winZ = { -3.5f, -1.75f, 0f, 1.75f, 3.5f };
            foreach (float wz in winZ)
            {
                Part("WinL", PrimitiveType.Cube, root.transform, new Vector3(-width * 0.5f - 0.01f, 2.02f, wz), new Vector3(0.05f, 1.28f, 1.38f), tm.window);
                Part("WinR", PrimitiveType.Cube, root.transform, new Vector3(width * 0.5f + 0.01f, 2.02f, wz), new Vector3(0.05f, 1.28f, 1.38f), tm.window);
            }

            // Iconic Citadis front nose (-Z): curved green side cheeks framing tall glossy black mask!
            float fz = -length * 0.5f;
            Part("FrontMaskWhiteBacking", PrimitiveType.Cube, root.transform, new Vector3(0f, bodyBottom + bodyHeight * 0.5f, fz - 0.02f), new Vector3(width - 0.04f, bodyHeight - 0.04f, 0.12f), tm.whiteSolid);
            // Green cheek arches wrapping around the black mask (matching left tram in photo!)
            Part("CheekL", PrimitiveType.Cube, root.transform, new Vector3(-0.92f, 1.90f, fz - 0.09f), new Vector3(0.40f, 2.52f, 0.16f), tm.greenSolid, new Vector3(0f, 0f, -6f));
            Part("CheekR", PrimitiveType.Cube, root.transform, new Vector3(0.92f, 1.90f, fz - 0.09f), new Vector3(0.40f, 2.52f, 0.16f), tm.greenSolid, new Vector3(0f, 0f, 6f));
            Part("BrowGreen", PrimitiveType.Cube, root.transform, new Vector3(0f, 3.08f, fz - 0.08f), new Vector3(2.12f, 0.28f, 0.18f), tm.greenSolid);
            Part("ChinGreen", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.68f, fz - 0.12f), new Vector3(1.68f, 0.28f, 0.16f), tm.greenSolid);

            // Tall glossy black aerodynamic windshield mask
            Part("CitadisMask", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.92f, fz - 0.14f), new Vector3(1.64f, 2.28f, 0.12f), tm.glossBlack);
            Part("CitadisGlass", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.88f, fz - 0.21f), new Vector3(1.48f, 1.56f, 0.04f), tm.window);

            // Glowing orange/amber LED destination display inside upper forehead of black mask!
            Renderer ledFront = SignQuad("FrontLED", root.transform, new Vector3(0f, 2.74f, fz - 0.245f), new Vector3(1.52f, 0.44f, 1f), Vector3.zero, tm.ledMats[4]).GetComponent<Renderer>();

            // Lower white aerodynamic bumper skirt
            Part("LowerSkirt", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.50f, fz - 0.08f), new Vector3(2.16f, 0.24f, 0.22f), tm.whiteSolid);

            // Twin round Citadis headlight pods tucked inside the bottom mask
            Part("HeadlightL1", PrimitiveType.Sphere, root.transform, new Vector3(-0.56f, 0.90f, fz - 0.22f), new Vector3(0.20f, 0.20f, 0.10f), tm.headlight);
            Part("HeadlightL2", PrimitiveType.Sphere, root.transform, new Vector3(-0.34f, 0.80f, fz - 0.22f), new Vector3(0.14f, 0.14f, 0.10f), tm.headlight);
            Part("HeadlightR1", PrimitiveType.Sphere, root.transform, new Vector3(0.56f, 0.90f, fz - 0.22f), new Vector3(0.20f, 0.20f, 0.10f), tm.headlight);
            Part("HeadlightR2", PrimitiveType.Sphere, root.transform, new Vector3(0.34f, 0.80f, fz - 0.22f), new Vector3(0.14f, 0.14f, 0.10f), tm.headlight);

            // Rear (+Z) symmetric Citadis tail
            float rz = length * 0.5f;
            Part("RearMask", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.92f, rz + 0.08f), new Vector3(1.66f, 2.28f, 0.10f), tm.glossBlack);
            Renderer ledRear = SignQuad("RearLED", root.transform, new Vector3(0f, 2.74f, rz + 0.15f), new Vector3(1.52f, 0.44f, 1f), new Vector3(0f, 180f, 0f), tm.ledMats[4]).GetComponent<Renderer>();
            Part("TaillightL", PrimitiveType.Sphere, root.transform, new Vector3(-0.56f, 0.90f, rz + 0.15f), new Vector3(0.22f, 0.18f, 0.08f), tm.taillight);
            Part("TaillightR", PrimitiveType.Sphere, root.transform, new Vector3(0.56f, 0.90f, rz + 0.15f), new Vector3(0.22f, 0.18f, 0.08f), tm.taillight);

            // Side destination banners
            Renderer sideL = SignQuad("SideBannerL", root.transform, new Vector3(-width * 0.5f - 0.04f, 2.90f, -2.5f), new Vector3(2.45f, 0.42f, 1f), new Vector3(0f, 90f, 0f), tm.sideMats[4]).GetComponent<Renderer>();
            Renderer sideR = SignQuad("SideBannerR", root.transform, new Vector3(width * 0.5f + 0.04f, 2.90f, -2.5f), new Vector3(2.45f, 0.42f, 1f), new Vector3(0f, -90f, 0f), tm.sideMats[4]).GetComponent<Renderer>();

            // Wire TunisianMetroSign
            TunisianMetroSign sign = root.AddComponent<TunisianMetroSign>();
            sign.frontLedRenderers = new[] { ledFront, ledRear };
            sign.numberPlaqueRenderers = new Renderer[0];
            sign.sideBannerRenderers = new[] { sideL, sideR };
            sign.ledMaterials = tm.ledMats;
            sign.plaqueMaterials = tm.plaqueMats;
            sign.sideMaterials = tm.sideMats;
            sign.fixedLineIndex = -1;

            return root;
        }

        private static void UpdateMainMenuShowcase()
        {
            string scenePath = "Assets/Scenes/MainMenu.unity";
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            TunisianMetroSign[] signs = Object.FindObjectsByType<TunisianMetroSign>();
            foreach (TunisianMetroSign s in signs)
            {
                if (s.name.Contains("Train_Blue"))
                {
                    s.fixedLineIndex = 4; // Line 5 — TUNIS MARINE (left tram in photo!)
                    s.ApplyLine(4);
                }
                else if (s.name.Contains("Train_Green"))
                {
                    s.fixedLineIndex = 2; // Line 3 — IBN KHALDOUN (right tram in photo!)
                    s.ApplyLine(2);
                }
                else if (s.name.Contains("Train_Red"))
                {
                    s.fixedLineIndex = 1; // Line 2 — ARIANA
                    s.ApplyLine(1);
                }
                EditorUtility.SetDirty(s);
            }

            // Place Line 5 (modern white/green) & Line 3 (classic green) prominently side-by-side in front of the menu camera!
            GameObject backdrop = GameObject.Find("MenuBackdrop");
            if (backdrop != null)
            {
                Transform tBlue = backdrop.transform.Find("Train_Blue");
                Transform tGreen = backdrop.transform.Find("Train_Green");
                Transform tRed = backdrop.transform.Find("Train_Red");
                if (tBlue != null)  tBlue.position  = new Vector3(-2.6f, 0f, 20f);
                if (tGreen != null) tGreen.position = new Vector3(2.6f, 0f, 22f);
                if (tRed != null)   tRed.position   = new Vector3(-2.6f, 0f, 48f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

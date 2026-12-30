using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SubwayRunner.EditorTools
{
    /// <summary>
    /// Converts the closed underground tunnel into an authentic sunny, open-air
    /// Tunisian Métro Léger (Transtu) railway corridor:
    /// - No roof or ceiling (player can run & jump freely on top of metros!)
    /// - Open sides with low curbs, metal railings, Mediterranean sidewalk & boulevard
    /// - Lush green trees & white-washed Tunisian buildings with Sidi Bou Said blue shutters
    /// - Overhead tramway catenary poles & wires (visual only, no colliders)
    /// - Bright blue Mediterranean skybox, warm sunlight, soft horizon haze
    /// </summary>
    public static class OpenAirTunisUpdater
    {
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir   = "Assets/Prefabs";
        private const string SettingsDir  = "Assets/Settings";

        private const float LaneDistance = 2.6f;
        private const float ChunkLength  = 30f;

        private struct OpenMats
        {
            public Material ballast;
            public Material railSteel;
            public Material railSleeper;
            public Material curbConcrete;
            public Material safetyYellow;
            public Material sidewalk;
            public Material roadAsphalt;
            public Material grassStrip;
            public Material wallWhite;
            public Material wallCream;
            public Material wallSand;
            public Material tunisBlue;
            public Material windowDark;
            public Material awningGreen;
            public Material awningWhite;
            public Material trunkBrown;
            public Material foliageDark;
            public Material foliageLight;
            public Material poleSteel;
            public Material wireDark;
            public Material lampGlow;
            public Material skybox;
        }

        [MenuItem("Tools/Subway Runner/Apply Open-Air Tunisian Railway")]
        public static void ApplyAll()
        {
            Debug.Log("[OpenAirTunisUpdater] Building open-air sunny Tunisian railway environment...");
            OpenMats m = CreateMaterials();

            // Rebuild TunnelChunk.prefab in place (preserves GUID wired into TunnelManager & MainMenu!)
            GameObject chunkGO = BuildOpenAirChunk(m);
            PrefabUtility.SaveAsPrefabAsset(chunkGO, PrefabsDir + "/TunnelChunk.prefab");
            Object.DestroyImmediate(chunkGO);

            // Apply bright Mediterranean skybox & sunny daylight lighting to BOTH scenes!
            ApplyDaylightToScene("Assets/Scenes/MainMenu.unity", m.skybox, true);
            ApplyDaylightToScene("Assets/Scenes/GameScene.unity", m.skybox, false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OpenAirTunisUpdater] DONE! Open-air Tunisian railway applied to TunnelChunk, MainMenu & GameScene.");
        }

        private static OpenMats CreateMaterials()
        {
            OpenMats m = new OpenMats();
            m.ballast      = LoadOrMake("Mat_Ballast", SubwayPalette.BallastFloor, 0f, 0.14f);
            m.railSteel    = LoadOrMake("Mat_RailSteel", SubwayPalette.RailSteel, 0.88f, 0.72f);
            m.railSleeper  = LoadOrMake("Mat_RailSleeper", SubwayPalette.RailSleeper, 0f, 0.18f);
            m.safetyYellow = LoadOrMake("Mat_SafetyYellow", SubwayPalette.SafetyYellow, 0.08f, 0.42f);

            m.curbConcrete = MakeLit("Mat_TunisCurb", Hex("#CFCBC2"), 0f, 0.25f);
            m.sidewalk     = MakeLit("Mat_TunisSidewalk", Hex("#DFDAD0"), 0f, 0.22f);
            m.roadAsphalt  = MakeLit("Mat_TunisRoad", Hex("#4C5158"), 0f, 0.18f);
            m.grassStrip   = MakeLit("Mat_TunisGrass", Hex("#4B7F3F"), 0f, 0.15f);

            // Iconic Tunisian sunlit stucco walls & Sidi Bou Said blue accents
            m.wallWhite    = MakeLit("Mat_TunisWallWhite", Hex("#F2EFE8"), 0f, 0.18f);
            m.wallCream    = MakeLit("Mat_TunisWallCream", Hex("#EFE4CE"), 0f, 0.18f);
            m.wallSand     = MakeLit("Mat_TunisWallSand", Hex("#E3CEAE"), 0f, 0.18f);
            m.tunisBlue    = MakeLit("Mat_TunisSidiBlue", Hex("#1E75C4"), 0.05f, 0.35f);
            m.windowDark   = MakeLit("Mat_TunisWinDark", Hex("#1D3347"), 0.25f, 0.75f);
            m.awningGreen  = LoadOrMake("Mat_TunisGreenSolid", SubwayPalette.TrainGreen, 0.1f, 0.4f);
            m.awningWhite  = MakeLit("Mat_TunisAwningWhite", Hex("#F6F7F4"), 0f, 0.25f);

            // Lush Mediterranean trees (like the green wall of trees behind the metros in the photo!)
            m.trunkBrown   = MakeLit("Mat_TreeTrunk", Hex("#5E4330"), 0f, 0.14f);
            m.foliageDark  = MakeLit("Mat_FoliageDark", Hex("#2F6D2E"), 0f, 0.16f);
            m.foliageLight = MakeLit("Mat_FoliageLight", Hex("#488E3C"), 0f, 0.18f);

            // Galvanized steel catenary tram poles & thin contact wires
            m.poleSteel    = MakeLit("Mat_CatenaryPole", Hex("#8E98A1"), 0.65f, 0.52f);
            m.wireDark     = MakeLit("Mat_CatenaryWire", Hex("#23282E"), 0.55f, 0.35f);
            m.lampGlow     = MakeEmissive("Mat_StreetLampGlow", Hex("#FFF4D4"), Hex("#FFE5A8") * 1.4f);

            // Built-in URP-compatible Procedural Skybox for a sunny Tunisian sky
            string skyPath = SettingsDir + "/TunisSky.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                Shader skyShader = Shader.Find("Skybox/Procedural");
                sky = new Material(skyShader);
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunDisk", 2f); // High Quality sun disk
            sky.SetFloat("_SunSize", 0.032f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 0.92f);
            sky.SetColor("_SkyTint", Hex("#5BA7EA"));
            sky.SetColor("_GroundColor", Hex("#C8BA9E"));
            sky.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(sky);
            m.skybox = sky;

            return m;
        }

        private static Material LoadOrMake(string name, Color fallback, float metallic, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/" + name + ".mat");
            if (mat != null) return mat;
            return MakeLit(name, fallback, metallic, smoothness);
        }

        private static Material MakeLit(string name, Color color, float metallic, float smoothness)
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
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeEmissive(string name, Color baseColor, Color emission)
        {
            Material mat = MakeLit(name, baseColor, 0f, 0.5f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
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

        private static GameObject BuildOpenAirChunk(OpenMats m)
        {
            GameObject root = new GameObject("TunnelChunk");
            TunnelChunk tc = root.AddComponent<TunnelChunk>();
            tc.chunkLength = ChunkLength;

            GameObject dyn = new GameObject("DynamicContent");
            dyn.transform.SetParent(root.transform, false);
            tc.dynamicContainer = dyn.transform;

            float halfL = ChunkLength * 0.5f;

            // --- 1. Railway Track Bed (Ballast) & 3 Steel Tracks with Wooden Sleepers ---
            Part("Floor_Ballast", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.25f, halfL), new Vector3(9.4f, 0.5f, ChunkLength), m.ballast, null, true);

            for (int lane = 0; lane < 3; lane++)
            {
                float lx = (lane - 1) * LaneDistance;
                Part($"Rail_{lane}_L", PrimitiveType.Cube, root.transform, new Vector3(lx - 0.68f, 0.06f, halfL), new Vector3(0.11f, 0.12f, ChunkLength), m.railSteel);
                Part($"Rail_{lane}_R", PrimitiveType.Cube, root.transform, new Vector3(lx + 0.68f, 0.06f, halfL), new Vector3(0.11f, 0.12f, ChunkLength), m.railSteel);

                for (float z = 0.7f; z < ChunkLength; z += 1.2f)
                {
                    Part("Sleeper", PrimitiveType.Cube, root.transform, new Vector3(lx, 0.02f, z), new Vector3(1.82f, 0.05f, 0.24f), m.railSleeper);
                }
            }

            // --- 2. Low Open-Air Curbs & Side Railings (NO tall walls, completely open!) ---
            Part("Curb_Left", PrimitiveType.Cube, root.transform, new Vector3(-4.95f, 0.18f, halfL), new Vector3(0.52f, 0.36f, ChunkLength), m.curbConcrete);
            Part("Curb_Right", PrimitiveType.Cube, root.transform, new Vector3(4.95f, 0.18f, halfL), new Vector3(0.52f, 0.36f, ChunkLength), m.curbConcrete);
            Part("SafetyLine_Left", PrimitiveType.Cube, root.transform, new Vector3(-4.72f, 0.37f, halfL), new Vector3(0.12f, 0.03f, ChunkLength), m.safetyYellow);
            Part("SafetyLine_Right", PrimitiveType.Cube, root.transform, new Vector3(4.72f, 0.37f, halfL), new Vector3(0.12f, 0.03f, ChunkLength), m.safetyYellow);

            // Low metal guard rails along both track edges
            Part("RailBarTop_L", PrimitiveType.Cube, root.transform, new Vector3(-5.05f, 0.88f, halfL), new Vector3(0.06f, 0.06f, ChunkLength), m.poleSteel);
            Part("RailBarMid_L", PrimitiveType.Cube, root.transform, new Vector3(-5.05f, 0.62f, halfL), new Vector3(0.04f, 0.04f, ChunkLength), m.poleSteel);
            Part("RailBarTop_R", PrimitiveType.Cube, root.transform, new Vector3(5.05f, 0.88f, halfL), new Vector3(0.06f, 0.06f, ChunkLength), m.poleSteel);
            Part("RailBarMid_R", PrimitiveType.Cube, root.transform, new Vector3(5.05f, 0.62f, halfL), new Vector3(0.04f, 0.04f, ChunkLength), m.poleSteel);
            for (float z = 1.5f; z < ChunkLength; z += 3.0f)
            {
                Part("RailPost_L", PrimitiveType.Cube, root.transform, new Vector3(-5.05f, 0.62f, z), new Vector3(0.06f, 0.56f, 0.06f), m.poleSteel);
                Part("RailPost_R", PrimitiveType.Cube, root.transform, new Vector3(5.05f, 0.62f, z), new Vector3(0.06f, 0.56f, 0.06f), m.poleSteel);
            }

            // --- 3. Wide Open Side Grounds: Grass verge, Sidewalk, Tunisian street boulevard ---
            Part("Grass_L", PrimitiveType.Cube, root.transform, new Vector3(-6.45f, -0.06f, halfL), new Vector3(2.45f, 0.22f, ChunkLength), m.grassStrip);
            Part("Grass_R", PrimitiveType.Cube, root.transform, new Vector3(6.45f, -0.06f, halfL), new Vector3(2.45f, 0.22f, ChunkLength), m.grassStrip);

            Part("Sidewalk_L", PrimitiveType.Cube, root.transform, new Vector3(-9.2f, -0.02f, halfL), new Vector3(3.1f, 0.24f, ChunkLength), m.sidewalk);
            Part("Sidewalk_R", PrimitiveType.Cube, root.transform, new Vector3(9.2f, -0.02f, halfL), new Vector3(3.1f, 0.24f, ChunkLength), m.sidewalk);

            Part("Road_L", PrimitiveType.Cube, root.transform, new Vector3(-16.5f, -0.14f, halfL), new Vector3(11.6f, 0.22f, ChunkLength), m.roadAsphalt);
            Part("Road_R", PrimitiveType.Cube, root.transform, new Vector3(16.5f, -0.14f, halfL), new Vector3(11.6f, 0.22f, ChunkLength), m.roadAsphalt);

            Part("FarGround_L", PrimitiveType.Cube, root.transform, new Vector3(-34f, -0.18f, halfL), new Vector3(24f, 0.2f, ChunkLength), m.sidewalk);
            Part("FarGround_R", PrimitiveType.Cube, root.transform, new Vector3(34f, -0.18f, halfL), new Vector3(24f, 0.2f, ChunkLength), m.sidewalk);

            // --- 4. Overhead Tramway Catenary Poles & High Wires (NO colliders, plenty of headroom!) ---
            for (float z = 7.5f; z < ChunkLength; z += 15f)
            {
                // Slender steel poles outside the tracks
                Part("CatenaryPole_L", PrimitiveType.Cylinder, root.transform, new Vector3(-5.65f, 3.35f, z), new Vector3(0.20f, 3.4f, 0.20f), m.poleSteel);
                Part("CatenaryPole_R", PrimitiveType.Cylinder, root.transform, new Vector3(5.65f, 3.35f, z), new Vector3(0.20f, 3.4f, 0.20f), m.poleSteel);

                // High thin cross-span cable & top beam at y=6.45m (completely visual, no collision!)
                Part("CatenarySpan", PrimitiveType.Cube, root.transform, new Vector3(0f, 6.45f, z), new Vector3(11.4f, 0.06f, 0.06f), m.wireDark);
                Part("CatenaryBrace_L", PrimitiveType.Cube, root.transform, new Vector3(-4.5f, 6.18f, z), new Vector3(2.3f, 0.05f, 0.05f), m.poleSteel, new Vector3(0f, 0f, 14f));
                Part("CatenaryBrace_R", PrimitiveType.Cube, root.transform, new Vector3(4.5f, 6.18f, z), new Vector3(2.3f, 0.05f, 0.05f), m.poleSteel, new Vector3(0f, 0f, -14f));

                // Small Mediterranean streetlamp fixture facing walkway
                Part("LampHead_L", PrimitiveType.Cube, root.transform, new Vector3(-6.2f, 5.45f, z), new Vector3(0.62f, 0.14f, 0.26f), m.lampGlow);
                Part("LampHead_R", PrimitiveType.Cube, root.transform, new Vector3(6.2f, 5.45f, z), new Vector3(0.62f, 0.14f, 0.26f), m.lampGlow);
            }

            // Thin overhead contact wires running along each track (y=5.95m — authentic electric tramway!)
            for (int lane = 0; lane < 3; lane++)
            {
                float lx = (lane - 1) * LaneDistance;
                Part($"Wire_{lane}", PrimitiveType.Cube, root.transform, new Vector3(lx, 5.95f, halfL), new Vector3(0.03f, 0.03f, ChunkLength), m.wireDark);
            }

            // --- 5. Lush Green Mediterranean Trees (just like the reference photo!) ---
            float[] treeZ = { 4.0f, 12.0f, 20.0f, 27.0f };
            for (int i = 0; i < treeZ.Length; i++)
            {
                BuildTree(root.transform, new Vector3(-7.35f, 0f, treeZ[i]), i % 2 == 0, m);
                BuildTree(root.transform, new Vector3(7.35f, 0f, (treeZ[i] + 3.2f) % ChunkLength), i % 2 == 1, m);
            }

            // --- 6. Distant Sunlit Tunisian City Buildings (white/cream stucco + blue shutters!) ---
            BuildTunisianBuilding(root.transform, new Vector3(-16.5f, 0f, 6.5f),  new Vector3(6.8f, 10.5f, 10.5f), m.wallWhite, m, true);
            BuildTunisianBuilding(root.transform, new Vector3(-17.8f, 0f, 22.0f), new Vector3(7.4f, 13.0f, 11.2f), m.wallCream, m, false);

            BuildTunisianBuilding(root.transform, new Vector3(17.0f, 0f, 8.0f),   new Vector3(7.2f, 12.2f, 10.8f), m.wallSand, m, false);
            BuildTunisianBuilding(root.transform, new Vector3(16.6f, 0f, 23.2f),  new Vector3(6.6f, 9.6f, 10.4f),  m.wallWhite, m, true);

            return root;
        }

        private static void BuildTree(Transform parent, Vector3 pos, bool tallFicus, OpenMats m)
        {
            GameObject t = new GameObject("TunisTree");
            t.transform.SetParent(parent, false);
            t.transform.localPosition = pos;

            float trunkH = tallFicus ? 2.4f : 1.9f;
            Part("Trunk", PrimitiveType.Cylinder, t.transform, new Vector3(0f, trunkH * 0.5f, 0f), new Vector3(0.32f, trunkH * 0.5f, 0.32f), m.trunkBrown);

            // Layered natural leafy canopy (mirrors lush greenery behind the Transtu metros!)
            Material c1 = tallFicus ? m.foliageDark : m.foliageLight;
            Material c2 = tallFicus ? m.foliageLight : m.foliageDark;
            Part("CanopyMain", PrimitiveType.Sphere, t.transform, new Vector3(0f, trunkH + 1.15f, 0f), new Vector3(2.8f, 2.3f, 2.8f), c1);
            Part("CanopyTop", PrimitiveType.Sphere, t.transform, new Vector3(0.45f, trunkH + 1.95f, 0.25f), new Vector3(1.9f, 1.6f, 1.9f), c2);
            Part("CanopySide", PrimitiveType.Sphere, t.transform, new Vector3(-0.65f, trunkH + 0.85f, -0.45f), new Vector3(1.85f, 1.55f, 1.85f), c2);
        }

        private static void BuildTunisianBuilding(Transform parent, Vector3 pos, Vector3 size, Material wallMat, OpenMats m, bool blueAccent)
        {
            GameObject b = new GameObject("TunisBuilding");
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;

            // Main stucco block + parapet roof rim
            Part("Block", PrimitiveType.Cube, b.transform, new Vector3(0f, size.y * 0.5f, 0f), size, wallMat);
            Part("RoofTrim", PrimitiveType.Cube, b.transform, new Vector3(0f, size.y + 0.25f, 0f), new Vector3(size.x + 0.35f, 0.5f, size.z + 0.35f), blueAccent ? m.tunisBlue : m.wallCream);

            // Face toward the tracks (+X if building is on left, -X if building is on right)
            float faceDir = pos.x < 0f ? 1f : -1f;
            float fx = faceDir * (size.x * 0.5f + 0.04f);

            // Ground-floor awning (striped Transtu green/white café look!)
            Part("Awning", PrimitiveType.Cube, b.transform, new Vector3(fx + faceDir * 0.55f, 3.05f, 0f), new Vector3(1.25f, 0.22f, size.z * 0.82f), blueAccent ? m.tunisBlue : m.awningGreen, new Vector3(0f, 0f, faceDir * -14f));

            // Rows of shuttered Mediterranean windows facing the railway
            int floors = Mathf.FloorToInt((size.y - 3.6f) / 2.6f);
            for (int f = 0; f < floors; f++)
            {
                float wy = 4.6f + f * 2.6f;
                for (int w = -1; w <= 1; w++)
                {
                    float wz = w * (size.z * 0.28f);
                    Part("Win", PrimitiveType.Cube, b.transform, new Vector3(fx, wy, wz), new Vector3(0.08f, 1.35f, 1.05f), m.windowDark);
                    Part("ShutterL", PrimitiveType.Cube, b.transform, new Vector3(fx + faceDir * 0.03f, wy, wz - 0.72f), new Vector3(0.06f, 1.38f, 0.36f), m.tunisBlue);
                    Part("ShutterR", PrimitiveType.Cube, b.transform, new Vector3(fx + faceDir * 0.03f, wy, wz + 0.72f), new Vector3(0.06f, 1.38f, 0.36f), m.tunisBlue);
                    // Small balcony ledge
                    Part("Balcony", PrimitiveType.Cube, b.transform, new Vector3(fx + faceDir * 0.32f, wy - 0.78f, wz), new Vector3(0.65f, 0.14f, 1.8f), m.awningWhite);
                }
            }
        }

        private static void ApplyDaylightToScene(string scenePath, Material skybox, bool isMainMenu)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Bright sunny Tunisian skybox + gentle horizon haze
            RenderSettings.skybox = skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#CBE0EE");
            RenderSettings.fogDensity = 0.0046f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#8EC5F2");
            RenderSettings.ambientEquatorColor = Hex("#DCD6C8");
            RenderSettings.ambientGroundColor = Hex("#A99B84");

            // Warm Mediterranean sunlight
            Light[] lights = Object.FindObjectsByType<Light>();
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    l.color = Hex("#FFF3D8");
                    l.intensity = 1.48f;
                    l.shadows = LightShadows.Soft;
                    l.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
                    EditorUtility.SetDirty(l);
                }
            }

            // Switch camera to render Skybox instead of solid dark navy!
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = Hex("#6EB2EA");
                EditorUtility.SetDirty(cam);
            }

            // Slightly soften MainMenu backdrop tint so the sunny sky & Transtu metros shine!
            if (isMainMenu)
            {
                GameObject tint = GameObject.Find("BackdropTint");
                if (tint != null)
                {
                    UnityEngine.UI.Image img = tint.GetComponent<UnityEngine.UI.Image>();
                    if (img != null)
                    {
                        img.color = new Color(0.04f, 0.09f, 0.14f, 0.24f);
                        EditorUtility.SetDirty(img);
                    }
                }
            }

            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

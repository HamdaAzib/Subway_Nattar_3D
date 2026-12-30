using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SubwayRunner.EditorTools
{
    /// <summary>
    /// High-impact URP graphical realism upgrade for the open-air Tunisian Métro Léger game:
    /// 1) Fixes Subwoofer/SubwayPostProcess.asset (saves VolumeComponent sub-assets properly so
    ///    ACES Tonemapping, Bloom, WhiteBalance, ColorAdjustments, LiftGammaGain & Vignette actually run!)
    /// 2) Generates 512px procedural PBR Albedo + Tangent-Space Normal Maps for ballast, asphalt,
    ///    sidewalk paving, grass, Tunisian stucco, wood sleepers, bark, foliage, and metro panels.
    /// 3) Upgrades PC_RPAsset (4096 shadow map, 95m shadow distance, 4x MSAA, soft shadows) and
    ///    PC_Renderer SSAO for grounded contact shadows under metros, rails, and feet.
    /// 4) Adds realistic Tunisian boulevard micro-detail (rail tie plates, dashed road markings,
    ///    rooftop antennas/dishes/solar heaters, taller palm & ficus trees with textured foliage).
    /// 5) Places crisp Realtime-via-script / Baked sky-matching ReflectionProbes + golden Mediterranean sun.
    /// </summary>
    public static class RealismUpgrade
    {
        private const string PbrDir       = "Assets/Textures/PBR";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir   = "Assets/Prefabs";
        private const string SettingsDir  = "Assets/Settings";

        private const float LaneDistance = 2.6f;
        private const float ChunkLength  = 30f;

        [MenuItem("Tools/Subway Runner/Apply Realism Upgrade")]
        public static void ApplyAll()
        {
            Debug.Log("[RealismUpgrade] Starting full URP graphical realism pass...");
            EnsureFolder(PbrDir);

            GeneratePbrTextures();
            AssetDatabase.Refresh();
            ConfigurePbrImporters();

            UpgradeMaterials();
            UpgradePostProcessProfile();
            UpgradeUrpQuality();
            UpgradeEnvironmentMicroDetails();

            EnhanceSceneLightingAndProbes("Assets/Scenes/MainMenu.unity", true);
            EnhanceSceneLightingAndProbes("Assets/Scenes/GameScene.unity", false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RealismUpgrade] DONE! PBR normals, fixed ACES Volume, 4K shadows, SSAO, and micro-details applied.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        #region 1. Procedural PBR Albedo + Normal Map Generator

        private static void GeneratePbrTextures()
        {
            // Ballast gravel bed (stones + dirt + center oil darkening)
            BuildBallastPbr(512);
            // Asphalt boulevard with aggregate & subtle dashed lane markings
            BuildAsphaltPbr(512);
            // Concrete sidewalk flagstones
            BuildSidewalkPbr(512);
            // Mediterranean grass verge
            BuildGrassPbr(512);
            // Tunisian stucco plaster normal map (shared across white/cream/sand walls)
            BuildStuccoNormal(512);
            // Wooden railway sleepers
            BuildWoodSleeperPbr(256);
            // Tree bark
            BuildBarkPbr(256);
            // Lush mottled foliage
            BuildFoliagePbr(512);
            // Metal brushed panel normal (subtle realistic sheen on Transtu metros)
            BuildPanelNormal(256);
            // Realistic sunlit white concrete/stucco albedo variations
            BuildStuccoAlbedo("Stucco_White.png", Hex("#F0ECE4"), 512, 11);
            BuildStuccoAlbedo("Stucco_Cream.png", Hex("#EDE0C6"), 512, 23);
            BuildStuccoAlbedo("Stucco_Sand.png",  Hex("#E0C8A4"), 512, 37);
        }

        private static void BuildBallastPbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];

            // Tileable jittered cell grid -> crisp angular crushed granite railway ballast stones!
            const int cells = 26;
            Vector2[] pts = new Vector2[cells * cells];
            float[] shade = new float[cells * cells];
            float[] warmth = new float[cells * cells];
            var rng = new System.Random(2026);
            for (int cy = 0; cy < cells; cy++)
            {
                for (int cx = 0; cx < cells; cx++)
                {
                    int i = cy * cells + cx;
                    pts[i] = new Vector2((cx + 0.15f + (float)rng.NextDouble() * 0.7f) / cells,
                                         (cy + 0.15f + (float)rng.NextDouble() * 0.7f) / cells);
                    shade[i] = 0.24f + (float)rng.NextDouble() * 0.42f;
                    warmth[i] = ((float)rng.NextDouble() - 0.45f) * 0.11f;
                }
            }

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                int gcy = Mathf.FloorToInt(v * cells);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    int gcx = Mathf.FloorToInt(u * cells);

                    float d1 = 99f, d2 = 99f;
                    int bestIdx = 0;

                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int ny = (gcy + oy + cells) % cells;
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = (gcx + ox + cells) % cells;
                            int idx = ny * cells + nx;
                            Vector2 p = pts[idx];
                            float dx = u - p.x;
                            float dy = v - p.y;
                            if (dx > 0.5f) dx -= 1f; else if (dx < -0.5f) dx += 1f;
                            if (dy > 0.5f) dy -= 1f; else if (dy < -0.5f) dy += 1f;
                            float d = Mathf.Sqrt(dx * dx + dy * dy) * cells;
                            if (d < d1) { d2 = d1; d1 = d; bestIdx = idx; }
                            else if (d < d2) { d2 = d; }
                        }
                    }

                    // Sharp faceted rock bevel + deep dark crevice between stones
                    float edge = Mathf.Clamp01((d2 - d1) * 4.8f);
                    float grit = ((float)rng.NextDouble() - 0.5f) * 0.08f;
                    float macro = (TileFbm(u, v, 4f, 2, 17) - 0.5f) * 0.12f;
                    float height = Mathf.Clamp01(edge * (0.55f + shade[bestIdx] * 0.45f) + grit);
                    h[x, y] = height;

                    float stone = shade[bestIdx] * Mathf.Lerp(0.32f, 1.08f, edge) + grit * 0.6f + macro;
                    float w = warmth[bestIdx];
                    col[y * size + x] = new Color(
                        Mathf.Clamp01(stone + w),
                        Mathf.Clamp01(stone * 0.96f + w * 0.5f),
                        Mathf.Clamp01(stone * 0.93f - w * 0.45f), 1f);
                }
            }
            SaveColorAndNormal(col, h, size, "Ballast_A.png", "Ballast_N.png", 9.0f);
        }

        private static void BuildAsphaltPbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];
            var rng = new System.Random(303);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float noise = TileFbm(u, v, 22f, 3, 19);
                    float spec = ((float)rng.NextDouble() - 0.5f) * 0.09f;
                    h[x, y] = Mathf.Clamp01(noise * 0.7f + 0.3f + spec * 1.4f);

                    float baseV = Mathf.Lerp(0.20f, 0.30f, noise) + spec;
                    // Tire wear darkening bands
                    float tire = Mathf.Exp(-Mathf.Pow((u - 0.3f) * 8f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.7f) * 8f, 2f));
                    baseV *= (1f - tire * 0.14f);

                    Color c = new Color(baseV, baseV * 1.01f, baseV * 1.05f, 1f);

                    // Crisp slightly weathered white dashed center line
                    bool inCenterLine = Mathf.Abs(u - 0.5f) < 0.016f && v > 0.18f && v < 0.68f;
                    if (inCenterLine)
                    {
                        float wear = Mathf.Lerp(0.84f, 0.96f, noise);
                        c = new Color(wear, wear * 0.98f, wear * 0.93f, 1f);
                    }
                    col[y * size + x] = c;
                }
            }
            SaveColorAndNormal(col, h, size, "Asphalt_A.png", "Asphalt_N.png", 3.0f);
        }

        private static void BuildSidewalkPbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    int tx = x % 128;
                    int ty = y % 128;
                    bool seam = tx < 4 || ty < 4;
                    float n = TileFbm(u, v, 10f, 3, 41);
                    float tileHash = (((x / 128) * 37 + (y / 128) * 17) % 7) / 7f;
                    float tileShift = (tileHash - 0.5f) * 0.055f;

                    h[x, y] = seam ? 0.1f : Mathf.Clamp01(0.75f + (n - 0.5f) * 0.25f);

                    Color baseC = Hex("#DBD4C6");
                    float m = (seam ? 0.68f : 1f) + (n - 0.5f) * 0.08f + tileShift;
                    col[y * size + x] = new Color(
                        Mathf.Clamp01(baseC.r * m),
                        Mathf.Clamp01(baseC.g * m),
                        Mathf.Clamp01(baseC.b * m), 1f);
                }
            }
            SaveColorAndNormal(col, h, size, "Sidewalk_A.png", "Sidewalk_N.png", 4.5f);
        }

        private static void BuildGrassPbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];
            var rng = new System.Random(515);

            Color dry = Hex("#6C7D3D");
            Color lush = Hex("#356E2A");
            Color mid = Hex("#4B8636");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float patch = TileFbm(u, v, 6f, 3, 61);
                    float blade = (float)rng.NextDouble();
                    h[x, y] = Mathf.Clamp01(patch * 0.45f + blade * 0.55f);

                    Color c = Color.Lerp(lush, mid, patch);
                    c = Color.Lerp(c, dry, Mathf.Clamp01((patch - 0.62f) * 1.9f));
                    float bright = 0.84f + blade * 0.28f;
                    col[y * size + x] = new Color(
                        Mathf.Clamp01(c.r * bright),
                        Mathf.Clamp01(c.g * bright),
                        Mathf.Clamp01(c.b * bright), 1f);
                }
            }
            SaveColorAndNormal(col, h, size, "Grass_A.png", "Grass_N.png", 4.8f);
        }

        private static void BuildStuccoNormal(int size)
        {
            float[,] h = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    h[x, y] = TileFbm(u, v, 14f, 4, 83);
                }
            }
            SaveNormal(h, size, "Stucco_N.png", 2.2f);
        }

        private static void BuildStuccoAlbedo(string fileName, Color baseColor, int size, int seed)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float n = TileFbm(u, v, 9f, 3, seed);
                    float streak = TileFbm(u, v * 0.35f, 16f, 2, seed + 5) * 0.04f;
                    float bottomWeather = Mathf.Lerp(0.86f, 1.02f, Mathf.Clamp01(v * 2.2f));
                    float mod = bottomWeather + (n - 0.5f) * 0.08f - streak;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r * mod),
                        Mathf.Clamp01(baseColor.g * mod),
                        Mathf.Clamp01(baseColor.b * mod), 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(Path.Combine(PbrDir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void BuildWoodSleeperPbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];
            Color dark = Hex("#3A2A1E");
            Color light = Hex("#634934");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float grain = TileFbm(u * 0.5f, v * 6f, 8f, 3, 29);
                    float crack = Mathf.Pow(Mathf.Abs(Mathf.Sin(v * 22f + grain * 4f)), 0.35f);
                    h[x, y] = Mathf.Clamp01(grain * 0.5f + crack * 0.5f);
                    col[y * size + x] = Color.Lerp(dark, light, h[x, y]);
                }
            }
            SaveColorAndNormal(col, h, size, "Sleeper_A.png", "Sleeper_N.png", 4.5f);
        }

        private static void BuildBarkPbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];
            Color d = Hex("#3D2B1F");
            Color l = Hex("#6B503B");

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float ridge = TileFbm(u * 4f, v * 0.8f, 8f, 4, 71);
                    h[x, y] = ridge;
                    col[y * size + x] = Color.Lerp(d, l, ridge);
                }
            }
            SaveColorAndNormal(col, h, size, "Bark_A.png", "Bark_N.png", 6.0f);
        }

        private static void BuildFoliagePbr(int size)
        {
            float[,] h = new float[size, size];
            Color[] col = new Color[size * size];

            // Dark shaded interior leaf bed
            Color shadowBg = Hex("#122B14");
            for (int i = 0; i < col.Length; i++) col[i] = shadowBg;

            Color[] leafPalette = {
                Hex("#1C471D"), Hex("#245922"), Hex("#2E6D28"),
                Hex("#3C8130"), Hex("#4E9638"), Hex("#63A840")
            };

            var rng = new System.Random(909);
            // Paint 2,400 crisp overlapping Mediterranean leaves wrapping seamlessly around edges!
            for (int i = 0; i < 2400; i++)
            {
                float t = (float)i / 2400f;
                int cx = rng.Next(size);
                int cy = rng.Next(size);
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float ca = Mathf.Cos(angle);
                float sa = Mathf.Sin(angle);
                float rx = 7f + (float)rng.NextDouble() * 9f;
                float ry = 4f + (float)rng.NextDouble() * 4.5f;
                int bound = Mathf.CeilToInt(Mathf.Max(rx, ry)) + 1;

                // Deeper leaves painted first, bright sunlit leaves layered on top!
                int pIdx = Mathf.Clamp(Mathf.FloorToInt((t * 0.72f + (float)rng.NextDouble() * 0.35f) * leafPalette.Length), 0, leafPalette.Length - 1);
                Color baseLeaf = leafPalette[pIdx];
                float leafH = 0.25f + t * 0.72f;

                for (int dy = -bound; dy <= bound; dy++)
                {
                    int py = (cy + dy + size) % size;
                    for (int dx = -bound; dx <= bound; dx++)
                    {
                        float lx = (dx * ca + dy * sa) / rx;
                        float ly = (-dx * sa + dy * ca) / ry;
                        float d2 = lx * lx + ly * ly;
                        if (d2 > 1f) continue;

                        int px = (cx + dx + size) % size;
                        // Subtle mid-rib crease and bright leaf center
                        float centerHighlight = 1f - d2 * 0.32f;
                        float rib = Mathf.Abs(ly) < 0.14f ? 0.90f : 1.0f;
                        float m = centerHighlight * rib;
                        col[py * size + px] = new Color(
                            Mathf.Clamp01(baseLeaf.r * m),
                            Mathf.Clamp01(baseLeaf.g * m),
                            Mathf.Clamp01(baseLeaf.b * m), 1f);
                        h[px, py] = Mathf.Clamp01(leafH * (1f - d2 * 0.35f));
                    }
                }
            }
            SaveColorAndNormal(col, h, size, "Foliage_A.png", "Foliage_N.png", 8.0f);
        }

        private static void BuildPanelNormal(int size)
        {
            float[,] h = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    bool seam = (x % 64 < 2);
                    float brush = TileFbm(u, v, 24f, 2, 31) * 0.08f;
                    h[x, y] = seam ? 0.15f : 0.72f + brush;
                }
            }
            SaveNormal(h, size, "MetalPanel_N.png", 2.0f);
        }

        private static float TileFbm(float u, float v, float scale, int octaves, int seed)
        {
            // Seamless periodic pseudo-value noise via wrapping grid
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            float freq = scale;

            for (int o = 0; o < octaves; o++)
            {
                int period = Mathf.Max(2, Mathf.RoundToInt(freq));
                float gx = u * period;
                float gy = v * period;
                int x0 = Mathf.FloorToInt(gx) % period;
                int y0 = Mathf.FloorToInt(gy) % period;
                int x1 = (x0 + 1) % period;
                int y1 = (y0 + 1) % period;
                float fx = gx - Mathf.Floor(gx);
                float fy = gy - Mathf.Floor(gy);
                fx = fx * fx * (3f - 2f * fx);
                fy = fy * fy * (3f - 2f * fy);

                float n00 = Hash(x0, y0, seed + o * 101);
                float n10 = Hash(x1, y0, seed + o * 101);
                float n01 = Hash(x0, y1, seed + o * 101);
                float n11 = Hash(x1, y1, seed + o * 101);

                float nx0 = Mathf.Lerp(n00, n10, fx);
                float nx1 = Mathf.Lerp(n01, n11, fx);
                sum += Mathf.Lerp(nx0, nx1, fy) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum / norm;
        }

        private static float Hash(int x, int y, int seed)
        {
            int n = x * 374761393 + y * 668265263 + seed * 1442695041;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
        }

        private static void SaveColorAndNormal(Color[] colors, float[,] height, int size, string albedoName, string normalName, float strength)
        {
            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, false);
            albedo.SetPixels(colors);
            albedo.Apply();
            File.WriteAllBytes(Path.Combine(PbrDir, albedoName), albedo.EncodeToPNG());
            Object.DestroyImmediate(albedo);

            SaveNormal(height, size, normalName, strength);
        }

        private static void SaveNormal(float[,] height, int size, string fileName, float strength)
        {
            Texture2D nrm = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float dx = (height[xp, y] - height[xm, y]) * strength;
                    float dy = (height[x, yp] - height[x, ym]) * strength;
                    Vector3 v = new Vector3(-dx, -dy, 1f).normalized;
                    nrm.SetPixel(x, y, new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f));
                }
            }
            nrm.Apply();
            File.WriteAllBytes(Path.Combine(PbrDir, fileName), nrm.EncodeToPNG());
            Object.DestroyImmediate(nrm);
        }

        private static void ConfigurePbrImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { PbrDir });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool isNormal = path.EndsWith("_N.png");
                imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = !isNormal;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 8;
                imp.mipmapEnabled = true;
                imp.SaveAndReimport();
            }
        }

        #endregion

        #region 2. Upgrade Materials with PBR Maps

        private static void UpgradeMaterials()
        {
            ApplyPbr("Mat_Ballast",         "Ballast_A.png",   "Ballast_N.png",    new Vector2(3.5f, 11f), 0.0f, 0.14f, 1.15f);
            ApplyPbr("Mat_TunisRoad",       "Asphalt_A.png",   "Asphalt_N.png",    new Vector2(2f, 4f),    0.0f, 0.24f, 0.9f);
            ApplyPbr("Mat_TunisSidewalk",   "Sidewalk_A.png",  "Sidewalk_N.png",   new Vector2(1.5f, 9f),  0.0f, 0.26f, 0.95f);
            ApplyPbr("Mat_TunisCurb",       "Sidewalk_A.png",  "Sidewalk_N.png",   new Vector2(0.5f, 8f),  0.0f, 0.28f, 0.85f);
            ApplyPbr("Mat_TunisGrass",      "Grass_A.png",     "Grass_N.png",      new Vector2(2f, 14f),   0.0f, 0.12f, 1.0f);
            ApplyPbr("Mat_RailSleeper",     "Sleeper_A.png",   "Sleeper_N.png",    new Vector2(1f, 1f),    0.0f, 0.18f, 1.0f);
            ApplyPbr("Mat_TreeTrunk",       "Bark_A.png",      "Bark_N.png",       new Vector2(2f, 2f),    0.0f, 0.12f, 1.25f);
            ApplyPbr("Mat_FoliageDark",     "Foliage_A.png",   "Foliage_N.png",    new Vector2(2.2f, 2.2f), 0.0f, 0.16f, 1.2f, Hex("#C8DFC4"));
            ApplyPbr("Mat_FoliageLight",    "Foliage_A.png",   "Foliage_N.png",    new Vector2(2.2f, 2.2f), 0.0f, 0.20f, 1.2f, Hex("#E3F0D4"));

            ApplyPbr("Mat_TunisWallWhite",  "Stucco_White.png","Stucco_N.png",     new Vector2(2f, 2f),    0.0f, 0.20f, 0.85f);
            ApplyPbr("Mat_TunisWallCream",  "Stucco_Cream.png","Stucco_N.png",     new Vector2(2f, 2f),    0.0f, 0.20f, 0.85f);
            ApplyPbr("Mat_TunisWallSand",   "Stucco_Sand.png", "Stucco_N.png",     new Vector2(2f, 2f),    0.0f, 0.20f, 0.85f);

            // Subtle metal panel normal & crisp automotive clearcoat look on Transtu metros!
            ApplyNormalOnly("Mat_TunisClassicGreen", "MetalPanel_N.png", 0.35f, 0.28f, 0.68f);
            ApplyNormalOnly("Mat_TunisClassicFront", "MetalPanel_N.png", 0.25f, 0.28f, 0.68f);
            ApplyNormalOnly("Mat_TunisModernWhite",  "MetalPanel_N.png", 0.30f, 0.24f, 0.78f);

            // Glossy reflective glass & gleaming sunlit steel rails
            TuneScalar("Mat_TrainWindow", 0.18f, 0.96f, Hex("#0D1B27"));
            TuneScalar("Mat_TunisWinDark", 0.22f, 0.92f, Hex("#162B3E"));
            TuneScalar("Mat_TunisGlossBlack", 0.35f, 0.94f, Hex("#090C10"));
            TuneScalar("Mat_RailSteel", 0.94f, 0.82f, Hex("#C8D2DC"));
            TuneScalar("Mat_CatenaryPole", 0.78f, 0.62f, Hex("#9BA5AE"));
            TuneScalar("Mat_CoinGold", 0.96f, 0.90f, SubwayPalette.CoinGold);
        }

        private static void ApplyPbr(string matName, string albedoFile, string normalFile, Vector2 tiling, float metallic, float smoothness, float bumpScale, Color? tint = null)
        {
            string path = MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return;

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + albedoFile);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + normalFile);

            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetColor("_BaseColor", tint ?? Color.white);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        private static void ApplyNormalOnly(string matName, string normalFile, float bumpScale, float metallic, float smoothness)
        {
            string path = MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return;

            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(PbrDir + "/" + normalFile);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        private static void TuneScalar(string matName, float metallic, float smoothness, Color baseColor)
        {
            string path = MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) return;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        #endregion

        #region 3. Fix Post-Processing VolumeProfile (Sub-assets properly persisted!)

        private static void UpgradePostProcessProfile()
        {
            string path = SettingsDir + "/SubwayPostProcess.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            // Clear any broken null component entries from initial generation!
            profile.components.Clear();
            Object[] existingSubs = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object sub in existingSubs)
            {
                if (sub != null && sub != profile && sub is VolumeComponent)
                    Object.DestroyImmediate(sub, true);
            }

            // 1) Filmic ACES Tonemapping
            var tm = AddVolumeSubAsset<Tonemapping>(profile);
            tm.mode.Override(TonemappingMode.ACES);

            // 2) Subtle sunlight / headlight / coin Bloom
            var bloom = AddVolumeSubAsset<Bloom>(profile);
            bloom.threshold.Override(1.12f);
            bloom.intensity.Override(0.28f);
            bloom.scatter.Override(0.62f);

            // 3) Rich Mediterranean Contrast & Saturation
            var ca = AddVolumeSubAsset<ColorAdjustments>(profile);
            ca.postExposure.Override(0.08f);
            ca.contrast.Override(11f);
            ca.saturation.Override(10f);

            // 4) Warm Tunisian sun White Balance
            var wb = AddVolumeSubAsset<WhiteBalance>(profile);
            wb.temperature.Override(7f);
            wb.tint.Override(1f);

            // 5) Crisp subtle cool shadows & warm sunlit highlights
            var lgg = AddVolumeSubAsset<LiftGammaGain>(profile);
            lgg.lift.Override(new Vector4(0.97f, 0.99f, 1.03f, -0.01f));
            lgg.gain.Override(new Vector4(1.03f, 1.01f, 0.97f, 0.01f));

            // 6) Gentle framing Vignette
            var vig = AddVolumeSubAsset<Vignette>(profile);
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.55f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static T AddVolumeSubAsset<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T comp = ScriptableObject.CreateInstance<T>();
            comp.name = typeof(T).Name;
            comp.active = true;
            AssetDatabase.AddObjectToAsset(comp, profile);
            profile.components.Add(comp);
            return comp;
        }

        #endregion

        #region 4. Upgrade URP Shadows, MSAA & SSAO

        private static void UpgradeUrpQuality()
        {
            UniversalRenderPipelineAsset rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(SettingsDir + "/PC_RPAsset.asset");
            if (rp != null)
            {
                rp.supportsHDR = true;
                rp.msaaSampleCount = 4;
                rp.shadowDistance = 95f;
                rp.mainLightShadowmapResolution = 4096;
                rp.shadowCascadeCount = 4;
                EditorUtility.SetDirty(rp);
            }

            // Tune PC_Renderer's ScreenSpaceAmbientOcclusion directly via SerializedObject
            ScriptableRendererData rendererData = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(SettingsDir + "/PC_Renderer.asset");
            if (rendererData != null)
            {
                foreach (var feature in rendererData.rendererFeatures)
                {
                    if (feature == null) continue;
                    if (feature.name.Contains("AmbientOcclusion") || feature.GetType().Name.Contains("AmbientOcclusion"))
                    {
                        SerializedObject so = new SerializedObject(feature);
                        so.FindProperty("m_Active").boolValue = true;
                        SerializedProperty settings = so.FindProperty("m_Settings");
                        if (settings != null)
                        {
                            var pInt = settings.FindPropertyRelative("Intensity");
                            var pRad = settings.FindPropertyRelative("Radius");
                            var pDir = settings.FindPropertyRelative("DirectLightingStrength");
                            if (pInt != null) pInt.floatValue = 0.62f;
                            if (pRad != null) pRad.floatValue = 0.48f;
                            if (pDir != null) pDir.floatValue = 0.34f;
                        }
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(feature);
                    }
                }
                EditorUtility.SetDirty(rendererData);
            }
        }

        #endregion

        #region 5. Micro-Details in TunnelChunk (Rail Plates, Rooftops, Palm Trees)

        private static void UpgradeEnvironmentMicroDetails()
        {
            string prefabPath = PrefabsDir + "/TunnelChunk.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            Material darkMetal = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_DarkMetal.mat");
            Material whiteMat  = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_TunisAwningWhite.mat");
            Material poleMat   = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_CatenaryPole.mat");
            Material barkMat   = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_TreeTrunk.mat");
            Material leafMat   = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_FoliageLight.mat");
            Material curbMat   = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_TunisCurb.mat");
            Material blueMat   = AssetDatabase.LoadAssetAtPath<Material>(MaterialsDir + "/Mat_TunisSidiBlue.mat");

            // Remove old RealismExtras if re-running
            Transform oldExtras = root.transform.Find("RealismExtras");
            if (oldExtras != null) Object.DestroyImmediate(oldExtras.gameObject);

            Transform extras = new GameObject("RealismExtras").transform;
            extras.SetParent(root.transform, false);

            // A) Subtle dark steel rail fastening plates every 2.4m along each track
            for (int lane = 0; lane < 3; lane++)
            {
                float lx = (lane - 1) * LaneDistance;
                for (float z = 0.7f; z < ChunkLength; z += 2.4f)
                {
                    Part("TiePlateL", PrimitiveType.Cube, extras, new Vector3(lx - 0.68f, 0.048f, z), new Vector3(0.24f, 0.025f, 0.28f), darkMetal);
                    Part("TiePlateR", PrimitiveType.Cube, extras, new Vector3(lx + 0.68f, 0.048f, z), new Vector3(0.24f, 0.025f, 0.28f), darkMetal);
                }
            }

            // B) Mediterranean Palm Trees towering behind the ficus trees (classic Tunis boulevard silhouette!)
            BuildPalmTree(extras, new Vector3(-10.2f, 0f, 15.5f), barkMat, leafMat, 6.2f);
            BuildPalmTree(extras, new Vector3(10.4f, 0f, 6.0f),   barkMat, leafMat, 6.8f);
            BuildPalmTree(extras, new Vector3(10.2f, 0f, 25.0f),  barkMat, leafMat, 5.9f);

            // C) Authentic Tunisian Rooftop Details (satellite dishes, water tanks, solar panels)
            BuildRooftopProps(extras, new Vector3(-16.5f, 10.75f, 6.5f),  whiteMat, poleMat, blueMat);
            BuildRooftopProps(extras, new Vector3(-17.8f, 13.25f, 22.0f), whiteMat, poleMat, blueMat);
            BuildRooftopProps(extras, new Vector3(17.0f,  12.45f, 8.0f),  whiteMat, poleMat, blueMat);
            BuildRooftopProps(extras, new Vector3(16.6f,  9.85f,  23.2f), whiteMat, poleMat, blueMat);

            // D) Low painted street curb blocks / bollards along sidewalks
            for (float z = 3.0f; z < ChunkLength; z += 6.0f)
            {
                Part("Bollard_L", PrimitiveType.Cylinder, extras, new Vector3(-10.5f, 0.48f, z), new Vector3(0.16f, 0.42f, 0.16f), curbMat);
                Part("Bollard_R", PrimitiveType.Cylinder, extras, new Vector3(10.5f, 0.48f, z), new Vector3(0.16f, 0.42f, 0.16f), curbMat);
            }

            // E) Enrich canopy silhouette slightly on existing TunisTree objects with organic tilt/scale
            int treeIdx = 0;
            foreach (Transform child in root.transform)
            {
                if (child.name == "TunisTree")
                {
                    float s = (treeIdx % 3 == 0) ? 1.12f : ((treeIdx % 3 == 1) ? 0.94f : 1.04f);
                    child.localScale = new Vector3(s, s * 1.08f, s);
                    child.localEulerAngles = new Vector3(0f, treeIdx * 57f, 0f);
                    treeIdx++;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void BuildPalmTree(Transform parent, Vector3 pos, Material bark, Material leaf, float height)
        {
            GameObject p = new GameObject("TunisPalm");
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;

            // Segmented curved palm trunk
            int segs = 6;
            for (int i = 0; i < segs; i++)
            {
                float t = (float)i / segs;
                float r = Mathf.Lerp(0.28f, 0.17f, t);
                float bendX = Mathf.Sin(t * Mathf.PI * 0.6f) * 0.42f * (pos.x < 0f ? 1f : -1f);
                Part("Seg", PrimitiveType.Cylinder, p.transform,
                    new Vector3(bendX, height * (t + 0.08f), 0f),
                    new Vector3(r * 2f, height / segs * 0.58f, r * 2f), bark);
            }

            Vector3 crownPos = new Vector3(0.4f * (pos.x < 0f ? 1f : -1f), height + 0.15f, 0f);
            // 8 graceful arched palm fronds
            for (int f = 0; f < 8; f++)
            {
                float yaw = f * 45f;
                float pitch = (f % 2 == 0) ? 28f : 44f;
                GameObject frond = new GameObject("Frond");
                frond.transform.SetParent(p.transform, false);
                frond.transform.localPosition = crownPos;
                frond.transform.localEulerAngles = new Vector3(pitch, yaw, 0f);
                Part("Blade", PrimitiveType.Cube, frond.transform, new Vector3(0f, 0f, 1.35f), new Vector3(0.48f, 0.06f, 2.7f), leaf);
                Part("Tip", PrimitiveType.Cube, frond.transform, new Vector3(0f, -0.26f, 2.65f), new Vector3(0.32f, 0.05f, 1.15f), leaf, new Vector3(26f, 0f, 0f));
            }
        }

        private static void BuildRooftopProps(Transform parent, Vector3 roofCenter, Material whiteMat, Material poleMat, Material blueMat)
        {
            GameObject r = new GameObject("RoofProps");
            r.transform.SetParent(parent, false);
            r.transform.localPosition = roofCenter;

            // Classic white rooftop water tank on legs
            Part("Tank", PrimitiveType.Cylinder, r.transform, new Vector3(-1.2f, 0.72f, 1.6f), new Vector3(0.95f, 0.55f, 0.95f), whiteMat);
            // Satellite dish angled toward the Mediterranean sky
            Part("DishPole", PrimitiveType.Cylinder, r.transform, new Vector3(1.1f, 0.5f, -1.8f), new Vector3(0.08f, 0.5f, 0.08f), poleMat);
            Part("Dish", PrimitiveType.Cylinder, r.transform, new Vector3(1.1f, 1.05f, -1.8f), new Vector3(0.85f, 0.05f, 0.85f), whiteMat, new Vector3(52f, 35f, 0f));
            // Rooftop parapet box / stairwell
            Part("StairBox", PrimitiveType.Cube, r.transform, new Vector3(0.2f, 1.05f, 0.4f), new Vector3(2.2f, 2.1f, 2.6f), whiteMat);
            Part("StairTrim", PrimitiveType.Cube, r.transform, new Vector3(0.2f, 2.16f, 0.4f), new Vector3(2.4f, 0.14f, 2.8f), blueMat);
        }

        private static void Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        #endregion

        #region 6. Golden Mediterranean Sun & Reflection Probe

        private static void EnhanceSceneLightingAndProbes(string scenePath, bool isMainMenu)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Slightly lower golden afternoon sun angle for long crisp shadows & dimensional silhouettes!
            Light[] lights = Object.FindObjectsByType<Light>();
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    l.color = Hex("#FFEED0");
                    l.intensity = 1.62f;
                    l.shadows = LightShadows.Soft;
                    l.shadowStrength = 0.88f;
                    l.transform.rotation = Quaternion.Euler(36f, -42f, 0f);
                    EditorUtility.SetDirty(l);
                }
            }

            // Crisp atmospheric horizon depth haze
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#CBE2F2");
            RenderSettings.fogDensity = 0.0042f;
            RenderSettings.reflectionIntensity = 1.05f;

            // Remove old probe if re-running
            GameObject oldProbe = GameObject.Find("SkyReflectionProbe");
            if (oldProbe != null) Object.DestroyImmediate(oldProbe);

            // Add Realtime ReflectionProbe (refreshes OnAwake so glass, rails & coins reflect the real sky & trees!)
            GameObject probeGO = new GameObject("SkyReflectionProbe");
            probeGO.transform.position = new Vector3(0f, 3.2f, 18f);
            ReflectionProbe rp = probeGO.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            rp.resolution = 256;
            rp.size = new Vector3(80f, 30f, 140f);
            rp.hdr = true;

            // Verify Global Volume references SubwayPostProcess.asset properly & camera has post-processing ON
            Camera cam = Camera.main;
            if (cam != null)
            {
                var uac = cam.GetComponent<UniversalAdditionalCameraData>();
                if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                uac.renderPostProcessing = true;
                uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                uac.antialiasingQuality = AntialiasingQuality.High;
                EditorUtility.SetDirty(uac);
            }

            VolumeProfile pp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/SubwayPostProcess.asset");
            Volume vol = Object.FindAnyObjectByType<Volume>();
            if (vol != null && pp != null)
            {
                vol.isGlobal = true;
                vol.sharedProfile = pp;
                EditorUtility.SetDirty(vol);
            }

            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }

        #endregion
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubwayRunner.EditorTools
{
    public static class SubwayProjectBuilder
    {
        private const string TexturesDir   = "Assets/Textures";
        private const string MaterialsDir  = "Assets/Materials";
        private const string AudioDir      = "Assets/Audio";
        private const string AnimDir       = "Assets/Animations";
        private const string PrefabsDir    = "Assets/Prefabs";
        private const string ScenesDir     = "Assets/Scenes";
        private const string SettingsDir   = "Assets/Settings";

        private const float LaneDistance = 2.6f;
        private const float ChunkLength  = 30f;

        private struct MaterialSet
        {
            public Material ballast;
            public Material wall;
            public Material wallDark;
            public Material ceiling;
            public Material platform;
            public Material railSteel;
            public Material railSleeper;
            public Material safetyYellow;
            public Material hazardStripes;
            public Material barrierStripes;
            public Material barrierRed;
            public Material darkMetal;
            public Material coinGold;
            public Material coinRim;
            public Material lightWarmEmissive;
            public Material lightCoolEmissive;
            public Material headlightEmissive;
            public Material taillightEmissive;
            public Material trainBlue;
            public Material trainGreen;
            public Material trainRed;
            public Material trainTrim;
            public Material trainWindow;
            public Material trainUnderbody;
            public Material posterCyan;
            public Material posterOrange;
            public Material posterMagenta;
            public Material playerJacket;
            public Material playerShirt;
            public Material playerPants;
            public Material playerSkin;
            public Material playerHair;
            public Material playerCyan;
            public Material playerShoes;
            public Material particleGold;
            public Material particleDust;
        }

        private struct AudioSet
        {
            public AudioClip coin;
            public AudioClip jump;
            public AudioClip roll;
            public AudioClip laneSwitch;
            public AudioClip crash;
            public AudioClip click;
            public AudioClip music;
        }

        private struct PrefabSet
        {
            public GameObject coinVfx;
            public GameObject coin;
            public GameObject lowBarrier;
            public GameObject highBarrier;
            public GameObject trainBlue;
            public GameObject trainGreen;
            public GameObject trainRed;
            public GameObject trainRamp;
            public GameObject tunnelChunk;
            public GameObject player;
        }

        [MenuItem("Tools/Subway Runner/Rebuild Project Assets & Scenes")]
        public static void BuildAll()
        {
            Debug.Log("[SubwayProjectBuilder] Starting full project generation...");
            EnsureFolders();

            PlayerSettings.companyName = "SubwayStudio";
            PlayerSettings.productName = "Subway Runner 3D";

            GenerateAllTextures();
            AudioSet audio = GenerateAllAudio();
            AssetDatabase.Refresh();

            ConfigureTextureImporters();
            MaterialSet mats = CreateAllMaterials();
            AnimatorController playerController = CreatePlayerAnimator();
            VolumeProfile postProfile = CreatePostProcessProfile();
            PrefabSet prefabs = CreateAllPrefabs(mats, playerController);

            BuildMainMenuScene(mats, audio, prefabs, postProfile);
            BuildGameScene(mats, audio, prefabs, postProfile);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenesDir + "/MainMenu.unity", true),
                new EditorBuildSettingsScene(ScenesDir + "/GameScene.unity", true),
            };

            EnsureUrpHdrEnabled();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SubwayProjectBuilder] DONE! All textures, audio, animations, prefabs, and scenes built cleanly.");
        }

        private static void EnsureFolders()
        {
            string[] dirs = { TexturesDir, MaterialsDir, AudioDir, AnimDir, PrefabsDir, ScenesDir, SettingsDir };
            foreach (string d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace("\\", "/");
                    string leaf = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, leaf);
                }
            }
        }

        #region Textures

        private static void GenerateAllTextures()
        {
            SaveTexture("BallastFloor.png", CreateBallastTexture(256));
            SaveTexture("TunnelWall.png", CreateTunnelWallTexture(256));
            SaveTexture("PlatformConcrete.png", CreatePlatformTexture(256));
            SaveTexture("HazardYellowBlack.png", CreateStripeTexture(256, SubwayPalette.SafetyYellow, SubwayPalette.HazardDark, 8));
            SaveTexture("BarrierRedWhite.png", CreateStripeTexture(256, SubwayPalette.BarrierRed, Color.white, 8));
            SaveTexture("TrainBlue.png", CreateTrainSideTexture(256, SubwayPalette.TrainBlue, SubwayPalette.TrainMetalTrim));
            SaveTexture("TrainGreen.png", CreateTrainSideTexture(256, SubwayPalette.TrainGreen, SubwayPalette.TrainMetalTrim));
            SaveTexture("TrainRed.png", CreateTrainSideTexture(256, SubwayPalette.TrainRed, SubwayPalette.TrainMetalTrim));
            SaveTexture("PosterCyan.png", CreatePosterTexture(256, SubwayPalette.PlayerAccentCyan, SubwayPalette.TunnelWallDark, SubwayPalette.SafetyYellow));
            SaveTexture("PosterOrange.png", CreatePosterTexture(256, SubwayPalette.PlayerJacket, SubwayPalette.HazardDark, Color.white));
            SaveTexture("PosterMagenta.png", CreatePosterTexture(256, SubwayPalette.Hex("#D946EF"), SubwayPalette.DeepFog, SubwayPalette.CoinGold));
        }

        private static void SaveTexture(string fileName, Texture2D tex)
        {
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(TexturesDir, fileName), png);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static Texture2D CreateBallastTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(101);
            Color baseC = SubwayPalette.BallastFloor;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = ((float)rng.NextDouble() - 0.5f) * 0.14f;
                    float clump = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.1f - 0.05f;
                    float v = n + clump;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseC.r + v),
                        Mathf.Clamp01(baseC.g + v),
                        Mathf.Clamp01(baseC.b + v * 1.05f), 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTunnelWallTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseC = SubwayPalette.TunnelWall;
            Color grout = SubwayPalette.TunnelWallDark;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool hSeam = (y % 64) < 3;
                    int row = y / 64;
                    int shift = (row % 2 == 0) ? 0 : 64;
                    bool vSeam = ((x + shift) % 128) < 3;

                    float grime = Mathf.PerlinNoise(x * 0.05f, y * 0.03f) * 0.08f - 0.04f;
                    float bottomDarken = Mathf.Lerp(0.84f, 1.04f, (float)y / size);
                    Color c = (hSeam || vSeam) ? grout : baseC;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r * bottomDarken + grime),
                        Mathf.Clamp01(c.g * bottomDarken + grime),
                        Mathf.Clamp01(c.b * bottomDarken + grime), 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePlatformTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseC = SubwayPalette.PlatformConcrete;
            Color seam = SubwayPalette.TunnelWallDark;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isSeam = (x % 64 < 2) || (y % 64 < 2);
                    float n = Mathf.PerlinNoise(x * 0.09f, y * 0.09f) * 0.07f - 0.035f;
                    Color c = isSeam ? seam : baseC;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(c.r + n),
                        Mathf.Clamp01(c.g + n),
                        Mathf.Clamp01(c.b + n), 1f));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateStripeTexture(int size, Color a, Color b, int bands)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int period = size / bands;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int idx = (x + y) % period;
                    tex.SetPixel(x, y, idx < period / 2 ? a : b);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTrainSideTexture(int size, Color body, Color stripe)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    Color c = body;
                    if (ny > 0.34f && ny < 0.44f)
                        c = stripe;
                    else if (ny > 0.44f && ny < 0.46f)
                        c = SubwayPalette.SafetyYellow;
                    else if (ny < 0.14f)
                        c = SubwayPalette.TrainUnderbody;
                    else if (ny > 0.14f && ny < 0.34f)
                    {
                        float rib = ((y % 12) < 4) ? -0.04f : 0.02f;
                        c = new Color(Mathf.Clamp01(c.r + rib), Mathf.Clamp01(c.g + rib), Mathf.Clamp01(c.b + rib), 1f);
                    }
                    if (x % 64 < 2)
                        c *= 0.85f;
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePosterTexture(int size, Color bg, Color dark, Color accent)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / size;
                    float ny = (float)y / size;
                    bool border = nx < 0.06f || nx > 0.94f || ny < 0.06f || ny > 0.94f;
                    Color c = border ? dark : bg;
                    if (!border)
                    {
                        float diag = nx * 0.7f + ny * 0.5f;
                        if (diag > 0.55f && diag < 0.72f)
                            c = accent;
                        Vector2 center = new Vector2(0.5f, 0.52f);
                        float d = Vector2.Distance(new Vector2(nx, ny), center);
                        if (d < 0.22f && d > 0.14f)
                            c = Color.white;
                        if (ny < 0.22f && ny > 0.14f && nx > 0.18f && nx < 0.82f)
                            c = dark;
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static void ConfigureTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }
        }

        #endregion

        #region Audio Synthesis (real .wav files)

        private static AudioSet GenerateAllAudio()
        {
            const int sr = 44100;
            WriteWav("coin_pickup.wav", SynthCoin(sr), sr);
            WriteWav("jump.wav", SynthJump(sr), sr);
            WriteWav("roll.wav", SynthRoll(sr), sr);
            WriteWav("lane_switch.wav", SynthLaneSwitch(sr), sr);
            WriteWav("crash.wav", SynthCrash(sr), sr);
            WriteWav("button_click.wav", SynthClick(sr), sr);
            WriteWav("subway_loop.wav", SynthSubwayLoop(sr), sr);

            AssetDatabase.Refresh();

            return new AudioSet
            {
                coin = LoadClip("coin_pickup.wav"),
                jump = LoadClip("jump.wav"),
                roll = LoadClip("roll.wav"),
                laneSwitch = LoadClip("lane_switch.wav"),
                crash = LoadClip("crash.wav"),
                click = LoadClip("button_click.wav"),
                music = LoadClip("subway_loop.wav"),
            };
        }

        private static AudioClip LoadClip(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + fileName);
        }

        private static float[] SynthCoin(int sr)
        {
            float dur = 0.28f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float freq = t < 0.085f ? 987.77f : 1318.51f; // B5 -> E6 classic arcade coin!
                float env = Mathf.Exp(-t * 11f) * Mathf.Clamp01(t / 0.004f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
                s[i] = tone * env * 0.72f;
            }
            return s;
        }

        private static float[] SynthJump(int sr)
        {
            float dur = 0.22f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float freq = Mathf.Lerp(210f, 560f, u * u);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Sin(u * Mathf.PI) * Mathf.Exp(-u * 1.4f);
                s[i] = Mathf.Sin(phase) * env * 0.5f;
            }
            return s;
        }

        private static float[] SynthRoll(int sr)
        {
            float dur = 0.26f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            var rng = new System.Random(42);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = Mathf.Lerp(0.18f, 0.05f, u);
                lp += cutoff * (noise - lp);
                float env = Mathf.Sin(u * Mathf.PI);
                s[i] = lp * env * 0.65f;
            }
            return s;
        }

        private static float[] SynthLaneSwitch(int sr)
        {
            float dur = 0.09f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float freq = Mathf.Lerp(320f, 180f, u);
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Sin(u * Mathf.PI);
                s[i] = Mathf.Sin(phase) * env * 0.35f;
            }
            return s;
        }

        private static float[] SynthCrash(int sr)
        {
            float dur = 0.48f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            var rng = new System.Random(77);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float u = t / dur;
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 38f, u) * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.25f * (noise - lp);
                float env = Mathf.Exp(-t * 6.5f);
                s[i] = Mathf.Clamp((sub * 0.65f + lp * 0.6f) * env * 0.85f, -1f, 1f);
            }
            return s;
        }

        private static float[] SynthClick(int sr)
        {
            float dur = 0.06f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * 55f);
                s[i] = Mathf.Sin(2f * Mathf.PI * 820f * t) * env * 0.45f;
            }
            return s;
        }

        private static float[] SynthSubwayLoop(int sr)
        {
            // Clean 4-bar energetic arcade loop at 128 BPM (~7.5s)
            float bpm = 128f;
            float beat = 60f / bpm;
            float dur = beat * 16f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] s = new float[n];
            var rng = new System.Random(9);

            float[] bassNotes = { 110f, 110f, 130.81f, 98f }; // A2, A2, C3, G2
            float[] arpNotes  = { 440f, 523.25f, 659.25f, 587.33f, 523.25f, 392f, 440f, 523.25f };

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sr;
                int beatIdx = Mathf.FloorToInt(t / beat);
                float beatPos = (t % beat) / beat;
                int bar = (beatIdx / 4) % 4;
                int eighthIdx = Mathf.FloorToInt(t / (beat * 0.5f));
                float eighthPos = (t % (beat * 0.5f)) / (beat * 0.5f);

                // Soft kick on every beat
                float kickEnv = Mathf.Exp(-beatPos * 12f);
                float kick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 42f, Mathf.Clamp01(beatPos * 4f)) * beatPos * beat) * kickEnv * 0.36f;

                // Subtle hi-hat on off-beats
                float hat = 0f;
                if (eighthIdx % 2 == 1)
                {
                    float hatEnv = Mathf.Exp(-eighthPos * 20f);
                    hat = ((float)rng.NextDouble() * 2f - 1f) * hatEnv * 0.08f;
                }

                // Driving bassline
                float bf = bassNotes[bar];
                float bassEnv = Mathf.Exp(-eighthPos * 4.2f);
                float bass = (Mathf.Sin(2f * Mathf.PI * bf * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * bf * t)) * bassEnv * 0.22f;

                // Bright plucky arpeggio
                float af = arpNotes[eighthIdx % arpNotes.Length];
                float arpEnv = Mathf.Exp(-eighthPos * 7f);
                float arp = Mathf.Sin(2f * Mathf.PI * af * t) * arpEnv * 0.09f;

                s[i] = Mathf.Clamp(kick + hat + bass + arp, -0.95f, 0.95f);
            }
            return s;
        }

        private static void WriteWav(string fileName, float[] samples, int sampleRate)
        {
            string fullPath = Path.Combine(AudioDir, fileName);
            using (FileStream fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteRate = sampleRate * 2;
                int dataSize = samples.Length * 2;
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataSize);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2); // BlockAlign
                bw.Write((short)16); // BitsPerSample
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataSize);
                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                    bw.Write(val);
                }
            }
        }

        #endregion

        #region Materials

        private static MaterialSet CreateAllMaterials()
        {
            MaterialSet m = new MaterialSet();
            m.ballast           = MakeLitMat("Mat_Ballast", SubwayPalette.BallastFloor, 0f, 0.14f, "BallastFloor.png", new Vector2(4f, 8f));
            m.wall              = MakeLitMat("Mat_TunnelWall", SubwayPalette.TunnelWall, 0f, 0.22f, "TunnelWall.png", new Vector2(6f, 2f));
            m.wallDark          = MakeLitMat("Mat_TunnelWallDark", SubwayPalette.TunnelWallDark, 0.05f, 0.25f);
            m.ceiling           = MakeLitMat("Mat_CeilingSteel", SubwayPalette.CeilingSteel, 0.35f, 0.38f);
            m.platform          = MakeLitMat("Mat_Platform", SubwayPalette.PlatformConcrete, 0f, 0.28f, "PlatformConcrete.png", new Vector2(1.5f, 8f));
            m.railSteel         = MakeLitMat("Mat_RailSteel", SubwayPalette.RailSteel, 0.88f, 0.72f);
            m.railSleeper       = MakeLitMat("Mat_RailSleeper", SubwayPalette.RailSleeper, 0f, 0.18f);
            m.safetyYellow      = MakeLitMat("Mat_SafetyYellow", SubwayPalette.SafetyYellow, 0.1f, 0.45f);
            m.hazardStripes     = MakeLitMat("Mat_HazardStripes", Color.white, 0.1f, 0.42f, "HazardYellowBlack.png", new Vector2(3f, 0.6f));
            m.barrierStripes    = MakeLitMat("Mat_BarrierStripes", Color.white, 0.1f, 0.45f, "BarrierRedWhite.png", new Vector2(2f, 0.6f));
            m.barrierRed        = MakeLitMat("Mat_BarrierRed", SubwayPalette.BarrierRed, 0.15f, 0.48f);
            m.darkMetal         = MakeLitMat("Mat_DarkMetal", SubwayPalette.HazardDark, 0.75f, 0.45f);
            m.coinGold          = MakeEmissiveMat("Mat_CoinGold", SubwayPalette.CoinGold, 0.92f, 0.85f, SubwayPalette.CoinGold * 0.45f);
            m.coinRim           = MakeLitMat("Mat_CoinRim", SubwayPalette.CoinRim, 0.92f, 0.78f);
            m.lightWarmEmissive = MakeEmissiveMat("Mat_LightWarm", SubwayPalette.LightWarm, 0f, 0.5f, SubwayPalette.LightWarm * 3.0f);
            m.lightCoolEmissive = MakeEmissiveMat("Mat_LightCool", SubwayPalette.LightCool, 0f, 0.5f, SubwayPalette.LightCool * 2.2f);
            m.headlightEmissive = MakeEmissiveMat("Mat_Headlight", SubwayPalette.HeadlightGlow, 0f, 0.8f, SubwayPalette.HeadlightGlow * 3.6f);
            m.taillightEmissive = MakeEmissiveMat("Mat_Taillight", SubwayPalette.TaillightRed, 0f, 0.8f, SubwayPalette.TaillightRed * 2.8f);
            m.trainBlue         = MakeLitMat("Mat_TrainBlue", Color.white, 0.35f, 0.62f, "TrainBlue.png", new Vector2(1f, 1f));
            m.trainGreen        = MakeLitMat("Mat_TrainGreen", Color.white, 0.35f, 0.62f, "TrainGreen.png", new Vector2(1f, 1f));
            m.trainRed          = MakeLitMat("Mat_TrainRed", Color.white, 0.35f, 0.62f, "TrainRed.png", new Vector2(1f, 1f));
            m.trainTrim         = MakeLitMat("Mat_TrainTrim", SubwayPalette.TrainMetalTrim, 0.65f, 0.68f);
            m.trainWindow       = MakeLitMat("Mat_TrainWindow", SubwayPalette.TrainWindow, 0.25f, 0.92f);
            m.trainUnderbody    = MakeLitMat("Mat_TrainUnderbody", SubwayPalette.TrainUnderbody, 0.45f, 0.35f);
            m.posterCyan        = MakeLitMat("Mat_PosterCyan", Color.white, 0f, 0.35f, "PosterCyan.png", new Vector2(1f, 1f));
            m.posterOrange      = MakeLitMat("Mat_PosterOrange", Color.white, 0f, 0.35f, "PosterOrange.png", new Vector2(1f, 1f));
            m.posterMagenta     = MakeLitMat("Mat_PosterMagenta", Color.white, 0f, 0.35f, "PosterMagenta.png", new Vector2(1f, 1f));

            // Player materials
            m.playerJacket      = MakeLitMat("Mat_PlayerJacket", SubwayPalette.PlayerJacket, 0.05f, 0.38f);
            m.playerShirt       = MakeLitMat("Mat_PlayerShirt", SubwayPalette.PlayerShirt, 0f, 0.30f);
            m.playerPants       = MakeLitMat("Mat_PlayerPants", SubwayPalette.PlayerPants, 0f, 0.28f);
            m.playerSkin        = MakeLitMat("Mat_PlayerSkin", SubwayPalette.PlayerSkin, 0f, 0.32f);
            m.playerHair        = MakeLitMat("Mat_PlayerHair", SubwayPalette.PlayerHair, 0f, 0.25f);
            m.playerCyan        = MakeLitMat("Mat_PlayerCyan", SubwayPalette.PlayerAccentCyan, 0.1f, 0.55f);
            m.playerShoes       = MakeLitMat("Mat_PlayerShoes", SubwayPalette.PlayerShoes, 0.05f, 0.45f);

            // Particles
            m.particleGold      = MakeParticleMat("Mat_ParticleGold", SubwayPalette.CoinGold);
            m.particleDust      = MakeParticleMat("Mat_ParticleDust", new Color(0.75f, 0.78f, 0.84f, 0.45f));
            return m;
        }

        private static Material MakeLitMat(string name, Color baseColor, float metallic, float smoothness, string texName = null, Vector2? tiling = null)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (!string.IsNullOrEmpty(texName))
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesDir + "/" + texName);
                if (tex != null)
                {
                    mat.SetTexture("_BaseMap", tex);
                    if (tiling.HasValue)
                        mat.SetTextureScale("_BaseMap", tiling.Value);
                }
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material MakeEmissiveMat(string name, Color baseColor, float metallic, float smoothness, Color emissionColor)
        {
            Material mat = MakeLitMat(name, baseColor, metallic, smoothness);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material MakeParticleMat(string name, Color color)
        {
            string path = MaterialsDir + "/" + name + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        #endregion

        #region Animator & Animation Clips

        private static AnimatorController CreatePlayerAnimator()
        {
            AnimationClip idleClip = CreateIdleClip();
            AnimationClip runClip  = CreateRunClip();
            AnimationClip jumpClip = CreateJumpClip();
            AnimationClip rollClip = CreateRollClip();
            AnimationClip hitClip  = CreateHitClip();

            string controllerPath = AnimDir + "/PlayerAnimator.controller";
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Roll", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "SpeedMultiplier",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1f
            });

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState sIdle = sm.AddState("Idle", new Vector3(260, 40, 0));
            sIdle.motion = idleClip;

            AnimatorState sRun = sm.AddState("Run", new Vector3(260, 150, 0));
            sRun.motion = runClip;
            sRun.speedParameterActive = true;
            sRun.speedParameter = "SpeedMultiplier";

            AnimatorState sJump = sm.AddState("Jump", new Vector3(520, 80, 0));
            sJump.motion = jumpClip;

            AnimatorState sRoll = sm.AddState("Roll", new Vector3(520, 220, 0));
            sRoll.motion = rollClip;

            AnimatorState sHit = sm.AddState("Hit", new Vector3(260, 280, 0));
            sHit.motion = hitClip;

            sm.defaultState = sIdle;

            // Idle <-> Run
            var tIdleToRun = sIdle.AddTransition(sRun);
            tIdleToRun.hasExitTime = false;
            tIdleToRun.duration = 0.1f;
            tIdleToRun.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");

            var tRunToIdle = sRun.AddTransition(sIdle);
            tRunToIdle.hasExitTime = false;
            tRunToIdle.duration = 0.12f;
            tRunToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");

            // Jump from Run or Roll
            var tRunToJump = sRun.AddTransition(sJump);
            tRunToJump.hasExitTime = false;
            tRunToJump.duration = 0.08f;
            tRunToJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");

            var tRollToJump = sRoll.AddTransition(sJump);
            tRollToJump.hasExitTime = false;
            tRollToJump.duration = 0.08f;
            tRollToJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");

            var tJumpToRun = sJump.AddTransition(sRun);
            tJumpToRun.hasExitTime = false;
            tJumpToRun.duration = 0.1f;
            tJumpToRun.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            // Roll from Run or Jump (fast drop roll!)
            var tRunToRoll = sRun.AddTransition(sRoll);
            tRunToRoll.hasExitTime = false;
            tRunToRoll.duration = 0.06f;
            tRunToRoll.AddCondition(AnimatorConditionMode.If, 0, "Roll");

            var tJumpToRoll = sJump.AddTransition(sRoll);
            tJumpToRoll.hasExitTime = false;
            tJumpToRoll.duration = 0.06f;
            tJumpToRoll.AddCondition(AnimatorConditionMode.If, 0, "Roll");

            var tRollToRun = sRoll.AddTransition(sRun);
            tRollToRun.hasExitTime = true;
            tRollToRun.exitTime = 0.92f;
            tRollToRun.duration = 0.08f;

            // Any State -> Hit
            var tAnyToHit = sm.AddAnyStateTransition(sHit);
            tAnyToHit.hasExitTime = false;
            tAnyToHit.duration = 0.06f;
            tAnyToHit.canTransitionToSelf = false;
            tAnyToHit.AddCondition(AnimatorConditionMode.If, 0, "Hit");

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimationClip MakeClip(string fileName, bool loop)
        {
            AnimationClip clip = new AnimationClip { name = Path.GetFileNameWithoutExtension(fileName), frameRate = 60f };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, AnimDir + "/" + fileName);
            return clip;
        }

        private static void SetCurve(AnimationClip clip, string path, string property, params Keyframe[] keys)
        {
            AnimationCurve curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
                AnimationUtility.SetKeyBroken(curve, i, false);
            var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
            AnimationUtility.SetEditorCurve(clip, binding, curve);
        }

        private static AnimationClip CreateIdleClip()
        {
            AnimationClip c = MakeClip("Idle.anim", true);
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.96f), new Keyframe(0.75f, 1.0f), new Keyframe(1.5f, 0.96f));
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 2f), new Keyframe(0.75f, 5f), new Keyframe(1.5f, 2f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, 4f), new Keyframe(0.75f, -4f), new Keyframe(1.5f, 4f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -4f), new Keyframe(0.75f, 4f), new Keyframe(1.5f, -4f));
            SetCurve(c, "Rig/Hips/Spine/Head", "localEulerAnglesRaw.y",
                new Keyframe(0f, -5f), new Keyframe(0.75f, 5f), new Keyframe(1.5f, -5f));
            return c;
        }

        private static AnimationClip CreateRunClip()
        {
            AnimationClip c = MakeClip("Run.anim", true);
            float t = 0.56f;
            float q = t * 0.25f;
            float h = t * 0.5f;
            float q3 = t * 0.75f;

            // Energetic vertical stride bounce
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.92f), new Keyframe(q, 1.05f), new Keyframe(h, 0.92f),
                new Keyframe(q3, 1.05f), new Keyframe(t, 0.92f));
            SetCurve(c, "Rig/Hips", "localEulerAnglesRaw.y",
                new Keyframe(0f, -7f), new Keyframe(h, 7f), new Keyframe(t, -7f));
            // Forward runner lean
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 16f), new Keyframe(q, 13f), new Keyframe(h, 16f),
                new Keyframe(q3, 13f), new Keyframe(t, 16f));

            // Legs opposite swing
            SetCurve(c, "Rig/Hips/LeftUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, -42f), new Keyframe(h, 40f), new Keyframe(t, -42f));
            SetCurve(c, "Rig/Hips/RightUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 40f), new Keyframe(h, -42f), new Keyframe(t, 40f));

            SetCurve(c, "Rig/Hips/LeftUpperLeg/LeftLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 22f), new Keyframe(q, 65f), new Keyframe(h, 18f), new Keyframe(q3, 55f), new Keyframe(t, 22f));
            SetCurve(c, "Rig/Hips/RightUpperLeg/RightLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 18f), new Keyframe(q, 55f), new Keyframe(h, 22f), new Keyframe(q3, 65f), new Keyframe(t, 18f));

            // Arms pumping opposite to legs
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, 48f), new Keyframe(h, -50f), new Keyframe(t, 48f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -50f), new Keyframe(h, 48f), new Keyframe(t, -50f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm/LeftLowerArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -72f), new Keyframe(t, -72f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm/RightLowerArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -72f), new Keyframe(t, -72f));
            return c;
        }

        private static AnimationClip CreateJumpClip()
        {
            AnimationClip c = MakeClip("Jump.anim", false);
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.96f), new Keyframe(0.18f, 1.08f), new Keyframe(0.55f, 0.98f));
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 12f), new Keyframe(0.22f, -6f), new Keyframe(0.55f, 10f));
            SetCurve(c, "Rig/Hips/LeftUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, -62f), new Keyframe(0.55f, -40f));
            SetCurve(c, "Rig/Hips/LeftUpperLeg/LeftLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 88f), new Keyframe(0.55f, 65f));
            SetCurve(c, "Rig/Hips/RightUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 22f), new Keyframe(0.55f, 32f));
            SetCurve(c, "Rig/Hips/RightUpperLeg/RightLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 45f), new Keyframe(0.55f, 52f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -125f), new Keyframe(0.55f, -85f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -110f), new Keyframe(0.55f, -75f));
            return c;
        }

        private static AnimationClip CreateRollClip()
        {
            AnimationClip c = MakeClip("Roll.anim", false);
            // Low compact forward tuck + full 360° roll!
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.92f), new Keyframe(0.08f, 0.42f), new Keyframe(0.55f, 0.42f), new Keyframe(0.68f, 0.92f));
            SetCurve(c, "Rig/Hips", "localEulerAnglesRaw.x",
                new Keyframe(0f, 0f), new Keyframe(0.64f, 360f), new Keyframe(0.68f, 360f));
            SetCurve(c, "Rig/Hips/Spine", "localEulerAnglesRaw.x",
                new Keyframe(0f, 52f), new Keyframe(0.55f, 52f), new Keyframe(0.68f, 16f));
            SetCurve(c, "Rig/Hips/LeftUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, -95f), new Keyframe(0.55f, -95f), new Keyframe(0.68f, -25f));
            SetCurve(c, "Rig/Hips/RightUpperLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, -95f), new Keyframe(0.55f, -95f), new Keyframe(0.68f, 25f));
            SetCurve(c, "Rig/Hips/LeftUpperLeg/LeftLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 110f), new Keyframe(0.55f, 110f), new Keyframe(0.68f, 25f));
            SetCurve(c, "Rig/Hips/RightUpperLeg/RightLowerLeg", "localEulerAnglesRaw.x",
                new Keyframe(0f, 110f), new Keyframe(0.55f, 110f), new Keyframe(0.68f, 25f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -55f), new Keyframe(0.68f, 0f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.x",
                new Keyframe(0f, -55f), new Keyframe(0.68f, 0f));
            return c;
        }

        private static AnimationClip CreateHitClip()
        {
            AnimationClip c = MakeClip("Hit.anim", false);
            SetCurve(c, "Rig/Hips", "m_LocalPosition.y",
                new Keyframe(0f, 0.94f), new Keyframe(0.2f, 0.65f), new Keyframe(0.45f, 0.42f));
            SetCurve(c, "Rig/Hips", "localEulerAnglesRaw.x",
                new Keyframe(0f, 0f), new Keyframe(0.2f, -35f), new Keyframe(0.45f, -72f));
            SetCurve(c, "Rig/Hips/Spine/LeftUpperArm", "localEulerAnglesRaw.z",
                new Keyframe(0f, 0f), new Keyframe(0.25f, 65f));
            SetCurve(c, "Rig/Hips/Spine/RightUpperArm", "localEulerAnglesRaw.z",
                new Keyframe(0f, 0f), new Keyframe(0.25f, -65f));
            SetCurve(c, "Rig/Hips/Spine/Head", "localEulerAnglesRaw.x",
                new Keyframe(0f, 0f), new Keyframe(0.25f, -25f));
            return c;
        }

        #endregion

        #region Post-Processing

        private static VolumeProfile CreatePostProcessProfile()
        {
            string path = SettingsDir + "/SubwayPostProcess.asset";
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            Tonemapping tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(0.36f);
            bloom.scatter.Override(0.65f);

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.contrast.Override(8f);
            ca.saturation.Override(12f);

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.42f);

            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static void EnsureUrpHdrEnabled()
        {
            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset != null)
                {
                    asset.supportsHDR = true;
                    asset.shadowDistance = 65f;
                    EditorUtility.SetDirty(asset);
                }
            }
        }

        #endregion

        #region Prefabs

        private static PrefabSet CreateAllPrefabs(MaterialSet mats, AnimatorController playerController)
        {
            PrefabSet p = new PrefabSet();
            p.coinVfx      = SavePrefab(BuildCoinVfxGO(mats), "CoinPickupVFX");
            p.coin         = SavePrefab(BuildCoinGO(mats, p.coinVfx), "Coin");
            p.lowBarrier   = SavePrefab(BuildLowBarrierGO(mats), "Obstacle_LowBarrier");
            p.highBarrier  = SavePrefab(BuildHighBarrierGO(mats), "Obstacle_HighBarrier");
            p.trainBlue    = SavePrefab(BuildTrainGO("Train_Blue", mats.trainBlue, mats, false), "Train_Blue");
            p.trainGreen   = SavePrefab(BuildTrainGO("Train_Green", mats.trainGreen, mats, false), "Train_Green");
            p.trainRed     = SavePrefab(BuildTrainGO("Train_Red", mats.trainRed, mats, false), "Train_Red");
            p.trainRamp    = SavePrefab(BuildTrainGO("Train_Ramp", mats.trainBlue, mats, true), "Train_Ramp");
            p.tunnelChunk  = SavePrefab(BuildTunnelChunkGO(mats), "TunnelChunk");
            p.player       = SavePrefab(BuildPlayerGO(mats, playerController), "Player");
            return p;
        }

        private static GameObject SavePrefab(GameObject go, string name)
        {
            string path = PrefabsDir + "/" + name + ".prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Vector3? localRot = null, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localRot.HasValue)
                go.transform.localEulerAngles = localRot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject BuildCoinVfxGO(MaterialSet mats)
        {
            GameObject root = new GameObject("CoinPickupVFX");
            ParticleSystem ps = root.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = SubwayPalette.CoinGold;
            main.gravityModifier = 0.6f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.22f;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var psr = root.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mats.particleGold;
            return root;
        }

        private static GameObject BuildCoinGO(MaterialSet mats, GameObject vfxPrefab)
        {
            GameObject root = new GameObject("Coin");
            SphereCollider trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.62f;

            // Main upright gold disc
            CreatePart("Disc", PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.68f, 0.08f, 0.68f), mats.coinGold, new Vector3(90f, 0f, 0f));
            // Beveled darker gold inner ring
            CreatePart("InnerRim", PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.52f, 0.095f, 0.52f), mats.coinRim, new Vector3(90f, 0f, 0f));
            // Raised diamond emblem on both faces
            CreatePart("Emblem", PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.24f, 0.24f, 0.20f), mats.coinGold, new Vector3(0f, 0f, 45f));

            CoinItem ci = root.AddComponent<CoinItem>();
            SerializedObject so = new SerializedObject(ci);
            so.FindProperty("pickupVfxPrefab").objectReferenceValue = vfxPrefab;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        private static GameObject BuildLowBarrierGO(MaterialSet mats)
        {
            GameObject root = new GameObject("Obstacle_LowBarrier");
            SubwayObstacle obs = root.AddComponent<SubwayObstacle>();
            obs.kind = ObstacleKind.LowBarrier;

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.52f, 0f);
            col.size = new Vector3(2.15f, 1.04f, 0.46f);

            // Sturdy steel feet & legs
            CreatePart("LeftFoot", PrimitiveType.Cube, root.transform, new Vector3(-0.92f, 0.08f, 0f), new Vector3(0.24f, 0.16f, 0.72f), mats.darkMetal);
            CreatePart("RightFoot", PrimitiveType.Cube, root.transform, new Vector3(0.92f, 0.08f, 0f), new Vector3(0.24f, 0.16f, 0.72f), mats.darkMetal);
            CreatePart("LeftPost", PrimitiveType.Cube, root.transform, new Vector3(-0.92f, 0.52f, 0f), new Vector3(0.14f, 0.96f, 0.14f), mats.trainTrim);
            CreatePart("RightPost", PrimitiveType.Cube, root.transform, new Vector3(0.92f, 0.52f, 0f), new Vector3(0.14f, 0.96f, 0.14f), mats.trainTrim);

            // Red/white striped hurdle bar
            CreatePart("TopBar", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.80f, 0f), new Vector3(2.16f, 0.42f, 0.18f), mats.barrierStripes);
            CreatePart("LowBar", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.34f, 0f), new Vector3(1.96f, 0.16f, 0.12f), mats.barrierRed);

            // Two warning beacon lamps
            CreatePart("LeftBeacon", PrimitiveType.Sphere, root.transform, new Vector3(-0.92f, 1.06f, 0f), Vector3.one * 0.18f, mats.lightWarmEmissive);
            CreatePart("RightBeacon", PrimitiveType.Sphere, root.transform, new Vector3(0.92f, 1.06f, 0f), Vector3.one * 0.18f, mats.lightWarmEmissive);

            return root;
        }

        private static GameObject BuildHighBarrierGO(MaterialSet mats)
        {
            GameObject root = new GameObject("Obstacle_HighBarrier");
            SubwayObstacle obs = root.AddComponent<SubwayObstacle>();
            obs.kind = ObstacleKind.HighBarrier;

            // High collider ONLY above rolling height (clearance 1.25m under!)
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.98f, 0f);
            col.size = new Vector3(2.1f, 1.44f, 0.46f);

            // Side vertical gantry columns (outside lane hit area)
            CreatePart("LeftPillar", PrimitiveType.Cube, root.transform, new Vector3(-1.14f, 1.6f, 0f), new Vector3(0.18f, 3.2f, 0.22f), mats.darkMetal);
            CreatePart("RightPillar", PrimitiveType.Cube, root.transform, new Vector3(1.14f, 1.6f, 0f), new Vector3(0.18f, 3.2f, 0.22f), mats.darkMetal);
            CreatePart("LeftBase", PrimitiveType.Cube, root.transform, new Vector3(-1.14f, 0.1f, 0f), new Vector3(0.32f, 0.2f, 0.42f), mats.safetyYellow);
            CreatePart("RightBase", PrimitiveType.Cube, root.transform, new Vector3(1.14f, 0.1f, 0f), new Vector3(0.32f, 0.2f, 0.42f), mats.safetyYellow);

            // Wide overhead hazard signboard (bottom sits cleanly at y=1.25m so Roll slides smoothly underneath!)
            CreatePart("OverheadBoard", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.98f, 0f), new Vector3(2.38f, 1.42f, 0.22f), mats.hazardStripes);
            CreatePart("BoardTrimTop", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.74f, 0f), new Vector3(2.52f, 0.14f, 0.28f), mats.darkMetal);
            CreatePart("BoardTrimBottom", PrimitiveType.Cube, root.transform, new Vector3(0f, 1.26f, 0f), new Vector3(2.46f, 0.10f, 0.28f), mats.safetyYellow);
            CreatePart("BeaconCenter", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.92f, -0.06f), new Vector3(0.75f, 0.18f, 0.16f), mats.taillightEmissive);

            return root;
        }

        private static GameObject BuildTrainGO(string name, Material bodyMat, MaterialSet mats, bool includeRamp)
        {
            GameObject root = new GameObject(name);
            SubwayObstacle obs = root.AddComponent<SubwayObstacle>();
            obs.kind = ObstacleKind.Train;

            const float length = 11.2f;
            const float width = 2.26f;
            const float bodyBottom = 0.56f;
            const float bodyHeight = 2.66f;
            const float roofY = bodyBottom + bodyHeight; // 3.22f

            // Solid train body collider
            BoxCollider bodyCol = root.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, roofY * 0.5f, 0f);
            bodyCol.size = new Vector3(width, roofY, length);

            // Undercarriage chassis + bogies + wheels
            CreatePart("Chassis", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.38f, 0f), new Vector3(1.88f, 0.38f, length - 0.6f), mats.trainUnderbody);
            float[] wheelZ = { -4.1f, -2.9f, 2.9f, 4.1f };
            foreach (float wz in wheelZ)
            {
                CreatePart("WheelL", PrimitiveType.Cylinder, root.transform, new Vector3(-0.78f, 0.30f, wz), new Vector3(0.56f, 0.12f, 0.56f), mats.railSteel, new Vector3(0f, 0f, 90f));
                CreatePart("WheelR", PrimitiveType.Cylinder, root.transform, new Vector3(0.78f, 0.30f, wz), new Vector3(0.56f, 0.12f, 0.56f), mats.railSteel, new Vector3(0f, 0f, 90f));
            }

            // Main painted carriage body
            CreatePart("Body", PrimitiveType.Cube, root.transform, new Vector3(0f, bodyBottom + bodyHeight * 0.5f, 0f), new Vector3(width, bodyHeight, length), bodyMat);
            // Roof slab + metallic trim + 2 AC units
            CreatePart("Roof", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.08f, 0f), new Vector3(width - 0.16f, 0.18f, length - 0.1f), mats.trainTrim);
            CreatePart("ACUnit_Front", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.24f, -2.6f), new Vector3(1.38f, 0.20f, 2.0f), mats.darkMetal);
            CreatePart("ACUnit_Rear", PrimitiveType.Cube, root.transform, new Vector3(0f, roofY + 0.24f, 2.6f), new Vector3(1.38f, 0.20f, 2.0f), mats.darkMetal);

            // Side passenger windows
            float[] winZ = { -3.5f, -1.75f, 0f, 1.75f, 3.5f };
            foreach (float wz in winZ)
            {
                CreatePart("WinL", PrimitiveType.Cube, root.transform, new Vector3(-width * 0.5f - 0.01f, 2.15f, wz), new Vector3(0.05f, 0.92f, 1.25f), mats.trainWindow);
                CreatePart("WinR", PrimitiveType.Cube, root.transform, new Vector3(width * 0.5f + 0.01f, 2.15f, wz), new Vector3(0.05f, 0.92f, 1.25f), mats.trainWindow);
            }

            // Front facing player (-Z)
            float frontZ = -length * 0.5f - 0.02f;
            CreatePart("FrontWindshield", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.18f, frontZ), new Vector3(1.88f, 1.04f, 0.06f), mats.trainWindow);
            CreatePart("DestinationBoard", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.92f, frontZ), new Vector3(1.22f, 0.26f, 0.07f), mats.lightWarmEmissive);
            CreatePart("HeadlightL", PrimitiveType.Sphere, root.transform, new Vector3(-0.72f, 1.02f, frontZ - 0.02f), new Vector3(0.32f, 0.26f, 0.14f), mats.headlightEmissive);
            CreatePart("HeadlightR", PrimitiveType.Sphere, root.transform, new Vector3(0.72f, 1.02f, frontZ - 0.02f), new Vector3(0.32f, 0.26f, 0.14f), mats.headlightEmissive);
            CreatePart("BumperFront", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.62f, frontZ - 0.08f), new Vector3(2.2f, 0.26f, 0.22f), mats.safetyYellow);

            // Rear facing away (+Z)
            float rearZ = length * 0.5f + 0.02f;
            CreatePart("RearWindshield", PrimitiveType.Cube, root.transform, new Vector3(0f, 2.18f, rearZ), new Vector3(1.82f, 0.98f, 0.06f), mats.trainWindow);
            CreatePart("TaillightL", PrimitiveType.Cube, root.transform, new Vector3(-0.78f, 1.02f, rearZ), new Vector3(0.28f, 0.18f, 0.08f), mats.taillightEmissive);
            CreatePart("TaillightR", PrimitiveType.Cube, root.transform, new Vector3(0.78f, 1.02f, rearZ), new Vector3(0.28f, 0.18f, 0.08f), mats.taillightEmissive);

            if (includeRamp)
            {
                // Wide yellow/black climbable ramp attached to front (-Z)
                GameObject rampHolder = new GameObject("ClimbRamp");
                rampHolder.transform.SetParent(root.transform, false);
                rampHolder.transform.localPosition = new Vector3(0f, 1.56f, -length * 0.5f - 2.35f);
                rampHolder.transform.localEulerAngles = new Vector3(-31f, 0f, 0f);
                SubwayObstacle rampObs = rampHolder.AddComponent<SubwayObstacle>();
                rampObs.kind = ObstacleKind.Ramp;

                GameObject deck = CreatePart("RampDeck", PrimitiveType.Cube, rampHolder.transform, Vector3.zero, new Vector3(2.1f, 0.22f, 6.2f), mats.hazardStripes, null, true);
                deck.AddComponent<SubwayObstacle>().kind = ObstacleKind.Ramp;
                CreatePart("RampRailL", PrimitiveType.Cube, rampHolder.transform, new Vector3(-1.02f, 0.28f, 0f), new Vector3(0.10f, 0.36f, 6.2f), mats.safetyYellow);
                CreatePart("RampRailR", PrimitiveType.Cube, rampHolder.transform, new Vector3(1.02f, 0.28f, 0f), new Vector3(0.10f, 0.36f, 6.2f), mats.safetyYellow);
            }

            return root;
        }

        private static GameObject BuildTunnelChunkGO(MaterialSet mats)
        {
            GameObject root = new GameObject("TunnelChunk");
            TunnelChunk tc = root.AddComponent<TunnelChunk>();
            tc.chunkLength = ChunkLength;

            GameObject dyn = new GameObject("DynamicContent");
            dyn.transform.SetParent(root.transform, false);
            tc.dynamicContainer = dyn.transform;

            float halfL = ChunkLength * 0.5f;

            // Ballast floor with collider
            CreatePart("Floor_Ballast", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.25f, halfL), new Vector3(11.6f, 0.5f, ChunkLength), mats.ballast, null, true);

            // Side raised subway platforms + bright yellow safety edge stripes
            CreatePart("Platform_Left", PrimitiveType.Cube, root.transform, new Vector3(-5.6f, 0.45f, halfL), new Vector3(2.0f, 0.9f, ChunkLength), mats.platform, null, true);
            CreatePart("Platform_Right", PrimitiveType.Cube, root.transform, new Vector3(5.6f, 0.45f, halfL), new Vector3(2.0f, 0.9f, ChunkLength), mats.platform, null, true);
            CreatePart("SafetyLine_Left", PrimitiveType.Cube, root.transform, new Vector3(-4.68f, 0.91f, halfL), new Vector3(0.22f, 0.04f, ChunkLength), mats.safetyYellow);
            CreatePart("SafetyLine_Right", PrimitiveType.Cube, root.transform, new Vector3(4.68f, 0.91f, halfL), new Vector3(0.22f, 0.04f, ChunkLength), mats.safetyYellow);

            // 3 Distinct Railway Tracks ("Rails / Raies") with steel rails + wooden sleepers
            for (int lane = 0; lane < 3; lane++)
            {
                float lx = (lane - 1) * LaneDistance;
                CreatePart($"Rail_{lane}_L", PrimitiveType.Cube, root.transform, new Vector3(lx - 0.68f, 0.06f, halfL), new Vector3(0.11f, 0.12f, ChunkLength), mats.railSteel);
                CreatePart($"Rail_{lane}_R", PrimitiveType.Cube, root.transform, new Vector3(lx + 0.68f, 0.06f, halfL), new Vector3(0.11f, 0.12f, ChunkLength), mats.railSteel);

                for (float z = 0.7f; z < ChunkLength; z += 1.2f)
                {
                    CreatePart("Sleeper", PrimitiveType.Cube, root.transform, new Vector3(lx, 0.02f, z), new Vector3(1.82f, 0.05f, 0.24f), mats.railSleeper);
                }
            }

            // Outer concrete tunnel walls
            CreatePart("Wall_Left", PrimitiveType.Cube, root.transform, new Vector3(-6.75f, 3.8f, halfL), new Vector3(0.55f, 7.6f, ChunkLength), mats.wall, null, true);
            CreatePart("Wall_Right", PrimitiveType.Cube, root.transform, new Vector3(6.75f, 3.8f, halfL), new Vector3(0.55f, 7.6f, ChunkLength), mats.wall, null, true);

            // Ceiling + beveled upper corners (gives arched underground tunnel silhouette!)
            CreatePart("Ceiling", PrimitiveType.Cube, root.transform, new Vector3(0f, 7.45f, halfL), new Vector3(14.0f, 0.6f, ChunkLength), mats.ceiling);
            CreatePart("ArchCorner_L", PrimitiveType.Cube, root.transform, new Vector3(-5.7f, 6.6f, halfL), new Vector3(2.8f, 0.5f, ChunkLength), mats.wallDark, new Vector3(0f, 0f, 34f));
            CreatePart("ArchCorner_R", PrimitiveType.Cube, root.transform, new Vector3(5.7f, 6.6f, halfL), new Vector3(2.8f, 0.5f, ChunkLength), mats.wallDark, new Vector3(0f, 0f, -34f));

            // Heavy steel tunnel support ribs + overhead LED light fixtures every 7.5m
            Material[] posters = { mats.posterCyan, mats.posterOrange, mats.posterMagenta };
            int ribIdx = 0;
            for (float z = 3.75f; z < ChunkLength; z += 7.5f)
            {
                CreatePart("Rib_ColL", PrimitiveType.Cube, root.transform, new Vector3(-6.35f, 3.6f, z), new Vector3(0.38f, 7.2f, 0.52f), mats.ceiling);
                CreatePart("Rib_ColR", PrimitiveType.Cube, root.transform, new Vector3(6.35f, 3.6f, z), new Vector3(0.38f, 7.2f, 0.52f), mats.ceiling);
                CreatePart("Rib_Top", PrimitiveType.Cube, root.transform, new Vector3(0f, 7.05f, z), new Vector3(13.2f, 0.42f, 0.55f), mats.ceiling);

                // Overhead glowing strip light fixture
                bool isWarm = ribIdx % 2 == 0;
                CreatePart("LightFixture", PrimitiveType.Cube, root.transform, new Vector3(0f, 6.74f, z), new Vector3(3.8f, 0.14f, 0.34f), mats.darkMetal);
                CreatePart("LightStrip", PrimitiveType.Cube, root.transform, new Vector3(0f, 6.64f, z), new Vector3(3.5f, 0.08f, 0.22f), isWarm ? mats.lightWarmEmissive : mats.lightCoolEmissive);

                // Real point light every other rib to illuminate trains & rails without killing FPS
                if (isWarm)
                {
                    GameObject pt = new GameObject("TunnelLight");
                    pt.transform.SetParent(root.transform, false);
                    pt.transform.localPosition = new Vector3(0f, 6.0f, z);
                    Light l = pt.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = SubwayPalette.LightWarm;
                    l.intensity = 18f;
                    l.range = 19f;
                    l.shadows = LightShadows.None;
                }

                // Urban subway poster on wall between ribs
                if (ribIdx == 1 || ribIdx == 3)
                {
                    Material pm = posters[(ribIdx + 0) % posters.Length];
                    Material pm2 = posters[(ribIdx + 1) % posters.Length];
                    CreatePart("PosterL", PrimitiveType.Cube, root.transform, new Vector3(-6.45f, 3.0f, z + 3.4f), new Vector3(0.06f, 2.2f, 3.2f), pm);
                    CreatePart("PosterR", PrimitiveType.Cube, root.transform, new Vector3(6.45f, 3.0f, z + 3.4f), new Vector3(0.06f, 2.2f, 3.2f), pm2);
                }

                ribIdx++;
            }

            // Continuous wall utility conduits / pipes
            CreatePart("Pipe_L1", PrimitiveType.Cylinder, root.transform, new Vector3(-6.28f, 5.25f, halfL), new Vector3(0.16f, halfL, 0.16f), mats.trainTrim, new Vector3(90f, 0f, 0f));
            CreatePart("Pipe_R1", PrimitiveType.Cylinder, root.transform, new Vector3(6.28f, 5.25f, halfL), new Vector3(0.16f, halfL, 0.16f), mats.trainTrim, new Vector3(90f, 0f, 0f));
            CreatePart("Pipe_L2", PrimitiveType.Cylinder, root.transform, new Vector3(-6.28f, 4.92f, halfL), new Vector3(0.12f, halfL, 0.12f), mats.safetyYellow, new Vector3(90f, 0f, 0f));

            return root;
        }

        private static GameObject BuildPlayerGO(MaterialSet mats, AnimatorController controller)
        {
            GameObject root = new GameObject("Player");
            root.tag = "Player";

            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.radius = 0.34f;
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 52f;

            // Visual root holds the Animator so bone paths match AnimationClips cleanly
            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            Animator anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;

            // Rig hierarchy
            Transform rig = new GameObject("Rig").transform;
            rig.SetParent(visual.transform, false);

            Transform hips = new GameObject("Hips").transform;
            hips.SetParent(rig, false);
            hips.localPosition = new Vector3(0f, 0.94f, 0f);
            CreatePart("Pelvis", PrimitiveType.Cube, hips, Vector3.zero, new Vector3(0.40f, 0.18f, 0.26f), mats.playerPants);

            // Spine & Torso (Hoodie + White shirt + sporty backpack!)
            Transform spine = new GameObject("Spine").transform;
            spine.SetParent(hips, false);
            spine.localPosition = new Vector3(0f, 0.12f, 0f);
            CreatePart("TorsoJacket", PrimitiveType.Cube, spine, new Vector3(0f, 0.28f, 0f), new Vector3(0.48f, 0.56f, 0.28f), mats.playerJacket);
            CreatePart("ShirtFront", PrimitiveType.Cube, spine, new Vector3(0f, 0.28f, 0.13f), new Vector3(0.18f, 0.50f, 0.05f), mats.playerShirt);
            CreatePart("Backpack", PrimitiveType.Cube, spine, new Vector3(0f, 0.29f, -0.20f), new Vector3(0.36f, 0.42f, 0.18f), mats.playerPants);
            CreatePart("BackpackStripe", PrimitiveType.Cube, spine, new Vector3(0f, 0.34f, -0.295f), new Vector3(0.32f, 0.09f, 0.03f), mats.playerCyan);

            // Head & Cap
            Transform head = new GameObject("Head").transform;
            head.SetParent(spine, false);
            head.localPosition = new Vector3(0f, 0.62f, 0f);
            CreatePart("Skull", PrimitiveType.Sphere, head, new Vector3(0f, 0.16f, 0f), new Vector3(0.32f, 0.34f, 0.32f), mats.playerSkin);
            CreatePart("Hair", PrimitiveType.Sphere, head, new Vector3(0f, 0.20f, -0.04f), new Vector3(0.33f, 0.28f, 0.30f), mats.playerHair);
            CreatePart("CapCrown", PrimitiveType.Cylinder, head, new Vector3(0f, 0.29f, -0.01f), new Vector3(0.33f, 0.08f, 0.33f), mats.playerPants);
            CreatePart("CapBrim", PrimitiveType.Cube, head, new Vector3(0f, 0.26f, -0.20f), new Vector3(0.24f, 0.03f, 0.18f), mats.playerCyan);
            CreatePart("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.07f, 0.17f, 0.145f), Vector3.one * 0.04f, mats.darkMetal);
            CreatePart("EyeR", PrimitiveType.Sphere, head, new Vector3(0.07f, 0.17f, 0.145f), Vector3.one * 0.04f, mats.darkMetal);

            // Arms
            BuildArm(spine, "Left", -0.32f, mats);
            BuildArm(spine, "Right", 0.32f, mats);

            // Legs
            BuildLeg(hips, "Left", -0.14f, mats);
            BuildLeg(hips, "Right", 0.14f, mats);

            // Foot dust particle emitter
            GameObject dustGO = new GameObject("RunDust");
            dustGO.transform.SetParent(root.transform, false);
            dustGO.transform.localPosition = new Vector3(0f, 0.08f, -0.2f);
            ParticleSystem ps = dustGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = new Color(0.75f, 0.78f, 0.85f, 0.4f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 16f;
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 0f));
            dustGO.GetComponent<ParticleSystemRenderer>().sharedMaterial = mats.particleDust;

            PlayerController pc = root.AddComponent<PlayerController>();
            SerializedObject so = new SerializedObject(pc);
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("visualRoot").objectReferenceValue = visual.transform;
            so.FindProperty("runDustParticles").objectReferenceValue = ps;
            so.ApplyModifiedPropertiesWithoutUndo();

            return root;
        }

        private static void BuildArm(Transform spine, string side, float xOffset, MaterialSet mats)
        {
            Transform upper = new GameObject(side + "UpperArm").transform;
            upper.SetParent(spine, false);
            upper.localPosition = new Vector3(xOffset, 0.48f, 0f);
            CreatePart("Sleeve", PrimitiveType.Capsule, upper, new Vector3(0f, -0.15f, 0f), new Vector3(0.15f, 0.18f, 0.15f), mats.playerJacket);

            Transform lower = new GameObject(side + "LowerArm").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(0f, -0.30f, 0f);
            CreatePart("Forearm", PrimitiveType.Capsule, lower, new Vector3(0f, -0.14f, 0f), new Vector3(0.12f, 0.16f, 0.12f), mats.playerSkin);
            CreatePart("Hand", PrimitiveType.Sphere, lower, new Vector3(0f, -0.29f, 0f), Vector3.one * 0.11f, mats.playerSkin);
        }

        private static void BuildLeg(Transform hips, string side, float xOffset, MaterialSet mats)
        {
            Transform upper = new GameObject(side + "UpperLeg").transform;
            upper.SetParent(hips, false);
            upper.localPosition = new Vector3(xOffset, -0.05f, 0f);
            CreatePart("Thigh", PrimitiveType.Capsule, upper, new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.24f, 0.17f), mats.playerPants);

            Transform lower = new GameObject(side + "LowerLeg").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(0f, -0.44f, 0f);
            CreatePart("Calf", PrimitiveType.Capsule, lower, new Vector3(0f, -0.20f, 0f), new Vector3(0.14f, 0.22f, 0.14f), mats.playerPants);
            CreatePart("Shoe", PrimitiveType.Cube, lower, new Vector3(0f, -0.42f, 0.08f), new Vector3(0.17f, 0.12f, 0.31f), mats.playerShoes);
            CreatePart("ShoeSole", PrimitiveType.Cube, lower, new Vector3(0f, -0.48f, 0.08f), new Vector3(0.18f, 0.04f, 0.32f), mats.playerCyan);
        }

        #endregion

        #region Scenes

        private static void SetupLightingAndVolume(VolumeProfile postProfile)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = SubwayPalette.DeepFog;
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = SubwayPalette.LightCool * 0.55f;
            RenderSettings.ambientEquatorColor = SubwayPalette.TunnelWall * 0.55f;
            RenderSettings.ambientGroundColor = SubwayPalette.BallastFloor * 0.45f;

            // Directional rim/fill light angled through the tunnel
            GameObject lightGO = new GameObject("Directional Light");
            Light dl = lightGO.AddComponent<Light>();
            dl.type = LightType.Directional;
            dl.color = SubwayPalette.LightWarm;
            dl.intensity = 1.05f;
            dl.shadows = LightShadows.Soft;
            lightGO.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            // Global post-processing Volume
            GameObject volGO = new GameObject("Global Volume");
            Volume vol = volGO.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = postProfile;
        }

        private static void EnsureAudioManager(AudioSet audio)
        {
            GameObject amGO = new GameObject("AudioManager");
            AudioManager am = amGO.AddComponent<AudioManager>();
            am.coinPickupClip = audio.coin;
            am.jumpClip = audio.jump;
            am.rollClip = audio.roll;
            am.laneSwitchClip = audio.laneSwitch;
            am.crashClip = audio.crash;
            am.buttonClickClip = audio.click;
            am.musicLoopClip = audio.music;
        }

        private static void EnsureEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static void BuildMainMenuScene(MaterialSet mats, AudioSet audio, PrefabSet prefabs, VolumeProfile postProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndVolume(postProfile);
            EnsureAudioManager(audio);
            EnsureEventSystem();

            // Live 3D Subway backdrop (4 chunks + showcase trains & coins!)
            GameObject backdrop = new GameObject("MenuBackdrop");
            for (int i = 0; i < 4; i++)
            {
                GameObject chunk = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.tunnelChunk, backdrop.transform);
                chunk.transform.position = new Vector3(0f, 0f, i * ChunkLength - 10f);
            }
            GameObject t1 = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.trainBlue, backdrop.transform);
            t1.transform.position = new Vector3(-LaneDistance, 0f, 22f);
            GameObject t2 = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.trainRed, backdrop.transform);
            t2.transform.position = new Vector3(LaneDistance, 0f, 38f);
            GameObject t3 = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.trainGreen, backdrop.transform);
            t3.transform.position = new Vector3(-LaneDistance, 0f, 62f);

            for (int i = 0; i < 12; i++)
            {
                GameObject coin = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.coin, backdrop.transform);
                coin.transform.position = new Vector3(0f, 1.0f, 6f + i * 3.5f);
            }

            // Camera with smooth flythrough + post-processing ON
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            Camera cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SubwayPalette.DeepFog;
            cam.fieldOfView = 60f;
            var uac = camGO.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            camGO.AddComponent<AudioListener>();
            camGO.transform.position = new Vector3(0f, 3.2f, -2f);
            camGO.AddComponent<MenuBackdropCamera>();

            // Build Main Menu Canvas (Play, Instructions, Exit)
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Canvas canvas = CreateCanvas("MainMenuCanvas");
            MainMenuController menu = canvas.gameObject.AddComponent<MainMenuController>();

            // Subtle dark vignette scrim on left/center for crisp readability
            Image scrim = CreatePanel("BackdropTint", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.08f, 0.13f, 0.48f));
            scrim.raycastTarget = false;

            // Top-right Stats pills + Sound toggle
            Text bestVal, totalCoinsVal;
            CreateStatPill(canvas.transform, "BestPill", new Vector2(-190f, -42f), "BEST SCORE", "0", SubwayPalette.CoinGold, font, out bestVal);
            CreateStatPill(canvas.transform, "CoinsPill", new Vector2(-390f, -42f), "TOTAL COINS", "0", SubwayPalette.PlayerAccentCyan, font, out totalCoinsVal);
            Button muteBtn = CreateButton(canvas.transform, "MuteButton", "SOUND: ON", new Vector2(-95f, -104f), new Vector2(145f, 38f), SubwayPalette.UiCard, font, 14, new Vector2(1f, 1f), new Vector2(1f, 1f));

            // Title block
            Text title = CreateText("Title", canvas.transform, "SUBWAY RUNNER 3D", font, 68, FontStyle.Bold, SubwayPalette.CoinGold, TextAnchor.MiddleCenter);
            SetRect(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 215f), new Vector2(960f, 92f));
            AddShadow(title.gameObject, new Vector2(3f, -3f));

            Text subtitle = CreateText("Subtitle", canvas.transform, "DODGE TRAINS  •  JUMP & ROLL  •  COLLECT GOLD COINS", font, 20, FontStyle.Bold, SubwayPalette.UiTextPrimary, TextAnchor.MiddleCenter);
            SetRect(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 152f), new Vector2(820f, 36f));

            // Main buttons container (Play, Instructions, Exit — exact 3 requested rubriques!)
            GameObject btnPanel = new GameObject("MainButtonsPanel", typeof(RectTransform));
            btnPanel.transform.SetParent(canvas.transform, false);
            SetRect((RectTransform)btnPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(400f, 270f));

            Button playBtn = CreateButton(btnPanel.transform, "PlayButton", "PLAY", new Vector2(0f, 76f), new Vector2(340f, 68f), SubwayPalette.UiPlayGreen, font, 28);
            Button instBtn = CreateButton(btnPanel.transform, "InstructionsButton", "INSTRUCTIONS", new Vector2(0f, -8f), new Vector2(340f, 62f), SubwayPalette.UiInfoBlue, font, 23);
            Button exitBtn = CreateButton(btnPanel.transform, "ExitButton", "EXIT", new Vector2(0f, -88f), new Vector2(340f, 62f), SubwayPalette.UiExitRed, font, 23);

            // Instructions modal panel
            GameObject instPanel = CreatePanel("InstructionsPanel", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(680f, 390f), SubwayPalette.UiPanelDark).gameObject;
            Text instTitle = CreateText("InstTitle", instPanel.transform, "HOW TO PLAY", font, 34, FontStyle.Bold, SubwayPalette.CoinGold, TextAnchor.MiddleCenter);
            SetRect(instTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(560f, 52f));

            string body =
                "•  LEFT / RIGHT  (or A / D / Swipe)  —  Switch rail lanes\n\n" +
                "•  UP / W / SPACE  (or Swipe Up)  —  Jump over red barriers\n\n" +
                "•  DOWN / S / CTRL  (or Swipe Down)  —  Roll under yellow gantries\n\n" +
                "•  ESC / P  —  Pause the game\n\n" +
                "Collect gold coins, climb yellow train ramps for bonus lines,\n" +
                "and survive as long as you can as the speed ramps up!";
            Text instBody = CreateText("InstBody", instPanel.transform, body, font, 19, FontStyle.Normal, SubwayPalette.UiTextPrimary, TextAnchor.MiddleLeft);
            SetRect(instBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(580f, 220f));

            Button backBtn = CreateButton(instPanel.transform, "BackButton", "BACK", new Vector2(0f, -145f), new Vector2(220f, 50f), SubwayPalette.UiInfoBlue, font, 20);
            instPanel.SetActive(false);

            // Wire references
            menu.mainButtonsPanel = btnPanel;
            menu.instructionsPanel = instPanel;
            menu.bestScoreText = bestVal;
            menu.totalCoinsText = totalCoinsVal;
            menu.muteLabel = muteBtn.GetComponentInChildren<Text>();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(playBtn.onClick, menu.OnPlayClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(instBtn.onClick, menu.OnInstructionsClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(exitBtn.onClick, menu.OnExitClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(backBtn.onClick, menu.OnBackFromInstructionsClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(muteBtn.onClick, menu.OnMuteClicked);

            EditorSceneManager.SaveScene(scene, ScenesDir + "/MainMenu.unity");
        }

        private static void BuildGameScene(MaterialSet mats, AudioSet audio, PrefabSet prefabs, VolumeProfile postProfile)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndVolume(postProfile);
            EnsureAudioManager(audio);
            EnsureEventSystem();

            // Player
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.player);
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            PlayerController pc = player.GetComponent<PlayerController>();

            // Camera with CameraFollow + post-processing ON
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            Camera cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SubwayPalette.DeepFog;
            cam.fieldOfView = 60f;
            var uac = camGO.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            camGO.AddComponent<AudioListener>();
            camGO.transform.position = new Vector3(0f, 4.9f, -7.8f);
            CameraFollow cf = camGO.AddComponent<CameraFollow>();
            SerializedObject cfSo = new SerializedObject(cf);
            cfSo.FindProperty("target").objectReferenceValue = player.transform;
            cfSo.ApplyModifiedPropertiesWithoutUndo();

            // TunnelManager (endless tunnel + unlimited coins + obstacles)
            GameObject tmGO = new GameObject("TunnelManager");
            TunnelManager tm = tmGO.AddComponent<TunnelManager>();
            SerializedObject tmSo = new SerializedObject(tm);
            tmSo.FindProperty("player").objectReferenceValue = player.transform;
            tmSo.FindProperty("chunkPrefab").objectReferenceValue = prefabs.tunnelChunk.GetComponent<TunnelChunk>();
            tmSo.FindProperty("coinPrefab").objectReferenceValue = prefabs.coin;
            tmSo.FindProperty("lowBarrierPrefab").objectReferenceValue = prefabs.lowBarrier;
            tmSo.FindProperty("highBarrierPrefab").objectReferenceValue = prefabs.highBarrier;
            tmSo.FindProperty("trainWithRampPrefab").objectReferenceValue = prefabs.trainRamp;
            SerializedProperty arr = tmSo.FindProperty("trainPrefabs");
            arr.arraySize = 3;
            arr.GetArrayElementAtIndex(0).objectReferenceValue = prefabs.trainBlue;
            arr.GetArrayElementAtIndex(1).objectReferenceValue = prefabs.trainGreen;
            arr.GetArrayElementAtIndex(2).objectReferenceValue = prefabs.trainRed;
            tmSo.ApplyModifiedPropertiesWithoutUndo();

            // GameManager
            GameObject gmGO = new GameObject("GameManager");
            GameManager gm = gmGO.AddComponent<GameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("player").objectReferenceValue = pc;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            // HUD Canvas
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Canvas canvas = CreateCanvas("GameHUDCanvas");
            GameHUD hud = canvas.gameObject.AddComponent<GameHUD>();

            // Top-left Coin badge with gold icon circle + bounce target
            Image coinBadge = CreatePanel("CoinBadge", canvas.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(124f, -44f), new Vector2(190f, 56f), SubwayPalette.UiPanelDark);
            Image coinIcon = CreatePanel("CoinIcon", coinBadge.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(30f, 30f), SubwayPalette.CoinGold);
            coinIcon.raycastTarget = false;
            Text coinText = CreateText("CoinsText", coinBadge.transform, "0", font, 28, FontStyle.Bold, SubwayPalette.CoinGold, TextAnchor.MiddleLeft);
            SetRect(coinText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(118f, 0f), new Vector2(115f, 44f));

            // Top-center Score & Distance
            Image scoreBadge = CreatePanel("ScoreBadge", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(260f, 62f), SubwayPalette.UiPanelDark);
            Text scoreText = CreateText("ScoreText", scoreBadge.transform, "0", font, 32, FontStyle.Bold, SubwayPalette.UiTextPrimary, TextAnchor.MiddleCenter);
            SetRect(scoreText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(240f, 36f));
            Text distText = CreateText("DistanceText", scoreBadge.transform, "0 m", font, 14, FontStyle.Bold, SubwayPalette.UiTextMuted, TextAnchor.MiddleCenter);
            SetRect(distText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(180f, 20f));

            // Top-right Speed, Sound & Pause button
            Image speedBadge = CreatePanel("SpeedBadge", canvas.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-210f, -44f), new Vector2(124f, 48f), SubwayPalette.UiPanelDark);
            Text speedText = CreateText("SpeedText", speedBadge.transform, "43 km/h", font, 18, FontStyle.Bold, SubwayPalette.PlayerAccentCyan, TextAnchor.MiddleCenter);
            SetRect(speedText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112f, 36f));

            Button pauseBtn = CreateButton(canvas.transform, "PauseButton", "II", new Vector2(-86f, -44f), new Vector2(54f, 48f), SubwayPalette.UiCard, font, 20, new Vector2(1f, 1f), new Vector2(1f, 1f));
            Button muteHudBtn = CreateButton(canvas.transform, "MuteButton", "SOUND: ON", new Vector2(-115f, -100f), new Vector2(138f, 34f), SubwayPalette.UiCard, font, 13, new Vector2(1f, 1f), new Vector2(1f, 1f));

            // Fading Controls reminder at bottom
            Image hintBg = CreatePanel("ControlsHint", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(680f, 44f), SubwayPalette.UiPanelDark);
            CanvasGroup hintCG = hintBg.gameObject.AddComponent<CanvasGroup>();
            Text hintText = CreateText("HintText", hintBg.transform, "← / → (A / D): Lanes   •   ↑ / W / SPACE: Jump   •   ↓ / S: Roll   •   ESC: Pause", font, 16, FontStyle.Bold, SubwayPalette.UiTextPrimary, TextAnchor.MiddleCenter);
            SetRect(hintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 36f));

            // Pause Panel
            GameObject pausePanel = CreatePanel("PausePanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.1f, 0.68f)).gameObject;
            Image pauseCard = CreatePanel("PauseCard", pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 330f), SubwayPalette.UiPanelDark);
            Text pauseTitle = CreateText("PauseTitle", pauseCard.transform, "PAUSED", font, 38, FontStyle.Bold, SubwayPalette.CoinGold, TextAnchor.MiddleCenter);
            SetRect(pauseTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(320f, 52f));
            Button resumeBtn = CreateButton(pauseCard.transform, "ResumeButton", "RESUME", new Vector2(0f, 30f), new Vector2(280f, 54f), SubwayPalette.UiPlayGreen, font, 22);
            Button pRestartBtn = CreateButton(pauseCard.transform, "PauseRestartButton", "RESTART", new Vector2(0f, -38f), new Vector2(280f, 50f), SubwayPalette.UiInfoBlue, font, 20);
            Button pMenuBtn = CreateButton(pauseCard.transform, "PauseMenuButton", "MAIN MENU", new Vector2(0f, -104f), new Vector2(280f, 50f), SubwayPalette.UiExitRed, font, 20);
            pausePanel.SetActive(false);

            // Game Over Panel
            GameObject goPanel = CreatePanel("GameOverPanel", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.05f, 0.03f, 0.05f, 0.72f)).gameObject;
            Image goCard = CreatePanel("GameOverCard", goPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 440f), SubwayPalette.UiPanelDark);
            Text goTitle = CreateText("GameOverTitle", goCard.transform, "GAME OVER", font, 42, FontStyle.Bold, SubwayPalette.UiExitRed, TextAnchor.MiddleCenter);
            SetRect(goTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(380f, 56f));
            Text newBest = CreateText("NewBestBadge", goCard.transform, "★ NEW BEST SCORE! ★", font, 17, FontStyle.Bold, SubwayPalette.CoinGold, TextAnchor.MiddleCenter);
            SetRect(newBest.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(320f, 28f));

            Text fScoreVal, fCoinsVal, tCoinsVal, bScoreVal;
            CreateStatRow(goCard.transform, "FinalScoreRow", 58f, "SCORE", SubwayPalette.UiTextPrimary, font, out fScoreVal);
            CreateStatRow(goCard.transform, "FinalCoinsRow", 18f, "COINS THIS RUN", SubwayPalette.CoinGold, font, out fCoinsVal);
            CreateStatRow(goCard.transform, "TotalCoinsRow", -22f, "TOTAL COINS", SubwayPalette.PlayerAccentCyan, font, out tCoinsVal);
            CreateStatRow(goCard.transform, "BestScoreRow", -62f, "BEST SCORE", SubwayPalette.UiPlayGreen, font, out bScoreVal);

            Button retryBtn = CreateButton(goCard.transform, "PlayAgainButton", "PLAY AGAIN", new Vector2(0f, -126f), new Vector2(300f, 54f), SubwayPalette.UiPlayGreen, font, 22);
            Button goMenuBtn = CreateButton(goCard.transform, "GameOverMenuButton", "MAIN MENU", new Vector2(0f, -188f), new Vector2(300f, 46f), SubwayPalette.UiInfoBlue, font, 19);
            goPanel.SetActive(false);

            // Wire GameHUD
            hud.coinsText = coinText;
            hud.scoreText = scoreText;
            hud.distanceText = distText;
            hud.speedText = speedText;
            hud.coinBadgeTransform = coinBadge.rectTransform;
            hud.controlsHintGroup = hintCG;
            hud.pausePanel = pausePanel;
            hud.gameOverPanel = goPanel;
            hud.finalScoreText = fScoreVal;
            hud.finalCoinsText = fCoinsVal;
            hud.totalCoinsText = tCoinsVal;
            hud.bestScoreText = bScoreVal;
            hud.newBestBadge = newBest;
            hud.muteLabel = muteHudBtn.GetComponentInChildren<Text>();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseBtn.onClick, hud.OnPauseClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(muteHudBtn.onClick, hud.OnMuteClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(resumeBtn.onClick, hud.OnResumeClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pRestartBtn.onClick, hud.OnRestartClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pMenuBtn.onClick, hud.OnMainMenuClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(retryBtn.onClick, hud.OnRestartClicked);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(goMenuBtn.onClick, hud.OnMainMenuClicked);

            EditorSceneManager.SaveScene(scene, ScenesDir + "/GameScene.unity");
        }

        #endregion

        #region UI Helpers

        private static Canvas CreateCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static Image CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text CreateText(string name, Transform parent, string text, Font font, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.text = text;
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, Font font, int fontSize, Vector2? anchorMin = null, Vector2? anchorMax = null)
        {
            Vector2 amin = anchorMin ?? new Vector2(0.5f, 0.5f);
            Vector2 amax = anchorMax ?? new Vector2(0.5f, 0.5f);
            Image img = CreatePanel(name, parent, amin, amax, pos, size, bgColor);
            Button btn = img.gameObject.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = cb;

            Text t = CreateText("Label", img.transform, label, font, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRect(t.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            AddShadow(t.gameObject, new Vector2(1.5f, -1.5f));
            return btn;
        }

        private static void CreateStatPill(Transform parent, string name, Vector2 pos, string label, string value, Color accent, Font font, out Text valText)
        {
            Image pill = CreatePanel(name, parent, new Vector2(1f, 1f), new Vector2(1f, 1f), pos, new Vector2(180f, 54f), SubwayPalette.UiPanelDark);
            Text l = CreateText("Lbl", pill.transform, label, font, 11, FontStyle.Bold, SubwayPalette.UiTextMuted, TextAnchor.MiddleCenter);
            SetRect(l.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(160f, 18f));
            valText = CreateText("Val", pill.transform, value, font, 22, FontStyle.Bold, accent, TextAnchor.MiddleCenter);
            SetRect(valText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(160f, 26f));
        }

        private static void CreateStatRow(Transform parent, string name, float y, string label, Color valueColor, Font font, out Text valText)
        {
            Text l = CreateText(name + "_L", parent, label, font, 18, FontStyle.Bold, SubwayPalette.UiTextMuted, TextAnchor.MiddleLeft);
            SetRect(l.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-78f, y), new Vector2(210f, 30f));
            valText = CreateText(name + "_V", parent, "0", font, 22, FontStyle.Bold, valueColor, TextAnchor.MiddleRight);
            SetRect(valText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(105f, y), new Vector2(150f, 30f));
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void AddShadow(GameObject go, Vector2 dist)
        {
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
            sh.effectDistance = dist;
        }

        #endregion
    }
}

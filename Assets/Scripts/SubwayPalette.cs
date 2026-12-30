using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Single source of truth for the Subway Runner 3D art-bible palette.
    /// Every procedural texture, material, light, particle, and UI element reads from here.
    /// </summary>
    public static class SubwayPalette
    {
        // Environment & Tunnel
        public static readonly Color BallastFloor     = Hex("#2B2F38");
        public static readonly Color TunnelWall       = Hex("#47505E");
        public static readonly Color TunnelWallDark   = Hex("#313844");
        public static readonly Color CeilingSteel     = Hex("#202631");
        public static readonly Color PlatformConcrete = Hex("#5C6573");
        public static readonly Color RailSteel        = Hex("#B5C0CC");
        public static readonly Color RailSleeper      = Hex("#4C3B2D");
        public static readonly Color DeepFog          = Hex("#161D2B");

        // Accents & Hazards
        public static readonly Color SafetyYellow     = Hex("#F4C430");
        public static readonly Color BarrierRed       = Hex("#E03E36");
        public static readonly Color HazardDark       = Hex("#1E222A");
        public static readonly Color CoinGold         = Hex("#FFD23F");
        public static readonly Color CoinRim          = Hex("#F2A007");
        public static readonly Color LightWarm        = Hex("#FFE3B3");
        public static readonly Color LightCool        = Hex("#A6CFFF");
        public static readonly Color HeadlightGlow    = Hex("#FFF6D6");
        public static readonly Color TaillightRed     = Hex("#FF3B30");

        // Trains (Authentic Tunisian Metro Léger — Transtu)
        public static readonly Color TrainBlue        = Hex("#0C2E52"); // Transtu navy pinstripe
        public static readonly Color TrainGreen       = Hex("#149E44"); // Classic Transtu emerald green
        public static readonly Color TrainGreenDark   = Hex("#0E7A34"); // Deep green roof fascia
        public static readonly Color TrainWhite       = Hex("#EFF3F0"); // Modern Citadis white
        public static readonly Color TrainRed         = Hex("#E06B1B"); // Turn-signal amber / accent
        public static readonly Color TrainMetalTrim   = Hex("#D4DBD6");
        public static readonly Color TrainWindow      = Hex("#101A22");
        public static readonly Color TrainUnderbody   = Hex("#161B20");

        // Player (Vibrant Street Runner)
        public static readonly Color PlayerJacket     = Hex("#FF6B2B");
        public static readonly Color PlayerShirt      = Hex("#F7F9FC");
        public static readonly Color PlayerPants      = Hex("#1E2A3D");
        public static readonly Color PlayerSkin       = Hex("#E8B896");
        public static readonly Color PlayerHair       = Hex("#2B211B");
        public static readonly Color PlayerAccentCyan = Hex("#20C9DE");
        public static readonly Color PlayerShoes      = Hex("#F2F4F8");

        // UI
        public static readonly Color UiPanelDark      = new Color(0.08f, 0.11f, 0.16f, 0.90f);
        public static readonly Color UiCard           = new Color(0.12f, 0.16f, 0.23f, 0.94f);
        public static readonly Color UiTextPrimary    = Hex("#F8FAFC");
        public static readonly Color UiTextMuted      = Hex("#9BAAC0");
        public static readonly Color UiPlayGreen      = Hex("#22C55E");
        public static readonly Color UiInfoBlue       = Hex("#3B82F6");
        public static readonly Color UiExitRed        = Hex("#EF4444");

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
                return color;
            return Color.magenta;
        }
    }
}

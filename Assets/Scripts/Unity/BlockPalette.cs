using UnityEngine;

namespace BlockBlast.Unity
{
    public static class BlockPalette
    {
        public static Color Background { get; private set; }
        public static Color BoardFrame { get; private set; }
        public static Color EmptyCell { get; private set; }
        public static Color TrayPanel { get; private set; }
        public static Color HudCard { get; private set; }
        public static Color TextPrimary { get; private set; }
        public static Color TextMuted { get; private set; }
        public static Color AccentCyan { get; private set; }
        public static Color AccentGold { get; private set; }
        public static Color AccentPurple { get; private set; }
        public static Color ClearHighlight { get; private set; }
        public static Color OverlayBackdrop { get; private set; }

        private static Color[] _blockColors;

        static BlockPalette()
        {
            ApplyTheme(NeonTheme.NeonCyber);
        }

        public static void ApplyTheme(NeonTheme theme)
        {
            TextPrimary = Hex("#F8FAFC");
            TextMuted = Hex("#94A3B8");
            AccentGold = Hex("#FACC15");
            ClearHighlight = Hex("#FFFFFF");
            OverlayBackdrop = new Color(0.02f, 0.04f, 0.09f, 0.88f);

            switch (theme)
            {
                case NeonTheme.Synthwave:
                    Background = Hex("#12091E");
                    BoardFrame = Hex("#221038");
                    EmptyCell = Hex("#2E184A");
                    TrayPanel = Hex("#1B0D2E");
                    HudCard = Hex("#261240");
                    AccentCyan = Hex("#FF3EA5");
                    AccentPurple = Hex("#00F5FF");
                    _blockColors = new[]
                    {
                        Hex("#FF3EA5"), // Hot Magenta
                        Hex("#00F5FF"), // Electric Cyan
                        Hex("#A855F7"), // Cyber Violet
                        Hex("#FF8A00"), // Sunset Orange
                        Hex("#39FF88"), // Neon Mint
                        Hex("#FACC15"), // Laser Yellow
                        Hex("#3B82F6")  // Hyper Blue
                    };
                    break;

                case NeonTheme.EmeraldMatrix:
                    Background = Hex("#05110E");
                    BoardFrame = Hex("#0B231D");
                    EmptyCell = Hex("#12352C");
                    TrayPanel = Hex("#081B16");
                    HudCard = Hex("#0E2A23");
                    AccentCyan = Hex("#39FF88");
                    AccentPurple = Hex("#00F5FF");
                    _blockColors = new[]
                    {
                        Hex("#39FF88"), // Matrix Green
                        Hex("#00F5FF"), // Cyber Cyan
                        Hex("#14B8A6"), // Deep Teal
                        Hex("#A3E635"), // Lime Volt
                        Hex("#38BDF8"), // Sky Pulse
                        Hex("#FACC15"), // Gold Node
                        Hex("#C084FC")  // Plasma Lilac
                    };
                    break;

                case NeonTheme.NeonCyber:
                default:
                    Background = Hex("#080B12");
                    BoardFrame = Hex("#121A2D");
                    EmptyCell = Hex("#1B2642");
                    TrayPanel = Hex("#0F1627");
                    HudCard = Hex("#152038");
                    AccentCyan = Hex("#00F5FF");
                    AccentPurple = Hex("#A855F7");
                    _blockColors = new[]
                    {
                        Hex("#00F5FF"), // 1: Electric Cyan
                        Hex("#1677FF"), // 2: Neon Blue
                        Hex("#A855F7"), // 3: Cyber Purple
                        Hex("#39FF88"), // 4: Neon Green
                        Hex("#F97316"), // 5: Plasma Orange
                        Hex("#EC4899"), // 6: Cyber Pink
                        Hex("#FACC15")  // 7: Solar Gold
                    };
                    break;
            }
        }

        public static Color GetBlockColor(int colorId)
        {
            if (colorId <= 0)
            {
                return EmptyCell;
            }

            int index = (colorId - 1) % _blockColors.Length;
            return _blockColors[index];
        }

        private static Color Hex(string html)
        {
            if (ColorUtility.TryParseHtmlString(html, out Color parsed))
            {
                return parsed;
            }

            return Color.white;
        }
    }
}

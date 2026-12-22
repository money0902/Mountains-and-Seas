using UnityEngine;

namespace Shanhai
{
    /// <summary>山海经录 · 统一配色。</summary>
    public static class Palette
    {
        public static readonly Color Ink = new Color32(43, 34, 28, 255);
        public static readonly Color InkSoft = new Color32(74, 59, 47, 255);
        public static readonly Color InkLight = new Color32(112, 94, 76, 255);
        public static readonly Color Parchment = new Color32(239, 227, 200, 255);
        public static readonly Color ParchmentLight = new Color32(250, 242, 222, 255);
        public static readonly Color Gold = new Color32(185, 145, 74, 255);
        public static readonly Color GoldLight = new Color32(222, 186, 112, 255);
        public static readonly Color Vermilion = new Color32(163, 58, 43, 255);
        public static readonly Color RedSeal = new Color32(168, 48, 38, 255);
        public static readonly Color Night = new Color32(23, 19, 16, 255);
        public static readonly Color White = new Color32(255, 250, 240, 255);

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}

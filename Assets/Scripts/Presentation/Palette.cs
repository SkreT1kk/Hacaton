using UnityEngine;

namespace Hacaton.Presentation
{
    // Paper strategy game: warm paper, precise ink, red as the only strong accent.
    // Flat, clean print treatment; soft grid and translucent territory fills.
    public static class Palette
    {
        public static readonly Color Paper = Hex("EEE1C8");
        public static readonly Color Card = Hex("FFF4DD");
        public static readonly Color Ink = Hex("302B25");
        public static readonly Color Muted = Hex("776A58");
        public static readonly Color Grid = Hex("C4B79E");
        public static readonly Color Red = Hex("B43E32");
        public static readonly Color Soft = Hex("E4D5B8");
        public static Color Alpha(Color value, float alpha) { value.a = alpha; return value; }
        private static Color Hex(string hex)
        {
            Color value;
            ColorUtility.TryParseHtmlString("#" + hex, out value);
            return value;
        }
    }
}

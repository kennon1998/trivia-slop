using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Art bible — the single source for every color in the game.
    /// Style: candy-pop TV game show; chunky rounded cards with thick ink outlines and drop shadows
    ///        bouncing on a deep grape stage; everything wobbles, pops and squashes.
    /// Mood:  TV studio after dark; the answer colors are the light — soft colored blobs drift
    ///        behind the cards, a spotlight glows from top-center, confetti is the payoff light.
    /// </summary>
    public static class Palette
    {
        static Color H(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }

        // Stage
        public static readonly Color Stage = H("#24104F");      // background base
        public static readonly Color StageGlow = H("#5B2A9E");  // gradient top, spotlight
        public static readonly Color StageDeep = H("#170A36");  // gradient bottom

        // Cards & ink
        public static readonly Color Cream = H("#FFF6E9");      // question card, light text
        public static readonly Color Ink = H("#15213B");        // navy ink: outlines, shadows, dark text
        public static readonly Color InkSoft = H("#3A2466");    // inactive panels, empty slots
        public static readonly Color Muted = H("#8A7BA8");      // wrong answers, disabled

        // Answer tiles (A, B, C, D)
        public static readonly Color Bubblegum = H("#FF4F7B");
        public static readonly Color Sky = H("#2EC4F1");
        public static readonly Color Lemon = H("#FFC933");
        public static readonly Color Mint = H("#2EE59D");

        // Sky theme (main menu)
        public static readonly Color Turquoise = H("#22D3E6");     // sky base
        public static readonly Color TurquoiseLight = H("#4FE0EE"); // big soft shapes
        public static readonly Color TurquoiseDeep = H("#12A9BE");  // logo drop shadow, depth
        public static readonly Color Coral = H("#FF6B5E");

        // Brawl arena
        public static readonly Color Earth = H("#9C6B4A");
        public static readonly Color EarthDark = H("#7A4F36");

        // Accent
        public static readonly Color Tangerine = H("#FF8A1F");  // titles, timer, highlights

        public static readonly Color White = H("#FFFFFF");      // neutral sprite tint only
        public static readonly Color Clear = new Color(1, 1, 1, 0);

        public static readonly Color[] Answer = { Bubblegum, Sky, Lemon, Mint };

        /// <summary>One distinct color per player slot.</summary>
        public static readonly Color[] Players =
        {
            H("#FF6B5E"), // coral
            H("#FF8A1F"), // tangerine
            H("#FFC933"), // lemon
            H("#2EE59D"), // mint
            H("#2EC4F1"), // sky
            H("#4F6BFF"), // cobalt
            H("#A97BFF"), // lavender
            H("#FF7EB6"), // pink
        };

        public static Color PlayerColor(int i) => Players[((i % Players.Length) + Players.Length) % Players.Length];

        public static Color A(this Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);

        public static Color Darken(this Color c, float amount) =>
            Color.Lerp(c, Ink, amount);

        public static Color Lighten(this Color c, float amount) =>
            Color.Lerp(c, Cream, amount);

        /// <summary>Same hue, deeper: the shaded underside of a character.</summary>
        public static Color Shade(this Color c, float amount = 0.16f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var o = Color.HSVToRGB(Mathf.Repeat(h - 0.025f, 1f), Mathf.Clamp01(s + amount * 0.6f), Mathf.Clamp01(v - amount)); // a touch warmer, like the model
            o.a = c.a;
            return o;
        }
    }
}

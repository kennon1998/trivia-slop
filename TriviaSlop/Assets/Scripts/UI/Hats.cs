using UnityEngine;
using UnityEngine.UI;

namespace TriviaSlop
{
    /// <summary>
    /// The hat a character wears (its "look"). Every hat is built from simple procedural shapes with
    /// the same chunky navy ink outline as the characters, sits on top of the head and moves with it.
    /// Index 0 is no hat. The propeller cap's propeller spins.
    /// </summary>
    public static class Hats
    {
        public static readonly string[] Names =
        {
            "No Hat", "Party Hat", "Cap", "Beanie", "Top Hat", "Cowboy Hat",
            "Propeller Cap", "Chef Hat", "Wizard Hat", "Viking Helmet", "Flower",
        };

        public static int Count => Names.Length;

        static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        /// <summary>
        /// Builds hat <paramref name="index"/> for a head of diameter <paramref name="d"/>. The returned
        /// root's bottom edge is the brim line; place it on the head top. Returns null for "No Hat".
        /// </summary>
        public static RectTransform Build(Transform head, int index, float d)
        {
            index = ((index % Count) + Count) % Count;
            if (index == 0) return null;
            var root = UIKit.Rect("Hat " + Names[index], head);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(d, d);
            root.anchoredPosition = new Vector2(0, -d * 0.13f); // sink the brim onto the head
            float ink = Mathf.Max(1.5f, d * 0.035f);

            RectTransform P(Sprite s, Color c, Vector2 pos, Vector2 size, float rot = 0f, Vector2? pivot = null, bool outline = true, Transform parent = null)
            {
                var rt = UIKit.Rect("Piece", parent ?? root);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos * d;
                rt.sizeDelta = size * d;
                rt.localRotation = Quaternion.Euler(0, 0, rot);
                if (outline)
                {
                    var o = UIKit.Img(rt, s, Palette.Ink, "Ink");
                    o.type = Image.Type.Simple;
                    o.rectTransform.Stretch(-ink, -ink, -ink, -ink);
                }
                var f = UIKit.Img(rt, s, c, "Fill");
                f.type = Image.Type.Simple;
                f.rectTransform.Stretch();
                return rt;
            }
            var bottom = new Vector2(0.5f, 0f);

            switch (index)
            {
                case 1: // party hat, tilted, polka dots and a pompom
                {
                    root.localRotation = Quaternion.Euler(0, 0, -14f);
                    root.anchoredPosition += new Vector2(d * 0.1f, 0);
                    P(UIKit.Cone, Palette.Bubblegum, new Vector2(0, 0), new Vector2(0.42f, 0.56f), 0, bottom);
                    P(UIKit.Circle, Palette.Lemon, new Vector2(-0.06f, 0.12f), new Vector2(0.075f, 0.075f), 0, null, false);
                    P(UIKit.Circle, Palette.Sky, new Vector2(0.06f, 0.22f), new Vector2(0.065f, 0.065f), 0, null, false);
                    P(UIKit.Circle, Palette.Lemon, new Vector2(-0.015f, 0.34f), new Vector2(0.055f, 0.055f), 0, null, false);
                    P(UIKit.Circle, Palette.Lemon, new Vector2(0, 0.56f), new Vector2(0.15f, 0.15f));
                    break;
                }
                case 2: // baseball cap, brim to the side
                {
                    root.localRotation = Quaternion.Euler(0, 0, 8f);
                    var c = Palette.Sky;
                    P(UIKit.Rounded, c.Shade(0.12f), new Vector2(0.16f, 0.035f), new Vector2(0.4f, 0.09f), 0, new Vector2(0f, 0.5f));
                    P(UIKit.Dome, c, new Vector2(0, 0), new Vector2(0.66f, 0.34f), 0, bottom);
                    P(UIKit.Circle, c.Shade(0.12f), new Vector2(0, 0.34f), new Vector2(0.08f, 0.08f));
                    break;
                }
                case 3: // beanie with a pompom
                {
                    var c = Palette.Mint;
                    P(UIKit.Circle, Palette.Cream, new Vector2(0, 0.42f), new Vector2(0.18f, 0.18f));
                    P(UIKit.Dome, c, new Vector2(0, 0.02f), new Vector2(0.7f, 0.4f), 0, bottom);
                    P(UIKit.Rounded, c.Shade(0.14f), new Vector2(0, 0.06f), new Vector2(0.76f, 0.14f));
                    break;
                }
                case 4: // top hat with a coral band
                {
                    root.localRotation = Quaternion.Euler(0, 0, 9f);
                    root.anchoredPosition += new Vector2(d * 0.04f, 0);
                    var c = H("#2E3047");
                    P(UIKit.Rounded, c, new Vector2(0, 0.04f), new Vector2(0.42f, 0.48f), 0, bottom);
                    P(UIKit.Rounded, Palette.Coral, new Vector2(0, 0.13f), new Vector2(0.43f, 0.09f), 0, null, false);
                    P(UIKit.Rounded, c, new Vector2(0, 0.035f), new Vector2(0.66f, 0.09f));
                    break;
                }
                case 5: // cowboy hat
                {
                    root.localRotation = Quaternion.Euler(0, 0, -6f);
                    P(UIKit.Rounded, H("#C68B59"), new Vector2(0, 0.03f), new Vector2(0.44f, 0.31f), 0, bottom);
                    P(UIKit.Circle, H("#B87A48"), new Vector2(0, 0.04f), new Vector2(1.0f, 0.19f));
                    P(UIKit.Rounded, H("#7A4A2A"), new Vector2(0, 0.12f), new Vector2(0.45f, 0.07f), 0, null, false);
                    break;
                }
                case 6: // propeller cap: the propeller spins
                {
                    P(UIKit.Rounded, Palette.Ink, new Vector2(0, 0.28f), new Vector2(0.05f, 0.11f), 0, bottom, false);
                    P(UIKit.Dome, Palette.Lemon, new Vector2(0, 0), new Vector2(0.62f, 0.32f), 0, bottom);
                    P(UIKit.Dome, Palette.Coral, new Vector2(0, 0), new Vector2(0.2f, 0.32f), 0, bottom, false);
                    var spin = UIKit.Rect("Propeller", root);
                    spin.anchorMin = spin.anchorMax = new Vector2(0.5f, 0f);
                    spin.anchoredPosition = new Vector2(0, d * 0.38f);
                    spin.sizeDelta = Vector2.zero;
                    P(UIKit.Rounded, Palette.Coral, Vector2.zero, new Vector2(0.27f, 0.075f), 0, new Vector2(1f, 0.5f), true, spin);
                    P(UIKit.Rounded, Palette.Sky, Vector2.zero, new Vector2(0.27f, 0.075f), 0, new Vector2(0f, 0.5f), true, spin);
                    P(UIKit.Circle, Palette.Ink, new Vector2(0, 0.38f), new Vector2(0.07f, 0.07f), 0, null, false);
                    spin.gameObject.AddComponent<PropellerSpin>();
                    break;
                }
                case 7: // chef hat: three puffs over a band
                {
                    var c = Palette.Cream;
                    P(UIKit.Circle, c, new Vector2(-0.16f, 0.28f), new Vector2(0.3f, 0.3f));
                    P(UIKit.Circle, c, new Vector2(0.16f, 0.28f), new Vector2(0.3f, 0.3f));
                    P(UIKit.Circle, c, new Vector2(0, 0.37f), new Vector2(0.34f, 0.34f));
                    P(UIKit.Rounded, c, new Vector2(0, 0.03f), new Vector2(0.5f, 0.22f), 0, bottom);
                    break;
                }
                case 8: // wizard hat with a star
                {
                    root.localRotation = Quaternion.Euler(0, 0, -9f);
                    root.anchoredPosition += new Vector2(-d * 0.04f, 0);
                    var c = H("#6C4BD8");
                    P(UIKit.Cone, c, new Vector2(0, 0.02f), new Vector2(0.5f, 0.62f), 0, bottom);
                    P(UIKit.Circle, c.Shade(0.12f), new Vector2(0, 0.04f), new Vector2(0.88f, 0.16f));
                    P(UIKit.Star, Palette.Lemon, new Vector2(0.03f, 0.25f), new Vector2(0.16f, 0.16f), 0, null, false);
                    P(UIKit.Star, Palette.Lemon, new Vector2(-0.06f, 0.41f), new Vector2(0.09f, 0.09f), 0, null, false);
                    break;
                }
                case 9: // viking helmet with horns
                {
                    P(UIKit.Flame, Palette.Cream, new Vector2(-0.3f, 0.1f), new Vector2(0.16f, 0.34f), 52f, bottom);
                    P(UIKit.Flame, Palette.Cream, new Vector2(0.3f, 0.1f), new Vector2(0.16f, 0.34f), -52f, bottom);
                    P(UIKit.Dome, H("#B8C0CC"), new Vector2(0, 0.02f), new Vector2(0.7f, 0.38f), 0, bottom);
                    P(UIKit.Rounded, H("#C98A3A"), new Vector2(0, 0.06f), new Vector2(0.74f, 0.11f));
                    P(UIKit.Rounded, H("#C98A3A"), new Vector2(0, 0.2f), new Vector2(0.08f, 0.3f), 0, null, false);
                    break;
                }
                case 10: // a flower tucked on the side of the head
                {
                    root.anchoredPosition = new Vector2(d * 0.3f, -d * 0.24f);
                    var petal = Palette.Bubblegum.Lighten(0.3f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad + 0.3f;
                        P(UIKit.Circle, petal, new Vector2(Mathf.Cos(a) * 0.09f, 0.12f + Mathf.Sin(a) * 0.09f), new Vector2(0.14f, 0.14f));
                    }
                    P(UIKit.Circle, Palette.Lemon, new Vector2(0, 0.12f), new Vector2(0.11f, 0.11f));
                    break;
                }
            }
            return root;
        }
    }
}

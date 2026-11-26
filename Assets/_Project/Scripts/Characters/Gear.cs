using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Illustrated gear for the Ninja vs Samurai teams, matching PeopleArt (drawing units are cm).
    /// Head gear comes in front / side / back views with its pivot at the head center (place it at a
    /// frame's head point); held weapons have their pivot at the grip with the blade pointing up.
    /// </summary>
    public static class Gear
    {
        const float S = PeopleArt.Ppu / 100f;
        const float R = 16.2f;   // head radius (cm)
        static readonly Dictionary<string, Sprite> Cache = new();

        static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s)) Cache[key] = s = make();
            return s;
        }

        static Vector2 V(float x, float y) => new(x, y);
        static Sd Arc(Vector2 a, Vector2 apex, Vector2 b, float r0, float r1) => Sd.Curve(a, 2f * apex - (a + b) * 0.5f, b, r0, r1);

        /// <summary>Ninja headband: a cloth band across the forehead, a steel plate in front, tails knotted at the back.</summary>
        public static Sprite Headband(PaperView view, Color cloth) => Get($"band_{view}_{ColorUtility.ToHtmlStringRGB(cloth)}", () =>
        {
            var c = new ToonCanvas(-34f, -22f, 34f, 22f, S) { LineWidth = 0.9f };
            var band = new Tone(cloth, 0.78f);
            var steel = new Tone(new Color(0.8f, 0.84f, 0.9f), 0.78f);
            bool side = view == PaperView.Side, back = view == PaperView.Back;
            if (back || side)
            {
                var knot = back ? V(0f, 7.5f) : V(-R - 0.8f, 8.6f);
                var tails = Arc(knot, knot + V(back ? -3f : -6f, -6f), knot + V(back ? -5f : -11f, -13f), 1.5f, 0.6f)
                          | Arc(knot, knot + V(back ? 3f : -8f, -3f), knot + V(back ? 6f : -14f, -8f), 1.5f, 0.6f);
                c.Paint(tails, band, 1.2f, 0.5f);
                c.Paint(Sd.Ellipse(knot, 2.4f, 2.1f), band, 1f, 0.5f);
            }
            Sd strip = side ? Arc(V(-R - 1.4f, 8.8f), V(0f, 8.6f), V(R + 0.6f, 6.4f), 1.8f, 1.6f)
                            : Arc(V(-R - 1.8f, 6.6f), V(0f, 8.8f), V(R + 1.8f, 6.6f), 1.8f, 1.8f);
            c.Paint(strip, band, 1.4f, 0.6f);
            if (!back)
            {
                var plate = side ? Sd.Box(V(10.5f, 7.4f), V(3.2f, 2.1f), 0.8f) : Sd.Box(V(0f, 8.6f), V(4.6f, 2.3f), 0.9f);
                c.Paint(plate, steel, 1f, 0.7f);
                if (!side)
                {
                    c.Fill(Sd.Circle(V(-3.4f, 8.6f), 0.45f), steel.Line);
                    c.Fill(Sd.Circle(V(3.4f, 8.6f), 0.45f), steel.Line);
                    c.Fill(Arc(V(-1.6f, 8.2f), V(0f, 9.4f), V(1.6f, 8.2f), 0.35f, 0.35f), steel.Line);
                }
            }
            return c.ToSprite(Vector2.zero, 100f, "headband");
        });

        /// <summary>Samurai kabuto: a lacquered dome with gold rivets, neck guard and a gold crescent crest.</summary>
        public static Sprite Kabuto(PaperView view, Color lacquer, Color gold) => Get($"kabuto_{view}_{ColorUtility.ToHtmlStringRGB(lacquer)}", () =>
        {
            var c = new ToonCanvas(-30f, -14f, 30f, 40f, S) { LineWidth = 0.9f };
            var red = new Tone(lacquer, 0.74f);
            var g = new Tone(gold, 0.8f);
            bool side = view == PaperView.Side, back = view == PaperView.Back;
            var guardTone = red.Darker(0.85f);
            if (back) c.Paint(Sd.Box(V(0f, -1f), V(R + 4.5f, 6.5f), 2.5f), guardTone, 1.6f);
            else if (side) c.Paint(Sd.Poly(V(-R - 5f, 6f), V(-3f, 6f), V(-4f, -6f), V(-R - 6f, -4.5f)).Grow(1.2f), guardTone, 1.6f);
            else foreach (int sgn in new[] { -1, 1 }) c.Paint(Sd.Box(V(sgn * (R + 2.6f), 0.5f), V(3.2f, 5.5f), 1.4f), guardTone, 1.4f);
            var dome = Sd.Ellipse(V(side ? -1f : 0f, 6.5f), R + 3.2f, R + 1.2f) & Sd.HalfPlane(V(0f, 5f), V(0f, -1f), new Rect(-100, -100, 200, 200));
            c.Paint(dome, red, 3f, 1.2f);
            for (int i = -2; i <= 2; i++)
                c.Over(Sd.Cone(V(i * 5.2f + (side ? -1f : 0f), 6.5f), V(i * 3f + (side ? -1f : 0f), 6.5f + R + 0.5f), 0.35f, 0.2f) & dome, red.Line, 0.6f);
            var brim = Sd.Box(V(side ? -1f : 0f, 5.4f), V(R + 5f, 1.7f), 1f);
            c.Paint(brim, red.Darker(0.88f), 1f, 0.5f);
            for (int i = -4; i <= 4; i++) c.Fill(Sd.Circle(V(i * 4.2f + (side ? -1f : 0f), 5.4f), 0.6f), g.Light);
            if (!back)
            {
                float fx = side ? 11f : 0f;
                Sd crest = side ? Arc(V(fx, 8f), V(fx + 4f, 17f), V(fx + 2f, 27f), 1.4f, 0.5f)
                                : Arc(V(0f, 8.5f), V(-8f, 15f), V(-9f, 26f), 1.5f, 0.5f) | Arc(V(0f, 8.5f), V(8f, 15f), V(9f, 26f), 1.5f, 0.5f);
                crest |= Sd.Ellipse(V(fx, 8.5f), 2.6f, 2.3f);
                c.Paint(crest, g, 1.2f, 0.6f);
            }
            return c.ToSprite(Vector2.zero, 100f, "kabuto");
        });

        /// <summary>A sword held at the grip (pivot), blade pointing up.</summary>
        public static Sprite Blade(bool longBlade) => Get(longBlade ? "katana" : "ninjato", () =>
        {
            float len = longBlade ? 58f : 38f;
            var c = new ToonCanvas(-6f, -9f, 6f, len + 10f, S) { LineWidth = 0.8f };
            var steel = new Tone(new Color(0.84f, 0.87f, 0.92f), 0.8f);
            var wrap = new Tone(longBlade ? new Color(0.24f, 0.19f, 0.22f) : new Color(0.22f, 0.25f, 0.36f), 0.8f);
            var gold = new Tone(new Color(0.95f, 0.78f, 0.36f), 0.8f);
            float curve = longBlade ? 1.6f : 0.4f;
            var blade = Sd.Curve(V(0f, 6.5f), V(curve, 6.5f + len * 0.5f), V(curve * 0.4f, 6.5f + len), 1.25f, 0.2f, 8);
            c.Paint(blade, steel, 0.6f, 0.5f);
            c.Over(Sd.Curve(V(0.5f, 8f), V(curve + 0.5f, 6.5f + len * 0.5f), V(curve * 0.4f + 0.2f, 4f + len), 0.25f, 0.1f, 8), Color.white, 0.8f);
            c.Paint(Sd.Rect(-1.4f, -7.5f, 2.8f, 13f, 0.9f), wrap, 0.6f, 0.4f);
            for (int i = 0; i < 4; i++) c.Over(Sd.Box(V(0f, -5.5f + i * 3f), V(0.8f, 0.8f), 0f, 45f), wrap.Light, 0.7f);
            c.Paint(Sd.Ellipse(V(0f, 5.8f), 3.6f, 1.2f), gold, 0.5f, 0.4f);
            return c.ToSprite(Vector2.zero, 100f, longBlade ? "katana" : "ninjato");
        });
    }
}

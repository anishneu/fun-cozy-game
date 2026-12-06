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

        /// <summary>
        /// The painted male samurai's kabuto, sized for the painted sheet's head (pivot at the frame's
        /// head point, which sits on the headband): a lacquered ridged dome over the hair, a visor and
        /// turnbacks, a big gold crescent crest, and a flared laced neck guard. <paramref name="rear"/>
        /// gives the parts seen behind the head (the neck guard flaring out past the face in the front
        /// and side views), to be drawn behind the figure; null where a view has none.
        /// </summary>
        public static Sprite Helmet(PaperView view, bool rear) => Get($"helmet_{view}_{rear}", () =>
        {
            bool side = view == PaperView.Side, back = view == PaperView.Back;
            if (rear && back) return null;
            // (thinner lines than the other gear: it sits on the soft painted head)
            var c = new ToonCanvas(-48f, -30f, 48f, 62f, S) { LineWidth = 0.7f };
            var red = new Tone(HelmetLacquer, 0.74f, 0.42f);
            var g = new Tone(new Color(0.95f, 0.78f, 0.36f), 0.8f);
            var cord = Color.Lerp(g.Base, red.Base, 0.4f);
            float dx = side ? -3f : 0f;

            // neck guard (shikoro): three bowed lames flaring down and out from under the dome
            // (from behind it hangs closer: a narrower, shorter flare under the dome)
            float lame = back ? 7f : 10f;
            Sd guard = side ? Sd.Poly(V(-30f, 4f), V(4f, 4f), V(-2f, -10f), V(-24f, -26f), V(-44f, -22f)).Grow(1f)
                     : back ? Sd.Poly(V(-30f, 4f), V(30f, 4f), V(36f, -14f), V(32f, -17f), V(-32f, -17f), V(-36f, -14f)).Grow(1f)
                            : Sd.Poly(V(-29f, 4f), V(29f, 4f), V(43f, -21f), V(37f, -26f), V(-37f, -26f), V(-43f, -21f)).Grow(1f);
            if (rear || back)
            {
                c.Paint(guard, red.Darker(0.9f), 1.8f, 0.7f);
                for (int i = 1; i < 3; i++)
                {
                    float y = 4f - i * lame;
                    c.Over(Arc(V(-50f, y + 1.5f), V(dx, y - 1.5f), V(50f, y + 1.5f), 0.25f, 0.25f) & guard, red.Line, 0.8f);
                    c.Over(Arc(V(-50f, y - 0.2f), V(dx, y - 3.2f), V(50f, y - 0.2f), 0.4f, 0.4f) & guard, red.Light, 0.35f);
                }
                for (int row = 0; row < 3; row++)
                    for (int j = -4; j <= 4; j++)
                        c.Fill(Sd.Box(V(dx + j * 8.5f + (side ? -12f : 0f), 4f - (row + 0.5f) * lame - 1.2f), V(0.35f, lame * 0.18f), 0.3f) & guard.Grow(-1.5f), cord);
                if (rear) return c.ToSprite(V(0f, HelmetDrop), 100f, "helmet_rear");
            }

            // the crest (kuwagata): two horns sweeping up and out from the brow plate, tips flicking
            // outward; from the side, one leans forward and the far one back, so they read as a V.
            // They stand behind the dome (from behind, their tips show over the top).
            Sd Horn(float sgn) => Sd.Stroke(new[] { V(sgn * 2f, 12f), V(sgn * 13f, 16f), V(sgn * 20f, 26f), V(sgn * 22f, 39f), V(sgn * 26f, 53f) }, 2.6f, 0.6f);
            Sd horns = side ? Sd.Stroke(new[] { V(15f, 12f), V(22f, 20f), V(28f, 33f), V(36f, 47f) }, 2.4f, 0.6f)
                              | Sd.Stroke(new[] { V(12f, 12f), V(11f, 24f), V(6f, 38f), V(-2f, 51f) }, 2.2f, 0.55f)
                            : Horn(-1f) | Horn(1f);
            if (back) c.Paint(horns, g, 1.2f, 0.6f);

            // dome (hachi) over the hair, with its ridges and a gold ring on top
            var dome = Sd.Ellipse(V(dx, 3f), 31.5f, 31f).ClipY(1.5f, 40f);
            c.Paint(dome, red, 4f, 1.4f);
            // a soft lacquer sheen on the lit shoulder of the dome
            c.Soft(Sd.Ellipse(V(dx - 11f, 21f), 7f, 4.5f), new Color(1f, 0.9f, 0.85f, 0.45f), 4f);
            for (int i = -3; i <= 3; i++)
                c.Over(Sd.Cone(V(dx + i * 8.6f, 2f), V(dx + i * 1.8f, 33f), 0.4f, 0.2f) & dome.Grow(-0.8f), red.Line, 0.55f);
            c.Paint(Sd.Ellipse(V(dx, 33.2f), 3.6f, 1.4f), g, 0.6f, 0.4f);
            var band = Sd.Box(V(dx, 3.2f), V(32f, 1.6f), 0.8f);
            c.Paint(band, red.Darker(0.82f), 0.8f, 0.4f);
            for (int i = -6; i <= 6; i++) c.Fill(Sd.Circle(V(dx + i * 4.8f, 3.2f), 0.65f), g.Light);

            if (!back)
            {
                // turnbacks (fukigaeshi) folded out beside the face, a gold crest on each
                foreach (int sgn in side ? new[] { 1 } : new[] { -1, 1 })
                {
                    float x = side ? 16f : sgn * 31f;
                    var flap = Sd.Poly(V(x - sgn * 3f, 9f), V(x + sgn * 9f, 11f), V(x + sgn * 8f, -3f), V(x - sgn * 2f, -2f)).Grow(1f);
                    c.Paint(flap, red, 1.6f, 0.7f);
                    c.Over(flap.Ring(0.7f) & flap, g.Base, 0.8f);
                    c.Paint(Sd.Circle(V(x + sgn * 3.5f, 4f), 1.6f), g, 0.5f, 0.4f);
                }
                // visor (mabizashi) over the brow
                Sd visor = side ? Sd.Poly(V(8f, 4.5f), V(33f, 2f), V(35f, -1.2f), V(8f, 0.6f)).Grow(0.8f)
                                : Arc(V(-27f, 1f), V(0f, 0.2f), V(27f, 1f), 2.6f, 2.6f);
                c.Paint(visor, red.Darker(0.86f), 1f, 0.5f);
                c.Over((side ? Sd.Poly(V(9f, 0.4f), V(35f, -1.4f), V(35f, -0.4f), V(9f, 1.4f)) : Arc(V(-27f, -1f), V(0f, -1.8f), V(27f, -1f), 0.55f, 0.55f)), g.Base, 0.9f);
                // the crest: tall gold horns from a sun plate on the brow
                c.Paint(horns, g, 1.2f, 0.6f);
                var plate = Sd.Circle(V(side ? 14f : 0f, 10f), side ? 3.4f : 5f);
                c.Paint(plate, g, 1f, 0.6f);
                c.Fill(Sd.Circle(V(side ? 14f : 0f, 10f), side ? 1.6f : 2.4f), Color.Lerp(red.Base, g.Base, 0.15f));
            }
            return c.ToSprite(V(0f, HelmetDrop), 100f, "helmet");
        });

        /// <summary>How far the kabuto sits below the head point (cm): the painted head point is on the
        /// headband, the helmet's brim comes down to just over the eyes.</summary>
        const float HelmetDrop = 6f;

        /// <summary>The samurai team's lacquer (as the rig's armor in the team color).</summary>
        public static readonly Color HelmetLacquer = new(0.76f, 0.26f, 0.23f);

        /// <summary>Put the kabuto on a painted figure: the front over the head, the neck guard behind it.</summary>
        public static void WearHelmet(CharacterVisual v)
        {
            v.AddHeadLayer(Helmet(PaperView.Front, true), Helmet(PaperView.Side, true), null, 48, always: true);
            v.AddHeadLayer(Helmet(PaperView.Front, false), Helmet(PaperView.Side, false), Helmet(PaperView.Back, false), 60, always: true);
        }

        /// <summary>A sword held at the grip (pivot), blade pointing up.</summary>
        public static Sprite Blade(bool longBlade) => Get(longBlade ? "katana" : "ninjato", () =>
            BladeCanvas(longBlade, S).ToSprite(Vector2.zero, 100f, longBlade ? "katana" : "ninjato"));

        /// <summary>The sword drawn at <paramref name="pxPerCm"/> (units: cm, grip at the origin, blade up).</summary>
        public static ToonCanvas BladeCanvas(bool longBlade, float pxPerCm)
        {
            float len = longBlade ? 58f : 38f;
            var c = new ToonCanvas(-6f, -9f, 6f, len + 10f, pxPerCm) { LineWidth = 0.8f };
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
            return c;
        }
    }
}

using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Shared pieces for the illustrated scenes (lobby, character creator): leaves, monstera,
    /// trailing pothos vines, pots, small potted plants and soft contact shadows, in the lofi palette.
    /// </summary>
    public static class ToonKit
    {
        public static readonly Tone LeafDark = new(Tone.Hex(0x2F6847), 0.78f), LeafMid = new(Tone.Hex(0x4F9157), 0.8f),
            LeafLight = new(Tone.Hex(0x83BF62), 0.82f), LeafSun = new(Tone.Hex(0xB9DC78), 0.84f);

        static Vector2 V(float x, float y) => new(x, y);
        static Color A(Color c, float a) => new(c.r, c.g, c.b, a);
        static Sd Box(float x, float y, float w, float h, float r = 0f) => Sd.Rect(x, y, w, h, r);

        /// <summary>A pointed leaf from a (stem) to b (tip).</summary>
        public static Sd LeafShape(Vector2 a, Vector2 b, float width)
        {
            var d = b - a;
            float L = d.magnitude;
            var mid = (a + b) * 0.5f;
            var n = new Vector2(-d.y, d.x) / Mathf.Max(0.001f, L);
            float h = width * 0.5f;
            float r = (L * L * 0.25f + h * h) / (2f * h);
            return Sd.Circle(mid + n * (r - h), r) & Sd.Circle(mid - n * (r - h), r);
        }

        public static void Leaf(ToonCanvas c, Vector2 a, Vector2 b, float width, Tone t, bool rib = true)
        {
            var s = LeafShape(a, b, width);
            c.Paint(s, t, width * 0.22f, width * 0.08f);
            if (rib) c.Over(Sd.Cone(Vector2.Lerp(a, b, 0.06f), Vector2.Lerp(a, b, 0.86f), width * 0.05f, width * 0.02f) & s, A(t.Line, 1f), 0.45f);
        }

        /// <summary>A monstera leaf (heart-shaped with slits) from a (stem end) to b (tip).</summary>
        public static void Monstera(ToonCanvas c, Vector2 a, Vector2 b, float width, Tone t, int seed)
        {
            var s = LeafShape(a, b, width).Blend(Sd.Circle(Vector2.Lerp(a, b, 0.32f), width * 0.42f), width * 0.15f);
            var d = (b - a).normalized;
            var n = new Vector2(-d.y, d.x);
            float L = (b - a).magnitude;
            var rnd = new System.Random(seed);
            for (int k = 0; k < 3; k++)
                foreach (int side in new[] { -1, 1 })
                {
                    var p = a + d * L * (0.3f + 0.17f * k + (float)rnd.NextDouble() * 0.04f);
                    var slit = Sd.Capsule(p + n * side * width * 0.2f, p + n * side * width * 0.75f + d * L * 0.08f, width * 0.035f);
                    s -= slit;
                }
            c.Paint(s, t, width * 0.2f, width * 0.07f);
            c.Over(Sd.Cone(a + d * L * 0.1f, a + d * L * 0.85f, width * 0.04f, width * 0.015f) & s, A(t.Light, 1f), 0.55f);
        }

        /// <summary>A trailing pothos vine: little heart leaves along a curve.</summary>
        public static void Vine(ToonCanvas c, Vector2 from, Vector2 bend, Vector2 to, float leaf, int seed)
        {
            var ctrl = 2f * bend - (from + to) * 0.5f;
            c.Fill(Sd.Curve(from, ctrl, to, leaf * 0.09f, leaf * 0.06f), LeafDark.Shadow);
            var rnd = new System.Random(seed);
            int n = Mathf.Max(3, Mathf.RoundToInt((to - from).magnitude / (leaf * 0.9f)));
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                var p = (1 - t) * (1 - t) * from + 2 * (1 - t) * t * ctrl + t * t * to;
                float side = i % 2 == 0 ? 1f : -1f;
                float ang = (side * 50f + (float)(rnd.NextDouble() - 0.5) * 30f - 90f) * Mathf.Deg2Rad;
                var tip = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * leaf;
                var tone = rnd.NextDouble() < 0.3 ? LeafLight : rnd.NextDouble() < 0.5 ? LeafMid : LeafSun;
                Leaf(c, p, tip, leaf * 0.72f, tone, false);
            }
        }

        public static void Pot(ToonCanvas c, float cx, float y, float w, float h, Tone t, bool rim = true)
        {
            c.Paint(Sd.Poly(V(cx - w * 0.5f, y + h), V(cx + w * 0.5f, y + h), V(cx + w * 0.38f, y), V(cx - w * 0.38f, y)).Grow(0.4f), t, w * 0.18f, w * 0.06f);
            if (rim) c.Paint(Box(cx - w * 0.55f, y + h - h * 0.22f, w * 1.1f, h * 0.26f, 0.6f), t, 0.6f, 0.3f);
        }

        /// <summary>A small leafy plant in a pot (pot bottom center at (cx, y)).</summary>
        public static void SmallPlant(ToonCanvas c, float cx, float y, float size, Tone pot, int seed)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(-1.15f, 1.15f, i / 5f) + (float)(rnd.NextDouble() - 0.5) * 0.3f;
                var b = V(cx, y + size * 0.7f);
                var tip = b + V(Mathf.Sin(a) * size * 0.9f, Mathf.Cos(a) * size * 0.85f);
                Leaf(c, b, tip, size * 0.42f, i % 3 == 0 ? LeafLight : i % 3 == 1 ? LeafMid : LeafSun, false);
            }
            Pot(c, cx, y, size * 0.9f, size * 0.75f, pot);
        }

        /// <summary>Soft contact shadow on the floor under a piece (drawn first, behind it).</summary>
        public static void Contact(ToonCanvas c, float cx, float cy, float rx, float ry, float a = 0.28f) =>
            c.Soft(Sd.Ellipse(V(cx, cy), rx, ry), new Color(0.13f, 0.2f, 0.2f, a), Mathf.Max(1f, ry * 0.8f));
    }
}

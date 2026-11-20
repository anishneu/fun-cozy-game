using System;
using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Paints the cozy chibi characters in code at 400 px/m, in a clean cel-shaded anime style:
    /// a round squishy face (about 2.4 heads tall overall), big dark glossy eyes, messy layered
    /// hair built from tufts and bang clumps, and layered streetwear (open jacket over a hoodie,
    /// cargo pants, chunky sneakers) or cozy tops.
    ///   Shading: flat base color, one crisp shadow crescent away from the light (top-left),
    ///   colored outlines (a dark tone of each fill, never pure black).
    ///   Baked per character (colors painted in): head, eyes, hair layers, hood, torso, tail.
    ///   Shared white sprites tinted at runtime: limbs, pants legs, pelvis, hands, shoes, skirt.
    /// All head-layer sprites share one 300x420 px frame with the pivot at the neck.
    /// ART: swap any painter for a hand-drawn sprite with the same frame and pivot.
    /// </summary>
    public static class CharacterArt
    {
        public const float Ppu = 400f;

        // ---- Head frame ----
        public const int HeadW = 300, HeadH = 420;
        public const float HX = 150f, HY = 210f, RX = 76f, RY = 70f;
        public static readonly Vector2 HeadPivotPx = new(150f, 130f);
        public static Vector2 HeadPivot => new(HeadPivotPx.x / HeadW, HeadPivotPx.y / HeadH);
        /// <summary>Face center relative to the neck pivot, in meters (head-local, unscaled).</summary>
        public static Vector2 HeadCenterLocal => new(0f, (HY - HeadPivotPx.y) / Ppu);
        /// <summary>Half the head's width including hair, in meters (head-local).</summary>
        public static float HeadRadiusM => (RX + 22f) / Ppu;
        /// <summary>Top of the hair relative to the neck pivot, in meters (head-local).</summary>
        public static float HeadTopLocal => (HY + RY + 40f - HeadPivotPx.y) / Ppu;

        /// <summary>Feature anchors relative to the face center (meters): right eye front / profile.</summary>
        public static readonly Vector2 EyeFront = new(38f / Ppu, -16f / Ppu), EyeSide = new(44f / Ppu, -16f / Ppu);
        public static readonly Vector2 BrowFront = new(38f / Ppu, 18f / Ppu), BrowSide = new(46f / Ppu, 18f / Ppu);

        // ---- Body frames ----
        /// <summary>Limb frames: pivot at the top joint, nominal 80 px (0.2 m) joint to end at scale 1.</summary>
        public const float LimbLength = 80f / Ppu, LimbWidth = 30f / Ppu, PantsWidth = 34f / Ppu;
        /// <summary>From the ankle down to the sole at scale 1 (m).</summary>
        public const float ShoeDrop = 32f / Ppu;

        public static readonly Color Ink = new(0.22f, 0.15f, 0.17f, 1f);
        static readonly Color TintLine = new(0.36f, 0.34f, 0.4f, 1f);   // on white sprites: becomes a dark tone of the tint
        static readonly Color TintShade = new(0.85f, 0.83f, 0.9f, 1f);
        static readonly Color MouthIn = new(0.62f, 0.22f, 0.26f);
        static readonly Color Strap = new(0.27f, 0.27f, 0.31f);

        static Color Mul(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);
        static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);
        static Color WithA(Color c, float a) => new(c.r, c.g, c.b, a);
        static string Key(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static float Max(float a, float b) => Mathf.Max(a, b);
        static float Min(float a, float b) => Mathf.Min(a, b);

        static Color LineOf(Color c)
        {
            var l = Color.Lerp(Mul(c, 0.4f), Ink, 0.5f);
            l.a = 1f;
            return l;
        }

        static Color ShadeOf(Color c) => new(c.r * 0.82f, c.g * 0.79f, c.b * 0.88f, c.a);
        static Color SkinShade(Color c) => new(c.r * 0.94f, c.g * 0.8f, c.b * 0.8f, c.a);

        static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        static Sprite Bake(string key, int w, int h, Vector2 pivot, Action<Painter> draw) => SpriteKit.Get("cozy_" + key, () =>
        {
            var p = new Painter(w, h);
            draw(p);
            return p.ToSprite(pivot, Ppu);
        });

        // ================================================================ cel shading

        /// <summary>
        /// A set of shapes rendered as one cel-shaded mass: every outline first, then every fill with
        /// its shadow crescent, so the outline only traces the outer silhouette.
        /// </summary>
        sealed class Group
        {
            readonly List<(float x0, float y0, float x1, float y1, Func<float, float, float> sdf, Color c, Color shade)> _items = new();

            public void Add(float x0, float y0, float x1, float y1, Func<float, float, float> sdf, Color c, Color? shade = null) =>
                _items.Add((x0, y0, x1, y1, sdf, c, shade ?? ShadeOf(c)));

            public void Poly(Vector2[] pts, Color c, Color? shade = null)
            {
                Bounds(pts, out var x0, out var y0, out var x1, out var y1);
                Add(x0, y0, x1, y1, (x, y) => Painter.SdPolygon(pts, x, y), c, shade);
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color c, Color? shade = null) =>
                Add(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) => Painter.SdEllipse(x, y, cx, cy, rx, ry), c, shade);

            public void Draw(Painter p, Color line, float ink = 4f, float shift = 9f)
            {
                if (ink > 0f)
                    foreach (var s in _items) p.Fill(s.x0 - ink, s.y0 - ink, s.x1 + ink, s.y1 + ink, (x, y) => s.sdf(x, y) - ink, line);
                foreach (var s in _items) CelFill(p, s.x0, s.y0, s.x1, s.y1, s.sdf, s.c, s.shade, shift);
            }
        }

        static void CelFill(Painter p, float x0, float y0, float x1, float y1, Func<float, float, float> sdf, Color c, Color shade, float shift)
        {
            p.Fill(x0, y0, x1, y1, sdf, c);
            if (shift > 0f) p.Fill(x0, y0, x1, y1, (x, y) => Max(sdf(x, y), -sdf(x + 0.55f * shift, y - 0.85f * shift)), shade);
        }

        static void Cel(Painter p, float x0, float y0, float x1, float y1, Func<float, float, float> sdf, Color c, Color line, float ink = 4f, float shift = 9f, Color? shade = null)
        {
            var g = new Group();
            g.Add(x0, y0, x1, y1, sdf, c, shade);
            g.Draw(p, line, ink, shift);
        }

        static void Bounds(Vector2[] pts, out float x0, out float y0, out float x1, out float y1)
        {
            x0 = y0 = float.MaxValue; x1 = y1 = float.MinValue;
            foreach (var v in pts) { x0 = Min(x0, v.x); y0 = Min(y0, v.y); x1 = Max(x1, v.x); y1 = Max(y1, v.y); }
        }

        /// <summary>A tapered, curved clump (hair lock, tuft, fold) from root to tip.</summary>
        static Vector2[] Clump(Vector2 root, Vector2 tip, float width, float bend, int n = 8)
        {
            var d = tip - root;
            var nrm = new Vector2(-d.y, d.x).normalized;
            var pts = new Vector2[n * 2 + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                var c = root + d * t + nrm * (bend * 4f * t * (1f - t));
                float h = width * Mathf.Pow(1f - t, 0.8f);
                pts[i] = c + nrm * h;
                if (i < n) pts[n * 2 - i] = c - nrm * h;
            }
            return pts;
        }

        static Vector2 OnEllipse(float cx, float cy, float rx, float ry, float a) => new(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);

        // ================================================================ head

        static float FaceSdf(float x, float y)
        {
            float t = Mathf.Clamp01((HY - y) / RY);
            float k = y < HY ? 1f - 0.12f * t * t : 1f;
            float d = Painter.SdEllipse(x, y, HX, HY, RX * k, RY);
            float cheeks = Min(Painter.SdEllipse(x, y, HX - 38, HY - 30, 40, 34), Painter.SdEllipse(x, y, HX + 38, HY - 30, 40, 34));
            return SmoothMin(d, cheeks, 8f);
        }

        static float FaceSideSdf(float x, float y) =>
            SmoothMin(Painter.SdEllipse(x, y, HX - 6, HY + 2, RX - 2, RY),
                SmoothMin(Painter.SdEllipse(x, y, HX + 26, HY - 26, 50, 42), Painter.SdCircle(x, y, HX + 76, HY - 16, 5f), 5f), 10f);

        public static Sprite Head(PaperView view, Color skin, MouthStyle mouth, FaceExtra extra) =>
            Bake($"head_{view}_{Key(skin)}_{mouth}_{extra}", HeadW, HeadH, HeadPivot, p =>
        {
            var line = Color.Lerp(Mul(skin, 0.5f), Ink, 0.45f); line.a = 1f;
            var shade = SkinShade(skin);
            switch (view)
            {
                case PaperView.Front:
                {
                    Cel(p, HX - 16, HY - RY - 10, HX + 16, HY - RY + 14, (x, y) => Painter.SdRoundRect(x, y, HX - 15, HY - RY - 8, 30, 22, 8), shade, line, 3f, 0f);
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float ex = HX + sx * 74;
                        Cel(p, ex - 12, HY - 26, ex + 12, HY + 6, (x, y) => Painter.SdEllipse(x, y, ex, HY - 10, 12, 16), skin, line, 3.5f, 0f);
                        p.Fill(ex - 8, HY - 20, ex + 8, HY, (x, y) => Max(Mathf.Abs(Painter.SdEllipse(x, y, ex, HY - 10, 6, 9)) - 1.6f, sx * (HX - x) + 74 - 3), shade);
                    }
                    Cel(p, HX - RX - 4, HY - RY, HX + RX + 4, HY + RY, FaceSdf, skin, line, 4f, 0f);
                    p.Line(HX + 2, HY - 27, HX + 5, HY - 30, 2.4f, WithA(Mul(skin, 0.7f), 0.8f));
                    Mouth(p, mouth, HX, HY - 48, false);
                    Blush(p, HX - 52, HY - 40);
                    Blush(p, HX + 52, HY - 40);
                    if (extra == FaceExtra.Freckles) { Freckles(p, HX - 50, HY - 24, Mul(skin, 0.72f)); Freckles(p, HX + 50, HY - 24, Mul(skin, 0.72f)); }
                    break;
                }
                case PaperView.Side:
                {
                    Cel(p, HX - 34, HY - RY - 10, HX - 2, HY - RY + 14, (x, y) => Painter.SdRoundRect(x, y, HX - 32, HY - RY - 8, 30, 22, 8), shade, line, 3f, 0f);
                    Cel(p, HX - RX - 10, HY - RY, HX + RX + 10, HY + RY + 2, FaceSideSdf, skin, line, 4f, 0f);
                    Cel(p, HX - 30, HY - 28, HX - 2, HY + 8, (x, y) => Painter.SdEllipse(x, y, HX - 16, HY - 10, 12, 16), skin, line, 3.5f, 0f);
                    p.Fill(HX - 26, HY - 22, HX - 6, HY + 2, (x, y) => Max(Mathf.Abs(Painter.SdEllipse(x, y, HX - 16, HY - 10, 6, 9)) - 1.6f, x - (HX - 13)), shade);
                    Mouth(p, mouth, HX + 62, HY - 48, true);
                    Blush(p, HX + 40, HY - 34);
                    if (extra == FaceExtra.Freckles) Freckles(p, HX + 40, HY - 24, Mul(skin, 0.72f));
                    break;
                }
                default:
                {
                    Cel(p, HX - 16, HY - RY - 10, HX + 16, HY - RY + 14, (x, y) => Painter.SdRoundRect(x, y, HX - 15, HY - RY - 8, 30, 22, 8), shade, line, 3f, 0f);
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        float ex = HX + sx * 74;
                        Cel(p, ex - 12, HY - 26, ex + 12, HY + 6, (x, y) => Painter.SdEllipse(x, y, ex, HY - 10, 12, 16), shade, line, 3.5f, 0f);
                    }
                    Cel(p, HX - RX - 4, HY - RY, HX + RX + 4, HY + RY, FaceSdf, shade, line, 4f, 0f);
                    break;
                }
            }
        });

        static void Mouth(Painter p, MouthStyle mouth, float cx, float cy, bool side)
        {
            switch (mouth)
            {
                case MouthStyle.Calm:
                    if (side) { p.Fill(cx - 8, cy - 8, cx + 8, cy + 6, (x, y) => Max(Mathf.Abs(Painter.SdCircle(x, y, cx, cy + 1, 5)) - 1.5f, y - (cy + 1)), Ink); break; }
                    foreach (float sx in new[] { -1f, 1f })
                        p.Fill(cx + sx * 5 - 8, cy - 8, cx + sx * 5 + 8, cy + 4, (x, y) => Max(Mathf.Abs(Painter.SdCircle(x, y, cx + sx * 5, cy + 1, 5)) - 1.5f, y - (cy + 1)), Ink);
                    break;
                case MouthStyle.Grin:
                {
                    float w = side ? 7f : 10f;
                    Func<float, float, float> m = (x, y) => Max(Painter.SdEllipse(x, y, cx, cy + 3, w, 11), y - (cy + 3));
                    p.Fill(cx - w - 3, cy - 12, cx + w + 3, cy + 6, (x, y) => m(x, y) - 1.6f, Ink);
                    p.Fill(cx - w, cy - 10, cx + w, cy + 4, m, MouthIn);
                    p.Fill(cx - w, cy - 10, cx + w, cy, (x, y) => Max(Painter.SdEllipse(x, y, cx + 1, cy - 8, w * 0.7f, 5), m(x, y)), new Color(1f, 0.55f, 0.58f));
                    break;
                }
                default:
                    p.Fill(cx - 10, cy - 8, cx + 10, cy + 6, (x, y) => Max(Mathf.Abs(Painter.SdCircle(x, y, cx, cy + 6, side ? 5f : 7f)) - 1.6f, y - (cy + 2)), Ink);
                    break;
            }
        }

        static void Blush(Painter p, float cx, float cy)
        {
            p.Ellipse(cx, cy, 15, 9, new Color(1f, 0.52f, 0.52f, 0.42f));
            p.Ellipse(cx, cy, 9, 5, new Color(1f, 0.6f, 0.6f, 0.3f));
        }

        static void Freckles(Painter p, float cx, float cy, Color c)
        {
            var col = WithA(c, 0.8f);
            p.Circle(cx - 7, cy, 1.8f, col); p.Circle(cx + 1, cy + 3, 1.8f, col); p.Circle(cx + 8, cy - 1, 1.8f, col);
        }

        // ================================================================ eyes / brows / glasses

        /// <summary>Big glossy anime eye: dark top fading to a warm lower iris, deep pupil, two sparkles, thick upper lash.</summary>
        public static Sprite Eye(EyeStyle style, bool side, Color iris) => Bake($"eye_{style}_{side}_{Key(iris)}", 56, 68, new Vector2(0.5f, 0.5f), p =>
        {
            float cx = 27, cy = 32;
            float rx = side ? 11f : 17f, ry = style == EyeStyle.Almond ? 18f : 23f;
            float top = style == EyeStyle.Sleepy ? cy + ry * 0.15f : cy + ry + 2f;
            Func<float, float, float> eye = (x, y) => Max(Painter.SdEllipse(x, y, cx, cy, rx, ry), y - top);

            p.FillGradient(cx - rx, cy - ry, cx + rx, cy + ry, eye, Mul(iris, 0.2f), Lighten(iris, 0.12f), new Vector2(0f, -1f));
            p.Fill(0, 0, 56, 68, (x, y) => Max(Painter.SdEllipse(x, y, cx, cy + 3, rx * 0.5f, ry * 0.55f), eye(x, y)), Mul(iris, 0.1f));
            p.Fill(0, 0, 56, 68, (x, y) => Max(Painter.SdEllipse(x, y, cx, cy - ry * 0.62f, rx * 0.68f, ry * 0.28f), eye(x, y)), WithA(Lighten(iris, 0.45f), 0.75f));
            p.Fill(0, 0, 56, 68, (x, y) => Max(Mathf.Abs(Painter.SdEllipse(x, y, cx, cy, rx, ry)) - 1.3f, y - top), Mul(iris, 0.12f));
            // Sparkles.
            p.Fill(0, 0, 56, 68, (x, y) => Max(Painter.SdCircle(x, y, cx + rx * 0.3f, cy + ry * 0.32f, rx * 0.4f), eye(x, y)), Color.white);
            p.Fill(0, 0, 56, 68, (x, y) => Max(Painter.SdCircle(x, y, cx - rx * 0.38f, cy - ry * 0.42f, rx * 0.17f), eye(x, y)), WithA(Color.white, 0.9f));
            // Lashes.
            if (style == EyeStyle.Sleepy)
            {
                p.Fill(0, 0, 56, 68, (x, y) => Max(Mathf.Abs(y - top + Mathf.Pow((x - cx) / (rx + 2f), 2f) * 3f) - 2.2f, Mathf.Abs(x - cx) - rx - 3f), Ink);
            }
            else
            {
                float from = style == EyeStyle.Almond ? cy + ry * 0.05f : cy + ry * 0.3f;
                p.Fill(0, 0, 56, 68, (x, y) => Max(Mathf.Abs(Painter.SdEllipse(x, y, cx, cy, rx + 1.5f, ry + 1.5f)) - 2.8f, from - y), Ink);
                p.Line(cx + rx - 1, cy + ry * 0.45f, cx + rx + 6, cy + ry * 0.7f + (style == EyeStyle.Almond ? 3 : 0), 3.2f, Ink);
            }
            p.Line(cx + rx * 0.55f, cy - ry * 0.8f, cx + rx * 0.85f, cy - ry * 0.55f, 1.5f, WithA(Ink, 0.6f));
        });

        public static Sprite Brow => Bake("brow", 32, 14, new Vector2(0.5f, 0.5f), p =>
            p.Fill(0, 0, 32, 14, (x, y) => Max(Mathf.Abs(Painter.SdCircle(x, y, 16, -14, 22)) - 2.2f, 3 - y), Color.white));

        public static Sprite Glasses(bool side) => Bake(side ? "glasses_side" : "glasses_front", 160, 70, new Vector2(0.5f, 0.5f), p =>
        {
            if (side)
            {
                p.Ring(120, 35, 15, 3.5f, Color.white);
                p.Line(105, 38, 40, 42, 3f, Color.white);
                p.Fill(100, 15, 140, 55, (x, y) => Painter.SdCircle(x, y, 120, 35, 14), new Color(1, 1, 1, 0.15f));
            }
            else
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    p.Ring(80 + sx * 36, 35, 20, 3.5f, Color.white);
                    p.Fill(80 + sx * 36 - 20, 15, 80 + sx * 36 + 20, 55, (x, y) => Painter.SdCircle(x, y, 80 + sx * 36, 35, 19), new Color(1, 1, 1, 0.15f));
                }
                p.Line(66, 38, 94, 38, 3f, Color.white);
            }
        });

        // ================================================================ hair

        public static Sprite HairFront(HairKind kind, PaperView view, Color hair, bool underHood = false) =>
            Bake($"hairF_{kind}_{view}_{Key(hair)}_{underHood}", HeadW, HeadH, HeadPivot, p => PaintHairFront(p, kind, view, hair, underHood));

        public static Sprite HairBack(HairKind kind, PaperView view, Color hair) =>
            view == PaperView.Back || kind == HairKind.Bald ? null : Bake($"hairB_{kind}_{view}_{Key(hair)}", HeadW, HeadH, HeadPivot, p => PaintHairBack(p, kind, view, hair));

        static Color HairShade(Color c) => new(c.r * 0.72f, c.g * 0.7f, c.b * 0.8f, 1f);

        static Color HairLine(Color c)
        {
            var l = Color.Lerp(Mul(c, 0.35f), Ink, 0.55f);
            l.a = 1f;
            return l;
        }

        /// <summary>Soft lighter dashes along the crown (the anime "shine").</summary>
        static void HairShine(Painter p, Color c, float cx, float cy, float rx, float ry, float a0, float a1, int n = 3)
        {
            var col = WithA(Color.Lerp(c, new Color(1f, 0.93f, 0.88f), c.grayscale < 0.35f ? 0.3f : 0.45f), 0.75f);
            n = Mathf.Min(n, 3);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0, a1, (i + 0.5f) / n);
                var q = OnEllipse(cx, cy, rx * (i == 1 ? 1.05f : 0.95f), ry * (i == 1 ? 1.05f : 0.95f), a);
                var d = new Vector2(-Mathf.Sin(a) * rx, Mathf.Cos(a) * ry).normalized;
                float len = i == 1 ? 6f : 3.5f;
                p.Line(q.x - d.x * len, q.y - d.y * len, q.x + d.x * len, q.y + d.y * len, i == 1 ? 7f : 5.5f, col);
            }
        }

        /// <summary>Thin strand strokes drawn from clump tips back toward their roots.</summary>
        static void Strands(Painter p, Color c, IEnumerable<(Vector2 root, Vector2 tip)> clumps)
        {
            var col = WithA(HairShade(c) * 0.85f, 0.85f);
            foreach (var (root, tip) in clumps)
            {
                var a = Vector2.Lerp(tip, root, 0.12f);
                var b = Vector2.Lerp(tip, root, 0.55f);
                p.Line(a.x, a.y, b.x, b.y, 1.6f, col);
            }
        }

        static void PaintHairBack(Painter p, HairKind kind, PaperView view, Color c)
        {
            var g = new Group();
            var dark = HairShade(c);
            bool side = view == PaperView.Side;
            float ox = side ? -22f : 0f;
            var rng = new System.Random((int)kind * 13 + 1);

            // Volume behind the head (shows around the face and behind the ears).
            if (kind == HairKind.Curly)
            {
                for (int i = 0; i < 26; i++)
                {
                    float a = i / 26f * Mathf.PI * 2f;
                    var q = OnEllipse(HX + ox, HY + 8, RX + 10, RY + 14, a);
                    if (q.y < HY - 50) continue;
                    g.Ellipse(q.x, q.y, 22, 22, Mul(c, 0.92f), dark);
                }
                g.Ellipse(HX + ox, HY + 8, RX + 12, RY + 14, Mul(c, 0.92f), dark);
            }
            else g.Ellipse(HX + ox, HY + 6, RX + 18, RY + 22, Mul(c, 0.92f), dark);

            switch (kind)
            {
                case HairKind.Long:
                case HairKind.Wavy:
                {
                    float wv = kind == HairKind.Wavy ? 6f : 0f;
                    float half = side ? 64f : RX + 14f, cx = HX + (side ? -34f : 0f);
                    g.Add(cx - half - 10, HY - 150, cx + half + 10, HY + 40, (x, y) => Painter.SdRoundRect(x, y, cx - half, HY - 120, half * 2f, 160, 40) + Mathf.Sin(y * 0.08f) * wv, Mul(c, 0.92f), dark);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = cx - half + 14 + i * (half * 2f - 28f) / 5f;
                        g.Poly(Clump(new Vector2(x, HY - 100), new Vector2(x + (i - 2.5f) * 3f, HY - 146 - (i % 2) * 8), 15, (i % 2 == 0 ? 4 : -4) + wv), Mul(c, 0.92f), dark);
                    }
                    break;
                }
                case HairKind.Bob:
                {
                    float half = side ? 60f : RX + 16f, cx = HX + (side ? -30f : 0f);
                    g.Add(cx - half - 4, HY - 70, cx + half + 4, HY + 30, (x, y) => Painter.SdRoundRect(x, y, cx - half, HY - 64, half * 2f, 90, 34), Mul(c, 0.92f), dark);
                    break;
                }
                case HairKind.Ponytail:
                    if (side) g.Poly(Clump(new Vector2(HX - 80, HY + 40), new Vector2(HX - 118, HY - 96), 26, -14), c);
                    else g.Poly(Clump(new Vector2(HX + 66, HY + 50), new Vector2(HX + 104, HY - 80), 22, 12), Mul(c, 0.92f), dark);
                    break;
                case HairKind.Bun:
                    foreach (float sx in side ? new[] { -1f } : new[] { -1f, 1f })
                        g.Ellipse(HX + sx * (side ? 52 : 70) + ox * 0.5f, HY + RY + 22, 28, 28, c);
                    break;
                default:
                    // Messy nape tufts peeking out under the cap.
                    for (int i = 0; i < 5; i++)
                    {
                        float x = HX + ox + (i - 2) * (side ? 18f : 32f) + (side ? -30f : 0f);
                        g.Poly(Clump(new Vector2(x, HY - 20), new Vector2(x + (float)(rng.NextDouble() - 0.5) * 16f, HY - 52 - (float)rng.NextDouble() * 10f), 14, 4), Mul(c, 0.92f), dark);
                    }
                    break;
            }
            g.Draw(p, HairLine(c), 4f, 10f);
            if (kind == HairKind.Ponytail && !side) p.InkCircle(HX + 70, HY + 42, 8, Lighten(c, 0.45f), 2.5f);
        }

        static void PaintHairFront(Painter p, HairKind kind, PaperView view, Color c, bool underHood)
        {
            var g = new Group();
            var shade = HairShade(c);
            var rng = new System.Random((int)kind * 31 + (int)view * 7 + 3);
            var strands = new List<(Vector2, Vector2)>();
            bool spiky = kind == HairKind.Spiky;
            float tuftLen = spiky ? 28f : kind is HairKind.Bob or HairKind.Long or HairKind.Wavy ? 6f : 11f;
            float capRx = RX + 18f, capRy = RY + 22f, capCy = HY + 16f;

            void Lock(Vector2 root, Vector2 tip, float w, float bend, Color? col = null)
            {
                g.Poly(Clump(root, tip, w, bend), col ?? c, shade);
                strands.Add((root, tip));
            }

            void Tufts(float cx, float a0, float a1, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)(n - 1)) + (float)(rng.NextDouble() - 0.5) * 0.12f;
                    var root = OnEllipse(cx, capCy, capRx * 0.82f, capRy * 0.82f, a);
                    var outward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var swirl = new Vector2(-outward.y, outward.x) * (spiky ? 4f : 12f);
                    var tip = OnEllipse(cx, capCy, capRx, capRy, a) + outward * (tuftLen + (float)rng.NextDouble() * 8f) + swirl;
                    Lock(root, tip, spiky ? 20f : 30f, i % 2 == 0 ? 8f : -8f);
                }
            }

            if (view == PaperView.Back)
            {
                if (kind == HairKind.Curly) { CurlyMass(g, c, shade, HX, HY + 12, RX + 14, RY + 18, 41, true); g.Draw(p, HairLine(c), 4f, 10f); return; }
                g.Add(HX - capRx, HY - 60, HX + capRx, capCy + capRy, (x, y) => Min(Painter.SdEllipse(x, y, HX, capCy, capRx, capRy), Painter.SdRoundRect(x, y, HX - RX + 2, HY - 52, (RX - 2) * 2f, 100, 30)), c, shade);
                if (kind != HairKind.Bald && !underHood)
                {
                    Tufts(HX, 0.45f, Mathf.PI - 0.45f, spiky ? 7 : 5);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = HX - 60 + i * 24;
                        Lock(new Vector2(x, HY - 20), new Vector2(x + (float)(rng.NextDouble() - 0.5) * 14f, HY - 62 - (i % 2) * 8), 16, i % 2 == 0 ? 4 : -4);
                    }
                }
                switch (kind)
                {
                    case HairKind.Long:
                    case HairKind.Wavy:
                        g.Add(HX - RX - 18, HY - 150, HX + RX + 18, HY, (x, y) => Painter.SdRoundRect(x, y, HX - RX - 14, HY - 124, (RX + 14) * 2f, 150, 40) + (kind == HairKind.Wavy ? Mathf.Sin(y * 0.08f) * 6f : 0f), c, shade);
                        for (int i = 0; i < 6; i++) Lock(new Vector2(HX - 76 + i * 30, HY - 100), new Vector2(HX - 76 + i * 30 + (i - 2.5f) * 3f, HY - 148 - (i % 2) * 8), 15, i % 2 == 0 ? 4 : -4);
                        break;
                    case HairKind.Bob:
                        g.Add(HX - RX - 20, HY - 70, HX + RX + 20, HY, (x, y) => Painter.SdRoundRect(x, y, HX - RX - 16, HY - 64, (RX + 16) * 2f, 90, 34), c, shade);
                        break;
                    case HairKind.Ponytail:
                        Lock(new Vector2(HX, HY + 10), new Vector2(HX + 8, HY - 120), 26, 10);
                        break;
                    case HairKind.Bun:
                        foreach (float sx in new[] { -1f, 1f }) g.Ellipse(HX + sx * 70, HY + RY + 22, 28, 28, c, shade);
                        break;
                }
                g.Draw(p, HairLine(c), 4f, 10f);
                if (kind == HairKind.Ponytail) p.InkCircle(HX + 2, HY + 4, 9, Lighten(c, 0.45f), 2.5f);
                return;
            }

            bool side = view == PaperView.Side;
            float ox = side ? -14f : 0f;

            if (kind == HairKind.Bald)
            {
                // Soft buzz cut hugging the top of the head.
                g.Add(HX - RX - 6, HY + 30, HX + RX + 6, HY + RY + 10, (x, y) => Max(Painter.SdEllipse(x, y, HX + ox, HY + 6, RX + 4, RY + 6), HY + 40 - y + (side ? Mathf.Max(0f, x - HX) * 0.5f : 0f)), c, shade);
                g.Draw(p, HairLine(c), 3.5f, 8f);
                return;
            }

            if (kind == HairKind.Curly)
            {
                CurlyMass(g, c, shade, HX + ox, HY + 46, side ? RX : RX + 10, 46, 17, false);
                if (!side) { foreach (float sx in new[] { -1f, 1f }) for (int i = 0; i < 2; i++) g.Ellipse(HX + sx * (RX + 4), HY + 20 - i * 24, 18, 16, c, shade); }
                else g.Ellipse(HX - 30, HY + 4, 18, 18, c, shade);
                g.Draw(p, HairLine(c), 4f, 9f);
                return;
            }

            // Cap over the top of the head; the bangs and side hair hang from inside it.
            float hairline = HY + 30f;
            Func<float, float, float> cap = side
                ? (x, y) => Max(Painter.SdEllipse(x, y, HX - 14, capCy, capRx, capRy), SmoothMin(hairline + (x - HX) * 0.3f - y, Painter.SdEllipse(x, y, HX - 72f, HY - 4f, 46f, 66f), 10f))
                : (x, y) => Max(Painter.SdEllipse(x, y, HX, capCy, capRx, capRy), hairline - y);
            g.Add(HX - capRx - 16, HY - 50, HX + capRx, capCy + capRy, cap, c, shade);

            if (!underHood) Tufts(HX + ox, side ? 0.6f : 0.5f, side ? Mathf.PI - 0.1f : Mathf.PI - 0.5f, spiky ? 7 : 5);

            float sweep = kind is HairKind.SidePart or HairKind.Ponytail ? 14f : 0f;
            if (side)
            {
                // Bangs fall forward over the brow; a lock hangs in front of the ear; nape tufts behind.
                Lock(new Vector2(HX + 4, HY + 60), new Vector2(HX + 66, HY + 14), 22, -8);
                Lock(new Vector2(HX + 30, HY + 66), new Vector2(HX + 82, HY + 22), 20, -6);
                Lock(new Vector2(HX - 20, HY + 56), new Vector2(HX + 36, HY + 10), 20, -6, Mul(c, 0.96f));
                if (!underHood)
                {
                    if (kind is HairKind.Long or HairKind.Wavy or HairKind.Bob)
                        Lock(new Vector2(HX - 30, HY + 40), new Vector2(HX - 22, HY - (kind == HairKind.Bob ? 60f : 120f)), 16, 4, Mul(c, 0.96f));
                    else
                        Lock(new Vector2(HX - 34, HY + 34), new Vector2(HX - 30, HY - 4), 12, 3, Mul(c, 0.96f));
                    for (int i = 0; i < 3; i++)
                        Lock(new Vector2(HX - 50 - i * 16, HY - 10), new Vector2(HX - 62 - i * 20, HY - 50 - (i % 2) * 8), 15, 4);
                }
            }
            else
            {
                // Bangs: overlapping clumps across the forehead; tips stop just above the eyes.
                bool blunt = kind == HairKind.Bob;
                float[] xs = { -64f, -42f, -20f, 2f, 24f, 46f, 66f };
                float[] tips = blunt ? new[] { 22f, 18f, 16f, 16f, 16f, 18f, 22f } : new[] { 26f, 14f, 22f, 6f, 20f, 12f, 24f };
                for (int i = 0; i < xs.Length; i++)
                {
                    float x = HX + xs[i];
                    float lean = blunt ? 0f : (i - 3) * 2.5f + sweep;
                    Lock(new Vector2(x - lean * 0.3f, HY + 64), new Vector2(x + lean, HY + tips[i]), blunt ? 16f : 15f, blunt ? 0f : (i % 2 == 0 ? 5f : -5f), i % 2 == 0 ? c : Mul(c, 0.97f));
                }
                if (!underHood)
                {
                    float sideLen = kind switch { HairKind.Long or HairKind.Wavy => 140f, HairKind.Bob => 60f, _ => 28f };
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        Lock(new Vector2(HX + sx * (RX - 4), HY + 50), new Vector2(HX + sx * (RX + 12), HY - sideLen), 18, sx * 6f);
                        Lock(new Vector2(HX + sx * (RX - 24), HY + 44), new Vector2(HX + sx * (RX - 8), HY - sideLen * 0.5f - 4f), 15, sx * 4f, Mul(c, 0.96f));
                    }
                }
            }

            g.Draw(p, HairLine(c), 4f, 9f);
            Strands(p, c, strands);

            if (kind == HairKind.Short && !underHood)
            {
                // A springy ahoge on the crown.
                var root = new Vector2(HX + ox + 6, capCy + capRy - 6);
                var tip = root + new Vector2(16, 30);
                var pts = Clump(root, tip, 6, -10);
                p.Fill(root.x - 20, root.y - 6, tip.x + 20, tip.y + 10, (x, y) => Painter.SdPolygon(pts, x, y) - 3.5f, HairLine(c));
                p.Fill(root.x - 20, root.y - 6, tip.x + 20, tip.y + 10, (x, y) => Painter.SdPolygon(pts, x, y), c);
            }
            if (kind == HairKind.SidePart && !side) p.Line(HX - 30, HY + 86, HX - 18, HY + 60, 2.2f, HairLine(c));
        }

        static void CurlyMass(Group g, Color c, Color shade, float cx, float cy, float rx, float ry, int seed, bool full)
        {
            var rng = new System.Random(seed);
            g.Ellipse(cx, cy, rx * 0.85f, ry * 0.85f, c, shade);
            int n = full ? 30 : 18;
            for (int i = 0; i < n; i++)
            {
                float a = full ? i / (float)n * Mathf.PI * 2f : Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, i / (float)(n - 1));
                float d = 0.75f + (float)rng.NextDouble() * 0.25f;
                var q = OnEllipse(cx, cy, rx * d, ry * d, a);
                float r = 17f + (float)rng.NextDouble() * 7f;
                g.Ellipse(q.x, q.y, r, r, i % 3 == 0 ? Mul(c, 0.95f) : c, shade);
            }
        }

        // ================================================================ hood + tail (onesie)

        /// <summary>Animal-ear hood worn up (onesie): drawn over the bangs; the face shows through the opening.</summary>
        public static Sprite Hood(PaperView view, Color color, Color inner) => Bake($"hood_{view}_{Key(color)}_{Key(inner)}", HeadW, HeadH, HeadPivot, p =>
        {
            var line = LineOf(color);
            var earInner = Color.Lerp(inner, new Color(1f, 0.72f, 0.74f), 0.5f);
            bool side = view == PaperView.Side;
            float ox = side ? -14f : 0f;
            var g = new Group();
            foreach (float sx in side ? new[] { -0.55f, 0.25f } : new[] { -1f, 1f })
            {
                var a = new Vector2(HX + ox + sx * 62 - 26, HY + 86);
                var b = new Vector2(HX + ox + sx * 62 + 26, HY + 86);
                var tip = new Vector2(HX + ox + sx * 78, HY + 160);
                var tri = new[] { a, b, tip };
                g.Add(Min(a.x, tip.x) - 8, a.y - 8, Max(b.x, tip.x) + 8, tip.y + 8, (x, y) => Painter.SdPolygon(tri, x, y) - 7f, color);
            }
            Func<float, float, float> hood = (x, y) => Painter.SdEllipse(x, y, HX + ox, HY + 10, RX + 30, RY + 36);
            Func<float, float, float> opening = view switch
            {
                PaperView.Front => (x, y) => Painter.SdEllipse(x, y, HX, HY - 8, RX + 6, RY + 4),
                PaperView.Side => (x, y) => Painter.SdEllipse(x, y, HX + 48, HY - 10, 58, RY + 2),
                _ => (x, y) => 1000f,
            };
            g.Add(HX - RX - 50, HY - RY - 40, HX + RX + 40, HY + RY + 50, (x, y) => Max(hood(x, y), -opening(x, y)), color);
            g.Draw(p, line, 4f, 10f);
            if (view != PaperView.Back)
            {
                foreach (float sx in side ? new[] { 0.25f } : new[] { -1f, 1f })
                {
                    var a = new Vector2(HX + ox + sx * 62 - 14, HY + 98);
                    var b = new Vector2(HX + ox + sx * 62 + 14, HY + 98);
                    var tip = new Vector2(HX + ox + sx * 74, HY + 146);
                    var tri = new[] { a, b, tip };
                    p.Fill(a.x - 4, a.y - 4, b.x + 4, tip.y + 4, (x, y) => Max(Painter.SdPolygon(tri, x, y) - 3f, -hood(x, y) - 2f), earInner);
                }
                p.Fill(HX - RX - 20, HY - RY - 20, HX + RX + 30, HY + RY + 20, (x, y) => Max(Mathf.Abs(opening(x, y) + 5f) - 5f, hood(x, y)), inner);
                p.Fill(HX - RX - 20, HY - RY - 20, HX + RX + 30, HY + RY + 20, (x, y) => Max(Mathf.Abs(opening(x, y)) - 1.8f, hood(x, y)), line);
            }
            if (view == PaperView.Front)
            {
                // Sleepy plush face on the brim.
                p.InkEllipse(HX, HY + 84, 16, 9, Lighten(color, 0.55f), 2.5f);
                p.Ellipse(HX, HY + 88, 5, 3.5f, Ink);
                foreach (float sx in new[] { -1f, 1f })
                    p.Fill(HX + sx * 34 - 9, HY + 80, HX + sx * 34 + 9, HY + 96, (x, y) => Max(Mathf.Abs(Painter.SdCircle(x, y, HX + sx * 34, HY + 94, 6)) - 1.6f, y - (HY + 92)), Ink);
            }
            else if (view == PaperView.Back) p.Line(HX, HY - RY - 20, HX, HY + RY + 30, 2f, Mul(color, 0.8f));
        });

        /// <summary>Fluffy curled onesie tail with a light tip (pivot at the base).</summary>
        public static Sprite Tail(Color color) => Bake($"tail_{Key(color)}", 140, 140, new Vector2(0.25f, 0.3f), p =>
        {
            var g = new Group();
            g.Add(20, 24, 124, 124, (x, y) => SmoothMin(Painter.SdCircle(x, y, 82, 80, 36), Painter.SdSegment(x, y, 35, 42, 68, 62, 18), 8f), color);
            g.Draw(p, LineOf(color), 3.5f, 8f);
            p.Fill(40, 40, 124, 124, (x, y) => Max(Painter.SdCircle(x, y, 90, 90, 20), Painter.SdCircle(x, y, 82, 80, 34)), Lighten(color, 0.65f));
        });

        // ================================================================ team gear (head frame)

        /// <summary>Ninja headband: cloth band across the forehead, a steel plate in front, two tails knotted at the back.</summary>
        public static Sprite Headband(PaperView view, Color cloth) => Bake($"headband_{view}_{Key(cloth)}", HeadW, HeadH, HeadPivot, p =>
        {
            var line = LineOf(cloth);
            var steel = new Color(0.82f, 0.85f, 0.9f);
            bool side = view == PaperView.Side;
            var g = new Group();
            float hcx = side ? HX - 12 : HX;
            Func<float, float, float> headShape = (x, y) => Painter.SdEllipse(x, y, hcx, HY + 16, RX + 22, RY + 26);
            float tilt = side ? 0.18f : 0f;
            Func<float, float, float> band = (x, y) => Max(headShape(x, y), Mathf.Abs(y - (HY + 52 + (HX - x) * tilt)) - 12f);
            if (view != PaperView.Front)
            {
                // Tails flutter out from the knot behind the head.
                var knot = side ? new Vector2(HX - 104, HY + 70) : new Vector2(HX, HY + 52);
                var t1 = side ? new Vector2(HX - 142, HY + 24) : new Vector2(HX - 24, HY - 30);
                var t2 = side ? new Vector2(HX - 134, HY - 8) : new Vector2(HX + 26, HY - 22);
                g.Poly(Clump(knot, t1, 11, 8), cloth);
                g.Poly(Clump(knot, t2, 10, -8), Mul(cloth, 0.92f));
                g.Ellipse(knot.x, knot.y, 13, 11, cloth);
            }
            g.Add(HX - RX - 40, HY + 20, HX + RX + 40, HY + 100, band, cloth);
            g.Draw(p, line, 3.5f, 6f);
            if (view != PaperView.Back)
            {
                float px = side ? HX + 50 : HX;
                float py = HY + 52 + (HX - px) * tilt;
                float w = side ? 14f : 30f;
                Cel(p, px - w, py - 10, px + w, py + 10, (x, y) => Painter.SdRoundRect(x, y, px - w, py - 9, w * 2f, 18, 4), steel, LineOf(steel), 2.5f, 4f);
                if (!side)
                {
                    p.Line(px - 8, py - 3, px + 8, py + 3, 2f, LineOf(steel));
                    p.Line(px - 8, py + 3, px + 8, py - 3, 2f, LineOf(steel));
                }
            }
        });

        /// <summary>Samurai kabuto: red lacquered dome over the hair, side flaps, neck guard and a gold crescent crest.</summary>
        public static Sprite Kabuto(PaperView view, Color lacquer, Color gold) => Bake($"kabuto_{view}_{Key(lacquer)}_{Key(gold)}", HeadW, HeadH, HeadPivot, p =>
        {
            bool side = view == PaperView.Side;
            float cx = side ? HX - 12 : HX;
            var dark = Mul(lacquer, 0.78f);
            var g = new Group();
            // Neck guard (back and side) or side flaps (front), then the dome, then the brim.
            if (view == PaperView.Back)
                g.Add(HX - RX - 30, HY - 30, HX + RX + 30, HY + 60, (x, y) => Painter.SdRoundRect(x, y, HX - RX - 24, HY - 24, (RX + 24) * 2f, 80, 18), dark);
            else if (side)
            {
                var guard = new[] { new Vector2(HX - 30, HY + 54), new Vector2(HX - RX - 30, HY + 54), new Vector2(HX - RX - 44, HY - 20), new Vector2(HX - 50, HY - 10) };
                g.Add(HX - RX - 50, HY - 30, HX, HY + 60, (x, y) => Painter.SdPolygon(guard, x, y) - 6f, dark);
            }
            else
                foreach (float sx in new[] { -1f, 1f })
                {
                    var flap = new[] { new Vector2(HX + sx * (RX + 4), HY + 56), new Vector2(HX + sx * (RX + 40), HY + 64), new Vector2(HX + sx * (RX + 36), HY + 20), new Vector2(HX + sx * (RX + 8), HY + 28) };
                    g.Poly(flap, dark);
                }
            g.Add(cx - RX - 36, HY + 40, cx + RX + 36, HY + RY + 112, (x, y) => Max(Painter.SdEllipse(x, y, cx, HY + 44, RX + 32, RY + 40), HY + 52 - y), lacquer);
            g.Add(cx - RX - 40, HY + 36, cx + RX + 40, HY + 66, (x, y) => Painter.SdRoundRect(x, y, cx - RX - 34, HY + 40, (RX + 34) * 2f, 20, 9), dark);
            g.Draw(p, LineOf(lacquer), 4f, 10f);
            // Lacquer ridges and rivets.
            for (int i = -2; i <= 2; i++) p.Line(cx + i * 30, HY + 62, cx + i * 16, HY + RY + 74, 1.6f, WithA(LineOf(lacquer), 0.5f));
            for (int i = -3; i <= 3; i++) p.Circle(cx + i * 26, HY + 50, 2.6f, gold);
            if (view != PaperView.Back)
            {
                float fx = side ? HX + 62 : HX;
                var cg = new Group();
                foreach (float sx in side ? new[] { 1f } : new[] { -1f, 1f })
                    cg.Poly(Clump(new Vector2(fx, HY + 66), new Vector2(fx + sx * 50, HY + 150), 9, sx * -12f), gold);
                cg.Ellipse(fx, HY + 66, 13, 11, gold);
                cg.Draw(p, LineOf(gold), 3f, 5f);
            }
        });

        // ================================================================ torso

        public const int TorsoW = 200, TorsoH = 190;
        public static readonly Vector2 TorsoPivot = new(0.5f, 34f / TorsoH);

        /// <summary>Upper body (hips to neck, ~0.29 m at scale 1). Pivot at the hips.</summary>
        public static Sprite Torso(PaperView view, TopStyle style, Color top, Color accent, float width) =>
            Bake($"torso_{style}_{view}_{Key(top)}_{Key(accent)}_{width:0.00}", TorsoW, TorsoH, TorsoPivot, p =>
        {
            float cx = 100f;
            bool front = view == PaperView.Front, back = view == PaperView.Back, side = view == PaperView.Side;
            float w = width * (side ? 0.72f : 1f);
            float bot = 46f * w, topW = 50f * w;
            var body = new[] { new Vector2(cx - bot, 22), new Vector2(cx + bot + (side ? 6f : 0f), 22), new Vector2(cx + topW, 138), new Vector2(cx - topW, 138) };
            Func<float, float, float> sdf = (x, y) => Painter.SdPolygon(body, x, y) - 14f;

            switch (style)
            {
                case TopStyle.Jacket:
                    Jacket(p, view, sdf, top, accent, cx, w);
                    return;
                case TopStyle.Cardigan:
                    Cardigan(p, view, sdf, top, accent, cx, w);
                    return;
            }

            Cel(p, 0, 0, TorsoW, TorsoH, sdf, top, LineOf(top), 4f, 10f);

            switch (style)
            {
                case TopStyle.Hoodie:
                    RibHem(p, sdf, top, cx, w);
                    if (front)
                    {
                        var pocket = new[] { new Vector2(cx - 34 * w, 30), new Vector2(cx + 34 * w, 30), new Vector2(cx + 24 * w, 70), new Vector2(cx - 24 * w, 70) };
                        p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Mathf.Abs(Painter.SdPolygon(pocket, x, y) - 5f) - 1.4f, LineOf(top));
                        HoodCollar(p, top, cx, 146, 46 * w);
                        foreach (float sx in new[] { -1f, 1f })
                        {
                            p.Line(cx + sx * 10, 140, cx + sx * 12, 104, 2.6f, Mul(top, 0.7f));
                            p.InkRoundRect(cx + sx * 12 - 3, 96, 6, 9, 2, Lighten(top, 0.5f), 1.5f);
                        }
                    }
                    else if (back) HoodBack(p, top, cx, w);
                    else HoodSide(p, top, cx);
                    break;
                case TopStyle.Sweater:
                    RibHem(p, sdf, top, cx, w);
                    p.Fill(0, 82, TorsoW, 100, (x, y) => Max(sdf(x, y) + 3f, Mathf.Abs(y - 91) - 7f), accent);
                    for (float x = cx - 40; x <= cx + 40; x += 10) p.Line(x - 3, 88, x, 94, 1.6f, Lighten(accent, 0.4f));
                    if (!side) p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Mathf.Abs(Painter.SdEllipse(x, y, cx, 150, 26, 10)) - 3f, Mul(top, 0.86f));
                    break;
                case TopStyle.Tee:
                    if (front)
                    {
                        p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Mathf.Abs(Painter.SdEllipse(x, y, cx, 150, 22, 9)) - 2.5f, Mul(top, 0.8f));
                        var star = new Vector2[10];
                        for (int i = 0; i < 10; i++)
                        {
                            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                            float rr = i % 2 == 0 ? 14f : 6f;
                            star[i] = new Vector2(cx + Mathf.Cos(a) * rr, 92 + Mathf.Sin(a) * rr);
                        }
                        p.InkPolygon(accent, 2f, star);
                    }
                    break;
                case TopStyle.Onesie:
                    if (front)
                    {
                        p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Max(Painter.SdEllipse(x, y, cx, 70, 28 * w, 42), sdf(x, y) + 4f), Lighten(top, 0.65f));
                        p.Line(cx, 136, cx, 40, 2.2f, Mul(top, 0.65f));
                        p.InkCircle(cx, 134, 4, Lighten(accent, 0.3f), 1.8f);
                    }
                    else if (side) p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Max(Painter.SdEllipse(x, y, cx + 28, 72, 14, 38), sdf(x, y) + 4f), Lighten(top, 0.65f));
                    break;
            }
        });

        static void RibHem(Painter p, Func<float, float, float> sdf, Color c, float cx, float w)
        {
            p.Fill(0, 0, TorsoW, 30, (x, y) => Max(sdf(x, y) + 3.5f, y - 26), Mul(c, 0.92f));
            p.Line(cx - 58 * w, 26, cx + 58 * w, 26, 1.6f, LineOf(c));
            for (float x = cx - 54 * w; x <= cx + 54 * w; x += 9) p.Line(x, 12, x, 22, 1.2f, WithA(LineOf(c), 0.45f));
        }

        static void HoodCollar(Painter p, Color c, float cx, float y, float half)
        {
            Cel(p, cx - half, y - 16, cx + half, y + 16, (x, yy) => Painter.SdEllipse(x, yy, cx, y, half, 14), Mul(c, 0.94f), LineOf(c), 3.5f, 6f);
            p.Ellipse(cx, y + 2, half * 0.55f, 6, Mul(c, 0.62f));
        }

        static void HoodBack(Painter p, Color c, float cx, float w)
        {
            var pts = new[] { new Vector2(cx - 40 * w, 146), new Vector2(cx + 40 * w, 146), new Vector2(cx, 76) };
            Cel(p, cx - 60, 60, cx + 60, 160, (x, y) => Painter.SdPolygon(pts, x, y) - 12f, Mul(c, 0.95f), LineOf(c), 3.5f, 8f);
            p.Line(cx, 150, cx, 86, 1.6f, WithA(LineOf(c), 0.6f));
        }

        static void HoodSide(Painter p, Color c, float cx) =>
            Cel(p, cx - 60, 100, cx, 160, (x, y) => Painter.SdEllipse(x, y, cx - 30, 134, 26, 22), Mul(c, 0.95f), LineOf(c), 3.5f, 6f);

        /// <summary>Open jacket over a hoodie, with a crossbody bag strap and a small pouch.</summary>
        static void Jacket(Painter p, PaperView view, Func<float, float, float> sdf, Color jacket, Color inner, float cx, float w)
        {
            var jl = LineOf(jacket);
            if (view == PaperView.Front)
            {
                // Inner hoodie (shows down the open front), then the two jacket panels.
                Cel(p, 0, 0, TorsoW, TorsoH, sdf, inner, LineOf(inner), 4f, 0f);
                p.Fill(0, 0, TorsoW, 30, (x, y) => Max(sdf(x, y) + 3.5f, y - 22), Mul(inner, 0.93f));
                var g = new Group();
                foreach (float sx in new[] { -1f, 1f })
                {
                    var panel = new[] { new Vector2(cx + sx * 90, 4), new Vector2(cx + sx * 12, 4), new Vector2(cx + sx * 18, 150), new Vector2(cx + sx * 90, 150) };
                    g.Add(0, 0, TorsoW, TorsoH, (x, y) => Max(Painter.SdPolygon(panel, x, y), sdf(x, y) + 0.5f), jacket);
                }
                g.Draw(p, jl, 3.5f, 10f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    // Lapel fold, hem band, flap pocket, zipper edge.
                    p.InkPolygon(Lighten(jacket, 0.25f), 2.5f, new Vector2(cx + sx * 16, 148), new Vector2(cx + sx * 40, 146), new Vector2(cx + sx * 22, 108));
                    p.Fill(0, 0, TorsoW, 30, (x, y) => Max(Max(sdf(x, y) + 3.5f, y - 24), sx * (cx - x) + 13f), Mul(jacket, 0.9f));
                    p.Line(cx + sx * 24, 58, cx + sx * 50, 58, 2f, jl);
                    p.Line(cx + sx * 26, 50, cx + sx * 26, 58, 1.6f, jl);
                    p.Line(cx + sx * 14, 8, cx + sx * 19, 146, 1.4f, WithA(jl, 0.55f));
                }
                HoodCollar(p, inner, cx, 148, 40 * w);
                foreach (float sx in new[] { -1f, 1f }) p.Line(cx + sx * 8, 140, cx + sx * 9, 106, 2.2f, Mul(inner, 0.6f));
                // Crossbody strap from the left shoulder to the right hip, and the pouch.
                p.Line(cx - 40 * w, 140, cx + 42 * w, 30, 7f, LineOf(Strap));
                p.Line(cx - 40 * w, 140, cx + 42 * w, 30, 4.5f, Strap);
                Cel(p, cx + 30 * w, 4, cx + 62 * w, 36, (x, y) => Painter.SdRoundRect(x, y, cx + 32 * w, 6, 28 * w, 28, 7), Strap, LineOf(Strap), 3f, 6f, Mul(Strap, 0.75f));
                p.Line(cx + 32 * w, 24, cx + 60 * w, 24, 1.6f, Lighten(Strap, 0.3f));
                p.InkRoundRect(cx + 43 * w, 18, 6, 9, 2, new Color(0.85f, 0.85f, 0.88f), 1.4f);
            }
            else if (view == PaperView.Back)
            {
                Cel(p, 0, 0, TorsoW, TorsoH, sdf, jacket, jl, 4f, 10f);
                p.Fill(0, 0, TorsoW, 30, (x, y) => Max(sdf(x, y) + 3.5f, y - 24), Mul(jacket, 0.9f));
                p.Line(cx - 50 * w, 120, cx + 50 * w, 120, 1.6f, WithA(jl, 0.7f));
                HoodBack(p, inner, cx, w);
                p.Line(cx + 42 * w, 140, cx - 42 * w, 30, 4.5f, Strap);
            }
            else
            {
                Cel(p, 0, 0, TorsoW, TorsoH, sdf, jacket, jl, 4f, 10f);
                p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Max(sdf(x, y) + 3f, -(x - (cx + 26))), inner);
                p.Line(cx + 26, 6, cx + 30, 146, 2f, jl);
                p.Fill(0, 0, TorsoW, 30, (x, y) => Max(sdf(x, y) + 3.5f, y - 24), Mul(jacket, 0.9f));
                HoodSide(p, inner, cx);
                p.Line(cx - 20, 140, cx + 10, 30, 4.5f, Strap);
                Cel(p, cx - 6, 4, cx + 24, 36, (x, y) => Painter.SdRoundRect(x, y, cx - 4, 6, 26, 28, 7), Strap, LineOf(Strap), 3f, 6f, Mul(Strap, 0.75f));
            }
        }

        static void Cardigan(Painter p, PaperView view, Func<float, float, float> sdf, Color cardi, Color inner, float cx, float w)
        {
            var cl = LineOf(cardi);
            if (view != PaperView.Front)
            {
                Cel(p, 0, 0, TorsoW, TorsoH, sdf, cardi, cl, 4f, 10f);
                RibHem(p, sdf, cardi, cx, w);
                if (view == PaperView.Side) p.Fill(0, 0, TorsoW, TorsoH, (x, y) => Max(sdf(x, y) + 3f, Max(-(x - (cx + 28)), 70 - y)), inner);
                return;
            }
            Cel(p, 0, 0, TorsoW, TorsoH, sdf, inner, LineOf(inner), 4f, 0f);
            var g = new Group();
            foreach (float sx in new[] { -1f, 1f })
            {
                var panel = new[] { new Vector2(cx + sx * 90, 4), new Vector2(cx + sx * 2, 4), new Vector2(cx + sx * 2, 70), new Vector2(cx + sx * 26, 150), new Vector2(cx + sx * 90, 150) };
                g.Add(0, 0, TorsoW, TorsoH, (x, y) => Max(Painter.SdPolygon(panel, x, y), sdf(x, y) + 0.5f), cardi);
            }
            g.Draw(p, cl, 3.5f, 10f);
            RibHem(p, sdf, cardi, cx, w);
            for (int b = 0; b < 3; b++) p.InkCircle(cx + 6, 22 + b * 18, 3.5f, Lighten(inner, 0.4f), 1.5f);
            p.Line(cx, 4, cx, 70, 1.6f, cl);
        }

        // ================================================================ pelvis / limbs (white base, tinted)

        /// <summary>Pants seat that bridges the hips and both thighs. Pivot at the hips.</summary>
        public static Sprite Pelvis => Bake("pelvis", 140, 80, new Vector2(0.5f, 50f / 80f), p =>
        {
            Cel(p, 24, 10, 116, 60, (x, y) => Painter.SdRoundRect(x, y, 26, 12, 88, 46, 16), Color.white, TintLine, 3.5f, 7f, TintShade);
            p.Line(70, 14, 70, 34, 1.6f, WithA(TintLine, 0.5f));
        });

        /// <summary>Sleeve / bare arm: rounded capsule with an optional cuff. Pivot at the shoulder.</summary>
        public static Sprite Limb(bool cuff) => Bake($"limb_{cuff}", 64, 124, new Vector2(0.5f, 104f / 124f), p =>
        {
            Func<float, float, float> sdf = (x, y) => Painter.SdSegment(x, y, 32, 26, 32, 104, Mathf.Lerp(13f, 15f, Mathf.Clamp01((y - 26f) / 78f)));
            Cel(p, 14, 8, 50, 120, sdf, Color.white, TintLine, 3.5f, 7f, TintShade);
            if (cuff)
            {
                p.Fill(0, 0, 64, 40, (x, y) => Max(sdf(x, y) + 2f, Mathf.Abs(y - 26) - 9f), new Color(0.93f, 0.93f, 0.95f));
                p.Line(18, 36, 46, 36, 1.4f, WithA(TintLine, 0.7f));
            }
        });

        /// <summary>Pants leg segment: 0 plain, 1 rolled cuff at the bottom, 2 cargo side pocket.</summary>
        public static Sprite PantsLeg(int variant) => Bake($"pants_{variant}", 72, 124, new Vector2(0.5f, 104f / 124f), p =>
        {
            Func<float, float, float> sdf = (x, y) => Painter.SdSegment(x, y, 36, 26, 36, 104, Mathf.Lerp(15.5f, 17f, Mathf.Clamp01((y - 26f) / 78f)));
            Cel(p, 14, 6, 58, 122, sdf, Color.white, TintLine, 3.5f, 7f, TintShade);
            if (variant == 1)
            {
                Cel(p, 14, 6, 58, 34, (x, y) => Painter.SdRoundRect(x, y, 17, 8, 38, 20, 7), new Color(0.95f, 0.95f, 0.97f), TintLine, 3f, 0f);
                p.Line(24, 18, 48, 18, 1.2f, WithA(TintLine, 0.5f));
            }
            else if (variant == 2)
            {
                Cel(p, 30, 44, 56, 82, (x, y) => Painter.SdRoundRect(x, y, 32, 46, 22, 32, 4), new Color(0.94f, 0.94f, 0.96f), TintLine, 2.5f, 0f);
                p.Line(32, 72, 54, 72, 1.6f, TintLine);
            }
        });

        /// <summary>Short sleeve / shorts leg cap (covers the top of a limb, same frame as Limb).</summary>
        public static Sprite Sleeve => Bake("sleeve", 72, 124, new Vector2(0.5f, 104f / 124f), p =>
            Cel(p, 12, 56, 60, 120, (x, y) => Painter.SdRoundRect(x, y, 15, 60, 42, 56, 16), Color.white, TintLine, 3.5f, 6f, TintShade));

        public static Sprite Skirt(bool side) => Bake(side ? "skirt_side" : "skirt_front", 200, 110, new Vector2(0.5f, 96f / 110f), p =>
        {
            float top = side ? 36f : 48f, bottom = side ? 54f : 74f;
            var pts = new[] { new Vector2(100 - top, 100), new Vector2(100 + top, 100), new Vector2(100 + bottom, 20), new Vector2(100 - bottom, 20) };
            Cel(p, 0, 0, 200, 110, (x, y) => Painter.SdPolygon(pts, x, y) - 8f, Color.white, TintLine, 3.5f, 9f, TintShade);
            for (int i = -2; i <= 2; i++) p.Line(100 + i * top * 0.42f, 94, 100 + i * bottom * 0.42f, 18, 1.4f, WithA(TintLine, 0.45f));
        });

        /// <summary>Small round hand with a thumb bump.</summary>
        public static Sprite Hand => Bake("hand", 44, 44, new Vector2(0.5f, 0.68f), p =>
        {
            var g = new Group();
            g.Ellipse(22, 20, 12, 13, Color.white, TintShade);
            g.Ellipse(31, 24, 5, 6, Color.white, TintShade);
            g.Draw(p, TintLine, 3f, 5f);
        });

        /// <summary>Chunky sneaker upper (tinted). Pivot at the ankle.</summary>
        public static Sprite ShoeUpper(bool side) => Bake(side ? "shoe_side" : "shoe_front", 96, 48, side ? new Vector2(36f / 96f, 34f / 48f) : new Vector2(0.5f, 34f / 48f), p =>
        {
            var g = new Group();
            if (side)
            {
                g.Add(10, 6, 92, 46, (x, y) => SmoothMin(Painter.SdRoundRect(x, y, 18, 10, 38, 32, 12), Painter.SdEllipse(x, y, 60, 18, 28, 12), 8f), Color.white, TintShade);
                g.Draw(p, TintLine, 3.5f, 6f);
                for (int i = 0; i < 3; i++) p.Line(42 + i * 8, 30 - i * 2, 48 + i * 8, 24 - i * 2, 2f, WithA(TintLine, 0.6f));
                p.Line(18, 36, 50, 36, 2.5f, new Color(0.78f, 0.78f, 0.82f));
            }
            else
            {
                g.Add(16, 6, 80, 46, (x, y) => SmoothMin(Painter.SdEllipse(x, y, 48, 18, 26, 13), Painter.SdRoundRect(x, y, 36, 18, 24, 22, 9), 6f), Color.white, TintShade);
                g.Draw(p, TintLine, 3.5f, 6f);
                for (int i = 0; i < 3; i++) p.Line(41, 30 - i * 5, 55, 30 - i * 5, 1.8f, WithA(TintLine, 0.55f));
            }
        });

        /// <summary>White rubber sole (not tinted).</summary>
        public static Sprite ShoeSole(bool side) => Bake(side ? "sole_side" : "sole_front", 96, 48, side ? new Vector2(36f / 96f, 34f / 48f) : new Vector2(0.5f, 34f / 48f), p =>
        {
            var sole = new Color(0.98f, 0.97f, 0.95f);
            var line = new Color(0.45f, 0.42f, 0.46f);
            if (side) Cel(p, 12, 4, 90, 14, (x, y) => Painter.SdRoundRect(x, y, 14, 4, 76, 10, 5), sole, line, 3f, 0f);
            else Cel(p, 20, 4, 76, 14, (x, y) => Painter.SdRoundRect(x, y, 22, 4, 52, 10, 5), sole, line, 3f, 0f);
        });
    }
}

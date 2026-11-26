using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// A cel-shading color set for illustrated art: base, a cooler shadow (hue drifts toward violet),
    /// a warmer light, and a darker line color in the same hue (colored line art).
    /// </summary>
    public readonly struct Tone
    {
        public readonly Color Base, Shadow, Light, Line;

        public Tone(Color c, float shadow = 0.8f, float line = 0.5f)
        {
            Base = c;
            Color.RGBToHSV(c, out var h, out var s, out var v);
            Shadow = Hsv(Toward(h, 0.72f, 0.05f), s * 1.06f + 0.06f, v * shadow);
            Light = Hsv(Toward(h, 0.12f, 0.03f), s * 0.82f, v * 1.1f + 0.04f);
            Line = Hsv(Toward(h, 0.78f, 0.07f), s * 1.05f + 0.15f, v * line * 0.82f);
            Base.a = Shadow.a = Light.a = Line.a = 1f;
        }

        public Tone(Color baseColor, Color shadow, Color light, Color line)
        {
            Base = baseColor; Shadow = shadow; Light = light; Line = line;
        }

        public Tone Darker(float k) => new(Mul(Base, k), Mul(Shadow, k), Mul(Light, k), Line);
        public Tone WithLine(Color line) => new(Base, Shadow, Light, line);

        static Color Mul(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);
        static float Toward(float h, float target, float amount)
        {
            float d = Mathf.DeltaAngle(h * 360f, target * 360f) / 360f;
            return Mathf.Repeat(h + Mathf.Clamp(d, -amount, amount), 1f);
        }
        static Color Hsv(float h, float s, float v) => Color.HSVToRGB(h, Mathf.Clamp01(s), Mathf.Clamp01(v));

        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }

    /// <summary>
    /// A shape for <see cref="ToonCanvas"/>: a signed distance function (negative inside, in drawing
    /// units) plus its bounds. Shapes combine like building blocks (union, smooth union, cut, clip).
    /// </summary>
    public readonly struct Sd
    {
        public readonly Func<Vector2, float> F;
        public readonly Rect B;

        public Sd(Func<Vector2, float> f, Rect bounds) { F = f; B = bounds; }

        public bool Valid => F != null;
        public float this[Vector2 p] => F(p);

        static Rect R(float x0, float y0, float x1, float y1) => UnityEngine.Rect.MinMaxRect(x0, y0, x1, y1);
        static Rect Join(Rect a, Rect b) => R(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        static Rect Grow(Rect a, float g) => R(a.xMin - g, a.yMin - g, a.xMax + g, a.yMax + g);

        // ---------------- primitives ----------------

        public static Sd Circle(Vector2 c, float r) => new(p => (p - c).magnitude - r, R(c.x - r, c.y - r, c.x + r, c.y + r));

        /// <summary>Ellipse (gradient-corrected approximation, accurate near the edge).</summary>
        public static Sd Ellipse(Vector2 c, float rx, float ry)
        {
            return new Sd(p =>
            {
                float x = (p.x - c.x), y = (p.y - c.y);
                float k0 = Mathf.Sqrt(x * x / (rx * rx) + y * y / (ry * ry));
                float k1 = Mathf.Sqrt(x * x / (rx * rx * rx * rx) + y * y / (ry * ry * ry * ry));
                return k1 < 1e-6f ? -Mathf.Min(rx, ry) : k0 * (k0 - 1f) / k1;
            }, R(c.x - rx, c.y - ry, c.x + rx, c.y + ry));
        }

        public static Sd Box(Vector2 c, Vector2 half, float round = 0f, float angleDeg = 0f)
        {
            float cs = Mathf.Cos(-angleDeg * Mathf.Deg2Rad), sn = Mathf.Sin(-angleDeg * Mathf.Deg2Rad);
            float ext = half.magnitude;
            return new Sd(p =>
            {
                var d = p - c;
                var q = new Vector2(Mathf.Abs(d.x * cs - d.y * sn), Mathf.Abs(d.x * sn + d.y * cs)) - half + Vector2.one * round;
                return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
            }, angleDeg == 0f ? R(c.x - half.x, c.y - half.y, c.x + half.x, c.y + half.y) : R(c.x - ext, c.y - ext, c.x + ext, c.y + ext));
        }

        /// <summary>Rounded rectangle from its bottom-left corner.</summary>
        public static Sd Rect(float x, float y, float w, float h, float round = 0f) =>
            Box(new Vector2(x + w * 0.5f, y + h * 0.5f), new Vector2(w * 0.5f, h * 0.5f), Mathf.Min(round, Mathf.Min(w, h) * 0.5f));

        public static Sd Capsule(Vector2 a, Vector2 b, float r) => Cone(a, b, r, r);

        /// <summary>A tapered capsule: radius ra at a, rb at b.</summary>
        public static Sd Cone(Vector2 a, Vector2 b, float ra, float rb)
        {
            var ab = b - a;
            float h = ab.magnitude;
            float rmax = Mathf.Max(ra, rb);
            var bounds = R(Mathf.Min(a.x, b.x) - rmax, Mathf.Min(a.y, b.y) - rmax, Mathf.Max(a.x, b.x) + rmax, Mathf.Max(a.y, b.y) + rmax);
            if (h < 1e-4f || Mathf.Abs(ra - rb) >= h)
                return new Sd(p => Mathf.Min((p - a).magnitude - ra, (p - b).magnitude - rb), bounds);
            var ey = ab / h;
            var ex = new Vector2(ey.y, -ey.x);
            float bb = (ra - rb) / h, aa = Mathf.Sqrt(1f - bb * bb);
            return new Sd(p =>
            {
                var d = p - a;
                var q = new Vector2(Mathf.Abs(Vector2.Dot(d, ex)), Vector2.Dot(d, ey));
                float k = -bb * q.x + aa * q.y;
                if (k < 0f) return q.magnitude - ra;
                if (k > aa * h) return (q - new Vector2(0f, h)).magnitude - rb;
                return aa * q.x + bb * q.y - ra;
            }, bounds);
        }

        /// <summary>A tapered brush stroke along a polyline (radius goes from r0 to r1).</summary>
        public static Sd Stroke(IList<Vector2> pts, float r0, float r1)
        {
            Sd s = default;
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += (pts[i] - pts[i - 1]).magnitude;
            float acc = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float len = (pts[i] - pts[i - 1]).magnitude;
                float ra = Mathf.Lerp(r0, r1, total > 0 ? acc / total : 0f);
                acc += len;
                float rb = Mathf.Lerp(r0, r1, total > 0 ? acc / total : 1f);
                var seg = Cone(pts[i - 1], pts[i], ra, rb);
                s = s.Valid ? s | seg : seg;
            }
            return s;
        }

        /// <summary>A quadratic curve a → b bending toward c, as a tapered stroke.</summary>
        public static Sd Curve(Vector2 a, Vector2 c, Vector2 b, float r0, float r1, int steps = 6)
        {
            var pts = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                pts[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;
            }
            return Stroke(pts, r0, r1);
        }

        public static Sd Poly(params Vector2[] v)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var p in v) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
            var pts = (Vector2[])v.Clone();
            return new Sd(p => Painter.SdPolygon(pts, p.x, p.y), R(x0, y0, x1, y1));
        }

        /// <summary>Everything (for clipping by half-planes etc.).</summary>
        public static Sd HalfPlane(Vector2 point, Vector2 outward, Rect bounds)
        {
            var n = outward.normalized;
            return new Sd(p => Vector2.Dot(p - point, n), bounds);
        }

        // ---------------- combinators ----------------

        public static Sd operator |(Sd a, Sd b)
        {
            if (!a.Valid) return b;
            if (!b.Valid) return a;
            var fa = a.F; var fb = b.F;
            return new Sd(p => Mathf.Min(fa(p), fb(p)), Join(a.B, b.B));
        }

        /// <summary>Cut b out of a.</summary>
        public static Sd operator -(Sd a, Sd b)
        {
            if (!b.Valid) return a;
            var fa = a.F; var fb = b.F;
            return new Sd(p => Mathf.Max(fa(p), -fb(p)), a.B);
        }

        /// <summary>Keep the part of a inside b.</summary>
        public static Sd operator &(Sd a, Sd b)
        {
            var fa = a.F; var fb = b.F;
            var r = R(Mathf.Max(a.B.xMin, b.B.xMin), Mathf.Max(a.B.yMin, b.B.yMin), Mathf.Min(a.B.xMax, b.B.xMax), Mathf.Min(a.B.yMax, b.B.yMax));
            if (r.width < 0 || r.height < 0) r = new UnityEngine.Rect(a.B.x, a.B.y, 0, 0);
            return new Sd(p => Mathf.Max(fa(p), fb(p)), r);
        }

        /// <summary>Union that melts the two shapes together over k units (soft joints).</summary>
        public Sd Blend(Sd b, float k)
        {
            if (!Valid) return b;
            var fa = F; var fb = b.F;
            return new Sd(p =>
            {
                float da = fa(p), db = fb(p);
                float h = Mathf.Clamp01(0.5f + 0.5f * (db - da) / k);
                return Mathf.Lerp(db, da, h) - k * h * (1f - h);
            }, Join(B, b.B));
        }

        /// <summary>Grow (positive) or shrink the shape.</summary>
        public Sd Grow(float r)
        {
            var f = F;
            return new Sd(p => f(p) - r, Grow(B, Mathf.Max(0f, r)));
        }

        /// <summary>Just the rim of the shape, w units wide (centered on the edge).</summary>
        public Sd Ring(float w)
        {
            var f = F;
            return new Sd(p => Mathf.Abs(f(p)) - w * 0.5f, Grow(B, w));
        }

        public Sd Move(Vector2 d)
        {
            var f = F;
            return new Sd(p => f(p - d), new UnityEngine.Rect(B.position + d, B.size));
        }

        /// <summary>Keep rows from y0 to y1.</summary>
        public Sd ClipY(float y0, float y1)
        {
            var f = F;
            return new Sd(p => Mathf.Max(f(p), Mathf.Max(y0 - p.y, p.y - y1)), R(B.xMin, Mathf.Max(B.yMin, y0), B.xMax, Mathf.Min(B.yMax, y1)));
        }

        public Sd ClipX(float x0, float x1)
        {
            var f = F;
            return new Sd(p => Mathf.Max(f(p), Mathf.Max(x0 - p.x, p.x - x1)), R(Mathf.Max(B.xMin, x0), B.yMin, Mathf.Min(B.xMax, x1), B.yMax));
        }

        /// <summary>Wobble the edge (organic outlines: wavy hair, leaves, cloth).</summary>
        public Sd Wave(float amp, float freq, float seed = 0f)
        {
            var f = F;
            return new Sd(p => f(p) + (Mathf.PerlinNoise(p.x * freq + seed, p.y * freq + seed * 1.7f) - 0.5f) * 2f * amp, Grow(B, amp));
        }
    }

    /// <summary>
    /// Software canvas for the game's illustrated (lofi anime) art, drawn in code. Shapes are signed
    /// distance functions in drawing units (any scale; <see cref="S"/> pixels per unit), painted with:
    /// a colored outline, a flat base, a crisp cel shadow on the side away from the light and a thin
    /// warm rim on the lit side, all anti-aliased. Light comes from the top-left.
    /// Optional transform (for lying poses): shapes are given in body space and rotated onto the canvas.
    /// Origin is bottom-left.
    /// </summary>
    public sealed class ToonCanvas
    {
        public readonly int W, H;
        /// <summary>Pixels per drawing unit.</summary>
        public readonly float S;
        /// <summary>Drawing-unit position of the canvas's bottom-left corner.</summary>
        public readonly Vector2 Origin;
        readonly Color[] _px;

        /// <summary>Default outline width in units.</summary>
        public float LineWidth = 1f;
        /// <summary>Direction toward the light (canvas space).</summary>
        public Vector2 LightDir = new Vector2(-0.5f, 0.86f).normalized;

        // Body-space transform: canvas = R(angle) * (body - pivot) + pivot + offset.
        float _cos = 1f, _sin;
        Vector2 _pivot, _offset;
        bool _xf;

        public ToonCanvas(float x0, float y0, float x1, float y1, float pxPerUnit)
        {
            S = pxPerUnit;
            Origin = new Vector2(x0, y0);
            W = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) * S));
            H = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) * S));
            _px = new Color[W * H];
        }

        public Color[] Pixels => _px;

        /// <summary>Rotate everything drawn after this by <paramref name="degrees"/> around <paramref name="pivot"/>, then move it.</summary>
        public void SetTransform(float degrees, Vector2 pivot, Vector2 offset)
        {
            _cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            _sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            _pivot = pivot; _offset = offset;
            _xf = degrees != 0f || offset != Vector2.zero;
        }

        public void ClearTransform() { _xf = false; _cos = 1f; _sin = 0f; }

        /// <summary>Body point → canvas point.</summary>
        public Vector2 ToCanvas(Vector2 b)
        {
            if (!_xf) return b;
            var d = b - _pivot;
            return new Vector2(d.x * _cos - d.y * _sin, d.x * _sin + d.y * _cos) + _pivot + _offset;
        }

        Vector2 ToBody(Vector2 c)
        {
            if (!_xf) return c;
            var d = c - _pivot - _offset;
            return new Vector2(d.x * _cos + d.y * _sin, -d.x * _sin + d.y * _cos) + _pivot;
        }

        Vector2 DirToBody(Vector2 d) => _xf ? new Vector2(d.x * _cos + d.y * _sin, -d.x * _sin + d.y * _cos) : d;

        // ---------------- pixel loop ----------------

        void Bounds(Rect b, float grow, out int x0, out int y0, out int x1, out int y1)
        {
            float bx0 = b.xMin - grow, by0 = b.yMin - grow, bx1 = b.xMax + grow, by1 = b.yMax + grow;
            if (_xf)
            {
                var c0 = ToCanvas(new Vector2(bx0, by0)); var c1 = ToCanvas(new Vector2(bx1, by0));
                var c2 = ToCanvas(new Vector2(bx0, by1)); var c3 = ToCanvas(new Vector2(bx1, by1));
                bx0 = Mathf.Min(Mathf.Min(c0.x, c1.x), Mathf.Min(c2.x, c3.x)); bx1 = Mathf.Max(Mathf.Max(c0.x, c1.x), Mathf.Max(c2.x, c3.x));
                by0 = Mathf.Min(Mathf.Min(c0.y, c1.y), Mathf.Min(c2.y, c3.y)); by1 = Mathf.Max(Mathf.Max(c0.y, c1.y), Mathf.Max(c2.y, c3.y));
            }
            x0 = Mathf.Max(0, Mathf.FloorToInt((bx0 - Origin.x) * S) - 1);
            y0 = Mathf.Max(0, Mathf.FloorToInt((by0 - Origin.y) * S) - 1);
            x1 = Mathf.Min(W - 1, Mathf.CeilToInt((bx1 - Origin.x) * S) + 1);
            y1 = Mathf.Min(H - 1, Mathf.CeilToInt((by1 - Origin.y) * S) + 1);
        }

        Vector2 Unit(int x, int y) => ToBody(new Vector2(Origin.x + (x + 0.5f) / S, Origin.y + (y + 0.5f) / S));

        public void Blend(int x, int y, Color c, float coverage)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            float a = coverage * c.a;
            if (a <= 0.0005f) return;
            ref var d = ref _px[y * W + x];
            float outA = a + d.a * (1f - a);
            if (outA <= 0.0001f) return;
            float k = d.a * (1f - a);
            d.r = (c.r * a + d.r * k) / outA;
            d.g = (c.g * a + d.g * k) / outA;
            d.b = (c.b * a + d.b * k) / outA;
            d.a = outA;
        }

        // ---------------- painting ----------------

        /// <summary>
        /// Paint a part: outline (<paramref name="line"/> units, -1 = default, 0 = none), base fill, a cel
        /// shadow where the shape seen from <paramref name="shade"/> units further from the light ends,
        /// and a rim light <paramref name="rim"/> units deep on the lit side.
        /// </summary>
        public void Paint(Sd s, Tone t, float shade = 2.2f, float rim = 0.9f, float line = -1f)
        {
            if (!s.Valid) return;
            if (line < 0f) line = LineWidth;
            Bounds(s.B, line + 1f, out int x0, out int y0, out int x1, out int y1);
            var f = s.F;
            var ld = DirToBody(LightDir);
            var sOff = -ld * shade;
            var rOff = ld * rim;
            float px = 1f / S;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = Unit(x, y);
                    float d = f(p);
                    if (d > line + px) continue;
                    if (line > 0f) Blend(x, y, t.Line, Mathf.Clamp01(0.5f - (d - line) * S));
                    float cov = Mathf.Clamp01(0.5f - d * S);
                    if (cov <= 0f) continue;
                    var c = t.Base;
                    if (shade > 0f)
                    {
                        float sh = Mathf.Clamp01(0.5f + f(p + sOff) * S);
                        if (sh > 0f) c = Color.Lerp(c, t.Shadow, sh);
                        if (rim > 0f && sh < 1f)
                        {
                            float lt = Mathf.Clamp01(0.5f + f(p + rOff) * S) * (1f - sh);
                            if (lt > 0f) c = Color.Lerp(c, t.Light, lt);
                        }
                    }
                    Blend(x, y, c, cov);
                }
        }

        /// <summary>Flat anti-aliased fill.</summary>
        public void Fill(Sd s, Color c)
        {
            if (!s.Valid) return;
            Bounds(s.B, 1f / S, out int x0, out int y0, out int x1, out int y1);
            var f = s.F;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = f(Unit(x, y));
                    if (d * S < 0.5f) Blend(x, y, c, Mathf.Clamp01(0.5f - d * S));
                }
        }

        /// <summary>Fill with a color that varies over the shape (gradients, patterns).</summary>
        public void Fill(Sd s, Func<Vector2, Color> color)
        {
            if (!s.Valid) return;
            Bounds(s.B, 1f / S, out int x0, out int y0, out int x1, out int y1);
            var f = s.F;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = Unit(x, y);
                    float d = f(p);
                    if (d * S < 0.5f) Blend(x, y, color(p), Mathf.Clamp01(0.5f - d * S));
                }
        }

        /// <summary>Soft fill: fades from full inside to nothing over <paramref name="soft"/> units past the edge (glows, blush, light pools).</summary>
        public void Soft(Sd s, Color c, float soft)
        {
            if (!s.Valid) return;
            Bounds(s.B, soft + 1f / S, out int x0, out int y0, out int x1, out int y1);
            var f = s.F;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = f(Unit(x, y));
                    if (d >= soft) continue;
                    float k = 1f - Mathf.Clamp01((d + soft) / (2f * soft));
                    Blend(x, y, c, k * k * (3f - 2f * k));
                }
        }

        /// <summary>Paint only over pixels that are already painted (fold shadows, prints, highlights).</summary>
        public void Over(Sd s, Color c, float alpha = 1f)
        {
            if (!s.Valid) return;
            Bounds(s.B, 1f / S, out int x0, out int y0, out int x1, out int y1);
            var f = s.F;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = y * W + x;
                    float under = _px[i].a;
                    if (under <= 0f) continue;
                    float d = f(Unit(x, y));
                    if (d * S >= 0.5f) continue;
                    float a = _px[i].a;
                    Blend(x, y, c, Mathf.Clamp01(0.5f - d * S) * alpha);
                    _px[i].a = a;
                }
        }

        /// <summary>Cut a hole (make pixels transparent where the shape is).</summary>
        public void Erase(Sd s)
        {
            if (!s.Valid) return;
            Bounds(s.B, 1f / S, out int x0, out int y0, out int x1, out int y1);
            var f = s.F;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float cov = Mathf.Clamp01(0.5f - f(Unit(x, y)) * S);
                    if (cov <= 0f) continue;
                    ref var p = ref _px[y * W + x];
                    p.a *= 1f - cov;
                    if (p.a < 0.002f) p = new Color(0f, 0f, 0f, 0f);
                }
        }

        /// <summary>A line (stroke) without shading.</summary>
        public void Line(Vector2 a, Vector2 b, float width, Color c) => Fill(Sd.Capsule(a, b, width * 0.5f), c);

        public void Line(IList<Vector2> pts, float w0, float w1, Color c) => Fill(Sd.Stroke(pts, w0 * 0.5f, w1 * 0.5f), c);

        /// <summary>Painterly mottling: low-frequency value variation and faint brush streaks over painted pixels.</summary>
        public void Mottle(float amount, float scale, int seed, float streaks = 0.5f, float streakAngle = 0f)
        {
            float ox = (seed % 997) * 3.17f, oy = (seed % 769) * 5.31f;
            float ca = Mathf.Cos(streakAngle * Mathf.Deg2Rad), sa = Mathf.Sin(streakAngle * Mathf.Deg2Rad);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (_px[i].a <= 0f) continue;
                    float u = x * ca + y * sa, v = -x * sa + y * ca;
                    float n = Mathf.PerlinNoise(x * scale + ox, y * scale + oy) * 0.65f + Mathf.PerlinNoise(x * scale * 2.7f + oy, y * scale * 2.7f + ox) * 0.35f;
                    float st = Mathf.PerlinNoise(u * scale * 0.5f + ox, v * scale * 7f + oy);
                    float k = 1f + (n - 0.5f) * amount + (st - 0.5f) * amount * streaks;
                    _px[i].r = Mathf.Clamp01(_px[i].r * k);
                    _px[i].g = Mathf.Clamp01(_px[i].g * k);
                    _px[i].b = Mathf.Clamp01(_px[i].b * (k * 0.96f + 0.04f));
                }
        }

        /// <summary>Copy another canvas on top (same scale), offset in pixels.</summary>
        public void Stamp(ToonCanvas src, int dx, int dy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    var c = src._px[y * src.W + x];
                    if (c.a <= 0f) continue;
                    Blend(x + dx, y + dy, new Color(c.r, c.g, c.b, 1f), c.a);
                }
        }

        /// <summary>Alpha bounds of the painted pixels (x, y, w, h), or an empty rect.</summary>
        public RectInt PaintedRect(int pad = 2)
        {
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (_px[y * W + x].a > 0.004f)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            if (x1 < 0) return new RectInt(0, 0, 1, 1);
            x0 = Mathf.Max(0, x0 - pad); y0 = Mathf.Max(0, y0 - pad);
            x1 = Mathf.Min(W - 1, x1 + pad); y1 = Mathf.Min(H - 1, y1 + pad);
            return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        /// <summary>Unit position → pixel position on this canvas.</summary>
        public Vector2 ToPixel(Vector2 unit) => (unit - Origin) * S;

        /// <summary>Texture with mipmaps (smooth when drawn smaller), transparent edges bled to avoid dark fringes.</summary>
        public Texture2D ToTexture(string name = null, bool mips = true)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, mips)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear, name = name ?? "Toon", anisoLevel = 1,
            };
            t.SetPixels(Bled(_px, W, H));
            t.Apply(mips, true);
            return t;
        }

        /// <summary>Sprite with its pivot at a drawing-unit point; <paramref name="unitsPerMeter"/> converts to world size.</summary>
        public Sprite ToSprite(Vector2 pivotUnits, float unitsPerMeter, string name = null, Vector4 border = default)
        {
            var tex = ToTexture(name);
            var pv = ToPixel(pivotUnits);
            var s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(pv.x / W, pv.y / H), S * unitsPerMeter, 0, SpriteMeshType.FullRect, border);
            if (name != null) s.name = name;
            return s;
        }

        /// <summary>Color of transparent pixels taken from their painted neighbors (alpha stays 0), so filtering never shows black fringes.</summary>
        public static Color[] Bled(Color[] src, int w, int h, int passes = 2)
        {
            var px = (Color[])src.Clone();
            for (int pass = 0; pass < passes; pass++)
            {
                var prev = (Color[])px.Clone();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (prev[i].a > 0f || prev[i].r + prev[i].g + prev[i].b > 0f) continue;
                        float r = 0, g = 0, b = 0; int n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int yy = y + dy; if (yy < 0 || yy >= h) continue;
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = x + dx; if (xx < 0 || xx >= w) continue;
                                var c = prev[yy * w + xx];
                                if (c.a <= 0f && c.r + c.g + c.b <= 0f) continue;
                                r += c.r; g += c.g; b += c.b; n++;
                            }
                        }
                        if (n > 0) px[i] = new Color(r / n, g / n, b / n, 0f);
                    }
            }
            return px;
        }
    }
}

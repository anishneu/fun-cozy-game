using System;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Tiny software canvas for painting sprites in code (anti-aliased shapes via signed
    /// distance functions). Origin is bottom-left, units are pixels.
    /// All 2D art in the game (characters, room, icons, UI shapes) is painted with this.
    /// </summary>
    public sealed class Painter
    {
        public readonly int W, H;
        readonly Color[] _px;

        /// <summary>Default outline color: a soft plum brown, never pure black (keeps the art painterly).</summary>
        public static readonly Color Ink = new(0.3f, 0.2f, 0.24f, 1f);

        public Painter(int w, int h)
        {
            W = w;
            H = h;
            _px = new Color[w * h];
        }

        public Color GetPixel(int x, int y) => (uint)x < (uint)W && (uint)y < (uint)H ? _px[y * W + x] : Color.clear;

        public void Clear(Color c)
        {
            for (int i = 0; i < _px.Length; i++) _px[i] = c;
        }

        public void Blend(int x, int y, Color c, float coverage)
        {
            if ((uint)x >= (uint)W || (uint)y >= (uint)H) return;
            float a = coverage * c.a;
            if (a <= 0f) return;
            ref var d = ref _px[y * W + x];
            float outA = a + d.a * (1f - a);
            if (outA <= 0.0001f) { d = Color.clear; return; }
            float k = d.a * (1f - a);
            d.r = (c.r * a + d.r * k) / outA;
            d.g = (c.g * a + d.g * k) / outA;
            d.b = (c.b * a + d.b * k) / outA;
            d.a = outA;
        }

        /// <summary>Fill where sdf(x, y) &lt; 0 with 1px anti-aliasing. Bounds limit the scan.</summary>
        public void Fill(float minX, float minY, float maxX, float maxY, Func<float, float, float> sdf, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - 2), y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - 2);
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX) + 2), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY) + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    if (d < 0.5f) Blend(x, y, c, Mathf.Clamp01(0.5f - d));
                }
        }

        /// <summary>Erase (make transparent) where sdf &lt; 0.</summary>
        public void Erase(float minX, float minY, float maxX, float maxY, Func<float, float, float> sdf)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - 2), y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - 2);
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX) + 2), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY) + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    if (d < 0.5f)
                    {
                        ref var p = ref _px[y * W + x];
                        p.a *= 1f - Mathf.Clamp01(0.5f - d);
                    }
                }
        }

        // ---------- SDFs ----------

        public static float SdCircle(float x, float y, float cx, float cy, float r) =>
            Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        public static float SdEllipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float nx = (x - cx) / rx, ny = (y - cy) / ry;
            return (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * Mathf.Min(rx, ry);
        }

        public static float SdRoundRect(float x, float y, float rx, float ry, float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2f);
            float qx = Mathf.Abs(x - (rx + w / 2f)) - (w / 2f - r);
            float qy = Mathf.Abs(y - (ry + h / 2f)) - (h / 2f - r);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        public static float SdSegment(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, ex = bx - ax, ey = by - ay;
            float h = Mathf.Clamp01((px * ex + py * ey) / Mathf.Max(0.0001f, ex * ex + ey * ey));
            float dx = px - ex * h, dy = py - ey * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float SdPolygon(Vector2[] v, float x, float y)
        {
            var p = new Vector2(x, y);
            float d = (p - v[0]).sqrMagnitude;
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                var e = v[j] - v[i];
                var w = p - v[i];
                var b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, b.sqrMagnitude);
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        // ---------- Shape helpers ----------

        public void Circle(float cx, float cy, float r, Color c) =>
            Fill(cx - r, cy - r, cx + r, cy + r, (x, y) => SdCircle(x, y, cx, cy, r), c);

        public void Ellipse(float cx, float cy, float rx, float ry, Color c) =>
            Fill(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) => SdEllipse(x, y, cx, cy, rx, ry), c);

        public void RoundRect(float x, float y, float w, float h, float r, Color c) =>
            Fill(x, y, x + w, y + h, (px, py) => SdRoundRect(px, py, x, y, w, h, r), c);

        public void Rect(float x, float y, float w, float h, Color c) => RoundRect(x, y, w, h, 0f, c);

        public void Line(float ax, float ay, float bx, float by, float thickness, Color c)
        {
            float r = thickness / 2f;
            Fill(Mathf.Min(ax, bx) - r, Mathf.Min(ay, by) - r, Mathf.Max(ax, bx) + r, Mathf.Max(ay, by) + r,
                (x, y) => SdSegment(x, y, ax, ay, bx, by, r), c);
        }

        public void Polygon(Color c, params Vector2[] pts)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
            Fill(minX, minY, maxX, maxY, (x, y) => SdPolygon(pts, x, y), c);
        }

        public void Ring(float cx, float cy, float r, float thickness, Color c) =>
            Fill(cx - r - thickness, cy - r - thickness, cx + r + thickness, cy + r + thickness,
                (x, y) => Mathf.Abs(SdCircle(x, y, cx, cy, r)) - thickness / 2f, c);

        /// <summary>Shape with a dark outline ("ink"): ink drawn grown by <paramref name="ink"/> px, then fill.</summary>
        public void Inked(float minX, float minY, float maxX, float maxY, Func<float, float, float> sdf, Color fill, float ink = 3f, Color? inkColor = null)
        {
            var ic = inkColor ?? Ink;
            Fill(minX - ink, minY - ink, maxX + ink, maxY + ink, (x, y) => sdf(x, y) - ink, ic);
            Fill(minX, minY, maxX, maxY, sdf, fill);
        }

        public void InkRoundRect(float x, float y, float w, float h, float r, Color fill, float ink = 3f) =>
            Inked(x, y, x + w, y + h, (px, py) => SdRoundRect(px, py, x, y, w, h, r), fill, ink);

        public void InkCircle(float cx, float cy, float r, Color fill, float ink = 3f) =>
            Inked(cx - r, cy - r, cx + r, cy + r, (x, y) => SdCircle(x, y, cx, cy, r), fill, ink);

        public void InkEllipse(float cx, float cy, float rx, float ry, Color fill, float ink = 3f) =>
            Inked(cx - rx, cy - ry, cx + rx, cy + ry, (x, y) => SdEllipse(x, y, cx, cy, rx, ry), fill, ink);

        public void InkPolygon(Color fill, float ink, params Vector2[] pts)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
            Inked(minX, minY, maxX, maxY, (x, y) => SdPolygon(pts, x, y), fill, ink);
        }

        /// <summary>Fill a shape with a linear gradient from <paramref name="a"/> (at the start of dir) to <paramref name="b"/>.</summary>
        public void FillGradient(float minX, float minY, float maxX, float maxY, Func<float, float, float> sdf, Color a, Color b, Vector2 dir)
        {
            dir = dir.sqrMagnitude > 0 ? dir.normalized : Vector2.down;
            float cx = (minX + maxX) * 0.5f, cy = (minY + maxY) * 0.5f;
            float half = Mathf.Max(1f, Mathf.Abs(dir.x) * (maxX - minX) * 0.5f + Mathf.Abs(dir.y) * (maxY - minY) * 0.5f);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - 2), y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - 2);
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX) + 2), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY) + 2);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    if (d >= 0.5f) continue;
                    float t = Mathf.Clamp01(((x + 0.5f - cx) * dir.x + (y + 0.5f - cy) * dir.y) / (2f * half) + 0.5f);
                    Blend(x, y, Color.Lerp(a, b, t), Mathf.Clamp01(0.5f - d));
                }
        }

        /// <summary>Soft shading just inside a shape's edge, strongest on the side facing <paramref name="away"/> from the light.</summary>
        public void RimShade(float minX, float minY, float maxX, float maxY, Func<float, float, float> sdf, Color shade, float width, Vector2 away)
        {
            away = away.normalized;
            float cx = (minX + maxX) * 0.5f, cy = (minY + maxY) * 0.5f;
            float half = Mathf.Max(1f, Mathf.Max(maxX - minX, maxY - minY) * 0.5f);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX)), y0 = Mathf.Max(0, Mathf.FloorToInt(minY));
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    if (d >= 0f || d < -width) continue;
                    float side = Mathf.Clamp01(((x - cx) * away.x + (y - cy) * away.y) / half * 0.8f + 0.4f);
                    float edge = 1f - (-d / width);
                    Blend(x, y, shade, edge * edge * side);
                }
        }

        public void GradientV(float x, float y, float w, float h, Color bottom, Color top)
        {
            for (int py = Mathf.Max(0, (int)y); py < Mathf.Min(H, (int)(y + h)); py++)
            {
                var c = Color.Lerp(bottom, top, (py - y) / Mathf.Max(1f, h));
                for (int px = Mathf.Max(0, (int)x); px < Mathf.Min(W, (int)(x + w)); px++) Blend(px, py, c, 1f);
            }
        }

        /// <summary>Subtle paper grain over existing pixels (keeps alpha).</summary>
        /// <summary>
        /// Painterly brush texture: low-frequency mottling plus faint directional strokes on painted
        /// pixels, so flat fills read as gouache / watercolor instead of vector shapes.
        /// </summary>
        public void Mottle(float amount, float scale, int seed, float strokes = 0.5f)
        {
            float ox = (seed % 997) * 3.17f, oy = (seed % 769) * 5.31f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (_px[i].a <= 0f) continue;
                    float n = Mathf.PerlinNoise(x * scale + ox, y * scale + oy) * 0.65f + Mathf.PerlinNoise(x * scale * 2.7f + oy, y * scale * 2.7f + ox) * 0.35f;
                    float st = Mathf.PerlinNoise(x * scale * 0.6f + ox, y * scale * 6f + oy);
                    float k = 1f + (n - 0.5f) * amount + (st - 0.5f) * amount * strokes;
                    _px[i].r = Mathf.Clamp01(_px[i].r * k);
                    _px[i].g = Mathf.Clamp01(_px[i].g * k);
                    _px[i].b = Mathf.Clamp01(_px[i].b * (k * 0.97f + 0.03f));
                }
        }

        /// <summary>Hand-inked line wobble: add to an outline's SDF so its weight swells and thins like a brush pen.</summary>
        public static float Wobble(float x, float y, float amp, float freq = 0.06f) =>
            (Mathf.PerlinNoise(x * freq + 13.1f, y * freq + 7.7f) - 0.5f) * 2f * amp;

        public void Grain(float amount, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < _px.Length; i++)
            {
                if (_px[i].a <= 0f) continue;
                float n = ((float)rng.NextDouble() - 0.5f) * amount;
                _px[i].r = Mathf.Clamp01(_px[i].r + n);
                _px[i].g = Mathf.Clamp01(_px[i].g + n);
                _px[i].b = Mathf.Clamp01(_px[i].b + n);
            }
        }

        /// <summary>Copy the color (not alpha) of painted pixels into neighboring fully transparent pixels, a few passes deep.</summary>
        void BleedTransparent(int passes = 3)
        {
            var src = (Color[])_px.Clone();
            for (int pass = 0; pass < passes; pass++)
            {
                bool any = false;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (src[i].a > 0f) continue;
                        float r = 0, g = 0, b = 0; int n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int yy = y + dy; if (yy < 0 || yy >= H) continue;
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = x + dx; if (xx < 0 || xx >= W || (dx == 0 && dy == 0)) continue;
                                var c = src[yy * W + xx];
                                if (c.a <= 0f) continue;
                                r += c.r; g += c.g; b += c.b; n++;
                            }
                        }
                        if (n == 0) continue;
                        _px[i] = new Color(r / n, g / n, b / n, 0f);
                        any = true;
                    }
                if (!any) break;
                for (int i = 0; i < _px.Length; i++) if (_px[i].a <= 0f && _px[i].r + _px[i].g + _px[i].b > 0f) src[i] = new Color(_px[i].r, _px[i].g, _px[i].b, 1e-6f);
            }
        }

        public Texture2D ToTexture(FilterMode filter = FilterMode.Bilinear)
        {
            // Mipmaps keep the art smooth when it's drawn much smaller than painted (small windows,
            // zoomed-out cameras). Transparent pixels take the color of their nearest painted
            // neighbor first so the smaller mips don't grow dark fringes.
            BleedTransparent();
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = filter == FilterMode.Bilinear ? FilterMode.Trilinear : filter, anisoLevel = 2, mipMapBias = -0.3f };
            t.SetPixels(_px);
            t.Apply(true, true);
            return t;
        }

        public Sprite ToSprite(Vector2 pivot, float pixelsPerUnit, Vector4 border = default)
        {
            return Sprite.Create(ToTexture(), new Rect(0, 0, W, H), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        }
    }
}

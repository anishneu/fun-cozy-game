using System;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Paints the drawing room's 2D lofi art in code (100 px = 1 m). Every piece has soft ink
    /// outlines and a warm, muted evening palette. Sprites are cached, so this runs once.
    /// ART: replace any method with an imported sprite of the same size/pivot.
    /// </summary>
    public static class LobbyArt
    {
        public const float Ppu = 100f;
        static readonly Vector2 Bottom = new(0.5f, 0f);

        // Palette (warm Ghibli / lofi evening).
        public static readonly Color Wall = Hex(0xEFD3B8), WallStripe = Hex(0xE7C7AA), WallDot = Hex(0xB9C2A0);
        public static readonly Color Wainscot = Hex(0x8FA58A), WainscotLine = Hex(0x768D72), Rail = Hex(0xF6E6CF);
        public static readonly Color FloorA = Hex(0xC08A58), FloorB = Hex(0xB27A4A), FloorSeam = Hex(0x7A5234);
        public static readonly Color Sofa = Hex(0x6F8FA6), SofaLight = Hex(0x88A8BE), SofaDark = Hex(0x587690);
        public static readonly Color Cream = Hex(0xF7EAD6), Peach = Hex(0xF2A98A), Mustard = Hex(0xE2AE5E);
        public static readonly Color Wood = Hex(0x9A6A48), WoodDark = Hex(0x6E4A34), Mint = Hex(0xA9CBB9);
        public static readonly Color Leaf = Hex(0x6FA67A), LeafDark = Hex(0x548A61), Pot = Hex(0xD98468);
        public static readonly Color Sage = Hex(0xE9DCC4), SageDark = Hex(0xCDBB9C), Gold = Hex(0xF2C66B);
        static readonly Color InkW = Hex(0x4A3028);

        static readonly Color[] Books = { Hex(0xD9786E), Hex(0x7FA6C9), Hex(0xEAC56E), Hex(0x8DBB8C), Hex(0xB295D6), Hex(0xEFA9B5), Hex(0xF1DFC6), Hex(0x6E8F7E) };

        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
        static Color Mul(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);
        static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);

        static Sprite Make(string key, int w, int h, Vector2 pivot, Action<Painter> draw) => SpriteKit.Get("lobby3_" + key, () =>
        {
            var p = new Painter(w, h);
            draw(p);
            p.Grain(0.018f, key.GetHashCode());
            return p.ToSprite(pivot, Ppu);
        });

        /// <summary>Soft painted volume: warm ink outline, light from the top-left, shade bottom-right.</summary>
        static void Soft(Painter p, float minX, float minY, float maxX, float maxY, Func<float, float, float> sdf, Color c, float ink = 2.5f, float shade = 0.8f)
        {
            if (ink > 0f) p.Fill(minX - ink, minY - ink, maxX + ink, maxY + ink, (x, y) => sdf(x, y) - ink, InkW);
            p.FillGradient(minX, minY, maxX, maxY, sdf, Lighten(c, 0.16f), Mul(c, 0.95f), new Vector2(0.45f, -1f));
            p.RimShade(minX, minY, maxX, maxY, sdf, Mul(c, shade), Mathf.Clamp(Mathf.Min(maxX - minX, maxY - minY) * 0.22f, 4f, 16f), new Vector2(0.6f, -0.8f));
        }

        static void SoftRect(Painter p, float x, float y, float w, float h, float r, Color c, float ink = 2.5f, float shade = 0.8f) =>
            Soft(p, x, y, x + w, y + h, (px, py) => Painter.SdRoundRect(px, py, x, y, w, h, r), c, ink, shade);

        static void SoftEllipse(Painter p, float cx, float cy, float rx, float ry, Color c, float ink = 2.5f, float shade = 0.8f) =>
            Soft(p, cx - rx, cy - ry, cx + rx, cy + ry, (x, y) => Painter.SdEllipse(x, y, cx, cy, rx, ry), c, ink, shade);

        static void Glow(Painter p, float cx, float cy, float r, Color c, float strength)
        {
            for (int y = Mathf.Max(0, (int)(cy - r)); y < Mathf.Min(p.H, (int)(cy + r)); y++)
                for (int x = Mathf.Max(0, (int)(cx - r)); x < Mathf.Min(p.W, (int)(cx + r)); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r;
                    if (d < 1f) p.Blend(x, y, c, (1f - d) * (1f - d) * strength);
                }
        }

        // ---------------- Room shell ----------------

        /// <summary>Back wall 12.4 x 3.3 m with holes for the window and the door.</summary>
        public static Sprite BackWall => Make("wall", 1240, 330, Bottom, p =>
        {
            p.GradientV(0, 0, 1240, 330, Hex(0xE8C6A8), Hex(0xF4DEC6));
            // Tiny sprig wallpaper.
            for (int y = 112; y < 316; y += 34)
                for (int x = (y / 34) % 2 * 22 + 8; x < 1240; x += 44)
                {
                    var col = new Color(WallDot.r, WallDot.g, WallDot.b, 0.55f);
                    p.Line(x, y - 5, x, y + 5, 1.4f, col);
                    p.Ellipse(x - 3.5f, y + 2, 3.5f, 1.8f, col);
                    p.Ellipse(x + 3.5f, y - 1, 3.5f, 1.8f, col);
                    p.Circle(x, y + 6, 1.6f, new Color(0.93f, 0.65f, 0.6f, 0.6f));
                }
            // Warm window light spilling onto the wall, soft corner shade and ceiling shadow.
            Glow(p, 750, 170, 360, new Color(1f, 0.92f, 0.72f), 0.45f);
            Glow(p, 120, 300, 260, new Color(1f, 0.82f, 0.6f), 0.18f);
            for (int x = 0; x < 1240; x++)
            {
                float edge = Mathf.Min(x, 1240 - x) / 220f;
                if (edge < 1f) p.Fill(x, 0, x + 1, 330, (px, py) => -1, new Color(0.35f, 0.2f, 0.18f, (1f - edge) * 0.14f));
            }
            for (int y = 290; y < 330; y++) p.Fill(0, y, 1240, y + 1, (px, py) => -1, new Color(0.35f, 0.2f, 0.18f, (y - 290) / 40f * 0.18f));

            // Sage wainscot panels with bevels, cream rail and a wooden baseboard.
            p.GradientV(0, 0, 1240, 92, Mul(Wainscot, 0.9f), Wainscot);
            for (int x = 10; x < 1240; x += 70)
            {
                p.RoundRect(x, 20, 58, 60, 4, Mul(Wainscot, 0.94f));
                p.Line(x + 2, 78, x + 56, 78, 2f, Lighten(Wainscot, 0.25f));
                p.Line(x + 2, 22, x + 56, 22, 2f, Mul(Wainscot, 0.78f));
                p.Line(x + 56, 22, x + 56, 78, 2f, Mul(Wainscot, 0.82f));
            }
            p.Rect(0, 88, 1240, 10, Rail);
            p.Rect(0, 88, 1240, 2, Mul(Rail, 0.82f));
            p.Rect(0, 0, 1240, 16, WoodDark);
            p.Rect(0, 14, 1240, 2, Lighten(WoodDark, 0.25f));

            // Picture frames.
            Frame(p, 430, 182, 80, 62, 0);
            Frame(p, 575, 196, 60, 78, 1);
            Frame(p, 236, 268, 64, 46, 2);
            Frame(p, 300, 204, 54, 54, 3);
            // Hanging pothos by the window (a little shelf with trailing vines).
            WallShelfPlant(p, 900, 236);
            p.InkRoundRect(1222, 120, 14, 28, 4, Cream, 2);
            p.InkRoundRect(165, 30, 22, 16, 4, Cream, 2);

            // Window and door openings.
            p.Erase(680, 105, 820, 225, (x, y) => Painter.SdRoundRect(x, y, 685, 110, 130, 110, 6));
            p.Erase(1095, 0, 1215, 222, (x, y) => Painter.SdRoundRect(x, y, 1100, -10, 110, 230, 4));
        });

        static void Frame(Painter p, float cx, float cy, float w, float h, int kind)
        {
            SoftRect(p, cx - w / 2, cy - h / 2, w, h, 4, Wood, 2.5f);
            float x0 = cx - w / 2 + 7, y0 = cy - h / 2 + 7, iw = w - 14, ih = h - 14;
            switch (kind)
            {
                case 0: // rolling hills under a peach sky
                    p.GradientV(x0, y0, iw, ih, Hex(0xF6C9A0), Hex(0x9EC3D9));
                    p.Fill(x0, y0, x0 + iw, y0 + ih, (x, y) => Mathf.Max(y - (y0 + 16 + Mathf.Sin((x - x0) * 0.09f) * 5f), -(y - y0)), Hex(0x7FAE7A));
                    p.Fill(x0, y0, x0 + iw, y0 + ih, (x, y) => Mathf.Max(y - (y0 + 9 + Mathf.Sin((x - x0) * 0.13f + 2f) * 4f), -(y - y0)), Hex(0x5F9466));
                    p.Circle(cx + 14, cy + 10, 6, Hex(0xFFF1D0));
                    break;
                case 1: // a little potted fern print
                    p.Rect(x0, y0, iw, ih, Hex(0xEDE3CF));
                    for (int i = 0; i < 5; i++) PaintLeaf(p, new Vector2(cx, cy - 12), new Vector2(cx + (i - 2) * 9, cy + 18 - Mathf.Abs(i - 2) * 6), 4f, i % 2 == 0 ? Leaf : LeafDark, 1.2f);
                    p.InkRoundRect(cx - 8, cy - 24, 16, 12, 3, Pot, 1.5f);
                    break;
                case 2: // sleepy cat on a moon
                    p.GradientV(x0, y0, iw, ih, Hex(0x5D5A86), Hex(0x2F3460));
                    p.Circle(cx - 14, cy + 2, 16, Hex(0xF6E3B4));
                    p.Circle(cx - 6, cy + 8, 14, Hex(0x2F3460));
                    p.Ellipse(cx + 18, cy - 10, 14, 7, Hex(0x2A2230));
                    p.Polygon(Hex(0x2A2230), new Vector2(cx + 26, cy - 6), new Vector2(cx + 30, cy + 2), new Vector2(cx + 32, cy - 6));
                    for (int i = 0; i < 6; i++) p.Circle(x0 + 8 + i * 13, y0 + ih - 6 - (i % 2) * 8, 1.2f, Color.white);
                    break;
                default: // sun
                    p.Rect(x0, y0, iw, ih, Hex(0xF4E4C8));
                    p.Circle(cx, cy, 11, Hex(0xE68A70));
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; p.Line(cx + Mathf.Cos(a) * 14, cy + Mathf.Sin(a) * 14, cx + Mathf.Cos(a) * 18, cy + Mathf.Sin(a) * 18, 2f, Hex(0xE68A70)); }
                    break;
            }
        }

        static void WallShelfPlant(Painter p, float cx, float y)
        {
            SoftRect(p, cx - 40, y - 6, 80, 8, 2, Wood, 2f);
            p.InkRoundRect(cx - 34, y - 14, 4, 10, 1, WoodDark, 1f); p.InkRoundRect(cx + 30, y - 14, 4, 10, 1, WoodDark, 1f);
            SoftRect(p, cx - 14, y + 2, 28, 22, 6, Pot, 2f);
            var rng = new System.Random(5);
            foreach (float dir in new[] { -1f, 1f, -0.4f })
            {
                float x = cx + dir * 10, yy = y + 6;
                for (int i = 0; i < 9; i++)
                {
                    float nx = x + dir * (4 + (float)rng.NextDouble() * 4), ny = yy - 9;
                    p.Line(x, yy, nx, ny, 1.4f, LeafDark);
                    PaintLeaf(p, new Vector2(nx, ny), new Vector2(nx + dir * 8, ny - 4 + (i % 2) * 6), 4.5f, i % 2 == 0 ? Leaf : Hex(0x86B884), 1.4f);
                    x = nx; yy = ny;
                }
            }
            for (int i = 0; i < 4; i++) PaintLeaf(p, new Vector2(cx, y + 20), new Vector2(cx + (i - 1.5f) * 10, y + 34), 5f, i % 2 == 0 ? Leaf : LeafDark, 1.4f);
        }

        /// <summary>Floor 12.4 x 6 m of honey wood planks (lies flat).</summary>
        public static Sprite Floor => Make("floor", 1240, 600, new Vector2(0.5f, 0.5f), p =>
        {
            var rng = new System.Random(4);
            const int rowH = 24, plank = 180;
            for (int row = 0; row < 600 / rowH + 1; row++)
            {
                int y = row * rowH;
                int offset = rng.Next(0, plank);
                for (int x = -offset; x < 1240; x += plank)
                {
                    var c = Color.Lerp(FloorA, FloorB, (float)rng.NextDouble());
                    p.GradientV(x, y, plank, rowH, Mul(c, 0.95f), Lighten(c, 0.05f));
                    // Wood grain: soft wavy lines and the odd knot.
                    for (int g = 0; g < 3; g++)
                    {
                        float gy = y + 5 + g * 7 + (float)rng.NextDouble() * 2f;
                        float ph = (float)rng.NextDouble() * 6f;
                        float px0 = x + 4, py0 = gy;
                        for (int s = 1; s <= 12; s++)
                        {
                            float px1 = x + 4 + s * (plank - 8) / 12f, py1 = gy + Mathf.Sin(s * 0.7f + ph) * 1.4f;
                            p.Line(px0, py0, px1, py1, 1f, new Color(0.45f, 0.27f, 0.15f, 0.16f));
                            px0 = px1; py0 = py1;
                        }
                    }
                    if (rng.NextDouble() < 0.18) { float kx = x + 20 + (float)rng.NextDouble() * (plank - 40); p.Ellipse(kx, y + rowH / 2f, 6, 3, new Color(0.42f, 0.25f, 0.14f, 0.35f)); p.Ellipse(kx, y + rowH / 2f, 2.5f, 1.2f, new Color(0.35f, 0.2f, 0.1f, 0.5f)); }
                    p.Rect(x, y, 2, rowH, FloorSeam);
                    p.Rect(x + 2, y + rowH - 3, plank - 2, 2, new Color(1f, 0.9f, 0.75f, 0.12f));
                }
                p.Rect(0, y, 1240, 2, FloorSeam);
            }
            // Darker toward the back wall for depth, warm light pooling in the middle.
            for (int y = 0; y < 600; y++)
            {
                float a = Mathf.Clamp01((y - 360) / 240f) * 0.22f;
                if (a > 0) p.Fill(0, y, 1240, y + 1, (px, py) => -1, new Color(0.3f, 0.16f, 0.12f, a));
            }
            Glow(p, 620, 330, 560, new Color(1f, 0.85f, 0.6f), 0.18f);
        });

        /// <summary>Oval braided rug.</summary>
        public static Sprite Rug => Make("rug", 380, 220, new Vector2(0.5f, 0.5f), p =>
        {
            var rings = new[] { Hex(0xEBDCC2), Hex(0xD99A8A), Hex(0xA9BE9A), Hex(0xE7BF7A), Hex(0xC9877A), Hex(0xEBDCC2), Hex(0x9DB3C4), Hex(0xE7BF7A), Hex(0xD99A8A) };
            p.Ellipse(190, 106, 188, 106, new Color(0.25f, 0.12f, 0.08f, 0.25f));
            for (int i = 0; i < rings.Length; i++)
            {
                float rx = 186 - i * 19f, ry = 106 - i * 11f;
                if (rx <= 4) break;
                rings[i] = Color.Lerp(rings[i], Hex(0xEBDCC2), 0.35f);
                p.Ellipse(190, 110, rx, ry, rings[i]);
                // Braid texture: slanted stitches around the ring.
                int n = (int)(rx * 0.5f);
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    float sx = 190 + Mathf.Cos(a) * (rx - 5), sy = 110 + Mathf.Sin(a) * (ry - 3);
                    p.Line(sx - 2, sy - 2, sx + 2, sy + 2, 1.6f, Mul(rings[i], 0.85f));
                }
            }
        });

        public static Sprite LightPatch => Make("lightpatch", 240, 200, new Vector2(0.5f, 0.5f), p =>
        {
            var pts = new[] { new Vector2(60, 200), new Vector2(180, 200), new Vector2(240, 0), new Vector2(0, 0) };
            for (int y = 0; y < 200; y++)
                for (int x = 0; x < 240; x++)
                {
                    float d = -Painter.SdPolygon(pts, x + 0.5f, y + 0.5f);
                    if (d > 0) p.Blend(x, y, Color.white, Mathf.Clamp01(d / 30f) * (0.4f + y / 400f));
                }
        });

        // ---------------- Furniture (upright, pivot bottom-center) ----------------

        public static Sprite SofaSprite => Make("sofa", 340, 135, Bottom, p =>
        {
            p.Ellipse(170, 6, 166, 7, new Color(0.25f, 0.12f, 0.08f, 0.3f));
            p.InkRoundRect(36, 0, 10, 16, 3, WoodDark, 2); p.InkRoundRect(294, 0, 10, 16, 3, WoodDark, 2);
            SoftRect(p, 18, 46, 304, 86, 30, SofaDark);                                  // back
            for (int i = 0; i < 3; i++)
            {
                SoftRect(p, 34 + i * 92, 60, 88, 66, 22, SofaLight);                     // puffy back cushions
                p.Circle(78 + i * 92, 96, 2.2f, Mul(SofaLight, 0.7f));
            }
            SoftRect(p, 22, 12, 296, 50, 16, Sofa);                                      // base
            for (int i = 0; i < 3; i++)
            {
                SoftRect(p, 44 + i * 84, 44, 84, 28, 12, SofaLight);                     // seat cushions
                p.Line(50 + i * 84, 66, 122 + i * 84, 66, 1.6f, Lighten(SofaLight, 0.35f));
            }
            SoftRect(p, 2, 12, 48, 84, 22, Sofa);                                        // arms
            SoftRect(p, 290, 12, 48, 84, 22, Sofa);
            // Pillows: peach with a stitched seam, cream with a little heart.
            Soft(p, 50, 64, 100, 110, (x, y) => Painter.SdRoundRect(x, y, 52, 66, 46, 42, 16) - Mathf.Sin(Mathf.Atan2(y - 87, x - 75) * 4f) * 1.5f, Peach);
            p.Line(75, 72, 75, 104, 1.6f, Mul(Peach, 0.75f));
            Soft(p, 246, 62, 296, 108, (x, y) => Painter.SdRoundRect(x, y, 248, 64, 44, 42, 16), Cream);
            p.Circle(266, 87, 5, Hex(0xE68A80)); p.Circle(274, 87, 5, Hex(0xE68A80));
            p.Polygon(Hex(0xE68A80), new Vector2(261.5f, 85), new Vector2(278.5f, 85), new Vector2(270, 75));
            // Knitted throw draped over the right arm, with cable stitches and tassels.
            Soft(p, 284, 20, 340, 104, (x, y) => Painter.SdRoundRect(x, y, 286, 22, 52, 80, 10), Mustard);
            for (int k = 0; k < 3; k++)
                for (float y = 30; y < 98; y += 8)
                {
                    float x = 296 + k * 15;
                    p.Line(x - 3, y, x, y + 4, 1.6f, Mul(Mustard, 0.75f));
                    p.Line(x + 3, y, x, y + 4, 1.6f, Mul(Mustard, 0.75f));
                }
            for (int k = 0; k < 6; k++) p.Line(290 + k * 9, 22, 290 + k * 9, 12, 2f, Mul(Mustard, 0.8f));
        });

        public static Sprite ArmchairSprite => Make("armchair", 125, 130, Bottom, p =>
        {
            p.Ellipse(62, 5, 60, 5, new Color(0.25f, 0.12f, 0.08f, 0.3f));
            p.InkRoundRect(22, 0, 8, 14, 3, WoodDark, 2); p.InkRoundRect(95, 0, 8, 14, 3, WoodDark, 2);
            var back = Hex(0xCC9252);
            SoftRect(p, 12, 44, 101, 84, 30, back);
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) p.Circle(44 + i * 36, 80 + j * 24, 2.4f, Mul(back, 0.7f));
            SoftRect(p, 14, 12, 97, 48, 16, Mustard);
            SoftRect(p, 24, 44, 77, 24, 11, Lighten(Mustard, 0.2f));
            SoftRect(p, 0, 12, 32, 76, 15, Mustard);
            SoftRect(p, 93, 12, 32, 76, 15, Mustard);
            // Crocheted granny-square cushion.
            SoftRect(p, 42, 66, 42, 38, 10, Hex(0xA9CBB9));
            p.Fill(42, 66, 84, 104, (x, y) => Mathf.Abs(Painter.SdRoundRect(x, y, 50, 74, 26, 22, 4)) - 2f, Hex(0xF2D17F));
            p.Circle(63, 85, 5, Hex(0xE68A80));
        });

        public static Sprite CoffeeTableSprite => Make("table", 200, 95, Bottom, p =>
        {
            p.Ellipse(100, 5, 96, 5, new Color(0.25f, 0.12f, 0.08f, 0.3f));
            SoftRect(p, 18, 0, 12, 40, 4, WoodDark, 2f); SoftRect(p, 170, 0, 12, 40, 4, WoodDark, 2f);
            SoftRect(p, 4, 34, 192, 18, 7, Wood);
            p.Line(14, 46, 186, 46, 1.4f, Lighten(Wood, 0.3f));
            for (int i = 0; i < 4; i++) p.Line(24 + i * 44, 39, 54 + i * 44, 40, 1f, Mul(Wood, 0.8f));
            // Mug (steam rises from here), teapot, flower vase, books.
            SoftRect(p, 30, 52, 22, 24, 6, Cream, 2f); p.Ring(55, 64, 6, 3, Cream); p.Ellipse(41, 73, 8, 2.5f, Hex(0x8A5A3C));
            Soft(p, 66, 52, 112, 86, (x, y) => Mathf.Min(Painter.SdEllipse(x, y, 88, 66, 20, 15), Painter.SdSegment(x, y, 106, 70, 116, 80, 3.5f)), Hex(0xE7E0CF), 2f);
            p.Ring(68, 68, 7, 3.5f, Hex(0xC9B9A0));
            p.InkEllipse(88, 81, 10, 3.5f, Hex(0xD9C9AE), 2f); p.InkCircle(88, 86, 3.5f, Hex(0xE68A80), 1.5f);
            p.Line(78, 66, 98, 66, 2f, Hex(0x8DBB8C));
            Soft(p, 120, 52, 156, 72, (x, y) => Mathf.Min(Painter.SdRoundRect(x, y, 122, 52, 34, 9, 3), Painter.SdRoundRect(x, y, 125, 61, 30, 9, 3)), Books[1], 2f);
            SoftRect(p, 166, 52, 20, 22, 7, Hex(0x9DB3C4), 2f);
            for (int i = 0; i < 3; i++)
            {
                var tip = new Vector2(170 + i * 6, 88 + (i % 2) * 5);
                p.Line(176, 72, tip.x, tip.y, 1.4f, LeafDark);
                p.InkCircle(tip.x, tip.y, 4f, i == 1 ? Hex(0xF2D17F) : Cream, 1.4f);
                p.Circle(tip.x, tip.y, 1.6f, Gold);
            }
        });

        public static Sprite TvSprite => Make("tv", 180, 175, Bottom, p =>
        {
            SoftRect(p, 4, 0, 172, 62, 8, Wood);
            SoftRect(p, 14, 10, 70, 42, 6, WoodDark, 2f); SoftRect(p, 96, 10, 70, 42, 6, WoodDark, 2f);
            p.InkCircle(75, 31, 3, Gold, 1.5f); p.InkCircle(105, 31, 3, Gold, 1.5f);
            p.Line(70, 150, 40, 175, 3, InkW); p.Line(110, 150, 140, 175, 3, InkW);
            p.InkCircle(40, 173, 3, Gold, 1.5f); p.InkCircle(140, 173, 3, Gold, 1.5f);
            SoftRect(p, 14, 60, 152, 96, 22, Hex(0xEBDCC5));
            SoftRect(p, 26, 70, 108, 76, 16, Hex(0x3A303C), 2f);
            SoftEllipse(p, 150, 128, 6, 6, Hex(0xC98F55), 2f); SoftEllipse(p, 150, 106, 6, 6, Hex(0xC98F55), 2f);
            for (int i = 0; i < 4; i++) p.Line(142, 80 + i * 4, 158, 80 + i * 4, 1.4f, Mul(Hex(0xEBDCC5), 0.7f));
            p.Erase(0, 0, 180, 175, (x, y) => Painter.SdRoundRect(x, y, 32, 76, 96, 64, 12));
            // Small cactus friend on top.
            SoftRect(p, 120, 156, 18, 12, 4, Pot, 1.5f);
            SoftRect(p, 123, 166, 12, 9, 5, Leaf, 1.5f);
        });

        /// <summary>Animated screen sprite that sits in the TV's screen hole (tinted at runtime).</summary>
        public static Sprite TvScreen => Make("tvscreen", 100, 68, new Vector2(0.5f, 0.5f), p =>
        {
            p.RoundRect(0, 0, 100, 68, 12, Color.white);
            for (int y = 2; y < 68; y += 4) p.Rect(0, y, 100, 1.4f, new Color(0, 0, 0, 0.12f));
            p.Ellipse(30, 48, 16, 8, new Color(1, 1, 1, 0.35f));
        });

        public static Sprite CounterSprite => Make("counter", 110, 150, Bottom, p =>
        {
            SoftRect(p, 6, 0, 98, 92, 6, Mint);
            p.Line(55, 8, 55, 84, 2.5f, Mul(Mint, 0.7f));
            p.InkCircle(47, 50, 3, Gold, 1.5f); p.InkCircle(63, 50, 3, Gold, 1.5f);
            SoftRect(p, 0, 86, 110, 12, 3, Wood);
            SoftRect(p, 26, 98, 50, 50, 12, Hex(0xD96A5E));                    // coffee machine
            p.InkRoundRect(34, 104, 34, 16, 4, Hex(0x3A2E36), 2f);
            p.Circle(66, 136, 4, Hex(0x99E6A6));
            SoftRect(p, 42, 104, 16, 14, 3, Cream, 2f);                        // mug under the spout
            SoftRect(p, 82, 98, 18, 26, 6, Hex(0xBFA0E6), 2f);                 // jar
            p.InkRoundRect(84, 122, 14, 5, 2, Hex(0xE7D3B0), 1.5f);
            SoftRect(p, 6, 98, 16, 14, 4, Pot, 1.5f);                          // herb pot
            for (int i = 0; i < 4; i++) PaintLeaf(p, new Vector2(14, 110), new Vector2(8 + i * 5, 124 + (i % 2) * 4), 3f, i % 2 == 0 ? Leaf : LeafDark, 1.2f);
        });

        public static Sprite BookshelfSprite => Make("shelf", 125, 190, Bottom, p =>
        {
            SoftRect(p, 2, 0, 121, 184, 6, Wood);
            p.GradientV(10, 8, 105, 168, Mul(WoodDark, 0.8f), WoodDark);
            var rng = new System.Random(11);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 10 + shelf * 56;
                p.Rect(8, y - 4, 109, 6, Lighten(Wood, 0.1f));
                float x = 14;
                while (x < 104)
                {
                    float bw = 10 + rng.Next(0, 8), bh = 30 + rng.Next(0, 14);
                    if (shelf == 1 && x > 66) { SoftRect(p, x + 4, y, 22, 18, 6, Pot, 2f); Succulent(p, x + 15, y + 16, 16); break; }
                    if (shelf == 0 && x > 80) { SoftRect(p, x, y, 22, 26, 3, Wood, 2f); p.Rect(x + 4, y + 4, 14, 18, Hex(0xF6C9A0)); break; }
                    var col = Books[rng.Next(Books.Length)];
                    float lean = rng.NextDouble() < 0.15 ? 6f : 0f;
                    Soft(p, x, y, x + bw + lean, y + bh, (px, py) => Painter.SdRoundRect(px - (py - y) / bh * lean, py, x, y, bw, bh, 2), col, 1.6f);
                    p.Rect(x + 2, y + bh * 0.7f, bw - 4, 2, Lighten(col, 0.5f));
                    x += bw + 1.5f;
                }
            }
            // Trailing pothos from a pot on top.
            SoftRect(p, 70, 184, 30, 6, 2, Pot, 1.5f);
            var r2 = new System.Random(3);
            float vx = 98, vy = 186;
            for (int i = 0; i < 14; i++)
            {
                float nx = vx + 2 + (float)r2.NextDouble() * 3f, ny = vy - 11;
                p.Line(vx, vy, nx, ny, 1.4f, LeafDark);
                PaintLeaf(p, new Vector2(nx, ny), new Vector2(nx + ((i % 2) * 2 - 1) * 9, ny - 3), 4.5f, i % 3 == 0 ? Hex(0x86B884) : Leaf, 1.4f);
                vx = nx; vy = ny;
            }
            for (int i = 0; i < 5; i++) PaintLeaf(p, new Vector2(85, 186), new Vector2(72 + i * 7, 186 + 4 + (i % 2) * 3), 4f, i % 2 == 0 ? Leaf : LeafDark, 1.2f);
        });

        public static Sprite FloorLampSprite => Make("lamp", 70, 190, Bottom, p =>
        {
            SoftEllipse(p, 35, 6, 24, 6, WoodDark, 2f);
            SoftRect(p, 32, 6, 6, 140, 3, Wood, 1.5f);
            Glow(p, 35, 150, 34, new Color(1f, 0.9f, 0.6f), 0.6f);
            Soft(p, 10, 140, 60, 186, (x, y) => Painter.SdPolygon(new[] { new Vector2(10, 140), new Vector2(60, 140), new Vector2(48, 186), new Vector2(22, 186) }, x, y), Hex(0xFFE1A6), 2.5f, 0.88f);
            p.Line(12, 142, 58, 142, 3f, Hex(0xFFF4D8));
            for (int i = 0; i < 5; i++) p.Line(18 + i * 9, 146, 24 + i * 6, 182, 1f, new Color(0.9f, 0.7f, 0.4f, 0.4f));
        });

        /// <summary>A pointed leaf from base to tip with a midrib.</summary>
        public static void PaintLeaf(Painter p, Vector2 b, Vector2 tip, float width, Color fill, float ink = 2.5f)
        {
            var dir = tip - b;
            var n = new Vector2(-dir.y, dir.x).normalized;
            var pts = new Vector2[18];
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                float wdt = width * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.08f)), 0.75f);
                pts[i] = b + dir * t + n * wdt;
                pts[17 - i] = b + dir * t - n * wdt;
            }
            p.InkPolygon(fill, ink, pts);
            p.Line(b.x, b.y, b.x + dir.x * 0.9f, b.y + dir.y * 0.9f, 1.6f, Color.Lerp(fill, InkW, 0.35f));
        }

        static void Succulent(Painter p, float cx, float baseY, float size)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(0.35f, Mathf.PI - 0.35f, i / 6f);
                PaintLeaf(p, new Vector2(cx, baseY), new Vector2(cx + Mathf.Cos(a) * size, baseY + Mathf.Sin(a) * size * 1.1f), size * 0.22f,
                    i % 2 == 0 ? Leaf : LeafDark, 2f);
            }
        }

        public static Sprite PlantSprite(int variant) => Make("plant2_" + variant, 120, 180, Bottom, p =>
        {
            var rng = new System.Random(variant * 7 + 3);
            if (variant % 2 == 0)
            {
                // Monstera: big split leaves on long stems.
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.Lerp(-1.0f, 1.0f, i / 6f) + (float)(rng.NextDouble() - 0.5) * 0.2f;
                    float len = 70 + rng.Next(0, 50);
                    var stemTop = new Vector2(60 + Mathf.Sin(a) * len * 0.75f, 48 + Mathf.Cos(a) * len * 0.75f);
                    p.Line(60, 46, stemTop.x, stemTop.y, 3, LeafDark);
                    var tip = stemTop + new Vector2(Mathf.Sin(a * 1.4f), Mathf.Cos(a * 1.4f) - 0.35f).normalized * 40f;
                    var col = i % 2 == 0 ? Leaf : LeafDark;
                    PaintLeaf(p, stemTop, tip, 19, col);
                    // Monstera splits.
                    var d = (tip - stemTop).normalized;
                    var n = new Vector2(-d.y, d.x);
                    for (int k = 1; k <= 3; k++)
                    {
                        var m = stemTop + (tip - stemTop) * (k / 4.2f);
                        foreach (float sgn in new[] { -1f, 1f })
                        {
                            var e = m + n * sgn * 22f + d * 5f;
                            p.Erase(Mathf.Min(m.x, e.x) - 3, Mathf.Min(m.y, e.y) - 3, Mathf.Max(m.x, e.x) + 3, Mathf.Max(m.y, e.y) + 3,
                                (x, y) => Painter.SdSegment(x, y, m.x + n.x * sgn * 9f, m.y + n.y * sgn * 9f, e.x, e.y, 1.6f));
                        }
                    }
                }
            }
            else
            {
                // Snake plant: tall upright blades with yellow edges.
                for (int i = 0; i < 8; i++)
                {
                    float x = 34 + i * 7.5f + (float)(rng.NextDouble() - 0.5) * 4f;
                    float lean = (i - 3.5f) * 4f;
                    float height = 90 + rng.Next(0, 70);
                    PaintLeaf(p, new Vector2(x, 44), new Vector2(x + lean, 44 + height), 8f, Hex(0xD9C46A), 2f);
                    PaintLeaf(p, new Vector2(x, 44), new Vector2(x + lean, 44 + height - 4), 6f, i % 2 == 0 ? Hex(0x5E8F62) : Hex(0x4C7A55), 0f);
                    for (int b = 0; b < 4; b++)
                        p.Line(x - 4 + lean * (0.2f + b * 0.18f), 60 + b * height * 0.2f, x + 3 + lean * (0.2f + b * 0.18f), 64 + b * height * 0.2f, 1.6f, Hex(0x3E6646));
                }
            }
            p.InkRoundRect(32, 0, 56, 50, 10, Pot);
            p.Rect(32, 36, 56, 7, Hex(0xC06E56));
            p.Ellipse(60, 46, 26, 4, Hex(0x5A3F33));
        });

        /// <summary>Squishy bean bag (0.9 x 0.6 m) for watching TV.</summary>
        public static Sprite FloorCushion => Make("beanbag", 90, 60, Bottom, p =>
        {
            p.Ellipse(45, 4, 42, 4, new Color(0.25f, 0.12f, 0.08f, 0.3f));
            Soft(p, 4, 2, 86, 52, (x, y) => Mathf.Min(Painter.SdEllipse(x, y, 45, 20, 41, 18), Painter.SdEllipse(x, y, 52, 34, 30, 20)), Hex(0xB295D6), 2.5f, 0.78f);
            p.Line(20, 26, 38, 32, 1.6f, Hex(0x8F72B5)); p.Line(62, 18, 74, 26, 1.6f, Hex(0x8F72B5));
            p.Ellipse(40, 38, 12, 5, new Color(1f, 1f, 1f, 0.25f));
        });

        public static Sprite CatBowl => Make("bowl", 40, 18, Bottom, p =>
        {
            SoftRect(p, 3, 2, 34, 13, 6, Hex(0xE68A80), 2);
            p.Ellipse(20, 14, 12, 3, Hex(0xC98F55));
            p.Circle(14, 14, 2, Hex(0xA8703E)); p.Circle(22, 15, 2, Hex(0xA8703E));
        });

        // ---------------- Window, door, curtains ----------------

        /// <summary>Window frame (1.7 x 1.4 m, pivot bottom-center) with an open middle, sill and sill plants.</summary>
        public static Sprite WindowFrame => Make("window", 170, 140, Bottom, p =>
        {
            Func<float, float, float> frame = (x, y) => Mathf.Max(
                Painter.SdRoundRect(x, y, 12, 12, 146, 126, 8),
                -Painter.SdRoundRect(x, y, 20, 20, 130, 110, 6));
            Soft(p, 12, 12, 158, 138, frame, Hex(0xF3E6D2), 2.5f, 0.85f);
            SoftRect(p, 82, 20, 6, 110, 2, Hex(0xF3E6D2), 1.5f);
            SoftRect(p, 20, 72, 130, 6, 2, Hex(0xF3E6D2), 1.5f);
            SoftRect(p, 0, 4, 170, 14, 5, Wood);
            SoftRect(p, 118, 18, 18, 16, 5, Pot, 2);
            Succulent(p, 127, 32, 14);
            SoftRect(p, 30, 18, 14, 14, 4, Hex(0x9DB3C4), 2);
            for (int i = 0; i < 3; i++)
            {
                var tip = new Vector2(32 + i * 5, 42 + (i % 2) * 4);
                p.Line(37, 30, tip.x, tip.y, 1.2f, LeafDark);
                p.InkCircle(tip.x, tip.y, 3f, i == 1 ? Hex(0xEFA9B5) : Hex(0xF2D17F), 1.2f);
            }
            SoftRect(p, 56, 18, 12, 10, 3, Cream, 1.5f);                       // tiny candle
            p.Ellipse(62, 32, 2.5f, 4.5f, Hex(0xFFC56A));
        });

        public static Sprite Curtain => Make("curtain", 48, 160, new Vector2(0.5f, 1f), p =>
        {
            var pts = new[] { new Vector2(6, 156), new Vector2(42, 156), new Vector2(36, 82), new Vector2(44, 6), new Vector2(4, 6), new Vector2(12, 82) };
            Soft(p, 4, 6, 44, 156, (x, y) => Painter.SdPolygon(pts, x, y), Sage, 2.5f, 0.82f);
            for (int i = 0; i < 3; i++) p.Line(14 + i * 10, 150, 12 + i * 11, 12, 2.2f, new Color(SageDark.r, SageDark.g, SageDark.b, 0.8f));
            for (int i = 0; i < 6; i++) p.Circle(10 + (i % 3) * 13, 120 - i * 18, 2f, new Color(0.94f, 0.66f, 0.6f, 0.7f));
            SoftRect(p, 4, 76, 40, 8, 3, Hex(0xD98A72), 1.5f);
        });

        public static Sprite CurtainRod => Make("rod", 230, 14, new Vector2(0.5f, 0.5f), p =>
        {
            SoftRect(p, 6, 4, 218, 6, 3, WoodDark, 2);
            SoftEllipse(p, 7, 7, 6, 6, Gold, 2); SoftEllipse(p, 223, 7, 6, 6, Gold, 2);
        });

        /// <summary>Door panel 1.1 x 2.2 m with the pivot at the hinge (left edge, bottom).</summary>
        public static Sprite DoorPanel => Make("door", 110, 220, new Vector2(0f, 0f), p =>
        {
            SoftRect(p, 2, 0, 106, 218, 6, Hex(0x9C6B58));
            SoftRect(p, 16, 16, 78, 92, 6, Hex(0x8A5C4B), 2);
            // Little round window in the upper panel.
            SoftEllipse(p, 55, 166, 26, 26, Hex(0x8A5C4B), 2);
            p.Ellipse(55, 166, 19, 19, Hex(0xF6D9A8));
            p.Line(55, 147, 55, 185, 2.5f, Hex(0x8A5C4B)); p.Line(36, 166, 74, 166, 2.5f, Hex(0x8A5C4B));
            SoftEllipse(p, 90, 108, 6, 6, Gold, 2);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f;
                PaintLeaf(p, new Vector2(55 + Mathf.Cos(a) * 30, 166 + Mathf.Sin(a) * 30), new Vector2(55 + Mathf.Cos(a + 0.5f) * 32, 166 + Mathf.Sin(a + 0.5f) * 32), 4f, i % 2 == 0 ? Leaf : LeafDark, 1.2f);
            }
            p.Circle(36, 142, 3.5f, Hex(0xE68A80)); p.Circle(78, 186, 3.5f, Hex(0xE68A80));
        });

        public static Sprite DoorTrim => Make("doortrim", 132, 232, Bottom, p =>
        {
            Func<float, float, float> trim = (x, y) => Mathf.Max(
                Painter.SdRoundRect(x, y, 4, 0, 124, 228, 6),
                -Painter.SdRoundRect(x, y, 15, -10, 102, 230, 4));
            p.Inked(4, 0, 128, 228, trim, Cream, 3);
        });

        public static Sprite LightWire => Make("wire", 440, 50, new Vector2(0.5f, 1f), p =>
        {
            float px0 = 0, py0 = 46;
            for (int i = 1; i <= 44; i++)
            {
                float x = i * 10f, y = 46 - Mathf.Sin(i / 44f * Mathf.PI) * 30f;
                p.Line(px0, py0, x, y, 2.5f, InkW);
                px0 = x; py0 = y;
            }
        });

        public static Sprite ClockFace => Make("clock", 70, 70, new Vector2(0.5f, 0.5f), p =>
        {
            p.InkCircle(35, 35, 31, Cream, 4);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                p.Circle(35 + Mathf.Cos(a) * 24, 35 + Mathf.Sin(a) * 24, i % 3 == 0 ? 2.6f : 1.4f, InkW);
            }
        });

        // ---------------- Outside (seen through the window and door) ----------------

        public static Sprite Sky => Make("sky", 64, 256, new Vector2(0.5f, 0.5f), p => p.Rect(0, 0, 64, 256, Color.white));

        struct Building { public float X, W, H; public int Kind; }

        static System.Collections.Generic.List<Building> _buildings;
        static System.Collections.Generic.List<Building> Buildings
        {
            get
            {
                if (_buildings != null) return _buildings;
                _buildings = new System.Collections.Generic.List<Building>();
                var rng = new System.Random(9);
                float x = 0;
                while (x < 900)
                {
                    var b = new Building { X = x, W = 50 + rng.Next(0, 60), H = 120 + rng.Next(0, 110), Kind = rng.Next(0, 4) };
                    _buildings.Add(b);
                    x += b.W + rng.Next(3, 12);
                }
                return _buildings;
            }
        }

        static readonly Color[] Facades = { Hex(0xF1E3D3), Hex(0xE7D2C6), Hex(0xD9DCE6), Hex(0xF2D8C2) };

        /// <summary>Daytime pastel city: facades, glass windows that reflect the sky, rooftop details.</summary>
        public static Sprite Skyline => Make("skyline_day", 900, 260, Bottom, p =>
        {
            foreach (var b in Buildings)
            {
                var c = Facades[b.Kind];
                p.InkRoundRect(b.X, 0, b.W, b.H, 3, c, 2.5f);
                p.Rect(b.X + b.W * 0.62f, 0, b.W * 0.38f, b.H, new Color(0, 0, 0, 0.06f));      // side shade
                p.Rect(b.X - 2, b.H - 6, b.W + 4, 6, Color.Lerp(c, InkW, 0.25f));           // roof ledge
                if (b.Kind == 1) p.InkRoundRect(b.X + b.W * 0.2f, b.H, 14, 16, 2, Hex(0xC9B6AA), 2f); // water tank
                if (b.Kind == 2) p.Rect(b.X + b.W * 0.5f - 1.5f, b.H, 3, 20, InkW);            // antenna
                for (float wy = 18; wy < b.H - 16; wy += 20)
                    for (float wx = b.X + 8; wx < b.X + b.W - 12; wx += 15)
                    {
                        p.Rect(wx, wy, 8, 11, Hex(0x9DB8D6));
                        p.Rect(wx, wy + 7, 8, 4, Hex(0xC8DBEE));
                    }
            }
        });

        /// <summary>The same windows, lit warm yellow (faded in on gloomy days).</summary>
        public static Sprite SkylineLights => Make("skyline_lights", 900, 260, Bottom, p =>
        {
            var rng = new System.Random(4);
            foreach (var b in Buildings)
                for (float wy = 18; wy < b.H - 16; wy += 20)
                    for (float wx = b.X + 8; wx < b.X + b.W - 12; wx += 15)
                        if (rng.Next(0, 3) != 0) p.Rect(wx, wy, 8, 11, new Color(1f, 0.85f, 0.5f));
        });

        public static Sprite SnowCaps => Make("snowcaps2", 900, 260, Bottom, p =>
        {
            foreach (var b in Buildings)
            {
                p.RoundRect(b.X - 4, b.H - 8, b.W + 8, 14, 7, Color.white);
                for (float wy = 18; wy < b.H - 16; wy += 20)
                    for (float wx = b.X + 8; wx < b.X + b.W - 12; wx += 15)
                        p.Rect(wx - 1, wy + 10, 10, 2.5f, Color.white);
            }
        });

        /// <summary>Faint diagonal reflections so the window reads as glass.</summary>
        public static Sprite GlassShine => Make("glassshine", 130, 110, new Vector2(0.5f, 0.5f), p =>
        {
            p.Polygon(new Color(1, 1, 1, 0.16f), new Vector2(10, 0), new Vector2(40, 0), new Vector2(90, 110), new Vector2(60, 110));
            p.Polygon(new Color(1, 1, 1, 0.1f), new Vector2(52, 0), new Vector2(62, 0), new Vector2(112, 110), new Vector2(102, 110));
        });

        public static Sprite Trees => Make("trees", 900, 120, Bottom, p =>
        {
            var rng = new System.Random(5);
            for (float x = 10; x < 900; x += 40 + rng.Next(0, 30))
            {
                float r = 24 + rng.Next(0, 16);
                p.Rect(x - 3, 0, 6, 40, Hex(0x4E3B44));
                p.Circle(x, 40 + r * 0.8f, r, Hex(0x4F7A5E));
                p.Circle(x - r * 0.5f, 34 + r * 0.6f, r * 0.7f, Hex(0x5E8C6B));
            }
        });

        public static Sprite Cloud => Make("cloud", 160, 80, new Vector2(0.5f, 0.5f), p =>
        {
            p.Circle(50, 36, 26, Color.white); p.Circle(84, 46, 32, Color.white); p.Circle(116, 34, 22, Color.white);
            p.RoundRect(26, 10, 112, 30, 15, Color.white);
        });

        public static Sprite SunRays => Make("rays", 200, 200, new Vector2(0.5f, 0.5f), p =>
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                p.Polygon(new Color(1, 1, 1, 0.5f), new Vector2(100, 100),
                    new Vector2(100 + Mathf.Cos(a - 0.1f) * 100, 100 + Mathf.Sin(a - 0.1f) * 100),
                    new Vector2(100 + Mathf.Cos(a + 0.1f) * 100, 100 + Mathf.Sin(a + 0.1f) * 100));
            }
        });

        /// <summary>Soft lumpy snow pile for the window sill (pivot bottom-center, 1.45 x 0.12 m).</summary>
        public static Sprite SnowMound => Make("snowmound", 145, 16, Bottom, p =>
        {
            p.Fill(0, 0, 145, 16, (x, y) => Mathf.Max(-y, y - (6f + Mathf.Sin(x * 0.09f) * 2.5f + Mathf.Sin(x * 0.23f + 1f) * 2f + 4f * Mathf.Sin(x / 145f * Mathf.PI))), Color.white);
            p.Fill(0, 0, 145, 16, (x, y) => Mathf.Max(-y + 1f, y - 3f), new Color(0.85f, 0.9f, 1f));
        });

        /// <summary>Frosty corners for the window glass.</summary>
        public static Sprite Frost => Make("frost", 130, 110, new Vector2(0.5f, 0.5f), p =>
        {
            for (int y = 0; y < 110; y++)
                for (int x = 0; x < 130; x++)
                {
                    float d = Mathf.Min(Mathf.Min(x, 130 - x), Mathf.Min(y, 110 - y));
                    float corner = Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(0, 0)), Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(130, 0)),
                        Mathf.Min(Vector2.Distance(new Vector2(x, y), new Vector2(0, 110)), Vector2.Distance(new Vector2(x, y), new Vector2(130, 110)))));
                    float a = Mathf.Clamp01(1f - d / 14f) * 0.6f + Mathf.Clamp01(1f - corner / 40f) * 0.5f;
                    if (a > 0f) p.Blend(x, y, Color.white, Mathf.Clamp01(a) * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.3f, y * 0.3f)));
                }
        });

        /// <summary>Small leaf for wind gusts (white, tinted at runtime).</summary>
        public static Sprite LeafBit => Make("leafbit", 24, 14, new Vector2(0.5f, 0.5f), p =>
        {
            PaintLeaf(p, new Vector2(2, 7), new Vector2(22, 7), 5.5f, Color.white, 1.5f);
        });

        /// <summary>A curly wind line.</summary>
        public static Sprite WindStreak => Make("windstreak", 160, 40, new Vector2(0.5f, 0.5f), p =>
        {
            float px0 = 0, py0 = 20;
            for (int i = 1; i <= 40; i++)
            {
                float x = i * 3.4f, y = 20 + Mathf.Sin(i * 0.25f) * 8f;
                if (i > 30) { float t = (i - 30) / 10f; x = 102 + Mathf.Cos(-Mathf.PI / 2 + t * 5f) * 12f + t * 10f; y = 28 + Mathf.Sin(-Mathf.PI / 2 + t * 5f) * 12f; }
                p.Line(px0, py0, x, y, 3f * (1f - i / 60f), Color.white);
                px0 = x; py0 = y;
            }
        });

        public static Sprite RainStreak => Make("rain", 6, 40, new Vector2(0.5f, 0.5f), p => p.RoundRect(1, 0, 4, 40, 2, Color.white));

        public static Sprite Droplet => Make("droplet", 16, 22, new Vector2(0.5f, 0.5f), p =>
        {
            p.Circle(8, 8, 6, Color.white);
            p.Polygon(Color.white, new Vector2(3, 10), new Vector2(13, 10), new Vector2(8, 21));
            p.Circle(6, 9, 2, new Color(1, 1, 1, 0.9f));
        });

        public static Sprite Bird => Make("bird", 30, 14, new Vector2(0.5f, 0.5f), p =>
        {
            p.Line(2, 12, 15, 3, 3, Color.white);
            p.Line(15, 3, 28, 12, 3, Color.white);
        });
    }
}

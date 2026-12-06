using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    public sealed partial class PeopleArt
    {
        /// <summary>A painted head cut from a sheet frame, in the look's colors (pixels bottom-up).</summary>
        public sealed class HeadCut
        {
            public Color[] Px;
            public int W, H;
            /// <summary>Where the head meets the neck (pixels from the bottom-left).</summary>
            public Vector2 Pivot;
            /// <summary>Pixels per meter, as the sheet draws it.</summary>
            public float Ppm;
            /// <summary>Standing height of the sheet's character (meters, feet to the top of the hair).</summary>
            public float Height;
        }

        // How to lift the head out of a frame. Distances are pixels from the frame's head point, y down.
        // Automatic: an oval round the face plus whatever the mask calls hair or skin above the chin;
        // below it only the neck and hair (ninjas also keep the face mask, in a narrower oval).
        // Custom shapes (an oval, extra circles, cut-away polygons) for frames where a sword hilt
        // or headband tails sit against the head.
        sealed class HeadRule
        {
            public float Rx, Ry, Dy, Neck;
            public bool Masked;
            /// <summary>Chin (the neck joint) below the head point, and its sideways offset, per view (Front, Side, Back).</summary>
            public float[] Chin, ChinX = { 0f, 0f, 0f };
            public Shape[] Custom;   // per view, or null
        }

        sealed class Shape
        {
            public Vector4 Oval;                 // x, y, rx, ry
            public Vector3[] Circles = { };     // x, y, r
            public Vector2[][] Cuts = { };
        }

        static Vector2 P(float x, float y) => new(x, y);

        static readonly Dictionary<string, HeadRule> HeadRules = new()
        {
            ["MaleNinja"] = new HeadRule { Rx = 40, Ry = 44, Dy = 4, Neck = 22, Masked = true, Chin = new[] { 42f, 42f, 40f } },
            ["FemaleNinja"] = new HeadRule
            {
                Rx = 38, Ry = 44, Dy = 14, Neck = 22, Masked = true, Chin = new[] { 38f, 46f, 40f }, ChinX = new[] { 0f, 6f, 0f },
                Custom = new[]
                {
                    new Shape { Oval = new Vector4(8, -5, 36, 40), Circles = new[] { new Vector3(-5, -35, 15) }, Cuts = new[] { new[] { P(-60, 2), P(-18, 2), P(-12, 40), P(-60, 40) } } },
                    new Shape { Oval = new Vector4(13, 5, 50, 42), Circles = new[] { new Vector3(-17, -30, 22) }, Cuts = new[] { new[] { P(-60, 12), P(-22, 12), P(-5, 30), P(-5, 70), P(-60, 70) } } },
                    new Shape { Oval = new Vector4(8, -3, 40, 42), Circles = new[] { new Vector3(-5, -30, 20) }, Cuts = new[] { new[] { P(-60, -5), P(-12, -5), P(-12, 15), P(0, 60), P(-60, 60) } } },
                },
            },
            ["Male"] = new HeadRule { Rx = 40, Ry = 44, Dy = 4, Neck = 22, Chin = new[] { 36f, 36f, 36f } },
            ["Female"] = new HeadRule { Rx = 40, Ry = 46, Dy = 4, Neck = 22, Chin = new[] { 38f, 38f, 38f } },
        };

        static readonly string[] HeadFrames = { "front_idle", "idle", "back_idle" };   // by PaperView

        /// <summary>
        /// The painted head of <paramref name="a"/> for one view, cut from the everyday sheet or, for
        /// <paramref name="outfit"/> (e.g. "Ninja"), from that costume's sheet (its headband and mask
        /// included). Null when the sheet isn't there.
        /// </summary>
        public static HeadCut CutHead(CharacterAppearance a, string outfit, PaperView view)
        {
            a ??= new CharacterAppearance();
            bool female = CharacterOptions.GenderOf(a) == Gender.Female;
            string name = (female ? "Female" : "Male") + (outfit ?? "");
            var s = LoadSheet(name, true);
            if (s.Px == null || !HeadRules.TryGetValue(name, out var rule)) return null;
            if (!s.Frames.TryGetValue(HeadFrames[(int)view], out var f)) return null;
            bool everyday = string.IsNullOrEmpty(outfit);
            int vi = (int)view;

            int fx = (int)f.Rect.x, fy = (int)f.Rect.y, fw = (int)f.Rect.width, fh = (int)f.Rect.height;
            float hx = f.Head.x, hd = fh - f.Head.y;           // head point: x, and depth below the frame's top
            var custom = rule.Custom?[vi];
            float bottom = custom != null
                ? Mathf.Max(hd + custom.Oval.y + custom.Oval.w + 4f, hd + rule.Chin[vi] + 6f)
                : hd + rule.Dy + rule.Ry + rule.Neck;
            int ch = Mathf.Clamp(Mathf.CeilToInt(bottom), 1, fh);
            var px = new Color[fw * ch];
            float cy = hd + rule.Dy, chinY = cy + rule.Ry * 0.55f;

            for (int r = 0; r < ch; r++)              // r: rows below the frame's top
            {
                int sy = fy + fh - 1 - r;              // sheet row (bottom-up)
                int oy = ch - 1 - r;                   // output row (bottom-up)
                for (int c = 0; c < fw; c++)
                {
                    int i = sy * s.W + fx + c;
                    if (s.Px[i].a == 0) continue;
                    float x = c + 0.5f, y = r + 0.5f;
                    float keep = custom != null ? CustomKeep(custom, x - hx, y - hd) : AutoKeep(s, i, rule, x - hx, y, cy, chinY, ch);
                    if (keep <= 0f) continue;
                    Color p = RecolorPixel(s, i, a, everyday);
                    p.a *= keep;
                    px[oy * fw + c] = p;
                }
            }
            float chin = hd + rule.Chin[vi];
            return new HeadCut
            {
                Px = px, W = fw, H = ch, Ppm = f.Ppm,
                Pivot = new Vector2(hx + rule.ChinX[vi], ch - chin),
                Height = s.Frames.TryGetValue("idle", out var st) ? (st.Rect.height - st.Pivot.y) / st.Ppm : 2f,
            };
        }

        static float AutoKeep(Sheet s, int i, HeadRule rule, float dx, float y, float cy, float chinY, int bottom)
        {
            var m = s.Mask != null ? s.Mask[i] : default;
            bool hair = m.a > 0 && m.r >= m.g && m.r > 0, skin = m.a > 0 && m.g > m.r, eye = m.a > 0 && m.b > 128;
            float dy = y - cy;
            float e = (dx / rule.Rx) * (dx / rule.Rx) + (dy / rule.Ry) * (dy / rule.Ry);
            if (y < chinY) return Mathf.Max(Mathf.Clamp01((1.2f - e) / 0.2f), hair || skin || eye ? 1f : 0f);
            bool strong = m.a > 0 && Mathf.Max(m.r, m.g) > 153;
            float low = (skin || hair) && strong ? 1f : 0f;
            if (rule.Masked)
            {
                float rx = rule.Rx * 0.62f, e2 = (dx / rx) * (dx / rx) + (dy / rule.Ry) * (dy / rule.Ry);
                low = Mathf.Max(low, Mathf.Clamp01((1.1f - e2) / 0.1f));
            }
            return low * Mathf.Clamp01((bottom - y) / (rule.Neck * 0.7f));
        }

        static float CustomKeep(Shape sh, float x, float y)
        {
            float ex = (x - sh.Oval.x) / sh.Oval.z, ey = (y - sh.Oval.y) / sh.Oval.w;
            float keep = Mathf.Clamp01((1.08f - (ex * ex + ey * ey)) / 0.08f);
            foreach (var c in sh.Circles)
                keep = Mathf.Max(keep, Mathf.Clamp01((c.z + 2f - Vector2.Distance(new Vector2(x, y), new Vector2(c.x, c.y))) / 2f));
            foreach (var poly in sh.Cuts)
                if (Inside(poly, x, y)) return 0f;
            return keep;
        }

        static bool Inside(Vector2[] poly, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > y) != (poly[j].y > y) && x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            return inside;
        }
    }
}

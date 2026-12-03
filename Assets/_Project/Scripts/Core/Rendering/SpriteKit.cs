using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Core
{
    public enum IconKind
    {
        None, Heart, Star, Crown, Bolt, Moon, Sun, Cloud, Drop, Snow, Flag, Sword, Shield, Cup, Paw,
        Kart, Shuriken, Smoke, Trophy, Chat, Hand, Door, Tv, Play, Home, Shell, Clock, Person, Gear,
        Gate, RainCloud,
    }

    /// <summary>
    /// Cached procedural sprites: UI shapes (rounded panels, pills, circles), white "ink-outlined"
    /// body-part shapes that get tinted per character, and a small icon set.
    /// ART: any of these can be replaced by imported sprites later; callers only ask by name.
    /// </summary>
    public static class SpriteKit
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite Get(string key, Func<Sprite> make)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            s = make();
            s.name = key;
            Cache[key] = s;
            return s;
        }

        // ---------------- UI ----------------

        /// <summary>9-sliced rounded rectangle (white). Use Image.type = Sliced.</summary>
        public static Sprite Rounded(int radius = 18) => Get("ui_round_" + radius, () =>
        {
            int size = radius * 2 + 4;
            var p = new Painter(size, size);
            p.RoundRect(0, 0, size, size, radius, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
        });

        /// <summary>9-sliced rounded outline (for focus rings / card borders).</summary>
        public static Sprite RoundedOutline(int radius = 18, int thickness = 3) => Get($"ui_round_ol_{radius}_{thickness}", () =>
        {
            int size = radius * 2 + 4;
            var p = new Painter(size, size);
            p.Fill(0, 0, size, size, (x, y) => Mathf.Abs(Painter.SdRoundRect(x, y, thickness / 2f, thickness / 2f, size - thickness, size - thickness, radius)) - thickness / 2f, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
        });

        public static Sprite Circle => Get("circle", () =>
        {
            var p = new Painter(128, 128);
            p.Circle(64, 64, 62, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });

        /// <summary>Radial soft glow, 1 unit wide, alpha falls off to the edge.</summary>
        public static Sprite SoftCircle => Get("soft_circle", () =>
        {
            var p = new Painter(128, 128);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f)) / 64f;
                    float a = Mathf.Clamp01(1f - d);
                    p.Blend(x, y, Color.white, a * a);
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });

        public static Sprite Square => Get("square", () =>
        {
            var p = new Painter(8, 8);
            p.Clear(Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 8f);
        });

        /// <summary>Square with pivot at the bottom-center (for flat bars that grow upward).</summary>
        public static Sprite SquareBottom => Get("square_bottom", () =>
        {
            var p = new Painter(8, 8);
            p.Clear(Color.white);
            return p.ToSprite(new Vector2(0.5f, 0f), 8f);
        });

        // ---------------- Ink-outlined body shapes (white fill, dark rim; tint via SpriteRenderer.color) ----------------

        /// <summary>Circle, 1 unit across, centered.</summary>
        public static Sprite InkCircle => Get("ink_circle", () =>
        {
            var p = new Painter(160, 160);
            p.InkCircle(80, 80, 72, Color.white, 6f);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 160f);
        });

        /// <summary>Limb: rounded bar 1 x 3 units with the pivot at the top (shoulder/hip).</summary>
        public static Sprite InkLimb => Get("ink_limb", () =>
        {
            var p = new Painter(64, 192);
            p.InkRoundRect(7, 7, 50, 178, 25, Color.white, 6f);
            return p.ToSprite(new Vector2(0.5f, 0.96f), 64f);
        });

        /// <summary>Rounded body block 1 x 1 unit, pivot bottom-center.</summary>
        public static Sprite InkBlock => Get("ink_block", () =>
        {
            var p = new Painter(160, 160);
            p.InkRoundRect(7, 7, 146, 146, 46, Color.white, 6f);
            return p.ToSprite(new Vector2(0.5f, 0.04f), 160f);
        });

        /// <summary>Hoodie-shaped torso (a little wider at the hips), 1 x 1 unit, pivot bottom-center.</summary>
        public static Sprite InkHoodie => Get("ink_hoodie", () =>
        {
            var p = new Painter(160, 170);
            var pts = new[] { new Vector2(14, 10), new Vector2(146, 10), new Vector2(136, 150), new Vector2(24, 150) };
            p.Inked(0, 0, 160, 170, (x, y) => Painter.SdPolygon(pts, x, y) - 12f, Color.white, 6f);
            return p.ToSprite(new Vector2(0.5f, 0.0f), 160f);
        });

        /// <summary>Shoe with a rounded toe pointing right, 1 unit wide, pivot at the ankle (top-left area).</summary>
        public static Sprite InkShoe => Get("ink_shoe", () =>
        {
            var p = new Painter(128, 72);
            p.Inked(0, 0, 128, 72, (x, y) => Mathf.Min(
                Painter.SdRoundRect(x, y, 10, 8, 80, 44, 18),
                Painter.SdEllipse(x, y, 84, 28, 34, 20)), Color.white, 6f);
            p.Rect(14, 8, 100, 8, new Color(0.85f, 0.85f, 0.85f));
            return p.ToSprite(new Vector2(0.32f, 0.7f), 128f);
        });

        /// <summary>Plain ellipse/circle without ink (eyes, blush), 1 unit, centered.</summary>
        public static Sprite Dot => Get("dot", () =>
        {
            var p = new Painter(64, 64);
            p.Circle(32, 32, 30, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 64f);
        });

        /// <summary>Little smile arc, 1 unit wide, centered.</summary>
        public static Sprite Smile => Get("smile", () =>
        {
            var p = new Painter(64, 40);
            p.Fill(0, 0, 64, 40, (x, y) => Mathf.Max(Mathf.Abs(Painter.SdCircle(x, y, 32, 34, 22)) - 3.5f, y - 30f), Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 64f);
        });

        /// <summary>Fringe / hair cap: top part of a circle with a scalloped edge. 1 unit wide, pivot at head center.</summary>
        public static Sprite InkFringe => Get("ink_fringe", () =>
        {
            var p = new Painter(180, 180);
            float cx = 90, cy = 90, r = 80;
            Func<float, float, float> sdf = (x, y) =>
            {
                float circle = Painter.SdCircle(x, y, cx, cy, r);
                float wave = Mathf.Sin(x * 0.11f) * 7f;
                float cut = (cy + 6f + wave) - y; // keep everything above the wavy line
                return Mathf.Max(circle, cut);
            };
            p.Inked(0, 0, 180, 180, sdf, Color.white, 6f);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 180f);
        });

        /// <summary>Spiky crown of hair, 1 unit wide, pivot bottom-center.</summary>
        public static Sprite InkSpikes => Get("ink_spikes", () =>
        {
            var p = new Painter(180, 90);
            var pts = new List<Vector2> { new(8, 8) };
            for (int i = 0; i < 6; i++)
            {
                pts.Add(new Vector2(8 + i * 27.3f + 13.6f, 82 - (i % 2) * 14));
                pts.Add(new Vector2(8 + (i + 1) * 27.3f, 30));
            }
            pts.Add(new Vector2(172, 8));
            p.InkPolygon(Color.white, 6f, pts.ToArray());
            return p.ToSprite(new Vector2(0.5f, 0.05f), 180f);
        });

        /// <summary>Triangle ear / spike pointing up, 1 unit, pivot bottom-center.</summary>
        public static Sprite InkTriangle => Get("ink_triangle", () =>
        {
            var p = new Painter(96, 96);
            p.InkPolygon(Color.white, 6f, new Vector2(8, 8), new Vector2(88, 8), new Vector2(48, 88));
            return p.ToSprite(new Vector2(0.5f, 0.05f), 96f);
        });

        /// <summary>Flat ground shadow blob (soft ellipse), 1 unit, centered.</summary>
        public static Sprite ShadowBlob => Get("shadow_blob", () =>
        {
            var p = new Painter(128, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 128; x++)
                {
                    float nx = (x - 63.5f) / 64f, ny = (y - 31.5f) / 32f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    p.Blend(x, y, Color.black, Mathf.Clamp01(1f - d) * 0.9f);
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });

        // ---------------- Icons ----------------

        /// <summary>The UI kit's painted icon where it has one, otherwise a drawn one.</summary>
        public static Sprite Icon(IconKind kind) => KitArt.Icon(kind) ?? Get("icon_" + kind, () =>
        {
            var p = new Painter(128, 128);
            Icons.Draw(p, kind, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });
    }
}

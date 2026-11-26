using System;
using CozyGame.Core;
using UnityEngine;
using static CozyGame.Core.ToonKit;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The lobby's code-drawn pieces around the room picture (see LobbyRoom): the TV picture, steam,
    /// the sunbeam, and everything outside the window (sky layers, clouds, skyline, tree canopies,
    /// rain, snow, birds, leaves, frost and glass reflections) in the same soft illustrated style.
    /// Drawing units are 1/40 m; sprites are painted at <see cref="S"/> pixels per unit and face the
    /// lobby camera (tilted 22 degrees). Sprites are cached, so this runs once.
    /// </summary>
    public static class LobbyArt
    {
        /// <summary>Pixels per drawing unit.</summary>
        const float S = 4f;
        /// <summary>Sprite pixels per meter.</summary>
        public const float Ppu = 40f * S;
        /// <summary>Lobby camera tilt.</summary>
        public const float Tilt = 22f;
        static readonly float Cos = Mathf.Cos(Tilt * Mathf.Deg2Rad), Sin = Mathf.Sin(Tilt * Mathf.Deg2Rad);

        public static Color Hex(int rgb) => Tone.Hex(rgb);
        static Tone T(int rgb, float shadow = 0.8f) => new(Hex(rgb), shadow);
        static Color A(Color c, float a) => new(c.r, c.g, c.b, a);
        static Vector2 V(float x, float y) => new(x, y);

        static Sprite Make(string key, float w, float h, Vector2 pivot, Action<ToonCanvas> draw, float line = 0.3f) => SpriteKit.Get("room_" + key, () =>
        {
            var c = new ToonCanvas(0f, 0f, w, h, S) { LineWidth = line };
            draw(c);
            return c.ToSprite(pivot, 40f, key);
        });

        // ---------------- helpers ----------------

        /// <summary>Height on screen (meters along the camera's up axis) of a world point.</summary>
        public static float ScreenY(float y, float z) => y * Cos + z * Sin;

        static Sd Arc(Vector2 a, Vector2 apex, Vector2 b, float r0, float r1) => Sd.Curve(a, 2f * apex - (a + b) * 0.5f, b, r0, r1);
        static Sd Box(float x, float y, float w, float h, float r = 0f) => Sd.Rect(x, y, w, h, r);

        static float Noise(Vector2 p, float f, float seed = 0f) => Mathf.PerlinNoise(p.x * f + seed, p.y * f + seed * 1.7f);

        // ================================================================ room pieces still drawn in code

        /// <summary>Sunlight through the window panes on the floor, dappled by the leaves outside (white; tinted by the weather).</summary>
        public static Sprite LightPatch => Make("lightpatch", 80f, 26f, V(40f, 13f), c =>
        {
            Sd panes = default;
            foreach (var (x0, x1) in new[] { (10f, 37f), (41f, 68f) })
                foreach (var (y0, y1) in new[] { (1f, 12f), (14f, 25f) })
                {
                    float s0 = (y0 - 13f) * 0.9f, s1 = (y1 - 13f) * 0.9f;
                    panes |= Sd.Poly(V(x0 + s0, y0), V(x1 + s0, y0), V(x1 + s1, y1), V(x0 + s1, y1));
                }
            c.Fill(panes.Grow(0.6f), p =>
            {
                float n = Mathf.PerlinNoise(p.x * 0.22f + 3f, p.y * 0.5f + 7f);
                return new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((n - 0.3f) * 2.2f)));
            });
        });

        /// <summary>The TV picture (white; tinted by TvSet), sized to the screen glass inside the TV's
        /// bezel in the room picture (196 x 143 picture pixels, rounded corners).</summary>
        public static Sprite TvScreen => Make("tvscreen", 33.7f, 24.6f, V(16.85f, 12.3f), c =>
        {
            var scr = Box(0f, 0f, 33.7f, 24.6f, 4f);
            c.Fill(scr, p =>
            {
                float d = Mathf.Clamp01(((p - V(16.85f, 12.3f)).magnitude) / 20f);
                float scan = (Mathf.Repeat(p.y, 1.4f) < 0.5f) ? 0.94f : 1f;
                float v = Mathf.Lerp(1f, 0.72f, d * d) * scan;
                return new Color(v, v, v, 1f);
            });
            c.Over(Box(3f, 15.5f, 12f, 5.5f, 2.6f), A(Color.white, 1f), 0.35f);
        }, 0f);

        /// <summary>
        /// The garden seen through the open front door (1 m wide, 2.3 m tall, pivot at the bottom center):
        /// soft sunlit sky, leafy trees, flowering shrubs, a stone path and the doorstep.
        /// WindowWeather tints it like the window view.
        /// </summary>
        public static Sprite DoorwayGarden => Make("doorgarden", 40f, 92f, V(20f, 0f), c =>
        {
            var all = Box(0f, 0f, 40f, 92f);
            c.Fill(all, p => Color.Lerp(Hex(0xFBF0C8), Hex(0xCFE6E2), Mathf.Clamp01((p.y - 30f) / 60f)));
            c.Soft(Sd.Circle(V(30f, 78f), 6f), new Color(1f, 0.95f, 0.7f, 0.8f), 12f);
            var tones = new[] { LeafDark, LeafMid, LeafLight, LeafSun };
            var rnd = new System.Random(17);
            // Tree canopies in layers, back to front.
            for (int layer = 0; layer < 4; layer++)
                for (int i = 0; i < 7; i++)
                {
                    float x = (float)rnd.NextDouble() * 48f - 4f;
                    float y = 44f + (float)rnd.NextDouble() * 36f - layer * 4f;
                    float r = 8f + (float)rnd.NextDouble() * 6f;
                    c.Paint(Sd.Circle(V(x, y), r).Wave(r * 0.18f, 0.3f, i + layer * 9f), tones[layer], r * 0.35f, r * 0.12f, 0f);
                }
            foreach (float x in new[] { 6f, 31f }) c.Paint(Box(x - 1.2f, 18f, 2.4f, 30f, 1f), T(0x6E4A34), 0.8f, 0.3f);
            // Lawn and a stone path running away from the door.
            c.Fill(Box(0f, 0f, 40f, 26f), p => Color.Lerp(Hex(0x8FBF68), Hex(0x6FA35A), p.y / 26f));
            c.Fill(Sd.Poly(V(6f, 0f), V(34f, 0f), V(24f, 26f), V(16f, 26f)), Hex(0xD9C7A8));
            for (int i = 0; i < 9; i++)
            {
                float t = i / 9f, y = 2f + t * 22f, w = Mathf.Lerp(12f, 4f, t);
                c.Paint(Sd.Ellipse(V(20f + (i % 2 == 0 ? -w * 0.4f : w * 0.4f), y), w * 0.45f, Mathf.Lerp(1.8f, 0.8f, t)), T(0xC2AE8E, 0.84f), 0.4f, 0.2f);
            }
            // Flowering shrubs along the path.
            foreach (var (x, y, r, col) in new[] { (3f, 20f, 7f, 0xE59AAE), (37f, 21f, 7.5f, 0xF2D16B), (5f, 10f, 6f, 0xF2A97E), (35f, 9f, 6.5f, 0xE59AAE) })
            {
                c.Paint(Sd.Circle(V(x, y), r).Wave(r * 0.15f, 0.4f, x), LeafMid, r * 0.3f, r * 0.1f, 0f);
                var fr = new System.Random((int)(x * 7 + y));
                for (int k = 0; k < 7; k++) c.Fill(Sd.Circle(V(x + ((float)fr.NextDouble() * 2 - 1) * r * 0.7f, y + ((float)fr.NextDouble() * 2 - 1) * r * 0.6f), 0.9f), Hex(col));
            }
            // The doorstep.
            c.Paint(Box(-1f, 0f, 42f, 3f, 0.6f), T(0xB9A9A2, 0.82f), 1f, 0.4f);
            c.Mottle(0.06f, 0.05f, 13, 0.4f, 0f);
        }, 0f);

        /// <summary>A soft puff of steam (white).</summary>
        public static Sprite SteamPuff => Make("puff", 5f, 5f, V(2.5f, 2.5f), c =>
            c.Soft(Sd.Circle(V(2.5f, 2.5f), 1.1f), Color.white, 1.2f), 0f);

        // ================================================================ outside

        public static Sprite SunRays => Make("rays", 64f, 64f, V(32f, 32f), c =>
        {
            c.Soft(Sd.Circle(V(32f, 32f), 6f), new Color(1f, 1f, 1f, 0.55f), 14f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                var d = V(Mathf.Cos(a), Mathf.Sin(a));
                c.Soft(Sd.Cone(V(32f, 32f) + d * 6f, V(32f, 32f) + d * 30f, 2.6f, 0.4f), new Color(1f, 1f, 1f, 0.2f), 2f);
            }
        }, 0f);

        public static Sprite Cloud => Make("cloud", 40f, 18f, V(20f, 9f), c =>
        {
            var cl = Sd.Circle(V(12f, 7.5f), 5f).Blend(Sd.Circle(V(20f, 10f), 7f), 2f).Blend(Sd.Circle(V(28.5f, 7.8f), 5.4f), 2f) & Sd.HalfPlane(V(0f, 3.2f), V(0f, -1f), new Rect(-10, -10, 60, 40));
            c.Paint(cl, new Tone(Color.white, new Color(0.84f, 0.9f, 0.94f), Color.white, Color.white), 2.4f, 0f, 0f);
        }, 0f);

        // The city skyline (shared layout for the buildings, their lit windows and snow caps).
        static void City(ToonCanvas c, int layer)
        {
            var rnd = new System.Random(5);
            float x = 0f;
            while (x < 360f)
            {
                float w = 18f + (float)rnd.NextDouble() * 22f;
                float h = 40f + (float)rnd.NextDouble() * 50f;
                bool far = rnd.NextDouble() < 0.4;
                if (far) h += 8f;
                var b = Box(x, 0f, w - 2f, h, 0.6f);
                switch (layer)
                {
                    case 0:
                        c.Fill(b, far ? Hex(0xB9D5D3) : Hex(0x9EC3C0));
                        for (float wy = 6f; wy < h - 6f; wy += 6f)
                            for (float wx = x + 3f; wx < x + w - 5f; wx += 5f)
                                c.Fill(Box(wx, wy, 2.4f, 3f, 0.3f), far ? Hex(0xA8C9C7) : Hex(0x8BB3B0));
                        c.Fill(Box(x, h - 1.4f, w - 2f, 1.4f), Hex(0xCFE3E0));
                        break;
                    case 1:
                        for (float wy = 6f; wy < h - 6f; wy += 6f)
                            for (float wx = x + 3f; wx < x + w - 5f; wx += 5f)
                                if (rnd.NextDouble() < 0.45) c.Fill(Box(wx, wy, 2.4f, 3f, 0.3f), new Color(1f, 0.84f, 0.52f));
                        break;
                    default:
                        c.Fill(Box(x - 0.4f, h - 2.4f, w - 1.2f, 2.8f, 1.2f), Color.white);
                        break;
                }
                x += w;
            }
        }

        public static Sprite Skyline => Make("skyline", 360f, 104f, V(180f, 0f), c => City(c, 0), 0f);
        public static Sprite SkylineLights => Make("skyline_lights", 360f, 104f, V(180f, 0f), c => City(c, 1), 0f);
        public static Sprite SnowCaps => Make("snowcaps", 360f, 104f, V(180f, 0f), c => City(c, 2), 0f);

        /// <summary>Leafy tree canopies close outside the window (lush greens with sunlit tops).</summary>
        public static Sprite Trees => Make("trees", 360f, 110f, V(180f, 0f), c =>
        {
            var rnd = new System.Random(9);
            foreach (float tx in new[] { 20f, 90f, 150f, 200f, 260f, 330f })
                c.Paint(Box(tx - 2f, 0f, 4f, 40f + (float)rnd.NextDouble() * 20f, 1f), T(0x5E4434), 1f, 0.3f);
            var tones = new[] { LeafDark, LeafMid, LeafLight, LeafSun };
            for (int layer = 0; layer < 4; layer++)
            {
                for (int i = 0; i < 26; i++)
                {
                    float cx = (float)rnd.NextDouble() * 370f - 5f;
                    float cy = 30f + layer * 14f + (float)rnd.NextDouble() * 30f + Mathf.Sin(cx * 0.03f) * 10f;
                    float r = 12f + (float)rnd.NextDouble() * 10f - layer * 1.5f;
                    var blob = Sd.Circle(V(cx, cy), r).Wave(r * 0.16f, 0.25f, i + layer * 7f);
                    c.Paint(blob, tones[layer], r * 0.35f, r * 0.12f, 0f);
                }
            }
            c.Mottle(0.1f, 0.05f, 9, 0.4f, 0f);
        }, 0f);

        public static Sprite RainStreak => Make("rain", 1f, 7f, V(0.5f, 3.5f), c =>
            c.Fill(Sd.Capsule(V(0.5f, 0.6f), V(0.5f, 6.4f), 0.22f), Color.white), 0f);

        public static Sprite Droplet => Make("droplet", 2f, 3f, V(1f, 1f), c =>
        {
            c.Fill(Sd.Circle(V(1f, 1.1f), 0.8f) | Sd.Poly(V(0.35f, 1.3f), V(1.65f, 1.3f), V(1f, 2.8f)), new Color(1f, 1f, 1f, 0.75f));
            c.Fill(Sd.Circle(V(0.75f, 1.3f), 0.25f), Color.white);
        }, 0f);

        public static Sprite Bird => Make("bird", 7f, 4f, V(3.5f, 2f), c =>
            c.Fill(Arc(V(0.6f, 2.8f), V(2f, 3.3f), V(3.5f, 1.6f), 0.3f, 0.35f) | Arc(V(3.5f, 1.6f), V(5f, 3.3f), V(6.4f, 2.8f), 0.35f, 0.3f), Color.white), 0f);

        public static Sprite LeafBit => Make("leafbit", 4f, 3f, V(2f, 1.5f), c =>
            Leaf(c, V(0.4f, 0.8f), V(3.6f, 2.2f), 1.6f, LeafLight, false), 0.15f);

        public static Sprite WindStreak => Make("windstreak", 44f, 12f, V(22f, 6f), c =>
        {
            c.Fill(Sd.Curve(V(2f, 4f), V(22f, 10f), V(40f, 5f), 0.3f, 0.5f, 10), new Color(1f, 1f, 1f, 0.8f));
            c.Fill(Sd.Curve(V(32f, 5.4f), V(41f, 7.6f), V(37f, 9.5f), 0.45f, 0.2f, 6), new Color(1f, 1f, 1f, 0.8f));
        }, 0f);

        /// <summary>Reflections on the glass.</summary>
        public static Sprite GlassShine => Make("glassshine", 52f, 40f, V(26f, 20f), c =>
        {
            var glass = Box(0f, 0f, 52f, 40f);
            c.Fill(Sd.Box(V(14f, 24f), V(3.2f, 30f), 0f, -35f) & glass, new Color(1f, 1f, 1f, 0.16f));
            c.Fill(Sd.Box(V(22f, 20f), V(1.2f, 30f), 0f, -35f) & glass, new Color(1f, 1f, 1f, 0.12f));
            c.Fill(Sd.Box(V(40f, 14f), V(2.4f, 30f), 0f, -35f) & glass, new Color(1f, 1f, 1f, 0.1f));
        }, 0f);

        public static Sprite Frost => Make("frost", 52f, 40f, V(26f, 20f), c =>
        {
            c.Fill(Box(0f, 0f, 52f, 40f), p =>
            {
                float edge = Mathf.Min(Mathf.Min(p.x, 52f - p.x), Mathf.Min(p.y, 40f - p.y));
                float n = Mathf.PerlinNoise(p.x * 0.35f, p.y * 0.35f);
                float a = Mathf.Clamp01((7f - edge + n * 6f) / 6f) * 0.85f;
                return new Color(0.95f, 0.98f, 1f, a);
            });
        }, 0f);

        public static Sprite SnowMound => Make("snowmound", 58f, 5f, V(29f, 0f), c =>
        {
            var snow = (Box(1f, 0f, 56f, 3f, 1.4f) | Sd.Ellipse(V(16f, 2.6f), 12f, 2.2f) | Sd.Ellipse(V(40f, 2.8f), 13f, 2.2f)) & Sd.HalfPlane(V(0f, 0f), V(0f, -1f), new Rect(-10, -10, 80, 20));
            c.Paint(snow, new Tone(Color.white, new Color(0.84f, 0.9f, 0.97f), Color.white, new Color(0.7f, 0.78f, 0.88f)), 1f, 0f, 0.25f);
        }, 0f);
    }
}

using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>The profile banners: small drawn scenes behind the portrait on the profile card.</summary>
    public static class ProfileBanners
    {
        public static readonly string[] Names = { "Sunset", "Night sky", "Forest", "Ocean", "Cozy lamp", "Snowfall" };
        public static int Count => Names.Length;

        static readonly Dictionary<int, Sprite> Cache = new();

        public static Sprite Get(int index)
        {
            index = Mathf.Clamp(index, 0, Count - 1);
            if (Cache.TryGetValue(index, out var s) && s != null) return s;
            const int W = 640, H = 200;
            var p = new Painter(W, H);
            var rng = new System.Random(1234 + index);
            float R() => (float)rng.NextDouble();
            switch (index)
            {
                case 0: // sunset: warm sky, a low sun, layered hills
                    p.GradientV(0, 0, W, H, new Color(1f, 0.62f, 0.32f), new Color(0.36f, 0.22f, 0.42f));
                    p.Circle(470, 70, 46, new Color(1f, 0.86f, 0.5f));
                    Hills(p, 60, 0.012f, new Color(0.55f, 0.27f, 0.32f), 1f);
                    Hills(p, 34, 0.02f, new Color(0.3f, 0.15f, 0.24f), 2.3f);
                    break;
                case 1: // night sky: deep blue, stars, a crescent moon
                    p.GradientV(0, 0, W, H, new Color(0.16f, 0.2f, 0.42f), new Color(0.04f, 0.05f, 0.13f));
                    for (int i = 0; i < 70; i++) p.Circle(R() * W, 40 + R() * (H - 40), 0.8f + R() * 1.6f, new Color(1f, 0.97f, 0.85f, 0.5f + R() * 0.5f));
                    p.Circle(520, 140, 28, new Color(1f, 0.94f, 0.75f));
                    p.Circle(534, 148, 26, new Color(0.08f, 0.1f, 0.24f));
                    Hills(p, 30, 0.015f, new Color(0.06f, 0.08f, 0.16f), 0.5f);
                    break;
                case 2: // forest: green layers of round trees
                    p.GradientV(0, 0, W, H, new Color(0.62f, 0.82f, 0.66f), new Color(0.86f, 0.94f, 0.82f));
                    for (int layer = 0; layer < 3; layer++)
                    {
                        var c = Color.Lerp(new Color(0.46f, 0.66f, 0.46f), new Color(0.16f, 0.36f, 0.24f), layer / 2f);
                        for (int i = 0; i < 14; i++) p.Circle(i * 50 + R() * 30 + layer * 17, 50 - layer * 18 + R() * 20, 34 + R() * 12, c);
                        p.Rect(0, 0, W, 40 - layer * 14, c);
                    }
                    break;
                case 3: // ocean: sky, sea, gentle waves
                    p.GradientV(0, 0, W, H, new Color(0.2f, 0.5f, 0.72f), new Color(0.72f, 0.88f, 0.96f));
                    p.Rect(0, 0, W, 90, new Color(0.16f, 0.46f, 0.66f));
                    for (int row = 0; row < 4; row++)
                        for (int x = 0; x < W; x += 40)
                            p.Line(x + row * 13, 18 + row * 20, x + row * 13 + 22, 18 + row * 20, 2.5f, new Color(0.75f, 0.9f, 1f, 0.6f));
                    p.Circle(140, 150, 26, new Color(1f, 0.96f, 0.78f));
                    break;
                case 4: // cozy lamp: warm room tones and a glowing lamp
                    p.GradientV(0, 0, W, H, new Color(0.42f, 0.26f, 0.18f), new Color(0.72f, 0.48f, 0.3f));
                    for (int y = 0; y < H; y++)
                        for (int x = 0; x < W; x++)
                        {
                            float d = Mathf.Sqrt((x - 480f) * (x - 480f) + (y - 120f) * (y - 120f));
                            p.Blend(x, y, new Color(1f, 0.85f, 0.5f), Mathf.Clamp01(1f - d / 220f) * 0.6f);
                        }
                    p.Polygon(new Color(1f, 0.9f, 0.62f), new Vector2(450, 140), new Vector2(510, 140), new Vector2(524, 104), new Vector2(436, 104));
                    p.Rect(477, 20, 6, 84, new Color(0.3f, 0.2f, 0.14f));
                    p.Rect(0, 0, W, 22, new Color(0.3f, 0.18f, 0.12f));
                    break;
                default: // snowfall: pale blue, falling flakes, snowy ground
                    p.GradientV(0, 0, W, H, new Color(0.78f, 0.86f, 0.95f), new Color(0.5f, 0.62f, 0.8f));
                    Hills(p, 40, 0.01f, new Color(0.95f, 0.97f, 1f), 1.4f);
                    for (int i = 0; i < 90; i++) p.Circle(R() * W, R() * H, 1.2f + R() * 2.2f, new Color(1f, 1f, 1f, 0.6f + R() * 0.4f));
                    break;
            }
            s = p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
            s.name = "Banner " + Names[index];
            Cache[index] = s;
            return s;
        }

        static void Hills(Painter p, float height, float freq, Color c, float phase)
        {
            for (int x = 0; x < p.W; x++)
            {
                float h = height + Mathf.Sin(x * freq + phase) * height * 0.35f + Mathf.Sin(x * freq * 2.7f + phase * 2f) * height * 0.15f;
                for (int y = 0; y < h && y < p.H; y++) p.Blend(x, y, c, 1f);
            }
        }
    }
}

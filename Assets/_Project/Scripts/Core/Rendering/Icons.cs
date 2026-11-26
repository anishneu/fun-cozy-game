using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>Simple, chunky 128x128 icons drawn with Painter shapes (white, tint them in UI).</summary>
    public static class Icons
    {
        static Vector2 V(float x, float y) => new(x, y);

        public static void Draw(Painter p, IconKind k, Color c)
        {
            switch (k)
            {
                case IconKind.Heart:
                    p.Circle(44, 76, 26, c); p.Circle(84, 76, 26, c);
                    p.Polygon(c, V(20, 70), V(108, 70), V(64, 18));
                    break;
                case IconKind.Star:
                    Star(p, 64, 62, 56, 24, 5, c);
                    break;
                case IconKind.Crown:
                    p.Polygon(c, V(14, 30), V(114, 30), V(118, 96), V(88, 64), V(64, 106), V(40, 64), V(10, 96));
                    p.Rect(14, 18, 100, 14, c);
                    break;
                case IconKind.Bolt:
                    p.Polygon(c, V(72, 120), V(28, 58), V(60, 58), V(50, 8), V(100, 74), V(68, 74));
                    break;
                case IconKind.Moon:
                    p.Circle(64, 64, 50, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Painter.SdCircle(x, y, 90, 84, 42));
                    break;
                case IconKind.Sun:
                    p.Circle(64, 64, 28, c);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        p.Line(64 + Mathf.Cos(a) * 40, 64 + Mathf.Sin(a) * 40, 64 + Mathf.Cos(a) * 56, 64 + Mathf.Sin(a) * 56, 10, c);
                    }
                    break;
                case IconKind.Cloud:
                    p.Circle(44, 58, 24, c); p.Circle(70, 72, 30, c); p.Circle(94, 56, 20, c);
                    p.RoundRect(22, 34, 92, 30, 15, c);
                    break;
                case IconKind.Drop:
                    p.Circle(64, 48, 32, c);
                    p.Polygon(c, V(36, 62), V(92, 62), V(64, 118));
                    break;
                case IconKind.Snow:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        p.Line(64 - Mathf.Cos(a) * 52, 64 - Mathf.Sin(a) * 52, 64 + Mathf.Cos(a) * 52, 64 + Mathf.Sin(a) * 52, 10, c);
                    }
                    p.Circle(64, 64, 12, c);
                    break;
                case IconKind.Flag:
                    p.Rect(22, 10, 10, 108, c);
                    for (int y = 0; y < 4; y++)
                        for (int x = 0; x < 5; x++)
                            if ((x + y) % 2 == 0) p.Rect(32 + x * 16, 54 + y * 16, 16, 16, c);
                    p.Fill(32, 54, 112, 118, (px, py) => Mathf.Abs(Painter.SdRoundRect(px, py, 32, 54, 80, 64, 2)) - 2, c);
                    break;
                case IconKind.Sword:
                    p.Polygon(c, V(36, 44), V(98, 106), V(112, 112), V(106, 98), V(44, 36));
                    p.Line(24, 56, 56, 24, 12, c);
                    p.Line(16, 16, 36, 36, 12, c);
                    break;
                case IconKind.Shield:
                    p.Polygon(c, V(20, 104), V(64, 118), V(108, 104), V(104, 52), V(64, 10), V(24, 52));
                    break;
                case IconKind.Cup:
                    p.RoundRect(24, 18, 66, 70, 14, c);
                    p.Ring(92, 54, 16, 9, c);
                    for (int i = 0; i < 3; i++) p.Line(38 + i * 18, 96, 42 + i * 18, 118, 7, c);
                    break;
                case IconKind.Paw:
                    p.Ellipse(64, 46, 30, 24, c);
                    p.Circle(30, 80, 12, c); p.Circle(52, 98, 12, c); p.Circle(76, 98, 12, c); p.Circle(98, 80, 12, c);
                    break;
                case IconKind.Kart:
                    p.RoundRect(14, 40, 100, 34, 12, c);
                    p.RoundRect(48, 70, 30, 30, 8, c);
                    p.Circle(34, 34, 16, c); p.Circle(94, 34, 16, c);
                    break;
                case IconKind.Shuriken:
                    Star(p, 64, 64, 58, 14, 4, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Painter.SdCircle(x, y, 64, 64, 10));
                    break;
                case IconKind.Smoke:
                    p.Circle(42, 46, 26, c); p.Circle(80, 50, 30, c); p.Circle(60, 82, 28, c); p.Circle(92, 86, 18, c);
                    break;
                case IconKind.Trophy:
                    p.RoundRect(34, 52, 60, 62, 20, c);
                    p.Ring(30, 92, 14, 8, c); p.Ring(98, 92, 14, 8, c);
                    p.Rect(56, 28, 16, 28, c);
                    p.RoundRect(36, 10, 56, 20, 6, c);
                    break;
                case IconKind.Chat:
                    p.RoundRect(12, 36, 104, 76, 24, c);
                    p.Polygon(c, V(30, 44), V(54, 44), V(24, 14));
                    break;
                case IconKind.Hand:
                    p.RoundRect(34, 14, 60, 64, 22, c);
                    for (int i = 0; i < 4; i++) p.RoundRect(34 + i * 15, 60, 13, 54 - Mathf.Abs(i - 1.5f) * 8, 6, c);
                    p.Line(30, 40, 14, 70, 14, c);
                    break;
                case IconKind.Door:
                    p.RoundRect(28, 8, 72, 112, 10, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Painter.SdCircle(x, y, 84, 62, 7));
                    break;
                case IconKind.Tv:
                    p.RoundRect(10, 22, 108, 76, 14, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Painter.SdRoundRect(x, y, 22, 34, 84, 52, 8));
                    p.Line(46, 98, 34, 120, 7, c); p.Line(82, 98, 94, 120, 7, c);
                    break;
                case IconKind.Play:
                    p.Polygon(c, V(36, 16), V(36, 112), V(112, 64));
                    break;
                case IconKind.Home:
                    p.Polygon(c, V(10, 64), V(64, 116), V(118, 64));
                    p.Rect(26, 12, 76, 56, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Painter.SdRoundRect(x, y, 52, 12, 24, 36, 4));
                    break;
                case IconKind.Shell:
                    p.Circle(64, 64, 52, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Mathf.Abs(Painter.SdCircle(x, y, 64, 64, 34)) - 4);
                    p.Erase(0, 0, 128, 128, (x, y) => Mathf.Abs(y - 64f) - 4);
                    break;
                case IconKind.Clock:
                    p.Ring(64, 64, 50, 12, c);
                    p.Line(64, 64, 64, 98, 9, c);
                    p.Line(64, 64, 88, 56, 9, c);
                    break;
                case IconKind.Person:
                    p.Circle(64, 88, 26, c);
                    p.RoundRect(22, 10, 84, 54, 26, c);
                    break;
                case IconKind.Gear:
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        p.Line(64, 64, 64 + Mathf.Cos(a) * 54, 64 + Mathf.Sin(a) * 54, 20, c);
                    }
                    p.Circle(64, 64, 40, c);
                    p.Erase(0, 0, 128, 128, (x, y) => Painter.SdCircle(x, y, 64, 64, 16));
                    break;
            }
        }

        static void Star(Painter p, float cx, float cy, float outer, float inner, int points, Color c)
        {
            var pts = new Vector2[points * 2];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / points;
                float r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            p.Polygon(c, pts);
        }
    }
}

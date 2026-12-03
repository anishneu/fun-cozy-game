using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The game cards' hero art on the TV menu, drawn in code and gently animated: a kart racing
    /// along the beach road (wheels spinning, bobbing, speed lines streaming past), and Ninja vs
    /// Samurai's crossed swords over a spinning shuriken with the crown above, on a blue / red split.
    /// </summary>
    public static class GameArt
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }

        static readonly Color Ink = new(0.12f, 0.1f, 0.14f);

        // ---------------- sprites ----------------

        /// <summary>The beach scene behind the kart: sky, sea, sand and the road.</summary>
        static Sprite BeachBg => Get("beach", () =>
        {
            const int W = 512, H = 200;
            var p = new Painter(W, H);
            p.GradientV(0, 0, W, H, new Color(0.98f, 0.86f, 0.62f), new Color(0.5f, 0.76f, 0.95f));
            p.Circle(420, 160, 26, new Color(1f, 0.95f, 0.75f));
            p.Rect(0, 82, W, 30, new Color(0.25f, 0.62f, 0.82f));
            p.Rect(0, 82, W, 3, new Color(0.85f, 0.95f, 1f, 0.7f));
            p.Rect(0, 62, W, 22, new Color(0.96f, 0.86f, 0.62f));
            p.Rect(0, 0, W, 64, new Color(0.36f, 0.36f, 0.42f));
            p.Rect(0, 60, W, 5, new Color(0.95f, 0.95f, 0.95f));
            for (int x = 0; x < W; x += 64) p.Rect(x + 10, 26, 34, 5, new Color(1f, 1f, 1f, 0.85f));
            // a couple of palms
            foreach (var px in new[] { 60f, 300f })
            {
                p.Line(px, 84, px + 6, 140, 5, new Color(0.45f, 0.32f, 0.22f));
                for (int k = 0; k < 5; k++)
                {
                    float a = (k / 4f - 0.5f) * 2.6f;
                    p.Line(px + 6, 140, px + 6 + Mathf.Sin(a) * 26, 140 + Mathf.Cos(a) * 12 - 4, 5, new Color(0.24f, 0.6f, 0.34f));
                }
            }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        /// <summary>A sporty little kart from the side (facing right), driver in a helmet; wheels are separate.</summary>
        public static Sprite KartBody => Get("kartBody", () =>
        {
            var p = new Painter(256, 160);
            var body = new Color(1f, 0.55f, 0.2f);
            var dark = new Color(0.17f, 0.22f, 0.26f);
            p.Ellipse(128, 18, 104, 8, new Color(0f, 0f, 0f, 0.25f));
            // rear wing
            p.InkRoundRect(40, 70, 8, 34, 3, dark, 3f);
            p.InkPolygon(dark, 3f, new Vector2(20, 100), new Vector2(72, 100), new Vector2(68, 114), new Vector2(24, 114));
            // seat back and driver
            p.InkRoundRect(66, 78, 22, 40, 7, dark, 3f);
            p.InkCircle(100, 112, 24, new Color(0.17f, 0.42f, 0.43f), 3f);
            p.Fill(76, 88, 124, 136, (x, y) => Mathf.Max(Painter.SdCircle(x, y, 100, 112, 24), -(y - 116f) + 0f) , new Color(0.2f, 0.48f, 0.5f));
            p.InkPolygon(new Color(0.1f, 0.12f, 0.2f), 2f, new Vector2(108, 106), new Vector2(124, 108), new Vector2(122, 122), new Vector2(106, 120));
            p.Polygon(new Color(1f, 1f, 1f, 0.7f), new Vector2(111, 116), new Vector2(118, 117), new Vector2(117, 120), new Vector2(110, 119));
            p.Rect(78, 122, 44, 5, body);
            // steering wheel
            p.Line(122, 86, 136, 104, 4, Ink);
            p.InkCircle(137, 105, 7, dark, 2f);
            // body
            p.InkPolygon(body, 3.5f, new Vector2(28, 38), new Vector2(214, 38), new Vector2(240, 54), new Vector2(222, 76), new Vector2(150, 78),
                new Vector2(126, 92), new Vector2(60, 92), new Vector2(34, 78));
            p.Polygon(new Color(1f, 0.75f, 0.45f), new Vector2(44, 80), new Vector2(124, 80), new Vector2(118, 87), new Vector2(50, 87));
            p.Polygon(new Color(1f, 0.95f, 0.85f), new Vector2(60, 52), new Vector2(206, 52), new Vector2(202, 60), new Vector2(64, 60));
            p.InkCircle(156, 66, 10, new Color(1f, 0.95f, 0.85f), 2.5f);
            p.InkRoundRect(214, 34, 32, 14, 6, dark, 3f);
            p.InkRoundRect(12, 46, 20, 10, 4, new Color(0.6f, 0.62f, 0.66f), 2.5f);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        /// <summary>A kart wheel with spokes (so the spin shows).</summary>
        public static Sprite Wheel => Get("wheel", () =>
        {
            var p = new Painter(72, 72);
            p.InkCircle(36, 36, 31, new Color(0.14f, 0.14f, 0.17f), 3f);
            p.Circle(36, 36, 17, new Color(0.85f, 0.87f, 0.9f));
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 2f;
                p.Line(36, 36, 36 + Mathf.Cos(a) * 16, 36 + Mathf.Sin(a) * 16, 3.5f, new Color(0.45f, 0.47f, 0.52f));
            }
            p.Circle(36, 36, 6, new Color(1f, 0.55f, 0.2f));
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        /// <summary>Ninja blue on the left, samurai red on the right, split by a bright diagonal slash.</summary>
        static Sprite DuelBg => Get("duel", () =>
        {
            const int W = 512, H = 200;
            var p = new Painter(W, H);
            var blue = new Color(0.2f, 0.27f, 0.55f);
            var red = new Color(0.6f, 0.16f, 0.17f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float split = W * 0.5f + (y - H * 0.5f) * 0.55f;
                    float d = x - split;
                    var c = d < 0f ? Color.Lerp(blue * 0.8f, blue, (float)y / H) : Color.Lerp(red * 0.8f, red, (float)y / H);
                    c.a = 1f;
                    p.Blend(x, y, c, 1f);
                    if (Mathf.Abs(d) < 5f) p.Blend(x, y, new Color(1f, 0.92f, 0.7f), Mathf.Clamp01(1f - Mathf.Abs(d) / 5f));
                }
            p.Circle(110, 150, 30, new Color(1f, 1f, 1f, 0.08f));
            p.Circle(400, 50, 44, new Color(1f, 1f, 1f, 0.06f));
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        // ---------------- heroes ----------------

        static RectTransform Frame(Transform parent, Sprite bg, string name)
        {
            var mask = UiKit.Picture(parent, SpriteKit.Rounded(20), Color.white, name);
            mask.type = Image.Type.Sliced;
            mask.preserveAspect = false;
            mask.Size(height: 150);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var img = UiKit.Picture(mask.transform, bg, Color.white, "Background");
            img.preserveAspect = false;
            img.rectTransform.Stretch();
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2.56f;
            return mask.rectTransform;
        }

        /// <summary>The Kart Racing hero: the kart cruising along the beach road.</summary>
        public static RectTransform KartHero(Transform parent)
        {
            var frame = Frame(parent, BeachBg, "KartHero");
            var anim = frame.gameObject.AddComponent<GameHeroAnim>();
            for (int i = 0; i < 4; i++)
            {
                var line = UiKit.Picture(frame, SpriteKit.Rounded(4), new Color(1f, 1f, 1f, 0.55f), "SpeedLine");
                line.type = Image.Type.Sliced;
                line.preserveAspect = false;
                line.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(60 + i * 14, 4), offset: new Vector2(0, -12 + i * 16));
                anim.Lines.Add(line.rectTransform);
            }
            var kart = UiKit.Rect("Kart", frame);
            kart.Place(new Vector2(0.5f, 0f), new Vector2(256, 160) * 0.72f, new Vector2(0.5f, 0f), new Vector2(0, 4));
            var body = UiKit.Picture(kart, KartBody, Color.white, "Body");
            body.preserveAspect = false;
            body.rectTransform.Stretch();
            const float s = 0.72f;
            foreach (var (x, r) in new[] { (70f, 28f), (198f, 25f) })
            {
                var w = UiKit.Picture(kart, Wheel, Color.white, "Wheel");
                w.rectTransform.anchorMin = w.rectTransform.anchorMax = Vector2.zero;
                w.rectTransform.sizeDelta = Vector2.one * r * 2f * s;
                w.rectTransform.anchoredPosition = new Vector2(x * s, 34f * s);
                anim.Wheels.Add(w.rectTransform);
            }
            anim.Bob = kart;
            return frame;
        }

        /// <summary>The Ninja vs Samurai hero: crossed swords over a spinning shuriken, the crown above.</summary>
        public static RectTransform DuelHero(Transform parent)
        {
            var frame = Frame(parent, DuelBg, "DuelHero");
            var anim = frame.gameObject.AddComponent<GameHeroAnim>();
            var steel = new Color(0.9f, 0.93f, 0.98f);
            for (int i = 0; i < 2; i++)
            {
                var sword = UiKit.Picture(frame, SpriteKit.Icon(IconKind.Sword), steel, "Sword");
                sword.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(92, 92), offset: new Vector2(i == 0 ? -8 : 8, -14));
                sword.rectTransform.localScale = new Vector3(i == 0 ? 1f : -1f, 1f, 1f);
                sword.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.4f);
            }
            var star = UiKit.Picture(frame, SpriteKit.Icon(IconKind.Shuriken), new Color(0.12f, 0.13f, 0.18f), "Shuriken");
            star.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(50, 50), offset: new Vector2(0, -14));
            var ring = UiKit.Picture(star.transform, SpriteKit.Circle, new Color(1f, 0.92f, 0.7f, 0.9f), "Glint");
            ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(10, 10));
            anim.Spin = star.rectTransform;
            var crown = UiKit.Picture(frame, SpriteKit.Icon(IconKind.Crown), HudKit.Gold, "Crown");
            crown.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(40, 40), new Vector2(0.5f, 1f), new Vector2(0, -4));
            crown.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.35f);
            anim.Bob = crown.rectTransform;
            anim.BobAmount = 4f;
            return frame;
        }
    }

    /// <summary>Moves the hero art: wheels spin, a part bobs, speed lines stream past, something spins.</summary>
    public sealed class GameHeroAnim : MonoBehaviour
    {
        public readonly List<RectTransform> Wheels = new(), Lines = new();
        public RectTransform Bob, Spin;
        public float BobAmount = 2.5f;
        Vector2 _bobBase;
        bool _init;
        float _t;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            if (!_init && Bob != null) { _bobBase = Bob.anchoredPosition; _init = true; }
            foreach (var w in Wheels) w.localRotation = Quaternion.Euler(0, 0, -_t * 540f);
            if (Bob != null) Bob.anchoredPosition = _bobBase + new Vector2(0f, Mathf.Abs(Mathf.Sin(_t * 7f)) * BobAmount);
            if (Spin != null) Spin.localRotation = Quaternion.Euler(0, 0, -_t * 120f);
            float width = ((RectTransform)transform).rect.width;
            for (int i = 0; i < Lines.Count; i++)
            {
                var l = Lines[i];
                float x = Mathf.Repeat(-_t * 420f - i * 137f, width + 200f) - width * 0.5f - 100f;
                l.anchoredPosition = new Vector2(x, l.anchoredPosition.y);
            }
        }
    }
}

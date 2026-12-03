using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// The lobby's buttons: a chunky pill with a soft top-to-bottom gradient, a gloss highlight and
    /// a darker "lip" underneath (so it reads as something you can press), an optional thin rim,
    /// and bold text with an outline. Built by <see cref="UiKit.Button"/>; colored by
    /// <see cref="UiKit.SetButtonStyle"/>; animated by <see cref="UiButtonFx"/>.
    /// </summary>
    public static class UiButtonArt
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }

        const int W = 128, H = 64, R = 18;
        static readonly Vector4 Border = new(24, 31, 24, 31);

        static float Shape(float x, float y, float inset = 1f) => Painter.SdRoundRect(x, y, inset, inset, W - inset * 2f, H - inset * 2f, R - inset);

        /// <summary>The face, cel-shaded: full color above, a flat darker band along the bottom (tinted by the button color).</summary>
        public static Sprite Face => Get("face3", () =>
        {
            var p = new Painter(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = Shape(x + 0.5f, y + 0.5f);
                    if (d >= 0.5f) continue;
                    float band = Mathf.Clamp01((y + 0.5f) - H * 0.36f);   // hard edge, 1 px soft
                    var c = Color.Lerp(new Color(0.82f, 0.82f, 0.82f), Color.white, band);
                    p.Blend(x, y, c, Mathf.Clamp01(0.5f - d));
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, Border);
        });

        /// <summary>The lip under the face (a flat rounded rectangle).</summary>
        public static Sprite Lip => Get("lip3", () =>
        {
            var p = new Painter(W, H);
            p.Fill(0, 0, W, H, (x, y) => Shape(x, y), Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, Border);
        });

        /// <summary>A thin light line just under the top edge (the "catchlight").</summary>
        public static Sprite Gloss => Get("hiline", () =>
        {
            var p = new Painter(64, 8);
            p.Fill(0, 0, 64, 8, (x, y) => Painter.SdRoundRect(x, y, 1, 2, 62, 4, 2), Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, new Vector4(4, 0, 4, 0));
        });

        /// <summary>The ink outline around the face.</summary>
        public static Sprite Rim => Get("rim3", () =>
        {
            var p = new Painter(W, H);
            p.Fill(0, 0, W, H, (x, y) => Mathf.Abs(Shape(x, y, 1.8f)) - 1.8f, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, Border);
        });

        /// <summary>A round chip with a thin ring (holds a button's icon).</summary>
        public static Sprite Chip => Get("chip", () =>
        {
            var p = new Painter(64, 64);
            p.Circle(32, 32, 30, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        /// <summary>A soft vertical streak of light (swept across on hover).</summary>
        public static Sprite Shine => Get("shine", () =>
        {
            var p = new Painter(32, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - 16f) / 16f;
                    p.Blend(x, y, Color.white, Mathf.Clamp01(1f - d * d) * (d < 0.25f ? 1f : 0.7f));
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        /// <summary>A soft glow around a pill (alpha falls off outside the edge), 9-sliced.</summary>
        public static Sprite Glow => Get("glow", () =>
        {
            const int GW = 160, GH = 96, pad = 16;
            var p = new Painter(GW, GH);
            for (int y = 0; y < GH; y++)
                for (int x = 0; x < GW; x++)
                {
                    float d = Painter.SdRoundRect(x + 0.5f, y + 0.5f, pad, pad, GW - pad * 2, GH - pad * 2, (GH - pad * 2) * 0.5f);
                    float a = d <= 0f ? 0.55f : Mathf.Clamp01(1f - d / pad) * 0.55f;
                    p.Blend(x, y, Color.white, a * a * 1.8f);
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f, new Vector4(48, 47, 48, 47));
        });

        /// <summary>A little four-point twinkle.</summary>
        public static Sprite Sparkle => Get("sparkle", () =>
        {
            var p = new Painter(48, 48);
            p.Polygon(Color.white, new Vector2(24, 1), new Vector2(28, 20), new Vector2(47, 24), new Vector2(28, 28), new Vector2(24, 47), new Vector2(20, 28), new Vector2(1, 24), new Vector2(20, 20));
            p.Circle(24, 24, 5, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 100f);
        });

        /// <summary>Button colors: the face, the lip under it, the rim, the text and its outline.</summary>
        public struct Palette { public Color Face, Lip, Rim, Ink, InkOutline, Glow, Sparkle, Chip, ChipIcon; }

        public static Palette For(Color c)
        {
            float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            // the house colors get a richer version: the accent a juicy orange, the default a clearer teal
            if (Close(c, UiKit.AccentColor)) c = new Color(1f, 0.56f, 0.2f);
            else if (Close(c, UiKit.ButtonColor)) c = new Color(0.18f, 0.43f, 0.44f);
            c.a = 1f;
            var lip = new Color(c.r * 0.5f, c.g * 0.48f, c.b * 0.5f, 1f);
            var ink = new Color(lip.r * 0.55f, lip.g * 0.55f, lip.b * 0.6f, 1f);
            bool light = lum > 0.8f;
            bool dark = lum < 0.45f;
            return new Palette
            {
                Face = c,
                Lip = ink,
                Rim = ink,
                Ink = light ? UiKit.DarkText : new Color(1f, 0.98f, 0.94f),
                InkOutline = light ? new Color(1f, 1f, 1f, 0.4f) : new Color(ink.r, ink.g, ink.b, 0.9f),
                Glow = Color.Lerp(c, new Color(1f, 0.95f, 0.75f), 0.35f),
                Sparkle = dark ? new Color(0.8f, 1f, 0.94f) : new Color(1f, 0.93f, 0.6f),
                Chip = Color.Lerp(c, new Color(1f, 0.98f, 0.94f), 0.82f),
                ChipIcon = new Color(lip.r * 0.9f, lip.g * 0.9f, lip.b * 0.9f, 1f),
            };
        }

        static bool Close(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.03f;
    }

    /// <summary>
    /// Button motion: lifts and brightens on hover with a glow, a little burst of sparkles and a
    /// streak of light sweeping across; the icon chip pops (no spinning); sinks into its lip when
    /// pressed and bounces on release. Main buttons glint now and then.
    /// Disabled buttons go flat and grey.
    /// </summary>
    public sealed class UiButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public RectTransform Face, Lip, Shine, Icon, Sparkles;
        public Image FaceImage, LipImage, ShineImage, GlowImage;
        public Color FaceColor = Color.white, LipColor = Color.grey, GlowColor = Color.white, SparkleColor = Color.white;
        public float Depth = 5f;
        public bool IdleShine;

        Button _btn;
        bool _over, _down;
        float _lift, _shineT = -1f, _bounce, _hop, _nextIdle, _glow;

        // the sparkle burst: a few twinkles that pop out around the edge
        sealed class Twinkle { public RectTransform Rt; public Image Img; public float Age = 9f, Life, Delay, Spin, Size; public Vector2 From, Dir; }
        readonly List<Twinkle> _twinkles = new();
        Quaternion _iconRot;
        bool _iconInit;

        void Awake()
        {
            _btn = GetComponent<Button>();
            _nextIdle = Time.unscaledTime + Random.Range(1.5f, 4f);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _over = true;
            if (Interactable) { StartShine(); _hop = 1f; Burst(); Audio.Play(Sfx.UiHover); }
        }

        /// <summary>Pop six twinkles out from around the edge, a little staggered.</summary>
        void Burst()
        {
            if (Sparkles == null) return;
            var rect = Sparkles.rect;
            if (rect.width < 1f) return;
            while (_twinkles.Count < 6)
            {
                var img = new GameObject("Twinkle", typeof(RectTransform)).AddComponent<Image>();
                img.transform.SetParent(Sparkles, false);
                img.sprite = UiButtonArt.Sparkle;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0f);
                _twinkles.Add(new Twinkle { Rt = img.rectTransform, Img = img });
            }
            for (int i = 0; i < _twinkles.Count; i++)
            {
                var t = _twinkles[i];
                // spread around the edge: one at each end, two on top, two below
                float u = (i + Random.Range(0.15f, 0.85f)) / _twinkles.Count;
                Vector2 pos, dir;
                if (i == 0 || i == 3)
                {
                    pos = new Vector2((i == 0 ? -0.5f : 0.5f) * rect.width, Random.Range(-0.2f, 0.2f) * rect.height);
                    dir = new Vector2(i == 0 ? -1f : 1f, Random.Range(-0.4f, 0.4f));
                }
                else
                {
                    float sx = Mathf.Lerp(-0.4f, 0.4f, u);
                    bool top = i % 2 == 1;
                    pos = new Vector2(sx * rect.width, (top ? 0.5f : -0.5f) * rect.height);
                    dir = new Vector2(sx * 0.6f, top ? 1f : -1f);
                }
                t.From = pos;
                t.Dir = dir.normalized;
                t.Age = 0f;
                t.Delay = i * 0.035f;
                t.Life = Random.Range(0.45f, 0.65f);
                t.Spin = Random.Range(-260f, 260f);
                t.Size = Random.Range(12f, 20f);
            }
        }

        public void OnPointerExit(PointerEventData e) { _over = false; _down = false; }
        public void OnPointerDown(PointerEventData e) { if (Interactable) _down = true; }

        public void OnPointerUp(PointerEventData e)
        {
            if (_down && _over) _bounce = 1f;
            _down = false;
        }

        void OnDisable() { _over = _down = false; _lift = 0f; transform.localScale = Vector3.one; }

        bool Interactable => _btn == null || _btn.interactable;

        void StartShine() => _shineT = 0f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool on = Interactable;

            // lift: up a little on hover, down into the lip when pressed
            float target = !on ? -Depth * 0.6f : _down ? -Depth : _over ? 2f : 0f;
            _lift = Mathf.Lerp(_lift, target, 1f - Mathf.Exp(-28f * dt));
            if (Face != null) { Face.offsetMin = new Vector2(0f, Depth + _lift); Face.offsetMax = new Vector2(0f, _lift); }

            // colors: brighter on hover, flat grey when disabled
            if (FaceImage != null)
            {
                var c = FaceColor;
                if (!on) c = Color.Lerp(c, new Color(0.45f, 0.47f, 0.48f), 0.65f);
                else if (_over && !_down) c = new Color(Mathf.Min(1f, c.r * 1.1f + 0.03f), Mathf.Min(1f, c.g * 1.1f + 0.03f), Mathf.Min(1f, c.b * 1.1f + 0.03f));
                FaceImage.color = c;
                if (LipImage != null) LipImage.color = on ? LipColor : Color.Lerp(LipColor, new Color(0.25f, 0.26f, 0.27f), 0.65f);
            }

            // release bounce + a slight swell on hover
            _bounce = Mathf.MoveTowards(_bounce, 0f, dt / 0.28f);
            float swell = (_over && on && !_down ? 1.02f : 1f) + 0.05f * Mathf.Sin((1f - _bounce) * Mathf.PI) * _bounce;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * swell, 1f - Mathf.Exp(-20f * dt));

            // the icon chip gives a soft squash-and-stretch pop on hover (no spinning); the button stays level
            _hop = Mathf.MoveTowards(_hop, 0f, dt / 0.35f);
            float hk = 1f - _hop;
            if (Icon != null)
            {
                if (!_iconInit) { _iconRot = Icon.localRotation; _iconInit = true; }   // e.g. an arrow turned to point left
                float pop = _hop > 0f ? Mathf.Sin(hk * Mathf.PI) : 0f;
                Icon.localScale = new Vector3(1f + 0.18f * pop, 1f + 0.12f * pop, 1f);
                Icon.localRotation = _iconRot;
            }

            // glow: fades in on hover and breathes
            _glow = Mathf.MoveTowards(_glow, _over && on ? 1f : 0f, dt / 0.18f);
            if (GlowImage != null)
            {
                float breathe = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
                GlowImage.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0.55f * _glow * breathe);
            }

            // twinkles: pop out, drift away from the edge, spin, shrink and fade
            foreach (var t in _twinkles)
            {
                if (t.Age > t.Delay + t.Life) { if (t.Img.color.a > 0f) t.Img.color = new Color(1f, 1f, 1f, 0f); continue; }
                t.Age += dt;
                if (t.Age < t.Delay) { t.Img.color = new Color(1f, 1f, 1f, 0f); continue; }
                float k = Mathf.Clamp01((t.Age - t.Delay) / t.Life);
                float pop = Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI * 0.5f) * (1f - k * k);
                t.Rt.anchoredPosition = t.From + t.Dir * (8f + 26f * (1f - (1f - k) * (1f - k)));
                t.Rt.sizeDelta = Vector2.one * t.Size * (0.4f + 0.9f * pop);
                t.Rt.localRotation = Quaternion.Euler(0, 0, t.Spin * k);
                t.Img.color = new Color(SparkleColor.r, SparkleColor.g, SparkleColor.b, pop);
            }

            // light sweep (on hover, and now and then on the main buttons)
            if (IdleShine && on && Time.unscaledTime > _nextIdle)
            {
                _nextIdle = Time.unscaledTime + Random.Range(3.5f, 6.5f);
                if (_shineT < 0f) StartShine();
            }
            if (Shine != null && Face != null)
            {
                if (_shineT >= 0f)
                {
                    _shineT += dt / 0.55f;
                    float w = Face.rect.width;
                    float e = 1f - (1f - Mathf.Clamp01(_shineT)) * (1f - Mathf.Clamp01(_shineT));
                    Shine.anchoredPosition = new Vector2(Mathf.Lerp(-w * 0.5f - 40f, w * 0.5f + 40f, e), 0f);
                    ShineImage.color = new Color(1f, 1f, 1f, 0.5f * Mathf.Sin(Mathf.Clamp01(_shineT) * Mathf.PI));
                    if (_shineT >= 1f) _shineT = -1f;
                }
                else ShineImage.color = new Color(1f, 1f, 1f, 0f);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// The mini-games' HUD style: minimal, anime title-card look. Flat shapes only (plates, diamonds,
    /// thin rings), deep ink and paper white with one hot accent (and the team colors in the dojo),
    /// bold type, a thin accent stripe under the important bits, and segmented bars. Each game has
    /// its own <see cref="Theme"/>: Alpine Racing is tangerine on navy with slanted plates and italic
    /// type; Covet the Crown is crimson on charcoal grey with corner-cut plates and upright type.
    /// Everything is drawn in code.
    /// </summary>
    public static class HudKit
    {
        // ---------------- themes ----------------

        /// <summary>A game's HUD look: its palette, its plate shape and its type.</summary>
        public sealed class Theme
        {
            public string Name;
            /// <summary>The dark plates (alpha 1; <see cref="Ink"/> and <see cref="InkSoft"/> fade it).</summary>
            public Color Dark;
            /// <summary>The one accent.</summary>
            public Color Accent;
            /// <summary>Highlights: ranks, charges, "ready".</summary>
            public Color Highlight;
            /// <summary>Text and icons on an accent plate (primary buttons, your row).</summary>
            public Color OnAccent = new(0.07f, 0.08f, 0.12f, 1f);
            /// <summary>Corner-cut "blade tag" plates instead of slanted parallelograms.</summary>
            public bool Notched;
            /// <summary>Bold italic (racing) or upright bold (the dojo).</summary>
            public bool Italic = true;
            /// <summary>How far the menu's side panel leans, and the angle of the backdrop's lines.</summary>
            public float Lean = -6f, LineAngle = 14f;
            /// <summary>How far each menu button steps out from the one above.</summary>
            public float Step = 12f;
        }

        /// <summary>Alpine Racing (and the default): tangerine on deep navy, slanted, italic.</summary>
        public static readonly Theme Racing = new()
        {
            Name = "racing",
            Dark = new Color(0.07f, 0.08f, 0.12f, 1f),
            Accent = new Color(1f, 0.55f, 0.18f, 1f),
            Highlight = new Color(1f, 0.82f, 0.3f, 1f),
        };

        /// <summary>Covet the Crown: crimson on charcoal grey, corner-cut plates, upright type, level lines.</summary>
        public static readonly Theme Crown = new()
        {
            Name = "crown",
            Dark = new Color(0.12f, 0.12f, 0.14f, 1f),
            Accent = new Color(0.86f, 0.17f, 0.22f, 1f),
            Highlight = new Color(1f, 0.92f, 0.7f, 1f),
            OnAccent = new Color(0.98f, 0.97f, 0.94f, 1f),
            Notched = true,
            Italic = false,
            Lean = 0f,
            LineAngle = 0f,
            Step = 0f,
        };

        /// <summary>The look in use. Each game sets it when its scene starts; the lobby puts the default back.</summary>
        public static Theme Current = Racing;

        // ---------------- palette ----------------
        public static Color Ink => WithAlpha(Current.Dark, 0.88f);
        public static Color InkSolid => Current.Dark;
        public static Color InkSoft => WithAlpha(Current.Dark, 0.6f);
        static Color WithAlpha(Color c, float a) { c.a = a; return c; }
        public static readonly Color Paper = new(0.98f, 0.97f, 0.94f, 1f);
        public static readonly Color PaperDim = new(0.98f, 0.97f, 0.94f, 0.6f);
        public static readonly Color PaperFaint = new(0.98f, 0.97f, 0.94f, 0.14f);
        /// <summary>The one hot accent (the theme's: tangerine for racing, crimson for the dojo).</summary>
        public static Color Hot => Current.Accent;
        /// <summary>Text and icons that sit on the accent.</summary>
        public static Color OnHot => Current.OnAccent;
        /// <summary>Highlights: ranks, charges, "ready".</summary>
        public static Color Gold => Current.Highlight;
        public static readonly Color NinjaBlue = new(0.4f, 0.55f, 1f, 1f);
        public static readonly Color SamuraiRed = new(1f, 0.36f, 0.3f, 1f);

        // ---------------- shapes ----------------
        static readonly Dictionary<string, Sprite> Cache = new();

        static Sprite Get(string key, Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }

        static Sprite Poly(string key, int w, int h, Vector2[] pts, Vector4 border, float ppu = 100f, float outline = 0f) => Get(key, () =>
        {
            var p = new Painter(w, h);
            if (outline > 0f) p.Fill(0, 0, w, h, (x, y) => Mathf.Abs(Painter.SdPolygon(pts, x, y)) - outline * 0.5f, Color.white);
            else p.Fill(0, 0, w, h, (x, y) => Painter.SdPolygon(pts, x, y), Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), ppu, border);
        });

        /// <summary>The theme's plate: a parallelogram leaning right (or left), 9-sliced so it stretches
        /// sideways, or in the dojo a "blade tag" with two opposite corners cut off.</summary>
        public static Sprite Slant(bool left = false) => Current.Notched ? Notch(left) : left
            ? Poly("slantL", 96, 64, new[] { new Vector2(0, 64), new Vector2(78, 64), new Vector2(96, 0), new Vector2(18, 0) }, new Vector4(22, 0, 22, 0))
            : Poly("slantR", 96, 64, new[] { new Vector2(0, 0), new Vector2(78, 0), new Vector2(96, 64), new Vector2(18, 64) }, new Vector4(22, 0, 22, 0));

        /// <summary>A rectangle with the top-left and bottom-right corners cut (mirrored: the other two).</summary>
        public static Sprite Notch(bool mirrored = false) => mirrored
            ? Poly("notchL", 96, 64, new[] { new Vector2(0, 16), new Vector2(16, 0), new Vector2(96, 0), new Vector2(96, 48), new Vector2(80, 64), new Vector2(0, 64) }, new Vector4(20, 20, 20, 20))
            : Poly("notchR", 96, 64, new[] { new Vector2(0, 0), new Vector2(80, 0), new Vector2(96, 16), new Vector2(96, 64), new Vector2(16, 64), new Vector2(0, 48) }, new Vector4(20, 20, 20, 20));

        /// <summary>The outline of the theme's plate.</summary>
        public static Sprite SlantLine => Current.Notched
            ? Poly("notchLine", 96, 64, new[] { new Vector2(2, 2), new Vector2(79, 2), new Vector2(94, 17), new Vector2(94, 62), new Vector2(17, 62), new Vector2(2, 47) }, new Vector4(22, 22, 22, 22), 100f, 3f)
            : Poly("slantLine", 96, 64, new[] { new Vector2(2, 2), new Vector2(77, 2), new Vector2(94, 62), new Vector2(19, 62) }, new Vector4(24, 4, 24, 4), 100f, 3f);

        public static Sprite Diamond => Poly("diamond", 128, 128, new[] { new Vector2(64, 1), new Vector2(127, 64), new Vector2(64, 127), new Vector2(1, 64) }, Vector4.zero);
        public static Sprite DiamondLine => Poly("diamondLine", 128, 128, new[] { new Vector2(64, 4), new Vector2(124, 64), new Vector2(64, 124), new Vector2(4, 64) }, Vector4.zero, 100f, 4f);

        /// <summary>A thin ring (portrait frames).</summary>
        public static Sprite ThinRing => Get("thinRing", () =>
        {
            var p = new Painter(128, 128);
            p.Ring(64, 64, 59, 6, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });

        // ---------------- pieces ----------------

        /// <summary>A slanted plate (sliced; give it a size).</summary>
        public static Image Plate(Transform parent, string name, Color color, bool leanLeft = false)
        {
            var img = UiKit.Picture(parent, Slant(leanLeft), color, name);
            img.type = Image.Type.Sliced;
            img.preserveAspect = false;
            return img;
        }

        /// <summary>The thin accent stripe that sits under a plate, a little lower and to the left.</summary>
        public static Image Stripe(RectTransform plate, Color color, float thickness = 6f, Vector2? offset = null)
        {
            var s = Plate(plate.parent, plate.name + " stripe", color);
            var rt = s.rectTransform;
            rt.anchorMin = plate.anchorMin; rt.anchorMax = plate.anchorMax; rt.pivot = plate.pivot;
            rt.sizeDelta = new Vector2(plate.sizeDelta.x, thickness);
            var o = offset ?? new Vector2(-10f, -6f);
            rt.anchoredPosition = plate.anchoredPosition + new Vector2(o.x, o.y - plate.sizeDelta.y * plate.pivot.y + thickness * 0.5f);
            s.transform.SetSiblingIndex(plate.GetSiblingIndex());
            var le = s.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            return s;
        }

        /// <summary>Bold italic HUD text with a small ink drop shadow.</summary>
        public static Text Text(Transform parent, string text, int size, TextAnchor align, Color color, bool shadow = true)
        {
            var t = UiKit.Label(parent, text, size, align, color);
            t.fontStyle = Current.Italic ? FontStyle.BoldAndItalic : FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (shadow)
            {
                var s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.03f, 0.03f, 0.06f, 0.6f);
                s.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        /// <summary>A small slanted key badge ("SPACE", "1").</summary>
        public static Image Key(Transform parent, string key, int size = 18)
        {
            var plate = Plate(parent, "Key " + key, Paper);
            float w = Mathf.Max(size * 1.9f, key.Length * size * 0.68f + 22f);
            plate.rectTransform.sizeDelta = new Vector2(w, size + 10);
            plate.Size(w, size + 10);
            var t = Text(plate.transform, key.ToUpperInvariant(), size, TextAnchor.MiddleCenter, InkSolid, false);
            t.rectTransform.Stretch();
            return plate;
        }

        /// <summary>"[KEY] label" for the control hints.</summary>
        public static RectTransform Hint(Transform parent, string key, string label)
        {
            var row = UiKit.HStack(parent, "Hint " + label, 8, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            Key(row.transform, key, 15);
            var t = Text(row.transform, label.ToUpperInvariant(), 16, TextAnchor.MiddleLeft, PaperDim);
            t.Size(height: 26);
            row.Size(height: 28);
            return row.GetComponent<RectTransform>();
        }

        /// <summary>A round portrait in a thin colored ring.</summary>
        public static Image RingOver(RectTransform portrait, Color color)
        {
            var r = UiKit.Picture(portrait, ThinRing, color, "Ring");
            r.rectTransform.Stretch();
            return r;
        }

        // ---------------- buttons ----------------

        /// <summary>A slanted button: primary = hot accent with ink text, secondary = ink with paper text.
        /// Hovering slides it a little and lights it up.</summary>
        public static Button Button(Transform parent, string text, Action onClick, bool primary, IconKind icon = IconKind.None, int size = 30)
        {
            var plate = Plate(parent, "Button: " + text, primary ? Hot : InkSolid);
            plate.raycastTarget = true;
            var btn = plate.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Audio.Play(Sfx.UiClick));
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var row = UiKit.HStack(plate.transform, "Content", 12, 0, TextAnchor.MiddleCenter);
            row.GetComponent<RectTransform>().Stretch(4);
            var ink = primary ? OnHot : Paper;
            if (icon != IconKind.None) UiKit.Icon(row.transform, icon, size, ink);
            var t = Text(row.transform, text.ToUpperInvariant(), size, TextAnchor.MiddleCenter, ink, false);
            plate.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var shine = UiKit.Picture(plate.transform, UiButtonArt.Shine, new Color(1f, 1f, 1f, 0f), "Shine");
            shine.preserveAspect = false;
            shine.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(34f, 200f));
            shine.rectTransform.localRotation = Quaternion.Euler(0, 0, -16f);
            shine.transform.SetAsFirstSibling();
            var fx = plate.gameObject.AddComponent<HudButtonFx>();
            fx.Plate = plate;
            fx.Shine = shine;
            fx.Content = row.GetComponent<RectTransform>();
            fx.Normal = primary ? Hot : InkSolid;
            fx.Hover = primary ? Color.Lerp(Hot, Color.white, 0.3f) : Color.Lerp(InkSolid, new Color(0.4f, 0.44f, 0.6f), 0.25f);
            return btn;
        }

        // ---------------- bars ----------------

        /// <summary>A bar of slanted segments (health, speed).</summary>
        public sealed class SegBar
        {
            public RectTransform Root;
            readonly Image[] _segs;
            public Color Color;
            public Color Empty = PaperFaint;
            float _value = 1f;

            internal SegBar(RectTransform root, Image[] segs, Color color) { Root = root; _segs = segs; Color = color; Set(1f); }

            public float Value => _value;

            public void Set(float v)
            {
                _value = Mathf.Clamp01(v);
                int n = _segs.Length;
                for (int i = 0; i < n; i++)
                {
                    float f = Mathf.Clamp01(_value * n - i);
                    _segs[i].color = f >= 0.999f ? Color : f <= 0.001f ? Empty : Color.Lerp(Empty, Color, 0.25f + 0.6f * f);
                }
            }
        }

        public static SegBar Bar(Transform parent, int segments, float width, float height, Color color, float gap = 4f)
        {
            var root = UiKit.Rect("SegBar", parent);
            root.sizeDelta = new Vector2(width, height);
            root.gameObject.AddComponent<LayoutElement>().preferredWidth = width;
            root.GetComponent<LayoutElement>().preferredHeight = height;
            root.GetComponent<LayoutElement>().minHeight = height;
            float w = (width - gap * (segments - 1)) / segments;
            var segs = new Image[segments];
            for (int i = 0; i < segments; i++)
            {
                var s = Plate(root, "Seg", color);
                var rt = s.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(w + 10f, height);   // overlaps the slants a little, so the gaps are even
                rt.anchoredPosition = new Vector2(i * (w + gap) - 5f, 0f);
                segs[i] = s;
            }
            return new SegBar(root, segs, color);
        }

        // ---------------- skill / item slots ----------------

        /// <summary>A diamond slot: icon in the middle, a cooldown sweep, a key badge on the bottom tip,
        /// optional charge ticks and a name underneath.</summary>
        public sealed class Slot
        {
            public RectTransform Root;
            public Image Fill, Line, Icon, Shade;
            public Text Count, Name;
            public readonly List<Image> Ticks = new();
        }

        public static Slot SkillSlot(Transform parent, Sprite icon, string key, string name, int ticks, Color accent, float size = 92f)
        {
            var s = new Slot();
            var root = UiKit.Rect("Slot " + name, parent);
            float h = size + (name != null ? (ticks > 0 ? 50f : 40f) : 22f);
            root.sizeDelta = new Vector2(size + 40f, h);
            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = size + 40f;
            le.preferredHeight = le.minHeight = h;
            s.Root = root;

            var dia = UiKit.Rect("Diamond", root);
            dia.Place(new Vector2(0.5f, 1f), new Vector2(size, size), new Vector2(0.5f, 1f));
            s.Fill = UiKit.Picture(dia, Diamond, Ink, "Fill");
            s.Fill.rectTransform.Stretch();
            s.Line = UiKit.Picture(dia, DiamondLine, accent, "Line");
            s.Line.rectTransform.Stretch();
            s.Icon = UiKit.Picture(dia, icon, Paper, "Icon");
            s.Icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(size * 0.42f, size * 0.42f));
            s.Shade = UiKit.Picture(dia, Diamond, new Color(0.02f, 0.02f, 0.05f, 0.72f), "Cooldown");
            s.Shade.type = Image.Type.Filled;
            s.Shade.fillMethod = Image.FillMethod.Radial360;
            s.Shade.fillOrigin = (int)Image.Origin360.Top;
            s.Shade.fillClockwise = false;
            s.Shade.fillAmount = 0f;
            s.Shade.rectTransform.Stretch(4);
            s.Count = Text(dia, "", (int)(size * 0.32f), TextAnchor.MiddleCenter, Paper);
            s.Count.rectTransform.Stretch();

            var k = Key(root, key, 15);
            k.rectTransform.anchorMin = k.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            k.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            k.rectTransform.anchoredPosition = new Vector2(0f, -size + 4f);

            if (ticks > 0)
            {
                var row = UiKit.Rect("Ticks", root);
                row.Place(new Vector2(0.5f, 1f), new Vector2(ticks * 18f, 8f), new Vector2(0.5f, 0.5f), new Vector2(0f, -size - 18f));
                for (int i = 0; i < ticks; i++)
                {
                    var t = Plate(row, "Tick", Gold);
                    t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    t.rectTransform.pivot = new Vector2(0f, 0.5f);
                    t.rectTransform.sizeDelta = new Vector2(16f, 8f);
                    t.rectTransform.anchoredPosition = new Vector2(i * 18f, 0f);
                    s.Ticks.Add(t);
                }
            }
            if (name != null)
            {
                s.Name = Text(root, name.ToUpperInvariant(), 16, TextAnchor.MiddleCenter, Paper);
                s.Name.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(size + 60f, 22f), new Vector2(0.5f, 0f), new Vector2(0f, 0f));
            }
            return s;
        }

        // ---------------- full-screen washes ----------------

        /// <summary>A full-screen dim with a few diagonal speed lines (results, pause).</summary>
        public static RectTransform Backdrop(Transform canvas, Color accent)
        {
            var dim = UiKit.Rect("Backdrop", canvas);
            dim.Stretch();
            var img = dim.gameObject.AddComponent<Image>();
            img.color = new Color(0.04f, 0.04f, 0.08f, 0.72f);
            for (int i = 0; i < 5; i++)
            {
                var line = Plate(dim, "SpeedLine", new Color(accent.r, accent.g, accent.b, i == 1 ? 0.32f : 0.08f));
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                line.rectTransform.sizeDelta = new Vector2(2600f, i == 1 ? 10f : 3f + i * 2f);
                line.rectTransform.anchoredPosition = new Vector2(0f, 300f - i * 150f);
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Current.LineAngle);
            }
            return dim;
        }
    }

    /// <summary>Hover for HUD buttons: slide right a touch and light up.</summary>
    public sealed class HudButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Image Plate, Shine;
        public RectTransform Content;
        public Color Normal, Hover;
        bool _over, _down;
        float _t, _shineT = -1f;
        Vector3 _base;
        bool _init;

        public void OnPointerEnter(PointerEventData e) { _over = true; _shineT = 0f; Audio.Play(Sfx.UiHover); }
        public void OnPointerExit(PointerEventData e) { _over = false; _down = false; }
        public void OnPointerDown(PointerEventData e) => _down = true;
        public void OnPointerUp(PointerEventData e) => _down = false;

        void LateUpdate()
        {
            if (!_init) { _base = transform.localScale; _init = true; }
            _t = Mathf.MoveTowards(_t, _over ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            Plate.color = Color.Lerp(Normal, Hover, _t);
            float s = (_down ? 0.96f : 1f) * (1f + 0.04f * _t);
            transform.localScale = _base * s;
            // the label nudges right on hover (the slant's direction), a streak of light sweeps across
            if (Content != null) Content.anchoredPosition = new Vector2(6f * _t, _down ? -2f : 0f);
            if (Shine != null)
            {
                if (_shineT >= 0f)
                {
                    _shineT += Time.unscaledDeltaTime / 0.5f;
                    float w = ((RectTransform)transform).rect.width;
                    float e = 1f - (1f - Mathf.Clamp01(_shineT)) * (1f - Mathf.Clamp01(_shineT));
                    Shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-w * 0.5f - 40f, w * 0.5f + 40f, e), 0f);
                    Shine.color = new Color(1f, 1f, 1f, 0.45f * Mathf.Sin(Mathf.Clamp01(_shineT) * Mathf.PI));
                    if (_shineT >= 1f) _shineT = -1f;
                }
                else Shine.color = new Color(1f, 1f, 1f, 0f);
            }
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// Builds uGUI from code with the Cozy Central lofi theme: soft rounded panels with drop
    /// shadows in deep teal, a clean rounded font, hover-animated buttons, icons, key caps,
    /// pills, bars and cards.
    /// </summary>
    public static class UiKit
    {
        // Lofi palette: deep teal panels, cream text, warm peach / mint / lavender accents.
        public static readonly Color PanelColor = new(0.1f, 0.19f, 0.2f, 0.93f);
        public static readonly Color PanelLight = new(0.17f, 0.29f, 0.29f, 0.97f);
        public static readonly Color ButtonColor = new(0.23f, 0.38f, 0.37f, 1f);
        public static readonly Color AccentColor = new(1f, 0.74f, 0.53f, 1f);
        public static readonly Color MintColor = new(0.56f, 0.88f, 0.78f, 1f);
        public static readonly Color LavenderColor = new(0.74f, 0.64f, 0.96f, 1f);
        public static readonly Color RoseColor = new(0.96f, 0.56f, 0.62f, 1f);
        public static readonly Color GoldColor = new(1f, 0.83f, 0.42f, 1f);
        public static readonly Color TextColor = new(1f, 0.95f, 0.9f, 1f);
        public static readonly Color MutedText = new(1f, 0.95f, 0.9f, 0.62f);
        public static readonly Color DarkText = new(0.12f, 0.19f, 0.19f, 1f);

        static Font _font;
        public static Font Font
        {
            get
            {
                // A clean rounded system font when there is one; Unity's built-in font otherwise.
                if (_font == null)
                {
                    var installed = new System.Collections.Generic.HashSet<string>(Font.GetOSInstalledFontNames());
                    foreach (var name in new[] { "Nunito", "Quicksand", "Varela Round", "Segoe UI Semibold", "Segoe UI", "Helvetica Neue" })
                        if (installed.Contains(name)) { _font = Font.CreateDynamicFontFromOSFont(name, 32); break; }
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _font;
            }
        }

        public static void EnsureEventSystem(Transform persistentParent)
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.transform.SetParent(persistentParent, false);
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public static Canvas CreateCanvas(string name, int sortOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        // ---------------- Layout helpers ----------------

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Anchor(this RectTransform rt, Vector2 min, Vector2 max, Vector2? pivot = null)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            if (pivot.HasValue) rt.pivot = pivot.Value;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 size, Vector2? pivot = null, Vector2? offset = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = offset ?? Vector2.zero;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
            return rt;
        }

        public static T Size<T>(this T c, float width = -1, float height = -1, float flexWidth = -1) where T : Component
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (flexWidth >= 0) le.flexibleWidth = flexWidth;
            return c;
        }

        public static VerticalLayoutGroup VStack(Transform parent, string name, float spacing = 10, int padding = 16, TextAnchor align = TextAnchor.UpperLeft)
        {
            var rt = Rect(name, parent);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HStack(Transform parent, string name, float spacing = 8, int padding = 0, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Rect(name, parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childAlignment = align;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return h;
        }

        public static void Spacer(Transform parent, float flex = 1f)
        {
            var rt = Rect("Spacer", parent);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.flexibleHeight = flex;
            le.flexibleWidth = flex;
        }

        // ---------------- Widgets ----------------

        /// <summary>Rounded panel with a soft drop shadow.</summary>
        public static Image Panel(Transform parent, string name, Color color, bool raycast = true, int radius = 18, bool shadow = true)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteKit.Rounded(radius);
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = raycast;
            if (shadow && color.a > 0.3f)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.05f, 0.02f, 0.08f, 0.35f);
                s.effectDistance = new Vector2(0, -6);
            }
            return img;
        }

        public static Image Picture(Transform parent, Sprite sprite, Color color, string name = "Image")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        public static Image Icon(Transform parent, IconKind kind, float size, Color? color = null)
        {
            var img = Picture(parent, SpriteKit.Icon(kind), color ?? TextColor, "Icon " + kind);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.Size(size, size);
            return img;
        }

        public static Text Label(Transform parent, string text, int size = 26, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
            => MakeText(parent, text, size, align, color);

        static Text MakeText(Transform parent, string text, int size, TextAnchor align, Color? color)
        {
            var rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color ?? TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            return t;
        }

        public static Text Title(Transform parent, string text, int size = 40, TextAnchor align = TextAnchor.MiddleLeft, Color? color = null)
        {
            var t = Label(parent, text, size, align, color ?? AccentColor);
            t.fontStyle = FontStyle.Bold;
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.03f, 0.08f, 0.08f, 0.55f);
            s.effectDistance = new Vector2(0, -2f);
            return t;
        }

        /// <summary>Rounded, hover-animated button with optional icon.</summary>
        public static Button Button(Transform parent, string text, Action onClick, int fontSize = 24, Color? color = null, IconKind icon = IconKind.None)
        {
            var bg = Panel(parent, "Button: " + text, color ?? ButtonColor, radius: 16);
            var btn = bg.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.1f, 1.1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1.25f;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            bg.gameObject.AddComponent<UiHover>();
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            var row = HStack(bg.transform, "Content", 10, 0, TextAnchor.MiddleCenter);
            row.GetComponent<RectTransform>().Stretch(6);
            // Light buttons get dark text and icons so they stay readable.
            var c = color ?? ButtonColor;
            var ink = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b > 0.62f ? DarkText : TextColor;
            if (icon != IconKind.None) Icon(row.transform, icon, Mathf.Max(22, fontSize + 4), ink);
            var label = Label(row.transform, text, fontSize, TextAnchor.MiddleCenter, ink);
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (string.IsNullOrEmpty(text)) label.gameObject.SetActive(false);
            return btn;
        }

        public static void SetButtonText(Button button, string text)
        {
            var t = button.GetComponentInChildren<Text>(true);
            if (t != null) t.text = text;
        }

        /// <summary>Small rounded "key cap" like [E] or [SPACE].</summary>
        public static Image KeyCap(Transform parent, string key, int fontSize = 22)
        {
            var cap = Panel(parent, "Key " + key, new Color(1f, 0.95f, 0.9f, 1f), false, 10);
            var t = Label(cap.transform, key, fontSize, TextAnchor.MiddleCenter, DarkText);
            t.fontStyle = FontStyle.Bold;
            t.rectTransform.Stretch(2);
            float w = Mathf.Max(fontSize + 18, key.Length * fontSize * 0.62f + 20);
            cap.Size(w, fontSize + 16);
            return cap;
        }

        /// <summary>Rounded pill with optional icon and text. Returns the pill; text via GetComponentInChildren&lt;Text&gt;.</summary>
        public static Image Pill(Transform parent, string text, Color color, IconKind icon = IconKind.None, int fontSize = 24, Color? textColor = null)
        {
            var pill = Panel(parent, "Pill", color, false, 22);
            // The layout lives on the pill itself so its preferred size is its content (works inside other layouts too).
            var row = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            row.padding = new RectOffset(16, 20, 8, 8);
            if (icon != IconKind.None) Icon(pill.transform, icon, fontSize + 6, textColor ?? TextColor);
            var t = Label(pill.transform, text, fontSize, TextAnchor.MiddleCenter, textColor ?? TextColor);
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fit = pill.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return pill;
        }

        /// <summary>Rounded progress bar; set fill.anchorMax.x (0..1) to update.</summary>
        public static RectTransform Bar(Transform parent, Color fillColor, out RectTransform fill, float height = 16f)
        {
            var back = Panel(parent, "Bar", new Color(0f, 0f, 0f, 0.35f), false, 8, false);
            back.Size(height: height);
            var f = Panel(back.transform, "Fill", fillColor, false, 8, false);
            fill = f.rectTransform;
            fill.Anchor(Vector2.zero, new Vector2(1f, 1f));
            return back.rectTransform;
        }

        /// <summary>A clickable card (rounded, hover-animated, with an outline that lights up on hover).</summary>
        public static VerticalLayoutGroup Card(Transform parent, Color color, Action onClick, out Image background)
        {
            background = Panel(parent, "Card", color, true, 22);
            if (onClick != null)
            {
                var btn = background.gameObject.AddComponent<Button>();
                var colors = btn.colors;
                colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
                colors.colorMultiplier = 1.2f;
                btn.colors = colors;
                btn.onClick.AddListener(() => onClick());
                background.gameObject.AddComponent<UiHover>().HoverScale = 1.035f;
            }
            var stack = VStack(background.transform, "Content", 10, 20, TextAnchor.UpperCenter);
            stack.GetComponent<RectTransform>().Stretch();
            return stack;
        }

        public static InputField TextInput(Transform parent, string value, int maxChars, Action<string> onChanged, string placeholder = "Type here...")
        {
            var bg = Panel(parent, "Input", new Color(1f, 0.96f, 0.92f, 1f), true, 14, false);
            var field = bg.gameObject.AddComponent<InputField>();

            // Typed text keeps a regular font so the caret and selection line up with the characters.
            var text = MakeText(bg.transform, "", 26, TextAnchor.MiddleLeft, DarkText);
            text.supportRichText = false;
            text.rectTransform.Stretch(14);

            var ph = MakeText(bg.transform, placeholder, 26, TextAnchor.MiddleLeft, new Color(DarkText.r, DarkText.g, DarkText.b, 0.4f));
            ph.rectTransform.Stretch(14);

            field.textComponent = text;
            field.placeholder = ph;
            field.characterLimit = maxChars;
            field.caretColor = DarkText;
            field.selectionColor = new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.5f);
            field.text = value;
            if (onChanged != null) field.onValueChanged.AddListener(s => onChanged(s));
            return field;
        }

        /// <summary>A centered modal window that pops in, with an optional title icon. Returns the content stack.</summary>
        public static VerticalLayoutGroup Window(Transform canvas, string title, Vector2 size, out GameObject root, IconKind icon = IconKind.None)
        {
            var dim = Rect("Window", canvas);
            dim.Stretch();
            var dimImg = dim.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0.06f, 0.03f, 0.09f, 0.55f);
            root = dim.gameObject;

            var panel = Panel(dim, "Panel", PanelColor, true, 26);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), size);
            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<UiPopIn>();

            // Accent strip along the top edge.
            var strip = Panel(panel.transform, "Strip", AccentColor, false, 6, false);
            strip.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(120, 8), new Vector2(0.5f, 1f), new Vector2(0, -14));

            var stack = VStack(panel.transform, "Content", 12, 28, TextAnchor.UpperCenter);
            stack.padding.top = 36;
            stack.GetComponent<RectTransform>().Stretch();

            var head = HStack(stack.transform, "Title", 12, 0, TextAnchor.MiddleCenter);
            head.childForceExpandWidth = false;
            if (icon != IconKind.None) Icon(head.transform, icon, 44, AccentColor);
            Title(head.transform, title, 40, TextAnchor.MiddleCenter);
            head.Size(height: 56);
            return stack;
        }
    }
}

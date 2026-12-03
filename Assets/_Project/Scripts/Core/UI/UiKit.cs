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
        public static readonly Color AccentColor = new(1f, 0.64f, 0.3f, 1f);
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

        /// <summary>The UI kit's rounded panel (deep teal with a gold inner line), or a plain one without the kit.</summary>
        public static Image KitPanel(Transform parent, string name, bool raycast = true)
        {
            var img = Panel(parent, name, PanelColor, raycast, 26);
            if (KitArt.Available)
            {
                img.sprite = KitArt.Panel;
                img.color = Color.white;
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

        /// <summary>
        /// A chunky pill button (gradient face, gloss, a darker lip underneath, bold outlined text,
        /// optional icon) that lifts on hover, sinks when pressed and bounces back (UiButtonFx).
        /// Light / accent colors make a main (orange) button that glints now and then; the default is teal.
        /// </summary>
        public static Button Button(Transform parent, string text, Action onClick, int fontSize = 24, Color? color = null, IconKind icon = IconKind.None)
        {
            var root = Rect("Button: " + text, parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);   // the click area (the visible parts are children)
            var btn = root.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.targetGraphic = hit;
            btn.onClick.AddListener(() => Audio.Play(Sfx.UiClick));
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            const float depth = 5f;
            // a soft glow behind it (shows on hover)
            var glow = Rect("Glow", root);
            glow.anchorMin = Vector2.zero; glow.anchorMax = Vector2.one;
            glow.offsetMin = new Vector2(-16f, -14f); glow.offsetMax = new Vector2(16f, 12f);
            var glowImg = glow.gameObject.AddComponent<Image>();
            glowImg.sprite = UiButtonArt.Glow; glowImg.type = Image.Type.Sliced; glowImg.raycastTarget = false;
            glowImg.color = new Color(1f, 1f, 1f, 0f);

            var lip = Rect("Lip", root);
            lip.anchorMin = Vector2.zero; lip.anchorMax = Vector2.one;
            lip.offsetMin = Vector2.zero; lip.offsetMax = new Vector2(0f, -depth);
            var lipImg = lip.gameObject.AddComponent<Image>();
            lipImg.sprite = UiButtonArt.Lip; lipImg.type = Image.Type.Sliced; lipImg.raycastTarget = false;
            var shadow = lip.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.02f, 0.02f, 0.05f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -4f);

            var face = Rect("Face", root);
            face.anchorMin = Vector2.zero; face.anchorMax = Vector2.one;
            face.offsetMin = new Vector2(0f, depth); face.offsetMax = Vector2.zero;
            var faceImg = face.gameObject.AddComponent<Image>();
            faceImg.sprite = UiButtonArt.Face; faceImg.type = Image.Type.Sliced; faceImg.raycastTarget = false;
            face.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            var gloss = Rect("Gloss", face);
            gloss.anchorMin = new Vector2(0f, 1f); gloss.anchorMax = Vector2.one;
            gloss.pivot = new Vector2(0.5f, 1f);
            gloss.offsetMin = new Vector2(14f, -10f); gloss.offsetMax = new Vector2(-14f, -6f);
            var glossImg = gloss.gameObject.AddComponent<Image>();
            glossImg.sprite = UiButtonArt.Gloss; glossImg.type = Image.Type.Sliced; glossImg.raycastTarget = false;
            glossImg.color = new Color(1f, 1f, 1f, 0.45f);

            var shine = Rect("Shine", face);
            shine.anchorMin = shine.anchorMax = new Vector2(0.5f, 0.5f);
            shine.sizeDelta = new Vector2(30f, 160f);
            shine.localRotation = Quaternion.Euler(0, 0, -22f);
            var shineImg = shine.gameObject.AddComponent<Image>();
            shineImg.sprite = UiButtonArt.Shine; shineImg.raycastTarget = false;
            shineImg.color = new Color(1f, 1f, 1f, 0f);

            // content: an icon chip on the left (if any) and the label centered in the rest
            var row = HStack(face, "Content", 10, 0, TextAnchor.MiddleCenter);
            bool hasText = !string.IsNullOrEmpty(text);
            row.padding = new RectOffset(icon != IconKind.None && hasText ? 7 : 14, 14, 0, 0);
            row.childForceExpandWidth = false;
            row.GetComponent<RectTransform>().Stretch();
            RectTransform chipRt = null;
            if (icon != IconKind.None)
            {
                float csz = fontSize + 14;
                var chip = Picture(row.transform, UiButtonArt.Chip, Color.white, "Chip");
                chip.Size(csz, csz);
                chipRt = chip.rectTransform;
                var ic = Picture(chip.transform, SpriteKit.Icon(icon), DarkText, "Icon " + icon);
                ic.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(csz * 0.6f, csz * 0.6f));
            }
            if (hasText)
            {
                // the label sits in a box and is raised a touch: the font's capitals sit low in its line
                var box = Rect("LabelBox", row.transform);
                var le = box.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = 1f;
                le.preferredHeight = fontSize + 8;
                var label = Label(box, text, fontSize, TextAnchor.MiddleCenter);
                label.fontStyle = FontStyle.Bold;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.rectTransform.Stretch();
                label.rectTransform.offsetMin = new Vector2(0f, Mathf.Round(fontSize * 0.1f));
                label.rectTransform.offsetMax = new Vector2(0f, Mathf.Round(fontSize * 0.1f));
                label.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);
                le.preferredWidth = label.preferredWidth + 4f;
            }

            var rim = Rect("Rim", face);
            rim.Stretch();
            var rimImg = rim.gameObject.AddComponent<Image>();
            rimImg.sprite = UiButtonArt.Rim; rimImg.type = Image.Type.Sliced; rimImg.raycastTarget = false;

            // sparkles that pop out around it on hover (not clipped by the face)
            var sparkles = Rect("Sparkles", root);
            sparkles.Stretch();

            var fx = root.gameObject.AddComponent<UiButtonFx>();
            fx.Face = face; fx.Lip = lip; fx.Shine = shine; fx.Icon = chipRt;
            fx.FaceImage = faceImg; fx.LipImage = lipImg; fx.ShineImage = shineImg; fx.GlowImage = glowImg; fx.Sparkles = sparkles;
            fx.Depth = depth;
            SetButtonStyle(btn, color ?? ButtonColor);
            return btn;
        }

        /// <summary>
        /// Colors a button made by <see cref="Button"/> (also to restyle it later, e.g. a toggle):
        /// light and accent colors make an orange main button (it glints now and then), dark ones a
        /// teal button with a thin gold rim, anything else that color.
        /// </summary>
        public static void SetButtonStyle(Button btn, Color c)
        {
            var fx = btn.GetComponent<UiButtonFx>();
            float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            // light colors (the old cream buttons) become the accent; the rest keep their color
            if (lum > 0.62f && !(c.r > 0.9f && c.g > 0.9f && c.b > 0.9f)) c = AccentColor;
            var pal = UiButtonArt.For(c);
            if (fx != null)
            {
                fx.FaceColor = pal.Face;
                fx.LipColor = pal.Lip;
                fx.IdleShine = c == AccentColor;
                fx.GlowColor = pal.Glow;
                fx.SparkleColor = pal.Sparkle;
                if (fx.FaceImage != null) fx.FaceImage.color = pal.Face;
                if (fx.LipImage != null) fx.LipImage.color = pal.Lip;
            }
            var rim = btn.transform.Find("Face/Rim");
            if (rim != null) rim.GetComponent<Image>().color = pal.Rim;
            var content = btn.transform.Find("Face/Content");
            foreach (var label in btn.GetComponentsInChildren<Text>(true))
            {
                label.color = pal.Ink;
                var o = label.GetComponent<Outline>();
                if (o != null) o.effectColor = pal.InkOutline;
            }
            if (content != null)
                foreach (var im in content.GetComponentsInChildren<Image>(true))
                {
                    if (im.name == "Chip") im.color = pal.Chip;
                    else if (im.name.StartsWith("Icon ")) im.color = pal.ChipIcon;
                }
        }

        /// <summary>A slider (0..1 by default): a rounded track, an accent fill and a round handle.</summary>
        public static UnityEngine.UI.Slider MakeSlider(Transform parent, float value, Action<float> onChanged, float width = 300f, float min = 0f, float max = 1f)
        {
            var root = Rect("Slider", parent);
            root.sizeDelta = new Vector2(width, 32f);
            root.Size(width, 32f);
            var track = Picture(root, SpriteKit.Rounded(8), new Color(0f, 0f, 0f, 0.35f), "Track");
            track.type = Image.Type.Sliced; track.preserveAspect = false; track.raycastTarget = true;
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f); track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0f, 10f);
            var area = Rect("Fill Area", root);
            area.anchorMin = new Vector2(0f, 0.5f); area.anchorMax = new Vector2(1f, 0.5f);
            area.sizeDelta = new Vector2(0f, 10f);
            var fill = Picture(area, SpriteKit.Rounded(8), AccentColor, "Fill");
            fill.type = Image.Type.Sliced; fill.preserveAspect = false;
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Rect("Handle Area", root);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(14f, 0f); handleArea.offsetMax = new Vector2(-14f, 0f);
            var handle = Picture(handleArea, SpriteKit.Circle, new Color(1f, 0.97f, 0.92f), "Handle");
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(28f, 0f);
            handle.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.4f);
            var sl = root.gameObject.AddComponent<UnityEngine.UI.Slider>();
            sl.fillRect = fill.rectTransform;
            sl.handleRect = handle.rectTransform;
            sl.targetGraphic = handle;
            sl.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            sl.minValue = min; sl.maxValue = max;
            sl.SetValueWithoutNotify(value);
            if (onChanged != null) sl.onValueChanged.AddListener(v => onChanged(v));
            return sl;
        }

        /// <summary>An on / off switch (a pill with a sliding knob, accent when on).</summary>
        public static Button Switch(Transform parent, bool on, Action<bool> changed)
        {
            var track = Picture(parent, SpriteKit.Rounded(16), Color.white, "Switch");
            track.type = Image.Type.Sliced; track.preserveAspect = false; track.raycastTarget = true;
            track.Size(66f, 34f);
            var knob = Picture(track.transform, SpriteKit.Circle, new Color(1f, 0.98f, 0.94f), "Knob");
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(26f, 26f);
            knob.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.35f);
            bool state = on;
            void Show()
            {
                track.color = state ? AccentColor : new Color(0.04f, 0.09f, 0.1f, 0.8f);
                knob.rectTransform.anchoredPosition = new Vector2(state ? 49f : 17f, 0f);
            }
            Show();
            var b = track.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { state = !state; Show(); Audio.Play(Sfx.UiClick, 0.8f, state ? 1.15f : 0.9f); changed?.Invoke(state); });
            track.gameObject.AddComponent<UiHover>().HoverScale = 1.06f;
            return b;
        }

        public static void SetButtonText(Button button, string text)
        {
            var t = button.GetComponentInChildren<Text>(true);
            if (t != null) t.text = text;
        }

        /// <summary>Small rounded "key cap" like [E] or [SPACE].</summary>
        public static Image KeyCap(Transform parent, string key, int fontSize = 22)
        {
            var cap = Panel(parent, "Key " + key, new Color(1f, 0.95f, 0.9f, 1f), false, 10, !KitArt.Available);
            if (KitArt.Available) { cap.sprite = KitArt.KeyCap; cap.color = Color.white; }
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

        /// <summary>Progress bar; set fill.anchorMax.x (0..1) to update. With the UI kit it's the kit's
        /// framed bar: skin "ninja" / "samurai" picks that team's frame, and "samurai" its painted red
        /// fill too; otherwise the fill is the kit's fill shading in <paramref name="fillColor"/>
        /// (the painted ninja fill is too close to its track to read at a glance).</summary>
        public static RectTransform Bar(Transform parent, Color fillColor, out RectTransform fill, float height = 16f, string skin = null)
        {
            if (KitArt.Available)
            {
                string frameSkin = skin ?? "ninja";
                var frame = Picture(parent, KitArt.BarFrame(frameSkin), Color.white, "Bar");
                frame.preserveAspect = false;
                frame.type = Image.Type.Sliced;
                frame.Size(height: height);
                // the track inside the frame (the frame's borders keep their size, so the inset is fixed)
                var inset = KitArt.BarInset(frameSkin);
                var track = Rect("Track", frame.transform);
                track.anchorMin = Vector2.zero; track.anchorMax = Vector2.one;
                track.offsetMin = new Vector2(inset.x, inset.y);
                track.offsetMax = new Vector2(-inset.z, -inset.w);
                bool painted = skin == "samurai";
                var fi = Picture(track, KitArt.BarFill(painted ? skin : "white"), painted ? Color.white : fillColor, "Fill");
                fi.preserveAspect = false;
                fi.type = Image.Type.Sliced;
                fill = fi.rectTransform;
                fill.Anchor(Vector2.zero, new Vector2(1f, 1f));
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                return frame.rectTransform;
            }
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

            var panel = KitPanel(dim, "Panel");
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), size);
            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<UiPopIn>();

            // Accent strip along the top edge (the kit's panel has its own gold line instead).
            if (!KitArt.Available)
            {
                var strip = Panel(panel.transform, "Strip", AccentColor, false, 6, false);
                strip.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(120, 8), new Vector2(0.5f, 1f), new Vector2(0, -14));
            }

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

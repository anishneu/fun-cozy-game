using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// Screen-space labels that follow world objects: name-tag pills, rounded speech bubbles
    /// with a tail, floating icons ("Zzz", hearts). One per scene, created on first use.
    /// </summary>
    public sealed class WorldUI : MonoBehaviour
    {
        static WorldUI _instance;

        RectTransform _root;
        readonly List<WorldLabel> _labels = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        public static WorldUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    var canvas = UiKit.CreateCanvas("[WorldUI]", 10);
                    Destroy(canvas.GetComponent<GraphicRaycaster>());
                    _instance = canvas.gameObject.AddComponent<WorldUI>();
                    _instance._root = (RectTransform)canvas.transform;
                }
                return _instance;
            }
        }

        /// <summary>Name tag pill (or plain text when <paramref name="pill"/> is false).</summary>
        /// <param name="slanted">The mini-games' HUD style: a slanted ink tag with bold italic text.</param>
        public WorldLabel Add(Transform target, Vector3 offset, string text, int size = 22, bool bubble = false, Color? color = null, bool pill = true, bool slanted = false)
        {
            if (bubble) return MakeBubble(target, offset, text);

            var rt = UiKit.Rect("Tag", _root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            Text label;
            if (pill)
            {
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = slanted ? HudKit.Slant() : SpriteKit.Rounded(16);
                bg.type = Image.Type.Sliced;
                bg.color = slanted ? new Color(0.07f, 0.08f, 0.12f, 0.78f) : new Color(0.12f, 0.09f, 0.15f, 0.62f);
                bg.raycastTarget = false;
                var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = slanted ? new RectOffset(22, 22, 2, 3) : new RectOffset(12, 12, 3, 4);
                h.childControlWidth = h.childControlHeight = true;
                var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                label = UiKit.Label(rt, slanted ? text.ToUpperInvariant() : text, size, TextAnchor.MiddleCenter, color ?? UiKit.TextColor);
                label.fontStyle = slanted ? FontStyle.BoldAndItalic : FontStyle.Bold;
            }
            else
            {
                rt.sizeDelta = new Vector2(320, 60);
                label = UiKit.Label(rt, text, size, TextAnchor.MiddleCenter, color ?? UiKit.TextColor);
                label.fontStyle = slanted ? FontStyle.BoldAndItalic : FontStyle.Bold;
                label.rectTransform.Stretch();
                var o = label.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0.1f, 0.06f, 0.12f, 0.8f);
                o.effectDistance = new Vector2(2, -2);
            }
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            var wl = new WorldLabel(this, rt, label, target, offset);
            _labels.Add(wl);
            UpdateLabel(wl, Camera.main);
            return wl;
        }

        WorldLabel MakeBubble(Transform target, Vector3 offset, string text)
        {
            // A speech bubble: soft cream card with a thin ink outline and a little drop shadow, a
            // tail pointing down at the speaker, text that wraps at a comfortable width and types
            // itself out, popping in when it appears.
            const float maxWidth = 400f;
            var rt = UiKit.Rect("Bubble", _root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);

            var paper = new Color(1f, 0.98f, 0.94f, 0.98f);
            var ink = new Color(0.32f, 0.22f, 0.2f, 0.9f);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = SpriteKit.Rounded(18);
            bg.type = Image.Type.Sliced;
            bg.color = paper;
            bg.raycastTarget = false;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.04f, 0.06f, 0.28f);
            shadow.effectDistance = new Vector2(0, -5);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 10, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var outline = UiKit.Picture(rt, SpriteKit.RoundedOutline(18, 2), ink, "Outline");
            outline.type = Image.Type.Sliced;
            outline.preserveAspect = false;
            outline.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            outline.rectTransform.Stretch();

            var label = UiKit.Label(rt, text, 21, TextAnchor.MiddleCenter, UiKit.DarkText);
            label.lineSpacing = 1.05f;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            float natural = label.preferredWidth;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.alignment = natural > maxWidth ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            var le = label.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Mathf.Min(natural + 2f, maxWidth);

            // the tail: a little triangle under the bubble, outlined like it
            var tail = UiKit.Rect("Tail", rt);
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            tail.anchorMin = tail.anchorMax = new Vector2(0.5f, 0f);
            tail.pivot = new Vector2(0.5f, 1f);
            tail.sizeDelta = new Vector2(26, 16);
            tail.anchoredPosition = new Vector2(0, 3);
            var tailInk = UiKit.Picture(tail, BubbleTail, ink, "Ink");
            tailInk.preserveAspect = false;
            tailInk.rectTransform.Stretch(-2);
            tailInk.rectTransform.offsetMax = new Vector2(2, 0);
            var tailFill = UiKit.Picture(tail, BubbleTail, paper, "Fill");
            tailFill.preserveAspect = false;
            tailFill.rectTransform.Stretch();

            rt.gameObject.AddComponent<CanvasGroup>();
            rt.gameObject.AddComponent<UiPopIn>().Duration = 0.18f;
            var typer = label.gameObject.AddComponent<UiTypewriter>();
            typer.Full = text;

            var wl = new WorldLabel(this, rt, label, target, offset) { IsBubble = true };
            _labels.Add(wl);
            UpdateLabel(wl, Camera.main);
            return wl;
        }

        static Sprite _tail;
        /// <summary>A downward-pointing triangle with a soft tip (the bubble's tail).</summary>
        public static Sprite BubbleTail
        {
            get
            {
                if (_tail != null) return _tail;
                var p = new Painter(52, 32);
                p.Polygon(Color.white, new Vector2(0, 32), new Vector2(52, 32), new Vector2(24, 2));
                return _tail = p.ToSprite(new Vector2(0.5f, 1f), 100f);
            }
        }

        /// <summary>Floating icon (e.g. hearts, Zzz) that drifts upward and fades.</summary>
        public WorldLabel Float(Transform target, Vector3 offset, IconKind icon, Color color, float seconds = 1.4f, float size = 34f)
        {
            var rt = UiKit.Rect("Float", _root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteKit.Icon(icon);
            img.color = color;
            img.raycastTarget = false;
            var wl = new WorldLabel(this, rt, null, target, offset) { ExpireAt = Time.time + seconds, Rise = 0.6f / seconds, Fade = img };
            wl.Born = Time.time;
            _labels.Add(wl);
            UpdateLabel(wl, Camera.main);
            return wl;
        }

        /// <summary>Text that pops up over a point, rises and fades (damage numbers, "Blocked!").</summary>
        public WorldLabel Pop(Transform target, Vector3 offset, string text, Color color, int size = 30, float seconds = 0.9f)
        {
            var wl = Add(target, offset, text, size, color: color, pill: false, slanted: true);
            wl.ExpireAt = Time.time + seconds;
            wl.Born = Time.time;
            wl.Rise = 0.9f / seconds;
            wl.Fade = wl.Text;
            wl.Rect.gameObject.AddComponent<CanvasGroup>();
            wl.Rect.gameObject.AddComponent<UiPopIn>().Duration = 0.12f;
            return wl;
        }

        /// <summary>A small health bar over a character; set fill.anchorMax.x (0..1) to update.</summary>
        public WorldLabel AddBar(Transform target, Vector3 offset, Color color, out RectTransform fill, float width = 74f, float height = 9f)
        {
            var rt = UiKit.Rect("Bar", _root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, height);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = HudKit.Slant();
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 3f;
            bg.color = new Color(0.07f, 0.08f, 0.12f, 0.85f);
            bg.raycastTarget = false;
            var f = UiKit.Rect("Fill", rt);
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one;
            f.offsetMin = new Vector2(3, 2); f.offsetMax = new Vector2(-3, -2);
            var fi = f.gameObject.AddComponent<Image>();
            fi.sprite = HudKit.Slant();
            fi.type = Image.Type.Sliced;
            fi.pixelsPerUnitMultiplier = 3f;
            fi.color = color;
            fi.raycastTarget = false;
            fill = f;
            var wl = new WorldLabel(this, rt, null, target, offset);
            _labels.Add(wl);
            UpdateLabel(wl, Camera.main);
            return wl;
        }

        /// <summary>Speech bubble that disappears after a few seconds (one per speaker).</summary>
        public WorldLabel Say(Transform target, Vector3 offset, string text, float seconds = 3.5f)
        {
            Audio.Play(Sfx.Chat, 1f, Random.Range(0.85f, 1.2f));
            for (int i = _labels.Count - 1; i >= 0; i--)
                if (_labels[i].IsBubble && _labels[i].Target == target) _labels[i].Remove();

            var wl = MakeBubble(target, offset, text);
            wl.ExpireAt = Time.time + seconds;
            return wl;
        }

        internal void Remove(WorldLabel label)
        {
            _labels.Remove(label);
            if (label.Rect != null) Destroy(label.Rect.gameObject);
        }

        void LateUpdate() => UpdateLabels();

        /// <summary>Place every label over its target for the current camera (also called before dev screenshots).</summary>
        public void UpdateLabels()
        {
            var cam = Camera.main;
            for (int i = _labels.Count - 1; i >= 0; i--)
            {
                var l = _labels[i];
                if (l.Target == null || l.Rect == null || (l.ExpireAt > 0 && Time.time > l.ExpireAt))
                {
                    l.Remove();
                    continue;
                }
                UpdateLabel(l, cam);
            }
        }

        void UpdateLabel(WorldLabel l, Camera cam)
        {
            if (cam == null || l.Target == null) return;
            var offset = l.Offset;
            if (l.Rise > 0f) offset += Vector3.up * ((Time.time - l.Born) * l.Rise);
            var screen = cam.WorldToScreenPoint(l.Target.position + offset);
            bool visible = screen.z > 0 && !l.Hidden;
            if (l.Rect.gameObject.activeSelf != visible) l.Rect.gameObject.SetActive(visible);
            if (!visible) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var local);
            if (l.IsBubble)
            {
                // keep speech bubbles on screen (a friend at the edge of the room still reads)
                var area = _root.rect;
                float half = l.Rect.rect.width * 0.5f + 12f;
                local.x = Mathf.Clamp(local.x, area.xMin + half, area.xMax - half);
                local.y = Mathf.Min(local.y, area.yMax - l.Rect.rect.height - 12f);
            }
            l.Rect.anchoredPosition = local;
            if (l.Fade != null && l.ExpireAt > 0)
            {
                float life = Mathf.InverseLerp(l.Born, l.ExpireAt, Time.time);
                var c = l.Fade.color;
                c.a = 1f - life * life;
                l.Fade.color = c;
            }
        }
    }

    /// <summary>Types a line out a few characters at a time (speech bubbles).</summary>
    public sealed class UiTypewriter : MonoBehaviour
    {
        public string Full = "";
        public float CharsPerSecond = 48f;
        Text _text;
        float _t;

        void Start()
        {
            _text = GetComponent<Text>();
            // keep the bubble's final size from the start: reserve the full text, invisible
            _text.supportRichText = true;
            Show(0);
        }

        void Update()
        {
            if (_text == null) return;
            _t += Time.unscaledDeltaTime * CharsPerSecond;
            int n = Mathf.Min(Full.Length, Mathf.FloorToInt(_t));
            Show(n);
            if (n >= Full.Length) enabled = false;
        }

        void Show(int n)
        {
            if (n >= Full.Length) { _text.text = Full; return; }
            _text.text = Full.Substring(0, n) + "<color=#00000000>" + Full.Substring(n) + "</color>";
        }
    }

    public sealed class WorldLabel
    {
        readonly WorldUI _owner;
        public readonly RectTransform Rect;
        public readonly Text Text;
        public readonly Transform Target;
        public Vector3 Offset;
        public float ExpireAt = -1f;
        public bool Hidden;
        public bool IsBubble;
        internal float Rise, Born;
        internal Graphic Fade;

        internal WorldLabel(WorldUI owner, RectTransform rect, Text text, Transform target, Vector3 offset)
        {
            _owner = owner;
            Rect = rect;
            Text = text;
            Target = target;
            Offset = offset;
        }

        public void SetText(string text) { if (Text != null) Text.text = text; }
        public void Remove() { if (_owner != null) _owner.Remove(this); }
    }
}

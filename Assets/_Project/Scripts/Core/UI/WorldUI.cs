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
        public WorldLabel Add(Transform target, Vector3 offset, string text, int size = 22, bool bubble = false, Color? color = null, bool pill = true)
        {
            if (bubble) return MakeBubble(target, offset, text);

            var rt = UiKit.Rect("Tag", _root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            Text label;
            if (pill)
            {
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = SpriteKit.Rounded(16);
                bg.type = Image.Type.Sliced;
                bg.color = new Color(0.12f, 0.09f, 0.15f, 0.62f);
                bg.raycastTarget = false;
                var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(12, 12, 3, 4);
                h.childControlWidth = h.childControlHeight = true;
                var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                label = UiKit.Label(rt, text, size, TextAnchor.MiddleCenter, color ?? UiKit.TextColor);
                label.fontStyle = FontStyle.Bold;
            }
            else
            {
                rt.sizeDelta = new Vector2(320, 60);
                label = UiKit.Label(rt, text, size, TextAnchor.MiddleCenter, color ?? UiKit.TextColor);
                label.fontStyle = FontStyle.Bold;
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
            var rt = UiKit.Rect("Bubble", _root);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = SpriteKit.Rounded(20);
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 0.97f, 0.93f, 0.97f);
            bg.raycastTarget = false;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.1f, 0.05f, 0.12f, 0.3f);
            shadow.effectDistance = new Vector2(0, -4);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(18, 18, 10, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var label = UiKit.Label(rt, text, 22, TextAnchor.MiddleCenter, UiKit.DarkText);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Little tail under the bubble.
            var tail = UiKit.Rect("Tail", rt);
            tail.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            tail.anchorMin = tail.anchorMax = new Vector2(0.5f, 0f);
            tail.sizeDelta = new Vector2(18, 18);
            tail.anchoredPosition = new Vector2(0, 2);
            tail.localRotation = Quaternion.Euler(0, 0, 45);
            var tailImg = tail.gameObject.AddComponent<Image>();
            tailImg.sprite = SpriteKit.Square;
            tailImg.color = bg.color;
            tailImg.raycastTarget = false;

            rt.gameObject.AddComponent<CanvasGroup>();
            rt.gameObject.AddComponent<UiPopIn>().Duration = 0.18f;

            var wl = new WorldLabel(this, rt, label, target, offset) { IsBubble = true };
            _labels.Add(wl);
            UpdateLabel(wl, Camera.main);
            return wl;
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

        /// <summary>Speech bubble that disappears after a few seconds (one per speaker).</summary>
        public WorldLabel Say(Transform target, Vector3 offset, string text, float seconds = 3.5f)
        {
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
        internal Image Fade;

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

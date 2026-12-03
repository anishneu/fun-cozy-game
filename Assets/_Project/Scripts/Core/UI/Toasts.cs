using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// Short messages about what's going on. In the mini-games they're HUD plates at the top
    /// ("Cage broken!"). In the room they're a little live feed at the bottom-center ("Mika is at
    /// the door!", "It's starting to rain..."): see-through black cards with white text and a
    /// white icon disc, the newest at the bottom, rising in and pushing the older ones up.
    /// </summary>
    public sealed class Toasts : MonoBehaviour
    {
        static Toasts _instance;

        RectTransform _stack, _feed;
        readonly List<FeedItem> _feedItems = new();

        sealed class FeedItem
        {
            public RectTransform Rt;
            public CanvasGroup Group;
            public float Born, Until, Y;
        }

        const float FeedBottom = 34f, FeedGap = 8f, FeedFade = 0.35f;
        const int FeedMax = 3;
        static readonly Color FeedPaper = new(0.03f, 0.03f, 0.04f, 0.82f);

        /// <summary>Set by the mini-games: toasts take the HUD look (slanted ink plates, bold italic)
        /// and sit a little lower, clear of the top HUD.</summary>
        public static bool GameStyle;
        readonly List<(GameObject go, float until)> _items = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        public static void Show(string text, float seconds = 3f, Color? color = null, IconKind icon = IconKind.None)
        {
            if (_instance == null)
            {
                var canvas = UiKit.CreateCanvas("[Toasts]", 50);
                Destroy(canvas.GetComponent<GraphicRaycaster>());
                _instance = canvas.gameObject.AddComponent<Toasts>();
                var v = UiKit.VStack(canvas.transform, "Stack", 10, 0, TextAnchor.UpperCenter);
                v.childForceExpandWidth = false;
                v.childControlWidth = true;
                _instance._stack = v.GetComponent<RectTransform>();
                _instance._stack.Place(new Vector2(0.5f, 1f), new Vector2(1200, 400), new Vector2(0.5f, 1f), new Vector2(0, -110));
                _instance._feed = UiKit.Rect("Feed", canvas.transform);
                _instance._feed.Place(new Vector2(0.5f, 0f), new Vector2(1200, 300), new Vector2(0.5f, 0f), new Vector2(0, FeedBottom));
            }
            _instance.Add(text, seconds, color ?? UiKit.TextColor, icon);
        }

        void Add(string text, float seconds, Color color, IconKind icon)
        {
            Audio.Play(Sfx.Toast);
            if (!GameStyle) { AddFeed(text, seconds, color, icon); return; }
            _stack.anchoredPosition = new Vector2(0, GameStyle ? -178 : -110);
            GameObject go;
            if (GameStyle)
            {
                var plate = HudKit.Plate(_stack, "Toast", HudKit.Ink);
                var row = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.padding = new RectOffset(34, 34, 6, 6);
                row.spacing = 10;
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = row.childControlHeight = true;
                row.childForceExpandWidth = row.childForceExpandHeight = false;
                if (icon != IconKind.None) UiKit.Icon(plate.transform, icon, 26, color);
                HudKit.Text(plate.transform, text, 24, TextAnchor.MiddleCenter, color == UiKit.TextColor ? HudKit.Paper : color);
                var fit = plate.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                go = plate.gameObject;
            }
            else go = UiKit.Pill(_stack, text, new Color(0.14f, 0.1f, 0.18f, 0.9f), icon, 26, color).gameObject;   // (unused: the room uses the feed)
            go.AddComponent<CanvasGroup>();
            go.AddComponent<UiPopIn>();
            _items.Add((go, Time.unscaledTime + seconds));
            while (_items.Count > 4) { Destroy(_items[0].go); _items.RemoveAt(0); }
        }

        /// <summary>One card in the room's feed: [icon disc] text, sized to fit.</summary>
        void AddFeed(string text, float seconds, Color color, IconKind icon)
        {
            var card = UiKit.Picture(_feed, SpriteKit.Rounded(16), FeedPaper, "FeedItem");
            card.type = Image.Type.Sliced;
            card.preserveAspect = false;
            card.raycastTarget = false;
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            var row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(9, 22, 8, 8);
            row.spacing = 12;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // a white disc with the icon in ink (or a small ink dot when there's no icon)
            var disc = UiKit.Picture(card.transform, SpriteKit.Circle, Color.white, "Disc");
            disc.raycastTarget = false;
            disc.Size(34, 34);
            var mark = icon != IconKind.None
                ? UiKit.Picture(disc.transform, SpriteKit.Icon(icon), WorldUI.SpeechInk, "Icon")
                : UiKit.Picture(disc.transform, SpriteKit.Circle, WorldUI.SpeechInk, "Dot");
            mark.raycastTarget = false;
            mark.rectTransform.Place(new Vector2(0.5f, 0.5f), icon != IconKind.None ? new Vector2(20, 20) : new Vector2(9, 9));

            var label = UiKit.Label(card.transform, text, 20, TextAnchor.MiddleLeft, Color.white);
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.Size(height: 30);

            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var item = new FeedItem { Rt = rt, Group = group, Born = Time.unscaledTime, Until = Time.unscaledTime + seconds, Y = -22f };
            rt.anchoredPosition = new Vector2(0f, item.Y);
            _feedItems.Add(item);
            while (_feedItems.Count > FeedMax) { Destroy(_feedItems[0].Rt.gameObject); _feedItems.RemoveAt(0); }
        }

        void UpdateFeed()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            for (int i = _feedItems.Count - 1; i >= 0; i--)
                if (now >= _feedItems[i].Until) { Destroy(_feedItems[i].Rt.gameObject); _feedItems.RemoveAt(i); }
            // newest at the bottom; each older card sits on top of the ones after it
            float y = 0f;
            for (int i = _feedItems.Count - 1; i >= 0; i--)
            {
                var it = _feedItems[i];
                float left = it.Until - now;
                float target = y - (left < FeedFade ? (1f - left / FeedFade) * 10f : 0f);   // sinks a little as it fades
                it.Y = Mathf.Lerp(it.Y, target, 1f - Mathf.Exp(-14f * dt));
                it.Rt.anchoredPosition = new Vector2(0f, Mathf.Round(it.Y));
                float fadeIn = Mathf.Clamp01((now - it.Born) / 0.2f);
                it.Group.alpha = Mathf.Min(fadeIn, Mathf.Clamp01(left / FeedFade));
                y += Mathf.Max(it.Rt.rect.height, 50f) + FeedGap;
            }
        }

        void Update()
        {
            if (_feedItems.Count > 0) UpdateFeed();
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                var (go, until) = _items[i];
                float left = until - Time.unscaledTime;
                if (left <= 0) { Destroy(go); _items.RemoveAt(i); continue; }
                if (left < 0.3f) go.GetComponent<CanvasGroup>().alpha = left / 0.3f;
            }
        }
    }
}

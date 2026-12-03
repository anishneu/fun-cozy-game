using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>Short pill messages at the top of the screen ("Mika arrived!", "Cage broken!").</summary>
    public sealed class Toasts : MonoBehaviour
    {
        static Toasts _instance;

        RectTransform _stack;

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
            }
            _instance.Add(text, seconds, color ?? UiKit.TextColor, icon);
        }

        void Add(string text, float seconds, Color color, IconKind icon)
        {
            Audio.Play(Sfx.Toast);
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
            else go = UiKit.Pill(_stack, text, new Color(0.14f, 0.1f, 0.18f, 0.9f), icon, 26, color).gameObject;
            go.AddComponent<CanvasGroup>();
            go.AddComponent<UiPopIn>();
            _items.Add((go, Time.unscaledTime + seconds));
            while (_items.Count > 4) { Destroy(_items[0].go); _items.RemoveAt(0); }
        }

        void Update()
        {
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

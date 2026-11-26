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
            var pill = UiKit.Pill(_stack, text, new Color(0.14f, 0.1f, 0.18f, 0.9f), icon, 26, color);
            pill.gameObject.AddComponent<CanvasGroup>();
            pill.gameObject.AddComponent<UiPopIn>();
            _items.Add((pill.gameObject, Time.unscaledTime + seconds));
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

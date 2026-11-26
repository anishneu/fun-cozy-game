using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// Lofi loading screen: plum gradient, a steaming mug, a sleepy moon, a rounded progress bar
    /// and a tip. Built in code. ART: swap for an illustrated prefab later.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        static readonly string[] Tips =
        {
            "Tip: stay on the sofa too long and you might doze off.",
            "Tip: knock on the front door to invite a friend over.",
            "Tip: the TV is where the games live.",
            "Tip: the cat likes sunbeams. And you. Mostly sunbeams.",
            "Tip: watch the window. The weather changes.",
        };

        [SerializeField] float fadeSeconds = 0.35f;

        CanvasGroup _group;
        RectTransform _fill;
        Text _tip, _title;
        readonly RectTransform[] _steam = new RectTransform[3];

        public static LoadingScreen Create(Transform parent)
        {
            var canvas = UiKit.CreateCanvas("LoadingScreen", 1000, parent);
            canvas.gameObject.AddComponent<CanvasGroup>();
            var screen = canvas.gameObject.AddComponent<LoadingScreen>();
            screen.Build();
            return screen;
        }

        void Build()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            var bg = UiKit.Picture(transform, Gradient(), Color.white, "Background");
            bg.preserveAspect = false;
            bg.raycastTarget = true;
            bg.rectTransform.Stretch();

            var moon = UiKit.Icon(transform, IconKind.Moon, 90, new Color(1f, 0.9f, 0.7f, 0.9f));
            moon.rectTransform.Place(new Vector2(0.78f, 0.78f), new Vector2(90, 90));
            for (int i = 0; i < 14; i++)
            {
                var star = UiKit.Icon(transform, IconKind.Star, 10 + (i * 7) % 12, new Color(1, 1, 1, 0.35f + (i % 3) * 0.15f));
                star.rectTransform.Place(new Vector2((i * 0.137f + 0.05f) % 1f, 0.6f + (i * 0.071f) % 0.35f), star.rectTransform.sizeDelta);
            }

            var mug = UiKit.Icon(transform, IconKind.Cup, 150, UiKit.AccentColor);
            mug.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(150, 150), offset: new Vector2(0, 40));
            for (int i = 0; i < 3; i++)
            {
                var puff = UiKit.Picture(transform, SpriteKit.SoftCircle, new Color(1, 1, 1, 0.5f), "Steam");
                puff.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(46, 46));
                _steam[i] = puff.rectTransform;
            }

            // Game logo above the steaming mug.
            var logo = UiKit.Title(transform, "Cozy Central", 84, TextAnchor.MiddleCenter, UiKit.AccentColor);
            logo.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(1000, 110), offset: new Vector2(0, 210));

            _title = UiKit.Title(transform, "Loading", 54, TextAnchor.MiddleCenter, UiKit.TextColor);
            _title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(600, 80), offset: new Vector2(0, -90));

            var bar = UiKit.Bar(transform, UiKit.AccentColor, out _fill, 18);
            bar.Place(new Vector2(0.5f, 0.5f), new Vector2(520, 18), offset: new Vector2(0, -150));

            _tip = UiKit.Label(transform, "", 26, TextAnchor.MiddleCenter, UiKit.MutedText);
            _tip.rectTransform.Place(new Vector2(0.5f, 0.18f), new Vector2(1400, 60));
        }

        static Sprite Gradient() => SpriteKit.Get("loading_gradient", () =>
        {
            var p = new Painter(8, 256);
            p.GradientV(0, 0, 8, 256, new Color(0.26f, 0.17f, 0.27f), new Color(0.11f, 0.09f, 0.18f));
            return p.ToSprite(new Vector2(0.5f, 0.5f), 8f);
        });

        void Update()
        {
            if (_group.alpha <= 0f) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < _steam.Length; i++)
            {
                float phase = (t * 0.6f + i / 3f) % 1f;
                _steam[i].anchoredPosition = new Vector2(Mathf.Sin(phase * 6f + i) * 14f - 10f + i * 10f, 120f + phase * 90f);
                _steam[i].localScale = Vector3.one * (0.6f + phase);
                _steam[i].GetComponent<Image>().color = new Color(1, 1, 1, 0.45f * (1f - phase));
            }
            _title.text = "Loading" + new string('.', 1 + (int)(t * 2.5f) % 3);
        }

        public void SetProgress(float p) => _fill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);

        public IEnumerator Show(string tip)
        {
            _tip.text = string.IsNullOrEmpty(tip) ? Tips[Random.Range(0, Tips.Length)] : tip;
            SetProgress(0f);
            _group.blocksRaycasts = true;
            yield return Fade(1f);
        }

        public IEnumerator Hide()
        {
            yield return Fade(0f);
            _group.blocksRaycasts = false;
        }

        IEnumerator Fade(float target)
        {
            float from = _group.alpha, t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(from, target, t / fadeSeconds);
                yield return null;
            }
            _group.alpha = target;
        }
    }
}

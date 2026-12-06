using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Characters
{
    /// <summary>A round UI avatar: the character's head and shoulders in a circle, optionally framed by a ring.</summary>
    public static class CharacterPortrait
    {
        public static RectTransform Create(Transform parent, CharacterAppearance look, float size, Color? background = null, Sprite ring = null)
        {
            var people = PeopleArt.For(look ?? new CharacterAppearance());
            var bg = UiKit.Picture(parent, SpriteKit.Circle, background ?? new Color(0.86f, 0.93f, 0.88f), "Portrait");
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            var root = bg.rectTransform;

            // Samurai wear the kabuto: the figure is drawn a little smaller and lower, so the helmet fits.
            bool helmet = people.Samurai;
            var figure = new GameObject("Figure", typeof(RectTransform)).GetComponent<RectTransform>();
            figure.SetParent(root, false);
            figure.anchorMin = figure.anchorMax = new Vector2(0.5f, 0.5f);
            figure.sizeDelta = new Vector2(size, size);
            figure.localScale = Vector3.one * (helmet ? 0.8f : 1f);
            figure.anchoredPosition = new Vector2(0f, helmet ? -size * 0.13f : 0f);

            var px = people.Portrait.rect.size;
            float h = size * 1.12f, k = h / px.y;
            var facePos = new Vector2(0f, -size * 0.02f);
            if (helmet) AddGear(figure, Gear.Helmet(PaperView.Side, true), people, k, facePos);
            var img = UiKit.Picture(figure, people.Portrait, Color.white, "Face");
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(px.x / px.y * h, h);
            rt.anchoredPosition = facePos;
            if (helmet) AddGear(figure, Gear.Helmet(PaperView.Side, false), people, k, facePos);

            root.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (ring != null)
            {
                var r = UiKit.Picture(root, ring, Color.white, "Ring");
                r.rectTransform.Stretch();
            }
            return root;
        }

        /// <summary>Head gear over the portrait, pivot on the portrait's head point (k: UI units per pixel).</summary>
        static void AddGear(RectTransform figure, Sprite sprite, PeopleArt people, float k, Vector2 facePos)
        {
            if (sprite == null) return;
            var g = UiKit.Picture(figure, sprite, Color.white, "HeadGear");
            var rt = g.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = sprite.pivot / sprite.rect.size;
            rt.sizeDelta = (Vector2)sprite.bounds.size * people.PortraitPpm * k;
            rt.anchoredPosition = facePos + people.PortraitHead * k;
        }
    }
}

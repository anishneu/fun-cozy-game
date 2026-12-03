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

            var img = UiKit.Picture(root, people.Portrait, Color.white, "Face");
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            var px = people.Portrait.rect.size;
            float h = size * 1.12f;
            rt.sizeDelta = new Vector2(px.x / px.y * h, h);
            rt.anchoredPosition = new Vector2(0f, -size * 0.02f);

            root.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (ring != null)
            {
                var r = UiKit.Picture(root, ring, Color.white, "Ring");
                r.rectTransform.Stretch();
            }
            return root;
        }
    }
}

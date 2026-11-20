using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Characters
{
    /// <summary>A round UI avatar built from the same baked head/hair art as the in-game character.</summary>
    public static class CharacterPortrait
    {
        public static RectTransform Create(Transform parent, CharacterAppearance look, float size, Color? background = null)
        {
            look ??= new CharacterAppearance();
            var hair = CharacterOptions.Instance.GetHair(look.hairId).kind;
            var eyeStyle = CharacterOptions.Parse(look.eyeStyle, EyeStyle.Round);
            var mouth = CharacterOptions.Parse(look.mouthStyle, MouthStyle.Smile);
            var extra = CharacterOptions.Parse(look.faceExtra, FaceExtra.None);

            var bg = UiKit.Picture(parent, SpriteKit.Circle, background ?? new Color(1f, 0.86f, 0.74f), "Portrait");
            bg.rectTransform.sizeDelta = new Vector2(size, size);
            bg.Size(size, size);
            var root = bg.rectTransform;

            float k = size * 0.5f / (CharacterArt.RX * 2f);
            var headOffset = new Vector2(0f, -size * 0.06f);
            var pivotToCenter = new Vector2(CharacterArt.HX, CharacterArt.HY) - CharacterArt.HeadPivotPx;

            void Layer(Sprite s, Color color)
            {
                if (s == null) return;
                var img = UiKit.Picture(root, s, color, s.name);
                img.preserveAspect = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                rt.sizeDelta = s.rect.size * k;
                rt.anchoredPosition = headOffset - pivotToCenter * k;
            }

            void Feature(Sprite s, Vector2 meters, Color color, bool flip)
            {
                var img = UiKit.Picture(root, s, color, s.name);
                img.preserveAspect = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = s.rect.size * k;
                rt.anchoredPosition = headOffset + meters * CharacterArt.Ppu * k;
                if (flip) rt.localScale = new Vector3(-1f, 1f, 1f);
            }

            bool onesie = CharacterOptions.Parse(look.topStyle, TopStyle.Hoodie) == TopStyle.Onesie;
            if (!onesie) Layer(CharacterArt.HairBack(hair, PaperView.Front, look.hairColor), Color.white);
            Layer(CharacterArt.Head(PaperView.Front, look.skinTone, mouth, extra), Color.white);
            var brow = new Color(look.hairColor.r * 0.6f, look.hairColor.g * 0.6f, look.hairColor.b * 0.6f);
            var eye = CharacterArt.EyeFront; var bf = CharacterArt.BrowFront;
            Feature(CharacterArt.Eye(eyeStyle, false, look.eyeColor), new Vector2(-eye.x, eye.y), Color.white, true);
            Feature(CharacterArt.Eye(eyeStyle, false, look.eyeColor), eye, Color.white, false);
            if (extra == FaceExtra.Glasses) Feature(CharacterArt.Glasses(false), new Vector2(0f, eye.y), new Color(0.3f, 0.2f, 0.2f), false);
            Layer(CharacterArt.HairFront(hair, PaperView.Front, look.hairColor), Color.white);
            Feature(CharacterArt.Brow, new Vector2(-bf.x, bf.y), brow, false);
            Feature(CharacterArt.Brow, bf, brow, false);
            if (onesie)
            {
                var inner = Color.Lerp(look.topColor, Color.white, 0.6f);
                Layer(CharacterArt.Hood(PaperView.Front, look.topColor, inner), Color.white);
            }

            root.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            return root;
        }
    }
}

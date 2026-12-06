using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Core
{
    /// <summary>
    /// The painted logos (Resources/Art/Logos): Cozy Central, Alpine Racing and Covet the Crown.
    /// Shown as they were drawn; the checkerboard the image generator painted behind them was cut
    /// out to real transparency. A missing file returns null, and callers fall back to text.
    /// </summary>
    public static class Logos
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        public static Sprite Get(string name)
        {
            // (rebuilt when Unity has destroyed it since: see KitArt.Get)
            if (Cache.TryGetValue(name, out var s) && (s != null || ReferenceEquals(s, null))) return s;
            var tex = Resources.Load<Texture2D>("Art/Logos/" + name);
            s = null;
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = "logo_" + name;
                s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            Cache[name] = s;
            return s;
        }

        public static Sprite CozyCentral => Get("CozyCentral");
        public static Sprite For(MiniGame game) => Get(game == MiniGame.Kart ? "AlpineRacing" : "CovetTheCrown");
        public static Sprite For(SceneId scene) =>
            scene == SceneId.Kart ? For(MiniGame.Kart) : scene == SceneId.NinjaSamurai ? For(MiniGame.NinjaSamurai) : CozyCentral;

        /// <summary>A logo image filling <paramref name="parent"/> (kept to its own shape), or null if the art is missing.</summary>
        public static Image Fill(Transform parent, Sprite logo, float padding = 0f)
        {
            if (logo == null) return null;
            var img = UiKit.Picture(parent, logo, Color.white, "Logo");
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.rectTransform.Stretch(padding);
            return img;
        }
    }
}

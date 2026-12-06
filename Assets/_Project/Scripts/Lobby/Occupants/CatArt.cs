using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Toast the cat, from the orange tabby sprite sheet in Resources/Art/Cat (side view facing
    /// right, pivot at the paws): a five-frame walk, climbing up and down (five frames each),
    /// sitting, stretching, grooming and trotting.
    /// Cat.txt lists each frame's rect, pivot and pixels per meter.
    /// </summary>
    public static class CatArt
    {
        static Dictionary<string, Sprite> _frames;

        public static Sprite[] Walk => Many("walk1", "walk2", "walk3", "walk4", "walk5");
        public static Sprite[] Sit => Many("sit", "sit");
        public static Sprite[] Groom => Many("groom", "sit");
        public static Sprite[] Eat => Many("stretch", "stretch");
        public static Sprite[] Nap => Many("sit", "sit");
        public static Sprite Hop => One("trot");
        /// <summary>Climbing up a wall (facing up and right) and down head first.</summary>
        public static Sprite[] ClimbUp => Many("up1", "up2", "up3", "up4", "up5");
        public static Sprite[] ClimbDown => Many("down1", "down2", "down3", "down4", "down5");

        static readonly Dictionary<string, Sprite[]> Lists = new();

        static Sprite[] Many(params string[] names)
        {
            string key = string.Join(",", names);
            if (Lists.TryGetValue(key, out var l) && System.Array.TrueForAll(l, x => x != null || ReferenceEquals(x, null))) return l;
            l = new Sprite[names.Length];
            for (int i = 0; i < names.Length; i++) l[i] = One(names[i]);
            Lists[key] = l;
            return l;
        }

        static Sprite One(string name)
        {
            // (loaded again if Unity has destroyed the sprites since: see KitArt.Get)
            if (_frames == null || Stale()) Load();
            return _frames.TryGetValue(name, out var s) ? s : _frames.TryGetValue("sit", out var d) ? d : null;
        }

        static bool Stale()
        {
            foreach (var s in _frames.Values) return s == null;
            return false;
        }

        static void Load()
        {
            _frames = new Dictionary<string, Sprite>();
            var tex = Resources.Load<Texture2D>("Art/Cat/Cat");
            var meta = Resources.Load<TextAsset>("Art/Cat/Cat");
            if (tex == null || meta == null) { Debug.LogWarning("[CatArt] Missing sprite sheet Art/Cat/Cat."); return; }
            tex.wrapMode = TextureWrapMode.Clamp;
            foreach (var raw in meta.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("ref")) continue;
                var f = line.Split(' ');
                float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
                var rect = new Rect(F(1), F(2), F(3), F(4));
                var sp = Sprite.Create(tex, rect, new Vector2(F(5) / rect.width, F(6) / rect.height), F(7), 0, SpriteMeshType.FullRect);
                sp.name = "cat_" + f[0];
                _frames[f[0]] = sp;
            }
        }
    }
}

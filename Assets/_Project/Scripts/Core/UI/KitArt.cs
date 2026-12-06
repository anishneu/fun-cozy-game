using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// The painted UI kit (Resources/UI/Kit, cut from the UI design sheet): the rounded panel with
    /// its gold inner line, primary (cream) and secondary (teal) buttons in normal / hover / pressed,
    /// the keycap, the ninja and samurai portrait rings and health bars, the skill slot ring, and
    /// the icons (white shapes, tinted where they're used). Each piece becomes a 9-sliced sprite so
    /// it stretches without bending its corners. Missing files fall back to the drawn shapes.
    /// </summary>
    public static class KitArt
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        static Sprite Get(string name, Vector4 border, float ppu)
        {
            string key = name + "|" + border + "|" + ppu;
            // (a missing file stays null; a sprite Unity has since destroyed, when a scene changed or
            // play mode stopped with domain reload off, is made again rather than handed out:
            // a destroyed sprite isn't null to "??", so the drawn fallback never showed and
            // images came out as plain squares)
            if (Cache.TryGetValue(key, out var s) && (s != null || ReferenceEquals(s, null))) return s;
            var tex = Resources.Load<Texture2D>("UI/Kit/" + name);
            s = null;
            if (tex != null)
            {
                tex.wrapMode = TextureWrapMode.Clamp;
                s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
                s.name = "kit_" + name;
                s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            Cache[key] = s;
            return s;
        }

        static Vector4 All(float v) => new(v, v, v, v);

        public static bool Available => Panel != null;

        /// <summary>The rounded panel (deep teal, gold inner line).</summary>
        public static Sprite Panel => Get("panel", All(62), 160f);

        /// <summary>Pill buttons: state 0 normal, 1 hovered, 2 pressed.</summary>
        public static Sprite Primary(int state) => Get(state == 1 ? "btn_primary_hover" : state == 2 ? "btn_primary_pressed" : "btn_primary", new Vector4(56, 46, 56, 46), 190f);
        public static Sprite Secondary(int state) => Get(state == 1 ? "btn_secondary_hover" : state == 2 ? "btn_secondary_pressed" : "btn_secondary", new Vector4(56, 46, 56, 46), 190f);

        public static Sprite KeyCap => Get("keycap", All(40), 330f);

        /// <summary>Round portrait frames: navy for the ninjas, red for the samurai.</summary>
        public static Sprite Ring(bool samurai) => Get(samurai ? "ring_samurai" : "ring_ninja", Vector4.zero, 100f);

        /// <summary>The skill slot's ring (the icon sits in its middle).</summary>
        public static Sprite SkillSlot => Get("skill_slot", Vector4.zero, 100f);

        /// <summary>Health bar frames ("ninja" navy, "samurai" red) with an empty track.</summary>
        /// <summary>Resolution of the bar art: its 59 px frame is about 24 UI units tall.</summary>
        public const float BarPpu = 245f;

        public static Sprite BarFrame(string skin) => Get("bar_" + skin, skin == "samurai" ? new Vector4(30, 24, 30, 22) : new Vector4(28, 20, 28, 22), BarPpu);

        /// <summary>Bar fills: the team's painted fill, or "white" (its shading only, tinted by the caller).</summary>
        public static Sprite BarFill(string skin) => Get("bar_fill_" + skin, new Vector4(10, 0, 10, 0), BarPpu);

        /// <summary>Where the track sits inside a bar frame, in UI units: left, bottom, right, top.</summary>
        public static Vector4 BarInset(string skin) => (skin == "samurai" ? new Vector4(21, 19, 22, 16) : new Vector4(18, 13, 18, 16)) * (100f / BarPpu);

        /// <summary>The kit's icon for this kind, or null where the kit has none.</summary>
        public static Sprite Icon(IconKind kind)
        {
            string n = kind switch
            {
                IconKind.Sword => "sword",
                IconKind.Shuriken => "shuriken",
                IconKind.Bolt => "dash",
                IconKind.Smoke => "smoke",
                IconKind.Shield => "shield",
                IconKind.Crown => "crown",
                IconKind.Trophy => "trophy",
                IconKind.Home => "home",
                IconKind.Star => "star",
                IconKind.Cup => "coffee",
                IconKind.Sun => "sun",
                IconKind.Drop => "drop",
                IconKind.Snow => "snow",
                IconKind.Moon => "moon",
                IconKind.Gate => "torii",
                IconKind.RainCloud => "rain_cloud",
                _ => null,
            };
            return n == null ? null : Get("Icons/" + n, Vector4.zero, 100f);
        }
    }
}

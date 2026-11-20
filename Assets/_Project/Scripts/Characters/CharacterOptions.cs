using System;
using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    public enum HairKind { Bald, Short, Spiky, Bun, Long, Bob, Ponytail, Curly, SidePart, Wavy }
    public enum EyeStyle { Round, Almond, Sleepy }
    public enum MouthStyle { Smile, Grin, Calm }
    public enum FaceExtra { None, Freckles, Glasses }
    public enum TopStyle { Hoodie, Sweater, Tee, Cardigan, Onesie, Jacket }
    public enum BottomStyle { Jeans, Shorts, Skirt, Cargo }

    /// <summary>
    /// Everything the character creator offers. Edit Resources/Data/CharacterOptions.asset
    /// to add body shapes, hairstyles and palettes.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Game/Character Options", fileName = "CharacterOptions")]
    public sealed class CharacterOptions : ScriptableObject
    {
        public const string ResourcePath = "Data/CharacterOptions";

        [Serializable]
        public sealed class BodyShape
        {
            public string id;
            public string label;
            [Range(0.75f, 1.25f)] public float height = 1f;
            [Range(0.8f, 1.4f)] public float width = 1f;
            [Range(0.85f, 1.25f)] public float headSize = 1f;
        }

        [Serializable]
        public sealed class HairStyle
        {
            public string id;
            public string label;
            public HairKind kind;
        }

        public List<BodyShape> bodies = new();
        public List<HairStyle> hairs = new();
        public List<Color> skinTones = new();
        public List<Color> hairColors = new();
        public List<Color> outfitColors = new();
        public List<Color> eyeColors = new();

        public static readonly List<Color> DefaultEyeColors = new()
        {
            Hex(0x5C3A2A), Hex(0x2E2220), Hex(0x8A6A3A), Hex(0x4E8A5A), Hex(0x4C78B8), Hex(0x7A8494),
        };

        public List<Color> EyeColors => eyeColors != null && eyeColors.Count > 0 ? eyeColors : DefaultEyeColors;

        public static T Parse<T>(string value, T fallback) where T : struct, Enum =>
            !string.IsNullOrEmpty(value) && Enum.TryParse(value, out T v) ? v : fallback;

        /// <summary>Adds hairstyles that older saved assets don't have yet.</summary>
        void EnsureAllHair()
        {
            foreach (HairKind k in Enum.GetValues(typeof(HairKind)))
            {
                string id = "hair_" + k.ToString().ToLowerInvariant();
                if (k == HairKind.Bald) id = "hair_none";
                if (hairs.Exists(h => h.kind == k)) continue;
                hairs.Add(new HairStyle { id = id, label = Label(k), kind = k });
            }
        }

        static string Label(HairKind k) => k switch
        {
            HairKind.SidePart => "Side part",
            HairKind.Bald => "None",
            _ => k.ToString(),
        };

        public static CharacterOptions Instance
        {
            get
            {
                var o = DataLoader.Load(ResourcePath, CreateDefault);
                o.EnsureAllHair();
                return o;
            }
        }

        public static CharacterOptions CreateDefault()
        {
            var o = CreateInstance<CharacterOptions>();
            o.name = "CharacterOptions (default)";
            o.FillDefaults();
            return o;
        }

        public void FillDefaults()
        {
            bodies = new List<BodyShape>
            {
                new() { id = "body_regular", label = "Regular" },
                new() { id = "body_tall", label = "Tall", height = 1.12f, width = 0.92f },
                new() { id = "body_round", label = "Round", height = 0.96f, width = 1.3f },
                new() { id = "body_small", label = "Small", height = 0.85f, width = 0.95f, headSize = 1.12f },
            };
            hairs = new List<HairStyle>
            {
                new() { id = "hair_short", label = "Short", kind = HairKind.Short },
                new() { id = "hair_spiky", label = "Spiky", kind = HairKind.Spiky },
                new() { id = "hair_bun", label = "Bun", kind = HairKind.Bun },
                new() { id = "hair_long", label = "Long", kind = HairKind.Long },
                new() { id = "hair_bob", label = "Bob", kind = HairKind.Bob },
                new() { id = "hair_none", label = "None", kind = HairKind.Bald },
            };
            skinTones = new List<Color>
            {
                Hex(0xF6D7C3), Hex(0xEDC0A0), Hex(0xD9A07A), Hex(0xB97A52), Hex(0x8D5A3B), Hex(0x5E3B28),
            };
            hairColors = new List<Color>
            {
                Hex(0x2B1D16), Hex(0x5A3A24), Hex(0x9A6236), Hex(0xE2B568),
                Hex(0xD9572F), Hex(0xC9C3BC), Hex(0xE58FB1), Hex(0x5C7FD6),
            };
            outfitColors = new List<Color>
            {
                Hex(0xD96C55), Hex(0xF0A35E), Hex(0xF2D16B), Hex(0x8CC084), Hex(0x4E9A84), Hex(0x6BA8D9),
                Hex(0x4C5D9C), Hex(0x9C7BC9), Hex(0xE597B2), Hex(0xF4EDE1), Hex(0x8A7A6D), Hex(0x3A3A44),
            };
        }

        public BodyShape GetBody(string id) => bodies.Find(b => b.id == id) ?? bodies[0];
        public HairStyle GetHair(string id) => hairs.Find(h => h.id == id) ?? hairs[0];

        public CharacterAppearance Randomize(System.Random rng = null)
        {
            rng ??= new System.Random();
            T Pick<T>(List<T> list) => list[rng.Next(list.Count)];
            T PickEnum<T>() where T : struct, Enum { var vals = (T[])Enum.GetValues(typeof(T)); return vals[rng.Next(vals.Length)]; }
            return new CharacterAppearance
            {
                eyeStyle = PickEnum<EyeStyle>().ToString(),
                mouthStyle = PickEnum<MouthStyle>().ToString(),
                faceExtra = rng.NextDouble() < 0.6 ? "None" : PickEnum<FaceExtra>().ToString(),
                eyeColor = Pick(EyeColors),
                topStyle = PickEnum<TopStyle>().ToString(),
                bottomStyle = PickEnum<BottomStyle>().ToString(),
                bodyId = Pick(bodies).id,
                hairId = Pick(hairs).id,
                skinTone = Pick(skinTones),
                hairColor = Pick(hairColors),
                topColor = Pick(outfitColors),
                bottomColor = Pick(outfitColors),
                accentColor = Pick(outfitColors),
            };
        }

        public static Color Hex(int rgb) =>
            new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

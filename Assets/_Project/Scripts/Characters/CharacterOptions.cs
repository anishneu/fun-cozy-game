using System;
using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    public enum Gender { Male, Female }

    /// <summary>
    /// Everything the character creator offers: male or female (the two sprite-sheet characters)
    /// and the skin, hair and eye color palettes. Edit Resources/Data/CharacterOptions.asset to
    /// change the palettes.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Central/Character Options", fileName = "CharacterOptions")]
    public sealed class CharacterOptions : ScriptableObject
    {
        public const string ResourcePath = "Data/CharacterOptions";

        public List<Color> skinTones = new();
        public List<Color> hairColors = new();
        public List<Color> eyeColors = new();

        public static readonly List<Color> DefaultEyeColors = new()
        {
            Hex(0x5C3A2A), Hex(0x2E2220), Hex(0x8A6A3A), Hex(0x4E8A5A), Hex(0x4C78B8), Hex(0x7A8494),
        };

        public List<Color> EyeColors => eyeColors != null && eyeColors.Count > 0 ? eyeColors : DefaultEyeColors;

        /// <summary>Hoodie / pants colors offered in the creator (after the "as painted" swatch).</summary>
        public List<Color> clothesColors = new();

        public static readonly List<Color> DefaultClothesColors = new()
        {
            Hex(0xD96C55), Hex(0xF0A35E), Hex(0xF2D16B), Hex(0x8CC084), Hex(0x4E9A84),
            Hex(0x6BA8D9), Hex(0x4C5D9C), Hex(0x9C7BC9), Hex(0xE597B2), Hex(0xF4EDE1), Hex(0x3A3A44),
        };

        public List<Color> ClothesColors => clothesColors != null && clothesColors.Count > 0 ? clothesColors : DefaultClothesColors;

        public static T Parse<T>(string value, T fallback) where T : struct, Enum =>
            !string.IsNullOrEmpty(value) && Enum.TryParse(value, out T v) ? v : fallback;

        public static CharacterOptions Instance
        {
            get => DataLoader.Load(ResourcePath, CreateDefault);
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
            skinTones = new List<Color>
            {
                Hex(0xF6D7C3), Hex(0xEDC0A0), Hex(0xD9A07A), Hex(0xB97A52), Hex(0x8D5A3B), Hex(0x5E3B28),
            };
            hairColors = new List<Color>
            {
                Hex(0x2B1D16), Hex(0x5A3A24), Hex(0x9A6236), Hex(0xE2B568),
                Hex(0xD9572F), Hex(0xC9C3BC), Hex(0xE58FB1), Hex(0x5C7FD6),
            };
        }

        public static Gender GenderOf(CharacterAppearance a) => Parse(a?.gender, Gender.Male);

        /// <summary>Switches the gender (the colors stay).</summary>
        public void SetGender(CharacterAppearance a, Gender g) => a.gender = g.ToString();

        /// <summary>A random character: male or female, with random skin, hair and eye colors.</summary>
        public CharacterAppearance Randomize(System.Random rng = null)
        {
            rng ??= new System.Random();
            T Pick<T>(List<T> list) => list[rng.Next(list.Count)];
            return new CharacterAppearance
            {
                gender = (rng.Next(2) == 0 ? Gender.Male : Gender.Female).ToString(),
                skinTone = Pick(skinTones),
                hairColor = Pick(hairColors),
                eyeColor = Pick(EyeColors),
                // Half the time the hoodie stays as painted, and most of the time the pants do.
                clothesTop = rng.Next(2) == 0 ? Color.clear : Pick(ClothesColors),
                clothesBottom = rng.Next(3) == 0 ? Pick(ClothesColors) : Color.clear,
            };
        }

        public static Color Hex(int rgb) =>
            new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

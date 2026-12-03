using System;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// The local player's saved identity. Appearance uses string ids (not asset references)
    /// so the same data works for save files and, later, network messages.
    /// </summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public const int CurrentVersion = 1;
        public const int MaxNameLength = 16;
        public const int MaxBioLength = 120;

        public int version = CurrentVersion;
        public string playerId;
        public string displayName = "Guest";
        public CharacterAppearance appearance = new();
        /// <summary>A short "about me" shown on the profile card.</summary>
        public string bio = "";
        /// <summary>Which profile banner (ProfileBanners) is shown behind the portrait.</summary>
        public int banner;
        /// <summary>A picture the player uploaded and cropped for their profile (a file name in the
        /// save folder), or empty to show their character's head.</summary>
        public string avatar = "";

        public static PlayerProfile CreateNew(string name, CharacterAppearance look = null) => new()
        {
            playerId = Guid.NewGuid().ToString("N"),
            displayName = SanitizeName(name),
            appearance = look != null ? look.Clone() : new CharacterAppearance(),
        };

        public static string SanitizeName(string name)
        {
            name = string.IsNullOrWhiteSpace(name) ? "Guest" : name.Trim();
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) : name;
        }
    }

    /// <summary>
    /// Limited, cozy customization. Ids point into CharacterAppearanceCatalog
    /// ScriptableObjects (Phase 1).
    /// </summary>
    [Serializable]
    public sealed class CharacterAppearance
    {
        /// <summary>"Male" or "Female" (CozyGame.Characters.Gender).</summary>
        public string gender = "Male";
        public Color skinTone = new(0.87f, 0.70f, 0.58f);
        public Color hairColor = new(0.2f, 0.17f, 0.2f);
        public Color eyeColor = new(0.36f, 0.24f, 0.18f);
        /// <summary>Hoodie and pants colors; alpha 0 keeps the outfit as painted.</summary>
        public Color clothesTop = new(0f, 0f, 0f, 0f);
        public Color clothesBottom = new(0f, 0f, 0f, 0f);
        /// <summary>Kart paint and trim colors (the character's own clothes come from the sprite sheet).</summary>
        public Color topColor = new(0.64f, 0.76f, 0.9f);
        public Color accentColor = new(0.96f, 0.93f, 0.86f);
        /// <summary>The racing number on the kart's nose (1-6; 0 = picked for you).</summary>
        public int kartNumber;
        /// <summary>A painted outfit (costume) drawn over the base sheet where it has frames (e.g. "Ninja"
        /// uses MaleNinja for a male); empty for everyday clothes. Chosen in Customize, and the dojo dresses ninjas in it.</summary>
        public string outfit = "";

        public CharacterAppearance Clone() => (CharacterAppearance)MemberwiseClone();
    }
}

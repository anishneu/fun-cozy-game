using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    public enum RigOutfit { Ninja, Samurai }

    /// <summary>
    /// What a rigged (code-drawn) fighter looks like: body, the player's skin / hair / eye colors,
    /// and the team outfit. Covet the Crown draws its ninjas and samurai this way (see
    /// <see cref="RigArt"/>), so every move is a pose in code instead of a painted sheet.
    /// </summary>
    public sealed class RigLook
    {
        public bool Female;
        public Color Skin = new(0.93f, 0.77f, 0.66f);
        public Color Hair = new(0.32f, 0.22f, 0.18f);
        public Color Eye = new(0.42f, 0.28f, 0.2f);
        public RigOutfit Outfit;
        /// <summary>The team's color (belt and wraps for ninjas, armor for samurai).</summary>
        public Color Team = new(0.45f, 0.55f, 0.95f);

        /// <summary>Standing height in meters, like the painted characters (female 2.0, male 2.1).</summary>
        public float Height => Female ? 2.0f : 2.1f;

        public static RigLook From(CharacterAppearance a, RigOutfit outfit, Color team)
        {
            a ??= new CharacterAppearance();
            return new RigLook
            {
                Female = CharacterOptions.GenderOf(a) == Gender.Female,
                Skin = a.skinTone,
                Hair = a.hairColor,
                Eye = a.eyeColor,
                Outfit = outfit,
                Team = team,
            };
        }

        public string Key => $"{(Female ? "F" : "M")}{Outfit}_{ColorUtility.ToHtmlStringRGB(Skin)}{ColorUtility.ToHtmlStringRGB(Hair)}{ColorUtility.ToHtmlStringRGB(Eye)}{ColorUtility.ToHtmlStringRGB(Team)}";
    }
}

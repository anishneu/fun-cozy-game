using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Base class for team skills. Each team has 4 (keys 1, 2, 3, 4). Make a new skill by
    /// subclassing, then add the asset to a TeamLoadout. Tune numbers in the Inspector.
    /// A skill with charges (e.g. 3 shuriken, 1 dash) starts full; each use spends one, and one
    /// comes back for every few hits the fighter lands with its other moves.
    /// </summary>
    public abstract class SkillDefinition : ScriptableObject
    {
        public string displayName = "Skill";
        [TextArea(1, 3)] public string description;
        public float cooldown = 1f;
        [Tooltip("HUD icon. Leave as None to use the skill's default.")]
        public IconKind icon;

        [Header("Charges")]
        [Tooltip("0 = no charges (cooldown only). Otherwise how many uses it holds; it starts full.")]
        public int maxCharges;
        [Tooltip("Hits landed with the fighter's other moves to earn one charge back.")]
        public int hitsPerCharge = 3;

        public IconKind Icon => icon != IconKind.None ? icon : DefaultIcon;
        protected virtual IconKind DefaultIcon => IconKind.Star;
        public bool UsesCharges => maxCharges > 0;

        /// <summary>Do the skill. Return false if it couldn't be used (no cooldown or charge is spent).</summary>
        public abstract bool Activate(Fighter user, Vector3 aim);

        /// <summary>For bots: chance (0..1) of using this skill now against <paramref name="target"/>.</summary>
        public virtual float BotDesire(Fighter user, Fighter target, float distance) => 0f;

        protected static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);
    }
}

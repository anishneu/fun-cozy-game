using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Base class for team skills. Each team has 4 (LMB, RMB, Q, F). Make a new skill by
    /// subclassing, then add the asset to a TeamLoadout. Tune numbers in the Inspector.
    /// </summary>
    public abstract class SkillDefinition : ScriptableObject
    {
        public string displayName = "Skill";
        [TextArea(1, 3)] public string description;
        public float cooldown = 1f;
        [Tooltip("HUD icon. Leave as None to use the skill's default.")]
        public IconKind icon;

        public IconKind Icon => icon != IconKind.None ? icon : DefaultIcon;
        protected virtual IconKind DefaultIcon => IconKind.Star;

        /// <summary>Do the skill. Return false if it couldn't be used (no cooldown is spent).</summary>
        public abstract bool Activate(Fighter user, Vector3 aim);

        /// <summary>For bots: chance (0..1) of using this skill now against <paramref name="target"/>.</summary>
        public virtual float BotDesire(Fighter user, Fighter target, float distance) => 0f;
    }
}

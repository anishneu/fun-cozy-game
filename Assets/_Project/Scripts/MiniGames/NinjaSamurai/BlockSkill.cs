using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Block Skill", fileName = "Block")]
    public sealed class BlockSkill : SkillDefinition
    {
        public float duration = 1.3f;

        protected override IconKind DefaultIcon => IconKind.Shield;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.BlockUntil = Time.time + duration;
            user.Anim.PlayOneShot(CharacterPose.Block, duration);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance < 2.6f ? 0.2f : 0f;
    }
}

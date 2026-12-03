using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Raise a guard for a moment (a shield shows in front). Hits from the front do nothing, thrown
    /// stars bounce off, and a sword that strikes the guard is parried: its owner is stunned.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Block Skill", fileName = "Block")]
    public sealed class BlockSkill : SkillDefinition
    {
        public float duration = 1.3f;

        protected override IconKind DefaultIcon => IconKind.Shield;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Motor.FaceNow(aim);
            user.BlockUntil = Time.time + duration;
            user.Match.PlayNear(Sfx.Clang, user.transform.position, 0.35f);
            user.Anim.PlayOneShot(CharacterPose.Block, duration);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) =>
            distance < 3f && Time.time - target.LastAttackAt < 0.6f ? 0.6f : distance < 2.6f ? 0.15f : 0f;
    }
}

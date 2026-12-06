using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Raise a guard for a moment (a shield shows in front). Hits from the front do nothing.
    /// Timed well (the guard's first instant, a perfect parry), a sword is countered: its owner
    /// reels for a long moment and the next swing is a heavy riposte; a thrown star flies back at
    /// its thrower. Held late, the guard still blocks, shoves a swordsman back and bounces stars.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Block Skill", fileName = "Block")]
    public sealed class BlockSkill : SkillDefinition
    {
        public float duration = 1.3f;
        [Tooltip("Seconds at the start of the guard that count as a perfect parry.")]
        public float perfectWindow = 0.3f;

        protected override IconKind DefaultIcon => IconKind.Shield;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Motor.FaceNow(aim);
            user.BlockUntil = Time.time + duration;
            user.GuardStartedAt = Time.time;
            user.PerfectWindow = perfectWindow;
            user.Match.PlayNear(Sfx.Clang, user.transform.position, 0.35f);
            user.Anim.PlayOneShot(CharacterPose.Block, duration);
            CombatFx.Hit(user.Chest + Flat(aim).normalized * 0.5f, new Color(1f, 0.85f, 0.5f), 0.5f);
            return true;
        }

        /// <summary>Bots raise it as a swing or star comes in (sometimes right on time), or to stall a fight.</summary>
        public override float BotDesire(Fighter user, Fighter target, float distance)
        {
            float since = Time.time - target.LastAttackAt;
            if (distance < 3.2f && since < 0.15f) return 0.7f;   // the swing is coming right now
            if (distance < 12f && since < 0.15f && target.Team == Team.Ninja && distance > 3.5f) return 0.35f;   // a star in the air
            return distance < 2.6f ? 0.1f : 0f;
        }
    }
}

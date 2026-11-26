using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Charge Skill", fileName = "Charge")]
    public sealed class ChargeSkill : SkillDefinition
    {
        public float speed = 13f;
        public float duration = 0.45f;
        public float damage = 22f;
        public float knockback = 9f;

        protected override IconKind DefaultIcon => IconKind.Play;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Motor.AddImpulse(aim * speed);
            user.StartCharge(duration, damage, knockback);
            user.Anim.PlayOneShot(CharacterPose.Attack, duration);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance > 3f && distance < 8f ? 0.5f : 0f;
    }
}

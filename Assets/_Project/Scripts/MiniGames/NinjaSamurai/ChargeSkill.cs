using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>Rush forward (toward an enemy close to the aim) and slam everyone in the way.</summary>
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
            aim = Flat(aim).normalized;
            var target = user.FindTarget(aim, speed * duration + 1f, 30f);
            if (target != null) aim = Flat(target.transform.position - user.transform.position).normalized;
            user.Motor.FaceNow(aim);
            user.Motor.Burst(aim * speed, duration);
            user.StartCharge(duration, damage, knockback, user.CurrentSlot);
            user.Match.PlayNear(Sfx.Charge, user.transform.position);
            user.TrailUntil = Time.time + duration;
            user.Anim.PlayOneShot(CharacterPose.Attack, duration);
            user.LastAttackAt = Time.time;
            CombatFx.FloorRing(user.transform.position, 1.2f, new Color(1f, 0.6f, 0.45f, 0.8f), 0.35f);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance > 2.5f && distance < 7f ? 0.5f : 0f;
    }
}

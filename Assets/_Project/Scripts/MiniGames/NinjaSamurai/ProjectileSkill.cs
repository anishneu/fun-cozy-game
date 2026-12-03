using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>Throw a fan of spinning stars: the middle one at an enemy close to where you point
    /// (aim help), the others spread to either side.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Projectile Skill", fileName = "Shuriken")]
    public sealed class ProjectileSkill : SkillDefinition
    {
        public float damage = 14f;
        public float speed = 24f;
        public float maxRange = 18f;
        public Color color = new(0.75f, 0.78f, 0.85f);
        [Tooltip("Aim help: an enemy within this many degrees of the aim is targeted.")]
        public float assistAngle = 18f;
        [Tooltip("Stars per throw (a fan).")]
        public int count = 3;
        [Tooltip("Degrees between the stars of a fan.")]
        public float spread = 14f;

        protected override IconKind DefaultIcon => IconKind.Shuriken;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            aim = Flat(aim).normalized;
            var target = user.FindTarget(aim, maxRange, assistAngle);
            if (target != null) aim = Flat(target.transform.position - user.transform.position).normalized;
            user.Motor.FaceNow(aim);
            user.Anim.PlayOneShot(CharacterPose.Throw, 0.3f);
            user.LastAttackAt = Time.time;
            user.Match.PlayNear(Sfx.Shuriken, user.transform.position);
            int n = Mathf.Max(1, count);
            for (int k = 0; k < n; k++)
            {
                float a = (k - (n - 1) * 0.5f) * spread;
                Projectile.Spawn(user, Quaternion.Euler(0, a, 0) * aim, damage, speed, maxRange / speed, color, user.CurrentSlot);
            }
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance > 3.5f && distance < 13f ? 0.4f : 0f;
    }
}

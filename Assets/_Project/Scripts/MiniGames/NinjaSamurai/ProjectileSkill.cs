using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Projectile Skill", fileName = "Shuriken")]
    public sealed class ProjectileSkill : SkillDefinition
    {
        public float damage = 14f;
        public float speed = 24f;
        public float maxRange = 18f;
        public Color color = new(0.75f, 0.78f, 0.85f);

        protected override IconKind DefaultIcon => IconKind.Shuriken;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Anim.PlayOneShot(CharacterPose.Throw, 0.3f);
            Projectile.Spawn(user, aim, damage, speed, maxRange / speed, color);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance > 4f && distance < 13f ? 0.45f : 0f;
    }
}

using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Melee Skill", fileName = "Melee")]
    public sealed class MeleeSkill : SkillDefinition
    {
        public float damage = 20f;
        public float range = 1.9f;
        [Range(10, 360)] public float arc = 110f;
        public float knockback = 4f;
        [Tooltip("Damage dealt to the glass cage per hit (ninjas only).")]
        public float cageDamage;

        protected override IconKind DefaultIcon => IconKind.Sword;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Anim.PlayOneShot(CharacterPose.Attack, 0.35f);
            foreach (var enemy in user.Match.Fighters)
            {
                if (enemy.Team == user.Team || enemy.IsDown) continue;
                var d = enemy.transform.position - user.transform.position;
                d.y = 0;
                if (d.magnitude <= range && Vector3.Angle(aim, d) <= arc * 0.5f)
                    enemy.TakeHit(user, damage, aim * knockback);
            }
            var cage = user.Match.Cage;
            if (cageDamage > 0 && cage.Intact && cage.DistanceFrom(user.transform.position) <= range)
                cage.Damage(cageDamage, user);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance <= range * 0.9f ? 1f : 0f;
    }
}

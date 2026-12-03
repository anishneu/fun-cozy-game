using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Smoke Bomb Skill", fileName = "SmokeBomb")]
    public sealed class SmokeBombSkill : SkillDefinition
    {
        public float radius = 4.5f;
        public float duration = 6f;

        protected override IconKind DefaultIcon => IconKind.Smoke;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            SmokeCloud.Spawn(user.transform.position, radius, duration);
            user.Match.PlayNear(Sfx.Smoke, user.transform.position);
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) =>
            (user.CarryingCrown && distance < 6f) || (user.Hp < user.MaxHp * 0.4f && distance < 4f) ? 0.7f : 0f;
    }
}

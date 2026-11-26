using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Dash Skill", fileName = "Dash")]
    public sealed class DashSkill : SkillDefinition
    {
        public float speed = 15f;

        protected override IconKind DefaultIcon => IconKind.Bolt;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            var dir = user.Motor.DesiredMove.sqrMagnitude > 0.1f ? user.Motor.DesiredMove.normalized : aim;
            user.Motor.AddImpulse(dir * speed);
            user.InvulnerableUntil = Time.time + 0.25f;
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) =>
            user.CarryingCrown && distance < 5f ? 0.5f : distance > 4f && distance < 9f ? 0.15f : 0f;
    }
}

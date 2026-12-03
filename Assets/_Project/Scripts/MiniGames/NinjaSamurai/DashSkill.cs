using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>A burst forward over a set distance (the way you're moving, or where you aim), untouchable on the way.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Dash Skill", fileName = "Dash")]
    public sealed class DashSkill : SkillDefinition
    {
        public float speed = 15f;
        [Tooltip("Seconds the burst lasts (distance = speed x duration).")]
        public float duration = 0.25f;

        protected override IconKind DefaultIcon => IconKind.Bolt;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            var dir = user.Motor.DesiredMove.sqrMagnitude > 0.1f ? Flat(user.Motor.DesiredMove).normalized : Flat(aim).normalized;
            user.Motor.FaceNow(dir);
            user.Motor.Burst(dir * speed, duration);
            user.Match.PlayNear(Sfx.Dash, user.transform.position);
            user.InvulnerableUntil = Time.time + duration + 0.08f;
            user.TrailUntil = Time.time + duration;
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) =>
            user.CarryingCrown && distance < 5f ? 0.6f : distance > 4f && distance < 8f ? 0.2f : 0f;
    }
}

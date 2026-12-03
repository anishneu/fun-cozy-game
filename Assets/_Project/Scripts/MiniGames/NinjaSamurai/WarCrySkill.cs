using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/War Cry Skill", fileName = "WarCry")]
    public sealed class WarCrySkill : SkillDefinition
    {
        public float radius = 8f;
        public float speedBoost = 1.3f;
        public float duration = 4f;
        public float heal = 15f;

        protected override IconKind DefaultIcon => IconKind.Star;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Anim.PlayOneShot(CharacterPose.Cheer, 0.8f);
            foreach (var f in user.Match.Fighters)
            {
                if (f.Team != user.Team || f.IsDown) continue;
                if ((f.transform.position - user.transform.position).magnitude > radius) continue;
                f.SpeedBuff(speedBoost, duration);
                f.Hp = Mathf.Min(f.MaxHp, f.Hp + heal);
            }
            CombatFx.FloorRing(user.transform.position, radius, new Color(1f, 0.82f, 0.4f, 0.9f), 0.7f);
            user.Match.PlayNear(Sfx.WarCry, user.transform.position);
            if (user.IsLocal) Toasts.Show("War cry! Allies nearby are faster.");
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance < 8f ? 0.25f : 0f;
    }
}

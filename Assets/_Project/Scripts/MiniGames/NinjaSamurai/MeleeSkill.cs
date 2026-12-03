using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// A sword swing. It locks on to the nearest enemy in front (within reach plus a short lunge),
    /// steps in, and hits everyone in its arc. The swing shows as a slash across the screen.
    /// Swings chain into a three-hit combo (press again within a moment): a cut, a back-cut, then
    /// a wide finisher that hits harder, staggers and knocks back (with a brief hit-stop), after
    /// which there's a short recovery.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Melee Skill", fileName = "Melee")]
    public sealed class MeleeSkill : SkillDefinition
    {
        public float damage = 20f;
        public float range = 1.9f;
        [Range(10, 360)] public float arc = 110f;
        public float knockback = 4f;
        [Tooltip("Damage dealt to the glass cage per hit (ninjas only).")]
        public float cageDamage;
        [Tooltip("How far the swing steps in toward an enemy in front.")]
        public float lunge = 1.4f;

        protected override IconKind DefaultIcon => IconKind.Sword;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            aim = Flat(aim).normalized;
            float reach = range;
            var target = user.FindTarget(aim, range + lunge, 75f);
            if (target != null)
            {
                var to = Flat(target.transform.position - user.transform.position);
                aim = to.normalized;
                user.Motor.FaceNow(aim);
                // step in so the blade reaches
                float gap = to.magnitude - range * 0.75f;
                if (gap > 0.05f) user.Motor.Burst(aim * Mathf.Min(gap / 0.12f, 16f), 0.12f);
                reach = Mathf.Max(range, to.magnitude + 0.2f);
            }
            else user.Motor.AddImpulse(aim * 2.5f);

            // the combo: 0 cut, 1 back-cut, 2 finisher
            int step = Time.time < user.ComboUntil ? (user.ComboStep + 1) % 3 : 0;
            user.ComboStep = step;
            user.ComboUntil = Time.time + 0.9f;
            bool finisher = step == 2;
            float dmg = damage * (finisher ? 1.6f : step == 1 ? 1.1f : 1f);
            float kb = knockback * (finisher ? 2.4f : 1f);
            float arcNow = finisher ? Mathf.Max(arc, 170f) : arc;
            if (finisher) { user.ExtraCooldown = 0.35f; user.ComboUntil = 0f; }

            bool heavy = damage >= 24f || finisher;
            user.Anim.PlayOneShot(CharacterPose.Attack, heavy ? 0.4f : 0.3f);
            var color = user.Team == Team.Ninja ? new Color(0.78f, 0.86f, 1f, 0.95f) : new Color(1f, 0.82f, 0.62f, 0.95f);
            CombatFx.Slash(user, aim, finisher ? range * 1.3f : range, color, heavy, step == 1);
            user.Match.PlayNear(heavy ? Sfx.SwingHeavy : Sfx.Swing, user.transform.position);
            if (finisher) CombatFx.Slash(user, aim, range * 1.1f, new Color(1f, 1f, 1f, 0.8f), false, true);
            user.LastAttackAt = Time.time;

            bool hitLocal = false;
            foreach (var enemy in user.Match.Fighters)
            {
                if (enemy.Team == user.Team || enemy.IsDown) continue;
                var d = Flat(enemy.transform.position - user.transform.position);
                if (d.magnitude <= reach && Vector3.Angle(aim, d) <= arcNow * 0.5f)
                    if (enemy.TakeHit(user, dmg, aim * kb, user.CurrentSlot, false) && finisher)
                    {
                        enemy.Stun(0.35f);
                        hitLocal |= enemy.IsLocal || user.IsLocal;
                    }
            }
            if (hitLocal) user.Match.HitStop(0.07f);
            var cage = user.Match.Cage;
            if (cageDamage > 0 && cage.Intact && cage.DistanceFrom(user.transform.position) <= range)
            {
                cage.Damage(cageDamage, user);
                user.Match.PlayNear(Sfx.CageHit, cage.transform.position);
                CombatFx.Hit(user.Chest + aim * 0.9f, new Color(0.7f, 0.92f, 1f), 0.6f);
            }
            return true;
        }

        public override float BotDesire(Fighter user, Fighter target, float distance) => distance <= range + lunge * 0.6f ? 1f : 0f;
    }
}

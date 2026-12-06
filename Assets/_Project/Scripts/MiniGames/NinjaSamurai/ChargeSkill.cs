using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Rush forward (toward an enemy close to the aim), unflinching, and bowl over everyone in the
    /// way: they're hit, stunned, and a crown carrier drops the crown. The rush ends in a stamp
    /// that jolts anyone close by.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Charge Skill", fileName = "Charge")]
    public sealed class ChargeSkill : SkillDefinition
    {
        public float speed = 13f;
        public float duration = 0.45f;
        public float damage = 22f;
        public float knockback = 9f;
        [Tooltip("Stun dealt to anyone the rush runs into.")]
        public float stun = 0.6f;
        [Header("Stamp at the end")]
        public float slamRadius = 2.4f;
        public float slamDamage = 10f;
        public float slamStun = 0.3f;

        protected override IconKind DefaultIcon => IconKind.Play;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            aim = Flat(aim).normalized;
            var target = user.FindTarget(aim, speed * duration + 1f, 30f);
            if (target != null) aim = Flat(target.transform.position - user.transform.position).normalized;
            user.Motor.FaceNow(aim);
            user.Motor.Burst(aim * speed, duration);
            user.ArmorUntil = Mathf.Max(user.ArmorUntil, Time.time + duration + 0.1f);
            user.StartCharge(duration, damage, knockback, user.CurrentSlot, stun);
            user.Match.PlayNear(Sfx.Charge, user.transform.position);
            user.TrailUntil = Time.time + duration;
            user.Anim.AttackStep = 3;   // the charge: blade held low and forward
            user.Anim.PlayOneShot(CharacterPose.Attack, duration);
            user.LastAttackAt = Time.time;
            CombatFx.FloorRing(user.transform.position, 1.2f, new Color(1f, 0.6f, 0.45f, 0.8f), 0.35f);
            if (slamRadius > 0f) user.StartCoroutine(Stamp(user, user.CurrentSlot));
            return true;
        }

        System.Collections.IEnumerator Stamp(Fighter user, int slot)
        {
            yield return new WaitForSeconds(duration);
            if (user == null || user.IsDown || !user.Match.Playing) yield break;
            var at = user.transform.position;
            CombatFx.Shockwave(at, slamRadius, new Color(1f, 0.62f, 0.4f, 0.9f));
            user.Match.PlayNear(Sfx.HitHeavy, at, 0.8f);
            bool local = user.IsLocal;
            foreach (var e in user.Match.Fighters)
            {
                if (e.Team == user.Team || e.IsDown) continue;
                var d = Flat(e.transform.position - at);
                if (d.magnitude > slamRadius) continue;
                if (e.TakeHit(user, slamDamage, d.normalized * 5f, slot, false)) e.Stun(slamStun);
                local |= e.IsLocal;
            }
            if (local) user.Match.Shake(0.2f);
        }

        /// <summary>Bots rush a fleeing crown carrier hard, anyone else in mid range now and then.</summary>
        public override float BotDesire(Fighter user, Fighter target, float distance)
        {
            if (target.CarryingCrown && distance > 1.5f && distance < speed * duration + 0.8f) return 0.9f;
            return distance > 2.5f && distance < 7f ? 0.4f : 0f;
        }
    }
}

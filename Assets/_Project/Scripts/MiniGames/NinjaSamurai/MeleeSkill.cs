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
    /// A heavy blade (samurai) plants its feet for the finisher: a short, telegraphed wind-up in
    /// which it can't be knocked about, then a sweeping cleave. After a perfect parry the next
    /// swing is a riposte: an instant heavy counter-cut.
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

        [Header("Finisher (third swing)")]
        [Tooltip("Damage multiplier of the third swing.")]
        public float finisherMultiplier = 1.6f;
        [Tooltip("Arc of the third swing (a cleave when wide).")]
        [Range(10, 360)] public float finisherArc = 170f;
        [Tooltip("Stagger the third swing deals.")]
        public float finisherStun = 0.35f;
        [Tooltip("Seconds planted before the third swing lands (0 = instant). While winding up the user can't be knocked back or stunned.")]
        public float finisherWindup;
        [Tooltip("Damage multiplier of a riposte (the swing after a perfect parry).")]
        public float riposteMultiplier = 2f;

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

            // the combo: 0 cut, 1 back-cut, 2 finisher; a riposte comes out as an instant finisher
            bool riposte = Time.time < user.RiposteUntil;
            int step = riposte ? 2 : Time.time < user.ComboUntil ? (user.ComboStep + 1) % 3 : 0;
            user.ComboStep = step;
            user.ComboUntil = Time.time + 0.9f;
            bool finisher = step == 2;
            if (finisher) { user.ExtraCooldown = riposte ? 0.1f : 0.35f + finisherWindup; user.ComboUntil = 0f; }
            user.LastAttackAt = Time.time;

            if (riposte)
            {
                user.RiposteUntil = 0f;
                WorldUI.Instance.Pop(user.transform, Vector3.up * (user.Visual.TotalHeight + 0.15f), "RIPOSTE!", UiKit.GoldColor, 30, 0.8f);
                Swing(user, aim, reach, step, riposteMultiplier * finisherMultiplier, true, user.CurrentSlot);
            }
            else if (finisher && finisherWindup > 0f) user.StartCoroutine(WindUp(user, aim, reach, step, user.CurrentSlot));
            else Swing(user, aim, reach, step, finisher ? finisherMultiplier : step == 1 ? 1.1f : 1f, false, user.CurrentSlot);
            return true;
        }

        /// <summary>The heavy finisher: plant the feet (unflinching), show where it will land, then cleave.</summary>
        System.Collections.IEnumerator WindUp(Fighter user, Vector3 aim, float reach, int step, int slot)
        {
            user.Stance(finisherWindup);
            user.ArmorUntil = Mathf.Max(user.ArmorUntil, Time.time + finisherWindup + 0.15f);
            user.Anim.PlayOneShot(CharacterPose.Block, finisherWindup);   // blade drawn back
            CombatFx.Telegraph(user.transform.position, aim, reach + 0.3f, finisherArc, new Color(1f, 0.55f, 0.35f, 0.75f), finisherWindup);
            user.Match.PlayNear(Sfx.Clang, user.transform.position, 0.3f);
            yield return new WaitForSeconds(finisherWindup);
            if (user == null || user.IsDown || !user.Match.Playing) yield break;
            // re-aim at whoever is still in front: a committed swing, but not a blind one
            var target = user.FindTarget(aim, reach + 0.6f, 60f);
            if (target != null)
            {
                var to = Flat(target.transform.position - user.transform.position);
                aim = to.normalized;
                reach = Mathf.Max(reach, Mathf.Min(to.magnitude + 0.2f, range + lunge));
            }
            user.Motor.FaceNow(aim);
            user.Motor.AddImpulse(aim * 4f);
            Swing(user, aim, reach, step, finisherMultiplier, false, slot);
        }

        void Swing(Fighter user, Vector3 aim, float reach, int step, float mult, bool riposte, int slot)
        {
            user.LastAttackAt = Time.time;
            bool finisher = step == 2;
            float dmg = damage * mult;
            float kb = knockback * (finisher ? 2.4f : 1f);
            float arcNow = finisher ? Mathf.Max(arc, finisherArc) : arc;
            bool heavy = damage >= 20f || finisher;
            user.Anim.AttackStep = step;   // cut, back-cut, the leaping finisher
            user.Anim.PlayOneShot(CharacterPose.Attack, finisher ? 0.45f : heavy ? 0.4f : 0.3f);
            var color = riposte ? new Color(1f, 0.9f, 0.45f, 1f) : user.Team == Team.Ninja ? new Color(0.78f, 0.86f, 1f, 0.95f) : new Color(1f, 0.82f, 0.62f, 0.95f);
            CombatFx.Slash(user, aim, finisher ? range * (finisherArc > 200f ? 1.5f : 1.3f) : range, color, heavy, step == 1);
            user.Match.PlayNear(heavy ? Sfx.SwingHeavy : Sfx.Swing, user.transform.position);
            if (finisher) CombatFx.Slash(user, aim, range * 1.1f, new Color(1f, 1f, 1f, 0.8f), false, true);
            if (finisher && finisherArc > 200f)
            {
                // a cleave: a second crescent the other way and a ring at the feet
                CombatFx.Slash(user, -aim, range * 1.2f, new Color(color.r, color.g, color.b, 0.6f), true, true);
                CombatFx.FloorRing(user.transform.position, reach, new Color(1f, 0.7f, 0.45f, 0.7f), 0.3f);
            }

            bool hitLocal = false, any = false;
            foreach (var enemy in user.Match.Fighters)
            {
                if (enemy.Team == user.Team || enemy.IsDown) continue;
                var d = Flat(enemy.transform.position - user.transform.position);
                if (d.magnitude <= reach && Vector3.Angle(aim, d) <= arcNow * 0.5f)
                    if (enemy.TakeHit(user, dmg, (finisherArc > 200f && finisher ? d.normalized : aim) * kb, slot, false))
                    {
                        any = true;
                        if (finisher)
                        {
                            enemy.Stun(riposte ? finisherStun + 0.4f : finisherStun);
                            hitLocal |= enemy.IsLocal || user.IsLocal;
                        }
                    }
            }
            if (hitLocal) user.Match.HitStop(riposte ? 0.1f : 0.07f);
            if (any && finisher && finisherWindup > 0f && (user.IsLocal || hitLocal)) user.Match.Shake(0.2f);
            var cage = user.Match.Cage;
            if (cageDamage > 0 && cage.Intact && cage.DistanceFrom(user.transform.position) <= range)
            {
                cage.Damage(cageDamage, user);
                user.Match.PlayNear(Sfx.CageHit, cage.transform.position);
                CombatFx.Hit(user.Chest + aim * 0.9f, new Color(0.7f, 0.92f, 1f), 0.6f);
            }
        }

        /// <summary>Bots swing at anyone in reach, but not into a raised guard that faces them.</summary>
        public override float BotDesire(Fighter user, Fighter target, float distance)
        {
            if (distance > range + lunge * 0.6f) return 0f;
            bool guardUp = target.IsBlocking && Vector3.Dot(target.transform.forward, Flat(user.transform.position - target.transform.position)) > 0f;
            return guardUp ? 0f : 1f;
        }
    }
}

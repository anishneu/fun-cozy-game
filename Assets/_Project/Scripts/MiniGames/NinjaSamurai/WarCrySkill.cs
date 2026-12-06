using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// A war cry (kiai) that turns a fight. Allies nearby are healed, hurried and steeled (they
    /// take less damage for a while, with a golden glow); enemies nearby are shaken (slowed) and
    /// revealed: smoke and bushes don't hide them until it fades.
    /// </summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/War Cry Skill", fileName = "WarCry")]
    public sealed class WarCrySkill : SkillDefinition
    {
        public float radius = 8f;
        public float speedBoost = 1.3f;
        public float duration = 4f;
        public float heal = 25f;
        [Header("Resolve (allies)")]
        [Tooltip("Damage allies take is multiplied by this while steeled.")]
        public float damageTaken = 0.7f;
        public float resolveSeconds = 5f;
        [Header("Shaken (enemies)")]
        public float enemySlow = 0.7f;
        public float slowSeconds = 2f;
        [Tooltip("Seconds enemies can't hide in smoke or bushes.")]
        public float revealSeconds = 4f;

        protected override IconKind DefaultIcon => IconKind.Star;

        public override bool Activate(Fighter user, Vector3 aim)
        {
            user.Anim.PlayOneShot(CharacterPose.Cheer, 0.8f);
            int revealed = 0;
            foreach (var f in user.Match.Fighters)
            {
                if (f.IsDown) continue;
                if (Flat(f.transform.position - user.transform.position).magnitude > radius) continue;
                if (f.Team == user.Team)
                {
                    f.SpeedBuff(speedBoost, duration);
                    f.Heal(heal);
                    f.ResistMult = damageTaken;
                    f.ResistUntil = Time.time + resolveSeconds;
                }
                else
                {
                    bool wasHidden = f.Hidden;
                    f.Slow(enemySlow, slowSeconds);
                    f.RevealedUntil = Time.time + revealSeconds;
                    if (wasHidden) revealed++;
                    WorldUI.Instance.Pop(f.transform, Vector3.up * (f.Visual.TotalHeight + 0.15f), wasHidden ? "Revealed!" : "Shaken", new Color(1f, 0.55f, 0.4f), 24, 0.8f);
                }
            }
            CombatFx.Shockwave(user.transform.position, radius, new Color(1f, 0.82f, 0.4f, 0.9f));
            CombatFx.FloorRing(user.transform.position, radius * 1.05f, new Color(1f, 0.45f, 0.35f, 0.6f), 0.8f);
            user.Match.PlayNear(Sfx.WarCry, user.transform.position);
            if (user.Match.DistanceToLocal(user.transform.position) < radius) user.Match.Shake(0.15f);
            if (user.IsLocal) Toasts.Show(revealed > 0 ? $"War cry! {revealed} hidden enem{(revealed == 1 ? "y" : "ies")} revealed." : "War cry! Allies steeled, enemies shaken.");
            return true;
        }

        /// <summary>Bots shout to flush ninjas out of hiding, into a crowd, or when a friend is hurting.</summary>
        public override float BotDesire(Fighter user, Fighter target, float distance)
        {
            int enemies = 0, hidden = 0;
            bool allyHurt = false;
            foreach (var f in user.Match.Fighters)
            {
                if (f.IsDown || Flat(f.transform.position - user.transform.position).magnitude > radius) continue;
                if (f.Team != user.Team) { enemies++; if (f.InSmoke || f.InBush) hidden++; }
                else if (f.Hp < f.MaxHp * 0.5f) allyHurt = true;
            }
            if (hidden > 0) return 0.8f;
            if (enemies >= 2 || target.CarryingCrown) return 0.6f;
            if (allyHurt && enemies > 0) return 0.5f;
            return distance < 6f ? 0.1f : 0f;
        }
    }
}

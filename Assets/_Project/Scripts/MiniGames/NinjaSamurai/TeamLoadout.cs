using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>A team's stats + 4 skills. Edit Resources/Data/NinjaSamurai/NinjaLoadout / SamuraiLoadout.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Ninja vs Samurai/Team Loadout", fileName = "Loadout")]
    public sealed class TeamLoadout : ScriptableObject
    {
        public Team team;
        public string displayName;
        public float maxHp = 100f;
        public float moveSpeed = 5f;
        public float respawnSeconds = 5f;
        [Tooltip("Health per second that trickles back after a few seconds without being hit (not while carrying the crown).")]
        public float regenPerSecond = 4f;
        public Color teamColor = Color.white;
        public List<SkillDefinition> skills = new();

        public static TeamLoadout Load(Team team) =>
            DataLoader.Load($"Data/NinjaSamurai/{team}Loadout", () => CreateDefault(team));

        public static TeamLoadout CreateDefault(Team team)
        {
            var l = CreateInstance<TeamLoadout>();
            l.team = team;
            l.name = $"{team}Loadout (default)";
            if (team == Team.Ninja)
            {
                // fast, ranged, evasive: chip from range, dart in, get out
                l.displayName = "Ninjas";
                l.maxHp = 180f;
                l.moveSpeed = 4.2f;
                l.respawnSeconds = 4f;
                l.regenPerSecond = 6f;   // hit and run: they recover between skirmishes
                l.teamColor = new Color(0.45f, 0.55f, 0.95f);
                l.skills.Add(Make<MeleeSkill>("Strike", "Quick three-cut combo at the enemy in front (steps in to reach). Also cracks the glass cage.", 0.4f, s => { s.damage = 14f; s.range = 2f; s.arc = 120f; s.knockback = 3f; s.cageDamage = 1f; }));
                l.skills.Add(Make<ProjectileSkill>("Shuriken", "Throw a fan of 3 stars. Holds 3 throws; land 2 hits to get one back.", 0.35f, s => { s.damage = 11f; s.count = 3; s.spread = 14f; s.speed = 17f; s.maxRange = 16f; s.maxCharges = 3; s.hitsPerCharge = 2; }));
                l.skills.Add(Make<DashSkill>("Dash", "Burst far forward, untouchable. One use; land 3 hits to earn it back.", 0.6f, s => { s.speed = 26f; s.duration = 0.25f; s.maxCharges = 1; s.hitsPerCharge = 3; }));
                l.skills.Add(Make<SmokeBombSkill>("Smoke Bomb", "Hide in smoke. Bots can't see you inside.", 14f, s => { s.radius = 4.5f; s.duration = 6f; }));
            }
            else
            {
                // heavy, committed, unflinching: big telegraphed cuts, a counter, a rush, a shout
                l.displayName = "Samurai";
                l.maxHp = 190f;
                l.moveSpeed = 3.9f;
                l.respawnSeconds = 6f;
                l.regenPerSecond = 3f;   // tough, but slow to recover
                l.teamColor = new Color(0.95f, 0.4f, 0.35f);
                l.skills.Add(Make<MeleeSkill>("Slash", "Heavy katana combo. The third cut plants your feet (unflinching) and cleaves all around. After a perfect parry: an instant riposte.", 0.7f, s => { s.damage = 14f; s.range = 2.3f; s.arc = 140f; s.knockback = 6f; s.lunge = 1.2f; s.finisherMultiplier = 1.8f; s.finisherArc = 240f; s.finisherStun = 0.35f; s.finisherWindup = 0.22f; s.riposteMultiplier = 1.3f; }));
                l.skills.Add(Make<BlockSkill>("Parry", "Raise your guard. Time it as they strike to counter: they reel, your next Slash is a riposte, and stars fly back. Late, it still blocks.", 3f, s => { s.duration = 1f; s.perfectWindow = 0.3f; }));
                l.skills.Add(Make<ChargeSkill>("Bull Rush", "Rush unflinching and bowl over everyone in the way: they're stunned, a carrier drops the crown, and you stamp at the end. One use; land 3 hits to earn it back.", 1f, s => { s.damage = 18f; s.speed = 18f; s.duration = 0.4f; s.stun = 0.5f; s.slamRadius = 2.4f; s.slamDamage = 10f; s.slamStun = 0.3f; s.maxCharges = 1; s.hitsPerCharge = 3; }));
                l.skills.Add(Make<WarCrySkill>("War Cry", "Allies nearby: healed, faster, and take less damage. Enemies nearby: slowed, and smoke or bushes can't hide them.", 14f, s => { s.heal = 20f; s.speedBoost = 1.25f; s.damageTaken = 0.7f; s.resolveSeconds = 5f; s.enemySlow = 0.7f; s.slowSeconds = 2f; s.revealSeconds = 4f; }));
            }
            return l;
        }

        static T Make<T>(string name, string desc, float cooldown, System.Action<T> setup) where T : SkillDefinition
        {
            var s = CreateInstance<T>();
            s.name = name;
            s.displayName = name;
            s.description = desc;
            s.cooldown = cooldown;
            setup(s);
            return s;
        }
    }
}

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
                l.displayName = "Ninjas";
                l.maxHp = 90f;
                l.moveSpeed = 4.2f;
                l.respawnSeconds = 4f;
                l.teamColor = new Color(0.45f, 0.55f, 0.95f);
                l.skills.Add(Make<MeleeSkill>("Strike", "Quick slash at the enemy in front (steps in to reach). Also cracks the glass cage.", 0.4f, s => { s.damage = 16f; s.range = 2f; s.arc = 120f; s.knockback = 3f; s.cageDamage = 1f; }));
                l.skills.Add(Make<ProjectileSkill>("Shuriken", "Throw a fan of 3 stars. Holds 3 throws; land 2 hits to get one back.", 0.35f, s => { s.damage = 10f; s.count = 3; s.spread = 14f; s.speed = 17f; s.maxRange = 16f; s.maxCharges = 3; s.hitsPerCharge = 2; }));
                l.skills.Add(Make<DashSkill>("Dash", "Burst far forward, untouchable. One use; land 3 hits to earn it back.", 0.6f, s => { s.speed = 26f; s.duration = 0.25f; s.maxCharges = 1; s.hitsPerCharge = 3; }));
                l.skills.Add(Make<SmokeBombSkill>("Smoke Bomb", "Hide in smoke. Bots can't see you inside.", 14f, s => { s.radius = 4.5f; s.duration = 6f; }));
            }
            else
            {
                l.displayName = "Samurai";
                l.maxHp = 120f;
                l.moveSpeed = 3.8f;
                l.respawnSeconds = 6f;
                l.teamColor = new Color(0.95f, 0.4f, 0.35f);
                l.skills.Add(Make<MeleeSkill>("Slash", "Heavy katana swing at the enemy in front.", 0.7f, s => { s.damage = 24f; s.range = 2.3f; s.arc = 140f; s.knockback = 6f; s.lunge = 1.2f; }));
                l.skills.Add(Make<BlockSkill>("Block", "Guard: blocks hits from the front, bounces stars, and stuns anyone who strikes it.", 2.5f, s => { s.duration = 1.2f; }));
                l.skills.Add(Make<ChargeSkill>("Charge", "Rush and slam everyone in the way. One use; land 3 hits to earn it back.", 1f, s => { s.damage = 22f; s.speed = 18f; s.duration = 0.4f; s.maxCharges = 1; s.hitsPerCharge = 3; }));
                l.skills.Add(Make<WarCrySkill>("War Cry", "Speed up and heal nearby allies.", 16f, s => { s.heal = 15f; }));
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

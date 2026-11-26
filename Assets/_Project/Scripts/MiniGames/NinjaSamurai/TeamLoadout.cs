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
                l.moveSpeed = 5.7f;
                l.respawnSeconds = 4f;
                l.teamColor = new Color(0.45f, 0.55f, 0.95f);
                l.skills.Add(Make<MeleeSkill>("Strike", "Quick slash. Also cracks the glass cage.", 0.45f, s => { s.damage = 18f; s.range = 1.8f; s.cageDamage = 1f; }));
                l.skills.Add(Make<ProjectileSkill>("Shuriken", "Throw a star.", 2.2f, s => { s.damage = 14f; }));
                l.skills.Add(Make<DashSkill>("Dash", "Burst forward, briefly untouchable.", 3.5f, s => { s.speed = 15f; }));
                l.skills.Add(Make<SmokeBombSkill>("Smoke Bomb", "Hide in smoke. Bots can't see you inside.", 14f, s => { s.radius = 4.5f; s.duration = 6f; }));
            }
            else
            {
                l.displayName = "Samurai";
                l.maxHp = 120f;
                l.moveSpeed = 4.9f;
                l.respawnSeconds = 6f;
                l.teamColor = new Color(0.95f, 0.4f, 0.35f);
                l.skills.Add(Make<MeleeSkill>("Slash", "Heavy katana swing.", 0.9f, s => { s.damage = 26f; s.range = 2.2f; s.knockback = 6f; }));
                l.skills.Add(Make<BlockSkill>("Block", "Guard. Attackers who hit your guard get stunned.", 3f, s => { s.duration = 1.3f; }));
                l.skills.Add(Make<ChargeSkill>("Charge", "Rush forward and knock enemies away.", 7f, s => { s.damage = 22f; }));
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

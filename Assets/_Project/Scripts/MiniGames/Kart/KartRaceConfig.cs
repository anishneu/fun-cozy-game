using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>Race rules and kart tuning. Edit Resources/Data/Kart/RaceConfig.asset.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Kart/Race Config", fileName = "RaceConfig")]
    public sealed class KartRaceConfig : ScriptableObject
    {
        public const string ResourcePath = "Data/Kart/RaceConfig";

        [Min(1)] public int laps = 3;
        [Range(2, 8)] public int racers = 6;
        public float trackWidth = 13f;
        [Tooltip("Seconds the race keeps going after the player finishes.")]
        public float finishGrace = 15f;

        [Header("Kart")]
        public float maxSpeed = 24f;
        public float acceleration = 15f;
        public float steerRate = 100f;
        public float grip = 7f;

        [Header("AI")]
        public Vector2 aiSkill = new(0.9f, 1.0f);
        public float rubberBand = 0.07f;

        public static KartRaceConfig Instance => DataLoader.Load(ResourcePath, () =>
        {
            var c = CreateInstance<KartRaceConfig>();
            c.name = "RaceConfig (default)";
            return c;
        });
    }
}

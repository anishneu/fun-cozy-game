using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>Tunables for the drawing room. Edit Resources/Data/LobbyConfig.asset.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Lobby Config", fileName = "LobbyConfig")]
    public sealed class LobbyConfig : ScriptableObject
    {
        public const string ResourcePath = "Data/LobbyConfig";

        [Header("Friends coming and going")]
        public int maxFriends = 5;
        public int initialFriends = 3;
        [Tooltip("Seconds between knocks at the door (random in range).")]
        public Vector2 arrivalInterval = new(35f, 75f);
        [Tooltip("How long a friend hangs out before heading home (seconds).")]
        public Vector2 stayDuration = new(150f, 330f);
        [Range(0, 1)] public float leaveAfterGameChance = 0.4f;

        [Header("Drowsiness")]
        [Tooltip("Seconds of idling in the lobby before the player falls asleep.")]
        public float secondsUntilSleepy = 300f;
        public float sittingMultiplier = 1.6f;
        public float idleMultiplier = 1.2f;
        public float walkingMultiplier = 0.5f;
        [Range(0, 1)] public float yawnAt = 0.75f;
        [Tooltip("Seconds of sleep that fully restore energy.")]
        public float sleepRecoverSeconds = 20f;

        [Header("Interaction")]
        public float interactRadius = 1.35f;

        public static LobbyConfig Instance => DataLoader.Load(ResourcePath, () =>
        {
            var c = CreateInstance<LobbyConfig>();
            c.name = "LobbyConfig (default)";
            return c;
        });
    }
}

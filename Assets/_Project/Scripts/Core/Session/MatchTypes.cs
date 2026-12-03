using System;
using System.Collections.Generic;

namespace CozyGame.Core
{
    public enum MiniGame { Kart, NinjaSamurai }

    public enum Team { None, Ninja, Samurai }

    /// <summary>The games' names and taglines, as players see them.</summary>
    public static class GameInfo
    {
        public static string Title(MiniGame g) => g == MiniGame.Kart ? "Alpine Racing" : "Covet the Crown";
        public static string Tagline(MiniGame g) => g == MiniGame.Kart
            ? "Three laps along the coast. Drift, boost and bump your way to first."
            : "Ninjas break the cage and run off with the crown. Samurai guard it until time runs out.";
    }

    /// <summary>Someone taking part in a mini-game: the local player, an NPC friend, or a bot.</summary>
    [Serializable]
    public sealed class Participant
    {
        public string id;
        public string displayName;
        public CharacterAppearance appearance;
        public bool isLocal;
        public bool isFriend;
        public Team team;

        public static Participant FromProfile(PlayerProfile p) => new()
        {
            id = p != null ? p.playerId : "local",
            displayName = p != null ? p.displayName : "You",
            appearance = p != null ? p.appearance.Clone() : new CharacterAppearance(),
            isLocal = true,
        };
    }

    /// <summary>Payload sent from the lobby TV to a mini-game scene.</summary>
    public sealed class MatchRequest
    {
        public MiniGame game;
        public Team localTeam = Team.Ninja;
        /// <summary>Go straight into the match without the game's menu ("Play again").</summary>
        public bool skipMenu;
        /// <summary>The last match's result (the lobby gets it when you head home from the game's menu).</summary>
        public MatchResult lastResult;
        public readonly List<Participant> participants = new();
    }

    /// <summary>One row on the results screen.</summary>
    public sealed class ResultRow
    {
        public int rank;
        public string name;
        public string detail;
        public bool isLocal;
        public CharacterAppearance appearance;
        public Team team;
    }

    /// <summary>Payload sent from a mini-game's results screen back to the lobby.</summary>
    public sealed class MatchResult
    {
        public MiniGame game;
        public string headline;
        public string subtitle;
        public bool localWon;
        public readonly List<string> lines = new();
        public readonly List<ResultRow> rows = new();
        public readonly List<string> friendIds = new();
    }

    /// <summary>Dev switches (set by the smoke runner).</summary>
    public static class DevFlags
    {
        /// <summary>When true, the local player in mini-games is driven by AI.</summary>
        public static bool Autopilot;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Autopilot = false;
    }
}

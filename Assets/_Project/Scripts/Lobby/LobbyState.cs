using System.Collections.Generic;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Lobby memory that survives trips to the mini-games: who is over, how long they'll
    /// stay, and how sleepy the player is. Registered as a service the first time the lobby loads.
    /// </summary>
    public sealed class LobbyState
    {
        public sealed class PresentFriend
        {
            public string friendId;
            public float stayRemaining;
            public bool hasCoffee;
            public bool invited = true;
        }

        public bool initialized;
        public float drowsiness;
        public float nextArrivalIn = -1f;
        public int weather;
        public float weatherNextIn = -1f;
        public UnityEngine.Vector3 catPosition = new(-2.3f, 0f, 0.1f);
        public readonly List<PresentFriend> present = new();
        public readonly List<string> lastMatchFriendIds = new();
    }
}

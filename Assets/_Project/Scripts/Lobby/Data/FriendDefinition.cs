using System;
using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>One NPC friend: look, personality, favorite spot and their own lines.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Friend", fileName = "Friend")]
    public sealed class FriendDefinition : ScriptableObject
    {
        [Serializable]
        public sealed class TopicLines
        {
            public DialogueTopic topic;
            public List<string> lines = new();
        }

        public string id;
        public string displayName;
        [TextArea(2, 4)] public string personality;
        public CharacterAppearance appearance = new();
        [Range(0, 1)] public float chattiness = 0.5f;
        public SpotKind favoriteSpot = SpotKind.Seat;
        [Tooltip("Art-style version; older assets are upgraded by Cozy Central > Setup.")]
        public int styleVersion;
        public List<TopicLines> lines = new();

        public List<string> LinesFor(DialogueTopic topic) => lines.Find(l => l.topic == topic)?.lines;
    }
}

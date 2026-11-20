using System;
using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>The pool of friends who might drop by. Edit Resources/Data/FriendRoster.asset.</summary>
    [CreateAssetMenu(menuName = "Cozy Game/Friend Roster", fileName = "FriendRoster")]
    public sealed class FriendRoster : ScriptableObject
    {
        public const string ResourcePath = "Data/FriendRoster";

        public List<FriendDefinition> friends = new();

        public static FriendRoster Instance => DataLoader.Load(ResourcePath, CreateDefault);

        public FriendDefinition Get(string id) => friends.Find(f => f != null && f.id == id);

        public static FriendRoster CreateDefault()
        {
            var r = CreateInstance<FriendRoster>();
            r.name = "FriendRoster (default)";
            r.friends = CreateDefaultFriends();
            return r;
        }

        public static List<FriendDefinition> CreateDefaultFriends()
        {
            Color H(int rgb) => CharacterOptions.Hex(rgb);
            return new List<FriendDefinition>
            {
                Make("mika", "Mika", "Bubbly barista who can't stop talking about coffee.", 0.8f, SpotKind.Coffee,
                    new CharacterAppearance { bodyId = "body_regular", hairId = "hair_bob", skinTone = H(0xEDC0A0), hairColor = H(0xE58FB1), topColor = H(0xF2D16B), bottomColor = H(0x4C5D9C), accentColor = H(0xF4EDE1) },
                    (DialogueTopic.Greeting, new[] { "Who wants coffee? Me. I want coffee.", "Hiii {player}!" }),
                    (DialogueTopic.SmallTalk, new[] { "I tried a new bean today. Life-changing.", "Have you ever had coffee with cinnamon?" })),
                Make("theo", "Theo", "Sleepy gamer. Always near the TV, always yawning.", 0.4f, SpotKind.TvCushion,
                    new CharacterAppearance { bodyId = "body_tall", hairId = "hair_spiky", skinTone = H(0xB97A52), hairColor = H(0x2B1D16), topColor = H(0x4E9A84), bottomColor = H(0x3A3A44), accentColor = H(0xD96C55) },
                    (DialogueTopic.Greeting, new[] { "Yo. Is the TV free?", "Hey {player}. Game night?" }),
                    (DialogueTopic.SmallTalk, new[] { "I stayed up way too late again.", "One more round, then sleep. Probably." })),
                Make("juno", "Juno", "Quiet bookworm who loves the window seat.", 0.35f, SpotKind.Window,
                    new CharacterAppearance { bodyId = "body_regular", hairId = "hair_long", skinTone = H(0x8D5A3B), hairColor = H(0x2B1D16), topColor = H(0x8CC084), bottomColor = H(0x8A7A6D), accentColor = H(0xF0A35E) },
                    (DialogueTopic.Greeting, new[] { "Hi. I brought a book, hope that's okay.", "Hello, {player}." }),
                    (DialogueTopic.SmallTalk, new[] { "I'm reading about lighthouses. Did you know they're all different?", "The light in here is perfect." })),
                Make("pip", "Pip", "Tiny bundle of energy. Wants to play EVERYTHING.", 0.9f, SpotKind.Seat,
                    new CharacterAppearance { bodyId = "body_small", hairId = "hair_bun", skinTone = H(0xF6D7C3), hairColor = H(0xD9572F), topColor = H(0x6BA8D9), bottomColor = H(0xF2D16B), accentColor = H(0xE597B2) },
                    (DialogueTopic.Greeting, new[] { "I'M HERE! Let's play something!", "{player}! {player}! Hi!" }),
                    (DialogueTopic.SmallTalk, new[] { "Race me. Right now. Please?", "I bet I can beat everyone at kart." })),
                Make("rosa", "Rosa", "Laid-back artist with a dry sense of humour.", 0.55f, SpotKind.Seat,
                    new CharacterAppearance { bodyId = "body_tall", hairId = "hair_short", skinTone = H(0xD9A07A), hairColor = H(0x9A6236), topColor = H(0x9C7BC9), bottomColor = H(0x3A3A44), accentColor = H(0xF2D16B) },
                    (DialogueTopic.Greeting, new[] { "Evening, everyone.", "Hey {player}. Nice room. Needs more plants." }),
                    (DialogueTopic.SmallTalk, new[] { "I'm painting this sofa one day.", "Your rug and my sweater match. Fate." })),
                Make("kai", "Kai", "Warm, round and the best hugger in town.", 0.65f, SpotKind.Seat,
                    new CharacterAppearance { bodyId = "body_round", hairId = "hair_short", skinTone = H(0x5E3B28), hairColor = H(0x2B1D16), topColor = H(0xD96C55), bottomColor = H(0x4C5D9C), accentColor = H(0x8CC084) },
                    (DialogueTopic.Greeting, new[] { "Group hug? Group hug.", "Hey hey {player}! Missed you." }),
                    (DialogueTopic.SmallTalk, new[] { "I made soup earlier. It was fine.", "This is my favourite place in the whole world." })),
            };
        }

        static FriendDefinition Make(string id, string name, string personality, float chattiness, SpotKind fav,
            CharacterAppearance look, params (DialogueTopic topic, string[] lines)[] lines)
        {
            var f = CreateInstance<FriendDefinition>();
            f.name = name;
            f.id = id;
            f.displayName = name;
            f.personality = personality;
            f.chattiness = chattiness;
            f.favoriteSpot = fav;
            f.appearance = look;
            foreach (var (topic, l) in lines)
                f.lines.Add(new FriendDefinition.TopicLines { topic = topic, lines = new List<string>(l) });
            ApplyStyle(f);
            return f;
        }

        public const int StyleVersion = 4;

        /// <summary>Each default friend's distinct look (faces, hair, outfits).</summary>
        public static void ApplyStyle(FriendDefinition f)
        {
            var a = f.appearance;
            switch (f.id)
            {
                case "mika": a.hairId = "hair_bob"; a.eyeStyle = "Round"; a.mouthStyle = "Grin"; a.faceExtra = "None"; a.topStyle = "Hoodie"; a.bottomStyle = "Skirt"; a.topColor = CharacterOptions.Hex(0xF4B8C8); a.accentColor = CharacterOptions.Hex(0xFFF0D8); a.eyeColor = CharacterOptions.Hex(0x7A4A3A); break;
                case "theo": a.hairId = "hair_spiky"; a.eyeStyle = "Sleepy"; a.mouthStyle = "Calm"; a.faceExtra = "None"; a.topStyle = "Onesie"; a.bottomStyle = "Jeans"; a.topColor = CharacterOptions.Hex(0xE6A062); a.accentColor = CharacterOptions.Hex(0xFFF2E0); a.eyeColor = CharacterOptions.Hex(0x5A3A28); break;
                case "juno": a.hairId = "hair_wavy"; a.eyeStyle = "Almond"; a.mouthStyle = "Calm"; a.faceExtra = "Glasses"; a.topStyle = "Cardigan"; a.bottomStyle = "Skirt"; a.eyeColor = CharacterOptions.Hex(0x4E8A5A); break;
                case "pip": a.hairId = "hair_ponytail"; a.eyeStyle = "Round"; a.mouthStyle = "Grin"; a.faceExtra = "Freckles"; a.topStyle = "Tee"; a.bottomStyle = "Cargo"; a.eyeColor = CharacterOptions.Hex(0x4C78B8); break;
                case "rosa": a.hairId = "hair_sidepart"; a.eyeStyle = "Almond"; a.mouthStyle = "Smile"; a.faceExtra = "None"; a.topStyle = "Jacket"; a.bottomStyle = "Cargo"; a.topColor = CharacterOptions.Hex(0xE8C7A0); a.accentColor = CharacterOptions.Hex(0x8FB59A); a.bottomColor = CharacterOptions.Hex(0x5A5068); a.eyeColor = CharacterOptions.Hex(0x8A6A3A); break;
                case "kai": a.hairId = "hair_curly"; a.eyeStyle = "Round"; a.mouthStyle = "Smile"; a.faceExtra = "Glasses"; a.topStyle = "Onesie"; a.bottomStyle = "Jeans"; a.topColor = CharacterOptions.Hex(0x9AA6C8); a.accentColor = CharacterOptions.Hex(0xF2F2F6); a.eyeColor = CharacterOptions.Hex(0x3A4A6A); break;
            }
            f.styleVersion = StyleVersion;
        }
    }
}

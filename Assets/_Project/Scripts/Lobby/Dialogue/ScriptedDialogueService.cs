using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Picks lines from the friend's own list for the topic, else from a shared pool.
    /// "{player}" in a line is replaced with the listener's name.
    /// </summary>
    public sealed class ScriptedDialogueService : IDialogueService
    {
        static readonly Dictionary<DialogueTopic, string[]> Generic = new()
        {
            [DialogueTopic.Greeting] = new[] { "Hey hey!", "Knock knock! It's me!", "Hi {player}! Smells like coffee in here.", "I brought snacks!" },
            [DialogueTopic.SmallTalk] = new[] { "How's your week going, {player}?", "This sofa is way too comfy.", "We should do a game night every night.", "Did you water your plants?", "I love this room. It's so warm." },
            [DialogueTopic.Chat] = new[] { "Did you see that last episode?", "Pass me a cushion?", "Ha! No way.", "I'm never moving from this spot.", "Is it just me or is it really cozy today?" },
            [DialogueTopic.Coffee] = new[] { "Coffee time!", "One more cup can't hurt.", "Mmm, perfect brew." },
            [DialogueTopic.Tv] = new[] { "Ooh, this show again!", "Turn it up a bit?", "Who's winning?" },
            [DialogueTopic.Window] = new[] { "Looks lovely outside.", "Is that rain coming?", "I could watch the sky all day." },
            [DialogueTopic.Goodbye] = new[] { "I should head home. Bye!", "That was fun, see you soon!", "Gotta go, night night!" },
            [DialogueTopic.InviteAccepted] = new[] { "Count me in!", "Oh, I'm SO in.", "Let's go!" },
            [DialogueTopic.Yield] = new[] { "Oh! Sure, all yours.", "Scooting over!", "Take my spot, no problem." },
            [DialogueTopic.PlayerSleeping] = new[] { "Shh... {player} fell asleep.", "Aww, look at {player} snoozing.", "Someone get {player} a blanket." },
            [DialogueTopic.WakeUp] = new[] { "Morning, sleepyhead!", "Welcome back, {player}!", "Nice nap?" },
            [DialogueTopic.AfterWin] = new[] { "That was amazing!", "GG! Rematch later?", "We crushed it!" },
            [DialogueTopic.AfterLoss] = new[] { "Next time for sure.", "Phew, that was intense.", "I demand a rematch!" },
            [DialogueTopic.Emote] = new[] { "Haha!", "Woo!", "*waves back*" },
            [DialogueTopic.Cat] = new[] { "Aww, hi Toast!", "Who's a fluffy baby?", "Toast stole my seat again.", "That cat has the best life." },
        };

        static readonly Dictionary<string, string[]> WeatherLines = new()
        {
            ["Sunny"] = new[] { "Ooh, the sun's out!", "Look at that sunbeam.", "Perfect day for a walk. Or a nap.", "Toast is going to love this sunshine." },
            ["Rainy"] = new[] { "Is that rain? So cozy.", "I love the sound of rain.", "Good thing we're inside!", "Rainy days are tea days." },
            ["Windy"] = new[] { "Whoa, it's so windy!", "The curtains are dancing!", "Leaves everywhere!", "Hold onto your hats!" },
            ["Snowy"] = new[] { "It's snowing!!", "Look, snow on the windowsill!", "Hot cocoa weather.", "Everything looks so soft outside." },
        };

        readonly Dictionary<string, string> _lastLine = new();

        public Task<string> GetLineAsync(DialogueRequest request, CancellationToken ct = default)
        {
            List<string> pool = request.friend != null ? request.friend.LinesFor(request.topic) : null;
            if (request.topic == DialogueTopic.Weather && request.situation != null && WeatherLines.TryGetValue(request.situation, out var wl))
                pool = new List<string>(wl);
            if (pool == null || pool.Count == 0)
                pool = Generic.TryGetValue(request.topic, out var g) ? new List<string>(g) : new List<string> { "..." };

            string key = (request.speakerName ?? "") + request.topic;
            string line = pool[Random.Range(0, pool.Count)];
            if (pool.Count > 1 && _lastLine.TryGetValue(key, out var last) && last == line)
                line = pool[(pool.IndexOf(line) + 1) % pool.Count];
            _lastLine[key] = line;

            return Task.FromResult(line.Replace("{player}", string.IsNullOrEmpty(request.listenerName) ? "friend" : request.listenerName));
        }
    }
}

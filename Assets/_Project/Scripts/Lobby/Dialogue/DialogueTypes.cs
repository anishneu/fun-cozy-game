using System.Threading;
using System.Threading.Tasks;

namespace CozyGame.Lobby
{
    public enum DialogueTopic
    {
        Greeting, SmallTalk, Chat, Coffee, Tv, Window, Goodbye, InviteAccepted, Yield,
        PlayerSleeping, WakeUp, AfterWin, AfterLoss, Emote, Weather, Cat
    }

    /// <summary>Everything a dialogue provider might need to write one line.</summary>
    public sealed class DialogueRequest
    {
        public FriendDefinition friend;
        public string speakerName;
        public string listenerName;
        public DialogueTopic topic;
        /// <summary>Short description of what's going on, e.g. "sitting on the sofa watching TV".</summary>
        public string situation;
    }

    /// <summary>
    /// Swap point for NPC dialogue. ScriptedDialogueService ships first. An LLM-backed service
    /// can implement this later (call your own backend proxy, never put API keys in the client)
    /// and register itself with Services.Register&lt;IDialogueService&gt;(...).
    /// </summary>
    public interface IDialogueService
    {
        Task<string> GetLineAsync(DialogueRequest request, CancellationToken ct = default);
    }
}

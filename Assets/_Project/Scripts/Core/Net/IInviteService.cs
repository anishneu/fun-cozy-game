using System.Threading.Tasks;
using UnityEngine;

namespace CozyGame.Core
{
    public readonly struct InviteResult
    {
        public readonly bool Success;
        public readonly string Code;
        public readonly string Message;

        public InviteResult(bool success, string code, string message)
        {
            Success = success;
            Code = code;
            Message = message;
        }
    }

    /// <summary>
    /// The front door's invite mechanic. The offline version is used until Phase 5 swaps in a
    /// Unity Relay/Multiplayer Services implementation (same interface).
    /// </summary>
    public interface IInviteService
    {
        bool IsOnline { get; }
        Task<InviteResult> CreateInviteAsync();
        Task<InviteResult> JoinAsync(string code);
    }

    public sealed class OfflineInviteService : IInviteService
    {
        public bool IsOnline => false;

        public Task<InviteResult> CreateInviteAsync()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var code = new char[6];
            for (int i = 0; i < code.Length; i++) code[i] = chars[Random.Range(0, chars.Length)];
            return Task.FromResult(new InviteResult(true, new string(code),
                "Online play isn't switched on yet, so this code is only a preview. See README > Phase 5."));
        }

        public Task<InviteResult> JoinAsync(string code) =>
            Task.FromResult(new InviteResult(false, code,
                "Joining needs online play (Phase 5). Until then, use \"Call a friend over\"."));
    }
}

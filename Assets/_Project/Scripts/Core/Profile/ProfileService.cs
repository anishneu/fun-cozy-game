using System;

namespace CozyGame.Core
{
    public sealed class ProfileService
    {
        const string SaveKey = "profile";

        readonly ISaveSystem _save;

        public PlayerProfile Current { get; private set; }
        public bool HasProfile => Current != null;

        /// <summary>Fires on save or delete. The argument is null after a delete.</summary>
        public event Action<PlayerProfile> ProfileChanged;

        public ProfileService(ISaveSystem save) => _save = save;

        public void Load()
        {
            Current = _save.TryLoad<PlayerProfile>(SaveKey, out var p) ? Migrate(p) : null;
        }

        public void Save(PlayerProfile profile)
        {
            Current = profile ?? throw new ArgumentNullException(nameof(profile));
            _save.Save(SaveKey, profile);
            ProfileChanged?.Invoke(profile);
        }

        public void Delete()
        {
            _save.Delete(SaveKey);
            Current = null;
            ProfileChanged?.Invoke(null);
        }

        static PlayerProfile Migrate(PlayerProfile p)
        {
            if (string.IsNullOrEmpty(p.playerId)) p.playerId = Guid.NewGuid().ToString("N");
            p.appearance ??= new CharacterAppearance();
            p.displayName = PlayerProfile.SanitizeName(p.displayName);
            p.version = PlayerProfile.CurrentVersion;
            return p;
        }
    }
}

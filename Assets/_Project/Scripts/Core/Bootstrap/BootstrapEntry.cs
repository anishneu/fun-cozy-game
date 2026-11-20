using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Lives only in the Bootstrap scene (build index 0). Sends the player to the
    /// character creator on first launch, otherwise to the lobby.
    /// </summary>
    public sealed class BootstrapEntry : MonoBehaviour
    {
        void Start()
        {
            var profiles = Services.Get<ProfileService>();
            var target = profiles.HasProfile ? SceneId.Lobby : SceneId.CharacterCreator;
            var tip = profiles.HasProfile
                ? $"Welcome back, {profiles.Current.displayName}!"
                : "Let's make your character.";
            Services.Get<SceneLoader>().Load(target, tip: tip);
        }
    }
}

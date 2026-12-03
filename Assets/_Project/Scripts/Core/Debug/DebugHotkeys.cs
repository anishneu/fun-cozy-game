#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Core
{
    /// <summary>
    /// Dev-only scene jumps, all on Ctrl + Shift so they never clash with game keys:
    /// Ctrl+Shift+G Lobby, +H Kart, +J Ninja vs Samurai, +K Creator, +L delete the saved profile.
    /// Ignored while typing in a text field.
    /// </summary>
    public sealed class DebugHotkeys : MonoBehaviour
    {
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || GameInput.IsTyping) return;
            if (!kb.ctrlKey.isPressed || !kb.shiftKey.isPressed) return;

            var loader = Services.Get<SceneLoader>();
            if (kb.gKey.wasPressedThisFrame) loader.Load(SceneId.Lobby);
            if (kb.hKey.wasPressedThisFrame) loader.Load(SceneId.Kart);
            if (kb.jKey.wasPressedThisFrame) loader.Load(SceneId.NinjaSamurai);
            if (kb.kKey.wasPressedThisFrame) loader.Load(SceneId.CharacterCreator);
            if (kb.lKey.wasPressedThisFrame)
            {
                Services.Get<ProfileService>().Delete();
                Toasts.Show("Profile deleted. Play the Bootstrap scene to see the first-launch flow.");
            }
        }
    }
}
#endif

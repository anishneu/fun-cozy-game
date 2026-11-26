using System.IO;
using UnityEditor;
using UnityEngine;

namespace CozyGame.EditorTools
{
    /// <summary>
    /// Runs "Cozy Central > Setup > Run Full Setup" automatically the first time the project is
    /// opened (or after pulling code that needs new data), so the scenes and data assets
    /// always exist before you press Play.
    /// </summary>
    [InitializeOnLoad]
    static class AutoSetup
    {
        const string Marker = "Assets/_Project/Resources/Data/LobbyConfig.asset";

        static AutoSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += TryRun;
        }

        static void TryRun()
        {
            if (File.Exists(Marker) && !ProjectSetup.NeedsFriendMigration()) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += TryRun;
                return;
            }
            Debug.Log("[Setup] First run detected, running Cozy Central > Setup > Run Full Setup...");
            ProjectSetup.RunFullSetup();
        }
    }
}

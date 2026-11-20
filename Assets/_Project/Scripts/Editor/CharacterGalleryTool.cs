using System;
using CozyGame.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CozyGame.EditorTools
{
    /// <summary>
    /// Batch-mode helper that renders the character in every walking direction to PNGs:
    ///   Unity.exe -batchmode -projectPath . -executeMethod CozyGame.EditorTools.CharacterGalleryTool.Run -cozyGallery &lt;folder&gt;
    /// </summary>
    public static class CharacterGalleryTool
    {
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-cozyGallery");
            string folder = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Gallery";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode) CharacterGallery.Start(folder);
            };
            EditorApplication.EnterPlaymode();
        }
    }
}

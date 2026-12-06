using System;
using CozyGame.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CozyGame.EditorTools
{
    /// <summary>
    /// Batch-mode helper that renders the rigged ninja / samurai fighters to PNGs (no play mode):
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod CozyGame.EditorTools.RigGalleryTool.Run -cozyRigGallery &lt;folder&gt;
    /// </summary>
    public static class RigGalleryTool
    {
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-cozyRigGallery");
            string folder = i >= 0 && i + 1 < args.Length ? args[i + 1] : "RigGallery";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (Array.IndexOf(args, "-cozyPainted") >= 0) RigGallery.RenderPainted(folder);
            else RigGallery.Render(folder);
        }
    }
}

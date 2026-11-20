using System;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Creates the persistent [Services] object before the first scene loads,
    /// so pressing Play in ANY scene works.
    /// </summary>
    public static class GameBootstrapper
    {
        public static bool IsInitialized { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsInitialized = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            if (IsInitialized) return;

            var root = new GameObject("[Services]");
            UnityEngine.Object.DontDestroyOnLoad(root);

            bool smoke = HasArg("-cozySmoke");
            ISaveSystem save = new JsonSaveSystem(smoke ? System.IO.Path.Combine(Application.temporaryCachePath, "smoke-saves") : null);
            Services.Register(save);

            var profiles = new ProfileService(save);
            profiles.Load();
            Services.Register(profiles);

            var loadingScreen = LoadingScreen.Create(root.transform);
            var sceneLoader = root.AddComponent<SceneLoader>();
            sceneLoader.Init(loadingScreen);
            Services.Register(sceneLoader);

            GameInput.EnsureCreated();
            UiKit.EnsureEventSystem(root.transform);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            root.AddComponent<DebugHotkeys>();
            if (smoke) root.AddComponent<SmokeRunner>();
#endif

            IsInitialized = true;
            Debug.Log("[Bootstrap] Services ready. Profile: " +
                      (profiles.HasProfile ? profiles.Current.displayName : "<none>"));
        }

        public static bool HasArg(string arg) => Array.IndexOf(Environment.GetCommandLineArgs(), arg) >= 0;
    }
}

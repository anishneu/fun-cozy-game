using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyGame.Core
{
    /// <summary>
    /// Single entry point for changing scenes. Fades the loading screen in, loads async,
    /// keeps it visible for a minimum time, then fades out. Only one load runs at a time.
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        [SerializeField] float minVisibleSeconds = 0.8f;

        LoadingScreen _screen;

        public bool IsLoading { get; private set; }
        public SceneId? CurrentScene { get; private set; }

        /// <summary>Data handed to the next scene (team choice, racers, results...).</summary>
        public object Payload { get; private set; }

        public event Action<SceneId> LoadStarted;
        public event Action<SceneId> LoadCompleted;

        public void Init(LoadingScreen screen)
        {
            _screen = screen;
            if (Enum.TryParse(SceneManager.GetActiveScene().name, out SceneId current))
                CurrentScene = current;
        }

        public T GetPayload<T>() where T : class => Payload as T;

        /// <returns>False if a load is already running or the scene is not in Build Settings.</returns>
        public bool Load(SceneId target, object payload = null, string tip = null)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneLoader] Ignored load of {target}: already loading.");
                return false;
            }
            if (!Application.CanStreamedLevelBeLoaded(target.ToString()))
            {
                Debug.LogError($"[SceneLoader] Scene '{target}' is not in Build Settings. " +
                               "Run 'Cozy Central > Setup > Run Phase 0 Setup'.");
                return false;
            }
            StartCoroutine(LoadRoutine(target, payload, tip));
            return true;
        }

        IEnumerator LoadRoutine(SceneId target, object payload, string tip)
        {
            IsLoading = true;
            LoadStarted?.Invoke(target);

            yield return _screen.Show(tip, target);
            float shownAt = Time.unscaledTime;

            Payload = payload;
            var op = SceneManager.LoadSceneAsync(target.ToString(), LoadSceneMode.Single);
            op.allowSceneActivation = false;

            // Unity reports 0..0.9 while loading; 0.9 means "ready to activate".
            while (op.progress < 0.9f)
            {
                _screen.SetProgress(op.progress / 0.9f);
                yield return null;
            }
            _screen.SetProgress(1f);

            while (Time.unscaledTime - shownAt < minVisibleSeconds)
                yield return null;

            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;
            yield return null; // let Awake/Start of the new scene run under the cover

            Time.timeScale = 1f;
            CurrentScene = target;
            LoadCompleted?.Invoke(target);

            yield return _screen.Hide();
            IsLoading = false;
        }
    }
}

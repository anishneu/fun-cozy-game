#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Automated play-through, started with the "-cozySmoke" command-line flag
    /// (see Cozy Central > Debug > Run Smoke Test). It visits every scene with the player on
    /// autopilot, plays a full race and a full Ninja vs Samurai round, then exits the
    /// editor with code 0 (no errors and both results screens reached) or 1.
    /// </summary>
    public sealed class SmokeRunner : MonoBehaviour
    {
        int _errors;
        int _results;
        float _timeScale = 1f;

        void Awake()
        {
            Application.logMessageReceived += OnLog;
            DevFlags.Autopilot = true;
            Services.Get<SceneLoader>().LoadCompleted += _ => Time.timeScale = _timeScale;
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            bool editorInternal = stack != null && stack.Contains("UnityEditor.") && !stack.Contains("CozyGame");
            if (type is LogType.Error or LogType.Exception or LogType.Assert && !editorInternal)
            {
                _errors++;
                Debug.Log("[Smoke] ERROR seen: " + message);
            }
            if (message.StartsWith("[Results]")) _results++;
        }

        IEnumerator Start()
        {
            var loader = Services.Get<SceneLoader>();
            var profiles = Services.Get<ProfileService>();

            yield return new WaitForSecondsRealtime(0.5f); // let the Bootstrap scene start its first load
            yield return WaitIdle(loader);
            yield return Visit(loader, SceneId.CharacterCreator, null, 1f, 3f);
            yield return Shot("1_creator");

            if (!profiles.HasProfile) profiles.Save(PlayerProfile.CreateNew("Smokey"));

            yield return Visit(loader, SceneId.Lobby, null, 4f, 6f);
            yield return Shot("2_lobby_sunny");
            // Soak run ("-cozySoak <seconds>"): leave the lobby running fast for a long time, checked by
            // LobbyDiagnostics, with a screenshot every 20 seconds, then report and exit.
            var argv = System.Environment.GetCommandLineArgs();
            int si = System.Array.IndexOf(argv, "-cozySoak");
            if (si >= 0)
            {
                float secs = si + 1 < argv.Length && float.TryParse(argv[si + 1], out var v) ? v : 120f;
                Time.timeScale = _timeScale = 6f;
                float end = Time.realtimeSinceStartup + secs, nextShot = 0f; int n = 0;
                while (Time.realtimeSinceStartup < end)
                {
                    if (Time.realtimeSinceStartup > nextShot) { nextShot = Time.realtimeSinceStartup + 20f; yield return Shot("soak_" + (n++).ToString("00")); }
                    yield return null;
                }
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb.GetType().Name == "LobbyDiagnostics") mb.SendMessage("Report", SendMessageOptions.DontRequireReceiver);
                Debug.Log($"[Smoke] DONE errors={_errors} soak");
                Time.timeScale = 1f;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(_errors == 0 ? 0 : 1);
#endif
                yield break;
            }
            GameObject.Find("FrontDoor")?.SendMessage("OpenFor", 4f, SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("2b_lobby_door", 1.2f);   // panned to the front door, door open
            GameObject.Find("Cat: Toast")?.SendMessage("SmokeClimb", SendMessageOptions.DontRequireReceiver);
            yield return null;
            yield return Shot("2c_cat_climb");
            foreach (var g in new[] { "Female", "Male" })
            {
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeNap", g, SendMessageOptions.DontRequireReceiver);
                yield return null;
                yield return Shot("2d_lobby_nap_" + g.ToLowerInvariant(), 0f);
            }
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeNapEnd", SendMessageOptions.DontRequireReceiver);
            foreach (var w in new[] { "Rainy", "Snowy", "Windy" })
            {
                SetWeather(w);
                yield return new WaitForSecondsRealtime(5f);
                yield return Shot("3_lobby_" + w.ToLowerInvariant());
            }

            var kart = new MatchRequest { game = MiniGame.Kart };
            kart.participants.Add(Participant.FromProfile(profiles.Current));
            int before = _results;
            yield return Visit(loader, SceneId.Kart, kart, 4f, 0f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("4a_kart_grid");
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot("4_kart");
            yield return WaitFor(() => _results > before, 150f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("5_kart_results");
            Debug.Log($"[Smoke] Kart results reached: {_results > before}");

            var nvs = new MatchRequest { game = MiniGame.NinjaSamurai, localTeam = Team.Ninja };
            nvs.participants.Add(Participant.FromProfile(profiles.Current));
            before = _results;
            yield return Visit(loader, SceneId.NinjaSamurai, nvs, 4f, 0f);
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot("6_dojo");
            yield return WaitFor(() => _results > before, 150f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("7_dojo_results");
            Debug.Log($"[Smoke] Ninja vs Samurai results reached: {_results > before}");

            var back = new MatchResult { game = MiniGame.Kart, headline = "Smoke test result", localWon = true };
            yield return Visit(loader, SceneId.Lobby, back, 4f, 3f);
            yield return Shot("8_lobby_return");

            bool ok = _errors == 0 && _results >= 2;
            Debug.Log($"[Smoke] DONE errors={_errors} results={_results} => {(ok ? "PASS" : "FAIL")}");
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(ok ? 0 : 1);
#endif
        }

        IEnumerator Visit(SceneLoader loader, SceneId scene, object payload, float timeScale, float realSeconds)
        {
            Debug.Log($"[Smoke] Loading {scene}");
            _timeScale = timeScale;
            loader.Load(scene, payload);
            yield return null;
            yield return WaitIdle(loader);
            Time.timeScale = timeScale;
            if (realSeconds > 0) yield return new WaitForSecondsRealtime(realSeconds);
        }

        /// <summary>Changes the lobby weather via reflection (Core can't reference the Lobby assembly).</summary>
        static void SetWeather(string name)
        {
            var go = GameObject.Find("WindowWeather");
            var comp = go != null ? go.GetComponent("WindowWeather") : null;
            var m = comp != null ? comp.GetType().GetMethod("ForceWeather") : null;
            if (m == null) return;
            m.Invoke(comp, new[] { System.Enum.Parse(m.GetParameters()[0].ParameterType, name) });
        }

        /// <summary>Renders Camera.main (+ overlay UI) to a PNG when "-cozyShots &lt;folder&gt;" is passed.</summary>
        IEnumerator Shot(string name, float? cameraX = null)
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-cozyShots");
            if (i < 0 || i + 1 >= args.Length) yield break;
            yield return null; // (WaitForEndOfFrame never fires in batch mode)
            var cam = Camera.main;
            if (cam == null) yield break;
            if (cameraX.HasValue) { var p = cam.transform.position; cam.transform.position = new Vector3(cameraX.Value, p.y, p.z); }
            WorldUI.Instance?.UpdateLabels();   // labels follow this frame's positions

            const int W = 1600, H = 900;
            var rt = new RenderTexture(W, H, 24);
            var canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var modes = new RenderMode[canvases.Length];
            for (int c = 0; c < canvases.Length; c++)
            {
                modes[c] = canvases[c].renderMode;
                if (!canvases[c].isRootCanvas || modes[c] != RenderMode.ScreenSpaceOverlay) continue;
                canvases[c].renderMode = RenderMode.ScreenSpaceCamera;
                canvases[c].worldCamera = cam;
                canvases[c].planeDistance = cam.nearClipPlane + 0.05f + (1000 - canvases[c].sortingOrder) * 0.0005f;
            }
            Canvas.ForceUpdateCanvases();
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            for (int c = 0; c < canvases.Length; c++)
                if (canvases[c] != null && canvases[c].isRootCanvas) canvases[c].renderMode = modes[c];

            Save(rt, args[i + 1], name);
        }

        static void Save(RenderTexture rt, string folder, string name)
        {
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            rt.Release();
            Debug.Log("[Smoke] Screenshot " + name);
        }

        static IEnumerator WaitIdle(SceneLoader loader)
        {
            while (loader.IsLoading) yield return null;
        }

        static IEnumerator WaitFor(System.Func<bool> condition, float timeoutReal)
        {
            float end = Time.realtimeSinceStartup + timeoutReal;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }
    }
}
#endif

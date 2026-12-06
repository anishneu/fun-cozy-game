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
            if (message.StartsWith("[DojoEnd]")) _lastDojoEnd = message;
        }

        string _lastDojoEnd;

        IEnumerator Start()
        {
            var loader = Services.Get<SceneLoader>();
            var profiles = Services.Get<ProfileService>();

            yield return new WaitForSecondsRealtime(0.5f); // let the Bootstrap scene start its first load
            yield return WaitIdle(loader);

            // Dojo balance sim ("-cozyDojoSim <rounds>"): bot-vs-bot rounds of Ninja vs Samurai
            // (alternating which side the autopiloted "player" is on), fast-forwarded, with a tally.
            {
                var argv0 = System.Environment.GetCommandLineArgs();
                int simAt = System.Array.IndexOf(argv0, "-cozyDojoSim");
                if (simAt >= 0)
                {
                    int rounds = simAt + 1 < argv0.Length && int.TryParse(argv0[simAt + 1], out var rv) ? rv : 10;
                    if (!profiles.HasProfile) profiles.Save(PlayerProfile.CreateNew("Smokey"));
                    int ninja = 0, samurai = 0;
                    for (int r = 0; r < rounds; r++)
                    {
                        var req = new MatchRequest { game = MiniGame.NinjaSamurai, localTeam = r % 2 == 0 ? Team.Ninja : Team.Samurai, skipMenu = true };
                        req.participants.Add(Participant.FromProfile(profiles.Current));
                        _lastDojoEnd = null;
                        yield return Visit(loader, SceneId.NinjaSamurai, req, 6f, 0f);
                        yield return WaitFor(() => _lastDojoEnd != null, 240f);
                        string end = _lastDojoEnd ?? "[DojoEnd] winner=None (timed out)";
                        if (end.Contains("winner=Ninja")) ninja++;
                        else if (end.Contains("winner=Samurai")) samurai++;
                        Debug.Log($"[Sim] round {r + 1}/{rounds}: {end}");
                    }
                    Debug.Log($"[Sim] DONE rounds={rounds} ninjaWins={ninja} samuraiWins={samurai} errors={_errors}");
                    Time.timeScale = 1f;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.Exit(_errors == 0 ? 0 : 1);
#endif
                    yield break;
                }
            }

            // Key test ("-cozyKeyTest"): play the dojo yourself and press 1-4 and Space on a virtual keyboard, near an enemy, with screenshots.
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cozyKeyTest") >= 0)
            {
                DevFlags.Autopilot = false;
                if (!profiles.HasProfile) profiles.Save(PlayerProfile.CreateNew("Smokey"));
                var req = new MatchRequest { game = MiniGame.NinjaSamurai, localTeam = Team.Ninja, skipMenu = true };
                req.participants.Add(Participant.FromProfile(profiles.Current));
                yield return Visit(loader, SceneId.NinjaSamurai, req, 1f, 6f);
                var ins = UnityEngine.InputSystem.InputSystem.settings;
                ins.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
                ins.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                var kb = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
                var match = GameObject.Find("NinjaSamuraiMatch");
                // Combat check: stand near a samurai (bots paused), use each move, and photograph it.
                void Setup(float dist) { if (match != null) match.SendMessage("DevFaceEnemy", dist, SendMessageOptions.DontRequireReceiver); }
                IEnumerator Press(UnityEngine.InputSystem.Key key, string shot, float shotDelay)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                    yield return null;
                    yield return null;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                    if (shot != null)
                    {
                        yield return new WaitForSecondsRealtime(shotDelay);
                        yield return Shot(shot);
                    }
                    yield return new WaitForSecondsRealtime(0.5f);
                    Debug.Log($"[Smoke] pressed {key}, scene now {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
                }
                Setup(2.2f); yield return new WaitForSecondsRealtime(0.4f);
                yield return Shot("k0_target");
                yield return Press(UnityEngine.InputSystem.Key.Digit1, "k1_strike", 0.05f);
                Setup(2.2f); yield return new WaitForSecondsRealtime(0.3f);
                yield return Press(UnityEngine.InputSystem.Key.Digit1, null, 0f);
                Setup(7f); yield return new WaitForSecondsRealtime(0.3f);
                yield return Press(UnityEngine.InputSystem.Key.Digit2, "k2_shuriken", 0.12f);
                Setup(7f); yield return new WaitForSecondsRealtime(0.3f);
                yield return Press(UnityEngine.InputSystem.Key.Digit3, "k3_dash", 0.12f);
                yield return Press(UnityEngine.InputSystem.Key.Digit3, "k3b_dash_empty", 0.3f);
                yield return Press(UnityEngine.InputSystem.Key.Digit4, null, 0f);
                yield return Press(UnityEngine.InputSystem.Key.Space, "k5_dodge", 0.08f);
                // land a few strikes to earn the dash back
                for (int n = 0; n < 3; n++)
                {
                    Setup(2f); yield return new WaitForSecondsRealtime(0.25f);
                    yield return Press(UnityEngine.InputSystem.Key.Digit1, n == 2 ? "k6_combo" : null, 0.05f);
                }
                yield return Shot("k7_hud");
                // the ultimate, the overview (markers, bushes, onigiri), the knockout screen
                Setup(3f); yield return new WaitForSecondsRealtime(0.3f);
                if (match != null) match.SendMessage("DevFullUlt", SendMessageOptions.DontRequireReceiver);
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Shot("k8_ult_ready");
                yield return Press(UnityEngine.InputSystem.Key.R, "k8b_ult", 0.3f);
                if (match != null) match.SendMessage("DevOverview", SendMessageOptions.DontRequireReceiver);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return Shot("k9_overview");
                if (match != null) match.SendMessage("DevKnockOut", SendMessageOptions.DontRequireReceiver);
                yield return new WaitForSecondsRealtime(1f);
                yield return Shot("k10_ko");
                Debug.Log($"[Smoke] DONE errors={_errors} keys");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(_errors == 0 ? 0 : 1);
#endif
                yield break;
            }
            yield return Visit(loader, SceneId.CharacterCreator, null, 1f, 3f);
            yield return Shot("1_creator");

            if (!profiles.HasProfile) profiles.Save(PlayerProfile.CreateNew("Smokey"));

            yield return Visit(loader, SceneId.Lobby, null, 4f, 6f);
            yield return Shot("2_lobby_sunny");
            yield return Clip("lobby", 90);
            // Mood tour ("-cozyMoodTour"): every time of day in every weather, one screenshot each.
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cozyMoodTour") >= 0)
            {
                foreach (var (ev, tag) in new[] { (0.3f, "day"), (0.6f, "dusk"), (1f, "night") })
                    foreach (var w in new[] { "Sunny", "Cloudy", "Rainy", "Windy", "Snowy" })
                    {
                        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                            if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeMood", ev.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + w, SendMessageOptions.DontRequireReceiver);
                        yield return new WaitForSecondsRealtime(1.2f);
                        yield return Shot("mood_" + tag + "_" + w.ToLowerInvariant());
                    }
                foreach (var (ev, tag) in new[] { (0.3f, "day"), (1f, "night") })
                {
                    foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                        if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeMood", ev.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",Sunny");
                    yield return new WaitForSecondsRealtime(1f);
                    yield return Shot("mood_" + tag + "_lampauto");
                    foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                        if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeLamp");
                    yield return new WaitForSecondsRealtime(1.5f);
                    yield return Shot("mood_" + tag + "_lampswitched");
                }
                Debug.Log($"[Smoke] DONE errors={_errors} mood");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.Exit(_errors == 0 ? 0 : 1);
#endif
                yield break;
            }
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
            // the game's own menu, its garage and settings, then Start game
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("4m_kart_menu");
            MenuPage("garage");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("4g_kart_garage");
            MenuPage("settings");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("4s_kart_settings");
            MenuPage("start");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("4a_kart_grid");
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot("4_kart");
            yield return Clip("kart", 90);
            // an item: the slot pops in under the timer while the roulette spins
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb.GetType().Name == "KartController" && Equals(mb.GetType().GetField("IsLocal")?.GetValue(mb), true)) mb.SendMessage("SmokeGiveItem");
            yield return new WaitForSecondsRealtime(0.15f);
            yield return Shot("4i_kart_item");
            yield return WaitFor(() => _results > before, 150f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("5_kart_results");
            // past the line every kart brakes to a stop and stays parked
            for (int i = 0; i < 3; i++) { LogKarts(); yield return new WaitForSecondsRealtime(1f); }
            yield return Shot("5a_kart_parked");   // the karts stop past the line, behind the results
            // Menu: back to the game's own menu
            GameObject.Find("Button: Menu")?.GetComponent<UnityEngine.UI.Button>()?.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return WaitIdle(loader);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("5b_kart_back_to_menu");
            Debug.Log($"[Smoke] Kart results reached: {_results > before}");

            var nvs = new MatchRequest { game = MiniGame.NinjaSamurai, localTeam = Team.Ninja };
            nvs.participants.Add(Participant.FromProfile(profiles.Current));
            before = _results;
            yield return Visit(loader, SceneId.NinjaSamurai, nvs, 4f, 0f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("6m_crown_menu");
            MenuPage("sides");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("6s_crown_sides");
            MenuPage("ninja");
            yield return new WaitForSecondsRealtime(4f);
            yield return Shot("6_dojo");
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cozyClips") >= 0)
            {
                yield return new WaitForSecondsRealtime(7f);   // into the fight at the cage
                yield return Clip("dojo", 105);
            }
            yield return WaitFor(() => _results > before, 150f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("7_dojo_results");
            Debug.Log($"[Smoke] Ninja vs Samurai results reached: {_results > before}");

            var back = new MatchResult { game = MiniGame.Kart, headline = "Smoke test result", localWon = true };
            yield return Visit(loader, SceneId.Lobby, back, 4f, 3f);
            yield return Shot("8_lobby_return");

            // the lobby's windows: game night, profile (customize / settings / controls), drawer, friends, exit
            foreach (var ui in new[] { "tv", "hover", "profile", "settings", "controls", "room", "audio", "general", "crop", "cropsave", "gi", "drawer", "friends", "exit", "bubble", "whoshere" })
            {
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeUi", ui, SendMessageOptions.DontRequireReceiver);
                yield return new WaitForSecondsRealtime(ui == "bubble" ? 2.5f : 0.6f);
                yield return Shot("9_ui_" + ui, 0f);
            }

            // standing next to things: the highlight frames them, the prompt sits right by them
            foreach (var spot in new[] { "focuscoffee", "focusseat", "focuswindow", "focustv", "focusfriend" })
            {
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb.GetType().Name == "LobbyDirector") mb.SendMessage("SmokeUi", spot, SendMessageOptions.DontRequireReceiver);
                yield return new WaitForSecondsRealtime(2.5f);   // the camera follows you over
                yield return Shot("9_" + spot, null, true);
            }

            // the loading screen with each logo
            var loading = FindFirstObjectByType<LoadingScreen>();
            if (loading != null)
                foreach (var sc in new[] { SceneId.Lobby, SceneId.Kart, SceneId.NinjaSamurai })
                {
                    yield return loading.Show(null, sc);
                    yield return new WaitForSecondsRealtime(0.3f);
                    yield return Shot("10_loading_" + sc, 0f);
                    yield return loading.Hide();
                }

            bool ok = _errors == 0 && _results >= 2;
            Debug.Log($"[Smoke] DONE errors={_errors} results={_results} => {(ok ? "PASS" : "FAIL")}");
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(ok ? 0 : 1);
#endif
        }

        /// <summary>Open a page of a game's own menu (or "start") through SendMessage (Core can't see MiniGames).</summary>
        static void MenuPage(string page)
        {
            var menu = GameObject.Find("[GameMenu]");
            if (menu != null) menu.SendMessage("DevPage", page, SendMessageOptions.DontRequireReceiver);
            else Debug.LogWarning("[Smoke] No game menu for " + page);
        }

        /// <summary>Speed and progress of every kart (finished ones should be parked).</summary>
        static void LogKarts()
        {
            var sb = new System.Text.StringBuilder("[Smoke] karts:");
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                var t = mb.GetType();
                if (t.Name != "KartController") continue;
                object P(string n) => t.GetProperty(n) != null ? t.GetProperty(n).GetValue(mb) : t.GetField(n)?.GetValue(mb);
                sb.Append($" [{(Equals(P("IsLocal"), true) ? "YOU " : "")}v={P("Speed"):0.0} prog={P("Progress"):0.0} fin={P("Finished")} in={P("Input")?.GetType().Name} pos={mb.transform.position:F0}]");
            }
            Debug.Log(sb.ToString());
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
        IEnumerator Shot(string name, float? cameraX = null, bool shotSizedFrame = false)
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-cozyShots");
            if (i < 0 || i + 1 >= args.Length) yield break;
            yield return null; // (WaitForEndOfFrame never fires in batch mode)
            var cam = Camera.main;
            if (cam == null) yield break;
            const int W = 1600, H = 900;
            var rt = new RenderTexture(W, H, 24);
            // one frame at the shot's shape first: the camera's aspect, its clamps and the HUD
            // that follows the world (the interact highlight) all match the picture
            if (shotSizedFrame)
            {
                var before = cam.targetTexture;
                cam.targetTexture = rt;
                yield return null;
                if (cam == null) { rt.Release(); yield break; }
                cam.targetTexture = before;
                cam.aspect = W / (float)H;
            }
            if (cameraX.HasValue) { var p = cam.transform.position; cam.transform.position = new Vector3(cameraX.Value, p.y, p.z); }
            RenderWithUi(cam, rt);
            Save(rt, args[i + 1], name);
        }

        /// <summary>
        /// Records a short clip for the README when "-cozyClips &lt;folder&gt;" is passed: <paramref name="frames"/>
        /// frames at <paramref name="fps"/> (game time is locked to that rate, so the clip plays smoothly even
        /// though saving each frame is slow), as &lt;folder&gt;/&lt;name&gt;/f000.png ...
        /// </summary>
        IEnumerator Clip(string name, int frames, int fps = 15)
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-cozyClips");
            if (i < 0 || i + 1 >= args.Length) yield break;
            string folder = System.IO.Path.Combine(args[i + 1], name);
            int before = Time.captureFramerate;
            float scale = Time.timeScale;
            Time.captureFramerate = fps;
            Time.timeScale = 1f;   // the matches run fast-forwarded on autopilot; clips play at real speed
            for (int f = 0; f < frames; f++)
            {
                yield return null;
                var cam = Camera.main;
                if (cam == null) break;
                var rt = new RenderTexture(960, 540, 24);
                cam.aspect = 960f / 540f;
                RenderWithUi(cam, rt);
                Save(rt, folder, "f" + f.ToString("000"), quiet: true);
            }
            Time.captureFramerate = before;
            Time.timeScale = scale;
            Debug.Log("[Smoke] Clip " + name);
        }

        /// <summary>Renders the camera and the overlay UI into <paramref name="rt"/>.</summary>
        static void RenderWithUi(Camera cam, RenderTexture rt)
        {
            WorldUI.Instance?.UpdateLabels();   // labels follow this frame's positions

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
            cam.ResetAspect();
            for (int c = 0; c < canvases.Length; c++)
                if (canvases[c] != null && canvases[c].isRootCanvas) canvases[c].renderMode = modes[c];
        }

        static void Save(RenderTexture rt, string folder, string name, bool quiet = false)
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
            Destroy(rt);
            if (!quiet) Debug.Log("[Smoke] Screenshot " + name);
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

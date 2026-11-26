using System;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.MiniGames
{
    /// <summary>Helpers shared by every mini-game: reading the request, making bots, formatting.</summary>
    public static class MatchSetup
    {
        static readonly string[] BotNames = { "Biscuit", "Noodle", "Pebble", "Mochi", "Waffle", "Tofu", "Pickle", "Bean", "Dumpling", "Sprout" };

        /// <summary>The request from the lobby TV, or a solo default when the scene is played directly.</summary>
        public static MatchRequest GetRequest(MiniGame game)
        {
            var r = Services.Get<SceneLoader>().GetPayload<MatchRequest>();
            if (r != null && r.game == game && r.participants.Count > 0) return r;
            r = new MatchRequest { game = game, localTeam = Team.Ninja };
            r.participants.Add(Participant.FromProfile(Services.Get<ProfileService>().Current));
            return r;
        }

        public static Participant MakeBot(int index, System.Random rng) => new()
        {
            id = "bot" + index,
            displayName = BotNames[index % BotNames.Length],
            appearance = CharacterOptions.Instance.Randomize(rng),
        };

        public static string Ordinal(int n) => n + Suffix(n);

        public static string Suffix(int n) => n % 100 is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };

        public static string FormatTime(float seconds) => $"{(int)(seconds / 60)}:{seconds % 60:00.0}";

        public static Color RankColor(int rank) => rank switch
        {
            1 => UiKit.GoldColor,
            2 => new Color(0.82f, 0.85f, 0.92f),
            3 => new Color(0.9f, 0.6f, 0.42f),
            _ => UiKit.PanelLight,
        };
    }

    /// <summary>End-of-match window: headline, ranked rows with portraits, confetti on a win, and "Back to the lobby".</summary>
    public static class ResultsScreen
    {
        public static void Show(MatchResult result, Transform parent)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log("[Results] " + result.headline + "\n" + string.Join("\n", result.lines));

            var canvas = UiKit.CreateCanvas("Results", 100, parent);
            var stack = UiKit.Window(canvas.transform, result.headline, new Vector2(1000, 860), out _, result.localWon ? IconKind.Trophy : IconKind.Star);
            if (!string.IsNullOrEmpty(result.subtitle))
                UiKit.Label(stack.transform, result.subtitle, 26, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 36);

            if (result.rows.Count > 0)
            {
                foreach (var row in result.rows) Row(stack.transform, row);
            }
            else
            {
                foreach (var line in result.lines) UiKit.Label(stack.transform, line, 26, TextAnchor.MiddleLeft).Size(height: 38);
            }

            UiKit.Spacer(stack.transform);
            var back = UiKit.Button(stack.transform, "Back to the lobby", () =>
                Services.Get<SceneLoader>().Load(SceneId.Lobby, result, "Heading home..."), 30, UiKit.AccentColor, IconKind.Home);
            back.GetComponentInChildren<Text>().color = UiKit.DarkText;
            back.Size(height: 74);

            if (result.localWon) canvas.gameObject.AddComponent<UiConfetti>();
        }

        static void Row(Transform parent, ResultRow r)
        {
            var bg = UiKit.Panel(parent, "Row", r.isLocal ? new Color(0.5f, 0.36f, 0.4f, 1f) : UiKit.PanelLight, false, 18);
            bg.Size(height: 74);
            var h = UiKit.HStack(bg.transform, "H", 16, 0, TextAnchor.MiddleLeft);
            h.padding = new RectOffset(14, 22, 6, 6);
            h.GetComponent<RectTransform>().Stretch();

            var badge = UiKit.Picture(h.transform, SpriteKit.InkCircle, MatchSetup.RankColor(r.rank), "Rank");
            badge.Size(54, 54);
            var num = UiKit.Label(badge.transform, r.rank > 0 ? r.rank.ToString() : "-", 26, TextAnchor.MiddleCenter, r.rank is >= 1 and <= 3 ? UiKit.DarkText : UiKit.TextColor);
            num.fontStyle = FontStyle.Bold;
            num.rectTransform.Stretch();

            CharacterPortrait.Create(h.transform, r.appearance, 58);
            var name = UiKit.Label(h.transform, r.isLocal ? r.name + "  (you)" : r.name, 28, TextAnchor.MiddleLeft, r.isLocal ? UiKit.AccentColor : UiKit.TextColor);
            name.fontStyle = FontStyle.Bold;
            name.Size(flexWidth: 1);
            UiKit.Label(h.transform, r.detail, 26, TextAnchor.MiddleRight, UiKit.TextColor).Size(width: 300);
        }
    }

    /// <summary>Little falling confetti for a win.</summary>
    public sealed class UiConfetti : MonoBehaviour
    {
        RectTransform[] _bits;
        Vector2[] _vel;
        float[] _spin;
        float _until;

        void Start()
        {
            var colors = new[] { UiKit.AccentColor, UiKit.MintColor, UiKit.LavenderColor, UiKit.GoldColor, UiKit.RoseColor };
            _bits = new RectTransform[60];
            _vel = new Vector2[_bits.Length];
            _spin = new float[_bits.Length];
            for (int i = 0; i < _bits.Length; i++)
            {
                var img = UiKit.Picture(transform, SpriteKit.Rounded(4), colors[i % colors.Length], "Confetti");
                img.type = Image.Type.Sliced;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(UnityEngine.Random.Range(10, 18), UnityEngine.Random.Range(16, 26));
                rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-900f, 900f), UnityEngine.Random.Range(0f, 400f));
                _bits[i] = rt;
                _vel[i] = new Vector2(UnityEngine.Random.Range(-60f, 60f), -UnityEngine.Random.Range(180f, 340f));
                _spin[i] = UnityEngine.Random.Range(-300f, 300f);
            }
            _until = Time.unscaledTime + 6f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _bits.Length; i++)
            {
                if (_bits[i] == null) continue;
                _bits[i].anchoredPosition += new Vector2(_vel[i].x + Mathf.Sin(Time.unscaledTime * 3f + i) * 40f, _vel[i].y) * dt;
                _bits[i].Rotate(0, 0, _spin[i] * dt);
            }
            if (Time.unscaledTime > _until)
            {
                foreach (var b in _bits) if (b != null) Destroy(b.gameObject);
                Destroy(this);
            }
        }
    }

    /// <summary>Esc menu during a match: resume, or leave back to the lobby.</summary>
    public sealed class MatchPauseMenu : MonoBehaviour
    {
        public Func<MatchResult> BuildLeaveResult;
        public bool LockCursorWhilePlaying;
        public bool Enabled = true;

        GameObject _window;
        Canvas _canvas;

        public bool IsOpen => _window != null;

        void Start()
        {
            _canvas = UiKit.CreateCanvas("PauseUI", 90, transform);
            ApplyCursor();
        }

        void Update()
        {
            if (!Enabled) { if (IsOpen) Close(); return; }
            if (GameInput.Cancel.WasPressedThisFrame())
            {
                if (IsOpen) Close();
                else Open();
            }
            if (!IsOpen && LockCursorWhilePlaying && Cursor.lockState != CursorLockMode.Locked && Mouse0Pressed())
                ApplyCursor();
        }

        static bool Mouse0Pressed() => UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;

        void Open()
        {
            var stack = UiKit.Window(_canvas.transform, "Paused", new Vector2(560, 420), out _window, IconKind.Moon);
            GameInput.GameplayBlockers++;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var resume = UiKit.Button(stack.transform, "Resume", Close, 26, UiKit.AccentColor, IconKind.Play);
            resume.GetComponentInChildren<Text>().color = UiKit.DarkText;
            resume.Size(height: 68);
            UiKit.Button(stack.transform, "Leave match", () =>
            {
                Close();
                Enabled = false;
                var result = BuildLeaveResult != null ? BuildLeaveResult() : new MatchResult { headline = "You left the match." };
                Services.Get<SceneLoader>().Load(SceneId.Lobby, result, "Heading home...");
            }, 26, UiKit.ButtonColor, IconKind.Home).Size(height: 68);
        }

        void Close()
        {
            if (_window == null) return;
            Destroy(_window);
            _window = null;
            GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
            ApplyCursor();
        }

        void ApplyCursor()
        {
            bool lockIt = LockCursorWhilePlaying && Enabled && !DevFlags.Autopilot;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }

        void OnDestroy()
        {
            if (_window != null) GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    /// <summary>Big centered text for countdowns and announcements, with a bouncy pop.</summary>
    public sealed class Banner
    {
        readonly Text _text;
        float _until, _shownAt;

        public Banner(Transform canvas)
        {
            _text = UiKit.Label(canvas, "", 96, TextAnchor.MiddleCenter, UiKit.AccentColor);
            _text.fontStyle = FontStyle.Bold;
            _text.horizontalOverflow = HorizontalWrapMode.Overflow;
            _text.rectTransform.Place(new Vector2(0.5f, 0.62f), new Vector2(1600, 200));
            var outline = _text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.16f, 0.08f, 0.16f, 0.95f);
            outline.effectDistance = new Vector2(4, -4);
            var shadow = _text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.1f, 0.04f, 0.1f, 0.5f);
            shadow.effectDistance = new Vector2(0, -10);
        }

        public void Show(string text, float seconds = 2f, int size = 96)
        {
            _text.text = text;
            _text.fontSize = size;
            _until = Time.time + seconds;
            _shownAt = Time.unscaledTime;
        }

        public void Tick()
        {
            if (_until > 0 && Time.time > _until) { _text.text = ""; _until = 0; }
            float t = Mathf.Clamp01((Time.unscaledTime - _shownAt) / 0.35f);
            float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f * (1f - t) + (1f - t) * 0.4f;
            _text.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }
}

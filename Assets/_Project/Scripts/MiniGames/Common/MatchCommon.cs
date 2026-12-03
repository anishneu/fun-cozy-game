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

    /// <summary>
    /// End of a match, in the mini-games' HUD style: a dimmed screen with speed lines, a big slanted
    /// headline with the reason under it, one slanted row per player (rank diamond, portrait, name,
    /// result; yours in the accent color), confetti on a win, and "Play again" / "Menu" (the game's own
    /// menu, where Back to lobby is).
    /// </summary>
    public static class ResultsScreen
    {
        public static void Show(MatchResult result, Transform parent)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log("[Results] " + result.headline + "\n" + string.Join("\n", result.lines));

            var canvas = UiKit.CreateCanvas("Results", 100, parent);
            var accent = result.localWon ? HudKit.Gold : HudKit.Hot;
            HudKit.Backdrop(canvas.transform, accent);

            var root = UiKit.Rect("Results", canvas.transform);
            root.Place(new Vector2(0.5f, 0.5f), new Vector2(1240, 900));
            root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<UiPopIn>();

            // headline: a slanted ink plate with the title, a thick accent stripe under it
            var head = HudKit.Plate(root, "Headline", HudKit.InkSolid);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(980, 118), new Vector2(0f, 1f), new Vector2(40, -10));
            HudKit.Stripe(head.rectTransform, accent, 14f, new Vector2(-18f, -12f));
            var ht = HudKit.Text(head.transform, result.headline.ToUpperInvariant(), 58, TextAnchor.MiddleLeft, HudKit.Paper);
            ht.rectTransform.Stretch(); ht.rectTransform.offsetMin = new Vector2(60, 0);
            var icon = UiKit.Icon(head.transform, result.localWon ? IconKind.Trophy : IconKind.Star, 64, accent);
            icon.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(64, 64), new Vector2(1f, 0.5f), new Vector2(-46, 0));
            icon.GetComponent<LayoutElement>().ignoreLayout = true;
            if (!string.IsNullOrEmpty(result.subtitle))
            {
                var sub = HudKit.Text(root, result.subtitle, 26, TextAnchor.MiddleLeft, HudKit.PaperDim);
                sub.rectTransform.Place(new Vector2(0f, 1f), new Vector2(1000, 40), new Vector2(0f, 1f), new Vector2(70, -150));
            }

            var list = UiKit.VStack(root, "Rows", 10, 0, TextAnchor.UpperLeft);
            list.childForceExpandWidth = false;
            list.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(1160, 560), new Vector2(0f, 1f), new Vector2(30, -205));
            if (result.rows.Count > 0)
            {
                for (int i = 0; i < result.rows.Count; i++) Row(list.transform, result.rows[i], i);
            }
            else
            {
                foreach (var line in result.lines) HudKit.Text(list.transform, line, 26, TextAnchor.MiddleLeft, HudKit.Paper).Size(width: 1100, height: 38);
            }

            // Play again (same players, same teams) or head home.
            var loader = Services.Get<SceneLoader>();
            var again = loader.Payload as MatchRequest;
            var scene = loader.CurrentScene;
            var buttons = UiKit.HStack(root, "Buttons", 24, 0, TextAnchor.MiddleRight);
            buttons.childForceExpandWidth = false;
            buttons.GetComponent<RectTransform>().Place(new Vector2(1f, 0f), new Vector2(900, 84), new Vector2(1f, 0f), new Vector2(-30, 10));
            if (scene.HasValue)
                HudKit.Button(buttons.transform, "Play again", () =>
                {
                    if (again != null) again.skipMenu = true;
                    loader.Load(scene.Value, again, "Setting up another round...");
                }, true, IconKind.Play, 30).Size(360, 78);
            if (scene.HasValue)
                HudKit.Button(buttons.transform, "Menu", () =>
                {
                    var menu = again ?? new MatchRequest { game = result.game };
                    menu.skipMenu = false;
                    menu.lastResult = result;
                    loader.Load(scene.Value, menu, "Back to the menu...");
                }, false, IconKind.Home, 30).Size(280, 78);
            else
                HudKit.Button(buttons.transform, "Lobby", () => loader.Load(SceneId.Lobby, result, "Heading home..."), true, IconKind.Home, 30).Size(280, 78);

            if (result.localWon) canvas.gameObject.AddComponent<UiConfetti>();
            Audio.Play(result.localWon ? Sfx.Win : Sfx.Lose, 1f, 1f, 0f);
        }

        static void Row(Transform parent, ResultRow r, int index)
        {
            // rows step right along the slant, like a stack of cards
            var holder = UiKit.Rect("Row", parent);
            holder.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            holder.GetComponent<LayoutElement>().preferredWidth = 1100;
            var plate = HudKit.Plate(holder, "Plate", r.isLocal ? HudKit.Hot : HudKit.Ink);
            plate.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(1040, 66), new Vector2(0f, 0.5f), new Vector2(index * 9f, 0));
            var ink = r.isLocal ? HudKit.InkSolid : HudKit.Paper;

            var dia = UiKit.Picture(plate.transform, HudKit.Diamond, r.rank >= 1 && r.rank <= 3 ? MatchSetup.RankColor(r.rank) : HudKit.PaperFaint, "Rank");
            dia.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(58, 58), new Vector2(0.5f, 0.5f), new Vector2(58, 0));
            var num = HudKit.Text(dia.transform, r.rank > 0 ? r.rank.ToString() : "-", 26, TextAnchor.MiddleCenter, r.rank is >= 1 and <= 3 ? HudKit.InkSolid : HudKit.Paper, false);
            num.rectTransform.Stretch();

            var portrait = CharacterPortrait.Create(plate.transform, r.appearance, 54, new Color(0.86f, 0.9f, 0.95f));
            portrait.Place(new Vector2(0f, 0.5f), new Vector2(54, 54), new Vector2(0.5f, 0.5f), new Vector2(128, 0));
            HudKit.RingOver(portrait, r.team == Team.Samurai ? HudKit.SamuraiRed : r.team == Team.Ninja ? HudKit.NinjaBlue : HudKit.Paper);

            var name = HudKit.Text(plate.transform, r.isLocal ? r.name + "   YOU" : r.name, 28, TextAnchor.MiddleLeft, ink, !r.isLocal);
            name.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(560, 50), new Vector2(0f, 0.5f), new Vector2(172, 0));
            var detail = HudKit.Text(plate.transform, r.detail, 24, TextAnchor.MiddleRight, r.isLocal ? HudKit.InkSolid : HudKit.PaperDim, false);
            detail.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(330, 50), new Vector2(1f, 0.5f), new Vector2(-50, 0));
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
            var back = HudKit.Backdrop(_canvas.transform, HudKit.Hot);
            _window = back.gameObject;
            GameInput.GameplayBlockers++;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var col = UiKit.Rect("Menu", back);
            col.Place(new Vector2(0.5f, 0.5f), new Vector2(560, 360));
            col.gameObject.AddComponent<CanvasGroup>();
            col.gameObject.AddComponent<UiPopIn>();
            var title = HudKit.Plate(col, "Title", HudKit.InkSolid);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(460, 96), new Vector2(0.5f, 1f));
            HudKit.Stripe(title.rectTransform, HudKit.Hot, 10f, new Vector2(-16f, -10f));
            var tt = HudKit.Text(title.transform, "PAUSED", 56, TextAnchor.MiddleCenter, HudKit.Paper);
            tt.rectTransform.Stretch();
            var resume = HudKit.Button(col, "Resume", Close, true, IconKind.Play, 28);
            resume.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(420, 72), new Vector2(0.5f, 1f), new Vector2(14, -140));
            var leave = HudKit.Button(col, "Quit to menu", () =>
            {
                Close();
                Enabled = false;
                var result = BuildLeaveResult != null ? BuildLeaveResult() : new MatchResult { headline = "You left the match." };
                var loader = Services.Get<SceneLoader>();
                var request = loader.Payload as MatchRequest;
                if (loader.CurrentScene.HasValue && request != null)
                {
                    request.skipMenu = false;
                    request.lastResult = result;
                    loader.Load(loader.CurrentScene.Value, request, "Back to the menu...");
                }
                else loader.Load(SceneId.Lobby, result, "Heading home...");
            }, false, IconKind.Home, 28);
            leave.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(420, 72), new Vector2(0.5f, 1f), new Vector2(28, -228));
        }

        void Close()
        {
            if (_window == null) return;
            Destroy(_window);
            _window = null;
            GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
            ApplyCursor();
        }

        public void ApplyCursor()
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

    /// <summary>
    /// Countdowns and announcements: big bold italic text on a slanted ink band that slashes in
    /// across the screen, with a hot accent stripe, then fades.
    /// </summary>
    public sealed class Banner
    {
        readonly Text _text;
        readonly RectTransform _band, _root;
        readonly CanvasGroup _group;
        float _until, _shownAt, _length = 1f;

        public Banner(Transform canvas)
        {
            _root = UiKit.Rect("Banner", canvas);
            _root.Place(new Vector2(0.5f, 0.62f), new Vector2(1600, 200));
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            var band = HudKit.Plate(_root, "Band", HudKit.Ink);
            _band = band.rectTransform;
            _band.Place(new Vector2(0.5f, 0.5f), new Vector2(1300, 150));
            HudKit.Stripe(_band, HudKit.Hot, 12f, new Vector2(-30f, -12f));
            _text = HudKit.Text(_root, "", 96, TextAnchor.MiddleCenter, HudKit.Paper);
            _text.rectTransform.Stretch();
            var o = _text.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.03f, 0.03f, 0.06f, 0.7f);
            o.effectDistance = new Vector2(3, -3);
        }

        public void Show(string text, float seconds = 2f, int size = 96)
        {
            _text.text = text.ToUpperInvariant();
            _text.fontSize = Mathf.RoundToInt(size * 0.85f);
            _band.sizeDelta = new Vector2(Mathf.Clamp(text.Length * size * 0.62f + 260f, 520f, 1500f), size * 1.35f);
            _until = Time.time + seconds;
            _length = Mathf.Max(0.3f, seconds);
            _shownAt = Time.unscaledTime;
        }

        public void Tick()
        {
            if (_until <= 0f) { _group.alpha = 0f; return; }
            float age = Time.unscaledTime - _shownAt;
            float left = _until - Time.time;
            if (left <= 0f) { _text.text = ""; _until = 0f; _group.alpha = 0f; return; }
            // slash in from the right, settle, fade out at the end
            float t = Mathf.Clamp01(age / 0.22f);
            float ease = 1f - (1f - t) * (1f - t) * (1f - t);
            _root.anchoredPosition = new Vector2((1f - ease) * 500f, 0f);
            _root.localScale = Vector3.one * (1f + 0.15f * (1f - ease));
            _group.alpha = Mathf.Min(ease, Mathf.Clamp01(left / 0.25f));
        }
    }
}

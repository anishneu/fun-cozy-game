using System;
using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.MiniGames
{
    /// <summary>
    /// A game's own menu, shown in the game's scene before the match (the TV in the lobby just
    /// starts the game). Over the live scene: the logo, Start game, the game's extras (Alpine
    /// Racing: Customize kart), Settings &amp; audio, Back to lobby and Exit game, and who's
    /// playing. The look follows the game's
    /// <see cref="HudKit.Theme"/>. Pages (settings, the garage, choosing a side) replace the main page, with Back.
    /// The game calls <see cref="Create"/> in Awake, adds its extras, and starts on OnStart.
    /// </summary>
    public sealed class GameMenu : MonoBehaviour
    {
        public MiniGame Game;
        public MatchRequest Request;
        /// <summary>Start game was pressed (the game either starts, or opens a page first).</summary>
        public Action OnStart;
        /// <summary>How many players the game seats (the empty seats become bots).</summary>
        public int Seats = 6;
        /// <summary>Extra buttons under Start game (text, icon, action).</summary>
        public readonly List<(string text, IconKind icon, Action onClick)> Extras = new();
        /// <summary>Named actions the smoke test can trigger (pages, picks).</summary>
        public readonly Dictionary<string, Action> DevActions = new();

        Canvas _canvas;
        RectTransform _page;
        Action _back;
        bool _blocking;

        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;

        public static GameMenu Create(MiniGame game, MatchRequest request, Action onStart)
        {
            var go = new GameObject("[GameMenu]");
            var m = go.AddComponent<GameMenu>();
            m.Game = game;
            m.Request = request;
            HudKit.Current = game == MiniGame.NinjaSamurai ? HudKit.Crown : HudKit.Racing;
            m.OnStart = onStart;
            m._canvas = UiKit.CreateCanvas("GameMenuUI", 80, go.transform);
            GameInput.GameplayBlockers++;
            m._blocking = true;
            Toasts.GameStyle = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            m.DevActions["main"] = m.ShowMain;
            m.DevActions["settings"] = m.ShowSettings;
            m.DevActions["start"] = () => m.OnStart?.Invoke();
            return m;
        }

        void Start() => ShowMain();

        void Update()
        {
            if (_page == null || _back == null) return;
            if (GameInput.Cancel.WasPressedThisFrame() && !GameInput.IsTyping) { Audio.Play(Sfx.UiClose); _back(); }
        }

        /// <summary>Hide the menu and hand the controls back to the game.</summary>
        public void Close()
        {
            if (_blocking) { GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1); _blocking = false; }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (_blocking) GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
        }

        /// <summary>The smoke test's way in (SendMessage("DevPage", name)).</summary>
        public void DevPage(string name)
        {
            if (DevActions.TryGetValue(name, out var a)) a();
        }

        RectTransform NewPage(Action back)
        {
            if (_page != null) Destroy(_page.gameObject);
            _page = UiKit.Rect("Page", _canvas.transform);
            _page.Stretch();
            _page.gameObject.AddComponent<CanvasGroup>();
            _page.gameObject.AddComponent<UiPopIn>();
            _back = back;
            return _page;
        }

        // ---------------- main page ----------------

        public void ShowMain()
        {
            var page = NewPage(null);

            // a slanted ink panel down the left, the scene showing on the right
            var side = UiKit.Picture(page, SpriteKit.Square, new Color(HudKit.Ink.r, HudKit.Ink.g, HudKit.Ink.b, 0.8f), "Side");
            side.preserveAspect = false;
            side.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(1000, 1500), new Vector2(1f, 0.5f), new Vector2(800, 0));
            side.rectTransform.localRotation = Quaternion.Euler(0, 0, HudKit.Current.Lean);
            var edge = UiKit.Picture(page, SpriteKit.Square, HudKit.Hot, "SideEdge");
            edge.preserveAspect = false;
            edge.raycastTarget = false;
            edge.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(8, 1500), new Vector2(1f, 0.5f), new Vector2(814, 0));
            edge.rectTransform.localRotation = Quaternion.Euler(0, 0, HudKit.Current.Lean);

            // the logo and the tagline
            var logoBox = UiKit.Rect("LogoBox", page);
            logoBox.Place(new Vector2(0f, 1f), new Vector2(640, 330), new Vector2(0f, 1f), new Vector2(64, -36));
            if (Logos.Fill(logoBox, Logos.For(Game)) == null)
            {
                var t = HudKit.Text(logoBox, GameInfo.Title(Game).ToUpperInvariant(), 64, TextAnchor.MiddleLeft, HudKit.Paper);
                t.rectTransform.Stretch();
            }
            var tag = UiKit.Label(page, GameInfo.Tagline(Game), 21, TextAnchor.UpperLeft, HudKit.PaperDim);
            tag.fontStyle = FontStyle.Italic;
            tag.rectTransform.Place(new Vector2(0f, 1f), new Vector2(620, 60), new Vector2(0f, 1f), new Vector2(74, -372));

            // the buttons, stepping out a little each row
            var buttons = new List<(string text, IconKind icon, Action onClick, bool primary)>
            {
                ("Start game", IconKind.Play, () => OnStart?.Invoke(), true),
            };
            foreach (var (text, icon, onClick) in Extras) buttons.Add((text, icon, onClick, false));
            buttons.Add(("Settings & audio", IconKind.Gear, ShowSettings, false));
            buttons.Add(("Back to lobby", IconKind.Home, BackToLobby, false));
            buttons.Add(("Exit game", IconKind.Door, ConfirmExit, false));
            for (int i = 0; i < buttons.Count; i++)
            {
                var (text, icon, onClick, primary) = buttons[i];
                var b = HudKit.Button(page, text, onClick, primary, icon, primary ? 30 : 25);
                b.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(primary ? 470 : 430, primary ? 80 : 64), new Vector2(0f, 1f),
                    new Vector2(70 + i * HudKit.Current.Step, -452 - (i == 0 ? 0 : 96 + (i - 1) * 76)));
            }

            BuildPlayers(page);
        }

        /// <summary>Who's playing (bottom-right): you, the friends you brought, and how many bots.</summary>
        void BuildPlayers(RectTransform page)
        {
            var people = Request != null ? Request.participants : new List<Participant>();
            int rows = Mathf.Min(people.Count, 4);
            int bots = Mathf.Max(0, Seats - people.Count);
            float h = 84 + rows * 64 + (bots > 0 ? 40 : 0);
            var card = HudKit.Plate(page, "Players", new Color(HudKit.Ink.r, HudKit.Ink.g, HudKit.Ink.b, 0.85f));
            card.rectTransform.Place(new Vector2(1f, 0f), new Vector2(470, h), new Vector2(1f, 0f), new Vector2(-60, 60));
            HudKit.Stripe(card.rectTransform, HudKit.Hot, 6f, new Vector2(-12f, -8f));
            var title = HudKit.Text(card.transform, "WHO'S PLAYING", 26, TextAnchor.MiddleLeft, HudKit.Hot);
            title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(400, 40), new Vector2(0f, 1f), new Vector2(40, -16));
            for (int i = 0; i < rows; i++)
            {
                var p = people[i];
                var row = UiKit.HStack(card.transform, "Player", 14, 0, TextAnchor.MiddleLeft);
                row.childForceExpandWidth = false;
                row.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(400, 56), new Vector2(0f, 1f), new Vector2(40 - i * 4, -68 - i * 64));
                var face = CharacterPortrait.Create(row.transform, p.appearance, 52, UiKit.PanelLight);
                face.Size(52, 52);
                HudKit.RingOver(face, p.isLocal ? HudKit.Hot : HudKit.PaperDim);
                HudKit.Text(row.transform, p.displayName, 24, TextAnchor.MiddleLeft, HudKit.Paper).Size(height: 40);
                if (p.isLocal) HudKit.Key(row.transform, "YOU", 14);
                else if (p.isFriend) HudKit.Text(row.transform, "FRIEND", 15, TextAnchor.MiddleLeft, HudKit.Gold).Size(height: 30);
            }
            if (bots > 0)
            {
                var b = UiKit.Label(card.transform, bots == 1 ? "+ 1 bot fills the empty seat" : $"+ {bots} bots fill the empty seats", 18, TextAnchor.MiddleLeft, HudKit.PaperDim);
                b.fontStyle = FontStyle.Italic;
                b.rectTransform.Place(new Vector2(0f, 0f), new Vector2(400, 30), new Vector2(0f, 0f), new Vector2(44, 16));
            }
        }

        // ---------------- pages ----------------

        /// <summary>
        /// A page over the dimmed scene: a title plate top-left, Back bottom-left (Esc too).
        /// Returns the content area to fill.
        /// </summary>
        public RectTransform ShowPage(string title, string sub, Action back)
        {
            var page = NewPage(back);
            HudKit.Backdrop(page, HudKit.Hot);
            var plate = HudKit.Plate(page, "Title", HudKit.InkSolid);
            plate.rectTransform.Place(new Vector2(0f, 1f), new Vector2(Mathf.Max(520, title.Length * 34 + 120), 92), new Vector2(0f, 1f), new Vector2(60, -44));
            HudKit.Stripe(plate.rectTransform, HudKit.Hot, 10f, new Vector2(-16f, -10f));
            var tt = HudKit.Text(plate.transform, title.ToUpperInvariant(), 50, TextAnchor.MiddleCenter, HudKit.Paper);
            tt.rectTransform.Stretch();
            if (!string.IsNullOrEmpty(sub))
            {
                var s = UiKit.Label(page, sub, 21, TextAnchor.MiddleLeft, HudKit.PaperDim);
                s.fontStyle = FontStyle.Italic;
                s.rectTransform.Place(new Vector2(0f, 1f), new Vector2(1200, 30), new Vector2(0f, 1f), new Vector2(70, -158));
            }
            var backBtn = HudKit.Button(page, "Back", () => back?.Invoke(), false, IconKind.Home, 26);
            backBtn.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(280, 70), new Vector2(0f, 0f), new Vector2(60, 50));
            var content = UiKit.Rect("Content", page);
            content.Anchor(Vector2.zero, Vector2.one);
            content.offsetMin = new Vector2(60, 150);
            content.offsetMax = new Vector2(-60, -200);
            return content;
        }

        /// <summary>An ink card to put things on (pages use them).</summary>
        public static Image Card(Transform parent, string name)
        {
            var c = UiKit.Panel(parent, name, new Color(HudKit.InkSolid.r, HudKit.InkSolid.g, HudKit.InkSolid.b, 0.86f), true, 22, false);
            var ol = UiKit.Picture(c.transform, SpriteKit.RoundedOutline(22, 2), new Color(HudKit.Paper.r, HudKit.Paper.g, HudKit.Paper.b, 0.12f), "Edge");
            ol.type = Image.Type.Sliced;
            ol.preserveAspect = false;
            ol.raycastTarget = false;
            ol.rectTransform.Stretch();
            return c;
        }

        public void ShowSettings()
        {
            var content = ShowPage("Settings & audio", GameInfo.Title(Game), ShowMain);
            var card = Card(content, "Settings");
            card.rectTransform.Place(new Vector2(0f, 1f), new Vector2(1000, 330), new Vector2(0f, 1f), new Vector2(10, 0));
            var cols = UiKit.HStack(card.transform, "Columns", 40, 0, TextAnchor.UpperLeft);
            cols.padding = new RectOffset(36, 36, 30, 30);
            cols.childForceExpandWidth = true;
            cols.GetComponent<RectTransform>().Stretch();
            var left = UiKit.VStack(cols.transform, "Audio", 10, 0, TextAnchor.UpperLeft);
            left.Size(flexWidth: 1);
            SettingsRows.AudioSliders(left.transform);
            var right = UiKit.VStack(cols.transform, "Feel", 8, 0, TextAnchor.UpperLeft);
            right.Size(flexWidth: 1);
            SettingsRows.GameFeel(right.transform);
            var note = UiKit.Label(content, "Keys can be changed in the lobby: Menu > Settings > Controls.", 18, TextAnchor.MiddleLeft, HudKit.PaperDim);
            note.rectTransform.Place(new Vector2(0f, 1f), new Vector2(1000, 30), new Vector2(0f, 1f), new Vector2(14, -350));
        }

        void BackToLobby()
        {
            Close();
            Services.Get<SceneLoader>().Load(SceneId.Lobby, Request?.lastResult, "Heading home...");
        }

        /// <summary>"Exit game?" as a dialog in the middle of the screen (Stay, or Esc, goes back).</summary>
        void ConfirmExit()
        {
            var page = NewPage(ShowMain);
            HudKit.Backdrop(page, HudKit.Hot);
            var card = Card(page, "Exit");
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(760, 250), new Vector2(0.5f, 0.5f), new Vector2(0, -30));
            var plate = HudKit.Plate(page, "Title", HudKit.InkSolid);
            plate.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(460, 88), new Vector2(0.5f, 0.5f), new Vector2(0, 140));
            HudKit.Stripe(plate.rectTransform, HudKit.Hot, 8f, new Vector2(-12f, -8f));
            var tt = HudKit.Text(plate.transform, "EXIT GAME?", 46, TextAnchor.MiddleCenter, HudKit.Paper);
            tt.rectTransform.Stretch();
            var t = UiKit.Label(card.transform, "Your room, your friends and the cat will be here when you come back.", 22, TextAnchor.MiddleCenter, HudKit.Paper);
            t.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(680, 70), new Vector2(0.5f, 1f), new Vector2(0, -44));
            var stay = HudKit.Button(card.transform, "Stay", ShowMain, false, IconKind.Home, 24);
            stay.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(270, 64), new Vector2(1f, 0f), new Vector2(-12, 36));
            var exit = HudKit.Button(card.transform, "Exit game", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, true, IconKind.Door, 24);
            exit.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(290, 64), new Vector2(0f, 0f), new Vector2(12, 36));
        }

        // ---------------- a camera that slowly circles the scene behind the menu ----------------

        /// <summary>Circle <paramref name="cam"/> around <paramref name="center"/>, the subject a little right of middle.</summary>
        public static void Orbit(Camera cam, Vector3 center, float radius, float height, float speed = 6f, float lookDown = 0.15f)
        {
            if (cam == null) return;
            float yaw = Time.unscaledTime * speed;
            var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            var pos = center + dir * radius + Vector3.up * height;
            var look = Quaternion.LookRotation(center + Vector3.up * (height * lookDown) - pos);
            // shift the view so the subject sits in the right half (the menu is on the left)
            pos -= look * Vector3.right * (radius * 0.28f);
            cam.transform.SetPositionAndRotation(pos, look);
        }
    }
}

using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>Lobby HUD (player card, sleepy meter, weather, prompt, key hints) and the friend / TV / door / pause windows.</summary>
    public sealed class LobbyUi : MonoBehaviour
    {
        LobbyDirector _dir;
        Canvas _canvas;
        Text _prompt, _weatherText, _friendsText;
        Image _weatherIcon;
        RectTransform _sleepFill;
        GameObject _promptBox, _openMenu;

        public bool MenuOpen => _openMenu != null;

        public void Init(LobbyDirector dir)
        {
            _dir = dir;
            _canvas = UiKit.CreateCanvas("LobbyUI", 20, transform);

            // ---- Player card (top-left) ----
            var card = UiKit.Panel(_canvas.transform, "PlayerCard", UiKit.PanelColor, false, 26);
            card.rectTransform.Place(new Vector2(0, 1), new Vector2(430, 112), new Vector2(0, 1), new Vector2(28, -28));
            var row = UiKit.HStack(card.transform, "Row", 16, 14, TextAnchor.MiddleLeft);
            row.GetComponent<RectTransform>().Stretch();
            var profile = Services.Get<ProfileService>().Current;
            CharacterPortrait.Create(row.transform, profile?.appearance, 84);
            var info = UiKit.VStack(row.transform, "Info", 6, 0, TextAnchor.MiddleLeft);
            info.Size(flexWidth: 1);
            UiKit.Title(info.transform, dir.PlayerName, 30).Size(height: 36);
            var sleepRow = UiKit.HStack(info.transform, "Sleepy", 8, 0, TextAnchor.MiddleLeft);
            UiKit.Icon(sleepRow.transform, IconKind.Moon, 24, UiKit.LavenderColor);
            UiKit.Bar(sleepRow.transform, UiKit.LavenderColor, out _sleepFill, 14).Size(220, 14);
            sleepRow.Size(height: 28);

            // ---- Status chips (top-center) ----
            var chips = UiKit.HStack(_canvas.transform, "Chips", 12, 0, TextAnchor.MiddleCenter);
            chips.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(700, 56), new Vector2(0.5f, 1f), new Vector2(0, -32));
            var weather = UiKit.Pill(chips.transform, "Sunny", UiKit.PanelColor, IconKind.Sun, 24);
            _weatherIcon = weather.GetComponentsInChildren<Image>().First(i => i.gameObject != weather.gameObject);
            _weatherText = weather.GetComponentInChildren<Text>();
            var friends = UiKit.Pill(chips.transform, "", UiKit.PanelColor, IconKind.Person, 24);
            _friendsText = friends.GetComponentInChildren<Text>();

            // ---- Key hints (top-right) ----
            var hints = UiKit.Panel(_canvas.transform, "Hints", new Color(0.12f, 0.09f, 0.15f, 0.6f), false, 20, false);
            hints.rectTransform.Place(new Vector2(1, 1), new Vector2(300, 196), new Vector2(1, 1), new Vector2(-28, -28));
            var hintStack = UiKit.VStack(hints.transform, "Rows", 8, 14);
            hintStack.GetComponent<RectTransform>().Stretch();
            Hint(hintStack.transform, "Move", "WASD");
            Hint(hintStack.transform, "Interact", "E");
            Hint(hintStack.transform, "Wave / cheer / dance", "1", "2", "3");
            Hint(hintStack.transform, "Menu", "Esc");

            // ---- Prompt (bottom-center) ----
            var prompt = UiKit.Panel(_canvas.transform, "Prompt", UiKit.PanelColor, false, 26);
            prompt.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(600, 70), new Vector2(0.5f, 0), new Vector2(0, 44));
            var pr = UiKit.HStack(prompt.transform, "Row", 14, 0, TextAnchor.MiddleCenter);
            pr.padding = new RectOffset(22, 26, 10, 10);
            pr.GetComponent<RectTransform>().Stretch();
            UiKit.KeyCap(pr.transform, "E", 26);
            _prompt = UiKit.Label(pr.transform, "", 28, TextAnchor.MiddleLeft);
            _prompt.fontStyle = FontStyle.Bold;
            _prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fit = prompt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            prompt.gameObject.AddComponent<UiBob>().Amplitude = 4f;
            _promptBox = prompt.gameObject;
            _promptBox.SetActive(false);
        }

        static void Hint(Transform parent, string label, params string[] keys)
        {
            var row = UiKit.HStack(parent, label, 6, 0, TextAnchor.MiddleLeft);
            foreach (var k in keys) UiKit.KeyCap(row.transform, k, 18);
            UiKit.Label(row.transform, label, 20, TextAnchor.MiddleLeft, UiKit.MutedText).Size(flexWidth: 1);
            row.Size(height: 34);
        }

        void Update()
        {
            if (_dir == null || _dir.PlayerController == null) return;
            var pc = _dir.PlayerController;
            _sleepFill.anchorMax = new Vector2(Mathf.Clamp01(pc.Drowsiness), 1f);

            if (_dir.Weather != null)
            {
                var w = _dir.Weather.Current;
                // A clear sky reads as "Sunny" by day, "Sunset" at dusk and "Clear night" after dark.
                float ev = _dir.Weather.Evening;
                bool night = w == Weather.Sunny && ev > 0.8f;
                _weatherText.text = w != Weather.Sunny ? w.ToString() : night ? "Clear night" : ev > 0.5f ? "Sunset" : "Sunny";
                _weatherIcon.sprite = SpriteKit.Icon(w == Weather.Rainy ? IconKind.Drop : w == Weather.Snowy ? IconKind.Snow : w == Weather.Windy ? IconKind.Cloud : night ? IconKind.Moon : IconKind.Sun);
                _weatherIcon.color = w == Weather.Sunny ? UiKit.GoldColor : w == Weather.Rainy ? new Color(0.6f, 0.78f, 1f) : Color.white;
            }
            int count = _dir.Friends.Count(f => !f.IsLeaving);
            _friendsText.text = count == 0 ? "Nobody's over" : count == 1 ? "1 friend over" : $"{count} friends over";

            string prompt = null;
            bool showKey = true;
            if (!MenuOpen)
            {
                if (pc.IsSleeping) { prompt = "Sleeping... press any key to wake up"; showKey = false; }
                else if (pc.IsDozingOff) { prompt = "Dozing off... move to fight it!"; showKey = false; }
                else if (_dir.Player.Spot != null && _dir.Player.Spot.Kind != SpotKind.Coffee) prompt = "Get up";
                else if (pc.Focus != null) prompt = pc.Focus.Prompt(_dir.Player);
            }
            _promptBox.SetActive(prompt != null);
            if (prompt != null)
            {
                _prompt.text = prompt;
                _promptBox.transform.GetChild(0).GetChild(0).gameObject.SetActive(showKey);
            }

            if (GameInput.Cancel.WasPressedThisFrame())
            {
                if (MenuOpen) CloseMenu();
                else OpenPauseMenu();
            }
        }

        // ---------- Menus ----------

        VerticalLayoutGroup OpenWindow(string title, Vector2 size, IconKind icon)
        {
            CloseMenu();
            var stack = UiKit.Window(_canvas.transform, title, size, out _openMenu, icon);
            GameInput.GameplayBlockers++;
            return stack;
        }

        public void CloseMenu()
        {
            if (_openMenu == null) return;
            Destroy(_openMenu);
            _openMenu = null;
            GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
        }

        void OnDestroy()
        {
            if (_openMenu != null) GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
        }

        public void OpenFriendMenu(NpcFriendBrain friend)
        {
            var o = friend.Occupant;
            var stack = OpenWindow(o.DisplayName, new Vector2(760, 520), IconKind.None);

            var head = UiKit.HStack(stack.transform, "About", 20, 0, TextAnchor.MiddleLeft);
            CharacterPortrait.Create(head.transform, o.Friend != null ? o.Friend.appearance : null, 120, UiKit.PanelLight);
            var text = o.Friend != null && !string.IsNullOrEmpty(o.Friend.personality) ? o.Friend.personality : "A good friend.";
            UiKit.Label(head.transform, text, 26, TextAnchor.MiddleLeft, UiKit.TextColor).Size(flexWidth: 1);
            head.Size(height: 130);

            var buttons = UiKit.HStack(stack.transform, "Actions", 12, 0, TextAnchor.MiddleCenter);
            buttons.childForceExpandWidth = true;
            UiKit.Button(buttons.transform, "Chat", () =>
            {
                CloseMenu();
                friend.LookAt(_dir.Player.transform.position + Vector3.up, 4f);
                _dir.Player.Motor.FaceNow(o.transform.position - _dir.Player.transform.position);
                o.SayTopic(DialogueTopic.SmallTalk, _dir.PlayerName);
            }, 26, UiKit.ButtonColor, IconKind.Chat).Size(height: 70, flexWidth: 1);

            UiKit.Button(buttons.transform, "Wave", () =>
            {
                CloseMenu();
                _dir.Player.Motor.FaceNow(o.transform.position - _dir.Player.transform.position);
                _dir.Player.Anim.PlayOneShot(CharacterPose.Wave, 1.6f);
                o.Anim.PlayOneShot(CharacterPose.Wave, 1.6f);
                friend.LookAt(_dir.Player.transform.position + Vector3.up, 2.5f);
            }, 26, UiKit.ButtonColor, IconKind.Hand).Size(height: 70, flexWidth: 1);

            UiKit.Button(buttons.transform, friend.InvitedToPlay ? "Skip next game" : "Invite to play", () =>
            {
                CloseMenu();
                friend.InvitedToPlay = !friend.InvitedToPlay;
                if (friend.InvitedToPlay) o.SayTopic(DialogueTopic.InviteAccepted);
                else o.Say("Aw, okay. I'll cheer for you!");
            }, 26, UiKit.ButtonColor, IconKind.Tv).Size(height: 70, flexWidth: 1);

            UiKit.Spacer(stack.transform);
            UiKit.Button(stack.transform, "Close", CloseMenu, 24, UiKit.PanelLight).Size(height: 56);
        }

        public void OpenTvMenu()
        {
            var stack = OpenWindow("Game night!", new Vector2(1180, 780), IconKind.Tv);
            UiKit.Label(stack.transform, "Pick a game. Friends you invite come along, and bots fill the empty seats.", 24, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 34);

            var cards = UiKit.HStack(stack.transform, "Cards", 24, 0, TextAnchor.UpperCenter);
            cards.childForceExpandWidth = true;
            cards.Size(height: 380);

            var kart = UiKit.Card(cards.transform, new Color(0.42f, 0.3f, 0.36f, 1f), () => { CloseMenu(); _dir.StartMatch(MiniGame.Kart, Team.None); }, out var kartBg);
            kartBg.Size(flexWidth: 1);
            UiKit.Icon(kart.transform, IconKind.Kart, 120, UiKit.AccentColor);
            UiKit.Title(kart.transform, "Kart Racing", 38, TextAnchor.MiddleCenter).Size(height: 48);
            UiKit.Label(kart.transform, "3 laps. Boost pads, turbo and shells.\nFirst across the line wins!", 22, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 64);
            UiKit.Spacer(kart.transform);
            var play = UiKit.Button(kart.transform, "Race!", () => { CloseMenu(); _dir.StartMatch(MiniGame.Kart, Team.None); }, 28, UiKit.AccentColor, IconKind.Flag);
            play.GetComponentInChildren<Text>().color = UiKit.DarkText;
            play.Size(height: 66);

            var nvs = UiKit.Card(cards.transform, new Color(0.3f, 0.28f, 0.4f, 1f), null, out var nvsBg);
            nvsBg.Size(flexWidth: 1);
            UiKit.Icon(nvs.transform, IconKind.Crown, 120, UiKit.GoldColor);
            UiKit.Title(nvs.transform, "Ninja vs Samurai", 38, TextAnchor.MiddleCenter).Size(height: 48);
            UiKit.Label(nvs.transform, "Ninjas steal the crown from the glass cage.\nSamurai guard it until time runs out.", 22, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 64);
            UiKit.Spacer(nvs.transform);
            var teams = UiKit.HStack(nvs.transform, "Teams", 12, 0, TextAnchor.MiddleCenter);
            teams.childForceExpandWidth = true;
            UiKit.Button(teams.transform, "Ninja", () => { CloseMenu(); _dir.StartMatch(MiniGame.NinjaSamurai, Team.Ninja); }, 26, new Color(0.24f, 0.26f, 0.42f), IconKind.Shuriken).Size(height: 66, flexWidth: 1);
            UiKit.Button(teams.transform, "Samurai", () => { CloseMenu(); _dir.StartMatch(MiniGame.NinjaSamurai, Team.Samurai); }, 26, new Color(0.62f, 0.26f, 0.26f), IconKind.Sword).Size(height: 66, flexWidth: 1);

            UiKit.Label(stack.transform, "Who's playing? (click to toggle)", 22, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 30);
            var friendsRow = UiKit.HStack(stack.transform, "Friends", 12, 0, TextAnchor.MiddleCenter);
            friendsRow.Size(height: 110);
            int count = 0;
            foreach (var f in _dir.Friends)
            {
                if (f.IsLeaving || f.IsArriving) continue;
                count++;
                FriendChip(friendsRow.transform, f);
            }
            if (count == 0) UiKit.Label(friendsRow.transform, "Nobody's over yet. Bots will play with you!", 24, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 60);

            UiKit.Button(stack.transform, "Close", CloseMenu, 24, UiKit.PanelLight).Size(height: 54);
        }

        void FriendChip(Transform parent, NpcFriendBrain brain)
        {
            var chip = UiKit.Panel(parent, "Chip", UiKit.PanelLight, true, 20);
            chip.Size(130, 104);
            var col = UiKit.VStack(chip.transform, "Col", 2, 6, TextAnchor.MiddleCenter);
            col.GetComponent<RectTransform>().Stretch();
            col.childForceExpandWidth = false;
            var portrait = CharacterPortrait.Create(col.transform, brain.Occupant.Friend != null ? brain.Occupant.Friend.appearance : null, 58);
            var name = UiKit.Label(col.transform, brain.Occupant.DisplayName, 20, TextAnchor.MiddleCenter);
            name.fontStyle = FontStyle.Bold;
            name.Size(height: 24);
            var check = UiKit.Icon(chip.transform, IconKind.Heart, 26, UiKit.RoseColor);
            check.GetComponent<LayoutElement>().ignoreLayout = true;
            check.rectTransform.Place(new Vector2(1, 1), new Vector2(26, 26), new Vector2(1, 1), new Vector2(-6, -6));

            void Refresh()
            {
                chip.color = brain.InvitedToPlay ? UiKit.PanelLight : new Color(0.12f, 0.1f, 0.14f, 0.9f);
                check.enabled = brain.InvitedToPlay;
                portrait.GetComponent<Image>().color = brain.InvitedToPlay ? new Color(1f, 0.86f, 0.74f) : new Color(0.5f, 0.45f, 0.5f);
            }
            Refresh();
            var btn = chip.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => { brain.InvitedToPlay = !brain.InvitedToPlay; Refresh(); });
            chip.gameObject.AddComponent<UiHover>();
        }

        public void OpenDoorMenu()
        {
            var invites = Services.Get<IInviteService>();
            var stack = OpenWindow("Front door", new Vector2(820, 720), IconKind.Door);

            Section(stack.transform, "Invite a real friend", IconKind.Heart);
            var codeLabel = UiKit.Label(stack.transform, invites.IsOnline ? "Create a code and send it to a friend." : "Online play is coming in Phase 5. You can preview a code.", 22, TextAnchor.MiddleLeft, UiKit.MutedText);
            codeLabel.Size(height: 58);
            UiKit.Button(stack.transform, "Create invite code", async () =>
            {
                codeLabel.text = "Creating...";
                var r = await invites.CreateInviteAsync();
                if (codeLabel != null) codeLabel.text = r.Success ? $"<b><size=34>{r.Code}</size></b>\n{r.Message}" : r.Message;
            }, 24, UiKit.ButtonColor, IconKind.Star).Size(height: 58);
            codeLabel.supportRichText = true;

            Section(stack.transform, "Join a friend's room", IconKind.Home);
            var joinRow = UiKit.HStack(stack.transform, "JoinRow", 10);
            string code = "";
            UiKit.TextInput(joinRow.transform, "", 12, s => code = s, "Enter code").Size(height: 54, flexWidth: 1);
            var joinStatus = UiKit.Label(stack.transform, "", 20, TextAnchor.MiddleLeft, UiKit.MutedText);
            UiKit.Button(joinRow.transform, "Join", async () =>
            {
                joinStatus.text = "Joining...";
                var r = await invites.JoinAsync(code.Trim().ToUpperInvariant());
                if (joinStatus != null) joinStatus.text = r.Message;
            }, 24, UiKit.ButtonColor, IconKind.Play).Size(width: 150, height: 54);
            joinRow.Size(height: 56);
            joinStatus.Size(height: 44);

            UiKit.Button(stack.transform, "Call an NPC friend over", () =>
            {
                CloseMenu();
                if (!_dir.TryCallFriendOver()) Toasts.Show("Everyone's already here!", 2.5f, null, IconKind.Heart);
            }, 24, UiKit.MintColor * 0.75f, IconKind.Person).Size(height: 58);

            UiKit.Spacer(stack.transform);
            UiKit.Button(stack.transform, "Close", CloseMenu, 24, UiKit.PanelLight).Size(height: 54);
        }

        static void Section(Transform parent, string title, IconKind icon)
        {
            var row = UiKit.HStack(parent, title, 10, 0, TextAnchor.MiddleLeft);
            UiKit.Icon(row.transform, icon, 28, UiKit.AccentColor);
            UiKit.Title(row.transform, title, 28).Size(flexWidth: 1);
            row.Size(height: 38);
        }

        void OpenPauseMenu()
        {
            var stack = OpenWindow("Paused", new Vector2(560, 470), IconKind.Moon);
            UiKit.Button(stack.transform, "Resume", CloseMenu, 26, UiKit.AccentColor, IconKind.Play).GetComponentInChildren<Text>().color = UiKit.DarkText;
            stack.transform.GetChild(stack.transform.childCount - 1).GetComponent<Button>().Size(height: 66);
            UiKit.Button(stack.transform, "Edit my character", () =>
            {
                CloseMenu();
                Services.Get<SceneLoader>().Load(SceneId.CharacterCreator);
            }, 26, UiKit.ButtonColor, IconKind.Person).Size(height: 66);
            UiKit.Button(stack.transform, "Quit game", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, 26, UiKit.ButtonColor, IconKind.Door).Size(height: 66);
        }
    }
}

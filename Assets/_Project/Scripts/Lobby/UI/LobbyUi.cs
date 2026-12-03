using System;
using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Lobby HUD and windows. The player card (top-left) opens your profile (LobbyUi.Profile.cs:
    /// banner, customize, settings, exit); the menu button (top-right) slides in a drawer with the
    /// friend list, settings and exit (LobbyUi.Drawer.cs). The status capsule (with the who's-here
    /// list) and the interact bubble are in LobbyUi.Hud.cs. Also the bottom prompt (sleeping), and the
    /// friend, TV (game night) and front door windows.
    /// </summary>
    public sealed partial class LobbyUi : MonoBehaviour
    {
        LobbyDirector _dir;
        Canvas _canvas;
        Text _prompt, _weatherText, _friendsText;
        Image _weatherIcon;
        RectTransform _sleepFill, _card;
        GameObject _promptBox, _openMenu;

        public bool MenuOpen => _openMenu != null;

        static PlayerProfile Profile => Services.Get<ProfileService>().Current;

        public void Init(LobbyDirector dir)
        {
            _dir = dir;
            _canvas = UiKit.CreateCanvas("LobbyUI", 20, transform);

            BuildPlayerCard();

            // ---- Status capsule (top-center): weather and who's over (LobbyUi.Hud.cs) ----
            BuildStatus();

            // ---- Menu button (top-right): opens the drawer ----
            var menu = RoundButton(_canvas.transform, "Menu", 72, OpenDrawer);
            menu.GetComponent<RectTransform>().Place(new Vector2(1, 1), new Vector2(72, 72), new Vector2(1, 1), new Vector2(-30, -30));
            for (int i = 0; i < 3; i++)
            {
                var bar = UiKit.Picture(menu.transform, SpriteKit.Rounded(4), UiKit.TextColor, "Line");
                bar.type = Image.Type.Sliced;
                bar.preserveAspect = false;
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(i == 1 ? 26 : 32, 5), offset: new Vector2(i == 1 ? -3 : 0, 11 - i * 11));
            }

            // ---- Prompt (bottom-center) ----
            var prompt = UiKit.Panel(_canvas.transform, "Prompt", UiKit.PanelColor, false, 26);
            prompt.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(600, 70), new Vector2(0.5f, 0), new Vector2(0, 44));
            var pr = UiKit.HStack(prompt.transform, "Row", 14, 0, TextAnchor.MiddleCenter);
            pr.padding = new RectOffset(22, 26, 10, 10);
            pr.GetComponent<RectTransform>().Stretch();
            _prompt = UiKit.Label(pr.transform, "", 28, TextAnchor.MiddleLeft);
            _prompt.fontStyle = FontStyle.Bold;
            _prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
            var fit = prompt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            prompt.gameObject.AddComponent<UiBob>().Amplitude = 4f;
            _promptBox = prompt.gameObject;
            _promptBox.SetActive(false);

            // ---- Interact bubble: what E would do, in a little speech bubble over the thing ----
            BuildBubble();
        }

        /// <summary>The player card (top-left): portrait, name, sleepy meter. Click it for your profile.</summary>
        void BuildPlayerCard()
        {
            if (_card != null) Destroy(_card.gameObject);
            var card = UiKit.KitPanel(_canvas.transform, "PlayerCard", true);
            _card = card.rectTransform;
            _card.Place(new Vector2(0, 1), new Vector2(460, 150), new Vector2(0, 1), new Vector2(28, -24));
            _card.SetAsFirstSibling();
            var row = UiKit.HStack(card.transform, "Row", 16, 30, TextAnchor.MiddleLeft);
            row.GetComponent<RectTransform>().Stretch();
            var portrait = AvatarView.Create(row.transform, Profile, 82, UiKit.PanelLight);
            portrait.Size(82, 82);
            HudKit.RingOver(portrait, UiKit.AccentColor);
            var info = UiKit.VStack(row.transform, "Info", 2, 0, TextAnchor.MiddleLeft);
            info.Size(flexWidth: 1);
            UiKit.Title(info.transform, Profile?.displayName ?? _dir.PlayerName, 28).Size(height: 32);
            var sleepRow = UiKit.HStack(info.transform, "Sleepy", 8, 0, TextAnchor.MiddleLeft);
            UiKit.Icon(sleepRow.transform, IconKind.Moon, 22, UiKit.LavenderColor);
            UiKit.Bar(sleepRow.transform, UiKit.LavenderColor, out _sleepFill, 14).Size(200, 14);
            sleepRow.Size(height: 24);
            var hint = UiKit.Label(info.transform, "View profile", 16, TextAnchor.MiddleLeft, UiKit.AccentColor);
            hint.Size(height: 18);
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
            colors.colorMultiplier = 1.2f;
            btn.colors = colors;
            btn.onClick.AddListener(() => OpenProfile(0));
            card.gameObject.AddComponent<UiHover>().HoverScale = 1.03f;
        }

        void Update()
        {
            if (_dir == null || _dir.PlayerController == null) return;
            var pc = _dir.PlayerController;
            _sleepFill.anchorMax = new Vector2(Mathf.Clamp01(pc.Drowsiness), 1f);

            UpdateStatus();

            // what E would do shows in a bubble over the thing (or over you: "Get up");
            // the box at the bottom is only for sleeping and dozing off
            string prompt = null;
            bool bubble = false;
            if (!MenuOpen)
            {
                if (pc.IsSleeping) prompt = "Sleeping... press any key to wake up";
                else if (pc.IsDozingOff) prompt = "Dozing off... move to fight it!";
                else if (_dir.Player.Spot != null && _dir.Player.Spot.Kind != SpotKind.Coffee) bubble = ShowBubble(_dir.Player, "Get up");
                else if (pc.Focus != null) bubble = ShowBubble(pc.Focus, pc.Focus.Prompt(_dir.Player));
            }
            if (!bubble) HideBubble();
            _promptBox.SetActive(prompt != null);
            if (prompt != null) _prompt.text = prompt;

            // Esc: close whatever is open, otherwise slide in the menu drawer.
            if (GameInput.Cancel.WasPressedThisFrame() && !GameInput.Rebinding && !_rebindJustEnded && !GameInput.IsTyping && Time.frameCount - _typingEndedFrame > 1)
            {
                if (MenuOpen) CloseMenu();
                else OpenDrawer();
            }
            _rebindJustEnded = GameInput.Rebinding;
        }

        bool _rebindJustEnded;

        // ---------- Windows ----------

        VerticalLayoutGroup OpenWindow(string title, Vector2 size, IconKind icon)
        {
            CloseMenu();
            var stack = UiKit.Window(_canvas.transform, title, size, out _openMenu, icon);
            GameInput.GameplayBlockers++;
            Audio.Play(Sfx.UiOpen);
            CloseX(stack.transform.parent, CloseMenu);
            return stack;
        }

        /// <summary>A plain kit panel window (for custom layouts), with the dim and a close button.</summary>
        RectTransform OpenPanel(Vector2 size)
        {
            CloseMenu();
            var dim = UiKit.Rect("Window", _canvas.transform);
            dim.Stretch();
            dim.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.03f, 0.09f, 0.55f);
            _openMenu = dim.gameObject;
            GameInput.GameplayBlockers++;
            Audio.Play(Sfx.UiOpen);
            var panel = UiKit.KitPanel(dim, "Panel");
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), size);
            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<UiPopIn>();
            CloseX(panel.transform, CloseMenu);
            return panel.rectTransform;
        }

        public void CloseMenu()
        {
            DiscardUnsavedKeys();
            if (_openMenu == null) return;
            Audio.Play(Sfx.UiClose);
            Destroy(_openMenu);
            _openMenu = null;
            GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
        }

        void OnDestroy()
        {
            if (_openMenu != null) GameInput.GameplayBlockers = Mathf.Max(0, GameInput.GameplayBlockers - 1);
        }

        /// <summary>A round teal button (the menu button, the windows' close button).</summary>
        static Button RoundButton(Transform parent, string name, float size, Action onClick)
        {
            var img = UiKit.Picture(parent, SpriteKit.Circle, UiKit.ButtonColor, name);
            img.raycastTarget = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            var ring = UiKit.Picture(img.transform, HudKit.ThinRing, new Color(UiKit.GoldColor.r, UiKit.GoldColor.g, UiKit.GoldColor.b, 0.85f), "Ring");
            ring.rectTransform.Stretch();
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            colors.colorMultiplier = 1.3f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());
            img.gameObject.AddComponent<UiHover>().HoverScale = 1.08f;
            img.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.35f);
            return btn;
        }

        /// <summary>The X in a window's top-right corner.</summary>
        static void CloseX(Transform panel, Action onClick)
        {
            var b = RoundButton(panel, "Close", 54, onClick);
            var rt = b.GetComponent<RectTransform>();
            rt.Place(new Vector2(1, 1), new Vector2(54, 54), new Vector2(0.5f, 0.5f), new Vector2(-40, -40));
            b.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            for (int i = 0; i < 2; i++)
            {
                var bar = UiKit.Picture(b.transform, SpriteKit.Rounded(4), UiKit.TextColor, "X");
                bar.type = Image.Type.Sliced;
                bar.preserveAspect = false;
                bar.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(24, 5));
                bar.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 45f : -45f);
            }
        }

        public void OpenFriendMenu(NpcFriendBrain friend)
        {
            var o = friend.Occupant;
            var stack = OpenWindow(o.DisplayName, new Vector2(780, 470), IconKind.None);

            var head = UiKit.HStack(stack.transform, "About", 20, 0, TextAnchor.MiddleLeft);
            var p = CharacterPortrait.Create(head.transform, o.Friend != null ? o.Friend.appearance : null, 120, UiKit.PanelLight);
            HudKit.RingOver(p, UiKit.AccentColor);
            var text = o.Friend != null && !string.IsNullOrEmpty(o.Friend.personality) ? o.Friend.personality : "A good friend.";
            UiKit.Label(head.transform, text, 24, TextAnchor.MiddleLeft, UiKit.TextColor).Size(flexWidth: 1);
            head.Size(height: 130);
            UiKit.Spacer(stack.transform);

            var buttons = UiKit.HStack(stack.transform, "Actions", 12, 0, TextAnchor.MiddleCenter);
            buttons.childForceExpandWidth = true;
            UiKit.Button(buttons.transform, "Chat", () =>
            {
                CloseMenu();
                friend.LookAt(_dir.Player.transform.position + Vector3.up, 4f);
                _dir.Player.Motor.FaceNow(o.transform.position - _dir.Player.transform.position);
                o.SayTopic(DialogueTopic.SmallTalk, _dir.PlayerName);
            }, 22, UiKit.ButtonColor, IconKind.Chat).Size(height: 54, flexWidth: 1);

            UiKit.Button(buttons.transform, "Wave", () =>
            {
                CloseMenu();
                _dir.Player.Motor.FaceNow(o.transform.position - _dir.Player.transform.position);
                _dir.Player.Anim.PlayOneShot(CharacterPose.Wave, 1.6f);
                o.Anim.PlayOneShot(CharacterPose.Wave, 1.6f);
                friend.LookAt(_dir.Player.transform.position + Vector3.up, 2.5f);
            }, 22, UiKit.ButtonColor, IconKind.Hand).Size(height: 54, flexWidth: 1);

            UiKit.Button(buttons.transform, friend.InvitedToPlay ? "Skip next game" : "Invite to play", () =>
            {
                CloseMenu();
                friend.InvitedToPlay = !friend.InvitedToPlay;
                if (friend.InvitedToPlay) o.SayTopic(DialogueTopic.InviteAccepted);
                else o.Say("Aw, okay. I'll cheer for you!");
            }, 22, UiKit.AccentColor, IconKind.Tv).Size(height: 54, flexWidth: 1);
            buttons.Size(height: 58);
        }

        // ---------- Game night (the TV) ----------

        public void OpenTvMenu()
        {
            var stack = OpenWindow("Game night", new Vector2(1180, 800), IconKind.Tv);
            stack.spacing = 16;
            UiKit.Label(stack.transform, "Pick a game. Friends you invite come along; bots fill the empty seats.", 22, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 30);

            var cards = UiKit.HStack(stack.transform, "Cards", 24, 0, TextAnchor.UpperCenter);
            cards.childForceExpandWidth = true;
            cards.Size(height: 396);

            var kart = GameCard(cards.transform, GameArt.KartHero, GameInfo.Title(MiniGame.Kart), "3 laps along the coast. Drifts, boost pads, turbos and shells.\nFirst over the line wins!", Logos.For(MiniGame.Kart));
            var go = UiKit.HStack(kart, "Go", 0, 0, TextAnchor.MiddleCenter);
            go.childForceExpandWidth = false;
            go.Size(height: 56);
            UiKit.Button(go.transform, "Play", () => { CloseMenu(); _dir.StartMatch(MiniGame.Kart, Team.None); }, 22, UiKit.AccentColor, IconKind.Flag).Size(230, 54);

            var nvs = GameCard(cards.transform, GameArt.DuelHero, GameInfo.Title(MiniGame.NinjaSamurai), "Ninjas break the cage and run off with the crown.\nSamurai guard it until the timer runs out.", Logos.For(MiniGame.NinjaSamurai));
            var teams = UiKit.HStack(nvs, "Teams", 14, 0, TextAnchor.MiddleCenter);
            teams.childForceExpandWidth = false;
            UiKit.Button(teams.transform, "Play", () => { CloseMenu(); _dir.StartMatch(MiniGame.NinjaSamurai, Team.None); }, 22, UiKit.AccentColor, IconKind.Crown).Size(230, 54);
            teams.Size(height: 56);

            // who's coming along
            var who = UiKit.HStack(stack.transform, "Who", 10, 0, TextAnchor.MiddleCenter);
            UiKit.Icon(who.transform, IconKind.Person, 24, UiKit.AccentColor);
            UiKit.Label(who.transform, "Who's playing?  Click a friend to invite or skip them.", 21, TextAnchor.MiddleLeft, UiKit.MutedText);
            who.childForceExpandWidth = false;
            who.Size(height: 30);
            var friendsRow = UiKit.HStack(stack.transform, "Friends", 14, 0, TextAnchor.MiddleCenter);
            friendsRow.childForceExpandWidth = false;
            friendsRow.Size(height: 140);
            int count = 0;
            foreach (var f in _dir.Friends)
            {
                if (f.IsLeaving || f.IsArriving) continue;
                count++;
                FriendChip(friendsRow.transform, f);
            }
            if (count == 0) UiKit.Label(friendsRow.transform, "Nobody's over yet. Bots will play with you!", 22, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 60);
        }

        /// <summary>A game card: its animated hero art, the name, a short description; buttons go at the bottom.</summary>
        static Transform GameCard(Transform parent, System.Func<Transform, RectTransform> hero, string title, string text, Sprite logo = null)
        {
            var bg = UiKit.Panel(parent, "Card " + title, new Color(0.05f, 0.11f, 0.12f, 0.75f), false, 26, false);
            bg.Size(height: 396, flexWidth: 1);
            var outline = UiKit.Picture(bg.transform, SpriteKit.RoundedOutline(26, 3), new Color(UiKit.GoldColor.r, UiKit.GoldColor.g, UiKit.GoldColor.b, 0.55f), "Outline");
            outline.type = Image.Type.Sliced;
            outline.preserveAspect = false;
            outline.rectTransform.Stretch();
            var col = UiKit.VStack(bg.transform, "Col", 8, 18, TextAnchor.UpperCenter);
            col.GetComponent<RectTransform>().Stretch();
            col.childForceExpandWidth = true;
            if (logo != null)
            {
                var box = UiKit.Rect("LogoBox", col.transform);
                box.Size(height: 226);
                Logos.Fill(box, logo);
                box.gameObject.AddComponent<UiHover>().HoverScale = 1.04f;
            }
            else
            {
                hero(col.transform);
                UiKit.Title(col.transform, title, 32, TextAnchor.MiddleCenter, UiKit.TextColor).Size(height: 40);
            }
            UiKit.Label(col.transform, text, 19, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 52);
            UiKit.Spacer(col.transform);
            return col.transform;
        }

        void FriendChip(Transform parent, NpcFriendBrain brain)
        {
            var chip = UiKit.Panel(parent, "Chip", new Color(0.05f, 0.11f, 0.12f, 0.75f), true, 22, false);
            chip.Size(132, 136);
            var col = UiKit.VStack(chip.transform, "Col", 4, 10, TextAnchor.MiddleCenter);
            col.GetComponent<RectTransform>().Stretch();
            col.childForceExpandWidth = false;
            var portrait = CharacterPortrait.Create(col.transform, brain.Occupant.Friend != null ? brain.Occupant.Friend.appearance : null, 70, UiKit.PanelLight);
            portrait.Size(70, 70);
            var ring = HudKit.RingOver(portrait, UiKit.AccentColor);
            var name = UiKit.Label(col.transform, brain.Occupant.DisplayName, 19, TextAnchor.MiddleCenter);
            name.fontStyle = FontStyle.Bold;
            name.Size(height: 22);
            var state = UiKit.Label(col.transform, "", 15, TextAnchor.MiddleCenter, UiKit.MutedText);
            state.Size(height: 18);

            void Refresh()
            {
                bool on = brain.InvitedToPlay;
                ring.color = on ? UiKit.AccentColor : new Color(1f, 1f, 1f, 0.15f);
                portrait.GetComponent<Image>().color = on ? UiKit.PanelLight : new Color(0.3f, 0.3f, 0.32f);
                portrait.GetComponentsInChildren<Image>()[1].color = on ? Color.white : new Color(0.55f, 0.55f, 0.6f);
                state.text = on ? "Playing" : "Watching";
                state.color = on ? UiKit.AccentColor : UiKit.MutedText;
            }
            Refresh();
            var btn = chip.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => { brain.InvitedToPlay = !brain.InvitedToPlay; Refresh(); });
            chip.gameObject.AddComponent<UiHover>();
        }

        // ---------- Front door ----------

        public void OpenDoorMenu()
        {
            var invites = Services.Get<IInviteService>();
            var stack = OpenWindow("Front door", new Vector2(820, 680), IconKind.Door);

            Section(stack.transform, "Invite a real friend", IconKind.Heart);
            var codeLabel = UiKit.Label(stack.transform, invites.IsOnline ? "Create a code and send it to a friend." : "Online play is coming in Phase 5. You can preview a code.", 22, TextAnchor.MiddleLeft, UiKit.MutedText);
            codeLabel.Size(height: 58);
            UiKit.Button(stack.transform, "Create invite code", async () =>
            {
                codeLabel.text = "Creating...";
                var r = await invites.CreateInviteAsync();
                if (codeLabel != null) codeLabel.text = r.Success ? $"<b><size=34>{r.Code}</size></b>\n{r.Message}" : r.Message;
            }, 22, UiKit.ButtonColor, IconKind.Star).Size(height: 52);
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
            }, 22, UiKit.ButtonColor, IconKind.Play).Size(width: 150, height: 52);
            joinRow.Size(height: 56);
            joinStatus.Size(height: 44);

            UiKit.Spacer(stack.transform);
            UiKit.Button(stack.transform, "Call an NPC friend over", () =>
            {
                CloseMenu();
                if (!_dir.TryCallFriendOver()) Toasts.Show("Everyone's already here!", 2.5f, null, IconKind.Heart);
            }, 22, UiKit.AccentColor, IconKind.Person).Size(height: 54);
        }

        static void Section(Transform parent, string title, IconKind icon)
        {
            var row = UiKit.HStack(parent, title, 10, 0, TextAnchor.MiddleLeft);
            UiKit.Icon(row.transform, icon, 28, UiKit.AccentColor);
            UiKit.Title(row.transform, title, 28).Size(flexWidth: 1);
            row.Size(height: 38);
        }
    }
}

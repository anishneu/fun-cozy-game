using System.Linq;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The menu drawer (the button in the top-right corner, or Esc): slides in from the right with
    /// your name, Friends, Settings and Exit. Friends opens your friend list with a link you can
    /// share so others can add you.
    /// </summary>
    public sealed partial class LobbyUi
    {
        public void OpenDrawer()
        {
            CloseMenu();
            var root = UiKit.Rect("Drawer", _canvas.transform);
            root.Stretch();
            _openMenu = root.gameObject;
            GameInput.GameplayBlockers++;
            Audio.Play(Sfx.Whoosh);

            // clicking the room closes it
            var dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.05f, 0.03f, 0.08f, 0.35f);
            root.gameObject.AddComponent<Button>().onClick.AddListener(CloseMenu);

            var panel = UiKit.KitPanel(root, "Panel");
            panel.rectTransform.anchorMin = new Vector2(1f, 0f);
            panel.rectTransform.anchorMax = new Vector2(1f, 1f);
            panel.rectTransform.pivot = new Vector2(1f, 0.5f);
            panel.rectTransform.sizeDelta = new Vector2(440, -40);
            panel.rectTransform.anchoredPosition = new Vector2(-20, 0);
            panel.gameObject.AddComponent<UiSlideIn>().From = new Vector2(480, 0);
            CloseX(panel.transform, CloseMenu);

            var col = UiKit.VStack(panel.transform, "Col", 14, 36, TextAnchor.UpperCenter);
            col.padding.top = 96;
            col.GetComponent<RectTransform>().Stretch();

            // you
            var p = Profile;
            var me = UiKit.HStack(col.transform, "Me", 16, 0, TextAnchor.MiddleLeft);
            me.childForceExpandWidth = false;
            var portrait = AvatarView.Create(me.transform, p, 88, UiKit.PanelLight);
            portrait.Size(88, 88);
            HudKit.RingOver(portrait, UiKit.AccentColor);
            var who = UiKit.VStack(me.transform, "Who", 2, 0, TextAnchor.MiddleLeft);
            who.Size(width: 230);
            UiKit.Title(who.transform, p?.displayName ?? "You", 30).Size(height: 38);
            var view = UiKit.Label(who.transform, "View profile", 19, TextAnchor.MiddleLeft, UiKit.AccentColor);
            view.raycastTarget = true;
            view.gameObject.AddComponent<Button>().onClick.AddListener(() => OpenProfile(0));
            view.Size(height: 26);
            me.Size(height: 96);

            var line = UiKit.Picture(col.transform, SpriteKit.Rounded(2), new Color(UiKit.GoldColor.r, UiKit.GoldColor.g, UiKit.GoldColor.b, 0.4f), "Line");
            line.type = Image.Type.Sliced;
            line.preserveAspect = false;
            line.Size(height: 3);

            UiKit.Button(col.transform, "Friends", OpenFriends, 22, UiKit.ButtonColor, IconKind.Person).Size(height: 56);
            UiKit.Button(col.transform, "Settings", () => OpenSettings(0), 22, UiKit.ButtonColor, IconKind.Gear).Size(height: 56);
            UiKit.Button(col.transform, "Exit", ConfirmExit, 22, UiKit.ButtonColor, IconKind.Door).Size(height: 56);
            UiKit.Spacer(col.transform);
            // the credit line where "Back to the room" was (the X and clicking the room close the menu)
            var credit = UiKit.Label(col.transform, "Designed in Unity by Claude and Gemini", 17, TextAnchor.MiddleCenter, new Color(UiKit.TextColor.r, UiKit.TextColor.g, UiKit.TextColor.b, 0.55f));
            credit.fontStyle = FontStyle.Italic;
            credit.raycastTarget = false;
            credit.Size(height: 30);
        }

        // dev / smoke test
        public void SmokeFriends() => OpenFriends();
        public void SmokeExit() => ConfirmExit();
        public void SmokeControls() => OpenSettings(1);

        // ---------------- Friends ----------------

        /// <summary>A short, stable code for this player (from the player id), e.g. 7F3A-9C21.</summary>
        static string FriendCode(PlayerProfile p)
        {
            var id = (p?.playerId ?? "0000000000000000").ToUpperInvariant();
            if (id.Length < 8) id = id.PadRight(8, '0');
            return id.Substring(0, 4) + "-" + id.Substring(4, 4);
        }

        public static string FriendLink(PlayerProfile p) => "cozycentral://friend/" + FriendCode(p);

        void OpenFriends()
        {
            var friends = _dir.Roster.friends.Where(f => f != null).ToList();
            int rows = (friends.Count + 1) / 2;
            var panel = OpenPanel(new Vector2(1080, 380 + rows * 102));
            var here = _dir.Friends.Where(b => !b.IsLeaving).Select(b => b.Occupant.Id).ToHashSet();

            var head = UiKit.HStack(panel, "Head", 12, 0, TextAnchor.MiddleLeft);
            head.childForceExpandWidth = false;
            head.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(900, 60), new Vector2(0f, 1f), new Vector2(44, -34));
            UiKit.Icon(head.transform, IconKind.Person, 40, UiKit.AccentColor);
            UiKit.Title(head.transform, "Friends", 42);
            var sub = UiKit.Label(panel, $"{friends.Count} friends  -  {here.Count} here now", 21, TextAnchor.MiddleLeft, UiKit.MutedText);
            sub.rectTransform.Place(new Vector2(0f, 1f), new Vector2(900, 30), new Vector2(0f, 1f), new Vector2(50, -96));

            // the list: two columns of friend cards
            var grid = UiKit.Rect("List", panel);
            grid.Place(new Vector2(0.5f, 1f), new Vector2(1000, rows * 102), new Vector2(0.5f, 1f), new Vector2(0, -140));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(492, 92);
            g.spacing = new Vector2(16, 10);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            foreach (var f in friends) FriendRow(grid, f, here.Contains(f.id));

            // share your link
            var share = UiKit.Panel(panel, "Share", new Color(0.04f, 0.1f, 0.11f, 0.6f), false, 22, false);
            share.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(1000, 180), new Vector2(0.5f, 0f), new Vector2(0, 36));
            var sc = UiKit.VStack(share.transform, "Col", 8, 20, TextAnchor.UpperLeft);
            sc.GetComponent<RectTransform>().Stretch();
            var title = UiKit.HStack(sc.transform, "Title", 8, 0, TextAnchor.MiddleLeft);
            title.childForceExpandWidth = false;
            UiKit.Icon(title.transform, IconKind.Heart, 24, UiKit.AccentColor);
            var tt = UiKit.Label(title.transform, "Add me! Share your friend link", 23, TextAnchor.MiddleLeft, UiKit.TextColor);
            tt.fontStyle = FontStyle.Bold;
            title.Size(height: 30);
            var row = UiKit.HStack(sc.transform, "Row", 12, 0, TextAnchor.MiddleLeft);
            var link = FriendLink(Profile);
            var field = UiKit.TextInput(row.transform, link, 64, null, "");
            field.readOnly = true;
            field.Size(height: 54, flexWidth: 1);
            UiKit.Button(row.transform, "Copy link", () =>
            {
                GUIUtility.systemCopyBuffer = link;
                Toasts.Show("Friend link copied!", 2f, UiKit.AccentColor, IconKind.Heart);
            }, 20, UiKit.AccentColor, IconKind.Star).Size(width: 200, height: 50);
            row.Size(height: 56);
            UiKit.Label(sc.transform, "Anyone with your link or code " + FriendCode(Profile) + " can add you once online play is switched on.", 17, TextAnchor.MiddleLeft, UiKit.MutedText).Size(height: 24);
            panel.Find("Close")?.SetAsLastSibling();
        }

        void FriendRow(Transform parent, FriendDefinition f, bool isHere)
        {
            var bg = UiKit.Panel(parent, "Friend " + f.displayName, new Color(0.05f, 0.11f, 0.12f, 0.75f), false, 20, false);
            var row = UiKit.HStack(bg.transform, "Row", 12, 0, TextAnchor.MiddleLeft);
            row.padding = new RectOffset(12, 14, 8, 8);
            row.GetComponent<RectTransform>().Stretch();
            var portrait = CharacterPortrait.Create(row.transform, f.appearance, 70, UiKit.PanelLight);
            portrait.Size(70, 70);
            HudKit.RingOver(portrait, isHere ? UiKit.AccentColor : new Color(1f, 1f, 1f, 0.2f));
            var info = UiKit.VStack(row.transform, "Info", 2, 0, TextAnchor.MiddleLeft);
            info.childForceExpandHeight = false;
            info.Size(flexWidth: 1);
            var name = UiKit.Label(info.transform, f.displayName, 22, TextAnchor.MiddleLeft, UiKit.TextColor);
            name.fontStyle = FontStyle.Bold;
            name.Size(height: 26);
            var about = string.IsNullOrEmpty(f.personality) ? "A good friend." : f.personality;
            if (about.Length > 60) about = about.Substring(0, 58).TrimEnd() + "...";
            var ab = UiKit.Label(info.transform, about, 15, TextAnchor.UpperLeft, UiKit.MutedText);
            ab.Size(height: 38);
            if (isHere)
            {
                var pill = UiKit.Pill(row.transform, "Here", new Color(UiKit.AccentColor.r, UiKit.AccentColor.g, UiKit.AccentColor.b, 0.25f), IconKind.Home, 18, UiKit.AccentColor);
                pill.Size(width: 104);
            }
            else
            {
                Button b = null;
                b = UiKit.Button(row.transform, "Invite", () =>
                {
                    if (_dir.TryCallFriend(f)) { UiKit.SetButtonText(b, "On the way"); b.interactable = false; }
                    else Toasts.Show("The room is full right now.", 2f, null, IconKind.Home);
                }, 17, UiKit.ButtonColor, IconKind.Door);
                b.Size(130, 42);
            }
        }
    }

    /// <summary>Slides a panel in from an offset when it appears (the drawer).</summary>
    public sealed class UiSlideIn : MonoBehaviour
    {
        public Vector2 From;
        public float Duration = 0.22f;
        RectTransform _rt;
        Vector2 _to;
        float _t;

        void Start()
        {
            _rt = (RectTransform)transform;
            _to = _rt.anchoredPosition;
            _rt.anchoredPosition = _to + From;
        }

        void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Duration);
            float e = 1f - (1f - _t) * (1f - _t) * (1f - _t);
            _rt.anchoredPosition = Vector2.Lerp(_to + From, _to, e);
        }
    }
}

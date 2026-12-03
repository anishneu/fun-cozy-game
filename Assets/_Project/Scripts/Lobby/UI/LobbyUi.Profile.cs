using System.Collections.Generic;
using System.IO;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Lobby
{
    /// <summary>
    /// Your profile (from the player card): a banner (pencil: pick another), your picture (pencil:
    /// upload a photo from the computer and crop it into the circle, or go back to your character),
    /// your name and a description box, and Customize under it (costume, and for everyday clothes
    /// the hoodie and pants colors). Settings is its own window from the menu drawer: Account,
    /// Controls (double-click a key to change it, Save to keep), Room (weather, time of day, lamp)
    /// and General (display and game feel). Exit asks first.
    /// </summary>
    public sealed partial class LobbyUi
    {
        RectTransform _profileContent, _profilePanel;
        CharacterAppearance _draft;

        /// <summary>The costumes in Customize: outfit id ("" = everyday clothes), name, icon.</summary>
        static readonly (string id, string name, IconKind icon)[] Costumes = { ("", "Default", IconKind.Home), ("Ninja", "Ninja gi", IconKind.Shuriken) };

        static bool HasCostume(CharacterAppearance look, string id)
        {
            if (string.IsNullOrEmpty(id)) return true;
            bool female = CharacterOptions.GenderOf(look) == Gender.Female;
            return Resources.Load<TextAsset>("Art/People/" + (female ? "Female" : "Male") + id) != null;
        }

        static void SaveProfile(PlayerProfile p) => Services.Get<ProfileService>().Save(p);

        // ---------------- profile ----------------

        /// <summary>Dark card behind the About me text and the Customize area.</summary>
        static readonly Color CardBg = new(0.04f, 0.1f, 0.11f, 0.62f);

        /// <summary>Open your profile (banner, picture, name, About me, and Customize).</summary>
        public void OpenProfile(int section = 0)
        {
            var p = Profile;
            if (p == null) return;
            var panel = OpenPanel(new Vector2(1380, 960));
            _profilePanel = panel;

            // banner, with a "Change banner" chip in its corner
            var bannerBox = UiKit.Picture(panel, SpriteKit.Rounded(24), Color.white, "BannerMask");
            bannerBox.type = Image.Type.Sliced;
            bannerBox.preserveAspect = false;
            bannerBox.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(1316, 200), new Vector2(0.5f, 1f), new Vector2(0, -32));
            bannerBox.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var banner = UiKit.Picture(bannerBox.transform, ProfileBanners.Get(p.banner), Color.white, "Banner");
            banner.preserveAspect = false;
            banner.rectTransform.Stretch();
            var fitter = banner.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 3.2f;
            var bannerEdit = Pencil(panel, "Change banner", OpenBannerPicker);
            bannerEdit.Place(new Vector2(1f, 1f), new Vector2(50, 50), new Vector2(0.5f, 0.5f), new Vector2(-80, -196));

            // picture over the banner's bottom edge, with a pencil to upload / crop
            var avatar = AvatarView.Create(panel, p, 170, UiKit.PanelLight);
            avatar.Place(new Vector2(0f, 1f), new Vector2(170, 170), new Vector2(0.5f, 0.5f), new Vector2(146, -232));
            HudKit.RingOver(avatar, UiKit.AccentColor);
            var avatarEdit = Pencil(panel, "Change picture", OpenAvatarOptions);
            avatarEdit.Place(new Vector2(0f, 1f), new Vector2(50, 50), new Vector2(0.5f, 0.5f), new Vector2(206, -294));

            // name, and the About me card under it
            var name = UiKit.Title(panel, p.displayName, 46, TextAnchor.MiddleLeft, UiKit.TextColor);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(760, 54), new Vector2(0f, 1f), new Vector2(262, -240));
            var about = UiKit.Panel(panel, "AboutMe", CardBg, true, 22, false);
            about.rectTransform.Place(new Vector2(0f, 1f), new Vector2(1086, 132), new Vector2(0f, 1f), new Vector2(262, -300));
            BuildAbout(about.rectTransform, false);

            // Customize
            var head = UiKit.HStack(panel, "CustomizeTitle", 10, 0, TextAnchor.MiddleLeft);
            head.childForceExpandWidth = false;
            head.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(600, 40), new Vector2(0f, 1f), new Vector2(40, -452));
            UiKit.Icon(head.transform, IconKind.Star, 26, UiKit.AccentColor);
            UiKit.Title(head.transform, "Customize", 30, TextAnchor.MiddleLeft, UiKit.TextColor);

            var content = UiKit.Panel(panel, "Content", CardBg, false, 24, false);
            content.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(1316, 420), new Vector2(0.5f, 0f), new Vector2(0, 32));
            _profileContent = content.rectTransform;
            BuildCustomize(_profileContent);
            panel.Find("Close")?.SetAsLastSibling();   // over the banner
        }

        int _typingEndedFrame = -10;

        /// <summary>
        /// The About me card: your description and an Edit button; Edit swaps in a text box
        /// (Enter or Save keeps it, Esc or Cancel puts the old text back).
        /// </summary>
        void BuildAbout(RectTransform card, bool editing)
        {
            for (int i = card.childCount - 1; i >= 0; i--) Destroy(card.GetChild(i).gameObject);
            string bio = Profile.bio ?? "";

            var head = UiKit.HStack(card, "Head", 8, 0, TextAnchor.MiddleLeft);
            head.childForceExpandWidth = false;
            head.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(400, 30), new Vector2(0f, 1f), new Vector2(22, -14));
            UiKit.Icon(head.transform, IconKind.Chat, 22, UiKit.AccentColor);
            var title = UiKit.Label(head.transform, "About me", 22, TextAnchor.MiddleLeft, UiKit.TextColor);
            title.fontStyle = FontStyle.Bold;

            if (!editing)
            {
                var edit = ChipButton(card, bio.Length > 0 ? "Edit" : "Write", true, () => BuildAbout(card, true));
                edit.Place(new Vector2(1f, 1f), new Vector2(bio.Length > 0 ? 112 : 124, 40), new Vector2(1f, 1f), new Vector2(-14, -10));
                var body = UiKit.Label(card, bio.Length > 0 ? bio : "Nothing here yet. Press Write to tell your friends a little about yourself.",
                    21, TextAnchor.UpperLeft, bio.Length > 0 ? UiKit.TextColor : UiKit.MutedText);
                if (bio.Length == 0) body.fontStyle = FontStyle.Italic;
                body.rectTransform.Place(new Vector2(0f, 1f), new Vector2(1040, 70), new Vector2(0f, 1f), new Vector2(24, -54));
                body.verticalOverflow = VerticalWrapMode.Truncate;
                return;
            }

            var field = UiKit.TextInput(card, bio, PlayerProfile.MaxBioLength, null, "Write a few words about yourself...");
            field.GetComponent<Image>().color = new Color(0.01f, 0.05f, 0.06f, 0.8f);
            field.lineType = InputField.LineType.MultiLineSubmit;   // wraps; Enter saves
            field.textComponent.color = UiKit.TextColor;
            field.textComponent.alignment = TextAnchor.UpperLeft;
            field.textComponent.fontSize = 21;
            field.textComponent.rectTransform.Stretch(12);
            var ph = field.placeholder.GetComponent<Text>();
            ph.color = UiKit.MutedText;
            ph.fontSize = 21;
            ph.alignment = TextAnchor.UpperLeft;
            ph.rectTransform.Stretch(12);
            field.caretColor = UiKit.AccentColor;
            field.caretWidth = 2;
            var outline = UiKit.Picture(field.transform, SpriteKit.RoundedOutline(14, 2), new Color(UiKit.AccentColor.r, UiKit.AccentColor.g, UiKit.AccentColor.b, 0.7f), "Focus");
            outline.type = Image.Type.Sliced;
            outline.preserveAspect = false;
            outline.raycastTarget = false;
            outline.rectTransform.Stretch();
            field.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(1050, 72), new Vector2(0f, 1f), new Vector2(18, -50));

            var tools = UiKit.HStack(card, "Tools", 10, 0, TextAnchor.MiddleRight);
            tools.childForceExpandWidth = false;
            tools.GetComponent<RectTransform>().Place(new Vector2(1f, 1f), new Vector2(640, 40), new Vector2(1f, 1f), new Vector2(-14, -8));
            UiKit.Label(tools.transform, "Enter saves, Esc cancels", 16, TextAnchor.MiddleRight, UiKit.MutedText).Size(210, 40);
            var counter = UiKit.Label(tools.transform, "", 16, TextAnchor.MiddleRight, UiKit.MutedText);
            counter.Size(84, 40);
            void Count(string s) => counter.text = $"{s.Length} / {PlayerProfile.MaxBioLength}";
            Count(bio);
            field.onValueChanged.AddListener(Count);
            ChipButton(tools.transform, "Cancel", false, () => BuildAbout(card, false)).Size(104, 40);
            void Save()
            {
                var t = (field.text ?? "").Replace("\n", " ").Trim();
                if (t != (Profile.bio ?? ""))
                {
                    Profile.bio = t;
                    SaveProfile(Profile);
                    Toasts.Show("Description saved.", 1.6f, UiKit.AccentColor, IconKind.Star);
                }
                BuildAbout(card, false);
            }
            var save = ChipButton(tools.transform, "Save", false, Save, UiKit.AccentColor);
            save.Size(96, 40);

            field.onSubmit.AddListener(_ => Save());
            field.onEndEdit.AddListener(_ =>
            {
                _typingEndedFrame = Time.frameCount;   // the Esc that ends typing doesn't also close the window
                if (field != null && field.wasCanceled) BuildAbout(card, false);
            });
            field.Select();
            field.ActivateInputField();
        }

        /// <summary>
        /// A small rounded button: dark glass by default (over pictures), or filled with a color;
        /// with an optional pencil before the text.
        /// </summary>
        static RectTransform ChipButton(Transform parent, string text, bool pencil, System.Action onClick, Color? fill = null)
        {
            bool filled = fill.HasValue;
            var bg = UiKit.Panel(parent, text, filled ? fill.Value : new Color(0.03f, 0.07f, 0.08f, 0.72f), true, 20, false);
            var ol = UiKit.Picture(bg.transform, SpriteKit.RoundedOutline(20, 2), new Color(UiKit.GoldColor.r, UiKit.GoldColor.g, UiKit.GoldColor.b, filled ? 0f : 0.55f), "Edge");
            ol.type = Image.Type.Sliced;
            ol.preserveAspect = false;
            ol.raycastTarget = false;
            ol.rectTransform.Stretch();
            var row = UiKit.HStack(bg.transform, "Row", 8, 0, TextAnchor.MiddleCenter);
            row.childForceExpandWidth = false;
            row.GetComponent<RectTransform>().Stretch();
            var ink = filled ? UiKit.DarkText : UiKit.TextColor;
            if (pencil) UiKit.Picture(row.transform, PencilSprite, filled ? ink : UiKit.AccentColor, "Pencil").Size(20, 20);
            var t = UiKit.Label(row.transform, text, 19, TextAnchor.MiddleCenter, ink);
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var btn = bg.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
            colors.colorMultiplier = 1.3f;
            btn.colors = colors;
            btn.onClick.AddListener(() => { Audio.Play(Sfx.UiClick); onClick(); });
            bg.gameObject.AddComponent<UiHover>().HoverScale = 1.05f;
            return bg.rectTransform;
        }

        /// <summary>A small round pencil button (edit this).</summary>
        static RectTransform Pencil(Transform parent, string name, System.Action onClick)
        {
            var b = RoundButton(parent, name, 54, onClick);
            var icon = UiKit.Picture(b.transform, PencilSprite, UiKit.TextColor, "Pencil");
            icon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(26, 26));
            b.GetComponent<Image>().color = UiKit.AccentColor;
            return b.GetComponent<RectTransform>();
        }

        static Sprite _pencil;
        static Sprite PencilSprite
        {
            get
            {
                if (_pencil != null) return _pencil;
                var p = new Painter(64, 64);
                // a pencil leaning to the upper right: body, the metal band, the tip
                p.Polygon(Color.white, new Vector2(14, 22), new Vector2(42, 50), new Vector2(50, 42), new Vector2(22, 14));
                p.Polygon(Color.white, new Vector2(46, 54), new Vector2(54, 46), new Vector2(58, 50), new Vector2(50, 58));
                p.Polygon(Color.white, new Vector2(8, 8), new Vector2(20, 12), new Vector2(12, 20));
                return _pencil = p.ToSprite(new Vector2(0.5f, 0.5f), 64f);
            }
        }

        /// <summary>An overlay inside the profile window (banner picker, picture options).</summary>
        RectTransform Overlay(Vector2 size, string title)
        {
            var dim = UiKit.Rect("Overlay", _profilePanel);
            dim.Stretch();
            var img = dim.gameObject.AddComponent<Image>();
            img.color = new Color(0.02f, 0.04f, 0.05f, 0.6f);
            dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Destroy(dim.gameObject));
            var box = UiKit.KitPanel(dim, "Box");
            box.rectTransform.Place(new Vector2(0.5f, 0.5f), size);
            box.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.AddComponent<UiPopIn>();
            CloseX(box.transform, () => Destroy(dim.gameObject));
            var t = UiKit.Title(box.transform, title, 32);
            t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(size.x - 120, 44), new Vector2(0f, 1f), new Vector2(40, -30));
            return box.rectTransform;
        }

        void OpenBannerPicker()
        {
            var box = Overlay(new Vector2(860, 470), "Choose a banner");
            var grid = UiKit.Rect("Grid", box);
            grid.Place(new Vector2(0.5f, 0f), new Vector2(780, 340), new Vector2(0.5f, 0f), new Vector2(0, 40));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(244, 150);
            g.spacing = new Vector2(24, 24);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            for (int i = 0; i < ProfileBanners.Count; i++)
            {
                int k = i;
                var cell = UiKit.Rect("Banner " + ProfileBanners.Names[i], grid);
                var thumb = UiKit.Picture(cell, ProfileBanners.Get(i), Color.white, "Thumb");
                thumb.preserveAspect = false;
                thumb.raycastTarget = true;
                thumb.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(244, 112), new Vector2(0.5f, 1f));
                var label = UiKit.Label(cell, ProfileBanners.Names[i], 18, TextAnchor.MiddleCenter, k == Profile.banner ? UiKit.AccentColor : UiKit.MutedText);
                label.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(244, 30), new Vector2(0.5f, 0f));
                if (k == Profile.banner)
                {
                    var ol = UiKit.Picture(thumb.transform, SpriteKit.RoundedOutline(6, 4), UiKit.AccentColor, "Selected");
                    ol.type = Image.Type.Sliced;
                    ol.preserveAspect = false;
                    ol.rectTransform.Stretch(-5);
                }
                thumb.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    Profile.banner = k;
                    SaveProfile(Profile);
                    OpenProfile();
                });
                thumb.gameObject.AddComponent<UiHover>().HoverScale = 1.05f;
            }
        }

        void OpenAvatarOptions()
        {
            bool custom = AvatarView.Load(Profile) != null;
            var box = Overlay(new Vector2(560, custom ? 380 : 320), "Profile picture");
            var col = UiKit.VStack(box, "Options", 12, 0, TextAnchor.UpperCenter);
            col.GetComponent<RectTransform>().Place(new Vector2(0.5f, 0f), new Vector2(460, custom ? 250 : 190), new Vector2(0.5f, 0f), new Vector2(0, 36));
            UiKit.Button(col.transform, "Upload a photo", UploadPhoto, 21, UiKit.AccentColor, IconKind.Star).Size(height: 54);
            if (custom)
                UiKit.Button(col.transform, "Edit the current photo", () => OpenCropper(AvatarView.Load(Profile)), 20, UiKit.ButtonColor, IconKind.Person).Size(height: 52);
            UiKit.Button(col.transform, custom ? "Use my character instead" : "Keep my character", () =>
            {
                if (custom) { AvatarView.Clear(Profile); SaveProfile(Profile); BuildPlayerCard(); }
                OpenProfile();
            }, 20, UiKit.ButtonColor, IconKind.Home).Size(height: 52);
            if (!FilePicker.Available) UiKit.Label(col.transform, "Uploading isn't available on this platform yet.", 16, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 22);
        }

        void UploadPhoto()
        {
            var path = FilePicker.PickImage();
            if (string.IsNullOrEmpty(path)) return;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            bool ok;
            try { ok = tex.LoadImage(File.ReadAllBytes(path)); }
            catch (IOException) { ok = false; }
            if (!ok) { Toasts.Show("Couldn't open that picture (PNG or JPG please).", 2.5f, UiKit.RoseColor); return; }
            OpenCropper(tex);
        }

        /// <summary>Crop a picture into the round frame; Save makes it your profile picture.</summary>
        public void OpenCropper(Texture2D tex)
        {
            var panel = OpenPanel(new Vector2(1000, 700));
            AvatarCropper.Build(panel, tex, cropped =>
            {
                AvatarView.Save(Profile, cropped);
                SaveProfile(Profile);
                BuildPlayerCard();
                Toasts.Show("New profile picture!", 2f, UiKit.AccentColor, IconKind.Star);
                OpenProfile();
            }, () => OpenProfile());
            panel.Find("Close")?.SetAsLastSibling();
        }

        // ---------------- customize ----------------

        void BuildCustomize(RectTransform root)
        {
            _draft = Profile.appearance.Clone();
            var stage = UiKit.Panel(root, "Stage", new Color(0.3f, 0.45f, 0.45f, 0.22f), false, 22, false);
            stage.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(280, 380), new Vector2(0f, 0.5f), new Vector2(24, 0));
            var preview = CharacterPreviewUi.Create(stage.transform, _draft, 350f);

            var col = UiKit.VStack(root, "Options", 10, 0, TextAnchor.UpperLeft);
            col.GetComponent<RectTransform>().Place(new Vector2(0f, 0.5f), new Vector2(940, 380), new Vector2(0f, 0.5f), new Vector2(340, 0));

            // costumes: one button each; ones this look has no art for are greyed out
            Heading(col.transform, "Costume", IconKind.Star);
            var row = UiKit.HStack(col.transform, "Costumes", 12, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 56);
            var buttons = new List<(Button b, string id)>();
            VerticalLayoutGroup clothes = null;
            Text costumeNote = null;
            foreach (var (id, nm, icon) in Costumes)
            {
                bool have = HasCostume(_draft, id);
                var b = UiKit.Button(row.transform, have ? nm : nm + " (soon)", null, 20, UiKit.ButtonColor, icon);
                b.Size(have ? 190 : 250, 50);
                b.interactable = have;
                var cid = id;
                b.onClick.AddListener(() => { _draft.outfit = cid; Refresh(); });
                buttons.Add((b, id));
            }

            // the clothes colors: only for the everyday clothes (a costume is painted as it is)
            clothes = UiKit.VStack(col.transform, "Clothes", 8, 0, TextAnchor.UpperLeft);
            clothes.childForceExpandWidth = false;
            var opts = CharacterOptions.Instance;
            Heading(clothes.transform, "Hoodie color", IconKind.Person);
            Swatches(clothes.transform, opts.ClothesColors, () => _draft.clothesTop, c => { _draft.clothesTop = c; preview.SetLook(_draft); });
            Heading(clothes.transform, "Pants color", IconKind.Person);
            Swatches(clothes.transform, opts.ClothesColors, () => _draft.clothesBottom, c => { _draft.clothesBottom = c; preview.SetLook(_draft); });
            costumeNote = UiKit.Label(col.transform, "", 19, TextAnchor.UpperLeft, UiKit.MutedText);
            costumeNote.Size(height: 60);

            UiKit.Spacer(col.transform);
            var foot = UiKit.HStack(col.transform, "Buttons", 12, 0, TextAnchor.MiddleLeft);
            foot.childForceExpandWidth = false;
            foot.Size(height: 58);
            UiKit.Button(foot.transform, "Save look", () =>
            {
                var p = Profile;
                p.appearance = _draft.Clone();
                SaveProfile(p);
                _dir.RefreshPlayer();
                BuildPlayerCard();
                Toasts.Show("Looking good!", 2f, UiKit.AccentColor, IconKind.Star);
                OpenProfile();
            }, 21, UiKit.AccentColor, IconKind.Star).Size(200, 52);

            void Refresh()
            {
                bool everyday = string.IsNullOrEmpty(_draft.outfit);
                foreach (var (b, id) in buttons)
                    if (b.interactable) UiKit.SetButtonStyle(b, (_draft.outfit ?? "") == id ? UiKit.AccentColor : UiKit.ButtonColor);
                clothes.gameObject.SetActive(everyday);
                costumeNote.gameObject.SetActive(!everyday);
                costumeNote.text = "This costume is painted as it is. Switch back to Default to choose your hoodie and pants colors.";
                preview.SetLook(_draft);
            }
            Refresh();
        }

        static void Heading(Transform parent, string text, IconKind icon)
        {
            var row = UiKit.HStack(parent, text, 8, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            UiKit.Icon(row.transform, icon, 22, UiKit.AccentColor);
            var t = UiKit.Label(row.transform, text, 22, TextAnchor.MiddleLeft, UiKit.TextColor);
            t.fontStyle = FontStyle.Bold;
            row.Size(height: 28);
        }

        /// <summary>A row of round color swatches; the first (crossed) keeps the painted color.</summary>
        static void Swatches(Transform parent, List<Color> colors, System.Func<Color> current, System.Action<Color> pick)
        {
            var row = UiKit.HStack(parent, "Swatches", 8, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 46);
            var all = new List<Color> { new(0, 0, 0, 0) };
            all.AddRange(colors);
            var rings = new List<Image>();
            foreach (var c in all)
            {
                var col = c;
                var sw = UiKit.Picture(row.transform, SpriteKit.Circle, col.a < 0.5f ? new Color(0.06f, 0.13f, 0.14f, 1f) : col, "Swatch");
                sw.raycastTarget = true;
                sw.Size(40, 40);
                if (col.a < 0.5f)
                {
                    // "as painted": an outlined dark disc with a slash
                    var edge = UiKit.Picture(sw.transform, HudKit.ThinRing, UiKit.MutedText, "Edge");
                    edge.rectTransform.Stretch(2);
                    var slash = UiKit.Picture(sw.transform, SpriteKit.Rounded(4), UiKit.MutedText, "Slash");
                    slash.type = Image.Type.Sliced;
                    slash.preserveAspect = false;
                    slash.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(28, 3));
                    slash.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
                }
                var ring = UiKit.Picture(sw.transform, HudKit.ThinRing, UiKit.AccentColor, "Selected");
                ring.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(52, 52));
                rings.Add(ring);
                var b = sw.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { pick(col); Mark(); });
                sw.gameObject.AddComponent<UiHover>().HoverScale = 1.12f;
            }
            void Mark()
            {
                var cur = current();
                for (int i = 0; i < all.Count; i++)
                {
                    var c = all[i];
                    bool on = c.a < 0.5f ? cur.a < 0.5f : cur.a >= 0.5f && Mathf.Abs(c.r - cur.r) + Mathf.Abs(c.g - cur.g) + Mathf.Abs(c.b - cur.b) < 0.02f;
                    rings[i].enabled = on;
                }
            }
            Mark();
        }

        // ---------------- settings ----------------

        int _settingsTab;
        bool _controlsOpen, _switchingSettings;
        static readonly (string name, IconKind icon)[] SettingsTabs = { ("Account", IconKind.Person), ("Controls", IconKind.Gear), ("Room", IconKind.Home), ("Audio", IconKind.Bolt), ("General", IconKind.Star) };

        /// <summary>Settings: Account, Controls, Room (weather, time of day), Audio and General.</summary>
        public void OpenSettings(int tab = 0)
        {
            _switchingSettings = true;
            _settingsTab = tab;
            var panel = OpenPanel(new Vector2(1160, 700));
            _switchingSettings = false;
            var head = UiKit.HStack(panel, "Title", 12, 0, TextAnchor.MiddleLeft);
            head.childForceExpandWidth = false;
            head.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(600, 56), new Vector2(0f, 1f), new Vector2(46, -30));
            UiKit.Icon(head.transform, IconKind.Gear, 36, UiKit.AccentColor);
            UiKit.Title(head.transform, "Settings", 40);

            var tabs = UiKit.HStack(panel, "Tabs", 10, 0, TextAnchor.MiddleLeft);
            tabs.childForceExpandWidth = false;
            tabs.GetComponent<RectTransform>().Place(new Vector2(0f, 1f), new Vector2(900, 54), new Vector2(0f, 1f), new Vector2(46, -96));
            for (int i = 0; i < SettingsTabs.Length; i++)
            {
                int k = i;
                UiKit.Button(tabs.transform, SettingsTabs[i].name, () => OpenSettings(k), 20, i == tab ? UiKit.AccentColor : UiKit.ButtonColor, SettingsTabs[i].icon).Size(170, 46);
            }

            var content = UiKit.Panel(panel, "Content", new Color(0.04f, 0.1f, 0.11f, 0.6f), false, 24, false);
            content.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(1080, 510), new Vector2(0.5f, 0f), new Vector2(0, 36));
            var body = UiKit.Rect("Body", content.rectTransform);
            body.Stretch(26);
            _controlsOpen = tab == 1;
            switch (tab)
            {
                case 0: BuildAccount(body); break;
                case 1: BuildControls(body); break;
                case 2: BuildRoom(body); break;
                case 3: BuildAudio(body); break;
                default: BuildGeneral(body); break;
            }
            panel.Find("Close")?.SetAsLastSibling();
        }

        /// <summary>Leaving Settings with key changes that weren't saved: put the saved keys back.</summary>
        void DiscardUnsavedKeys()
        {
            if (!_controlsOpen || _switchingSettings) return;
            _controlsOpen = false;
            if (!GameInput.HasUnsavedBindings) return;
            GameInput.RevertBindings();
            Toasts.Show("Unsaved key changes were discarded.", 2.2f, UiKit.RoseColor);
        }

        void BuildAccount(RectTransform body)
        {
            var p = Profile;
            string newName = p.displayName;
            var col = UiKit.VStack(body, "Account", 10, 0, TextAnchor.UpperLeft);
            col.childForceExpandWidth = false;
            col.GetComponent<RectTransform>().Stretch();

            Heading(col.transform, "Name", IconKind.Person);
            var row = UiKit.HStack(col.transform, "NameRow", 12, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 54);
            UiKit.TextInput(row.transform, p.displayName, PlayerProfile.MaxNameLength, s => newName = s, "Your name").Size(520, 50);
            UiKit.Button(row.transform, "Save name", () =>
            {
                Profile.displayName = PlayerProfile.SanitizeName(newName);
                SaveProfile(Profile);
                _dir.RefreshPlayer();
                BuildPlayerCard();
                Toasts.Show("Name saved.", 1.6f, UiKit.AccentColor, IconKind.Star);
            }, 20, UiKit.AccentColor, IconKind.Star).Size(190, 50);

            UiKit.Spacer(col.transform, 0f);
            Heading(col.transform, "Profile", IconKind.Star);
            UiKit.Label(col.transform, "Your picture, banner and description are edited right on your profile (the pencil buttons).", 19, TextAnchor.MiddleLeft, UiKit.MutedText).Size(width: 980, height: 28);
            var r2 = UiKit.HStack(col.transform, "ProfileRow", 12, 0, TextAnchor.MiddleLeft);
            r2.childForceExpandWidth = false;
            r2.Size(height: 54);
            UiKit.Button(r2.transform, "Open my profile", () => OpenProfile(), 20, UiKit.ButtonColor, IconKind.Person).Size(250, 50);

            Heading(col.transform, "Character", IconKind.Person);
            UiKit.Label(col.transform, "Change your look from scratch: gender, skin, hair and eyes.", 19, TextAnchor.MiddleLeft, UiKit.MutedText).Size(width: 980, height: 28);
            var r3 = UiKit.HStack(col.transform, "CreatorRow", 12, 0, TextAnchor.MiddleLeft);
            r3.childForceExpandWidth = false;
            r3.Size(height: 54);
            UiKit.Button(r3.transform, "Open the character creator", () =>
            {
                CloseMenu();
                Services.Get<SceneLoader>().Load(SceneId.CharacterCreator);
            }, 20, UiKit.ButtonColor, IconKind.Person).Size(360, 50);
        }

        void BuildControls(RectTransform body)
        {
            UiKit.Label(body, "Double-click a key to change it, then press the new key (Esc cancels). Save keeps your setup.", 19, TextAnchor.MiddleLeft, UiKit.MutedText)
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(1020, 26), new Vector2(0f, 1f), new Vector2(0, 0));
            var cols = UiKit.HStack(body, "Columns", 36, 0, TextAnchor.UpperLeft);
            cols.childForceExpandWidth = true;
            cols.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(1020, 360), new Vector2(0.5f, 1f), new Vector2(0, -36));
            var keys = new List<(Text text, Image bg, GameInput.Rebind rb)>();
            Text status = null;
            Image selected = null;
            void RefreshKeys()
            {
                foreach (var (t, _, rb) in keys) if (t != null) t.text = rb.Key;
                bool dirty = GameInput.HasUnsavedBindings;
                if (status != null)
                {
                    status.text = dirty ? "Unsaved changes" : "All saved";
                    status.color = dirty ? UiKit.AccentColor : UiKit.MutedText;
                }
            }

            foreach (var group in new[] { "Lobby", "Games" })
            {
                var col = UiKit.VStack(cols.transform, group, 3, 0, TextAnchor.UpperLeft);
                col.Size(flexWidth: 1);
                Heading(col.transform, group == "Lobby" ? "In the lobby" : "In the games", group == "Lobby" ? IconKind.Home : IconKind.Sword);
                foreach (var rb in GameInput.Rebindable)
                {
                    if (rb.Group != group) continue;
                    var r = rb;
                    var row = UiKit.HStack(col.transform, r.Label, 10, 0, TextAnchor.MiddleLeft);
                    UiKit.Label(row.transform, r.Label, 19, TextAnchor.MiddleLeft, UiKit.TextColor).Size(flexWidth: 1);
                    var key = UiKit.Panel(row.transform, "Key", new Color(1f, 0.95f, 0.9f, 1f), true, 10, false);
                    if (KitArt.Available) { key.sprite = KitArt.KeyCap; key.color = Color.white; }
                    key.Size(130, 30);
                    var kt = UiKit.Label(key.transform, r.Key, 17, TextAnchor.MiddleCenter, UiKit.DarkText);
                    kt.fontStyle = FontStyle.Bold;
                    kt.rectTransform.Stretch(2);
                    keys.Add((kt, key, r));
                    var dc = key.gameObject.AddComponent<DoubleClick>();
                    dc.OnSingle = () =>
                    {
                        if (selected != null) selected.color = KitArt.Available ? Color.white : new Color(1f, 0.95f, 0.9f);
                        selected = key;
                        key.color = new Color(1f, 0.82f, 0.6f);
                    };
                    dc.OnDouble = () =>
                    {
                        if (GameInput.Rebinding) return;
                        kt.text = "press a key";
                        GameInput.StartRebind(r.Action, r.Index, RefreshKeys);
                    };
                    key.gameObject.AddComponent<UiHover>().HoverScale = 1.05f;
                    row.Size(height: 31);
                }
            }

            var foot = UiKit.HStack(body, "Foot", 14, 0, TextAnchor.MiddleLeft);
            foot.childForceExpandWidth = false;
            foot.GetComponent<RectTransform>().Place(new Vector2(0f, 0f), new Vector2(1020, 54), new Vector2(0f, 0f), new Vector2(0, 0));
            UiKit.Button(foot.transform, "Save", () => { GameInput.SaveBindings(); RefreshKeys(); Toasts.Show("Controls saved.", 1.6f, UiKit.AccentColor, IconKind.Star); }, 20, UiKit.AccentColor, IconKind.Star).Size(160, 48);
            UiKit.Button(foot.transform, "Undo changes", () => { GameInput.RevertBindings(); RefreshKeys(); }, 19, UiKit.ButtonColor, IconKind.Clock).Size(220, 48);
            UiKit.Button(foot.transform, "Defaults", () => { GameInput.ResetBindings(); RefreshKeys(); }, 19, UiKit.ButtonColor, IconKind.Home).Size(170, 48);
            status = UiKit.Label(foot.transform, "", 18, TextAnchor.MiddleLeft, UiKit.MutedText);
            status.Size(width: 260, height: 48);
            RefreshKeys();
        }

        void BuildRoom(RectTransform body)
        {
            var col = UiKit.VStack(body, "Room", 10, 0, TextAnchor.UpperLeft);
            col.childForceExpandWidth = false;
            col.GetComponent<RectTransform>().Stretch();

            Heading(col.transform, "Weather", IconKind.Cloud);
            UiKit.Label(col.transform, "Automatic changes the weather every 30 minutes; pick one to keep it.", 18, TextAnchor.MiddleLeft, UiKit.MutedText).Size(width: 1000, height: 24);
            var names = new List<string> { "Automatic" };
            names.AddRange(System.Enum.GetNames(typeof(Weather)));
            Choices(col.transform, names, RoomPrefs.WeatherChoice + 1, i =>
            {
                RoomPrefs.WeatherChoice = i - 1;
                if (i > 0 && _dir.Weather != null) _dir.Weather.ForceWeather((Weather)(i - 1));
            });

            Heading(col.transform, "Time of day", IconKind.Sun);
            UiKit.Label(col.transform, "Automatic follows your computer's clock.", 18, TextAnchor.MiddleLeft, UiKit.MutedText).Size(width: 1000, height: 24);
            var times = new List<string> { "Automatic" };
            times.AddRange(RoomPrefs.TimeNames);
            Choices(col.transform, times, RoomPrefs.TimeChoice + 1, i => RoomPrefs.TimeChoice = i - 1);

        }

        /// <summary>A row of choice buttons; the chosen one is orange.</summary>
        static void Choices(Transform parent, List<string> names, int selected, System.Action<int> pick)
        {
            var row = UiKit.HStack(parent, "Choices", 10, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 50);
            var bs = new List<Button>();
            for (int i = 0; i < names.Count; i++)
            {
                int k = i;
                var b = UiKit.Button(row.transform, names[i], null, 18, i == selected ? UiKit.AccentColor : UiKit.ButtonColor);
                b.Size(Mathf.Max(110, names[i].Length * 12 + 50), 44);
                bs.Add(b);
                b.onClick.AddListener(() =>
                {
                    for (int j = 0; j < bs.Count; j++) UiKit.SetButtonStyle(bs[j], j == k ? UiKit.AccentColor : UiKit.ButtonColor);
                    pick(k);
                });
            }
        }

        void BuildGeneral(RectTransform body)
        {
            var cols = UiKit.HStack(body, "Columns", 40, 0, TextAnchor.UpperLeft);
            cols.childForceExpandWidth = true;
            cols.GetComponent<RectTransform>().Stretch();

            var left = UiKit.VStack(cols.transform, "Display", 8, 0, TextAnchor.UpperLeft);
            left.Size(flexWidth: 1);
            Heading(left.transform, "Display", IconKind.Tv);
            SwitchRow(left.transform, "Fullscreen", GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
            SwitchRow(left.transform, "V-sync (smooth, no tearing)", GameSettings.VSync, v => GameSettings.VSync = v);
            UiKit.Label(left.transform, "Frame rate limit", 19, TextAnchor.MiddleLeft, UiKit.TextColor).Size(height: 28);
            var caps = new List<string>();
            int sel = 0;
            for (int i = 0; i < GameSettings.FrameCaps.Length; i++)
            {
                int c = GameSettings.FrameCaps[i];
                caps.Add(c == 0 ? "None" : c.ToString());
                if (c == GameSettings.FrameCap) sel = i;
            }
            Choices(left.transform, caps, sel, i => GameSettings.FrameCap = GameSettings.FrameCaps[i]);

            var right = UiKit.VStack(cols.transform, "Feel", 8, 0, TextAnchor.UpperLeft);
            right.Size(flexWidth: 1);
            Heading(right.transform, "In the games", IconKind.Sword);
            SwitchRow(right.transform, "Camera shake", GameSettings.CameraShake, v => GameSettings.CameraShake = v);
            SwitchRow(right.transform, "Hit pause on big hits", GameSettings.HitPause, v => GameSettings.HitPause = v);
            SwitchRow(right.transform, "Show control hints", GameSettings.ControlHints, v => GameSettings.ControlHints = v);
            var mrow = UiKit.HStack(right.transform, "Mouse", 12, 0, TextAnchor.MiddleLeft);
            mrow.childForceExpandWidth = false;
            mrow.Size(height: 40);
            UiKit.Label(mrow.transform, "Mouse look speed", 19, TextAnchor.MiddleLeft, UiKit.TextColor).Size(width: 180, height: 34);
            var val = UiKit.Label(mrow.transform, "", 18, TextAnchor.MiddleLeft, UiKit.MutedText);
            UiKit.MakeSlider(mrow.transform, GameSettings.MouseSensitivity, v => { GameSettings.MouseSensitivity = v; val.text = $"{v:0.0}x"; }, 170f, 0.4f, 2f);
            val.text = $"{GameSettings.MouseSensitivity:0.0}x";
            val.Size(width: 60, height: 34);
            val.transform.SetAsLastSibling();
        }

        static void SwitchRow(Transform parent, string label, bool on, System.Action<bool> changed)
        {
            var row = UiKit.HStack(parent, label, 14, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 42);
            UiKit.Switch(row.transform, on, changed);
            UiKit.Label(row.transform, label, 19, TextAnchor.MiddleLeft, UiKit.TextColor).Size(width: 380, height: 34);
        }

        // ---------------- audio ----------------

        void BuildAudio(RectTransform body)
        {
            var col = UiKit.VStack(body, "Audio", 10, 0, TextAnchor.UpperLeft);
            col.childForceExpandWidth = false;
            col.GetComponent<RectTransform>().Stretch();
            SettingsRows.AudioSliders(col.transform);
            UiKit.Label(col.transform, "Music changes with where you are: lofi in the lobby, chiptune on the race track, koto and taiko in the dojo.", 18, TextAnchor.MiddleLeft, UiKit.MutedText).Size(width: 1000, height: 50);
        }

        // ---------------- exit ----------------

        void ConfirmExit()
        {
            var stack = OpenWindow("Leave Cozy Central?", new Vector2(700, 360), IconKind.Door);
            UiKit.Label(stack.transform, "Your room, your friends and the cat will be here when you come back.", 22, TextAnchor.MiddleCenter, UiKit.MutedText).Size(height: 70);
            UiKit.Spacer(stack.transform);
            var row = UiKit.HStack(stack.transform, "Buttons", 16, 0, TextAnchor.MiddleCenter);
            row.childForceExpandWidth = true;
            UiKit.Button(row.transform, "Stay", CloseMenu, 22, UiKit.ButtonColor, IconKind.Home).Size(height: 54, flexWidth: 1);
            UiKit.Button(row.transform, "Exit game", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }, 22, UiKit.AccentColor, IconKind.Door).Size(height: 54, flexWidth: 1);
            row.Size(height: 58);
        }
    }

    /// <summary>A full-body character in the UI standing still, facing you (the Customize preview).</summary>
    public sealed class CharacterPreviewUi : MonoBehaviour
    {
        Image _img;
        float _height;

        public static CharacterPreviewUi Create(Transform parent, CharacterAppearance look, float height)
        {
            var holder = UiKit.Rect("Preview", parent);
            holder.Place(new Vector2(0.5f, 0f), new Vector2(10, 10), new Vector2(0.5f, 0f), new Vector2(0, 22));
            var p = holder.gameObject.AddComponent<CharacterPreviewUi>();
            p._height = height;
            p._img = UiKit.Picture(holder, null, Color.white, "Frame");
            p._img.preserveAspect = false;
            p.SetLook(look);
            return p;
        }

        public void SetLook(CharacterAppearance look)
        {
            var art = PeopleArt.For(look.Clone());
            var s = art.Get("idle").For(PaperView.Front)[0].Sprite;
            _img.sprite = s;
            float k = _height / Mathf.Max(1f, s.rect.height);
            var rt = _img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
            rt.sizeDelta = s.rect.size * k;
            rt.anchoredPosition = Vector2.zero;
        }
    }
}

using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Characters
{
    /// <summary>
    /// Scene entry for CharacterCreator: a lofi backdrop with a big 2D preview, plus a side panel
    /// (name, body, hair, colors). Saves to the ProfileService.
    /// </summary>
    public sealed class CharacterCreatorScreen : MonoBehaviour
    {
        static readonly float[] Yaws = { 180f, 90f, 0f, -90f };

        CharacterAppearance _look;
        string _name;
        CharacterVisual _preview;
        CharacterAnimator _anim;
        Transform _stand;
        Text _bodyLabel, _hairLabel;
        int _yawIndex;
        RectTransform _portraitSlot;
        readonly System.Random _rng = new();

        void Awake()
        {
            var profiles = Services.Get<ProfileService>();
            var opts = CharacterOptions.Instance;
            _look = profiles.HasProfile ? profiles.Current.appearance.Clone() : opts.Randomize(_rng);
            _name = profiles.HasProfile ? profiles.Current.displayName : "";

            BuildStage();
            BuildUi(profiles.HasProfile);
        }

        void BuildStage()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.15f, 0.24f);
            camGo.transform.position = new Vector3(0, 1.3f, -10f);
            camGo.AddComponent<AudioListener>();
            CozyLook.Apply(cam, LookPreset.LofiRoom, transform);

            var back = new GameObject("Backdrop").AddComponent<SpriteRenderer>();
            back.sprite = Backdrop();
            back.sortingOrder = -100;
            back.transform.position = new Vector3(0, 1.3f, 3f);

            var spot = new GameObject("Spotlight").AddComponent<SpriteRenderer>();
            spot.sprite = SpriteKit.SoftCircle;
            spot.color = new Color(1f, 0.85f, 0.65f, 0.35f);
            spot.sortingOrder = -90;
            spot.transform.position = new Vector3(1.4f, 1.2f, 2f);
            spot.transform.localScale = new Vector3(3.2f, 3.2f, 1f);

            var rug = new GameObject("Rug").AddComponent<SpriteRenderer>();
            rug.sprite = SpriteKit.ShadowBlob;
            rug.color = new Color(0.95f, 0.6f, 0.55f, 0.6f);
            rug.sortingOrder = -80;
            rug.transform.position = new Vector3(1.4f, 0.02f, 0.5f);
            rug.transform.localScale = new Vector3(2.4f, 0.9f, 1f);

            _stand = new GameObject("Stand").transform;
            _stand.position = new Vector3(1.4f, 0f, 0f);
            _stand.localScale = Vector3.one * 1.45f;
            _stand.rotation = Quaternion.Euler(0, Yaws[0], 0);
            _preview = CharacterVisual.Create(_stand, _look, "Preview");
            _anim = _preview.gameObject.AddComponent<CharacterAnimator>();
            _anim.Visual = _preview;
            _anim.PlayOneShot(CharacterPose.Wave, 1.8f);
        }

        static Sprite Backdrop() => SpriteKit.Get("creator_backdrop", () =>
        {
            var p = new Painter(640, 360);
            p.GradientV(0, 0, 640, 360, new Color(0.93f, 0.62f, 0.56f), new Color(0.36f, 0.26f, 0.42f));
            p.Circle(470, 180, 120, new Color(1f, 0.82f, 0.62f, 0.35f));
            p.Circle(470, 180, 70, new Color(1f, 0.9f, 0.72f, 0.5f));
            var rng = new System.Random(5);
            for (int i = 0; i < 40; i++)
                p.Circle(rng.Next(0, 640), rng.Next(200, 360), 1.5f + (float)rng.NextDouble() * 1.5f, new Color(1, 1, 1, 0.5f));
            // Rolling hills / skyline silhouette.
            for (int i = 0; i < 9; i++)
            {
                float x = i * 80 - 20, w = 60 + (i * 37) % 40, h = 60 + (i * 53) % 70;
                p.RoundRect(x, 40, w, h, 6, new Color(0.3f, 0.21f, 0.34f));
                for (int wy = 0; wy < 3; wy++)
                    for (int wx = 0; wx < 3; wx++)
                        if ((i + wx + wy) % 3 != 0) p.Rect(x + 10 + wx * 16, 60 + wy * 18, 7, 9, new Color(1f, 0.82f, 0.5f, 0.75f));
            }
            p.Rect(0, 0, 640, 52, new Color(0.42f, 0.3f, 0.36f));
            p.Grain(0.05f, 3);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 360f / 3.4f);
        });

        void BuildUi(bool editing)
        {
            var opts = CharacterOptions.Instance;
            var canvas = UiKit.CreateCanvas("CreatorUI", 20, transform);

            var panel = UiKit.Panel(canvas.transform, "Panel", UiKit.PanelColor, true, 28);
            panel.rectTransform.Anchor(new Vector2(0.03f, 0.04f), new Vector2(0.49f, 0.96f));
            var stack = UiKit.VStack(panel.transform, "Stack", 8, 26);
            stack.GetComponent<RectTransform>().Stretch();

            var header = UiKit.HStack(stack.transform, "Header", 16);
            _portraitSlot = UiKit.Rect("PortraitSlot", header.transform);
            _portraitSlot.Size(78, 78);
            var titles = UiKit.VStack(header.transform, "Titles", 0, 0);
            UiKit.Title(titles.transform, editing ? "Edit your character" : "Make your character", 38).Size(height: 46);
            UiKit.Label(titles.transform, "This is you in the lobby and in every game.", 22, color: UiKit.MutedText).Size(height: 28);
            titles.Size(flexWidth: 1);
            header.Size(height: 84);
            RefreshPortrait();

            var nameRow = UiKit.HStack(stack.transform, "NameRow", 10);
            UiKit.Label(nameRow.transform, "Name", 22, color: UiKit.MutedText).Size(width: 120, height: 48);
            UiKit.TextInput(nameRow.transform, _name, PlayerProfile.MaxNameLength, s => _name = s, "Your name").Size(height: 48, flexWidth: 1);

            // Tabs.
            var tabs = UiKit.HStack(stack.transform, "Tabs", 10);
            tabs.childForceExpandWidth = true;
            var lookTab = UiKit.VStack(stack.transform, "LookTab", 6, 0);
            var outfitTab = UiKit.VStack(stack.transform, "OutfitTab", 6, 0);
            Button lookBtn = null, outfitBtn = null;
            void Show(bool look)
            {
                lookTab.gameObject.SetActive(look);
                outfitTab.gameObject.SetActive(!look);
                lookBtn.GetComponent<Image>().color = look ? UiKit.AccentColor : UiKit.ButtonColor;
                outfitBtn.GetComponent<Image>().color = look ? UiKit.ButtonColor : UiKit.AccentColor;
                lookBtn.GetComponentInChildren<Text>().color = look ? UiKit.DarkText : UiKit.TextColor;
                outfitBtn.GetComponentInChildren<Text>().color = look ? UiKit.TextColor : UiKit.DarkText;
            }
            lookBtn = UiKit.Button(tabs.transform, "Look", () => Show(true), 24, UiKit.ButtonColor, IconKind.Person);
            outfitBtn = UiKit.Button(tabs.transform, "Outfit", () => Show(false), 24, UiKit.ButtonColor, IconKind.Star);
            lookBtn.Size(height: 52, flexWidth: 1);
            outfitBtn.Size(height: 52, flexWidth: 1);

            // ---- Look ----
            _bodyLabel = Stepper(lookTab.transform, "Body", () => Cycle(opts.bodies.ConvertAll(b => b.id), ref _look.bodyId, -1),
                                                         () => Cycle(opts.bodies.ConvertAll(b => b.id), ref _look.bodyId, 1));
            _hairLabel = Stepper(lookTab.transform, "Hair", () => Cycle(opts.hairs.ConvertAll(h => h.id), ref _look.hairId, -1),
                                                         () => Cycle(opts.hairs.ConvertAll(h => h.id), ref _look.hairId, 1));
            EnumStepper<EyeStyle>(lookTab.transform, "Eyes", () => _look.eyeStyle, v => _look.eyeStyle = v);
            EnumStepper<MouthStyle>(lookTab.transform, "Mouth", () => _look.mouthStyle, v => _look.mouthStyle = v);
            EnumStepper<FaceExtra>(lookTab.transform, "Extra", () => _look.faceExtra, v => _look.faceExtra = v);
            Swatches(lookTab.transform, "Skin", opts.skinTones, c => _look.skinTone = c);
            Swatches(lookTab.transform, "Hair color", opts.hairColors, c => _look.hairColor = c);
            Swatches(lookTab.transform, "Eye color", opts.EyeColors, c => _look.eyeColor = c);

            // ---- Outfit ----
            EnumStepper<TopStyle>(outfitTab.transform, "Top", () => _look.topStyle, v => _look.topStyle = v);
            EnumStepper<BottomStyle>(outfitTab.transform, "Bottom", () => _look.bottomStyle, v => _look.bottomStyle = v);
            Swatches(outfitTab.transform, "Top color", opts.outfitColors, c => _look.topColor = c);
            Swatches(outfitTab.transform, "Bottom color", opts.outfitColors, c => _look.bottomColor = c);
            Swatches(outfitTab.transform, "Shoes + details", opts.outfitColors, c => _look.accentColor = c);
            Show(true);

            UiKit.Spacer(stack.transform);

            var row = UiKit.HStack(stack.transform, "Buttons", 12);
            row.childForceExpandWidth = true;
            UiKit.Button(row.transform, "Surprise me", () => { _look = opts.Randomize(_rng); Refresh(true); }, 24, UiKit.ButtonColor, IconKind.Star).Size(height: 60, flexWidth: 1);
            if (editing) UiKit.Button(row.transform, "Cancel", () => Services.Get<SceneLoader>().Load(SceneId.Lobby)).Size(height: 60, flexWidth: 0.7f);
            UiKit.Button(row.transform, editing ? "Save" : "Go home", Save, 26, UiKit.AccentColor, IconKind.Home).Size(height: 60, flexWidth: 1.2f);

            // Preview controls (right side, under the character).
            var tools = UiKit.HStack(canvas.transform, "PreviewTools", 12, 0, TextAnchor.MiddleCenter);
            tools.GetComponent<RectTransform>().Place(new Vector2(0.75f, 0.05f), new Vector2(820, 64), new Vector2(0.5f, 0f));
            UiKit.Button(tools.transform, "", () => Turn(-1), 24, null, IconKind.Play).Size(64, 60).transform.localRotation = Quaternion.Euler(0, 0, 180);
            UiKit.Button(tools.transform, "Wave", () => _anim.PlayOneShot(CharacterPose.Wave, 1.6f), 22, null, IconKind.Hand).Size(150, 60);
            UiKit.Button(tools.transform, "Cheer", () => _anim.PlayOneShot(CharacterPose.Cheer, 1.2f), 22, null, IconKind.Star).Size(150, 60);
            UiKit.Button(tools.transform, "Dance", () => _anim.PlayOneShot(CharacterPose.Dance, 2.5f), 22, null, IconKind.Heart).Size(150, 60);
            UiKit.Button(tools.transform, "", () => Turn(1), 24, null, IconKind.Play).Size(64, 60);

            RefreshLabels();
        }

        readonly List<System.Action> _labelUpdaters = new();

        void EnumStepper<T>(Transform parent, string title, System.Func<string> get, System.Action<string> set) where T : struct, System.Enum
        {
            var values = (T[])System.Enum.GetValues(typeof(T));
            int Index() => System.Math.Max(0, System.Array.IndexOf(values, CharacterOptions.Parse(get(), values[0])));
            Text label = null;
            label = Stepper(parent, title,
                () => set(values[(Index() - 1 + values.Length) % values.Length].ToString()),
                () => set(values[(Index() + 1) % values.Length].ToString()));
            _labelUpdaters.Add(() => label.text = Pretty(values[Index()].ToString()));
        }

        static string Pretty(string s) => System.Text.RegularExpressions.Regex.Replace(s, "(?<=[a-z])([A-Z])", " $1");

        Text Stepper(Transform parent, string title, System.Action prev, System.Action next)
        {
            var row = UiKit.HStack(parent, title, 10);
            UiKit.Label(row.transform, title, 22, color: UiKit.MutedText).Size(width: 120, height: 42);
            UiKit.Button(row.transform, "<", () => { prev(); Refresh(true); }, 24).Size(width: 52, height: 42);
            var pill = UiKit.Panel(row.transform, "Value", UiKit.PanelLight, false, 16, false);
            pill.Size(width: 220, height: 42);
            var value = UiKit.Label(pill.transform, "", 26, TextAnchor.MiddleCenter);
            value.fontStyle = FontStyle.Bold;
            value.rectTransform.Stretch();
            UiKit.Button(row.transform, ">", () => { next(); Refresh(true); }, 24).Size(width: 52, height: 42);
            return value;
        }

        void Swatches(Transform parent, string title, List<Color> colors, System.Action<Color> set)
        {
            UiKit.Label(parent, title, 20, color: UiKit.MutedText).Size(height: 24);
            var row = UiKit.HStack(parent, title + " swatches", 7);
            foreach (var color in colors)
            {
                var c = color;
                var img = UiKit.Picture(row.transform, SpriteKit.InkCircle, c, "Swatch");
                img.raycastTarget = true;
                img.Size(38, 38);
                var btn = img.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() => { set(c); Refresh(false); });
                img.gameObject.AddComponent<UiHover>().HoverScale = 1.18f;
            }
        }

        static void Cycle(List<string> ids, ref string current, int dir)
        {
            int i = Mathf.Max(0, ids.IndexOf(current));
            current = ids[(i + dir + ids.Count) % ids.Count];
        }

        void Turn(int dir)
        {
            _yawIndex = (_yawIndex + dir + Yaws.Length) % Yaws.Length;
            _stand.rotation = Quaternion.Euler(0, Yaws[_yawIndex], 0);
        }

        void Refresh(bool bigChange)
        {
            _preview.Apply(_look);
            RefreshLabels();
            RefreshPortrait();
            if (bigChange) _anim.PlayOneShot(CharacterPose.Cheer, 0.8f);
        }

        void RefreshPortrait()
        {
            foreach (Transform child in _portraitSlot) Destroy(child.gameObject);
            var p = CharacterPortrait.Create(_portraitSlot, _look, 78);
            p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f);
            p.anchoredPosition = Vector2.zero;
        }

        void RefreshLabels()
        {
            var opts = CharacterOptions.Instance;
            _bodyLabel.text = opts.GetBody(_look.bodyId).label;
            _hairLabel.text = opts.GetHair(_look.hairId).label;
            foreach (var u in _labelUpdaters) u();
        }

        void Save()
        {
            var profiles = Services.Get<ProfileService>();
            PlayerProfile profile;
            if (profiles.HasProfile)
            {
                profile = profiles.Current;
                profile.displayName = PlayerProfile.SanitizeName(_name);
                profile.appearance = _look.Clone();
            }
            else
            {
                profile = PlayerProfile.CreateNew(_name, _look);
            }
            profiles.Save(profile);
            Services.Get<SceneLoader>().Load(SceneId.Lobby, tip: $"Welcome home, {profile.displayName}!");
        }

        void Update()
        {
            if (GameInput.IsTyping) return;
            var m = GameInput.Move;
            if (m.WasPressedThisFrame())
            {
                var v = m.ReadValue<Vector2>();
                if (Mathf.Abs(v.x) > 0.5f) Turn(v.x > 0 ? 1 : -1);
            }
        }
    }
}

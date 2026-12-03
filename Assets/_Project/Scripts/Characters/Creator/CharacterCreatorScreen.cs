using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.Characters
{
    /// <summary>
    /// Scene entry for CharacterCreator: an illustrated plant-corner backdrop with a big preview, plus a side panel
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
        int _yawIndex;
        RectTransform _portraitSlot;
        readonly System.Random _rng = new();

        void Awake()
        {
            Audio.PlayMusic(MusicTrack.Lobby);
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
            cam.orthographicSize = 1.32f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.13f, 0.11f);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = Vector3.forward;
            camGo.transform.position = new Vector3(0, 0.98f, -10f);
            camGo.AddComponent<AudioListener>();
            CozyLook.Apply(cam, LookPreset.LofiRoom, transform);

            var back = new GameObject("Backdrop").AddComponent<SpriteRenderer>();
            back.sprite = Backdrop();
            back.sortingOrder = -100;
            back.transform.position = new Vector3(0, 0f, 3f);

            _stand = new GameObject("Stand").transform;
            _stand.position = new Vector3(StandX, 0f, 0f);
            _stand.rotation = Quaternion.Euler(0, Yaws[0], 0);
            _preview = CharacterVisual.Create(_stand, _look, "Preview", hiRes: true);
            _anim = _preview.gameObject.AddComponent<CharacterAnimator>();
            _anim.Visual = _preview;
            _anim.PlayOneShot(CharacterPose.Wave, 1.8f);
        }

        const float StandX = 1.3f;
        // Backdrop size in drawing units (1/40 m) and the floor line (where the preview stands).
        const float BackW = 240f, BackH = 124f, FloorRow = 22f;

        /// <summary>
        /// A sunny plant corner in the lofi style of the lobby: teal wall with beadboard, a big bright
        /// window full of leaves behind the preview, a hanging pothos, a monstera and a fiddle-leaf
        /// fig, a little shelf, dappled light, a honey wood floor and a round rug under the preview.
        /// Pivot on the floor line, at the horizontal center.
        /// </summary>
        static Sprite Backdrop() => SpriteKit.Get("creator_backdrop_toon", () =>
        {
            var c = new ToonCanvas(0f, 0f, BackW, BackH, 8f) { LineWidth = 0.3f };
            Vector2 V(float x, float y) => new(x, y);
            Tone T(int rgb, float sh = 0.8f) => new(Tone.Hex(rgb), sh);
            float sx = BackW / 2f + StandX * 40f;     // the preview column
            float fl = FloorRow;

            // Wall: teal, brighter around the window.
            c.Fill(Sd.Rect(0f, fl, BackW, BackH - fl), p =>
            {
                float glow = Mathf.Exp(-(p - V(sx, fl + 60f)).sqrMagnitude / (90f * 90f)) * 0.22f;
                var col = Color.Lerp(Tone.Hex(0xA9B49E), Tone.Hex(0x8E9A84), Mathf.Clamp01((p.y - fl - 50f) / 60f) * 0.7f);
                return Color.Lerp(col, Tone.Hex(0xF2E4BC), glow);
            });
            for (float x = 4f; x < BackW; x += 12f) c.Over(Sd.Rect(x, fl + 30f, 1.2f, BackH - fl - 30f), Tone.Hex(0xBAC3AC), 0.25f);
            // Beadboard and rail.
            c.Fill(Sd.Rect(0f, fl, BackW, 28f), p => Color.Lerp(Tone.Hex(0x8A967F), Tone.Hex(0x98A48C), (p.y - fl) / 28f));
            for (float x = 3f; x < BackW; x += 6f) c.Fill(Sd.Rect(x, fl + 3f, 0.7f, 24f), new Color(0.42f, 0.47f, 0.38f, 0.5f));
            c.Paint(Sd.Rect(-1f, fl + 27f, BackW + 2f, 3.4f, 0.8f), T(0xEDE6D2, 0.84f), 1f, 0.5f);
            c.Paint(Sd.Rect(-1f, fl - 0.5f, BackW + 2f, 4f), T(0x8A5E40, 0.78f), 1f, 0.4f);

            // Window behind the preview, full of sunlit leaves.
            float wx0 = sx - 34f, wx1 = sx + 34f, wy0 = fl + 38f, wy1 = fl + 98f;
            var glass = Sd.Rect(wx0, wy0, wx1 - wx0, wy1 - wy0);
            c.Fill(glass, p => Color.Lerp(Tone.Hex(0xEAF4DA), Tone.Hex(0xC9E6E0), (p.y - wy0) / (wy1 - wy0)));
            var rnd = new System.Random(4);
            var leafTones = new[] { ToonKit.LeafDark, ToonKit.LeafMid, ToonKit.LeafLight, ToonKit.LeafSun };
            for (int layer = 0; layer < 4; layer++)
                for (int i = 0; i < 9; i++)
                {
                    float cx = wx0 + (float)rnd.NextDouble() * (wx1 - wx0);
                    float cy = wy0 + (float)rnd.NextDouble() * 38f + layer * 4f;
                    float r = 9f + (float)rnd.NextDouble() * 7f;
                    var blob = Sd.Circle(V(cx, cy), r).Wave(r * 0.18f, 0.25f, i + layer * 5f) & glass;
                    c.Paint(blob, leafTones[layer], r * 0.35f, r * 0.12f, 0f);
                }
            c.Over(Sd.Box(V(sx - 14f, fl + 74f), V(2.6f, 40f), 0f, -35f) & glass, Color.white, 0.18f);
            var paint = T(0xF2EDE2, 0.84f);
            c.Paint(Sd.Rect(wx0 - 4f, wy0 - 3f, wx1 - wx0 + 8f, wy1 - wy0 + 7f, 1f) - glass, paint, 1.4f, 0.5f);
            c.Paint(Sd.Rect(sx - 1.2f, wy0, 2.4f, wy1 - wy0), paint, 0.8f, 0.3f);
            c.Paint(Sd.Rect(wx0, wy0 + 32f, wx1 - wx0, 2.2f), paint, 0.8f, 0.3f);
            c.Paint(Sd.Rect(wx0 - 7f, wy0 - 6f, wx1 - wx0 + 14f, 5f, 1f), paint, 1.6f, 0.6f);
            ToonKit.SmallPlant(c, wx0 + 2f, wy0 - 1f, 5.6f, T(0xC8775A), 41);
            ToonKit.SmallPlant(c, wx1 - 3f, wy0 - 1f, 5f, T(0xEDE3D0, 0.84f), 43);
            // Linen curtains.
            foreach (float cx in new[] { wx0 - 6f, wx1 + 6f })
            {
                var cloth = Sd.Poly(V(cx - 7f, wy1 + 6f), V(cx + 7f, wy1 + 6f), V(cx + 5f, fl + 54f), V(cx + 7f, fl + 30f), V(cx - 7f, fl + 30f), V(cx - 5f, fl + 54f)).Grow(0.6f);
                c.Paint(cloth, T(0x9C5A3A, 0.78f), 2.4f, 0.6f);
                for (float x = cx - 5f; x < cx + 6f; x += 3.4f) c.Over(Sd.Cone(V(x, wy1 + 5f), V(x, fl + 31f), 0.4f, 0.6f) & cloth, Tone.Hex(0x7A4028), 0.7f);
                c.Paint(Sd.Rect(cx - 6f, fl + 53f, 12f, 2.4f, 1f), T(0x3E3632, 0.8f), 0.6f, 0.3f);
            }
            c.Paint(Sd.Rect(wx0 - 16f, wy1 + 5f, wx1 - wx0 + 32f, 1.8f, 0.9f), T(0xC9A05A), 0.5f, 0.3f);

            // Hanging pothos and a shelf with books.
            float hx = wx0 - 26f;
            foreach (float dx in new[] { -3f, 0f, 3f }) c.Fill(Sd.Capsule(V(hx + dx, fl + 88f), V(hx, BackH), 0.3f), Tone.Hex(0xE8D9BE));
            c.Paint(Sd.Rect(hx - 4.5f, fl + 82f, 9f, 6.5f, 2.2f), T(0xEDE3D0, 0.84f), 1.2f, 0.4f);
            ToonKit.Vine(c, V(hx - 3f, fl + 86f), V(hx - 8f, fl + 74f), V(hx - 6f, fl + 58f), 3.6f, 1);
            ToonKit.Vine(c, V(hx + 3f, fl + 86f), V(hx + 7f, fl + 76f), V(hx + 5f, fl + 64f), 3.4f, 2);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(20f, 160f, i / 6f) * Mathf.Deg2Rad;
                ToonKit.Leaf(c, V(hx, fl + 87f), V(hx + Mathf.Cos(a) * 8f, fl + 87f + Mathf.Sin(a) * 5.5f), 3.6f, i % 2 == 0 ? ToonKit.LeafMid : ToonKit.LeafSun, false);
            }
            float shX = wx1 + 22f, shY = fl + 62f;
            c.Paint(Sd.Rect(shX - 14f, shY, 28f, 2.6f, 0.6f), T(0xA06E48, 0.78f), 1f, 0.4f);
            float bx = shX - 12f;
            int[] books = { 0xD9786E, 0x7FA6C9, 0xEAC56E, 0x8DBB8C, 0xB295D6 };
            for (int i = 0; i < books.Length; i++) { float w = 2.4f + (i % 2) * 0.8f; c.Paint(Sd.Rect(bx, shY + 2.6f, w, 9f + (i % 3) * 1.5f, 0.4f), T(books[i], 0.82f), 0.8f, 0.3f); bx += w + 0.15f; }
            ToonKit.Vine(c, V(shX + 8f, shY + 4f), V(shX + 12f, shY - 6f), V(shX + 10f, shY - 20f), 3.2f, 7);
            ToonKit.SmallPlant(c, shX + 8f, shY + 2.6f, 6f, T(0xC8775A), 9);

            // Floor and a round rug under the preview.
            var planks = new[] { Tone.Hex(0xC08B6C), Tone.Hex(0xC69373), Tone.Hex(0xCC9A7A), Tone.Hex(0xBA8667) };
            c.Fill(Sd.Rect(0f, 0f, BackW, fl), p =>
            {
                float t = fl - p.y;
                int row = Mathf.FloorToInt(t / 4.4f);
                float len = 54f + (row * 13) % 22;
                float off = (row * 37) % len;
                int plank = Mathf.FloorToInt((p.x + off) / len);
                var col = planks[Mathf.Abs(row * 7 + plank * 13) % planks.Length];
                if (t - row * 4.4f < 0.5f || (p.x + off) - plank * len < 0.5f) col = Color.Lerp(col, Tone.Hex(0xE3BFA2), 0.7f);
                return Color.Lerp(col, Tone.Hex(0x4A3428), Mathf.Clamp01(1f - t / 4f) * 0.5f);
            });
            ToonKit.Contact(c, sx, fl - 9f, 40f, 9f, 0.18f);
            var rug = Sd.Ellipse(V(sx, fl - 9f), 34f, 8f);
            c.Paint(rug, T(0xF0E6D2, 0.88f), 1.4f, 0.4f);
            c.Fill(Sd.Ellipse(V(sx, fl - 9f), 29f, 6.4f).Ring(1.2f), Tone.Hex(0x4F807A));
            c.Fill(Sd.Ellipse(V(sx, fl - 9f), 22f, 4.6f).Ring(0.9f), Tone.Hex(0xD9786E));
            c.Fill(Sd.Ellipse(V(sx, fl - 9f), 14f, 2.8f).Ring(0.8f), Tone.Hex(0xE8B560));
            // Sunlight on the floor, dappled by the leaves outside.
            var sun = Sd.Poly(V(sx - 30f, fl - 1f), V(sx + 30f, fl - 1f), V(sx + 40f, 2f), V(sx - 20f, 2f));
            c.Fill(sun, p => new Color(1f, 0.97f, 0.85f, Mathf.Clamp01((Mathf.PerlinNoise(p.x * 0.14f, p.y * 0.4f) - 0.42f) * 3f) * 0.22f));

            // A monstera on the right, a fiddle-leaf fig on the left of the preview.
            float mx = sx + 52f;
            ToonKit.Contact(c, mx, fl - 2f, 13f, 2.4f);
            var stems = new[] { (V(mx, fl + 14f), V(mx - 22f, fl + 58f), 21f), (V(mx, fl + 14f), V(mx + 22f, fl + 62f), 20f), (V(mx, fl + 14f), V(mx - 4f, fl + 72f), 18f), (V(mx, fl + 14f), V(mx + 14f, fl + 40f), 17f), (V(mx, fl + 14f), V(mx - 20f, fl + 34f), 16f) };
            int k = 0;
            foreach (var (root, tip, w) in stems)
            {
                var mid = Vector2.Lerp(root, tip, 0.55f);
                c.Fill(Sd.Curve(root, mid + V(0f, 3f), mid, 0.6f, 0.45f), ToonKit.LeafDark.Shadow);
                ToonKit.Monstera(c, mid, mid + (tip - mid).normalized * w * 1.15f, w, k % 3 == 0 ? ToonKit.LeafDark : k % 3 == 1 ? ToonKit.LeafMid : ToonKit.LeafLight, k + 3);
                k++;
            }
            var basket = Sd.Poly(V(mx - 12f, fl + 15f), V(mx + 12f, fl + 15f), V(mx + 9f, fl - 1.5f), V(mx - 9f, fl - 1.5f)).Grow(0.8f);
            c.Paint(basket, T(0xD8B98A, 0.8f), 3f, 0.6f);
            for (float y = fl; y < fl + 15f; y += 2.4f) c.Over(Sd.Rect(mx - 14f, y, 28f, 0.6f) & basket, Tone.Hex(0xB08E62), 0.8f);

            float fx = sx - 50f;
            ToonKit.Contact(c, fx, fl - 2f, 9f, 2f);
            c.Fill(Sd.Curve(V(fx, fl + 10f), V(fx - 1.5f, fl + 40f), V(fx + 0.5f, fl + 66f), 0.9f, 0.6f), Tone.Hex(0x6E4A34));
            var r2 = new System.Random(6);
            for (int i = 0; i < 14; i++)
            {
                float y = fl + 22f + i * 3.2f;
                float side = i % 2 == 0 ? -1f : 1f;
                float len = 9f + (float)r2.NextDouble() * 4f - Mathf.Max(0f, y - fl - 58f) * 0.3f;
                var a = V(fx + side * 0.5f, y);
                ToonKit.Leaf(c, a, a + V(side * len * 0.85f, len * 0.45f + (float)r2.NextDouble() * 3f), len * 0.62f, i % 3 == 0 ? ToonKit.LeafDark : i % 3 == 1 ? ToonKit.LeafMid : ToonKit.LeafLight);
            }
            ToonKit.Pot(c, fx, fl - 1.5f, 15f, 13f, T(0xEDE3D0, 0.84f));

            c.Mottle(0.06f, 0.012f, 7, 0.6f, 90f);
            return c.ToSprite(new Vector2(BackW / 2f, FloorRow), 40f, "creator_backdrop");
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
            UiKit.Label(titles.transform, editing ? "This is you in the lobby and in every game." : "Welcome to Cozy Central! This is you in every game.", 22, color: UiKit.MutedText).Size(height: 28);
            titles.Size(flexWidth: 1);
            header.Size(height: 84);
            RefreshPortrait();

            var nameRow = UiKit.HStack(stack.transform, "NameRow", 10);
            UiKit.Label(nameRow.transform, "Name", 22, color: UiKit.MutedText).Size(width: 120, height: 48);
            UiKit.TextInput(nameRow.transform, _name, PlayerProfile.MaxNameLength, s => _name = s, "Your name").Size(height: 48, flexWidth: 1);

            // Appearance: who you are, your colors and your outfit colors.
            var look = UiKit.VStack(stack.transform, "Look", 10, 0);
            GenderRow(look.transform, opts);
            Swatches(look.transform, "Skin color", opts.skinTones, c => _look.skinTone = c);
            Swatches(look.transform, "Hair color", opts.hairColors, c => _look.hairColor = c);
            Swatches(look.transform, "Eye color", opts.EyeColors, c => _look.eyeColor = c);
            Swatches(look.transform, "Hoodie color", opts.ClothesColors, c => _look.clothesTop = c, true);
            Swatches(look.transform, "Pants color", opts.ClothesColors, c => _look.clothesBottom = c, true);

            // the Cozy Central logo fills the space above the buttons
            var logoSpace = UiKit.Rect("LogoSpace", stack.transform);
            var le = logoSpace.gameObject.AddComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.minHeight = 0f;
            Logos.Fill(logoSpace, Logos.CozyCentral, 8f);

            var row = UiKit.HStack(stack.transform, "Buttons", 12);
            row.childForceExpandWidth = true;
            UiKit.Button(row.transform, "Surprise me", () => { _look = opts.Randomize(_rng); Refresh(true); }, 24, UiKit.ButtonColor, IconKind.Star).Size(height: 60, flexWidth: 1);
            if (editing) UiKit.Button(row.transform, "Cancel", () => Services.Get<SceneLoader>().Load(SceneId.Lobby)).Size(height: 60, flexWidth: 0.7f);
            UiKit.Button(row.transform, editing ? "Save" : "Go home", Save, 26, UiKit.AccentColor, IconKind.Home).Size(height: 60, flexWidth: 1.2f);

            // Preview controls (right side, under the character).
            var tools = UiKit.HStack(canvas.transform, "PreviewTools", 12, 0, TextAnchor.MiddleCenter);
            tools.GetComponent<RectTransform>().Place(new Vector2(0.75f, 0.05f), new Vector2(820, 64), new Vector2(0.5f, 0f));
            var left = UiKit.Button(tools.transform, "", () => Turn(-1), 24, null, IconKind.Play);
            left.Size(64, 60);
            left.transform.Find("Face/Content/Chip/Icon Play").localRotation = Quaternion.Euler(0, 0, 180);   // pointing left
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

        /// <summary>Male / Female as two toggle buttons; the picked one is highlighted.</summary>
        void GenderRow(Transform parent, CharacterOptions opts)
        {
            var row = UiKit.HStack(parent, "Gender", 10);
            UiKit.Label(row.transform, "Gender", 22, color: UiKit.MutedText).Size(width: 120, height: 42);
            foreach (Gender g in System.Enum.GetValues(typeof(Gender)))
            {
                var gender = g;
                var btn = UiKit.Button(row.transform, g.ToString(), () => { opts.SetGender(_look, gender); Refresh(true); }, 22);
                btn.Size(width: 158, height: 42);
                _labelUpdaters.Add(() =>
                {
                    // the chosen one is a cream (primary) button, the other a teal one
                    bool on = CharacterOptions.GenderOf(_look) == gender;
                    UiKit.SetButtonStyle(btn, on ? UiKit.AccentColor : UiKit.ButtonColor);
                });
            }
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

        /// <summary>A row of color swatches. With painted = true, the first swatch (light, marked
        /// with an x) keeps the outfit as painted.</summary>
        void Swatches(Transform parent, string title, List<Color> colors, System.Action<Color> set, bool painted = false)
        {
            UiKit.Label(parent, title, 20, color: UiKit.MutedText).Size(height: 24);
            var row = UiKit.HStack(parent, title + " swatches", 7);
            if (painted)
            {
                var img0 = UiKit.Picture(row.transform, SpriteKit.InkCircle, new Color(0.9f, 0.9f, 0.88f), "Painted");
                img0.raycastTarget = true;
                img0.Size(38, 38);
                var mark = UiKit.Label(img0.transform, "x", 24, TextAnchor.MiddleCenter, new Color(0.22f, 0.27f, 0.26f));
                var mrt = mark.rectTransform;
                mrt.anchorMin = Vector2.zero; mrt.anchorMax = Vector2.one;
                mrt.offsetMin = Vector2.zero; mrt.offsetMax = new Vector2(0f, 3f);
                mark.raycastTarget = false;
                img0.gameObject.AddComponent<Button>().onClick.AddListener(() => { set(Color.clear); Refresh(false); });
                img0.gameObject.AddComponent<UiHover>().HoverScale = 1.18f;
            }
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

using System;
using System.Collections.Generic;
using System.Globalization;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    public enum Eyes { Open, Closed, Happy, Dizzy }
    public enum Mouth { Rest, Open }

    /// <summary>
    /// Cozy Central's people, from the sprite sheets in Resources/Art/People: a young man in the same anime style (zip
    /// hoodie, tee, jeans, sneakers) and a young woman in anime style (grey hoodie, joggers,
    /// slippers). Each sheet has walking (three-quarter and back views), gestures, sitting,
    /// sipping coffee, napping and knocked-out frames, packed by the sheet tool with a mask that
    /// marks hair, skin and eyes. Each look recolors those from the player's choices
    /// (skin tone, hair color, eye color) into its own texture, cached per look.
    /// Frame metadata (Male.txt / Female.txt): name, rect, pivot, pixels per meter, head and hand points.
    /// </summary>
    public sealed partial class PeopleArt
    {
        /// <summary>Reference resolution of the gear art (pixels per meter).</summary>
        public const float Ppu = 170f;
        /// <summary>Close-up resolution (kept for callers; the sheets are drawn at one resolution).</summary>
        public const float HiResPpu = 380f;

        public sealed class Frame
        {
            public Sprite Sprite;
            /// <summary>Head center and right hand, in meters from the sprite pivot (unmirrored).</summary>
            public Vector2 Head, Hand;
            public float HandAngle;
            /// <summary>Drawn from a painted outfit sheet, which draws its own headband: the separate
            /// head gear hides while it shows.</summary>
            public bool OwnHeadgear;
            /// <summary>Drawn with its own weapon (a painted costume: the sword on the back, drawn in
            /// its cuts and throws): the held weapon hides while it shows.</summary>
            public bool OwnWeapon;
            /// <summary>The view the drawing was made from, where it differs from the view the camera
            /// gives (a three-quarter walk used for walking straight at the camera): the head gear,
            /// blink and mouth follow it.</summary>
            public PaperView? DrawnView;
            /// <summary>The face is turned away or side on: no blink or mouth over it.</summary>
            public bool NoFace;
        }

        public sealed class Anim
        {
            /// <summary>Three-quarter (side) frames, frames facing the camera (optional) and back frames.</summary>
            public Frame[] FrontFrames, SouthFrames, BackFrames;
            /// <summary>How many steps one pass through the frames covers (walk cycles).</summary>
            public int FrontSteps = 1, SouthSteps = 1, BackSteps = 1;
            /// <summary>Optional: a walk drawn in every direction (indexed by <see cref="WalkDir"/>), two
            /// steps per loop; used instead of the per-view frames where the sheet has it.</summary>
            public Frame[][] Dirs;
            /// <summary>The frames for the heading where drawn that way, else for the view.</summary>
            public Frame[] For(PaperView v, WalkDir d) => Dirs != null ? Dirs[(int)d] : For(v);
            public int StepsFor(PaperView v, WalkDir d) => Dirs != null ? 2 : StepsFor(v);
            public Frame[] For(PaperView v) =>
                v == PaperView.Back && BackFrames != null ? BackFrames :
                v == PaperView.Front && SouthFrames != null ? SouthFrames : FrontFrames;
            public int StepsFor(PaperView v) =>
                v == PaperView.Back && BackFrames != null ? BackSteps :
                v == PaperView.Front && SouthFrames != null ? SouthSteps : FrontSteps;
            public Frame[] Front => FrontFrames;
            public Frame[] Side => FrontFrames;
            public Frame[] Back => BackFrames ?? FrontFrames;
        }

        // ---------------- sheets ----------------

        sealed class FrameInfo
        {
            public Rect Rect;
            public Vector2 Pivot, Head, Hand;   // pixels from the frame's bottom-left
            public float Ppm;
        }

        sealed class Sheet
        {
            public int W, H;
            public Color32[] Px, Mask, Clothes;
            /// <summary>Optional: the arm cut for the boned moves (PeopleArt.Puppet) and the samurai
            /// mask regions (red = the face mask, green = the headband).</summary>
            public Color32[] Bones, Samurai;
            /// <summary>"arms" lines: per frame, shoulder / elbow / hand of the left and right arm.</summary>
            public readonly Dictionary<string, Vector2[]> Arms = new();
            public Color RefHair, RefSkin, RefEye, RefTop, RefBottom;
            /// <summary>"stride" line: ground covered by one step of the sheet's filmed walks, in meters (0 = none).</summary>
            public float Stride;
            public readonly Dictionary<string, FrameInfo> Frames = new();
        }

        static readonly Dictionary<string, Sheet> Sheets = new();

        static Sheet LoadSheet(string name, bool optional = false)
        {
            if (Sheets.TryGetValue(name, out var s)) return s;
            s = new Sheet();
            var tex = Resources.Load<Texture2D>("Art/People/" + name);
            var mask = Resources.Load<Texture2D>("Art/People/" + name + "Mask");
            var clothes = Resources.Load<Texture2D>("Art/People/" + name + "ClothesMask");
            var bones = Resources.Load<Texture2D>("Art/People/" + name + "Bones");
            var samurai = Resources.Load<Texture2D>("Art/People/" + name + "Samurai");
            var meta = Resources.Load<TextAsset>("Art/People/" + name);
            if (tex == null || meta == null)
            {
                if (!optional) Debug.LogWarning($"[PeopleArt] Missing sprite sheet Art/People/{name}.");
                Sheets[name] = s;
                return s;
            }
            s.W = tex.width; s.H = tex.height;
            s.Px = tex.GetPixels32();
            s.Mask = mask != null && mask.width == tex.width && mask.height == tex.height ? mask.GetPixels32() : null;
            s.Clothes = clothes != null && clothes.width == tex.width && clothes.height == tex.height ? clothes.GetPixels32() : null;
            s.Bones = bones != null && bones.width == tex.width && bones.height == tex.height ? bones.GetPixels32() : null;
            s.Samurai = samurai != null && samurai.width == tex.width && samurai.height == tex.height ? samurai.GetPixels32() : null;
            foreach (var raw in meta.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                var f = line.Split(' ');
                if (f[0] == "ref")
                {
                    s.RefHair = Rgb(f[1]); s.RefSkin = Rgb(f[2]); s.RefEye = Rgb(f[3]);
                    continue;
                }
                if (f[0] == "cref")
                {
                    s.RefTop = Rgb(f[1]); s.RefBottom = Rgb(f[2]);
                    continue;
                }
                if (f[0] == "stride")
                {
                    s.Stride = float.Parse(f[1], CultureInfo.InvariantCulture);
                    continue;
                }
                if (f[0] == "arms")
                {
                    var pts = new Vector2[6];
                    for (int k = 0; k < 6; k++)
                    {
                        var xy = f[2 + k].Split(',');
                        pts[k] = new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
                    }
                    s.Arms[f[1]] = pts;
                    continue;
                }
                float F(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
                s.Frames[f[0]] = new FrameInfo
                {
                    Rect = new Rect(F(1), F(2), F(3), F(4)),
                    Pivot = new Vector2(F(5), F(6)),
                    Ppm = F(7),
                    Head = new Vector2(F(8), F(9)),
                    Hand = new Vector2(F(10), F(11)),
                };
            }
            Sheets[name] = s;
            return s;
        }

        static Color Rgb(string s)
        {
            var p = s.Split(',');
            return new Color(int.Parse(p[0]) / 255f, int.Parse(p[1]) / 255f, int.Parse(p[2]) / 255f);
        }

        // ---------------- per look ----------------

        readonly Dictionary<string, Anim> _anims = new();
        readonly List<UnityEngine.Object> _owned = new();
        readonly string _key;
        readonly Sheet _sheet;
        Texture2D _tex;
        // A painted outfit (e.g. the male ninja's gi): its frames replace the base frames of the same name.
        Sheet _outfit;
        Texture2D _outfitTex;

        /// <summary>Whether this look has an animation of that name (Get falls back to idle).</summary>
        public bool HasAnim(string name) => _anims.ContainsKey(name);

        public readonly bool HiRes;
        public readonly bool Female;
        /// <summary>Standing height in meters (feet to the top of the hair).</summary>
        public float Height { get; private set; } = 1.45f;
        /// <summary>Seat point above the feet, in meters (so the head height when seated works out).</summary>
        public float HipHeight { get; private set; } = 0.5f;
        public float HeadRadius => 0.19f;
        /// <summary>Whether the sheet has a pose for sitting on a floor cushion (legs folded up).</summary>
        public bool CanFloorSit => true;
        /// <summary>Ground covered by one step of the walk frames, in meters, where the walk was filmed
        /// (measured from the planted foot, so stepping at this length keeps the feet from sliding); else 0.</summary>
        public float Stride => _outfit != null && _outfit.Stride > 0f ? _outfit.Stride : _sheet.Stride;

        Sprite _portrait;
        /// <summary>Head and shoulders, front view (round UI avatars).</summary>
        public Sprite Portrait => _portrait ??= MakePortrait();
        /// <summary>The sheets draw faces as they are (no blink / talking overlays).</summary>
        public Sprite BlinkFront => null;
        public Sprite BlinkSide => null;
        public Sprite MouthFront => null;
        public Sprite MouthSide => null;

        static readonly Dictionary<string, PeopleArt> Cache = new();

        public static PeopleArt For(CharacterAppearance look, bool hiRes = false)
        {
            look ??= new CharacterAppearance();
            string key = (hiRes ? "hi:" : "") + JsonUtility.ToJson(look);
            // (made again if Unity has destroyed its texture since: a scene change or play mode
            // stopping with domain reload off)
            if (Cache.TryGetValue(key, out var p) && (p._tex != null || ReferenceEquals(p._tex, null))) return p;
            p = new PeopleArt(look, hiRes, key);
            Cache[key] = p;
            return p;
        }

        /// <summary>Frees the texture (only for looks nobody shows anymore, e.g. old creator previews).</summary>
        public void Dispose()
        {
            Cache.Remove(_key);
            foreach (var o in _owned) if (o != null) UnityEngine.Object.Destroy(o);
            _owned.Clear();
        }

        PeopleArt(CharacterAppearance a, bool hiRes, string key)
        {
            HiRes = hiRes;
            _key = key;
            Female = CharacterOptions.GenderOf(a) == Gender.Female;
            _sheet = LoadSheet(Female ? "Female" : "Male");
            if (_sheet.Px == null) { BuildPlaceholder(); return; }
            var baseLook = a;
            if (!string.IsNullOrEmpty(a.outfit))
            {
                // "Ninja/Samurai": the ninja sheet worn as a samurai (lacquered face mask, red headband)
                var parts = a.outfit.Split('/');
                var o = LoadSheet((Female ? "Female" : "Male") + parts[0], true);
                if (o.Px != null)
                {
                    _outfit = o;
                    _outfitLook = a;
                    _samurai = parts.Length > 1 && parts[1] == "Samurai" && o.Samurai != null;
                    // The outfit is painted as it is: only hair and skin follow the look
                    // (its eyes stay as drawn, so they match from frame to frame).
                    _outfitTex = Recolor(o, a, false, "People_" + (Female ? "Female" : "Male") + parts[0], OutfitPixel);
                    // Poses the outfit has no drawing for (sitting, napping...) use the everyday frames
                    // in dark clothes, so the costume doesn't flip back to a bright hoodie.
                    if (a.clothesTop.a < 0.5f || a.clothesBottom.a < 0.5f)
                    {
                        baseLook = a.Clone();
                        if (baseLook.clothesTop.a < 0.5f) baseLook.clothesTop = new Color(0.2f, 0.2f, 0.25f);
                        if (baseLook.clothesBottom.a < 0.5f) baseLook.clothesBottom = new Color(0.15f, 0.15f, 0.19f);
                    }
                }
            }
            _tex = Recolor(_sheet, baseLook, true, Female ? "People_Female" : "People_Male");
            Build();
        }

        public Anim Get(string name) => _anims.TryGetValue(name, out var a) ? a : _anims["idle"];

        // ---------------- recolor ----------------

        static float Lum(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        /// <summary>Paint a target color with the source pixel's shading (relative to the sheet's reference color).</summary>
        static Color Shade(Color src, Color reference, Color target, float shine, float contrast = 1f)
        {
            float k = Lum(src) / Mathf.Max(0.02f, Lum(reference));
            if (k <= 1f)
            {
                // Shadows deepen a little more for light colors, so strands and folds stay readable.
                float lt = Lum(target);
                float kk = Mathf.Pow(k, Mathf.Lerp(1f, contrast, Mathf.Clamp01((lt - 0.35f) / 0.5f)));
                // The darkest shading leans toward a deep version of the color (never flat grey).
                var deep = new Color(target.r * 0.28f, target.g * 0.24f, target.b * 0.3f);
                return Color.Lerp(deep, target, Mathf.Clamp01(kk));
            }
            // Brighter than the reference: brighten a little, then lift toward white (highlights).
            float up = Mathf.Min(k, 1.15f);
            var c = new Color(Mathf.Clamp01(target.r * up), Mathf.Clamp01(target.g * up), Mathf.Clamp01(target.b * up));
            return Color.Lerp(c, Color.white, Mathf.Clamp01((k - 1.15f) * shine));
        }

        /// <summary>
        /// Eyes, anime style: deep under the lashes, a clearer version of the chosen color at the
        /// bottom of the iris (dark colors get a gentle lift so the hue still reads, never a glow), with the painted
        /// detail (pupil, lash shadow) kept as a gentle shading on top. The white highlights are
        /// not part of the mask and stay as drawn.
        /// </summary>
        static Color EyeShade(Color src, Color reference, Color target, float v)
        {
            float lt = Lum(target);
            // a gentle lift so dark colors still read (not a glow), deep under the lashes
            float boost = Mathf.Clamp(0.36f / Mathf.Max(0.05f, lt), 1f, 1.45f);
            var bright = new Color(Mathf.Clamp01(target.r * boost), Mathf.Clamp01(target.g * boost), Mathf.Clamp01(target.b * boost));
            var deep = new Color(target.r * 0.3f, target.g * 0.3f, target.b * 0.33f);
            float t = Mathf.Clamp01((v - 0.2f) / 0.8f);
            var c = Color.Lerp(deep, bright, t * t * (3f - 2f * t) * 0.9f + 0.1f * v);
            float k = Lum(src) / Mathf.Max(0.02f, Lum(reference));
            float m = Mathf.Clamp(0.4f + 0.6f * k, 0.4f, 1.12f);
            return new Color(Mathf.Clamp01(c.r * m), Mathf.Clamp01(c.g * m), Mathf.Clamp01(c.b * m));
        }

        /// <summary>
        /// Skin: like <see cref="Shade"/> for light tones. Deeper tones get warm, reddish shadows
        /// (instead of the cool, purple-grey ones that suit pale skin) and a warm lift where the
        /// painting is lit (cheeks, nose, knuckles), so a dark face keeps its painted form.
        /// </summary>
        static Color SkinShade(Color src, Color reference, Color target)
        {
            float lt = Lum(target);
            float dark = Mathf.Clamp01((0.55f - lt) / 0.3f);   // 0 for light skin, 1 for the deepest tones
            float k = Lum(src) / Mathf.Max(0.02f, Lum(reference));
            if (k <= 1f)
            {
                float kk = Mathf.Pow(k, 1f + 0.15f * (1f - dark));
                var cool = new Color(target.r * 0.28f, target.g * 0.24f, target.b * 0.3f);
                var warm = new Color(target.r * 0.5f, target.g * 0.3f, target.b * 0.22f);
                return Color.Lerp(Color.Lerp(cool, warm, dark), target, kk);
            }
            var c = Shade(src, reference, target, 0.12f, 1.15f);
            if (dark <= 0f) return c;
            var lift = new Color(Mathf.Clamp01(target.r * 1.5f + 0.06f), Mathf.Clamp01(target.g * 1.38f + 0.04f), Mathf.Clamp01(target.b * 1.28f + 0.03f));
            var hi = Color.Lerp(target, lift, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 1f) / 0.45f)));
            return Color.Lerp(c, hi, dark);
        }

        /// <summary>
        /// Hair: like <see cref="Shade"/>, but dark colors (black, dark brown) keep a cool sheen on
        /// the strands' light side, so a dark head of hair still shows its locks instead of a flat blob.
        /// </summary>
        static Color HairShade(Color src, Color reference, Color target)
        {
            var c = Shade(src, reference, target, 0.3f, 1.6f);
            float dark = Mathf.Clamp01((0.32f - Lum(target)) / 0.24f);
            if (dark <= 0f) return c;
            float k = Lum(src) / Mathf.Max(0.02f, Lum(reference));
            float lit = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.8f) / 0.75f));
            var sheen = Color.Lerp(target, new Color(0.58f, 0.6f, 0.7f), 0.55f);
            c = Color.Lerp(c, sheen, lit * dark * 0.75f);
            // Mid-tones lift a touch so the shadow side still separates from the outline.
            return Color.Lerp(c, target * 1.25f, dark * 0.25f * Mathf.Clamp01(k));
        }

        /// <summary>
        /// Clothes: the painted fabric's light and shade carried over to the chosen color (the
        /// painted mid-tone becomes the chosen color; folds darken, lit areas lighten).
        /// </summary>
        static Color ClothShade(Color src, Color reference, Color target)
        {
            float k = Lum(src) / Mathf.Max(0.04f, Lum(reference));
            k = 1f + (k - 1f) * 0.85f;   // a pale hoodie's shading is subtle, a dark one's strong
            if (k <= 1f)
            {
                var deep = new Color(target.r * 0.3f, target.g * 0.28f, target.b * 0.34f);
                return Color.Lerp(deep, target, Mathf.Pow(Mathf.Clamp01(k), 1.15f));
            }
            float up = Mathf.Min(k, 1.12f);
            var c = new Color(Mathf.Clamp01(target.r * up), Mathf.Clamp01(target.g * up), Mathf.Clamp01(target.b * up));
            return Color.Lerp(c, Color.white, Mathf.Clamp01((k - 1.12f) * 0.35f));
        }

        /// <summary>
        /// One sheet pixel in the look's colors: clothing (alpha 0 = keep the outfit as painted) from the
        /// clothes mask (hoodie red, pants green), then hair / skin / eyes from the mask.
        /// </summary>
        static Color32 RecolorPixel(Sheet s, int i, CharacterAppearance a, bool everyday)
        {
            Color32 p = s.Px[i];
            if (p.a == 0) return p;
            bool top = everyday && a.clothesTop.a > 0.5f, bottom = everyday && a.clothesBottom.a > 0.5f;
            if (s.Clothes != null && (top || bottom))
            {
                var cm = s.Clothes[i];
                bool isTop = cm.r > 128;
                if (cm.a != 0 && (isTop ? top : bottom))
                {
                    Color src = p;
                    var outc = ClothShade(src, isTop ? s.RefTop : s.RefBottom, isTop ? a.clothesTop : a.clothesBottom);
                    outc.a = src.a;
                    p = outc;
                }
            }
            if (s.Mask == null) return p;
            var m = s.Mask[i];
            if (m.a == 0) return p;
            Color hair = a.hairColor, skin = a.skinTone, eye = a.eyeColor;
            {
                Color src = p;
                Color outc;
                // Full mask values are hair / skin / eye; partial ones are the outlines and creases
                // next to them, tinted part of the way so no original color shows around them.
                float w;
                if (m.b > 128)
                {
                    if (!everyday) return p;
                    // Blue 129..255 is the pixel's height within its eye (top under the lashes = 129).
                    outc = EyeShade(src, s.RefEye, eye, (m.b - 129) / 126f); w = 1f;
                }
                else if (m.r >= m.g && m.r > 0) { outc = HairShade(src, s.RefHair, hair); w = m.r / 255f; }
                else if (m.g > 0) { outc = SkinShade(src, s.RefSkin, skin); w = m.g / 255f; }
                else return p;
                // Outlines and creases take the color's hue but stay as dark as they were drawn
                // (white or blond hair would otherwise turn its outline into light specks).
                if (w < 0.99f)
                {
                    float cap = Lum(src) * 1.2f + 0.05f, lo = Lum(outc);
                    // Skin lines stay clearly darker than the skin itself (deep tones included).
                    if (m.g > m.r) cap = Mathf.Min(cap, Mathf.Max(Lum(src) * 0.6f, Lum(skin) * 0.55f));
                    // Light hair draws its own lines in a soft mid-tone rather than near-black.
                    else cap = Mathf.Max(cap, Lum(hair) * 0.42f);
                    if (lo > cap) outc = new Color(outc.r * cap / lo, outc.g * cap / lo, outc.b * cap / lo);
                }
                // Soft edge pixels blend toward the original so outlines stay crisp.
                if (src.a < 0.99f) w *= src.a;
                outc = Color.Lerp(src, outc, w);
                outc.a = src.a;
                return outc;
            }
        }

        bool _samurai;
        static readonly Color Lacquer = new(0.78f, 0.13f, 0.09f),
            Gi = new(0.2f, 0.25f, 0.46f), Hakama = new(0.5f, 0.09f, 0.11f);

        /// <summary>
        /// A pixel of the painted outfit in this look: hair and skin recolored; worn as a samurai, the
        /// cloth face mask becomes a glossy red lacquer mask (menpo), the jacket an indigo gi and the
        /// trousers a deep red hakama (the belt, wrist guards and boots stay dark), keeping the painted
        /// folds and shading. The ninja headband comes off (the kabuto goes on instead): its band takes
        /// the hair color under the helmet and its tails are gone. The regions come from
        /// "&lt;Sheet&gt;Samurai.png": R mask, G 255 headband / 128 erased (tails), B 255 gi / 128 hakama.
        /// </summary>
        Color32 OutfitPixel(int i)
        {
            var p = RecolorPixel(_outfit, i, _outfitLook, false);
            if (!_samurai || p.a == 0) return p;
            var r = _outfit.Samurai[i];
            if (r.a == 0) return p;
            if (r.g > 64 && r.g <= 192) return default;
            Color src = _outfit.Px[i];
            var c = r.r > 128 ? Shade(src, _outfit.RefTop, Lacquer, 2.2f)
                : r.g > 192 ? Shade(src, _outfit.RefTop, _outfitLook.hairColor, 0.5f)
                : r.b > 192 ? Shade(src, _outfit.RefTop, Gi, 0.3f)
                : r.b > 64 ? Shade(src, _outfit.RefTop, Hakama, 0.3f)
                : src;
            c.a = src.a;
            return c;
        }

        Texture2D Recolor(Sheet s, CharacterAppearance a, bool everyday, string texName, System.Func<int, Color32> pixel = null)
        {
            var px = new Color32[s.Px.Length];
            for (int i = 0; i < px.Length; i++) px[i] = pixel != null ? pixel(i) : RecolorPixel(s, i, a, everyday);
            var tex = new Texture2D(s.W, s.H, TextureFormat.RGBA32, true)
            {
                // Bilinear with a slight negative mip bias: the full-resolution art is used whenever the
                // character is drawn near its painted size (trilinear blended in the blurrier half-size copy).
                name = texName, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 1,
                mipMapBias = -0.6f,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            _owned.Add(tex);
            return tex;
        }

        // ---------------- frames & animations ----------------

        /// <summary>The top part of a standing frame (head to waist), pivoted at its bottom edge (the seat).</summary>
        Frame MakeUpper(string name, float frac)
        {
            if (!_sheet.Frames.TryGetValue(name, out var f)) return null;
            float h = Mathf.Round(f.Rect.height * frac), cut = f.Rect.height - h;
            var r = new Rect(f.Rect.x, f.Rect.y + cut, f.Rect.width, h);
            var sprite = Sprite.Create(_tex, r, new Vector2(f.Pivot.x / r.width, 0f), f.Ppm, 0, SpriteMeshType.FullRect);
            sprite.name = name + "_upper";
            _owned.Add(sprite);
            var origin = new Vector2(f.Pivot.x, cut);
            return new Frame { Sprite = sprite, Head = (f.Head - origin) / f.Ppm, Hand = (f.Hand - origin) / f.Ppm };
        }

        static Frame Copy(Frame f) => new Frame
        {
            Sprite = f.Sprite, Head = f.Head, Hand = f.Hand, HandAngle = f.HandAngle,
            OwnHeadgear = f.OwnHeadgear, OwnWeapon = f.OwnWeapon, DrawnView = f.DrawnView, NoFace = f.NoFace,
        };

        Frame MakeFrame(string name)
        {
            var tex = _tex;
            if (_outfit != null && _outfit.Frames.TryGetValue(name, out var f)) tex = _outfitTex;
            else if (!_sheet.Frames.TryGetValue(name, out f)) return null;
            var sprite = Sprite.Create(tex, f.Rect, new Vector2(f.Pivot.x / f.Rect.width, f.Pivot.y / f.Rect.height), f.Ppm, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            _owned.Add(sprite);
            bool outfit = tex == _outfitTex;
            return new Frame
            {
                Sprite = sprite, Head = (f.Head - f.Pivot) / f.Ppm, Hand = (f.Hand - f.Pivot) / f.Ppm,
                // the painted costume carries its sword on the back and draws it in its own cuts,
                // so a held blade only shows in the boned moves
                OwnHeadgear = outfit, OwnWeapon = outfit,
            };
        }

        void Build()
        {
            var made = new Dictionary<string, Frame>();
            Frame F(string n) { if (!made.TryGetValue(n, out var fr)) made[n] = fr = MakeFrame(n) ?? MakeFrame("idle"); return fr; }
            Frame[] L(params string[] names) { var r = new Frame[names.Length]; for (int i = 0; i < names.Length; i++) r[i] = F(names[i]); return r; }
            void Set(string anim, Frame[] front, Frame[] back = null) => _anims[anim] = new Anim { FrontFrames = front, BackFrames = back };

            var idle = L("idle");
            var backIdle = L("back_idle");
            Set("idle", idle, backIdle);
            bool Has(string n) => _sheet.Frames.ContainsKey(n) || (_outfit != null && _outfit.Frames.ContainsKey(n));
            Frame[] Or(string n, Frame[] fallback) => Has(n) ? L(n) : fallback;
            // A drawn walk: name1, name2, ... as far as the sheets go (the outfit sheet's own frames
            // first, so a painted walk of 6, 7 or 8 frames is used whole). Every loop is two steps.
            string[] Seq(string prefix)
            {
                var r = new List<string>();
                while (Has(prefix + (r.Count + 1))) r.Add(prefix + (r.Count + 1));
                return r.ToArray();
            }
            var sideWalk = Seq("walk");
            var backWalk = Seq("back_walk");
            var southWalk = Seq("front_walk");
            // Fewer than four: stride, passing, stride, passing.
            Set("walk", sideWalk.Length >= 4 ? L(sideWalk) : L("walk1", "walk2", "walk3", "walk2"),
                // Walking away: one foot lifted, both down, the other foot lifted, both down.
                backWalk.Length >= 4 ? L(backWalk) : L("back_step1", "back_idle", "back_step2", "back_idle"));
            _anims["walk"].FrontSteps = 2;
            _anims["walk"].BackSteps = 2;
            // A walk filmed all the way round (three-quarter toward, profile, away; a three-quarter away
            // one where drawn): every heading gets its own loop, the three-quarter one also for straight
            // at the camera and the away one also for diagonally away where there's no three-quarter one.
            var profileWalk = Seq("profile_walk");
            var awayQWalk = Seq("back_qwalk");
            if (sideWalk.Length >= 8 && profileWalk.Length >= 8 && backWalk.Length >= 8)
            {
                Frame[] Drawn(string[] names, PaperView view, bool noFace)
                {
                    var r = L(names);
                    for (int i = 0; i < r.Length; i++) { r[i] = Copy(r[i]); r[i].DrawnView = view; r[i].NoFace = noFace; }
                    return r;
                }
                var toward = Drawn(sideWalk, PaperView.Side, false);
                var away = Drawn(backWalk, PaperView.Back, true);
                // straight at the camera: its own front-on walk where the sheet has a long one
                var front = southWalk.Length >= 12 ? Drawn(southWalk, PaperView.Front, false) : toward;
                _anims["walk"].Dirs = new[]
                {
                    front, toward,
                    Drawn(profileWalk, PaperView.Side, true),
                    awayQWalk.Length >= 8 ? Drawn(awayQWalk, PaperView.Back, true) : away,
                    away,
                };
            }
            // Facing the camera (walking toward it), where the sheet has those frames.
            if (Has("front_idle"))
            {
                // (a straight front-on standing frame where drawn; "front_idle" stays the boned moves' cut)
                _anims["idle"].SouthFrames = Has("front_stand") ? L("front_stand") : L("front_idle");
                if (southWalk.Length >= 4)
                {
                    _anims["walk"].SouthFrames = L(southWalk);
                    _anims["walk"].SouthSteps = 2;
                }
                else if (Has("front_step1") && Has("front_step2"))
                {
                    _anims["walk"].SouthFrames = L("front_step1", "front_idle", "front_step2", "front_idle");
                    _anims["walk"].SouthSteps = 2;
                }
            }
            Set("sit", L("sit"));
            Set("floorsit", Or("floorsit", L("sit")));
            // Holding the mug most of the time, then lifting it to sip (a held-mug frame where the sheet has one).
            Set("sip", Has("hold") ? L("hold", "sip", "sip") : L("sit", "sip", "sip"));
            // Driving: seen from behind, just the back of the head and the tops of the shoulders
            // over the seat back (the kart hides the rest).
            var driveBack = MakeUpper("back_idle", 0.36f);
            Set("drive", L("sit"), driveBack != null ? new[] { driveBack } : null);
            Set("nap", L("nap"));
            Set("nap2", Or("nap2", L("nap")));
            Set("down", L("down"));
            // Gestures (front frames; walking away they keep the back view).
            Set("wave", Has("wave2") ? L("wave1", "wave2") : Or("wave1", idle), backIdle);
            Set("cheer", Or("cheer", idle), backIdle);
            Set("laugh", Or("laugh", idle), backIdle);
            Set("talk", Or("talk", idle), backIdle);
            Set("blink", Or("blink", idle), backIdle);
            foreach (var n in new[] { "stunned", "carry", "block" }) Set(n, idle, backIdle);
            Set("dance", Has("cheer") ? L("cheer", "laugh", "cheer", "idle") : L("walk1", "idle", "walk3", "idle"), L("back_step1", "back_idle", "back_step2", "back_idle"));
            Set("attack", L("walk2", "walk1", "walk1"), L("back_step1", "back_step2", "back_step2"));
            Set("throw", L("walk2", "walk1"), L("back_step1", "back_step2"));
            // Painted moves from the outfit sheet (the ninja gi): one per sword cut of the three-hit combo,
            // and the shuriken throw. Seen from behind they use the "back_" drawings; the front view
            // has none, so it shows the three-quarter ones.
            bool Painted(string n) => _outfit != null && _outfit.Frames.ContainsKey(n);
            void Move(string anim, params string[] names)
            {
                foreach (var n in names) if (!Painted(n)) return;
                var fr = L(names);
                var back = System.Array.ConvertAll(names, n => "back_" + n);
                _anims[anim] = new Anim { FrontFrames = fr, BackFrames = System.Array.TrueForAll(back, Painted) ? L(back) : fr };
            }
            Move("attack1", "slash1_a", "slash1_b");
            Move("attack2", "slash2_a", "slash2_b");
            Move("attack3", "slash3_a", "slash3_b", "slash3_c");
            Move("throw", "throw_a", "throw_b", "throw_c", "throw_d");

            // Standing height (feet to the top of the hair) as the sheet draws it.
            if (_sheet.Frames.TryGetValue("idle", out var stand))
                Height = (stand.Rect.height - stand.Pivot.y) / stand.Ppm;
            // Seated head height: the sit frame's top above its seat point.
            if (_sheet.Frames.TryGetValue("sit", out var sit))
                HipHeight = Height - (sit.Rect.height - sit.Pivot.y) / sit.Ppm;
        }

        /// <summary>Worn as a samurai (the "Ninja/Samurai" costume): fighters and portraits add the kabuto.</summary>
        public bool Samurai => _samurai;

        /// <summary>The portrait's head point in its own pixels (from its center) and its pixels per meter,
        /// for gear drawn over it.</summary>
        public Vector2 PortraitHead { get; private set; }
        public float PortraitPpm { get; private set; } = 100f;

        Sprite MakePortrait()
        {
            var tex = _tex;
            if (_outfit != null && _outfit.Frames.TryGetValue("idle", out var f)) tex = _outfitTex;
            else if (_tex == null || !_sheet.Frames.TryGetValue("idle", out f)) return null;
            float h = f.Rect.height * 0.45f;
            var r = new Rect(f.Rect.x, f.Rect.yMax - h, f.Rect.width, h);
            var sp = Sprite.Create(tex, r, new Vector2(0.5f, 0.5f), f.Ppm, 0, SpriteMeshType.FullRect);
            sp.name = "portrait";
            _owned.Add(sp);
            PortraitHead = new Vector2(f.Head.x - f.Rect.width * 0.5f, f.Head.y - (f.Rect.height - h) - h * 0.5f);
            PortraitPpm = f.Ppm;
            return sp;
        }

        /// <summary>Without the sheets: a plain capsule figure, so nothing breaks.</summary>
        void BuildPlaceholder()
        {
            var c = new ToonCanvas(-20f, 0f, 20f, 124f, 1f);
            c.Paint(Sd.Capsule(new Vector2(0f, 20f), new Vector2(0f, 90f), 14f), new Tone(new Color(0.6f, 0.6f, 0.65f)));
            c.Paint(Sd.Circle(new Vector2(0f, 104f), 16f), new Tone(new Color(0.95f, 0.75f, 0.6f)));
            var sp = c.ToSprite(Vector2.zero, 100f, "placeholder");
            _owned.Add(sp.texture); _owned.Add(sp);
            var fr = new[] { new Frame { Sprite = sp, Head = new Vector2(0f, 1.04f), Hand = new Vector2(0.15f, 0.6f) } };
            foreach (var n in new[] { "idle", "walk", "sit", "floorsit", "sip", "drive", "nap", "down", "wave", "cheer", "stunned", "carry", "block", "dance", "attack", "throw" })
                _anims[n] = new Anim { FrontFrames = fr };
            _portrait = sp;
        }
    }
}

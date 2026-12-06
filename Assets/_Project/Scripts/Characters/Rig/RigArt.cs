using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>The drawn parts of one rigged look (sprites indexed by <see cref="PaperView"/>).</summary>
    public sealed class RigParts
    {
        public readonly Sprite[] Head = new Sprite[3], Torso = new Sprite[3], Shin = new Sprite[3];
        /// <summary>Headband tails (side, back) and the ponytail (side, back), drawn as their own parts so they swing.</summary>
        public readonly Sprite[] Band = new Sprite[3], Pony = new Sprite[3];
        public Sprite UpperArm, Forearm, Thigh, Weapon;
        /// <summary>Design units per meter (100 units = the standing height).</summary>
        public float UnitsPerMeter;
        /// <summary>Shoulder and hip joints from the middle, facing the camera (design units).</summary>
        public float ShoulderX, HipX;
        /// <summary>Shoulder joints above the hips (design units).</summary>
        public float ShoulderY = RigArt.ShoulderUp;
        /// <summary>Top of the hair above the feet, standing (design units).</summary>
        public float TopY = RigArt.TopY;
        /// <summary>The head is the player's painted one (lobby sheets), which draws its own headband and hair.</summary>
        public bool PaintedHead;
    }

    /// <summary>
    /// Draws a rigged fighter's parts in code (cel-shaded with colored outlines, like <see cref="Gear"/>):
    /// head and hair, torso, upper arm, forearm with fist, thigh, shin with foot, for the side, front
    /// and back views. Each part's pivot is its joint, so <see cref="RigBody"/> just turns joints.
    /// Design units: 100 = standing height; feet at 0, hip joints at 44, shoulders 20 above the hips.
    /// </summary>
    public static class RigArt
    {
        // skeleton (design units)
        public const float HipY = 40f, ThighLen = 18f, ShinLen = 17.5f, ShoulderUp = 20f, NeckUp = 22.5f;
        public const float UpperArmLen = 12f, ForearmLen = 10.5f, HandAt = 12.4f;
        /// <summary>Top of the head (hair) above the feet, for name tags and the crown.</summary>
        public const float TopY = 95f;
        /// <summary>Pixels per meter of the drawn parts (a little crisper than the painted sheets).</summary>
        public const float PxPerMeter = 260f;
        /// <summary>
        /// How far the side view is turned from the front toward the way it faces (degrees). The
        /// painted heads' side frames are three-quarter views at about this angle, so the body under
        /// them is drawn the same way: chest toward the camera, not a flat profile.
        /// </summary>
        public const float SideTurn = 50f;

        static readonly Dictionary<string, RigParts> Cache = new();

        public static RigParts Get(RigLook look)
        {
            if (Cache.TryGetValue(look.Key, out var p) && (p.UpperArm != null || ReferenceEquals(p.UpperArm, null))) return p;
            return Cache[look.Key] = Build(look);
        }

        static Vector2 V(float x, float y) => new(x, y);
        static Sd Arc(Vector2 a, Vector2 apex, Vector2 b, float r0, float r1) => Sd.Curve(a, 2f * apex - (a + b) * 0.5f, b, r0, r1);
        static Sd Above(float y) => Sd.HalfPlane(V(0f, y), V(0f, -1f), new Rect(-200, -200, 400, 400));
        static Sd Below(float y) => Sd.HalfPlane(V(0f, y), V(0f, 1f), new Rect(-200, -200, 400, 400));
        static Sd Right(float x) => Sd.HalfPlane(V(x, 0f), V(-1f, 0f), new Rect(-200, -200, 400, 400));
        static Sd Left(float x) => Sd.HalfPlane(V(x, 0f), V(1f, 0f), new Rect(-200, -200, 400, 400));

        // ---------------- palette ----------------

        sealed class Pal
        {
            public Tone Skin, Hair, Cloth, Cloth2, Wrap, Belt, Band, Plate, Lacquer, Gold, Inner, Tabi, Straw;
            public Color EyeC, HairLine, Blush, Mouth;
        }

        static Pal Palette(RigLook l)
        {
            var p = new Pal
            {
                Skin = new Tone(l.Skin, 0.84f, 0.42f),
                Hair = new Tone(l.Hair, 0.74f, 0.42f),
                EyeC = l.Eye,
                Blush = new Color(0.95f, 0.45f, 0.42f, 0.22f),
                Mouth = new Color(0.55f, 0.24f, 0.24f),
                Plate = new Tone(new Color(0.8f, 0.84f, 0.9f), 0.78f),
                Gold = new Tone(new Color(0.95f, 0.78f, 0.36f), 0.8f),
                Inner = new Tone(new Color(0.94f, 0.92f, 0.86f), 0.84f),
                Tabi = new Tone(new Color(0.95f, 0.95f, 0.93f), 0.84f),
                Straw = new Tone(new Color(0.78f, 0.66f, 0.45f), 0.8f),
            };
            p.HairLine = Color.Lerp(p.Hair.Line, Color.black, 0.35f);
            if (l.Outfit == RigOutfit.Ninja)
            {
                p.Cloth = new Tone(new Color(0.27f, 0.27f, 0.32f), 0.72f, 0.45f);
                p.Cloth2 = new Tone(new Color(0.23f, 0.23f, 0.28f), 0.72f, 0.45f);
                p.Wrap = new Tone(new Color(0.4f, 0.4f, 0.46f), 0.75f, 0.45f);
                p.Belt = new Tone(Color.Lerp(l.Team, new Color(0.2f, 0.2f, 0.26f), 0.5f), 0.75f, 0.45f);
                p.Band = new Tone(new Color(0.13f, 0.13f, 0.17f), 0.72f, 0.5f);
            }
            else
            {
                var lacquer = Color.Lerp(l.Team, new Color(0.5f, 0.06f, 0.06f), 0.42f);
                p.Lacquer = new Tone(lacquer, 0.74f, 0.42f);
                p.Cloth = new Tone(new Color(0.22f, 0.24f, 0.36f), 0.74f, 0.45f);   // kimono, indigo
                p.Cloth2 = new Tone(new Color(0.26f, 0.26f, 0.33f), 0.74f, 0.45f);  // hakama, charcoal
                p.Wrap = p.Cloth;
                p.Belt = new Tone(new Color(0.9f, 0.88f, 0.82f), 0.82f, 0.45f);
                p.Band = new Tone(new Color(0.96f, 0.95f, 0.92f), 0.84f, 0.45f);
            }
            return p;
        }

        // ---------------- build ----------------

        static RigParts Build(RigLook l)
        {
            var pal = Palette(l);
            bool ninja = l.Outfit == RigOutfit.Ninja;
            // The player's own painted head (the costume sheet's for ninjas: headband and mask
            // included), cut from the lobby sheets in the look's colors.
            var look = new CharacterAppearance { gender = l.Female ? "Female" : "Male", skinTone = l.Skin, hairColor = l.Hair, eyeColor = l.Eye };
            var heads = new PeopleArt.HeadCut[3];
            bool painted = true;
            foreach (PaperView v in new[] { PaperView.Front, PaperView.Side, PaperView.Back })
                painted &= (heads[(int)v] = PeopleArt.CutHead(look, ninja ? "Ninja" : null, v)) != null;

            float upm = 100f / l.Height, topY = TopY;
            if (painted)
            {
                // Size the body so the neck sits where the painted characters' does (the head at its painted size).
                var f = heads[(int)PaperView.Front];
                float headM = (f.H - f.Pivot.y) / f.Ppm;
                upm = (HipY + NeckUp) / Mathf.Max(0.8f, f.Height - headM);
                topY = HipY + NeckUp + headM * upm;
            }
            float s = PxPerMeter / upm;   // px per design unit
            _lineWidth = painted ? 0.36f : 0.5f;
            var parts = new RigParts
            {
                UnitsPerMeter = upm,
                ShoulderX = (l.Female ? 8.6f : 9.8f) * (painted ? 0.86f : 1f),
                HipX = (l.Female ? 4.3f : 4.6f) * (painted ? 0.86f : 1f),
                TopY = topY,
                PaintedHead = painted,
                // under a painted head the shoulders sit a little lower, clear of the chin
                ShoulderY = painted ? ShoulderUp - 1.6f : ShoulderUp,
            };
            // every part goes on one texture, so a figure's renderers all batch together
            var atlas = new Atlas("rig_" + (l.Female ? "F" : "M") + l.Outfit);
            foreach (PaperView v in new[] { PaperView.Front, PaperView.Side, PaperView.Back })
            {
                int i = (int)v;
                if (painted)
                {
                    var h = heads[i];
                    atlas.Add(h.Px, h.W, h.H, h.Pivot, h.Ppm / upm, sp => parts.Head[i] = sp);
                }
                else
                {
                    atlas.Add(Canvas(-21f, -7f, 21f, 34f, s, c => Head(c, l, pal, v)), 1f, sp => parts.Head[i] = sp);
                    if (v != PaperView.Front)
                    {
                        atlas.Add(Canvas(-20f, -18f, 8f, 5f, s, c => BandTails(c, pal, v)), 1f, sp => parts.Band[i] = sp);
                        if (l.Female && !ninja) atlas.Add(Canvas(-16f, -32f, 9f, 7f, s, c => Ponytail(c, pal, v)), 1f, sp => parts.Pony[i] = sp);
                    }
                }
                if (v == PaperView.Side && painted)
                {
                    // the front drawing turned three-quarter, to match the painted head
                    var front = Canvas(-17f, -16f, 17f, 28f, s, c => Torso(c, l, pal, PaperView.Front));
                    atlas.Add(Turned(front, SideTurn, 0.62f, _lineWidth * s * 1.6f), front.W, front.H, front.ToPixel(Vector2.zero), s, sp => parts.Torso[i] = sp);
                }
                else atlas.Add(Canvas(-17f, -16f, 17f, 28f, s, c => Torso(c, l, pal, v)), 1f, sp => parts.Torso[i] = sp);
                atlas.Add(Canvas(-9f, -27f, 11f, 14f, s, c => Shin(c, l, pal, v)), 1f, sp => parts.Shin[i] = sp);
            }
            atlas.Add(Canvas(-8f, -17f, 8f, 5f, s, c => UpperArm(c, l, pal)), 1f, sp => parts.UpperArm = sp);
            atlas.Add(Canvas(-6f, -17f, 6f, 3f, s, c => Forearm(c, l, pal)), 1f, sp => parts.Forearm = sp);
            atlas.Add(Canvas(-10f, -24f, 10f, 5f, s, c => Thigh(c, l, pal)), 1f, sp => parts.Thigh = sp);
            // the sword in cm (sized in meters; RigBody scales it into design units)
            atlas.Add(Gear.BladeCanvas(l.Outfit == RigOutfit.Samurai, PxPerMeter / 100f), 100f, sp => parts.Weapon = sp);
            atlas.Bake();
            return parts;
        }

        /// <summary>
        /// A front drawing turned <paramref name="turnDeg"/> degrees toward +x, as if wrapped round an
        /// elliptical body (each row its own width, <paramref name="depth"/> of it deep): what's on the
        /// chest slides toward the way it faces and the far side narrows, and the near side of the body
        /// comes into view (filled from just inside the drawing's edge, its outline kept at the rim).
        /// </summary>
        static Color[] Turned(ToonCanvas c, float turnDeg, float depth, float edgePx)
        {
            int w = c.W, h = c.H;
            var src = c.Pixels;
            var dst = new Color[w * h];
            float cx = c.ToPixel(Vector2.zero).x;
            float cs = Mathf.Cos(turnDeg * Mathf.Deg2Rad), sn = Mathf.Sin(turnDeg * Mathf.Deg2Rad);
            Color At(int row, float x)
            {
                x -= 0.5f;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, w - 1), x1 = Mathf.Min(x0 + 1, w - 1);
                return Color.Lerp(src[row * w + x0], src[row * w + x1], Mathf.Clamp01(x - x0));
            }
            for (int y = 0; y < h; y++)
            {
                int lo = -1, hi = -1;
                for (int x = 0; x < w; x++)
                    if (src[y * w + x].a > 0.5f) { if (lo < 0) lo = x; hi = x; }
                if (lo < 0) continue;
                float a = Mathf.Max(cx - lo, hi + 1 - cx);   // half width of this row
                if (a < 1f) continue;
                float b = a * depth;
                float A = Mathf.Sqrt(a * cs * a * cs + b * sn * b * sn), delta = Mathf.Atan2(b * sn, a * cs);
                float inner = -Mathf.Asin(Mathf.Clamp01(1f - edgePx / a));
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f - cx) / A;
                    if (u <= -1f || u >= 1f) continue;
                    float alpha = Mathf.Asin(u) - delta;
                    float sx;
                    if (alpha >= inner) sx = cx + a * Mathf.Sin(alpha);
                    else if (u < -1f + edgePx / A) sx = cx - a + (u + 1f) * A;   // the rim: the drawing's own outline
                    else sx = cx - a + edgePx;                                   // the side of the body: just inside the edge
                    dst[y * w + x] = At(y, sx);
                }
            }
            return dst;
        }

        // outline width for the parts being drawn (thinner beside the painted heads' fine lines)
        static float _lineWidth = 0.5f;

        static ToonCanvas Canvas(float x0, float y0, float x1, float y1, float s, System.Action<ToonCanvas> draw)
        {
            var c = new ToonCanvas(x0, y0, x1, y1, s) { LineWidth = _lineWidth };
            draw(c);
            return c;
        }

        /// <summary>Packs drawn canvases onto one texture (rows, tallest first) and cuts a sprite for each, pivot at its drawing's origin.</summary>
        sealed class Atlas
        {
            const int Pad = 4, Width = 1024;
            readonly string _name;
            readonly List<(Color[] px, int w, int h, Vector2 pivot, float ppu, System.Action<Sprite> set)> _items = new();
            public Atlas(string name) => _name = name;

            /// <param name="unitsPerUnit">Sprite units per drawing unit (1 = sized in drawing units).</param>
            public void Add(ToonCanvas c, float unitsPerUnit, System.Action<Sprite> set) =>
                _items.Add((ToonCanvas.Bled(c.Pixels, c.W, c.H, 3), c.W, c.H, c.ToPixel(Vector2.zero), c.S * unitsPerUnit, set));

            /// <summary>Ready-made pixels (bottom-up rows), pivot in pixels, <paramref name="ppu"/> pixels per sprite unit.</summary>
            public void Add(Color[] px, int w, int h, Vector2 pivot, float ppu, System.Action<Sprite> set) =>
                _items.Add((ToonCanvas.Bled(px, w, h, 3), w, h, pivot, ppu, set));

            public void Bake()
            {
                var order = new List<int>();
                for (int i = 0; i < _items.Count; i++) order.Add(i);
                order.Sort((a, b) => _items[b].h.CompareTo(_items[a].h));
                var at = new Vector2Int[_items.Count];
                int x = Pad, y = Pad, rowH = 0;
                foreach (int i in order)
                {
                    var it = _items[i];
                    if (x + it.w + Pad > Width) { x = Pad; y += rowH + Pad; rowH = 0; }
                    at[i] = new Vector2Int(x, y);
                    x += it.w + Pad;
                    rowH = Mathf.Max(rowH, it.h);
                }
                int H = y + rowH + Pad;
                var px = new Color[Width * H];
                for (int i = 0; i < _items.Count; i++)
                {
                    var it = _items[i];
                    for (int r = 0; r < it.h; r++) System.Array.Copy(it.px, r * it.w, px, (at[i].y + r) * Width + at[i].x, it.w);
                }
                var tex = new Texture2D(Width, H, TextureFormat.RGBA32, true)
                {
                    name = _name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 1,
                };
                tex.SetPixels(px);
                tex.Apply(true, true);
                for (int i = 0; i < _items.Count; i++)
                {
                    var it = _items[i];
                    var sp = Sprite.Create(tex, new Rect(at[i].x, at[i].y, it.w, it.h), new Vector2(it.pivot.x / it.w, it.pivot.y / it.h), it.ppu, 0, SpriteMeshType.FullRect);
                    sp.name = _name + "_" + i;
                    it.set(sp);
                }
            }
        }

        // ---------------- head ----------------

        static Sd FaceShape(PaperView v) => v == PaperView.Side
            ? Sd.Ellipse(V(0.6f, 12.4f), 10.8f, 11.4f).Blend(Sd.Ellipse(V(5.4f, 5.2f), 5.2f, 4.4f), 2.6f).Blend(Sd.Circle(V(10.9f, 8.6f), 1.0f), 1.0f)
            : Sd.Ellipse(V(0f, 12.6f), 11.2f, 11.6f).Blend(Sd.Ellipse(V(0f, 5.4f), 7.2f, 5.4f), 3f);

        static void Head(ToonCanvas c, RigLook l, Pal p, PaperView v)
        {
            bool ninja = l.Outfit == RigOutfit.Ninja, side = v == PaperView.Side, back = v == PaperView.Back;
            var face = FaceShape(v);
            // ---- behind the face: the bun / long back hair ----
            if (l.Female && ninja)
            {
                var bun = side ? Sd.Circle(V(-6.2f, 23.2f), 5.4f) : Sd.Circle(V(back ? 0f : 1f, 25.4f), 5.3f);
                if (!back) c.Paint(bun, p.Hair, 1.6f, 0.8f);
            }
            if (l.Female && !back)
            {
                var mass = side ? Sd.Ellipse(V(-2.6f, 11f), 12.6f, 13.6f) & Above(1.5f) : Sd.Ellipse(V(0f, 11.5f), 13.8f, 14.2f) & Above(1f);
                c.Paint(mass, p.Hair.Darker(0.86f), 1.4f, 0f);
            }
            if (back) { BackOfHead(c, l, p); return; }

            // ---- ears, face ----
            if (side) c.Paint(Sd.Ellipse(V(-1.2f, 10.4f), 2.1f, 2.9f), p.Skin, 0.8f, 0.4f);
            else foreach (float sx in new[] { -1f, 1f }) c.Paint(Sd.Ellipse(V(sx * 11.3f, 10.3f), 1.8f, 2.6f), p.Skin, 0.8f, 0.4f);
            c.Paint(face, p.Skin, 1.6f, 0.7f);
            c.Soft(side ? Sd.Ellipse(V(6.4f, 6.8f), 2.2f, 1.2f) : Sd.Ellipse(V(-6f, 7f), 2.2f, 1.2f) | Sd.Ellipse(V(6f, 7f), 2.2f, 1.2f), p.Blush, 1.2f);

            // ---- eyes ----
            if (side) Eye(c, l, p, V(7.1f, 9.8f), 1.7f, 3.1f, 1f, true);
            else { Eye(c, l, p, V(-4.6f, 9.8f), 2.7f, 3.3f, -1f, false); Eye(c, l, p, V(4.6f, 9.8f), 2.7f, 3.3f, 1f, false); }
            // brows (mostly under the fringe)
            var browC = p.HairLine;
            if (side) c.Fill(Arc(V(5.6f, 15f), V(7.4f, 15.7f), V(9.2f, 15.1f), 0.4f, 0.3f), browC);
            else foreach (float sx in new[] { -1f, 1f }) c.Fill(Arc(V(sx * 2.4f, 15.2f), V(sx * 4.6f, 15.9f), V(sx * 6.9f, 15.3f), 0.42f, 0.3f), browC);

            if (ninja)
            {
                // the face mask, up to just under the eyes
                var mask = face.Grow(0.5f) & Below(side ? 6.4f : 6.3f);
                if (side) mask &= Right(-2.5f);
                c.Paint(mask, p.Cloth, 1.2f, 0.5f);
                if (!side) c.Over(Arc(V(-3f, 3.2f), V(0f, 4.2f), V(3f, 3.2f), 0.25f, 0.25f) & mask, p.Cloth.Line, 0.6f);
            }
            else
            {
                // nose and mouth
                if (side) c.Fill(Arc(V(8.2f, 4.2f), V(8.9f, 4.0f), V(9.6f, 4.3f), 0.32f, 0.25f), p.Mouth);
                else
                {
                    c.Fill(Sd.Circle(V(0.2f, 7.2f), 0.35f), p.Skin.Line);
                    c.Fill(Arc(V(-1.3f, 4.2f), V(0f, 3.7f), V(1.3f, 4.2f), 0.32f, 0.3f), p.Mouth);
                }
            }

            // ---- hair over the forehead ----
            var hair = HairFront(l, side);
            c.Paint(hair, p.Hair, 1.8f, 0.9f);
            HairShine(c, p, hair, side);
            Headband(c, l, p, side);
        }

        static Sd HairFront(RigLook l, bool side)
        {
            if (side)
            {
                var cap = Sd.Ellipse(V(-0.6f, 14.6f), 12.2f, 11.4f) & Above(13.2f);
                // the back of the hair, rounded off at the nape
                var backH = (l.Female
                    ? Sd.Poly(V(1f, 16f), V(-4f, 22f), V(-10f, 19f), V(-12.4f, 12f), V(-12f, 4.5f), V(-9f, 0.8f), V(-3.5f, 1.4f), V(0.6f, 5.5f))
                    : Sd.Poly(V(1f, 16f), V(-4f, 22f), V(-10f, 19f), V(-12f, 12.5f), V(-11.4f, 7.2f), V(-8.6f, 4f), V(-4f, 4.6f), V(0.4f, 8.6f))).Grow(1.6f);
                var fringe = Sd.Poly(V(2f, 21f), V(9.5f, 18f), V(11.6f, 12.6f), V(8f, 15.4f), V(6.6f, 12.4f), V(4.6f, 15.6f), V(1.5f, 13.8f));
                var sideburn = Sd.Cone(V(0.6f, 15f), V(1.8f, l.Female ? 3f : 7.2f), 2.3f, 0.6f);
                var h = cap | backH | fringe | sideburn;
                if (!l.Female)
                {
                    h |= Sd.Poly(V(-6f, 23f), V(-1f, 25f), V(-11.5f, 28.5f));
                    h |= Sd.Poly(V(-10.5f, 19f), V(-6f, 23.5f), V(-16f, 24f));
                    h |= Sd.Poly(V(-12.2f, 12f), V(-10.6f, 18f), V(-16f, 15f));
                    h |= Sd.Poly(V(-11.6f, 6.5f), V(-11.8f, 12f), V(-15f, 6f));
                    h |= Sd.Poly(V(0f, 25f), V(6f, 23f), V(3f, 29f));
                }
                return h;
            }
            var top = Sd.Ellipse(V(0f, 14.4f), 12.9f, 12f) & Above(13f);
            Sd bangs;
            if (l.Female)
            {
                bangs = Sd.Curve(V(-10.5f, 20f), V(-10.6f, 14.5f), V(-8.2f, 11.4f), 3f, 0.4f)
                      | Sd.Curve(V(-5f, 21f), V(-5.6f, 15.5f), V(-3.2f, 12.2f), 3.2f, 0.4f)
                      | Sd.Curve(V(1f, 21.5f), V(0.2f, 15.5f), V(1.6f, 12f), 3.2f, 0.4f)
                      | Sd.Curve(V(6.4f, 21f), V(5.6f, 15.5f), V(6.8f, 12.6f), 3f, 0.4f)
                      | Sd.Curve(V(10.5f, 20f), V(11.2f, 14.6f), V(9.2f, 11.6f), 2.8f, 0.4f);
                bangs |= Sd.Curve(V(-11.6f, 16f), V(-12.6f, 8f), V(-11.2f, 1.6f), 2.3f, 0.6f) | Sd.Curve(V(11.6f, 16f), V(12.6f, 8f), V(11.2f, 1.6f), 2.3f, 0.6f);
            }
            else
            {
                bangs = Sd.Poly(V(-12f, 19.5f), V(-6f, 19.5f), V(-10f, 12.4f))
                      | Sd.Poly(V(-7.5f, 20f), V(-1.5f, 20f), V(-4.8f, 13.2f))
                      | Sd.Poly(V(-3f, 20.5f), V(3f, 20.5f), V(0.4f, 12.6f))
                      | Sd.Poly(V(1.5f, 20f), V(7.5f, 20f), V(5f, 13.4f))
                      | Sd.Poly(V(6f, 19.5f), V(12f, 19.5f), V(10f, 12.8f));
                bangs |= Sd.Cone(V(-11.6f, 15f), V(-12.2f, 6.6f), 2.2f, 0.6f) | Sd.Cone(V(11.6f, 15f), V(12.2f, 6.6f), 2.2f, 0.6f);
                bangs |= Sd.Poly(V(-9f, 23.5f), V(-3f, 25.5f), V(-10f, 29.5f)) | Sd.Poly(V(-2.5f, 25.5f), V(3.5f, 25.5f), V(0.5f, 30.5f))
                       | Sd.Poly(V(3f, 25f), V(9f, 23f), V(10.5f, 28.5f));
            }
            return top | bangs;
        }

        static void HairShine(ToonCanvas c, Pal p, Sd hair, bool side)
        {
            var shine = side ? Arc(V(-6f, 20.5f), V(0f, 23f), V(5f, 21.5f), 0.7f, 0.5f) : Arc(V(-8f, 21.2f), V(0f, 23.6f), V(8f, 21.2f), 0.7f, 0.5f);
            c.Over(shine & hair, p.Hair.Light, 0.55f);
            var strands = side
                ? Arc(V(-3f, 24f), V(-7f, 18f), V(-9f, 10f), 0.22f, 0.15f) | Arc(V(2f, 23f), V(5f, 18f), V(6f, 14f), 0.22f, 0.15f)
                : Arc(V(-4f, 24f), V(-5.5f, 19f), V(-5f, 14f), 0.22f, 0.15f) | Arc(V(3f, 24f), V(4.5f, 19f), V(4f, 14.5f), 0.22f, 0.15f);
            c.Over(strands & hair, p.Hair.Line, 0.5f);
        }

        static void Headband(ToonCanvas c, RigLook l, Pal p, bool side)
        {
            bool ninja = l.Outfit == RigOutfit.Ninja;
            var band = side ? Arc(V(-12.2f, 16.6f), V(0f, 18.4f), V(10.8f, 16.6f), 1.7f, 1.6f)
                            : Arc(V(-12.9f, 16.4f), V(0f, 18.6f), V(12.9f, 16.4f), 1.75f, 1.75f);
            c.Paint(band, p.Band, 1f, 0.5f);
            if (side) c.Paint(Sd.Ellipse(V(-12.4f, 16.6f), 2.1f, 2f), p.Band, 0.8f, 0.4f);
            if (ninja)
            {
                var plate = side ? Sd.Box(V(8.6f, 17.4f), V(2.4f, 1.8f), 0.6f, -12f) : Sd.Box(V(0f, 18.4f), V(4.2f, 1.9f), 0.7f);
                c.Paint(plate, p.Plate, 0.8f, 0.6f);
                if (!side) { c.Fill(Sd.Circle(V(-3f, 18.4f), 0.4f), p.Plate.Line); c.Fill(Sd.Circle(V(3f, 18.4f), 0.4f), p.Plate.Line); }
            }
            else c.Fill(Sd.Circle(side ? V(8.2f, 17.6f) : V(0f, 18.5f), 1.15f), new Color(0.82f, 0.16f, 0.14f));
        }

        static void BackOfHead(ToonCanvas c, RigLook l, Pal p)
        {
            foreach (float sx in new[] { -1f, 1f }) c.Paint(Sd.Ellipse(V(sx * 11.6f, 10.4f), 1.9f, 2.6f), p.Skin, 0.8f, 0.4f);
            c.Paint(Sd.Capsule(V(0f, 6f), V(0f, 0f), 5f), l.Outfit == RigOutfit.Ninja ? p.Cloth : p.Skin, 1f, 0.4f);   // nape (ninjas: the mask)
            var hair = Sd.Ellipse(V(0f, 13.4f), 12.9f, 12.9f) | (Sd.Box(V(0f, 6f), V(10.6f, 4f), 3f) & Below(9f));
            if (l.Female) hair |= Sd.Box(V(0f, 4f), V(11.4f, 5.5f), 4f);
            else
            {
                hair |= Sd.Poly(V(-9f, 4f), V(-4f, 4f), V(-7f, 0.6f)) | Sd.Poly(V(-3f, 4f), V(3f, 4f), V(0f, 0.2f)) | Sd.Poly(V(4f, 4f), V(9f, 4f), V(7f, 0.6f));
                hair |= Sd.Poly(V(-9f, 23.5f), V(-3f, 25.5f), V(-10f, 29.5f)) | Sd.Poly(V(-2.5f, 25.5f), V(3.5f, 25.5f), V(0.5f, 30.5f)) | Sd.Poly(V(3f, 25f), V(9f, 23f), V(10.5f, 28.5f));
                hair |= Sd.Poly(V(-12f, 17f), V(-12.5f, 9f), V(-15.5f, 12f)) | Sd.Poly(V(12f, 17f), V(12.5f, 9f), V(15.5f, 12f));
            }
            c.Paint(hair, p.Hair, 2f, 0.9f);
            c.Over((Arc(V(-6f, 24f), V(-7.5f, 15f), V(-5f, 6f), 0.22f, 0.15f) | Arc(V(0f, 25.5f), V(0.5f, 16f), V(-0.5f, 5f), 0.22f, 0.15f) | Arc(V(6f, 24f), V(7.5f, 15f), V(5f, 6f), 0.22f, 0.15f)) & hair, p.Hair.Line, 0.5f);
            c.Over(Arc(V(-8f, 21.5f), V(0f, 24f), V(8f, 21.5f), 0.7f, 0.5f) & hair, p.Hair.Light, 0.5f);
            if (l.Female && l.Outfit == RigOutfit.Ninja) { c.Paint(Sd.Circle(V(0f, 24.6f), 5.4f), p.Hair, 1.6f, 0.8f); c.Paint(Sd.Box(V(0f, 20.6f), V(3.2f, 1f), 0.8f), p.Band, 0.6f, 0.3f); }
            // the headband round the back, knotted in the middle (the tails are their own part)
            c.Paint(Arc(V(-12.9f, 16.6f), V(0f, 15.6f), V(12.9f, 16.6f), 1.75f, 1.75f), p.Band, 1f, 0.5f);
            c.Paint(Sd.Ellipse(V(0f, 15.8f), 2.3f, 2.1f), p.Band, 0.8f, 0.4f);
        }

        static void Eye(ToonCanvas c, RigLook l, Pal p, Vector2 at, float rx, float ry, float outward, bool side)
        {
            var white = Sd.Ellipse(at, rx, ry);
            c.Fill(white, new Color(0.99f, 0.98f, 0.97f));
            var ic = at + V(side ? 0.4f : -outward * 0.2f, -0.35f);
            var iris = Sd.Ellipse(ic, rx * (side ? 0.86f : 0.82f), ry * 0.88f) & white;
            Color deep = l.Eye * 0.42f, bright = new Color(Mathf.Min(1f, l.Eye.r * 1.35f + 0.08f), Mathf.Min(1f, l.Eye.g * 1.35f + 0.08f), Mathf.Min(1f, l.Eye.b * 1.35f + 0.08f));
            deep.a = bright.a = 1f;
            float top = at.y + ry, bot = at.y - ry;
            c.Fill(iris, q => Color.Lerp(deep, bright, Mathf.SmoothStep(0f, 1f, (top - q.y) / (top - bot))));
            c.Fill(Sd.Ellipse(ic + V(0f, 0.5f), rx * 0.38f, ry * 0.42f) & white, new Color(l.Eye.r * 0.25f, l.Eye.g * 0.25f, l.Eye.b * 0.25f, 1f));
            c.Fill(Sd.Circle(ic + V(side ? 0.5f : outward * 0.7f, 1.2f), rx * 0.3f), Color.white);
            c.Fill(Sd.Circle(ic + V(side ? -0.4f : -outward * 0.6f, -1.3f), rx * 0.16f), new Color(1f, 1f, 1f, 0.85f));
            // upper lash line (a flick at the outer corner for her)
            var a = at + V(side ? -rx * 1.2f : -outward * rx * 1.05f, ry * 0.85f);
            var b = at + V(side ? rx * 1.15f : outward * rx * 1.05f, ry * 0.75f);
            c.Fill(Arc(a, at + V(0f, ry * 1.18f), b, 0.62f, 0.5f), p.HairLine);
            if (l.Female) c.Fill(Sd.Cone(b, b + V(side ? 1.2f : outward * 1.3f, 0.7f), 0.45f, 0.1f), p.HairLine);
            c.Fill(Arc(at + V(-rx * 0.5f, -ry * 0.92f), at + V(0f, -ry * 1.02f), at + V(rx * 0.5f, -ry * 0.92f), 0.18f, 0.18f), new Color(p.Skin.Line.r, p.Skin.Line.g, p.Skin.Line.b, 0.6f));
        }

        static void BandTails(ToonCanvas c, Pal p, PaperView v)
        {
            Sd t = v == PaperView.Side
                ? Arc(V(0f, 0f), V(-7f, -1f), V(-14f, -5f), 1.4f, 0.7f) | Arc(V(0f, 0f), V(-5f, -6f), V(-10f, -13f), 1.4f, 0.7f)
                : Sd.Stroke(new List<Vector2> { V(-0.6f, 0f), V(-2.4f, -3.4f), V(-2f, -7f), V(-3.2f, -10.4f) }, 1.3f, 0.9f)
                | Sd.Stroke(new List<Vector2> { V(0.6f, 0f), V(2.2f, -3f), V(2.6f, -6.2f), V(3.8f, -9f) }, 1.3f, 0.9f);
            c.Paint(t, p.Band, 1.2f, 0.5f);
        }

        static void Ponytail(ToonCanvas c, Pal p, PaperView v)
        {
            var pts = v == PaperView.Side
                ? new List<Vector2> { V(0f, 0f), V(-4.5f, -2.5f), V(-7.5f, -9f), V(-7f, -17f), V(-4f, -25f) }
                : new List<Vector2> { V(0f, 0f), V(0.6f, -5f), V(0f, -11f), V(-0.8f, -17f), V(0.2f, -22f) };
            var tail = v == PaperView.Side ? Sd.Stroke(pts, 4.4f, 1f) : Sd.Stroke(pts, 5.4f, 1.3f);
            c.Paint(tail, p.Hair, 1.6f, 0.8f);
            c.Over(Sd.Stroke(new List<Vector2> { pts[1], pts[2], pts[3] }, 0.25f, 0.15f) & tail, p.Hair.Line, 0.5f);
            if (v != PaperView.Side)
                foreach (float dx in new[] { -2f, 2f })
                    c.Over(Sd.Stroke(new List<Vector2> { V(dx * 0.6f, -2.5f), V(dx, -9f), V(dx * 0.6f, -16f) }, 0.22f, 0.12f) & tail, p.Hair.Line, 0.4f);
            // the cord tying it
            c.Paint(Sd.Box(V(0f, -1.2f), V(v == PaperView.Side ? 2.2f : 3.4f, 0.9f), 0.6f, v == PaperView.Side ? -30f : 0f), new Tone(new Color(0.82f, 0.16f, 0.14f)), 0.6f, 0.3f);
        }

        // ---------------- torso ----------------

        static Sd TorsoShape(RigLook l, PaperView v)
        {
            if (v == PaperView.Side)
            {
                var t = Sd.Poly(V(-3.8f, 22.2f), V(3f, 22.2f), V(5.6f, 17.4f), V(5.8f, 12f), V(4.8f, 7f), V(5f, 0f), V(4.6f, -4.6f), V(-5.2f, -4.6f), V(-5.8f, 0f), V(-4.6f, 7f), V(-5.4f, 14f), V(-5f, 19f)).Grow(1.5f);
                if (l.Female) t = t.Blend(Sd.Ellipse(V(3.6f, 13.6f), 3f, 2.8f), 1.2f);
                return t;
            }
            float ws = l.Female ? 8.2f : 9.6f, wc = l.Female ? 7.4f : 8.6f, ww = l.Female ? 5.8f : 7f, wh = l.Female ? 7.8f : 7.8f;
            float nw = l.Female ? 3f : 3.4f;   // neck base
            return Sd.Poly(V(-nw, 22.6f), V(nw, 22.6f), V(ws * 0.86f, 20.6f), V(ws, 18.2f), V(wc + 0.3f, 13.5f), V(ww, 6.5f), V(wh, 0f), V(wh, -4.6f),
                           V(-wh, -4.6f), V(-wh, 0f), V(-ww, 6.5f), V(-wc - 0.3f, 13.5f), V(-ws, 18.2f), V(-ws * 0.86f, 20.6f)).Grow(1.5f);
        }

        static void Torso(ToonCanvas c, RigLook l, Pal p, PaperView v)
        {
            bool ninja = l.Outfit == RigOutfit.Ninja, side = v == PaperView.Side, back = v == PaperView.Back;
            var body = TorsoShape(l, v);
            // neck (ninjas: the mask's cloth runs down it)
            var neck = side ? Sd.Capsule(V(0.4f, 19f), V(0.9f, 24.5f), 2.6f) : Sd.Capsule(V(0f, 19f), V(0f, 24.5f), 2.7f);
            c.Paint(neck, ninja ? p.Cloth : p.Skin, 1f, 0.4f);
            if (ninja)
            {
                c.Paint(body, p.Cloth, 2.4f, 0.9f);
                // trousers below the belt
                c.Paint(body & Below(3.6f), p.Cloth2, 1.8f, 0.6f);
                if (!back)
                {
                    // crossed lapels (the left over the right)
                    if (side) c.Over(Arc(V(-1f, 21f), V(3.6f, 16f), V(4.6f, 8f), 0.35f, 0.3f) & body, p.Cloth.Light, 0.7f);
                    else
                    {
                        c.Paint(Arc(V(-3.6f, 23f), V(-0.8f, 15.6f), V(2.8f, 8.4f), 0.75f, 0.45f) & body, p.Wrap, 0.4f, 0.2f, 0.3f);
                        c.Over(Arc(V(3.6f, 23f), V(1f, 16f), V(-0.4f, 12.6f), 0.3f, 0.25f) & body, p.Cloth.Line, 0.8f);
                    }
                }
                else c.Over(Sd.Capsule(V(0f, 20f), V(0f, 5f), 0.3f) & body, p.Cloth.Line, 0.5f);
                var belt = body & Above(3.6f) & Below(7.8f);
                c.Paint(belt, p.Belt, 1f, 0.5f);
                if (!back && !side)
                {
                    c.Paint(Sd.Cone(V(2.4f, 4.6f), V(1.6f, 0.6f), 0.75f, 0.5f), p.Belt, 0.5f, 0.2f, 0.3f);
                    c.Paint(Sd.Cone(V(2.8f, 4.6f), V(4.2f, 1.2f), 0.75f, 0.5f), p.Belt, 0.5f, 0.2f, 0.3f);
                    c.Paint(Sd.Ellipse(V(2.6f, 5.6f), 1.2f, 1f), p.Belt, 0.5f, 0.3f, 0.3f);
                }
                if (back)
                {
                    // the scabbard across the back
                    c.Paint(Sd.Capsule(V(-8.5f, -2f), V(9.5f, 22.5f), 1.5f), new Tone(new Color(0.12f, 0.12f, 0.15f)), 0.8f, 0.4f);
                    c.Paint(Sd.Box(V(7.6f, 20f), V(2.2f, 0.7f), 0.3f, 54f), p.Gold, 0.5f, 0.3f);
                }
                c.Over(Arc(V(-6f, -4.6f), V(0f, -6f), V(6f, -4.6f), 0.3f, 0.3f) & body, p.Cloth2.Line, 0.4f);
            }
            else
            {
                c.Paint(body, p.Cloth, 2.2f, 0.8f);
                if (!back)
                {
                    // white under-collar in a V
                    var collar = side ? Arc(V(-0.6f, 23f), V(2.8f, 19.6f), V(4.6f, 16f), 0.8f, 0.55f)
                                      : Sd.Stroke(new List<Vector2> { V(-3.4f, 23.4f), V(-1.4f, 19.6f), V(0.2f, 16.4f) }, 0.75f, 0.45f)
                                        | Sd.Stroke(new List<Vector2> { V(3.4f, 23.4f), V(1.4f, 19.6f), V(-0.2f, 16.4f) }, 0.75f, 0.45f);
                    c.Paint(collar & body, p.Inner, 0.5f, 0.2f, 0.3f);
                }
                // armored skirt (kusazuri): flared panels hanging from under the chest plate
                float y0 = 4.6f, y1 = -6.2f;
                if (side)
                {
                    var bk = Sd.Poly(V(-6f, y0), V(-0.4f, y0), V(-0.8f, y1), V(-7.4f, y1 + 0.4f)).Grow(0.7f);
                    c.Paint(bk, p.Lacquer.Darker(0.88f), 1.4f, 0.6f);
                    Laced(c, bk, p, -6.2f, -1f, y0, y1, 3, 1);
                    var fr = Sd.Poly(V(0.2f, y0), V(5.6f, y0), V(6.8f, y1 + 0.4f), V(0.4f, y1)).Grow(0.7f);
                    c.Paint(fr, p.Lacquer, 1.4f, 0.6f);
                    Laced(c, fr, p, 0.8f, 6f, y0, y1, 3, 2);
                }
                else
                {
                    float w = l.Female ? 3f : 3.4f;
                    // the outer panels first, leaning out a little; the middle one over them
                    foreach (float x in new[] { -1.8f * w, 1.8f * w, 0f })
                    {
                        float lean = Mathf.Sign(x) * 1f;
                        var pl = Sd.Poly(V(x - w + 0.4f, y0), V(x + w - 0.4f, y0), V(x + w + 0.3f + lean, y1), V(x - w - 0.3f + lean, y1)).Grow(0.7f);
                        c.Paint(pl, x == 0f ? p.Lacquer : p.Lacquer.Darker(0.9f), 1.4f, 0.6f);
                        Laced(c, pl, p, x - w + 0.6f + lean * 0.5f, x + w - 0.6f + lean * 0.5f, y0, y1, 3, 2);
                    }
                }
                // belt (obi), showing between skirt and chest plate
                c.Paint(body & Above(3.2f) & Below(6.6f), p.Belt, 0.8f, 0.4f);
                // the chest plate (do): shaped to the chest, a dark top plate edged in gold, laced lames below
                float pw = l.Female ? 6.2f : 7.2f;
                var plate = (side
                    ? Sd.Poly(V(-4.4f, 19f), V(4.2f, 19f), V(6f, 14.5f), V(5.8f, 9.5f), V(4.8f, 7.2f), V(-5.2f, 7.2f), V(-5.6f, 10.5f), V(-5.2f, 15f))
                    : Sd.Poly(V(-pw, 19.2f), V(pw, 19.2f), V(pw + 0.5f, 13.5f), V(pw - 0.6f, 8.4f), V(pw - 1.2f, 7.2f), V(-pw + 1.2f, 7.2f), V(-pw + 0.6f, 8.4f), V(-pw - 0.5f, 13.5f))
                    ).Grow(1.2f) & body.Grow(0.8f);
                c.Paint(plate, p.Lacquer, 2f, 0.9f);
                c.Paint(plate & Above(16.4f), p.Lacquer.Darker(0.8f), 1f, 0.5f, 0.3f);
                c.Over(Arc(V(-14f, 16.6f), V(0f, 16.2f), V(14f, 16.6f), 0.28f, 0.28f) & plate, p.Gold.Base, 0.9f);
                Laced(c, plate & Below(16.2f), p, side ? -4.4f : -pw + 0.8f, side ? 4.8f : pw - 0.8f, 16.2f, 6f, 3, side ? 2 : 3);
                if (!back && !side) c.Paint(Sd.Circle(V(0f, 17.8f), 0.8f), p.Gold, 0.4f, 0.3f, 0.25f);   // a crest stud
            }
        }

        /// <summary>
        /// Lacquered armor lames: <paramref name="rows"/> bands between <paramref name="yTop"/> and
        /// <paramref name="yBot"/>, each bowed a little and laced with short gold cords in
        /// <paramref name="cols"/> columns.
        /// </summary>
        static void Laced(ToonCanvas c, Sd piece, Pal p, float x0, float x1, float yTop, float yBot, int rows, int cols)
        {
            float h = (yTop - yBot) / rows, mid = (x0 + x1) * 0.5f;
            var cord = Color.Lerp(p.Gold.Base, p.Lacquer.Base, 0.4f);   // muted, so the lacing doesn't turn into a grid
            for (int i = 1; i < rows; i++)
            {
                float y = yTop - i * h;
                c.Over(Arc(V(x0 - 2f, y + 0.35f), V(mid, y - 0.35f), V(x1 + 2f, y + 0.35f), 0.2f, 0.2f) & piece, p.Lacquer.Line, 0.75f);
                // a soft sheen along the top of each lame
                c.Over(Arc(V(x0 - 2f, y - 0.25f), V(mid, y - 0.95f), V(x1 + 2f, y - 0.25f), 0.3f, 0.3f) & piece, p.Lacquer.Light, 0.35f);
            }
            for (int i = 0; i < rows; i++)
            {
                float yc = yTop - (i + 0.5f) * h;
                for (int j = 0; j < cols; j++)
                {
                    float x = Mathf.Lerp(x0, x1, (j + 0.5f) / cols);
                    c.Fill(Sd.Box(V(x, yc), V(0.24f, h * 0.2f), 0.2f) & piece, cord);
                }
            }
        }

        // ---------------- limbs ----------------

        static void UpperArm(ToonCanvas c, RigLook l, Pal p)
        {
            if (l.Outfit == RigOutfit.Ninja)
            {
                c.Paint(Sd.Cone(V(0f, 0f), V(0f, -UpperArmLen), 4.2f, 3.8f), p.Cloth, 1.4f, 0.7f);
                c.Over(Sd.Capsule(V(-1.6f, -2f), V(-1.2f, -10f), 0.22f), p.Cloth.Line, 0.5f);
                return;
            }
            c.Paint(Sd.Cone(V(0f, 0f), V(0f, -UpperArmLen), 4f, 3.6f), p.Cloth, 1.4f, 0.7f);
            // shoulder guard (sode)
            var sode = Sd.Poly(V(-3.2f, 1f), V(3.2f, 1f), V(4.5f, -7.2f), V(-4.5f, -7.2f)).Grow(0.7f);
            c.Paint(sode, p.Lacquer, 1.6f, 0.7f);
            c.Paint(sode & Above(-0.8f), p.Lacquer.Darker(0.8f), 0.6f, 0.3f, 0.3f);
            c.Over(Sd.Box(V(0f, -0.8f), V(6f, 0.2f)) & sode, p.Gold.Base, 0.85f);
            Laced(c, sode & Below(-1f), p, -2.8f, 2.8f, -1f, -7.9f, 3, 2);
        }

        static void Forearm(ToonCanvas c, RigLook l, Pal p)
        {
            bool ninja = l.Outfit == RigOutfit.Ninja;
            var hand = Sd.Ellipse(V(0f, -HandAt), 3f, 3.2f).Blend(Sd.Circle(V(1.4f, -HandAt + 1.4f), 1.4f), 1f);
            c.Paint(hand, p.Skin, 1f, 0.5f);
            c.Over(Arc(V(-1.8f, -HandAt - 0.6f), V(0f, -HandAt - 1.2f), V(1.8f, -HandAt - 0.4f), 0.2f, 0.2f) & hand, p.Skin.Line, 0.7f);
            if (ninja)
            {
                c.Paint(Sd.Cone(V(0f, 0f), V(0f, -6.5f), 3.8f, 3.2f), p.Cloth, 1.2f, 0.6f);
                var guard = Sd.Cone(V(0f, -5.5f), V(0f, -10.2f), 3.1f, 2.8f);
                c.Paint(guard, p.Wrap, 1f, 0.5f);
                for (int i = 0; i < 3; i++) c.Over(Sd.Box(V(0f, -6.6f - i * 1.4f), V(4f, 0.16f), 0f, 18f) & guard, p.Wrap.Line, 0.6f);
                // fingerless glove over the back of the hand
                c.Paint(hand & Above(-HandAt + 0.4f), p.Cloth2, 0.8f, 0.4f);
            }
            else
            {
                c.Paint(Sd.Cone(V(0f, 0f), V(0f, -6f), 3.5f, 3.1f), p.Cloth, 1.2f, 0.6f);
                var kote = Sd.Cone(V(0f, -5f), V(0f, -10.2f), 3.1f, 2.8f);
                c.Paint(kote, p.Lacquer, 1f, 0.5f);
                c.Over(Sd.Box(V(0f, -7.6f), V(4f, 0.18f)) & kote, p.Lacquer.Line, 0.7f);
            }
        }

        static void Thigh(ToonCanvas c, RigLook l, Pal p)
        {
            if (l.Outfit == RigOutfit.Ninja)
            {
                var leg = Sd.Cone(V(0f, 0f), V(0f, -ThighLen), 5.6f, 5.6f);
                c.Paint(leg, p.Cloth2, 1.6f, 0.7f);
                c.Over(Arc(V(-2f, -3f), V(-2.8f, -9f), V(-1.6f, -ThighLen + 2f), 0.2f, 0.2f) & leg, p.Cloth2.Line, 0.5f);
                c.Over(Arc(V(1.6f, -6f), V(2.4f, -10f), V(1.8f, -ThighLen + 1f), 0.18f, 0.18f) & leg, p.Cloth2.Line, 0.45f);
                return;
            }
            var h = Sd.Cone(V(0f, 0f), V(0f, -ThighLen), 6.2f, 6.6f);
            c.Paint(h, p.Cloth2, 1.8f, 0.7f);
            // pleats, fanning out a little toward the hem
            foreach (float x in new[] { -3.6f, -1f, 1.8f, 4f }) c.Over(Sd.Capsule(V(x * 0.9f, -1f), V(x, -ThighLen), 0.2f) & h, p.Cloth2.Line, 0.5f);
        }

        /// <summary>Cloth over the knee joint with no outline, a little narrower than the leg: it hides the
        /// lines where thigh and shin end and leaves the leg's own outline at the sides.</summary>
        static void KneeCover(ToonCanvas c, Sd cover, Tone t)
        {
            c.Paint(cover, t, 0f, 0f, 0f);   // flat: no shadow band or rim to show its edge
        }

        static void Shin(ToonCanvas c, RigLook l, Pal p, PaperView v)
        {
            bool ninja = l.Outfit == RigOutfit.Ninja, side = v == PaperView.Side, back = v == PaperView.Back;
            float footY = -ShinLen - 2.2f;
            // foot first (the leg overlaps its top)
            Sd foot = side ? Sd.Box(V(2.6f, footY), V(5.2f, 2.3f), 2f).Blend(Sd.Circle(V(-1.6f, footY + 0.2f), 2.4f), 1f)
                           : back ? Sd.Ellipse(V(0f, footY + 0.2f), 3.3f, 2.6f) : Sd.Ellipse(V(0f, footY - 0.2f), 3.7f, 2.5f);
            if (ninja)
            {
                c.Paint(foot, p.Cloth2, 1f, 0.5f);
                if (!back) c.Over(side ? Sd.Capsule(V(5.2f, footY + 1.8f), V(5.6f, footY - 1.6f), 0.2f) : Sd.Capsule(V(-0.9f, footY + 1.6f), V(-0.9f, footY - 2.2f), 0.2f), p.Cloth2.Line, 0.7f);
                c.Paint(Sd.Cone(V(0f, 0f), V(0f, -9.5f), 5.6f, 4f).Blend(Sd.Ellipse(V(0f, -7f), 5f, 3.4f), 1.5f), p.Cloth2, 1.4f, 0.6f);
                if (!side) KneeCover(c, Sd.Cone(V(0f, 7.5f), V(0f, -3f), 4.9f, 4.6f), p.Cloth2);
                var wrap = Sd.Cone(V(0f, -8.5f), V(0f, -ShinLen + 0.5f), 3.7f, 3.1f);
                c.Paint(wrap, p.Wrap, 1f, 0.5f);
                for (int i = 0; i < 4; i++) c.Over(Sd.Box(V(0f, -9.8f - i * 1.7f), V(4f, 0.16f), 0f, 22f) & wrap, p.Wrap.Line, 0.6f);
                return;
            }
            // tabi socks (split at the big toe) on straw sandals with a dark thong; the hakama flares to the ankle
            var navy = p.Cloth.Base;
            Sd tabi;
            if (side)
            {
                c.Paint(Sd.Box(V(2.2f, footY - 1.9f), V(5.5f, 0.6f), 0.5f), p.Straw, 0.5f, 0.3f);
                tabi = Sd.Ellipse(V(2.6f, footY - 0.3f), 4.4f, 1.9f).Blend(Sd.Circle(V(-1.6f, footY + 0.2f), 2.2f), 1.2f);
                c.Paint(tabi, p.Tabi, 1f, 0.5f);
                c.Over(Sd.Capsule(V(0.6f, footY + 1.4f), V(5f, footY - 0.6f), 0.3f) & tabi, navy, 0.9f);
            }
            else
            {
                c.Paint(Sd.Box(V(0f, footY - 1.9f), V(3.8f, 0.6f), 0.5f), p.Straw, 0.5f, 0.3f);
                tabi = back ? Sd.Ellipse(V(0f, footY), 3.3f, 2.3f) : Sd.Ellipse(V(0f, footY - 0.2f), 3.7f, 2.3f);
                c.Paint(tabi, p.Tabi, 1f, 0.5f);
                if (!back)
                {
                    c.Over(Sd.Capsule(V(1f, footY - 0.6f), V(1.1f, footY - 2.4f), 0.16f) & tabi, p.Tabi.Line, 0.6f);
                    c.Over(Sd.Stroke(new List<Vector2> { V(-3f, footY + 0.9f), V(1f, footY - 0.7f), V(3.2f, footY + 0.9f) }, 0.32f, 0.32f) & tabi, navy, 0.9f);
                }
            }
            var hakama = Sd.Cone(V(0f, 0f), V(0f, -ShinLen - 2f), 6.6f, 7.8f) & Above(-ShinLen - 0.2f);
            c.Paint(hakama, p.Cloth2, 1.8f, 0.7f);
            foreach (float x in new[] { -3.6f, -1f, 1.8f, 4f }) c.Over(Sd.Capsule(V(x, 0f), V(x * 1.18f, -ShinLen), 0.2f) & hakama, p.Cloth2.Line, 0.5f);
            c.Over(hakama & Below(-ShinLen + 0.8f), p.Cloth2.Line, 0.22f);   // the hem's shadow
            if (!side) KneeCover(c, Sd.Cone(V(0f, 8f), V(0f, -4f), 5.6f, 5.8f), p.Cloth2);
        }
    }
}

using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Characters
{
    public enum CharacterProp { None, Cup }

    /// <summary>
    /// A cozy chibi anime character (about 2.4 heads tall) built from layered cel-shaded sprites
    /// painted by CharacterArt: a big baked head (front / profile / back), messy hair layers in
    /// front of and behind it (or an animal-ear onesie hood), a layered top per view, pants seat,
    /// thigh + shin legs with sneakers, one-piece arms with small hands, and glossy eyes that blink.
    /// ForearmL/R are the hand bones, ShinL/R the knee bones and FootL/R the shoe bones.
    /// PaperBillboard keeps it facing the camera and mirrors it to the walking direction.
    /// ART: swap CharacterArt's painters for hand-drawn sprites with the same frames.
    /// </summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        public Transform Paper { get; private set; }
        public PaperBillboard Billboard { get; private set; }
        public Transform Body { get; private set; }
        public Transform Torso { get; private set; }
        public Transform Head { get; private set; }
        public Transform Face { get; private set; }
        public Transform ArmL { get; private set; }
        public Transform ArmR { get; private set; }
        public Transform ForearmL { get; private set; }
        public Transform ForearmR { get; private set; }
        public Transform LegL { get; private set; }
        public Transform LegR { get; private set; }
        public Transform ShinL { get; private set; }
        public Transform ShinR { get; private set; }
        public Transform HandR { get; private set; }
        /// <summary>Foot bones under the shins (the animator keeps the shoes level).</summary>
        public Transform FootL { get; private set; }
        public Transform FootR { get; private set; }

        /// <summary>Uniform scale of the paper rig (chibi art is drawn small and scaled up to room size).</summary>
        public const float ArtScale = 1.45f;
        public float Scale => ArtScale;
        /// <summary>Hip height above the ground in world meters.</summary>
        public float HipHeight { get; private set; }
        /// <summary>Top of the head in world meters.</summary>
        public float TotalHeight { get; private set; }
        /// <summary>Half the head's width, in meters.</summary>
        public float HeadRadius { get; private set; }
        /// <summary>Center of the head in Head-bone local space (for hats and gear).</summary>
        public Vector2 HeadCenter { get; private set; }
        public CharacterAppearance Appearance { get; private set; }
        public PaperView View => _view;

        sealed class ViewPart
        {
            public Transform T;
            public SpriteRenderer R;
            public Vector3[] Pos;
            public Sprite[] Sprites;
            public bool[] Show;
            public int[] Order;
        }

        readonly List<ViewPart> _parts = new();
        readonly List<(SpriteRenderer r, int order)> _legParts = new();
        bool _legsInFront;
        SortingGroup _group;
        SpriteRenderer _shadow;
        GameObject _cup;
        Transform _eyes;
        Vector3[] _facePos = new Vector3[3];
        PaperView _view = PaperView.Front;
        PaperView _from = PaperView.Front;
        float _blend = 1f;

        public static CharacterVisual Create(Transform parent, CharacterAppearance look, string name = "Visual")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CharacterVisual>();
            v.Apply(look ?? new CharacterAppearance());
            return v;
        }

        public int SortingOrder
        {
            get => _group != null ? _group.sortingOrder : 0;
            set { if (_group != null) _group.sortingOrder = value; }
        }

        public void Apply(CharacterAppearance look)
        {
            Appearance = look.Clone();
            if (Paper != null)
            {
                Paper.SetParent(null);
                Destroy(Paper.gameObject);
            }
            if (_shadow != null) Destroy(_shadow.gameObject);
            _parts.Clear();
            _legParts.Clear();
            _legsInFront = false;
            Build();
        }

        public void SetProp(CharacterProp prop)
        {
            if (_cup != null) _cup.SetActive(prop == CharacterProp.Cup);
        }

        public void SetVisible(bool visible)
        {
            if (Paper != null) Paper.gameObject.SetActive(visible);
            if (_shadow != null) _shadow.enabled = visible;
        }

        public void ShowShadow(bool on)
        {
            if (_shadow != null) _shadow.gameObject.SetActive(on);
        }

        /// <summary>
        /// Sitting facing the camera, the thighs point toward the viewer, so the legs (lap, knees,
        /// dangling shins) must draw in front of the body instead of behind it.
        /// </summary>
        public void SetLegsInFront(bool front)
        {
            if (front == _legsInFront) return;
            _legsInFront = front;
            foreach (var (r, order) in _legParts)
                if (r != null) r.sortingOrder = front ? 51 + order % 10 : order;
        }

        /// <summary>0 = closed (a thin line), 1 = open.</summary>
        public void SetEyesOpen(float open)
        {
            if (_eyes != null) _eyes.localScale = new Vector3(1f, Mathf.Lerp(0.1f, 1f, Mathf.Clamp01(open)), 1f);
        }

        /// <summary>-1..1 shifts the eyes toward where the character is looking.</summary>
        public void SetLook(float shift)
        {
            if (Face == null) return;
            var basePos = Vector3.Lerp(_facePos[(int)_from], _facePos[(int)_view], _blend);
            Face.localPosition = basePos + new Vector3(shift * 0.012f, 0f, 0f);
        }

        /// <summary>
        /// Add a head-frame layer (hat, helmet, headband) painted in CharacterArt's head frame, with
        /// a sprite per view so it lines up exactly with the head from every angle.
        /// </summary>
        public SpriteRenderer AddHeadLayer(Sprite front, Sprite side, Sprite back, int order)
        {
            var sr = Part(Head, front, Vector2.zero, Color.white, order, "HeadGear");
            SpritePart(sr, front, side, back);
            ApplyView(_view, true);
            return sr;
        }

        /// <summary>Attach an extra sprite (gear, weapon, hat) to a bone. Order is within the character.</summary>
        public SpriteRenderer AttachSprite(Transform bone, Sprite sprite, Vector2 localPos, Vector2 size, Color color, int order, float rotZ = 0f)
        {
            var sr = Part(bone, sprite, localPos, color, order, "Attachment");
            var b = sprite.bounds.size;
            sr.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
            sr.transform.localRotation = Quaternion.Euler(0, 0, rotZ);
            return sr;
        }

        void Build()
        {
            var opts = CharacterOptions.Instance;
            var shape = opts.GetBody(Appearance.bodyId);
            var hairKind = opts.GetHair(Appearance.hairId).kind;
            var look = Appearance;
            var eyeStyle = CharacterOptions.Parse(look.eyeStyle, EyeStyle.Round);
            var mouth = CharacterOptions.Parse(look.mouthStyle, MouthStyle.Smile);
            var extra = CharacterOptions.Parse(look.faceExtra, FaceExtra.None);
            var topStyle = CharacterOptions.Parse(look.topStyle, TopStyle.Hoodie);
            var bottomStyle = CharacterOptions.Parse(look.bottomStyle, BottomStyle.Jeans);
            bool onesie = topStyle == TopStyle.Onesie;
            float h = shape.height, w = shape.width, hs = shape.headSize;

            // Proportions (art meters, before ArtScale): ~2.4 heads tall.
            float thigh = 0.13f * h, shin = 0.13f * h, arm = 0.2f * h;
            float hip = thigh + shin - 0.012f + CharacterArt.ShoeDrop;
            float neck = 0.275f * h;
            HipHeight = hip * ArtScale;
            HeadRadius = CharacterArt.HeadRadiusM;
            HeadCenter = CharacterArt.HeadCenterLocal;
            TotalHeight = (hip + neck + CharacterArt.HeadTopLocal * hs) * ArtScale;

            // Ground shadow (flat, outside the billboard).
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(0, 0.01f, 0);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            _shadow = shadowGo.AddComponent<SpriteRenderer>();
            _shadow.sprite = SpriteKit.ShadowBlob;
            _shadow.color = new Color(0.25f, 0.12f, 0.12f, 0.32f);
            _shadow.sortingOrder = -120;
            shadowGo.transform.localScale = new Vector3(0.5f * w, 0.4f * w, 1f) * ArtScale;

            Paper = new GameObject("Paper").transform;
            Paper.SetParent(transform, false);
            _group = Paper.gameObject.AddComponent<SortingGroup>();
            Billboard = Paper.gameObject.AddComponent<PaperBillboard>();
            Billboard.Owner = transform;
            Paper.localScale = Vector3.one * ArtScale;

            Body = Node("Body", Paper, Vector3.zero);
            var hips = Node("Hips", Body, new Vector3(0, hip, 0));

            // ---- Legs: thigh + shin (rounded, overlapping = seamless knee), shoe on a foot bone ----
            var skin = look.skinTone;
            bool pants = onesie || bottomStyle is BottomStyle.Jeans or BottomStyle.Cargo;
            Color pantsColor = onesie ? look.topColor : look.bottomColor;
            Color shoeColor = onesie ? Color.Lerp(look.topColor, Color.white, 0.6f) : look.accentColor;
            LegL = Node("ThighL", hips, Vector3.zero);
            LegR = Node("ThighR", hips, Vector3.zero);
            PosPart(LegL, new Vector3(-0.045f * w, 0, 0), new Vector3(-0.012f, 0, 0), new Vector3(-0.045f * w, 0, 0));
            PosPart(LegR, new Vector3(0.045f * w, 0, 0), new Vector3(0.012f, 0, 0), new Vector3(0.045f * w, 0, 0));
            var legLook = new LegLook
            {
                Pants = pants, PantsColor = pantsColor, Skin = skin, Shoe = shoeColor,
                Bottom = look.bottomColor, Shorts = !onesie && bottomStyle == BottomStyle.Shorts,
                Cargo = !onesie && bottomStyle == BottomStyle.Cargo, Socks = !onesie && bottomStyle == BottomStyle.Skirt,
            };
            ShinL = BuildLeg(LegL, thigh, shin, w, legLook, 0.88f, 20, out var footL);
            ShinR = BuildLeg(LegR, thigh, shin, w, legLook, 1f, 30, out var footR);
            FootL = footL; FootR = footR;

            // Pants seat bridging both thighs, or a skirt.
            if (pants || legLook.Shorts)
            {
                var seat = Part(hips, CharacterArt.Pelvis, Vector2.zero, onesie ? look.topColor : look.bottomColor, 40, "Pelvis");
                seat.transform.localScale = new Vector3(w, 1f, 1f);
                _parts.Add(new ViewPart { T = seat.transform, R = seat, Pos = new[] { Vector3.zero, Vector3.zero, Vector3.zero } });
            }
            else
            {
                var skirt = Part(hips, CharacterArt.Skirt(false), new Vector2(0, 0.02f), look.bottomColor, 42, "Skirt");
                skirt.transform.localScale = new Vector3(w, h, 1f);
                SpritePart(skirt, CharacterArt.Skirt(false), CharacterArt.Skirt(true), CharacterArt.Skirt(false));
            }

            // ---- Torso ----
            Torso = Node("Torso", hips, Vector3.zero);
            var torso = Part(Torso, CharacterArt.Torso(PaperView.Front, topStyle, look.topColor, look.accentColor, w), Vector2.zero, Color.white, 50, "Top");
            torso.transform.localScale = new Vector3(1f, h, 1f);
            SpritePart(torso,
                CharacterArt.Torso(PaperView.Front, topStyle, look.topColor, look.accentColor, w),
                CharacterArt.Torso(PaperView.Side, topStyle, look.topColor, look.accentColor, w),
                CharacterArt.Torso(PaperView.Back, topStyle, look.topColor, look.accentColor, w));

            if (onesie)
            {
                var tail = Part(hips, CharacterArt.Tail(look.topColor), Vector2.zero, Color.white, 5, "Tail");
                tail.transform.localScale = Vector3.one * 0.55f;
                _parts.Add(new ViewPart
                {
                    T = tail.transform, R = tail,
                    Pos = new[] { new Vector3(0.08f, 0.04f, 0), new Vector3(-0.12f, 0.05f, 0), new Vector3(-0.02f, 0.04f, 0) },
                    Order = new[] { 5, 5, 85 },
                });
            }

            // ---- Arms (far arm 10s, near arm 70s; swapped from behind) ----
            float shoulderY = 0.205f * h;
            ArmL = Node("ArmL", Torso, Vector3.zero);
            ArmR = Node("ArmR", Torso, Vector3.zero);
            PosPart(ArmL, new Vector3(-0.142f * w, shoulderY, 0), new Vector3(-0.015f, shoulderY, 0), new Vector3(-0.142f * w, shoulderY, 0));
            PosPart(ArmR, new Vector3(0.142f * w, shoulderY, 0), new Vector3(0.015f, shoulderY, 0), new Vector3(0.142f * w, shoulderY, 0));
            bool tee = topStyle == TopStyle.Tee;
            ForearmL = BuildArm(ArmL, arm, Mul(look.topColor, 0.88f), Mul(skin, 0.94f), tee, 10, 70);
            ForearmR = BuildArm(ArmR, arm, look.topColor, skin, tee, 70, 10);
            HandR = ForearmR;
            _cup = new GameObject("Cup");
            _cup.transform.SetParent(HandR, false);
            _cup.transform.localPosition = new Vector3(0.015f, -0.02f, 0);
            var mug = Part(_cup.transform, SpriteKit.InkBlock, Vector2.zero, new Color(0.97f, 0.9f, 0.82f), 76, "Mug");
            mug.transform.localScale = new Vector3(0.06f / SpriteKit.InkBlock.bounds.size.x, 0.07f / SpriteKit.InkBlock.bounds.size.y, 1f);
            var cocoa = Part(_cup.transform, SpriteKit.InkBlock, new Vector2(0, 0.025f), new Color(0.5f, 0.3f, 0.22f), 77, "Cocoa");
            cocoa.transform.localScale = new Vector3(0.045f / SpriteKit.InkBlock.bounds.size.x, 0.014f / SpriteKit.InkBlock.bounds.size.y, 1f);
            _cup.SetActive(false);

            // ---- Head (bone at the neck; all head sprites share CharacterArt's head frame) ----
            Head = Node("Head", Torso, new Vector3(0, neck, 0));
            Head.localScale = Vector3.one * hs;

            if (!onesie)
            {
                var hairBack = Part(Head, CharacterArt.HairBack(hairKind, PaperView.Front, look.hairColor), Vector2.zero, Color.white, 0, "HairBack");
                SpritePart(hairBack,
                    CharacterArt.HairBack(hairKind, PaperView.Front, look.hairColor),
                    CharacterArt.HairBack(hairKind, PaperView.Side, look.hairColor),
                    null);
            }

            var head = Part(Head, CharacterArt.Head(PaperView.Front, skin, mouth, extra), Vector2.zero, Color.white, 60, "HeadArt");
            SpritePart(head,
                CharacterArt.Head(PaperView.Front, skin, mouth, extra),
                CharacterArt.Head(PaperView.Side, skin, mouth, extra),
                CharacterArt.Head(PaperView.Back, skin, mouth, extra));

            var c = (Vector3)CharacterArt.HeadCenterLocal;
            _facePos = new[] { c, c, c };
            Face = Node("Features", Head, c);
            _eyes = Node("Eyes", Face, (Vector3)(Vector2.up * CharacterArt.EyeFront.y));
            var brow = Mul(look.hairColor, 0.6f);
            var eyeF = CharacterArt.Eye(eyeStyle, false, look.eyeColor);
            var eyeS = CharacterArt.Eye(eyeStyle, true, look.eyeColor);
            float ex = CharacterArt.EyeFront.x, esx = CharacterArt.EyeSide.x;
            Feature(_eyes, eyeF, eyeS, new Vector3(-ex, 0, 0), new Vector3(esx, 0, 0), Color.white, 62, false, mirror: true);
            Feature(_eyes, eyeF, eyeS, new Vector3(ex, 0, 0), new Vector3(esx, 0, 0), Color.white, 62, true);
            var bf = CharacterArt.BrowFront; var bs = CharacterArt.BrowSide;
            Feature(Face, CharacterArt.Brow, CharacterArt.Brow, new Vector3(-bf.x, bf.y, 0), new Vector3(bs.x, bs.y, 0), brow, 63, false);
            Feature(Face, CharacterArt.Brow, CharacterArt.Brow, new Vector3(bf.x, bf.y, 0), new Vector3(bs.x, bs.y, 0), brow, 63, true);
            if (extra == FaceExtra.Glasses)
                Feature(Face, CharacterArt.Glasses(false), CharacterArt.Glasses(true), new Vector3(0f, CharacterArt.EyeFront.y, 0), new Vector3(0f, CharacterArt.EyeSide.y, 0), new Color(0.3f, 0.2f, 0.2f), 64, true);

            var hairFront = Part(Head, CharacterArt.HairFront(hairKind, PaperView.Front, look.hairColor, onesie), Vector2.zero, Color.white, 66, "HairFront");
            SpritePart(hairFront,
                CharacterArt.HairFront(hairKind, PaperView.Front, look.hairColor, onesie),
                CharacterArt.HairFront(hairKind, PaperView.Side, look.hairColor, onesie),
                onesie ? null : CharacterArt.HairFront(hairKind, PaperView.Back, look.hairColor));

            if (onesie)
            {
                var inner = Color.Lerp(look.topColor, Color.white, 0.6f);
                var hood = Part(Head, CharacterArt.Hood(PaperView.Front, look.topColor, inner), Vector2.zero, Color.white, 68, "Hood");
                SpritePart(hood,
                    CharacterArt.Hood(PaperView.Front, look.topColor, inner),
                    CharacterArt.Hood(PaperView.Side, look.topColor, inner),
                    CharacterArt.Hood(PaperView.Back, look.topColor, inner));
            }

            ApplyView(PaperView.Front, true);
            Billboard.Refresh();
        }

        struct LegLook
        {
            public bool Pants, Shorts, Cargo, Socks;
            public Color PantsColor, Skin, Shoe, Bottom;
        }

        /// <summary>Thigh + shin + shoe. Returns the shin (knee) bone; the foot bone comes out separately.</summary>
        Transform BuildLeg(Transform hip, float thigh, float shin, float w, LegLook l, float tone, int order, out Transform foot)
        {
            var legColor = Mul(l.Pants ? l.PantsColor : l.Skin, tone);
            float width = l.Pants ? 0.088f * w : 0.07f * w;
            var top = Limb(hip, l.Pants ? CharacterArt.PantsLeg(l.Cargo ? 2 : 0) : CharacterArt.Limb(false), thigh * 1.08f, width, legColor, order, l.Pants ? CharacterArt.PantsWidth : CharacterArt.LimbWidth);
            if (l.Shorts)
            {
                var cap = Part(hip, CharacterArt.Sleeve, Vector2.zero, Mul(l.Bottom, tone), order + 1, "Shorts");
                cap.transform.localScale = new Vector3(0.095f * w / CharacterArt.PantsWidth, thigh * 1.15f / CharacterArt.LimbLength, 1f);
            }
            var knee = Node("Shin", hip, new Vector3(0, -thigh, 0));
            Limb(knee, l.Pants ? CharacterArt.PantsLeg(1) : CharacterArt.Limb(l.Socks), shin, width * (l.Pants ? 1f : 0.95f), legColor, order + 2, l.Pants ? CharacterArt.PantsWidth : CharacterArt.LimbWidth);
            foot = Node("Foot", knee, new Vector3(0, -shin + 0.012f, 0));
            var upper = Part(foot, CharacterArt.ShoeUpper(false), Vector2.zero, Mul(l.Shoe, Mathf.Lerp(1f, tone, 0.5f)), order + 4, "Shoe");
            var sole = Part(foot, CharacterArt.ShoeSole(false), Vector2.zero, Color.white, order + 5, "Sole");
            SpritePart(upper, CharacterArt.ShoeUpper(false), CharacterArt.ShoeUpper(true), CharacterArt.ShoeUpper(false));
            SpritePart(sole, CharacterArt.ShoeSole(false), CharacterArt.ShoeSole(true), CharacterArt.ShoeSole(false));
            foreach (var r in hip.GetComponentsInChildren<SpriteRenderer>(true)) _legParts.Add((r, r.sortingOrder));
            return knee;
        }

        /// <summary>One arm with a small round hand. Returns the hand bone.</summary>
        Transform BuildArm(Transform shoulder, float arm, Color sleeve, Color skin, bool shortSleeve, int order, int backOrder)
        {
            var u = Limb(shoulder, CharacterArt.Limb(!shortSleeve), arm, shortSleeve ? 0.065f : 0.085f, shortSleeve ? skin : sleeve, order, CharacterArt.LimbWidth);
            OrderPart(u, order, order, backOrder);
            if (shortSleeve)
            {
                var cap = Part(shoulder, CharacterArt.Sleeve, Vector2.zero, sleeve, order + 1, "ShortSleeve");
                cap.transform.localScale = new Vector3(0.085f / CharacterArt.PantsWidth, arm * 0.75f / CharacterArt.LimbLength, 1f);
                OrderPart(cap, order + 1, order + 1, backOrder + 1);
            }
            var hand = Node("Hand", shoulder, new Vector3(0, -arm + 0.008f, 0));
            var hr = Part(hand, CharacterArt.Hand, Vector2.zero, skin, order + 3, "Hand");
            OrderPart(hr, order + 3, order + 3, backOrder + 3);
            return hand;
        }

        SpriteRenderer Limb(Transform bone, Sprite sprite, float length, float width, Color color, int order, float spriteWidth)
        {
            var sr = Part(bone, sprite, Vector2.zero, color, order, "Limb");
            sr.transform.localScale = new Vector3(width / spriteWidth, length / CharacterArt.LimbLength, 1f);
            return sr;
        }

        void LateUpdate()
        {
            if (Billboard == null) return;
            if (Billboard.View != _view) ApplyView(Billboard.View, false);
            if (_blend < 1f)
            {
                _blend = Mathf.Min(1f, _blend + Time.deltaTime * 14f);
                BlendPositions();
            }
        }

        void ApplyView(PaperView view, bool instant)
        {
            _from = instant ? view : _view;
            _view = view;
            _blend = instant ? 1f : 0f;
            int v = (int)view;
            foreach (var p in _parts)
            {
                if (p.R == null) continue;
                if (p.Sprites != null) p.R.sprite = p.Sprites[v];
                bool show = (p.Show == null || p.Show[v]) && p.R.sprite != null;
                p.R.enabled = show;
                if (p.Order != null) p.R.sortingOrder = p.Order[v];
            }
            BlendPositions();
        }

        void BlendPositions()
        {
            int a = (int)_from, b = (int)_view;
            float t = Mathf.SmoothStep(0, 1, _blend);
            foreach (var p in _parts)
                if (p.Pos != null) p.T.localPosition = Vector3.Lerp(p.Pos[a], p.Pos[b], t);
            SetLook(0f);
        }

        void PosPart(Transform t, Vector3 front, Vector3 side, Vector3 back) =>
            _parts.Add(new ViewPart { T = t, Pos = new[] { front, side, back } });

        void SpritePart(SpriteRenderer r, Sprite front, Sprite side, Sprite back) =>
            _parts.Add(new ViewPart { T = r.transform, R = r, Sprites = new[] { front, side, back } });

        void OrderPart(SpriteRenderer r, int front, int side, int back) =>
            _parts.Add(new ViewPart { T = r.transform, R = r, Order = new[] { front, side, back } });

        void Feature(Transform bone, Sprite front, Sprite side, Vector3 frontPos, Vector3 sidePos, Color color, int order, bool visibleInProfile, bool mirror = false)
        {
            var sr = Part(bone, front, frontPos, color, order);
            sr.flipX = mirror;
            _parts.Add(new ViewPart
            {
                T = sr.transform,
                R = sr,
                Pos = new[] { frontPos, sidePos, frontPos },
                Sprites = new[] { front, side, front },
                Show = new[] { true, visibleInProfile, false },
            });
        }

        static Color Mul(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);

        static Transform Node(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static SpriteRenderer Part(Transform bone, Sprite sprite, Vector2 localPos, Color color, int order, string name = null)
        {
            var go = new GameObject(name ?? (sprite != null ? sprite.name : "Part"));
            go.transform.SetParent(bone, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }
    }
}

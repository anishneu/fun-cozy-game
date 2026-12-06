using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Characters
{
    /// <summary>
    /// A pose for a rigged fighter, in degrees, as seen from the side facing right. Arms are
    /// relative to the torso, legs to the hips: 0 hangs straight down, + swings forward (180 = up).
    /// Elbows + bend the forearm forward, knees + bend the shin back. Front and back views show the
    /// same pose foreshortened (see <see cref="RigBody.Apply"/>).
    /// </summary>
    public struct RigPose
    {
        public float Lean, Head;
        public float ShR, ElR, ShL, ElL;
        public float HipR, KnR, HipL, KnL;
        /// <summary>The blade from the fist: 0 points straight ahead of it, + tips it back toward the elbow.</summary>
        public float Weapon;
        /// <summary>Extra height (a jump), design units; and the whole body's turn (90 = lying on the back).</summary>
        public float Lift, Roll;
        /// <summary>Arms out to the sides when seen from the front or back (degrees).</summary>
        public float Spread;
        /// <summary>The blade held across the body (0..1): seen from the front or back it lies sideways in
        /// full instead of pointing at the camera (a guard).</summary>
        public float Across;
        /// <summary>Headband tails and ponytail: + streams them back and up.</summary>
        public float Band, Pony;
        /// <summary>Sway left / right, front and back views (design units).</summary>
        public float Sway;
        /// <summary>Turned around (mid-spin), and the sword put away.</summary>
        public bool Flip, NoWeapon;

        public static RigPose Lerp(in RigPose a, in RigPose b, float t)
        {
            float L(float x, float y) => x + (y - x) * t;
            return new RigPose
            {
                Lean = L(a.Lean, b.Lean), Head = L(a.Head, b.Head),
                ShR = L(a.ShR, b.ShR), ElR = L(a.ElR, b.ElR), ShL = L(a.ShL, b.ShL), ElL = L(a.ElL, b.ElL),
                HipR = L(a.HipR, b.HipR), KnR = L(a.KnR, b.KnR), HipL = L(a.HipL, b.HipL), KnL = L(a.KnL, b.KnL),
                Weapon = L(a.Weapon, b.Weapon), Lift = L(a.Lift, b.Lift), Roll = L(a.Roll, b.Roll), Spread = L(a.Spread, b.Spread), Across = L(a.Across, b.Across),
                Band = L(a.Band, b.Band), Pony = L(a.Pony, b.Pony), Sway = L(a.Sway, b.Sway),
                Flip = t < 0.5f ? a.Flip : b.Flip, NoWeapon = t < 0.5f ? a.NoWeapon : b.NoWeapon,
            };
        }
    }

    /// <summary>
    /// A fighter drawn as a 2D paper doll (parts from <see cref="RigArt"/>), standing in the 3D
    /// world like the painted characters: it faces the camera (<see cref="PaperBillboard"/>),
    /// mirrors to face where it walks, and shows its side, front or back. <see cref="Apply"/> turns
    /// the joints to a <see cref="RigPose"/>.
    /// </summary>
    public sealed class RigBody : MonoBehaviour, IFigure
    {
        public RigLook Look { get; private set; }
        public RigParts Parts { get; private set; }
        public Transform Paper { get; private set; }
        public PaperBillboard Billboard { get; private set; }
        /// <summary>Height to the top of the hair, meters.</summary>
        public float TotalHeight { get; private set; }
        /// <summary>The sword hand (weapon socket).</summary>
        public Transform HandR => _handR;
        /// <summary>Set to show one view regardless of the camera (previews).</summary>
        public PaperView? ForceView;
        public int ForceFacing;

        Transform _body, _pelvis, _torso, _neck, _head, _band, _pony, _shR, _elR, _handR, _shL, _elL, _handL, _hipR, _knR, _hipL, _knL;
        SpriteRenderer _torsoR, _headR, _bandR, _ponyR, _upR, _foreR, _upL, _foreL, _thighR, _shinR, _thighL, _shinL, _weapon;
        readonly List<(SpriteRenderer r, float shade)> _all = new();
        Color _tint = Color.white;
        /// <summary>Limb width (narrower under the painted heads, which are drawn slimmer than the code-drawn ones).</summary>
        float _slim = 1f;
        PaperView _view = PaperView.Side;
        bool _built;

        public PaperView View => ForceView ?? (Billboard != null ? Billboard.View : PaperView.Side);
        public int Facing => ForceFacing != 0 ? ForceFacing : Billboard != null ? Billboard.Facing : 1;

        public static RigBody Create(Transform parent, RigLook look, string name = "Rig")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<RigBody>();
            b.Build(look);
            return b;
        }

        void Build(RigLook look)
        {
            Look = look;
            Parts = RigArt.Get(look);
            TotalHeight = Parts.TopY / Parts.UnitsPerMeter;

            Paper = Node("Paper", transform);
            Paper.gameObject.AddComponent<SortingGroup>();
            Billboard = Paper.gameObject.AddComponent<PaperBillboard>();
            Billboard.Owner = transform;

            _body = Node("Body", Paper);
            _body.localScale = Vector3.one / Parts.UnitsPerMeter;   // children work in design units
            _pelvis = Node("Pelvis", _body);
            _torso = Node("Torso", _pelvis);
            _torsoR = Part(_torso, "TorsoArt");
            _slim = Parts.PaintedHead ? 0.85f : 1f;
            _torsoR.transform.localScale = new Vector3(Parts.PaintedHead ? 0.88f : 1f, 1f, 1f);
            _neck = Node("Neck", _torso);
            _neck.localPosition = new Vector3(0f, RigArt.NeckUp, 0f);
            _head = Node("Head", _neck);
            _headR = Part(_head, "HeadArt");
            _band = Node("Band", _head);
            _bandR = Part(_band, "BandArt");
            _pony = Node("Pony", _head);
            _ponyR = Part(_pony, "PonyArt");

            _shR = Node("ShoulderR", _torso); _upR = Part(_shR, "UpperArmR", Parts.UpperArm);
            _elR = Node("ElbowR", _shR); _foreR = Part(_elR, "ForearmR", Parts.Forearm);
            _handR = Node("HandR", _elR);
            _weapon = Part(_handR, "Weapon", Parts.Weapon);
            _shL = Node("ShoulderL", _torso); _upL = Part(_shL, "UpperArmL", Parts.UpperArm);
            _elL = Node("ElbowL", _shL); _foreL = Part(_elL, "ForearmL", Parts.Forearm);
            _handL = Node("HandL", _elL);

            _hipR = Node("HipR", _pelvis); _thighR = Part(_hipR, "ThighR", Parts.Thigh);
            _knR = Node("KneeR", _hipR); _shinR = Part(_knR, "ShinR");
            _hipL = Node("HipL", _pelvis); _thighL = Part(_hipL, "ThighL", Parts.Thigh);
            _knL = Node("KneeL", _hipL); _shinL = Part(_knL, "ShinL");
            _built = true;
            Apply(default);
        }

        static Transform Node(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        SpriteRenderer Part(Transform joint, string name, Sprite s = null)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(joint, false);
            r.sprite = s;
            _all.Add((r, 1f));
            return r;
        }

        /// <summary>Tint the whole figure (a hit flash, see-through in smoke).</summary>
        public void SetTint(Color c)
        {
            _tint = c;
            RefreshColors();
        }

        void RefreshColors()
        {
            bool side = _view == PaperView.Side;
            foreach (var (r, _) in _all)
            {
                // seen from the side, the far arm and leg sit in the body's shadow
                float k = side && (r == _upL || r == _foreL || r == _thighL || r == _shinL) ? 0.78f : 1f;
                r.color = new Color(_tint.r * k, _tint.g * k, _tint.b * k, _tint.a);
            }
        }

        /// <summary>All the renderers (afterimages copy them).</summary>
        public IEnumerable<SpriteRenderer> Renderers { get { foreach (var (r, _) in _all) if (r.enabled && r.sprite != null) yield return r; } }

        // ---------------- posing ----------------

        static float Rad(float d) => d * Mathf.Deg2Rad;

        /// <summary>
        /// A limb segment swung <paramref name="sagittal"/> degrees forward (0 = straight down) seen
        /// from the front: it shortens as it points at the camera. Returns its screen angle (degrees,
        /// as a rotation of "down") and how much of its length shows.
        /// </summary>
        static (float angle, float k) Project(float sagittal, float drift)
        {
            float vx = Mathf.Sin(Rad(sagittal)) * drift, vy = -Mathf.Cos(Rad(sagittal));
            float len = Mathf.Sqrt(vx * vx + vy * vy);
            return (Mathf.Atan2(vx, -vy) * Mathf.Rad2Deg, Mathf.Max(0.22f, len));
        }

        /// <summary>Seen from the front or back, a raised arm opens out to clear the head.</summary>
        static float RaiseSpread(float sagittal) => Mathf.Clamp01((sagittal - 70f) / 90f) * 28f;

        static float LegReach(float hip, float knee) =>
            RigArt.ThighLen * Mathf.Cos(Rad(hip)) + RigArt.ShinLen * Mathf.Cos(Rad(hip - knee)) + 4.5f;

        public void Apply(in RigPose p)
        {
            if (!_built) return;
            var view = View;
            if (view != _view || _torsoR.sprite == null) SetView(view);
            int vi = (int)view;
            bool side = view == PaperView.Side;
            var P = Parts;

            // the lower foot stands on the ground
            float reach = Mathf.Max(LegReach(p.HipR, p.KnR), LegReach(p.HipL, p.KnL));
            _body.localRotation = Quaternion.Euler(0f, 0f, p.Roll);
            // lying down: turn about the middle of the body and rest the back on the ground
            float roll = Mathf.Sin(Rad(p.Roll));
            _body.localPosition = new Vector3(P.TopY * 0.5f * roll, 17f * Mathf.Abs(roll), 0f) / P.UnitsPerMeter;
            var sc = Vector3.one / P.UnitsPerMeter;
            if (p.Flip) sc.x = -sc.x;
            _body.localScale = sc;
            _pelvis.localPosition = new Vector3(side ? 0f : p.Sway, reach + p.Lift, 0f);

            _headR.sprite = P.Head[vi];
            _torsoR.sprite = P.Torso[vi];
            _shinR.sprite = _shinL.sprite = P.Shin[vi];
            _weapon.enabled = !p.NoWeapon && _weapon.sprite != null;
            _weapon.transform.localScale = Vector3.one * P.UnitsPerMeter;
            _bandR.sprite = P.Band[vi];
            _ponyR.sprite = P.Pony[vi];

            if (side)
            {
                _torso.localRotation = Z(-p.Lean);
                _head.localRotation = Z(-p.Head);
                // turned three-quarter like the painted head (RigArt.SideTurn): the near shoulder and hip
                // sit toward the back, the far ones toward the front (painted heads only; a profile otherwise)
                float turn = P.PaintedHead ? Mathf.Cos(Rad(RigArt.SideTurn)) : 0f;
                Seg(_shR, _upR, _elR, new Vector3(-P.ShoulderX * turn, P.ShoulderY), p.ShR, 1f, RigArt.UpperArmLen);
                Seg(_elR, _foreR, _handR, null, p.ElR, 1f, RigArt.HandAt);
                Seg(_shL, _upL, _elL, new Vector3(P.ShoulderX * turn, P.ShoulderY), p.ShL, 1f, RigArt.UpperArmLen);
                Seg(_elL, _foreL, _handL, null, p.ElL, 1f, RigArt.HandAt);
                Seg(_hipR, _thighR, _knR, new Vector3(-P.HipX * turn, 0f), p.HipR, 1f, RigArt.ThighLen);
                Seg(_hipL, _thighL, _knL, new Vector3(P.HipX * turn, 0f), p.HipL, 1f, RigArt.ThighLen);
                _knR.localRotation = Z(-p.KnR); _shinR.transform.localScale = new Vector3(_slim, 1f, 1f);
                _knL.localRotation = Z(-p.KnL); _shinL.transform.localScale = new Vector3(_slim, 1f, 1f);
                // the near forearm passes in front of the face only with a sword in it (a cut); empty-handed
                // (carrying the crown) it stays behind the head
                Order(_foreR, p.NoWeapon ? 37 : 43);
                _weapon.transform.localRotation = Z(p.Weapon - 90f);
                _weapon.transform.localScale = Vector3.one * P.UnitsPerMeter;
                _band.localPosition = new Vector3(-12.4f, 16.6f);
                _band.localRotation = Z(-p.Band);
                _pony.localPosition = new Vector3(-8.2f, 21.6f);
                _pony.localRotation = Z(-p.Pony);
                return;
            }

            // front / back: the same pose, foreshortened; the right side is on screen-left from the front
            bool back = view == PaperView.Back;
            if (!back)
            {
                // from the front, an arm raised toward the camera comes in front of the face
                // (or a forearm turned up past level: a guard held high)
                bool upR = p.ShR - p.Lean > 85f || p.ShR - p.Lean + p.ElR > 110f, upL = p.ShL - p.Lean > 85f || p.ShL - p.Lean + p.ElL > 110f;
                Order(_upR, upR ? 45 : 30); Order(_weapon, upR ? 46 : 31); Order(_foreR, upR ? 47 : 32);
                Order(_upL, upL ? 45 : 30); Order(_foreL, upL ? 47 : 32);
            }
            float rx = back ? P.ShoulderX : -P.ShoulderX, hx = back ? P.HipX : -P.HipX;
            float inR = rx < 0f ? 1f : -1f;    // toward the middle, for the right arm
            _torso.localRotation = Z(p.Sway * -0.6f);
            _head.localRotation = Z(-p.Head * 0.25f);
            float sprR = Limb(_shR, _upR, _elR, _foreR, _handR, new Vector3(rx, P.ShoulderY), p.ShR - p.Lean, p.ElR, inR, p.Spread + RaiseSpread(p.ShR - p.Lean), RigArt.UpperArmLen);
            Limb(_shL, _upL, _elL, _foreL, _handL, new Vector3(-rx, P.ShoulderY), p.ShL - p.Lean, p.ElL, -inR, p.Spread + RaiseSpread(p.ShL - p.Lean), RigArt.UpperArmLen);
            // the lower foot (as drawn from this side) stands on the ground
            float toward = back ? -1f : 1f;
            _pelvis.localPosition = new Vector3(p.Sway, Mathf.Max(FrontReach(p.HipR, p.KnR, toward), FrontReach(p.HipL, p.KnL, toward)) + p.Lift, 0f);
            LegFront(_hipR, _thighR, _knR, _shinR, new Vector3(hx, 0f), p.HipR, p.KnR, back ? -1f : 1f);
            LegFront(_hipL, _thighL, _knL, _shinL, new Vector3(-hx, 0f), p.HipL, p.KnL, back ? -1f : 1f);
            // the blade, foreshortened the same way (its sprite points up)
            float fore = p.ShR - p.Lean + p.ElR, blade = fore + 90f + p.Weapon;
            var (fa, _) = Project(fore, 0.3f * inR);
            float bx = Mathf.Sin(Rad(blade)) * 0.35f * inR, by = -Mathf.Cos(Rad(blade));
            // held across the body: from the front it lies sideways, toward the other hand, tip a little up
            bx = Mathf.Lerp(bx, inR, p.Across);
            by = Mathf.Lerp(by, 0.12f, p.Across);
            float bAngle = Mathf.Atan2(-bx, by) * Mathf.Rad2Deg, bk = Mathf.Max(0.3f, Mathf.Sqrt(bx * bx + by * by));
            _weapon.transform.localRotation = Z(bAngle - (fa + sprR));   // relative to the forearm's screen angle
            _weapon.transform.localScale = new Vector3(P.UnitsPerMeter, P.UnitsPerMeter * bk, 1f);
            _band.localPosition = new Vector3(0f, 15.8f);
            _band.localRotation = Z(p.Band * 0.3f);
            _pony.localPosition = new Vector3(0f, 22.6f);
            _pony.localRotation = Z(p.Pony * 0.2f);
        }

        static Quaternion Z(float deg) => Quaternion.Euler(0f, 0f, deg);

        /// <summary>Side view: turn a joint and place the next one at the end of its part.</summary>
        void Seg(Transform joint, SpriteRenderer art, Transform next, Vector3? at, float angle, float k, float len)
        {
            if (at.HasValue) joint.localPosition = at.Value;
            joint.localRotation = Z(angle);
            art.transform.localScale = new Vector3(_slim, k, 1f);
            next.localPosition = new Vector3(0f, -len * k, 0f);
        }

        /// <returns>The sideways turn given to the shoulder (degrees).</returns>
        float Limb(Transform sh, SpriteRenderer up, Transform el, SpriteRenderer fore, Transform hand, Vector3 at, float upper, float elbow, float drift, float outward, float len)
        {
            var (ua, uk) = Project(upper, 0.3f * drift);
            var (fa, fk) = Project(upper + elbow, 0.3f * drift);
            // away from the middle (-drift): the turn that opens a hanging arm closes a raised one
            float spread = -Mathf.Sign(drift) * outward * (Mathf.Cos(Rad(ua)) >= 0f ? 1f : -1f);
            sh.localPosition = at;
            sh.localRotation = Z(ua + spread);
            up.transform.localScale = new Vector3(_slim, uk, 1f);
            el.localPosition = new Vector3(0f, -len * uk, 0f);
            el.localRotation = Z(fa - ua);
            fore.transform.localScale = new Vector3(_slim, fk, 1f);
            hand.localPosition = new Vector3(0f, -RigArt.HandAt * fk, 0f);
            return spread;
        }

        /// <summary>How much of a leg segment swung <paramref name="a"/> degrees shows from the front or back.</summary>
        static float FrontLen(float a, float toward) =>
            Mathf.Clamp(Mathf.Cos(Rad(a)) + 0.45f * toward * Mathf.Sin(Rad(a)) * (toward * a > 0f ? 1f : 0.25f), 0.3f, 1f);

        static float FrontReach(float hip, float knee, float toward) =>
            RigArt.ThighLen * FrontLen(hip, toward) + RigArt.ShinLen * FrontLen(hip - knee, toward) + 4.5f;

        /// <summary>
        /// A leg seen from the front (<paramref name="toward"/> 1) or back (-1). The camera looks down a
        /// little, so a leg swung toward it reaches lower on screen and one swung away rises: a step
        /// at the camera stays planted instead of shrinking to a stump.
        /// </summary>
        void LegFront(Transform hip, SpriteRenderer thigh, Transform knee, SpriteRenderer shin, Vector3 at, float h, float k, float toward)
        {
            float tk = FrontLen(h, toward), sk = FrontLen(h - k, toward);
            hip.localPosition = at;
            hip.localRotation = Quaternion.identity;
            thigh.transform.localScale = new Vector3(_slim, tk, 1f);
            knee.localPosition = new Vector3(0f, -RigArt.ThighLen * tk, 0f);
            knee.localRotation = Quaternion.identity;
            shin.transform.localScale = new Vector3(_slim, sk, 1f);
        }

        void SetView(PaperView v)
        {
            _view = v;
            bool side = v == PaperView.Side, back = v == PaperView.Back;
            // drawing order, back to front
            if (side)
            {
                Order(_upL, 4); Order(_foreL, 5); Order(_thighL, 8); Order(_shinL, 7);
                Order(_torsoR, 20); Order(_thighR, 16); Order(_shinR, 15); Order(_ponyR, 22);
                Order(_bandR, 39); Order(_headR, 40);
                // the near forearm and sword are nearer the camera than the head (a raised cut passes in
                // front of it); the upper arm stays under it, so the sleeve never covers the chin
                Order(_upR, 38); Order(_weapon, 42); Order(_foreR, 43);
            }
            else
            {
                Order(_ponyR, back ? 44 : 2); Order(_bandR, back ? 42 : 3);
                Order(_thighR, 9); Order(_shinR, 10); Order(_thighL, 9); Order(_shinL, 10);   // the shin's cloth covers the knee
                // from the back the arms (and the hands out in front) are behind the body
                int arm = back ? 14 : 30;
                Order(_torsoR, 20); Order(_upR, arm); Order(_weapon, arm - 2); Order(_foreR, arm - 1); Order(_upL, arm); Order(_foreL, arm - 1);
                Order(_headR, 40);
            }
            RefreshColors();
        }

        static void Order(SpriteRenderer r, int o) => r.sortingOrder = o;
    }
}

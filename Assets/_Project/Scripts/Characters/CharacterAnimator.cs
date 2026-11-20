using UnityEngine;

namespace CozyGame.Characters
{
    public enum CharacterPose { Idle, Sit, Sleep, Drink, Drive, Wave, Cheer, Dance, Attack, Block, Stunned, Carry, Down, Throw }

    /// <summary>
    /// Procedural animation for the chibi CharacterVisual: a light bouncy walk (thighs swing, the
    /// trailing knee folds, shoes stay level), idle breathing and head sway, blinking, poses and
    /// one-shot gestures.
    /// Arm/leg angles are authored as "lift": positive swings a limb forward in profile and
    /// outward (away from the body) seen from the front or back. Knees are negative-only (they
    /// only fold backward). Every angle is blended as a plain number (never a quaternion short
    /// path) and clamped to a safe range, so limbs can't spin through the body or snap.
    /// </summary>
    public sealed class CharacterAnimator : MonoBehaviour
    {
        public CharacterVisual Visual;
        public CharacterPose Pose = CharacterPose.Idle;

        /// <summary>Planar speed in m/s, set by whoever moves the character.</summary>
        public float Speed;

        /// <summary>Optional world point the character glances toward.</summary>
        public Vector3? LookAt;

        /// <summary>Height of the seat surface for Sit/Drink/Drive (and the bed for Sleep), in the visual's parent space.</summary>
        public float SeatHeight = 0.45f;

        CharacterPose _oneShot;
        float _oneShotUntil, _oneShotLength;
        float _phase, _seed, _nextBlink, _blinkUntil, _walkBlend;
        // Idle fidgets (look around, stretch, scratch head, heel bounce) and the paper "turn" squash.
        int _fidget = -1;
        float _fidgetStart, _fidgetUntil, _nextFidget, _turnUntil;
        PaperView _lastView;
        Rig _cur;
        bool _init;

        void Awake()
        {
            _seed = Random.value * 10f;
            _nextBlink = Time.time + Random.Range(1f, 4f);
            _nextFidget = Time.time + Random.Range(4f, 9f);
        }

        public bool IsPlayingOneShot => Time.time < _oneShotUntil;

        public void PlayOneShot(CharacterPose pose, float seconds)
        {
            _oneShot = pose;
            _oneShotLength = Mathf.Max(0.05f, seconds);
            _oneShotUntil = Time.time + _oneShotLength;
        }

        public void CancelOneShot() => _oneShotUntil = 0f;

        struct Rig
        {
            public Vector2 body;
            public float bodyRot, torso, head, thighL, thighR, kneeL, kneeR, armL, armR;
            public float thighScaleL, thighScaleR, squash, eyes;

            public static Rig Rest => new() { thighScaleL = 1f, thighScaleR = 1f, squash = 1f, eyes = 1f };

            public static Rig Lerp(Rig a, Rig b, float k) => new()
            {
                body = Vector2.Lerp(a.body, b.body, k),
                bodyRot = Mathf.Lerp(a.bodyRot, b.bodyRot, k),
                torso = Mathf.Lerp(a.torso, b.torso, k),
                head = Mathf.Lerp(a.head, b.head, k),
                thighL = Mathf.Lerp(a.thighL, b.thighL, k), thighR = Mathf.Lerp(a.thighR, b.thighR, k),
                kneeL = Mathf.Lerp(a.kneeL, b.kneeL, k), kneeR = Mathf.Lerp(a.kneeR, b.kneeR, k),
                armL = Mathf.Lerp(a.armL, b.armL, k), armR = Mathf.Lerp(a.armR, b.armR, k),
                thighScaleL = Mathf.Lerp(a.thighScaleL, b.thighScaleL, k), thighScaleR = Mathf.Lerp(a.thighScaleR, b.thighScaleR, k),
                squash = Mathf.Lerp(a.squash, b.squash, k),
                eyes = b.eyes,
            };

            public void Clamp()
            {
                bodyRot = Mathf.Clamp(bodyRot, -95f, 95f);
                torso = Mathf.Clamp(torso, -15f, 15f);
                head = Mathf.Clamp(head, -20f, 20f);
                thighL = Mathf.Clamp(thighL, -50f, 100f); thighR = Mathf.Clamp(thighR, -50f, 100f);
                kneeL = Mathf.Clamp(kneeL, -125f, 0f); kneeR = Mathf.Clamp(kneeR, -125f, 0f);
                armL = Mathf.Clamp(armL, -70f, 180f); armR = Mathf.Clamp(armR, -70f, 180f);
                thighScaleL = Mathf.Clamp(thighScaleL, 0.3f, 1.05f); thighScaleR = Mathf.Clamp(thighScaleR, 0.3f, 1.05f);
                squash = Mathf.Clamp(squash, 0.92f, 1.08f);
                body.y = Mathf.Clamp(body.y, -0.5f, 2f);
            }
        }

        void LateUpdate()
        {
            var v = Visual;
            if (v == null || v.Body == null) return;

            float t = Time.time + _seed;
            float dt = Time.deltaTime;
            bool lying = Pose is CharacterPose.Sleep or CharacterPose.Down;
            var pose = IsPlayingOneShot && !lying ? _oneShot : Pose;
            float progress = IsPlayingOneShot ? 1f - (_oneShotUntil - Time.time) / _oneShotLength : 0f;
            bool side = v.View == PaperView.Side;

            var r = Rig.Rest;
            // Idle: breathing, a slow head sway, arms resting a little away from the body.
            r.squash = 1f + Mathf.Sin(t * 2.2f) * 0.01f;
            r.head = Mathf.Sin(t * 0.8f) * 2.5f;
            r.armL = r.armR = side ? 3f : 7f + Mathf.Sin(t * 2.2f) * 1.2f;
            r.kneeL = r.kneeR = -2f;

            bool moving = Speed > 0.15f && !lying && !Seated(pose);
            _walkBlend = Mathf.MoveTowards(_walkBlend, moving ? 1f : 0f, dt * 6f);
            if (_walkBlend > 0f)
            {
                _phase += dt * (6.4f + Speed * 2.2f) * Mathf.Max(0.3f, _walkBlend);
                float s = Mathf.Sin(_phase);
                float wb = _walkBlend;
                float bounce = Mathf.Abs(Mathf.Cos(_phase));
                r.body.y += bounce * 0.022f * wb;
                r.squash = Mathf.Lerp(r.squash, 1f + (bounce - 0.5f) * 0.035f, wb);
                if (side)
                {
                    float amp = Mathf.Lerp(26f, 36f, Mathf.Clamp01(Speed / 5f));
                    r.thighL = s * amp * wb;
                    r.thighR = -s * amp * wb;
                    // The leg swinging forward folds its knee, then straightens to land.
                    r.kneeL = -Mathf.Max(0f, Mathf.Sin(_phase + 0.9f)) * 48f * wb - 2f;
                    r.kneeR = -Mathf.Max(0f, Mathf.Sin(_phase + Mathf.PI + 0.9f)) * 48f * wb - 2f;
                    r.armL = Mathf.Lerp(r.armL, -s * amp * 1.0f, wb);
                    r.armR = Mathf.Lerp(r.armR, s * amp * 1.0f, wb);
                    r.bodyRot = -Mathf.Clamp(2f + Speed * 1.0f, 0f, 6f) * wb;
                    r.head = Mathf.Lerp(r.head, 2f + Mathf.Sin(_phase * 2f) * 1.5f, wb);
                }
                else
                {
                    // Toward / away from the camera: knees lift alternately with a gentle sway.
                    r.thighScaleL = 1f - Mathf.Max(0f, s) * 0.32f * wb;
                    r.thighScaleR = 1f - Mathf.Max(0f, -s) * 0.32f * wb;
                    r.thighL = (1f + Mathf.Max(0f, s) * 4f) * wb;
                    r.thighR = (1f + Mathf.Max(0f, -s) * 4f) * wb;
                    r.armL = Mathf.Lerp(r.armL, 9f + Mathf.Max(0f, -s) * 18f, wb);
                    r.armR = Mathf.Lerp(r.armR, 9f + Mathf.Max(0f, s) * 18f, wb);
                    r.bodyRot = s * 3f * wb;
                    r.head = Mathf.Lerp(r.head, -s * 2.5f, wb);
                }
            }

            // Idle fidgets: only while standing still with nothing else going on.
            bool idle = pose == CharacterPose.Idle && Pose == CharacterPose.Idle && _walkBlend <= 0f && !IsPlayingOneShot;
            if (!idle) { _fidget = -1; _nextFidget = Mathf.Max(_nextFidget, Time.time + 2f); }
            else if (_fidget < 0 && Time.time > _nextFidget)
            {
                _fidget = Random.Range(0, 4);
                _fidgetStart = Time.time;
                _fidgetUntil = Time.time + (_fidget == 3 ? 1.1f : 1.8f);
            }
            if (_fidget >= 0)
            {
                float k = Mathf.Clamp01((Time.time - _fidgetStart) / (_fidgetUntil - _fidgetStart));
                float env = Mathf.Sin(k * Mathf.PI);
                switch (_fidget)
                {
                    case 0: r.head += Mathf.Sin(k * Mathf.PI * 2f) * 10f * env; break;                       // look around
                    case 1: r.armL = r.armR = Mathf.Lerp(r.armL, 165f, env); r.squash += 0.035f * env; r.eyes = env > 0.6f ? 0f : 1f; break; // stretch
                    case 2: r.armR = Mathf.Lerp(r.armR, 160f, env) + Mathf.Sin(t * 16f) * 6f * env; r.head += 5f * env; break; // scratch head
                    case 3: r.body.y += Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 0.025f; r.kneeL = r.kneeR = -Mathf.Abs(Mathf.Sin(k * Mathf.PI * 3f)) * 10f; break; // heel bounce
                }
                if (Time.time >= _fidgetUntil) { _fidget = -1; _nextFidget = Time.time + Random.Range(5f, 11f); }
            }

            if (Seated(Pose) && pose != Pose) Seat(v, side || Pose == CharacterPose.Drive, t, ref r);

            switch (pose)
            {
                case CharacterPose.Sit:
                case CharacterPose.Drink:
                case CharacterPose.Drive:
                    Seat(v, side || pose == CharacterPose.Drive, t, ref r);
                    r.armL = r.armR = side ? 28f : 12f;
                    if (pose == CharacterPose.Drive)
                    {
                        r.armL = r.armR = 70f;
                        r.thighL = r.thighR = 80f;
                        r.kneeL = r.kneeR = -40f;
                        r.body.y += Mathf.Sin(t * 14f) * 0.004f;
                    }
                    if (pose == CharacterPose.Drink)
                    {
                        // Hold the mug in front and lift it to sip every few seconds.
                        float sip = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.PingPong(t * 0.3f, 1.3f) - 0.15f));
                        r.armR = Mathf.Lerp(side ? 50f : 35f, side ? 115f : 125f, sip);
                        r.head = Mathf.Lerp(r.head, side ? 6f : 0f, sip);
                        r.eyes = sip > 0.8f ? 0.1f : 1f;
                    }
                    break;
                case CharacterPose.Sleep:
                    // Curled up on the side, knees tucked, breathing slowly.
                    v.Billboard.ForceFacing = 1;
                    r.body = new Vector2(-0.04f, SeatHeight / v.Scale + 0.16f + Mathf.Sin(t * 1.3f) * 0.004f);
                    r.bodyRot = 90f;
                    r.thighL = 55f; r.thighR = 70f;
                    r.kneeL = -85f; r.kneeR = -95f;
                    r.armL = 60f; r.armR = 100f;
                    r.head = -8f;
                    r.eyes = 0f;
                    r.squash = 1f + Mathf.Sin(t * 1.3f) * 0.015f;
                    r.thighScaleL = r.thighScaleR = 1f;
                    break;
                case CharacterPose.Down:
                    r.body = new Vector2(0f, 0.16f);
                    r.bodyRot = -90f;
                    r.armL = 150f; r.armR = 120f;
                    r.thighL = 10f; r.thighR = -5f;
                    r.kneeL = -30f;
                    r.eyes = 0f;
                    break;
                case CharacterPose.Wave:
                    r.armR = 150f + Mathf.Sin(t * 13f) * 18f;
                    r.head = 6f;
                    r.torso = side ? 0f : -3f;
                    break;
                case CharacterPose.Cheer:
                {
                    float hop = Mathf.Abs(Mathf.Sin(t * 9f));
                    r.armL = r.armR = 150f + Mathf.Sin(t * 18f) * 10f;
                    r.body.y += hop * 0.1f;
                    r.squash = 0.96f + hop * 0.08f;
                    r.kneeL = r.kneeR = -(1f - hop) * 22f;
                    r.thighL = r.thighR = (1f - hop) * 12f;
                    r.eyes = 0.15f;
                    break;
                }
                case CharacterPose.Dance:
                {
                    float d = Mathf.Sin(t * 7f);
                    r.bodyRot = d * 7f;
                    r.torso = -d * 4f;
                    r.body.y += Mathf.Abs(d) * 0.05f;
                    r.armL = 110f + d * 45f;
                    r.armR = 110f - d * 45f;
                    r.thighL = Mathf.Max(0f, d) * 30f;
                    r.thighR = Mathf.Max(0f, -d) * 30f;
                    r.kneeL = -Mathf.Max(0f, d) * 50f;
                    r.kneeR = -Mathf.Max(0f, -d) * 50f;
                    r.head = d * 8f;
                    break;
                }
                case CharacterPose.Attack:
                {
                    float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress * 1.6f));
                    r.armR = Mathf.Lerp(170f, -30f, k);
                    r.bodyRot = Mathf.Lerp(5f, -10f, k);
                    r.body.x = Mathf.Sin(progress * Mathf.PI) * 0.07f;
                    r.thighL = 20f * k; r.kneeL = -20f * k;
                    break;
                }
                case CharacterPose.Throw:
                    r.armR = Mathf.Lerp(165f, 50f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(progress * 2f)));
                    r.bodyRot = -6f;
                    break;
                case CharacterPose.Block:
                    r.armL = r.armR = side ? 85f : 60f;
                    r.bodyRot = 4f;
                    r.kneeL = r.kneeR = -14f; r.thighL = r.thighR = 8f;
                    break;
                case CharacterPose.Stunned:
                    r.bodyRot = Mathf.Sin(t * 9f) * 7f;
                    r.head = Mathf.Sin(t * 13f) * 14f;
                    r.armL = r.armR = 35f;
                    r.eyes = 0.3f;
                    break;
                case CharacterPose.Carry:
                    r.armL = r.armR = 168f;
                    break;
            }

            if (pose != CharacterPose.Sleep && v.Billboard != null) v.Billboard.ForceFacing = 0;

            // Blink.
            if (Time.time > _nextBlink)
            {
                _blinkUntil = Time.time + 0.12f;
                _nextBlink = Time.time + Random.Range(2f, 5.5f);
            }
            if (Time.time < _blinkUntil) r.eyes = 0f;

            float look = 0f;
            if (LookAt.HasValue && !lying && v.Paper != null)
            {
                var local = v.Paper.InverseTransformPoint(LookAt.Value);
                look = Mathf.Clamp(local.x / 1.2f, -1f, 1f);
                r.head += look * 4f;
            }

            bool frontSit = Seated(Pose) && Pose != CharacterPose.Drive && !side && !lying;
            v.SetLegsInFront(frontSit);

            r.Clamp();
            float rate = IsPlayingOneShot ? 26f : 16f;
            if (!_init) { _cur = r; _init = true; }
            _cur = Rig.Lerp(_cur, r, 1f - Mathf.Exp(-rate * dt));
            _cur.Clamp();
            // A quick paper squash whenever the character turns to a new view.
            if (v.View != _lastView) { _lastView = v.View; _turnUntil = Time.time + 0.14f; }
            float pinch = Time.time < _turnUntil ? Mathf.Sin((1f - (_turnUntil - Time.time) / 0.14f) * Mathf.PI) * 0.16f : 0f;
            Apply(v, _cur, side, pinch);
            v.SetEyesOpen(r.eyes);
            v.SetLook(look);
            v.SetProp(pose == CharacterPose.Drink ? CharacterProp.Cup : CharacterProp.None);
        }

        static bool Seated(CharacterPose p) => p is CharacterPose.Sit or CharacterPose.Drink or CharacterPose.Drive;

        void Seat(CharacterVisual v, bool sideOn, float t, ref Rig r)
        {
            r.body = new Vector2(0f, (SeatHeight - v.HipHeight) / v.Scale + 0.01f);
            r.squash = 1f + Mathf.Sin(t * 2.2f) * 0.008f;
            float kick = Mathf.Sin(t * 2.0f);
            if (sideOn)
            {
                // Thighs along the seat, shins hanging down and swinging a little.
                r.thighL = 84f; r.thighR = 88f;
                r.kneeL = -80f + kick * 8f;
                r.kneeR = -84f - kick * 8f;
            }
            else
            {
                // Seen from the front the thighs point at the camera: foreshortened, shins below.
                r.thighScaleL = r.thighScaleR = 0.34f;
                r.thighL = 4f + kick * 3f; r.thighR = 4f - kick * 3f;
                r.kneeL = r.kneeR = 0f;
            }
        }

        static void Apply(CharacterVisual v, Rig r, bool side, float pinch)
        {
            v.Body.localPosition = new Vector3(r.body.x, r.body.y, 0f);
            v.Body.localRotation = Quaternion.Euler(0, 0, r.bodyRot);
            v.Body.localScale = new Vector3((1f - pinch) / Mathf.Sqrt(r.squash), r.squash, 1f);
            if (v.Torso != null) v.Torso.localRotation = Quaternion.Euler(0, 0, r.torso);
            // Lift -> screen rotation: in profile both limbs swing toward +x (the facing side);
            // from the front/back the left limbs mirror so positive is always outward.
            float sL = side ? 1f : -1f;
            float kL = side ? r.kneeL : 0f, kR = side ? r.kneeR : 0f;
            Rot(v.LegL, r.thighL * sL);
            Rot(v.LegR, r.thighR);
            Rot(v.ShinL, kL * sL);
            Rot(v.ShinR, kR);
            // Shoes stay level with the ground.
            Rot(v.FootL, -(r.thighL + kL) * sL);
            Rot(v.FootR, -(r.thighR + kR));
            Rot(v.ArmL, r.armL * sL);
            Rot(v.ArmR, r.armR);
            Rot(v.Head, r.head);

            v.LegL.localScale = new Vector3(1f, r.thighScaleL, 1f);
            v.LegR.localScale = new Vector3(1f, r.thighScaleR, 1f);
            // Keep shins full length under foreshortened thighs.
            if (v.ShinL != null) v.ShinL.localScale = new Vector3(1f, 1f / Mathf.Max(0.1f, r.thighScaleL), 1f);
            if (v.ShinR != null) v.ShinR.localScale = new Vector3(1f, 1f / Mathf.Max(0.1f, r.thighScaleR), 1f);
        }

        static void Rot(Transform t, float z)
        {
            if (t != null) t.localRotation = Quaternion.Euler(0, 0, z);
        }
    }
}

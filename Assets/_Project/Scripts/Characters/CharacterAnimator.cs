using UnityEngine;

namespace CozyGame.Characters
{
    public enum CharacterPose { Idle, Sit, Sleep, Drink, Drive, Wave, Cheer, Dance, Attack, Block, Stunned, Carry, Down, Throw, FloorSit }

    /// <summary>
    /// Frame-by-frame animation for the sprite-sheet people: picks the animation for the current pose
    /// (idle, walk, sit, sip, nap, drive, gestures and mini-game moves), steps its frames at a
    /// pace that suits it (walking follows the movement speed, sipping holds the mug most of the
    /// time and lifts it now and then), blinks, moves the mouth while talking, and rests seated or
    /// napping characters on their seat.
    /// </summary>
    [DefaultExecutionOrder(400)]
    public sealed class CharacterAnimator : MonoBehaviour, IFigureAnimator
    {
        CharacterPose IFigureAnimator.Pose { get => Pose; set => Pose = value; }
        float IFigureAnimator.Speed { get => Speed; set => Speed = value; }
        float IFigureAnimator.StrideScale { get => StrideScale; set => StrideScale = value; }
        int IFigureAnimator.AttackStep { get => AttackStep; set => AttackStep = value; }

        public CharacterVisual Visual;
        public CharacterPose Pose = CharacterPose.Idle;

        /// <summary>Planar speed in m/s, set by whoever moves the character.</summary>
        public float Speed;

        /// <summary>Optional world point the character glances toward.</summary>
        public Vector3? LookAt;

        /// <summary>Which cut of a sword combo the next Attack shows (0, 1, 2), where the look has painted
        /// cuts; 3 is the charge (boned where the look has bones, else the third cut).</summary>
        public int AttackStep;

        /// <summary>Longer strides (fewer steps per meter) for characters that cover ground fast (the dojo fighters).</summary>
        public float StrideScale = 1f;

        /// <summary>Height of the seat surface for Sit/Drink/Drive (and the bed for Sleep), in the visual's parent space.</summary>
        public float SeatHeight = 0.45f;

        /// <summary>Ground covered by one step of the walk frames, in meters (at the standard height).</summary>
        const float StepLength = 0.55f;

        CharacterPose _oneShot;
        float _oneShotUntil, _oneShotLength, _talkUntil;
        float _clock, _walkPhase, _seed, _nextBlink, _blinkUntil;
        string _anim;

        void Awake()
        {
            _seed = Random.value * 10f;
            _nextBlink = Time.time + Random.Range(1f, 4f);
        }

        public bool IsPlayingOneShot => Time.time < _oneShotUntil;
        public bool IsTalking => Time.time < _talkUntil;

        public void PlayOneShot(CharacterPose pose, float seconds)
        {
            _oneShot = pose;
            _oneShotLength = Mathf.Max(0.05f, seconds);
            _oneShotUntil = Time.time + _oneShotLength;
        }

        public void CancelOneShot() => _oneShotUntil = 0f;

        /// <summary>Move the mouth for a while, as if saying a line.</summary>
        public void Talk(float seconds) => _talkUntil = Mathf.Max(_talkUntil, Time.time + seconds);

        /// <summary>Kept for tools: idle variations are part of the frames now.</summary>
        public void PlayFidget(int id) { }

        void LateUpdate()
        {
            var v = Visual;
            if (v == null || v.People == null) return;
            float dt = Time.deltaTime;
            _clock += dt;
            bool lying = Pose is CharacterPose.Sleep or CharacterPose.Down;
            var pose = IsPlayingOneShot && !lying ? _oneShot : Pose;
            // Looks without a folded-legs pose stand by the floor cushion instead.
            if (pose == CharacterPose.FloorSit && !v.People.CanFloorSit) pose = CharacterPose.Idle;
            float progress = IsPlayingOneShot ? 1f - (_oneShotUntil - Time.time) / _oneShotLength : 0f;
            bool moving = Speed > 0.15f && !lying && !Seated(pose);

            string anim;
            int frame = 0;
            float swing = 0f;
            switch (pose)
            {
                // Napping on the sofa: lying flat on the back along the seat.
                case CharacterPose.Sleep: anim = "nap"; break;
                case CharacterPose.Down: anim = "down"; break;
                case CharacterPose.Sit: anim = "sit"; frame = (int)(_clock * 0.8f + _seed) % 2; break;
                case CharacterPose.FloorSit: anim = "floorsit"; frame = (int)(_clock * 0.8f + _seed) % 2; break;
                case CharacterPose.Drink: anim = "sip"; frame = SipFrame(); break;
                case CharacterPose.Drive: anim = "drive"; frame = (int)(_clock * 5f) % 2; break;
                case CharacterPose.Wave: anim = "wave"; frame = (int)(_clock * 3.5f) % 2; break;
                // Arms up, then a laugh with the arms down.
                case CharacterPose.Cheer: anim = progress < 0.65f || !IsPlayingOneShot ? "cheer" : "laugh"; break;
                case CharacterPose.Dance: anim = "dance"; frame = (int)(_clock * 4f) % 4; break;
                case CharacterPose.Attack:
                    int step = Mathf.Min(AttackStep, 2);
                    anim = v.People.HasAnim("attack" + (step + 1)) ? "attack" + (step + 1) : "attack";
                    frame = Paced(v, anim, progress);
                    swing = SwingAngle(step, progress);
                    break;
                case CharacterPose.Throw: anim = "throw"; frame = Paced(v, anim, progress); break;
                case CharacterPose.Block: anim = "block"; break;
                case CharacterPose.Stunned: anim = "stunned"; frame = (int)(_clock * 7f) % 2; break;
                // (walking with it uses the walk below)
                case CharacterPose.Carry when !moving || !v.People.HasPuppet: anim = "carry"; frame = (int)(_clock * (moving ? 6f : 2f)) % 2; break;
                default:
                    if (moving)
                    {
                        anim = "walk";
                        // Counted in steps, so the feet keep pace with the ground at any speed. A filmed
                        // walk steps exactly its own stride (the planted foot stays put, even slowing down);
                        // drawn ones use the standard step, with a floor so a slow drift still walks.
                        float stride = v.People.Stride;
                        float scale = Mathf.Max(0.3f, v.Scale);
                        _walkPhase += dt * (stride > 0f
                            ? Speed / (stride * scale)
                            : Mathf.Max(1.6f, Speed / (StepLength * StrideScale * scale)));
                    }
                    else { anim = "idle"; frame = (int)(_clock * 1.2f + _seed) % 2; }
                    break;
            }
            if (!moving && anim != "walk") _walkPhase = 0f;

            if (v.Billboard != null)
            {
                // Napping keeps its drawn direction; a kart driver is always seen from behind, unflipped.
                bool driving = pose == CharacterPose.Drive;
                v.Billboard.ForceFacing = pose == CharacterPose.Sleep || driving ? 1 : 0;
                v.Billboard.ForceView = driving ? PaperView.Back : null;
            }

            // Moves the sheets have no drawing for: the painted figure with bones.
            if (Boned(v, pose, moving, progress, out var puppet, out var pp))
            {
                _anim = "puppet";
                v.SetBreath(0f);
                v.HandSwing = 0f;
                v.ShowPuppet(puppet, pp);
                v.SetOffset(0f);
                return;
            }

            // Blink every few seconds (frames that already show closed / happy eyes don't need it).
            if (Time.time > _nextBlink)
            {
                _blinkUntil = Time.time + 0.13f;
                _nextBlink = Time.time + Random.Range(2.2f, 5.5f);
            }
            bool canBlink = anim is "idle" or "walk" or "sit" or "floorsit" or "wave" or "drive" or "block" or "carry" or "attack" or "throw" || (anim == "sip" && frame < 2);
            bool blink = canBlink && Time.time < _blinkUntil;
            bool talking = IsTalking && !lying && Mathf.PerlinNoise(Time.time * 7f, _seed) > 0.45f;
            // Standing still: the talking pose while saying a line. (No blink frame swap: the blink
            // frames are separate drawings, so swapping them in for a moment makes the hair jump.)
            if (anim == "idle" && IsTalking && !lying) anim = "talk";
            _anim = anim;
            // Breathing while resting; still while walking or gesturing.
            // (No breathing stretch: scaling the sprite by fractions of a pixel softens the painted art.)
            v.SetBreath(0f);

            var set = v.People.Get(anim);
            var heading = v.Billboard != null ? v.Billboard.Walk : WalkDir.Toward;
            var frames = anim == "walk" ? set.For(v.View, heading) : set.For(v.View);
            if (anim == "walk") frame = (int)(_walkPhase / set.StepsFor(v.View, heading) * frames.Length) % frames.Length;
            v.HandSwing = swing;   // (painted moves hide the held blade, so it only shows on drawn frames)
            v.Show(frames[Mathf.Clamp(frame, 0, frames.Length - 1)], blink, talking);
            // Walking: a small rise and fall with every step (highest while passing, lowest as the
            // foot lands), so the body moves smoothly between the drawn frames.
            // (A walk filmed all the way round already rises and falls in its frames.)
            float bob = 0f;
            if (anim == "walk" && set.Dirs == null)
            {
                float step = Mathf.Repeat(_walkPhase, 1f);
                bob = Mathf.Sin(step * Mathf.PI) * 0.022f * Mathf.Clamp01(Speed / 1.2f);
            }
            // knocked out lies on the ground; napping rests on its bed / sofa
            v.SetOffset(pose == CharacterPose.Down ? 0.02f : Seated(pose) || lying ? SeatHeight / v.Scale : bob);
        }

        /// <summary>The boned pose for this moment, where the look has bones for the view.</summary>
        bool Boned(CharacterVisual v, CharacterPose pose, bool moving, float progress, out PeopleArt.Puppet puppet, out PuppetPose pp)
        {
            pp = default;
            puppet = null;
            if (!v.People.HasPuppet) return false;
            var view = v.View;
            float t = IsPlayingOneShot ? progress : 0.5f;
            switch (pose)
            {
                case CharacterPose.Block: pp = PuppetClips.Block(view, t); break;
                case CharacterPose.Cheer: pp = PuppetClips.Cheer(view, t, _clock); break;
                case CharacterPose.Stunned: pp = PuppetClips.Stunned(view, _clock); break;
                case CharacterPose.Carry when !moving: pp = PuppetClips.Carry(view, _clock); break;
                case CharacterPose.Attack when AttackStep == 3: pp = PuppetClips.Charge(view, t); break;
                case CharacterPose.Down: break;
                default: return false;
            }
            puppet = v.People.PuppetFor(view);
            if (puppet == null) return false;
            if (pose == CharacterPose.Down) pp = PuppetClips.Down(view, puppet.BackReach);
            return true;
        }

        /// <summary>Step through a one-shot's frames over its time (the last frame holds a moment).</summary>
        static int Paced(CharacterVisual v, string anim, float progress)
        {
            int n = v.People.Get(anim).For(v.View).Length;
            return Mathf.Min(n - 1, (int)(progress * n * 1.1f));
        }

        /// <summary>
        /// The held sword's swing over an attack (0..1), in degrees (+ = tip back over the shoulder):
        /// a quick wind-up, a fast cut, the follow-through held a moment, then back to rest. The
        /// back-cut (second hit) swings the other way; the finisher swings wide and low.
        /// </summary>
        static float SwingAngle(int step, float t)
        {
            float from = step == 1 ? -95f : 65f, to = step == 1 ? 50f : step == 2 ? -150f : -105f;
            if (t < 0.2f) return Mathf.Lerp(0f, from, Mathf.SmoothStep(0f, 1f, t / 0.2f));
            if (t < 0.45f) { float k = (t - 0.2f) / 0.25f; return Mathf.Lerp(from, to, 1f - (1f - k) * (1f - k)); }
            if (t < 0.8f) return to;
            return Mathf.Lerp(to, 0f, Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.2f));
        }

        /// <summary>Hold the mug for a few seconds, raise it, sip, lower it.</summary>
        int SipFrame()
        {
            float t = Mathf.Repeat(_clock + _seed, 4.2f);
            if (t < 2.7f) return 0;
            if (t < 2.95f || t > 3.95f) return 1;
            return 2;
        }

        static bool Seated(CharacterPose p) => p is CharacterPose.Sit or CharacterPose.Drink or CharacterPose.Drive or CharacterPose.FloorSit;
    }
}

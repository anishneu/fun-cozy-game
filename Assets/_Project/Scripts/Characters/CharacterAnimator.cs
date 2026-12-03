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
    public sealed class CharacterAnimator : MonoBehaviour
    {
        public CharacterVisual Visual;
        public CharacterPose Pose = CharacterPose.Idle;

        /// <summary>Planar speed in m/s, set by whoever moves the character.</summary>
        public float Speed;

        /// <summary>Optional world point the character glances toward.</summary>
        public Vector3? LookAt;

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
                case CharacterPose.Attack: anim = "attack"; frame = Mathf.Min(2, (int)(progress * 3.2f)); break;
                case CharacterPose.Throw: anim = "throw"; frame = progress < 0.4f ? 0 : 1; break;
                case CharacterPose.Block: anim = "block"; break;
                case CharacterPose.Stunned: anim = "stunned"; frame = (int)(_clock * 7f) % 2; break;
                case CharacterPose.Carry: anim = moving ? "carry" : "carry"; frame = (int)(_clock * (moving ? 6f : 2f)) % 2; break;
                default:
                    if (moving)
                    {
                        anim = "walk";
                        // Counted in steps, so the feet keep pace with the ground at any speed.
                        _walkPhase += dt * Mathf.Max(1.6f, Speed / (StepLength * StrideScale * Mathf.Max(0.3f, v.Scale)));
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
            var frames = set.For(v.View);
            if (anim == "walk") frame = (int)(_walkPhase / set.StepsFor(v.View) * frames.Length) % frames.Length;
            v.Show(frames[Mathf.Clamp(frame, 0, frames.Length - 1)], blink, talking);
            // Walking: a small rise and fall with every step (highest while passing, lowest as the
            // foot lands), so the body moves smoothly between the drawn frames.
            float bob = 0f;
            if (anim == "walk")
            {
                float step = Mathf.Repeat(_walkPhase, 1f);
                bob = Mathf.Sin(step * Mathf.PI) * 0.022f * Mathf.Clamp01(Speed / 1.2f);
            }
            // knocked out lies on the ground; napping rests on its bed / sofa
            v.SetOffset(pose == CharacterPose.Down ? 0.02f : Seated(pose) || lying ? SeatHeight / v.Scale : bob);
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

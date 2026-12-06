using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// Moves a <see cref="RigBody"/>: the same controls as <see cref="CharacterAnimator"/> (a pose, a
    /// speed, one-shots), but every move is a pose in code (<see cref="RigClips"/>), so it reads
    /// from the side, the front and the back alike. The headband tails and the ponytail trail
    /// behind on a spring.
    /// </summary>
    public sealed class RigAnimator : MonoBehaviour, IFigureAnimator
    {
        CharacterPose IFigureAnimator.Pose { get => Pose; set => Pose = value; }
        float IFigureAnimator.Speed { get => Speed; set => Speed = value; }
        float IFigureAnimator.StrideScale { get => StrideScale; set => StrideScale = value; }
        int IFigureAnimator.AttackStep { get => AttackStep; set => AttackStep = value; }

        public RigBody Body;
        public CharacterPose Pose = CharacterPose.Idle;
        /// <summary>Ground speed (m/s), set by the owner every frame.</summary>
        public float Speed;
        /// <summary>Longer strides for fast movers (fewer, bigger steps).</summary>
        public float StrideScale = 1f;
        /// <summary>The sword cut to play: 0 cut, 1 back-cut, 2 the leaping finisher, 3 a charge.</summary>
        public int AttackStep;

        CharacterPose _oneShot;
        float _oneShotUntil, _oneShotLength, _clock, _phase, _seed;
        float _band, _bandV, _pony, _ponyV;

        public bool IsPlayingOneShot => Time.time < _oneShotUntil;
        public float OneShotProgress => IsPlayingOneShot ? 1f - (_oneShotUntil - Time.time) / _oneShotLength : 1f;

        void Awake() => _seed = Random.value * 10f;

        public void PlayOneShot(CharacterPose pose, float seconds)
        {
            _oneShot = pose;
            _oneShotLength = Mathf.Max(0.05f, seconds);
            _oneShotUntil = Time.time + _oneShotLength;
        }

        public void CancelOneShot() => _oneShotUntil = 0f;

        void LateUpdate()
        {
            if (Body == null) return;
            float dt = Time.deltaTime;
            _clock += dt;
            bool down = Pose == CharacterPose.Down;
            var pose = IsPlayingOneShot && !down ? _oneShot : Pose;
            bool moving = Speed > 0.15f && !down;
            float run = Mathf.Clamp01((Speed - 1.6f) / 2f);
            if (moving)
            {
                // one loop is two steps; long-legged fighters take fewer, longer ones
                float stride = 0.42f * Body.TotalHeight * StrideScale * Mathf.Lerp(1f, 1.35f, run);
                _phase = Mathf.Repeat(_phase + dt * Speed / (2f * stride), 1f);
            }
            float t = OneShotProgress;
            RigPose p = pose switch
            {
                CharacterPose.Down => RigClips.Down(),
                CharacterPose.Attack => AttackStep >= 3 ? RigClips.Charge(t, _clock) : RigClips.Attack(AttackStep, t),
                CharacterPose.Throw => RigClips.Throw(t),
                CharacterPose.Block => RigClips.Block(t),
                CharacterPose.Stunned => RigClips.Stunned(_clock + _seed),
                CharacterPose.Cheer => RigClips.Cheer(t),
                CharacterPose.Carry => RigClips.Carry(moving ? _phase : -1f, run),
                _ => moving ? RigClips.Walk(_phase, run) : RigClips.Idle(_clock + _seed),
            };
            // legs keep walking under a one-shot that leaves them free (a swing while running)
            if (moving && (pose == CharacterPose.Throw || pose == CharacterPose.Block))
            {
                var w = RigClips.Walk(_phase, run);
                p.HipR = w.HipR; p.KnR = w.KnR; p.HipL = w.HipL; p.KnL = w.KnL;
            }
            // tails and ponytail: stream back with speed, bounce with the steps, settle on a spring
            float wind = Mathf.Clamp(Speed * 9f, 0f, 55f) + (pose == CharacterPose.Attack ? 25f : 0f);
            Spring(ref _band, ref _bandV, p.Band + wind + 5f * Mathf.Sin(_clock * 7f + _seed), dt, 60f, 9f);
            Spring(ref _pony, ref _ponyV, p.Pony + wind * 0.6f + (moving ? 8f * Mathf.Sin(_phase * Mathf.PI * 4f) : 0f), dt, 40f, 6f);
            p.Band = _band;
            p.Pony = _pony;
            Body.Apply(p);
        }

        static void Spring(ref float x, ref float v, float target, float dt, float k, float damp)
        {
            dt = Mathf.Min(dt, 0.05f);
            v += ((target - x) * k - v * damp) * dt;
            x += v * dt;
        }
    }

    /// <summary>The moves, as poses over time (t 0..1 through a one-shot; phase 0..1 through two steps).</summary>
    public static class RigClips
    {
        static float S(float t) => t * t * (3f - 2f * t);

        /// <summary>Through key poses at the given times, easing between them.</summary>
        static RigPose Keys(float t, params (float at, RigPose pose)[] keys)
        {
            if (t <= keys[0].at) return keys[0].pose;
            for (int i = 1; i < keys.Length; i++)
                if (t <= keys[i].at)
                    return RigPose.Lerp(keys[i - 1].pose, keys[i].pose, S((t - keys[i - 1].at) / Mathf.Max(0.0001f, keys[i].at - keys[i - 1].at)));
            return keys[keys.Length - 1].pose;
        }

        /// <summary>Ready stance: a low guard (elbow bent, the blade angled down and ahead), feet apart,
        /// knees soft, breathing.</summary>
        public static RigPose Idle(float clock)
        {
            float b = Mathf.Sin(clock * 2.2f), w = Mathf.Sin(clock * 1.3f + 1f);
            return new RigPose
            {
                Lean = 4f, Head = -1f, ShR = 10f + b, ElR = 50f, Weapon = -82f + 3f * w, ShL = -8f + b * 1.5f, ElL = 28f,
                HipR = 10f, KnR = 13f, HipL = -9f, KnL = 10f, Lift = 0.25f * b, Band = 8f, Pony = 4f, Spread = 12f,
            };
        }

        public static RigPose Walk(float phase, float run)
        {
            float f = phase * Mathf.PI * 2f, s = Mathf.Sin(f), c = Mathf.Cos(f);
            float amp = Mathf.Lerp(24f, 36f, run), knee = Mathf.Lerp(42f, 80f, run);
            return new RigPose
            {
                Lean = Mathf.Lerp(4f, 14f, run),
                Head = -Mathf.Lerp(1f, 6f, run),
                HipR = amp * s, HipL = -amp * s,
                KnR = 6f + knee * Mathf.Pow(Mathf.Max(0f, c), 1.4f),
                KnL = 6f + knee * Mathf.Pow(Mathf.Max(0f, -c), 1.4f),
                ShL = amp * 0.85f * s, ElL = Mathf.Lerp(20f, 75f, run) + 12f * Mathf.Max(0f, s),
                ShR = Mathf.Lerp(10f, 22f, run) - amp * 0.4f * s, ElR = Mathf.Lerp(48f, 72f, run), Weapon = Mathf.Lerp(-75f, -85f, run),
                Lift = run * 1.6f * Mathf.Max(0f, Mathf.Cos(2f * f)),
                Sway = 0.9f * s, Spread = Mathf.Lerp(8f, 18f, run),
                Band = 10f, Pony = 6f,
            };
        }

        /// <summary>The three cuts of the combo: a downward cut, a rising back-cut, a leaping spin.</summary>
        public static RigPose Attack(int step, float t)
        {
            var rest = Idle(0f);
            switch (step)
            {
                case 1:
                    return Keys(t, (0f, rest),
                        (0.2f, new RigPose { Lean = 10f, ShR = 25f, ElR = 5f, Weapon = -95f, ShL = -20f, ElL = 30f, HipR = 26f, KnR = 22f, HipL = -20f, KnL = 6f }),
                        (0.42f, new RigPose { Lean = -6f, Head = -6f, ShR = 175f, ElR = 25f, Weapon = 25f, ShL = -40f, ElL = 20f, HipR = 10f, KnR = 8f, HipL = -16f, KnL = 6f }),
                        (0.78f, new RigPose { Lean = -4f, Head = -4f, ShR = 168f, ElR = 22f, Weapon = 25f, ShL = -36f, ElL = 20f, HipR = 10f, KnR = 8f, HipL = -16f, KnL = 6f }),
                        (1f, rest));
                case 2:
                    return Keys(t, (0f, rest),
                        (0.18f, new RigPose { Lean = 16f, ShR = 240f, ElR = 40f, Weapon = 50f, ShL = 20f, ElL = 40f, HipR = 35f, KnR = 55f, HipL = -5f, KnL = 50f }),
                        (0.32f, new RigPose { Lift = 9f, Flip = true, ShR = 150f, ElR = 20f, Weapon = 20f, ShL = -60f, ElL = 30f, HipR = 40f, KnR = 75f, HipL = 10f, KnL = 65f }),
                        (0.5f, new RigPose { Lean = 22f, Head = 6f, ShR = 45f, ElR = 0f, Weapon = -25f, ShL = -50f, ElL = 20f, HipR = 40f, KnR = 35f, HipL = -30f, KnL = 10f }),
                        (0.82f, new RigPose { Lean = 18f, Head = 5f, ShR = 40f, ElR = 0f, Weapon = -25f, ShL = -45f, ElL = 20f, HipR = 38f, KnR = 32f, HipL = -28f, KnL = 10f }),
                        (1f, rest));
                default:
                    return Keys(t, (0f, rest),
                        (0.22f, new RigPose { Lean = -3f, ShR = 205f, ElR = 25f, Weapon = 40f, ShL = 40f, ElL = 60f, HipR = 12f, KnR = 10f, HipL = -12f, KnL = 8f }),
                        (0.42f, new RigPose { Lean = 14f, Head = 6f, ShR = 62f, ElR = 2f, Weapon = -5f, ShL = -35f, ElL = 25f, HipR = 32f, KnR = 26f, HipL = -24f, KnL = 8f }),
                        (0.78f, new RigPose { Lean = 12f, Head = 5f, ShR = 58f, ElR = 4f, Weapon = -5f, ShL = -32f, ElL = 25f, HipR = 30f, KnR = 24f, HipL = -22f, KnL = 8f }),
                        (1f, rest));
            }
        }

        /// <summary>Rushing in, sword thrust ahead.</summary>
        public static RigPose Charge(float t, float clock)
        {
            var p = Walk(Mathf.Repeat(clock * 3.2f, 1f), 1f);
            p.Lean = 22f; p.ShR = 85f; p.ElR = 0f; p.Weapon = -10f; p.ShL = -40f; p.ElL = 30f; p.Band = 40f;
            return p;
        }

        /// <summary>A star thrown with the free hand: drawn back by the ear, flung forward.</summary>
        public static RigPose Throw(float t)
        {
            var rest = Idle(0f);
            return Keys(t, (0f, rest),
                (0.3f, new RigPose { Lean = -6f, ShL = -65f, ElL = 100f, ShR = 30f, ElR = 50f, Weapon = -35f, HipR = 14f, KnR = 8f, HipL = -14f, KnL = 6f }),
                (0.48f, new RigPose { Lean = 14f, Head = 4f, ShL = 105f, ElL = 0f, ShR = -15f, ElR = 40f, Weapon = -50f, HipR = 26f, KnR = 18f, HipL = -20f, KnL = 6f }),
                (0.8f, new RigPose { Lean = 12f, Head = 4f, ShL = 95f, ElL = 5f, ShR = -12f, ElR = 40f, Weapon = -50f, HipR = 24f, KnR = 16f, HipL = -18f, KnL = 6f }),
                (1f, rest));
        }

        /// <summary>Guard: the blade held across in front, the free hand bracing it, knees bent.</summary>
        public static RigPose Block(float t)
        {
            var guard = new RigPose { Lean = -3f, ShR = 62f, ElR = 72f, Weapon = -150f, ShL = 50f, ElL = 85f, HipR = 16f, KnR = 22f, HipL = -16f, KnL = 20f, Spread = 10f, Across = 1f };
            return Keys(t, (0f, Idle(0f)), (0.12f, guard), (0.9f, guard), (1f, Idle(0f)));
        }

        public static RigPose Stunned(float clock) => new()
        {
            Head = 12f * Mathf.Sin(clock * 9f), Lean = -10f + 4f * Mathf.Sin(clock * 6f),
            ShR = -15f, ElR = 15f, Weapon = -70f, ShL = 10f, ElL = 10f, HipR = 12f, KnR = 18f, HipL = -6f, KnL = 14f,
            Sway = 1.2f * Mathf.Sin(clock * 6f),
        };

        /// <summary>Knocked out: flat on the back.</summary>
        public static RigPose Down() => new() { Roll = 90f, Lift = 4f, ShR = 150f, ElR = 10f, Weapon = 0f, ShL = 165f, ElL = 20f, HipR = 5f, HipL = -3f, KnR = 4f, KnL = 2f };

        /// <summary>The crown held up high in both hands (the sword away), walking or standing.</summary>
        public static RigPose Carry(float phase, float run)
        {
            var p = phase >= 0f ? Walk(phase, run * 0.6f) : Idle(0f);
            // both arms reaching up and ahead toward the crown (clear of the big head)
            p.ShR = 125f; p.ElR = 8f; p.ShL = 135f; p.ElL = 5f; p.Spread = 22f; p.NoWeapon = true; p.Lean = 2f;
            return p;
        }

        /// <summary>War cry: sword thrust to the sky, head back.</summary>
        public static RigPose Cheer(float t)
        {
            var up = new RigPose { Lean = -8f, Head = -12f, ShR = 172f, ElR = 5f, Weapon = -87f, ShL = 150f, ElL = 40f, HipR = 10f, KnR = 6f, HipL = -10f, KnL = 6f };
            var p = Keys(t, (0f, Idle(0f)), (0.2f, up), (0.85f, up), (1f, Idle(0f)));
            p.Lift += 1.5f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            return p;
        }
    }
}

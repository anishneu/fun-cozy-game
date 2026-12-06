using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>A figure in the world, painted (CharacterVisual) or rigged (RigBody).</summary>
    public interface IFigure
    {
        /// <summary>Top of the head in meters when standing.</summary>
        float TotalHeight { get; }
        /// <summary>The camera-facing plane everything is drawn on.</summary>
        Transform Paper { get; }
        /// <summary>Every sprite drawn right now (afterimages copy them).</summary>
        IEnumerable<SpriteRenderer> Renderers { get; }
        /// <summary>Tint (white = as drawn); a quick flash when hit.</summary>
        void SetTint(Color c);
    }

    /// <summary>What a mini-game drives on a figure's animator, painted or rigged.</summary>
    public interface IFigureAnimator
    {
        CharacterPose Pose { get; set; }
        float Speed { get; set; }
        float StrideScale { get; set; }
        /// <summary>Which move an Attack shows: 0..2 the sword combo, 3 the charge.</summary>
        int AttackStep { get; set; }
        bool IsPlayingOneShot { get; }
        void PlayOneShot(CharacterPose pose, float seconds);
        void CancelOneShot();
    }

    /// <summary>
    /// Arm angles for a painted puppet (PeopleArt.Puppet), in degrees counter-clockwise on screen as
    /// drawn (facing right): upper arms turn at the shoulders, forearms at the elbows (relative to
    /// the upper arm). L / R are the screen-left / screen-right arm (R holds the weapon).
    /// </summary>
    public struct PuppetPose
    {
        public float L1, L2, R1, R2;
        /// <summary>The whole figure turned about its feet (degrees counter-clockwise).</summary>
        public float Lean;
        /// <summary>Raised off the ground, in meters.</summary>
        public float Lift;
        /// <summary>The held weapon's angle (degrees counter-clockwise from pointing up, before the lean).</summary>
        public float Blade;
        /// <summary>Arms drawn behind the body (reaching away from the camera).</summary>
        public bool LBehind, RBehind;
        public bool NoWeapon;

        public static PuppetPose Lerp(in PuppetPose a, in PuppetPose b, float t) => new()
        {
            L1 = Mathf.Lerp(a.L1, b.L1, t), L2 = Mathf.Lerp(a.L2, b.L2, t),
            R1 = Mathf.Lerp(a.R1, b.R1, t), R2 = Mathf.Lerp(a.R2, b.R2, t),
            Lean = Mathf.Lerp(a.Lean, b.Lean, t), Lift = Mathf.Lerp(a.Lift, b.Lift, t),
            Blade = Mathf.Lerp(a.Blade, b.Blade, t),
            LBehind = t < 0.5f ? a.LBehind : b.LBehind, RBehind = t < 0.5f ? a.RBehind : b.RBehind,
            NoWeapon = t < 0.5f ? a.NoWeapon : b.NoWeapon,
        };
    }

    /// <summary>
    /// The boned moves of the painted fighters (the sheets have no drawings for them): the guard,
    /// the war cry, dazed, carrying the crown overhead, knocked out and the charge. Each is posed
    /// for the three views: three-quarter (facing right), facing the camera, and from behind.
    /// </summary>
    public static class PuppetClips
    {
        static float In(float t, float over) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / over));

        /// <summary>Raise from rest (all zero) into a pose over the first part of a one-shot.</summary>
        static PuppetPose From0(in PuppetPose p, float k) => PuppetPose.Lerp(default, p, k);

        /// <summary>Sword up in front of the face, the free hand bracing it.</summary>
        public static PuppetPose Block(PaperView v, float t)
        {
            PuppetPose p = v switch
            {
                PaperView.Side => new() { R1 = 20f, R2 = 110f, L1 = 52f, L2 = 58f, Blade = -12f, RBehind = true },
                // hands in front of the chest (toward the camera / away from it), blade upright
                PaperView.Front => new() { R1 = -22f, R2 = -100f, L1 = 22f, L2 = 100f, Blade = 24f },
                _ => new() { R1 = -22f, R2 = -100f, L1 = 22f, L2 = 100f, Blade = 24f, RBehind = true, LBehind = true },
            };
            return From0(p, In(t, 0.12f));
        }

        /// <summary>Both fists (and the blade) thrown up, pumping.</summary>
        public static PuppetPose Cheer(PaperView v, float t, float clock)
        {
            float pump = Mathf.Sin(clock * 13f) * 9f * (t < 0.75f ? 1f : 0f);
            PuppetPose p = v == PaperView.Side
                ? new() { R1 = 158f + pump, R2 = 14f, L1 = 185f - pump, L2 = -15f, Blade = -25f, RBehind = true }
                : new() { R1 = 140f + pump, R2 = 22f, L1 = -140f + pump, L2 = -22f, Blade = -22f };
            var k = In(t, 0.15f) * (1f - In(t - 0.85f, 0.15f));
            return From0(p, k);
        }

        /// <summary>Dazed: swaying on the feet, arms hanging loose.</summary>
        public static PuppetPose Stunned(PaperView v, float clock)
        {
            float s = Mathf.Sin(clock * 5.5f), c = Mathf.Sin(clock * 7.3f + 1f);
            return v == PaperView.Side
                ? new() { Lean = s * 5f, R1 = 14f + c * 10f, R2 = 18f, L1 = -16f - c * 9f, L2 = 14f, Blade = 25f + c * 12f }
                : new() { Lean = s * 5f, R1 = 22f + c * 9f, R2 = -8f, L1 = -22f + c * 9f, L2 = 8f, Blade = -25f + c * 12f };
        }

        /// <summary>Holding the crown up over the head with both hands.</summary>
        public static PuppetPose Carry(PaperView v, float clock)
        {
            float b = Mathf.Sin(clock * 3f) * 3f;
            return v == PaperView.Side
                ? new() { R1 = 168f + b, R2 = 14f, L1 = 162f + b, L2 = 22f, RBehind = true, NoWeapon = true }
                : new() { R1 = 160f + b, R2 = 42f, L1 = -160f - b, L2 = -42f, NoWeapon = true };
        }

        /// <summary>Knocked out: fallen flat on the back, arms flung out, the blade dropped.</summary>
        public static PuppetPose Down(PaperView v, float backReach) => new()
        {
            Lean = 90f, Lift = backReach * 0.62f, NoWeapon = true,
            R1 = 6f, R2 = 8f, L1 = -14f, L2 = -10f,
        };

        /// <summary>The charge: leaning in, blade thrust out ahead, the free arm swept back.</summary>
        public static PuppetPose Charge(PaperView v, float t)
        {
            PuppetPose p = v switch
            {
                PaperView.Side => new() { Lean = -12f, R1 = 84f, R2 = 8f, L1 = -42f, L2 = 30f, Blade = -95f },
                PaperView.Front => new() { R1 = 35f, R2 = -70f, L1 = -35f, L2 = 30f, Blade = -60f },
                _ => new() { R1 = -30f, R2 = -60f, L1 = -30f, L2 = 25f, Blade = 70f, RBehind = true },
            };
            return From0(p, In(t, 0.1f));
        }
    }
}

using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Characters
{
    /// <summary>
    /// A painted figure with bones: an idle frame cut into the body and four arm pieces (upper arms
    /// and forearms with the hands), so the arms can turn at the shoulders and elbows for the moves
    /// the sheets have no drawing for (guard, war cry, dazed, carrying, knocked out, charge).
    ///
    /// The cut is baked into "&lt;Sheet&gt;Bones.png" (same size as the sheet), per pixel:
    ///   R flags: 1 left upper arm, 2 left forearm, 4 right upper arm, 8 right forearm (screen left /
    ///            right; the right one holds the weapon), 16 cut out of the body, 32 body filled in
    ///            (the torso / legs carrying on under the arm), 64 body outline (the new edge),
    ///            128 arm outline (an arm piece's side where it was cut from the body),
    ///   G      : for filled pixels, the column (dx + 128) on the same row the fill color comes from.
    /// The joints are "arms" lines in the sheet's .txt: frame name, then shoulder, elbow and hand of
    /// the left arm and of the right arm (frame pixels, origin top-left, y down).
    /// Pieces take their colors from the look's recolored pixels, so hair, skin and outfit colors match.
    /// </summary>
    public sealed partial class PeopleArt
    {
        public sealed class Limb
        {
            /// <summary>Upper arm (pivot at the shoulder) and forearm with the hand (pivot at the elbow).</summary>
            public Sprite Upper, Fore;
            /// <summary>Joints in meters from the frame pivot (unmirrored).</summary>
            public Vector2 Shoulder, Elbow, Hand;
        }

        public sealed class Puppet
        {
            /// <summary>The frame without its arms (pivot as the frame's).</summary>
            public Sprite Body;
            /// <summary>Screen-left and screen-right arm (the right one holds the weapon).</summary>
            public Limb L, R;
            /// <summary>The frame it was cut from (head point, hand angle).</summary>
            public Frame Source;
            /// <summary>How far the body reaches behind the pivot, in meters (resting it on its back).</summary>
            public float BackReach;
        }

        readonly Dictionary<PaperView, Puppet> _puppets = new();
        CharacterAppearance _outfitLook;

        /// <summary>The cut-up idle frame for a view, or null where the look has no bones for it.</summary>
        public Puppet PuppetFor(PaperView view)
        {
            if (_puppets.TryGetValue(view, out var p)) return p;
            string name = view == PaperView.Back ? "back_idle" : view == PaperView.Front ? "front_idle" : "idle";
            p = MakePuppet(name);
            if (p == null && view == PaperView.Front) p = PuppetFor(PaperView.Side);
            _puppets[view] = p;
            return p;
        }

        /// <summary>Whether this look can show the boned moves.</summary>
        public bool HasPuppet => _outfit != null && _outfit.Bones != null && _outfit.Arms.ContainsKey("idle");

        Puppet MakePuppet(string name)
        {
            var s = _outfit;
            if (s == null || s.Bones == null || !s.Arms.TryGetValue(name, out var j) || !s.Frames.TryGetValue(name, out var f)) return null;
            int x0 = (int)f.Rect.x, y0 = (int)f.Rect.y, w = (int)f.Rect.width, h = (int)f.Rect.height;

            // the frame in the look's colors, and which pixels stay on the body
            var src = new Color32[w * h];
            var flags = new byte[w * h];
            var dx = new int[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = (y0 + y) * s.W + x0 + x, k = y * w + x;
                src[k] = OutfitPixel(i);
                var b = s.Bones[i];
                if (b.a > 0) { flags[k] = b.r; dx[k] = b.g - 128; }
            }
            bool Kept(int k) => src[k].a > 8 && (flags[k] & 16) == 0;

            // five slots side by side (2 px apart so they don't bleed into each other)
            const int gap = 2;
            int sw = w + gap;
            var px = new Color32[sw * 5 * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int k = y * w + x, fl = flags[k];
                Color32 body = src[k];
                if ((fl & 32) != 0)
                {
                    // filled in under the arm: the column it continues, softened over nearby rows
                    int sx = Mathf.Clamp(x + dx[k], 0, w - 1);
                    int r = 0, g = 0, bl = 0, n = 0;
                    for (int yy = Mathf.Max(0, y - 9); yy <= Mathf.Min(h - 1, y + 9); yy++)
                    {
                        int kk = yy * w + sx;
                        if (!Kept(kk)) continue;
                        r += src[kk].r; g += src[kk].g; bl += src[kk].b; n++;
                    }
                    body = n > 0 ? new Color32((byte)(r / n), (byte)(g / n), (byte)(bl / n), 255) : src[y * w + sx];
                }
                else if ((fl & 16) != 0) body = default;
                if ((fl & 64) != 0 && body.a > 0) body = new Color32((byte)(body.r * 0.35f), (byte)(body.g * 0.35f), (byte)(body.b * 0.35f), body.a);
                px[y * sw * 5 + x] = body;
                var arm = src[k];
                if ((fl & 128) != 0) arm = new Color32((byte)(arm.r * 0.4f), (byte)(arm.g * 0.4f), (byte)(arm.b * 0.4f), 255);
                for (int piece = 0; piece < 4; piece++)
                    if ((fl & (1 << piece)) != 0) px[y * sw * 5 + (piece + 1) * sw + x] = arm;
            }

            var tex = new Texture2D(sw * 5, h, TextureFormat.RGBA32, true)
            {
                name = "Puppet_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 1,
                mipMapBias = -0.6f,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            _owned.Add(tex);

            // joints: frame pixels (top-left, y down) -> pixels from the bottom-left
            Vector2 P(int a) => new(j[a].x, h - j[a].y);
            Sprite Slot(int slot, Vector2 pivot, string part)
            {
                var sp = Sprite.Create(tex, new Rect(slot * sw, 0, w, h), new Vector2(pivot.x / w, pivot.y / h), f.Ppm, 0, SpriteMeshType.FullRect);
                sp.name = name + "_" + part;
                _owned.Add(sp);
                return sp;
            }
            Vector2 M(Vector2 p) => (p - f.Pivot) / f.Ppm;
            Limb Arm(int a, int slot, string side) => new()
            {
                Upper = Slot(slot, P(a), side + "Upper"),
                Fore = Slot(slot + 1, P(a + 1), side + "Fore"),
                Shoulder = M(P(a)), Elbow = M(P(a + 1)), Hand = M(P(a + 2)),
            };
            return new Puppet
            {
                Body = Slot(0, f.Pivot, "body"),
                L = Arm(0, 1, "L"),
                R = Arm(3, 3, "R"),
                Source = MakeFrame(name),
                BackReach = f.Pivot.x / f.Ppm,
            };
        }
    }
}

using UnityEngine;
using static CozyGame.Core.Synth;

namespace CozyGame.Core
{
    /// <summary>Every sound effect in the game.</summary>
    public enum Sfx
    {
        // UI
        UiHover, UiClick, UiOpen, UiClose, Toast, Chat, Whoosh, Save,
        // lobby
        Door, Coffee, Lamp, Meow, Purr, Sparkle,
        // races
        Beep, BeepGo, Engine, ItemBox, Roulette, ItemReady, Boost, ShellFire, SpinOut, Bump, Crash,
        DriftLevel, Turbo, Lap, FinalLap, Finish, Banana, Shield, ShieldPop, RocketStart,
        // duels
        Swing, SwingHeavy, Hit, HitHeavy, Shuriken, Dash, Dodge, Smoke, Clang, Parry, KO, Ultimate,
        CrownGrab, CageHit, CageBreak, Heal, WarCry, Charge,
        // endings
        Win, Lose,
    }

    /// <summary>
    /// The recipes: each sound effect drawn with the <see cref="Synth"/>. Short, soft-edged and
    /// cozy (nothing harsh), so they sit nicely under the music.
    /// </summary>
    public static class SoundBank
    {
        public static float[] Render(Sfx s)
        {
            float[] b;
            switch (s)
            {
                case Sfx.UiHover:
                    b = Buf(0.06f); Tone(b, 0, 0.06f, 1300f, 1500f, Wave.Sine, 0.4f, 0.003f, 0.03f, 0.03f); break;
                case Sfx.UiClick:
                    b = Buf(0.12f);
                    Tone(b, 0, 0.05f, 700f, 900f, Wave.Triangle, 0.6f, 0.002f, 0.02f, 0.03f);
                    Tone(b, 0.04f, 0.08f, 1050f, 1100f, Wave.Sine, 0.5f, 0.002f, 0.04f, 0.04f); break;
                case Sfx.UiOpen:
                    b = Buf(0.35f);
                    Noise(b, 0, 0.25f, 0.25f, 0.08f, 0.15f, 600f, 3000f, 0f, 21);
                    Bell(b, 0.12f, 1320f, 0.25f, 0.25f); break;
                case Sfx.UiClose:
                    b = Buf(0.25f); Noise(b, 0, 0.22f, 0.25f, 0.02f, 0.08f, 2500f, 500f, 0f, 23); break;
                case Sfx.Toast:
                    b = Buf(0.5f); Bell(b, 0, 1046f, 0.45f, 0.3f); Bell(b, 0.08f, 1568f, 0.4f, 0.22f); break;
                case Sfx.Chat:
                    b = Buf(0.08f); Tone(b, 0, 0.07f, 520f, 640f, Wave.Triangle, 0.5f, 0.004f, 0.03f, 0.04f); break;
                case Sfx.Whoosh:
                    b = Buf(0.3f); Noise(b, 0, 0.3f, 0.35f, 0.1f, 0.12f, 500f, 2500f, 200f, 25); break;
                case Sfx.Save:
                    b = Buf(0.5f); foreach (var (t, n) in new[] { (0f, 72f), (0.08f, 76f), (0.16f, 79f) }) Bell(b, t, Midi(n), 0.35f, 0.25f); break;

                case Sfx.Door:
                    b = Buf(0.6f);
                    Tone(b, 0, 0.4f, 180f, 120f, Wave.Saw, 0.12f, 0.05f, 0.1f, 0f, 9f, 0.03f);
                    Kick(b, 0.38f, 0.6f, 0.6f); break;
                case Sfx.Coffee:
                    b = Buf(1.4f);
                    Noise(b, 0, 1.3f, 0.25f, 0.2f, 0f, 900f, 1400f, 300f, 27);
                    for (int i = 0; i < 9; i++) Tone(b, 0.15f + i * 0.12f, 0.05f, 500f + (i % 3) * 180f, 900f, Wave.Sine, 0.25f, 0.002f, 0.02f, 0.02f);
                    break;
                case Sfx.Lamp:
                    b = Buf(0.1f); Noise(b, 0, 0.03f, 0.6f, 0.0005f, 0.006f, 6000f, 3000f, 1500f, 29); Tone(b, 0.01f, 0.05f, 1800f, 1500f, Wave.Square, 0.08f, 0.001f, 0.02f, 0.01f); break;
                case Sfx.Meow:
                    b = Buf(0.6f);
                    Tone(b, 0, 0.55f, 620f, 480f, Wave.Triangle, 0.35f, 0.06f, 0.2f, 0f, 6f, 0.04f);
                    Tone(b, 0, 0.55f, 1240f, 960f, Wave.Sine, 0.18f, 0.08f, 0.2f, 0f, 6f, 0.04f); break;
                case Sfx.Purr:
                    b = Buf(1.2f);
                    for (int i = 0; i < 26; i++) Noise(b, i * 0.045f, 0.04f, 0.35f, 0.01f, 0.02f, 300f, 200f, 0f, 31 + i);
                    break;
                case Sfx.Sparkle:
                    b = Buf(0.6f); for (int i = 0; i < 5; i++) Bell(b, i * 0.06f, Midi(84 + i * 3), 0.3f, 0.15f); break;

                case Sfx.Beep:
                    b = Buf(0.25f); Tone(b, 0, 0.18f, 440f, 440f, Wave.Square, 0.35f, 0.003f, 0.04f); break;
                case Sfx.BeepGo:
                    b = Buf(0.5f); Tone(b, 0, 0.45f, 880f, 880f, Wave.Square, 0.35f, 0.003f, 0.15f); Tone(b, 0, 0.45f, 1320f, 1320f, Wave.Sine, 0.2f, 0.003f, 0.15f); break;
                case Sfx.Engine:
                {
                    // one second that loops seamlessly: whole cycles of every partial, a 30 Hz putter
                    int n = SR;
                    b = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        float t = i / (float)SR;
                        float saw = 2f * ((t * 55f) % 1f) - 1f;
                        float sq = ((t * 110f) % 1f) < 0.5f ? 0.3f : -0.3f;
                        float putter = 0.65f + 0.35f * Mathf.Sin(t * 30f * 6.2832f);
                        b[i] = (saw * 0.7f + sq + Mathf.Sin(t * 165f * 6.2832f) * 0.2f) * putter;
                    }
                    LowPass(b, 900f);
                    break;
                }
                case Sfx.ItemBox:
                    b = Buf(0.6f); for (int i = 0; i < 4; i++) Tone(b, i * 0.05f, 0.18f, Midi(76 + i * 4), Midi(76 + i * 4), Wave.Square, 0.18f, 0.002f, 0.08f, 0.1f);
                    Bell(b, 0.2f, 1760f, 0.35f, 0.2f); break;
                case Sfx.Roulette:
                    b = Buf(0.05f); Tone(b, 0, 0.04f, 1600f, 1600f, Wave.Square, 0.15f, 0.001f, 0.02f, 0.015f); break;
                case Sfx.ItemReady:
                    b = Buf(0.4f); Tone(b, 0, 0.12f, Midi(79), Midi(79), Wave.Square, 0.2f, 0.002f, 0.05f); Tone(b, 0.1f, 0.25f, Midi(84), Midi(84), Wave.Square, 0.2f, 0.002f, 0.1f); break;
                case Sfx.Boost:
                    b = Buf(0.8f);
                    Noise(b, 0, 0.75f, 0.35f, 0.02f, 0.3f, 800f, 5000f, 200f, 33);
                    Tone(b, 0, 0.7f, 220f, 660f, Wave.Saw, 0.12f, 0.01f, 0.2f, 0.4f); break;
                case Sfx.ShellFire:
                    b = Buf(0.4f); Kick(b, 0, 0.4f, 1.6f); Noise(b, 0, 0.35f, 0.3f, 0.01f, 0.12f, 3000f, 600f, 0f, 35); break;
                case Sfx.SpinOut:
                    b = Buf(0.9f); Tone(b, 0, 0.85f, 900f, 180f, Wave.Square, 0.2f, 0.005f, 0.2f, 0f, 14f, 0.08f); Noise(b, 0, 0.5f, 0.2f, 0.01f, 0.2f, 1500f, 400f, 0f, 37); break;
                case Sfx.Bump:
                    b = Buf(0.3f); Kick(b, 0, 0.6f, 0.9f); Noise(b, 0, 0.15f, 0.3f, 0.001f, 0.04f, 2500f, 800f, 0f, 39); break;
                case Sfx.Crash:
                    b = Buf(1.0f);
                    Kick(b, 0, 0.8f, 0.8f);
                    Noise(b, 0, 0.9f, 0.5f, 0.001f, 0.25f, 6000f, 800f, 0f, 41);
                    foreach (var f in new[] { 523f, 1230f, 2150f }) Tone(b, 0.01f, 0.6f, f, f * 0.97f, Wave.Sine, 0.12f, 0.001f, 0.1f, 0.2f);
                    break;
                case Sfx.DriftLevel:
                    b = Buf(0.3f); Tone(b, 0, 0.25f, 900f, 1800f, Wave.Triangle, 0.25f, 0.003f, 0.1f, 0.15f); break;
                case Sfx.Turbo:
                    b = Buf(0.6f); Noise(b, 0, 0.55f, 0.35f, 0.01f, 0.2f, 1500f, 6000f, 300f, 43); Tone(b, 0, 0.4f, 330f, 880f, Wave.Saw, 0.1f, 0.01f, 0.1f, 0.3f); break;
                case Sfx.Lap:
                    b = Buf(0.6f); Bell(b, 0, Midi(76), 0.4f, 0.3f); Bell(b, 0.15f, Midi(81), 0.45f, 0.3f); break;
                case Sfx.FinalLap:
                    b = Buf(0.9f); foreach (var (t, n) in new[] { (0f, 76f), (0.12f, 79f), (0.24f, 84f) }) Tone(b, t, 0.3f, Midi(n), Midi(n), Wave.Square, 0.18f, 0.003f, 0.12f, 0.2f);
                    Bell(b, 0.36f, Midi(88), 0.5f, 0.25f); break;
                case Sfx.Finish:
                    b = Buf(1.4f); foreach (var (t, n) in new[] { (0f, 72f), (0.1f, 76f), (0.2f, 79f), (0.3f, 84f) }) Tone(b, t, 0.5f, Midi(n), Midi(n), Wave.Square, 0.16f, 0.003f, 0.2f, 0.4f);
                    Bell(b, 0.45f, Midi(96), 0.9f, 0.25f); break;
                case Sfx.Banana:
                    b = Buf(0.3f); Tone(b, 0, 0.25f, 300f, 160f, Wave.Triangle, 0.4f, 0.003f, 0.08f, 0.1f); break;
                case Sfx.Shield:
                    b = Buf(0.6f); Tone(b, 0, 0.55f, 330f, 660f, Wave.Sine, 0.3f, 0.05f, 0.2f, 0f, 8f, 0.03f); Bell(b, 0.2f, 1320f, 0.35f, 0.15f); break;
                case Sfx.ShieldPop:
                    b = Buf(0.3f); Noise(b, 0, 0.2f, 0.4f, 0.001f, 0.05f, 6000f, 2000f, 800f, 45); Tone(b, 0, 0.15f, 1500f, 600f, Wave.Sine, 0.25f, 0.001f, 0.05f, 0.05f); break;
                case Sfx.RocketStart:
                    b = Buf(0.9f); Noise(b, 0, 0.85f, 0.4f, 0.01f, 0.35f, 600f, 6000f, 150f, 47); Tone(b, 0, 0.6f, 110f, 440f, Wave.Saw, 0.15f, 0.01f, 0.2f, 0.4f); break;

                case Sfx.Swing:
                    b = Buf(0.22f); Noise(b, 0, 0.2f, 0.45f, 0.02f, 0.06f, 2500f, 7000f, 1200f, 49); break;
                case Sfx.SwingHeavy:
                    b = Buf(0.35f); Noise(b, 0, 0.32f, 0.5f, 0.03f, 0.1f, 1200f, 4500f, 300f, 51); break;
                case Sfx.Hit:
                    b = Buf(0.25f); Kick(b, 0, 0.5f, 1.3f); Noise(b, 0, 0.1f, 0.35f, 0.001f, 0.03f, 5000f, 1500f, 400f, 53); break;
                case Sfx.HitHeavy:
                    b = Buf(0.45f); Kick(b, 0, 0.8f, 1.0f); Noise(b, 0, 0.25f, 0.45f, 0.001f, 0.06f, 4500f, 900f, 200f, 55); Tone(b, 0, 0.2f, 300f, 90f, Wave.Square, 0.12f, 0.001f, 0.05f, 0.07f); break;
                case Sfx.Shuriken:
                    b = Buf(0.35f); Tone(b, 0, 0.3f, 2200f, 1400f, Wave.Sine, 0.18f, 0.005f, 0.1f, 0.15f, 40f, 0.03f); Noise(b, 0, 0.25f, 0.2f, 0.01f, 0.08f, 5000f, 3000f, 1500f, 57); break;
                case Sfx.Dash:
                    b = Buf(0.35f); Noise(b, 0, 0.3f, 0.45f, 0.01f, 0.1f, 1200f, 6000f, 300f, 59); break;
                case Sfx.Dodge:
                    b = Buf(0.2f); Noise(b, 0, 0.18f, 0.35f, 0.01f, 0.05f, 2000f, 5000f, 600f, 61); break;
                case Sfx.Smoke:
                    b = Buf(0.8f); Noise(b, 0, 0.75f, 0.45f, 0.005f, 0.25f, 1500f, 300f, 0f, 63); Kick(b, 0, 0.3f, 0.6f); break;
                case Sfx.Clang:
                    b = Buf(0.8f); foreach (var f in new[] { 880f, 1320f, 2093f, 3150f }) Tone(b, 0, 0.75f, f, f, Wave.Sine, 0.13f, 0.001f, 0.1f, 0.22f);
                    Noise(b, 0, 0.05f, 0.3f, 0.0005f, 0.01f, 8000f, 6000f, 2000f, 65); break;
                case Sfx.Parry:
                    b = Buf(1.0f); foreach (var f in new[] { 1046f, 1568f, 2349f }) Tone(b, 0, 0.9f, f, f, Wave.Sine, 0.14f, 0.001f, 0.1f, 0.35f);
                    Bell(b, 0.05f, 2093f, 0.6f, 0.15f); break;
                case Sfx.KO:
                    b = Buf(1.0f); Tone(b, 0, 0.6f, 600f, 150f, Wave.Triangle, 0.3f, 0.005f, 0.2f); Kick(b, 0.55f, 0.6f, 0.7f); break;
                case Sfx.Ultimate:
                    b = Buf(1.6f);
                    foreach (var n in new[] { 50f, 57f, 62f, 66f }) Tone(b, 0, 1.2f, Midi(n), Midi(n + 0.3f), Wave.Saw, 0.08f, 0.15f, 0.4f, 0f, 5f, 0.004f);
                    Noise(b, 0, 1.0f, 0.3f, 0.3f, 0.5f, 500f, 4000f, 0f, 67);
                    Taiko(b, 1.0f, 0.8f); Bell(b, 1.0f, 196f, 0.6f, 0.4f); break;
                case Sfx.CrownGrab:
                    b = Buf(0.9f); for (int i = 0; i < 6; i++) Bell(b, i * 0.07f, Midi(79 + new[] { 0, 2, 4, 7, 9, 12 }[i]), 0.45f, 0.2f); break;
                case Sfx.CageHit:
                    b = Buf(0.4f); foreach (var f in new[] { 2600f, 3900f, 5200f }) Tone(b, 0, 0.35f, f, f, Wave.Sine, 0.08f, 0.001f, 0.08f, 0.1f);
                    Noise(b, 0, 0.05f, 0.25f, 0.0005f, 0.01f, 9000f, 7000f, 3000f, 69); break;
                case Sfx.CageBreak:
                    b = Buf(1.4f);
                    Noise(b, 0, 1.2f, 0.5f, 0.001f, 0.35f, 9000f, 3000f, 1500f, 71);
                    var rng = new System.Random(73);
                    for (int i = 0; i < 18; i++) { float f = 2000f + (float)rng.NextDouble() * 4000f; Tone(b, (float)rng.NextDouble() * 0.6f, 0.4f, f, f, Wave.Sine, 0.07f, 0.001f, 0.1f, 0.08f); }
                    break;
                case Sfx.Heal:
                    b = Buf(0.8f); foreach (var (t, n) in new[] { (0f, 72f), (0.1f, 76f), (0.2f, 79f), (0.3f, 84f) }) Bell(b, t, Midi(n), 0.45f, 0.18f); break;
                case Sfx.WarCry:
                    b = Buf(1.1f); Tone(b, 0, 1.0f, 196f, 262f, Wave.Saw, 0.2f, 0.08f, 0.3f, 0f, 5f, 0.01f); Tone(b, 0, 1.0f, 294f, 392f, Wave.Saw, 0.12f, 0.08f, 0.3f, 0f, 5f, 0.01f);
                    Taiko(b, 0, 0.6f); LowPass(b, 2000f); break;
                case Sfx.Charge:
                    b = Buf(0.6f); Noise(b, 0, 0.55f, 0.45f, 0.02f, 0.25f, 600f, 3000f, 100f, 75); Taiko(b, 0, 0.5f); break;

                case Sfx.Win:
                    b = Buf(2.2f);
                    foreach (var (t, n, d) in new[] { (0f, 72f, 0.2f), (0.18f, 76f, 0.2f), (0.36f, 79f, 0.2f), (0.54f, 84f, 1.2f) })
                    { Tone(b, t, d + 0.3f, Midi(n), Midi(n), Wave.Square, 0.15f, 0.003f, 0.2f, 0f, 5f, 0.004f); EPiano(b, t, Midi(n - 12), d + 0.5f, 0.2f); }
                    for (int i = 0; i < 4; i++) Bell(b, 0.6f + i * 0.08f, Midi(88 + i * 2), 0.8f, 0.12f);
                    Delay(b, 0.18f, 0.3f, 0.3f); break;
                case Sfx.Lose:
                    b = Buf(2.0f);
                    foreach (var (t, n) in new[] { (0f, 67f), (0.3f, 65f), (0.6f, 64f), (0.9f, 60f) }) { EPiano(b, t, Midi(n), 0.9f, 0.3f); EPiano(b, t, Midi(n - 12), 0.9f, 0.15f); }
                    Delay(b, 0.22f, 0.3f, 0.25f); break;
                default:
                    b = Buf(0.05f); break;
            }
            if (s != Sfx.Engine) Normalize(b, 0.8f);
            else Normalize(b, 0.6f);
            return b;
        }
    }
}

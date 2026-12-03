using UnityEngine;
using static CozyGame.Core.Synth;

namespace CozyGame.Core
{
    public enum MusicTrack { None, Lobby, Racing, Crown }

    /// <summary>
    /// The game's music, composed and rendered in code as seamless loops:
    ///   Lobby: a cozy lofi groove (78 bpm): electric-piano jazz chords, a round bass, a lazy
    ///     swung beat, a soft music-box melody and a little vinyl crackle.
    ///   Racing (Alpine Racing): upbeat chiptune-pop (148 bpm) in D: driving bass, arpeggios, a
    ///     catchy square-wave lead, four-on-the-floor drums.
    ///   Crown (Covet the Crown): a Japanese-flavoured theme (108 bpm) in the in scale: koto
    ///     plucks, taiko drums, a breathy shakuhachi-like flute over a low drone.
    /// </summary>
    public static class MusicGen
    {
        public static float[] Render(MusicTrack t) => t switch
        {
            MusicTrack.Lobby => Lobby(),
            MusicTrack.Racing => Racing(),
            MusicTrack.Crown => Crown(),
            _ => new float[SR],
        };

        // ---------------- lobby: lofi ----------------
        static float[] Lobby()
        {
            const float bpm = 78f; float beat = 60f / bpm; const int bars = 16;
            float len = bars * 4 * beat;
            var b = Buf(len + 4f);
            var melody = Buf(len + 4f);
            // Fmaj9, Em7, Am9, Am7 | Dm9, G13, Cmaj9, A7(b9-ish)
            int[][] chords =
            {
                new[] { 53, 57, 60, 64, 67 }, new[] { 52, 55, 59, 62 }, new[] { 57, 60, 64, 67, 71 }, new[] { 57, 60, 64, 67 },
                new[] { 50, 53, 57, 60, 64 }, new[] { 55, 59, 64, 65 }, new[] { 48, 52, 55, 59, 62 }, new[] { 57, 61, 64, 67 },
            };
            int[] roots = { 41, 40, 45, 45, 38, 43, 36, 45 };
            var rng = new System.Random(2024);
            int[] penta = { 72, 74, 76, 79, 81, 84, 86 };
            float swing = beat * 0.16f;
            for (int bar = 0; bar < bars; bar++)
            {
                float t = bar * 4 * beat;
                var ch = chords[bar % 8];
                // chords: on 1, and a softer re-strike on the "and" of 2
                foreach (var n in ch) EPiano(b, t + 0.01f * (n % 3), Midi(n), beat * 2.4f, 0.11f);
                foreach (var n in ch) EPiano(b, t + beat * 1.5f + swing, Midi(n), beat * 1.8f, 0.06f);
                if (bar % 2 == 1) foreach (var n in ch) EPiano(b, t + beat * 3.5f + swing, Midi(n), beat * 0.9f, 0.05f);
                // bass
                float r = Midi(roots[bar % 8]);
                Tone(b, t, beat * 1.7f, r, r, Wave.Sine, 0.32f, 0.01f, 0.1f, 0.9f);
                Tone(b, t, beat * 1.7f, r * 2f, r * 2f, Wave.Triangle, 0.06f, 0.01f, 0.1f, 0.5f);
                Tone(b, t + beat * 2.5f + swing, beat * 1.2f, r * 1.5f, r * 1.5f, Wave.Sine, 0.22f, 0.01f, 0.1f, 0.6f);
                // drums: kick 1 and the "and" of 2, brushed snare 2 and 4, swung hats
                Kick(b, t, 0.38f, 0.85f);
                Kick(b, t + beat * 1.5f + swing, 0.25f, 0.85f);
                if (bar % 4 == 3) Kick(b, t + beat * 3.5f + swing, 0.2f, 0.85f);
                Snare(b, t + beat, 0.18f, 0.9f, 11 + bar);
                Snare(b, t + beat * 3, 0.18f, 0.9f, 13 + bar);
                for (int h = 0; h < 8; h++) Hat(b, t + h * beat * 0.5f + (h % 2 == 1 ? swing : 0f), h % 2 == 0 ? 0.07f : 0.045f, false, 100 + bar * 8 + h);
                // melody: a few music-box notes per bar (more in the second half)
                if (bar >= 2)
                {
                    int notes = bar >= 8 ? 4 : 2;
                    for (int k = 0; k < notes; k++)
                    {
                        if (rng.NextDouble() < 0.25) continue;
                        float nt = t + (k * (4f / notes) + (float)rng.Next(0, 2) * 0.5f) * beat;
                        int n = penta[rng.Next(penta.Length)];
                        Pluck(melody, nt, Midi(n), beat * 2f, 0.22f, 0.998f, 0.35f, 300 + bar * 4 + k);
                        Bell(melody, nt, Midi(n), beat * 1.5f, 0.05f);
                    }
                }
            }
            Delay(melody, beat * 0.75f, 0.35f, 0.4f);
            Mix(b, melody, 1f);
            // vinyl crackle
            for (int i = 0; i < (int)(len * 14); i++)
            {
                float pt = (float)rng.NextDouble() * len;
                Noise(b, pt, 0.004f, 0.06f * (float)rng.NextDouble(), 0.0002f, 0.001f, 6000f, 4000f, 1500f, 500 + i);
            }
            Noise(b, 0, len, 0.01f, 0f, 0f, 3000f, 3000f, 400f, 9);
            LowPass(b, 4200f);
            var o = FoldLoop(b, (int)(len * SR));
            Normalize(o, 0.7f);
            return o;
        }

        // ---------------- Alpine Racing: chiptune pop ----------------
        static float[] Racing()
        {
            const float bpm = 148f; float beat = 60f / bpm; const int bars = 16;
            float len = bars * 4 * beat;
            var b = Buf(len + 2f);
            var lead = Buf(len + 2f);
            // D, A, Bm, G (I V vi IV), the second half with a lift: G, A, Bm, A
            int[][] chords = { new[] { 62, 66, 69 }, new[] { 57, 61, 64 }, new[] { 59, 62, 66 }, new[] { 55, 59, 62 } };
            int[][] chords2 = { new[] { 55, 59, 62 }, new[] { 57, 61, 64 }, new[] { 59, 62, 66 }, new[] { 57, 61, 64 } };
            int[] roots = { 38, 33, 35, 31 }, roots2 = { 31, 33, 35, 33 };
            // the hook: one bar each (16ths: note or -1)
            int[][] hook =
            {
                new[] { 74, -1, 74, 76, 78, -1, 76, 74, 76, -1, 73, -1, 69, -1, -1, -1 },
                new[] { 73, -1, 73, 74, 76, -1, 74, 73, 69, -1, 71, -1, 73, -1, -1, -1 },
                new[] { 71, -1, 71, 73, 74, -1, 73, 71, 78, -1, 76, -1, 74, -1, 73, -1 },
                new[] { 71, -1, 74, -1, 79, -1, 78, -1, 76, -1, 74, -1, 76, -1, -1, -1 },
            };
            float s16 = beat / 4f;
            for (int bar = 0; bar < bars; bar++)
            {
                float t = bar * 4 * beat;
                bool second = bar >= 8;
                var ch = (second ? chords2 : chords)[bar % 4];
                float r = Midi((second ? roots2 : roots)[bar % 4]);
                // bass: driving eighths with an octave bounce
                for (int e = 0; e < 8; e++)
                {
                    float f = e % 2 == 1 ? r * 2f : r;
                    Tone(b, t + e * beat * 0.5f, beat * 0.45f, f, f, Wave.Saw, 0.16f, 0.004f, 0.04f, 0.2f);
                }
                // arpeggio: 16ths over the chord, up an octave
                for (int s = 0; s < 16; s++)
                {
                    int n = ch[s % 3] + 12 + (s % 6 >= 3 ? 12 : 0);
                    Tone(b, t + s * s16, s16 * 0.9f, Midi(n), Midi(n), Wave.Square, 0.035f, 0.002f, 0.02f, 0.06f);
                }
                // pad: soft held chord
                foreach (var n in ch) Tone(b, t, beat * 4f, Midi(n), Midi(n), Wave.Triangle, 0.035f, 0.08f, 0.2f, 0f, 0f, 0f, 0.004f);
                // drums
                for (int k = 0; k < 4; k++) Kick(b, t + k * beat, 0.42f, 1.1f);
                Snare(b, t + beat, 0.28f, 0.2f, 21 + bar);
                Snare(b, t + beat * 3, 0.28f, 0.2f, 23 + bar);
                if (bar % 4 == 3) for (int k = 0; k < 4; k++) Snare(b, t + beat * 3 + k * s16, 0.15f, 0.3f, 40 + k);
                for (int h = 0; h < 8; h++) Hat(b, t + h * beat * 0.5f, h % 2 == 1 ? 0.12f : 0.06f, h % 2 == 1, 60 + h);
                // lead: the hook in the second half (and its first bar as a teaser in bar 7)
                if (second || bar == 7)
                {
                    var line = hook[bar % 4];
                    for (int s = 0; s < 16; s++)
                    {
                        if (line[s] < 0) continue;
                        int len16 = 1;
                        while (s + len16 < 16 && line[s + len16] < 0 && len16 < 4) len16++;
                        Tone(lead, t + s * s16, s16 * len16 * 0.95f, Midi(line[s]), Midi(line[s]), Wave.Square, 0.11f, 0.003f, 0.03f, 0f, 6f, 0.006f);
                    }
                }
            }
            Delay(lead, beat * 0.75f, 0.25f, 0.3f);
            Mix(b, lead, 1f);
            LowPass(b, 7000f);
            var o = FoldLoop(b, (int)(len * SR));
            Normalize(o, 0.72f);
            return o;
        }

        // ---------------- Covet the Crown: koto, taiko, flute ----------------
        static float[] Crown()
        {
            const float bpm = 108f; float beat = 60f / bpm; const int bars = 16;
            float len = bars * 4 * beat;
            var b = Buf(len + 4f);
            var flute = Buf(len + 4f);
            // the in scale on D: D Eb G A Bb
            int[] scale = { 50, 51, 55, 57, 58, 62, 63, 67, 69, 70, 74 };
            var rng = new System.Random(77);
            for (int bar = 0; bar < bars; bar++)
            {
                float t = bar * 4 * beat;
                // drone
                if (bar % 2 == 0) Tone(b, t, beat * 8f, Midi(38), Midi(38), Wave.Triangle, 0.07f, 0.4f, 0.6f, 0f, 0.3f, 0.002f);
                // koto: a rolling pattern of 8ths, rising then falling, varied per bar
                int baseIdx = bar % 4 == 2 ? 2 : bar % 4 == 3 ? 1 : 0;
                int[] pat = { 0, 2, 4, 5, 4, 2, 3, 2 };
                for (int e = 0; e < 8; e++)
                {
                    int n = scale[Mathf.Min(scale.Length - 1, baseIdx + pat[e] + (bar >= 8 && e == 3 ? 2 : 0))] + 12;
                    Pluck(b, t + e * beat * 0.5f, Midi(n), beat * 1.6f, e == 0 ? 0.3f : 0.2f, 0.9965f, 0.85f, 1000 + bar * 8 + e);
                }
                // taiko: DON . ka DON | . ka DON DON
                Taiko(b, t, 0.55f);
                Taiko(b, t + beat * 1.5f, 0.25f, true);
                Taiko(b, t + beat * 2f, 0.4f);
                Taiko(b, t + beat * 3f, 0.25f, true);
                if (bar % 2 == 1) { Taiko(b, t + beat * 3.5f, 0.35f); Taiko(b, t + beat * 3.75f, 0.3f); }
                // flute: long breathy notes with slides, in bars 4-7 and 12-15
                if (bar % 8 >= 4)
                {
                    int phraseNotes = 2;
                    for (int k = 0; k < phraseNotes; k++)
                    {
                        int n = scale[5 + rng.Next(0, 5)] + 12;
                        float nt = t + k * beat * 2f;
                        float d = beat * (k == phraseNotes - 1 ? 2.2f : 1.9f);
                        Tone(flute, nt, d, Midi(n - 0.6f), Midi(n), Wave.Sine, 0.16f, 0.12f, 0.3f, 0f, 5.2f, 0.012f);
                        Tone(flute, nt, d, Midi(n + 12), Midi(n + 12), Wave.Sine, 0.025f, 0.15f, 0.3f, 0f, 5.2f, 0.012f);
                        Noise(flute, nt, d, 0.03f, 0.1f, 0f, 2500f, 1800f, 800f, 2000 + bar * 4 + k);
                    }
                }
            }
            Delay(flute, beat * 0.75f, 0.4f, 0.45f);
            Mix(b, flute, 1f);
            LowPass(b, 6000f);
            var o = FoldLoop(b, (int)(len * SR));
            Normalize(o, 0.72f);
            return o;
        }
    }
}

using System;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// A tiny software synthesizer: every sound and every piece of music in the game is rendered
    /// from code into sample buffers (mono, 22.05 kHz). Oscillators with pitch glides and vibrato,
    /// filtered noise, plucked strings (Karplus-Strong), bells, drums (kick, snare, hat, taiko),
    /// a soft delay and a low-pass. Pure math on float arrays, so it also runs off the main thread.
    /// </summary>
    public static class Synth
    {
        public const int SR = 22050;
        public enum Wave { Sine, Square, Triangle, Saw }

        public static float[] Buf(float seconds) => new float[Mathf.Max(1, (int)(seconds * SR))];

        public static float Midi(float note) => 440f * Mathf.Pow(2f, (note - 69f) / 12f);

        static float Osc(Wave w, double phase)
        {
            double p = phase - Math.Floor(phase);
            switch (w)
            {
                case Wave.Sine: return (float)Math.Sin(p * Math.PI * 2.0);
                case Wave.Square: return p < 0.5 ? 0.8f : -0.8f;
                case Wave.Triangle: return (float)(p < 0.5 ? p * 4.0 - 1.0 : 3.0 - p * 4.0);
                default: return (float)(p * 2.0 - 1.0);
            }
        }

        static void Add(float[] b, int i, float v) { if (i >= 0 && i < b.Length) b[i] += v; }

        /// <summary>
        /// A tone from <paramref name="t0"/> for <paramref name="dur"/> seconds, gliding from f0 to f1 Hz.
        /// Envelope: linear attack, then (if <paramref name="decay"/> &gt; 0) an exponential fall, and a
        /// linear release over the last <paramref name="release"/> seconds.
        /// </summary>
        public static void Tone(float[] b, float t0, float dur, float f0, float f1, Wave w, float vol,
            float attack = 0.005f, float release = 0.05f, float decay = 0f, float vibHz = 0f, float vibDepth = 0f, float detune = 0f)
        {
            int s0 = (int)(t0 * SR), n = (int)(dur * SR);
            double ph = 0, ph2 = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float f = f0 * Mathf.Pow(f1 / Mathf.Max(1f, f0), k);
                if (vibDepth > 0f) f *= 1f + vibDepth * Mathf.Sin(t * vibHz * 6.2832f);
                ph += f / SR;
                float v = Osc(w, ph);
                if (detune != 0f) { ph2 += f * (1f + detune) / SR; v = (v + Osc(w, ph2)) * 0.5f; }
                float env = attack > 0f ? Mathf.Min(1f, t / attack) : 1f;
                if (decay > 0f) env *= Mathf.Exp(-t / decay);
                float rel = dur - t;
                if (release > 0f && rel < release) env *= rel / release;
                Add(b, s0 + i, v * env * vol);
            }
        }

        /// <summary>Noise through a low-pass whose cutoff sweeps lp0 -> lp1 Hz (and an optional high-pass).</summary>
        public static void Noise(float[] b, float t0, float dur, float vol, float attack, float decay, float lp0, float lp1, float hp = 0f, int seed = 1)
        {
            var rng = new System.Random(seed);
            int s0 = (int)(t0 * SR), n = (int)(dur * SR);
            float lp = 0f, hpState = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float cut = Mathf.Lerp(lp0, lp1, k);
                float a = 1f - Mathf.Exp(-6.2832f * cut / SR);
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += a * (x - lp);
                float y = lp;
                if (hp > 0f)
                {
                    float ah = Mathf.Exp(-6.2832f * hp / SR);
                    hpState = ah * (hpState + y - prev);
                    prev = y;
                    y = hpState;
                }
                float env = attack > 0f ? Mathf.Min(1f, t / attack) : 1f;
                if (decay > 0f) env *= Mathf.Exp(-t / decay);
                float rel = dur - t;
                if (rel < 0.02f) env *= rel / 0.02f;
                Add(b, s0 + i, y * env * vol * 2.2f);
            }
        }

        /// <summary>A plucked string (Karplus-Strong): koto, guitar-ish, music box.</summary>
        public static void Pluck(float[] b, float t0, float freq, float dur, float vol, float damping = 0.996f, float brightness = 0.5f, int seed = 3)
        {
            var rng = new System.Random(seed);
            int period = Mathf.Max(2, Mathf.RoundToInt(SR / freq));
            var line = new float[period];
            for (int i = 0; i < period; i++) line[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            // soften the attack for darker tones
            for (int pass = 0; pass < (int)((1f - brightness) * 4f); pass++)
                for (int i = 1; i < period; i++) line[i] = (line[i] + line[i - 1]) * 0.5f;
            int s0 = (int)(t0 * SR), n = (int)(dur * SR), idx = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (idx + 1) % period;
                float v = line[idx];
                line[idx] = (line[idx] + line[j]) * 0.5f * damping;
                idx = j;
                float rel = (n - i) / (float)SR;
                Add(b, s0 + i, v * vol * (rel < 0.05f ? rel / 0.05f : 1f));
            }
        }

        /// <summary>A bell or chime: inharmonic partials that ring out.</summary>
        public static void Bell(float[] b, float t0, float freq, float dur, float vol)
        {
            float[] ratios = { 1f, 2.0f, 2.76f, 4.07f, 5.4f };
            float[] amps = { 1f, 0.5f, 0.35f, 0.18f, 0.12f };
            for (int p = 0; p < ratios.Length; p++)
                Tone(b, t0, dur, freq * ratios[p], freq * ratios[p], Wave.Sine, vol * amps[p], 0.002f, 0.05f, dur / (1.5f + p * 1.2f));
        }

        /// <summary>An electric-piano note: a warm sine with a little bell on the attack.</summary>
        public static void EPiano(float[] b, float t0, float freq, float dur, float vol)
        {
            Tone(b, t0, dur, freq, freq, Wave.Sine, vol, 0.004f, 0.08f, 1.1f, 4.5f, 0.0015f);
            Tone(b, t0, dur * 0.6f, freq * 2f, freq * 2f, Wave.Sine, vol * 0.25f, 0.002f, 0.05f, 0.35f);
            Tone(b, t0, 0.25f, freq * 4f, freq * 4f, Wave.Sine, vol * 0.08f, 0.001f, 0.05f, 0.06f);
        }

        public static void Kick(float[] b, float t0, float vol, float punch = 1f)
        {
            Tone(b, t0, 0.35f, 140f * punch, 42f, Wave.Sine, vol, 0.001f, 0.05f, 0.12f);
            Noise(b, t0, 0.02f, vol * 0.3f, 0.0005f, 0.006f, 4000f, 1500f, 0f, 7);
        }

        public static void Snare(float[] b, float t0, float vol, float soft = 0f, int seed = 11)
        {
            Noise(b, t0, 0.22f, vol * 0.8f, 0.001f, 0.06f, Mathf.Lerp(7000f, 2500f, soft), 2000f, 300f, seed);
            Tone(b, t0, 0.1f, 220f, 160f, Wave.Triangle, vol * 0.4f * (1f - soft), 0.001f, 0.03f, 0.04f);
        }

        public static void Hat(float[] b, float t0, float vol, bool open = false, int seed = 5)
            => Noise(b, t0, open ? 0.25f : 0.06f, vol * 0.5f, 0.0005f, open ? 0.08f : 0.015f, 9000f, 9000f, 5000f, seed);

        /// <summary>A taiko drum: a deep, pitched thump with a skin slap.</summary>
        public static void Taiko(float[] b, float t0, float vol, bool rim = false)
        {
            if (rim)
            {
                Noise(b, t0, 0.06f, vol * 0.6f, 0.0005f, 0.015f, 5000f, 3000f, 1200f, 17);
                Tone(b, t0, 0.05f, 900f, 700f, Wave.Triangle, vol * 0.3f, 0.0005f, 0.02f, 0.015f);
                return;
            }
            Tone(b, t0, 0.7f, 110f, 62f, Wave.Sine, vol, 0.002f, 0.1f, 0.22f);
            Tone(b, t0, 0.4f, 180f, 120f, Wave.Triangle, vol * 0.25f, 0.002f, 0.05f, 0.1f);
            Noise(b, t0, 0.08f, vol * 0.35f, 0.001f, 0.02f, 1800f, 600f, 0f, 19);
        }

        /// <summary>Echoes: adds delayed, fading copies (in place).</summary>
        public static void Delay(float[] b, float seconds, float feedback, float mix)
        {
            int d = (int)(seconds * SR);
            if (d <= 0) return;
            var wet = new float[b.Length];
            for (int i = d; i < b.Length; i++) wet[i] = (b[i - d] + wet[i - d] * feedback);
            for (int i = 0; i < b.Length; i++) b[i] += wet[i] * mix;
        }

        /// <summary>A gentle one-pole low-pass over the whole buffer (in place).</summary>
        public static void LowPass(float[] b, float cutoff)
        {
            float a = 1f - Mathf.Exp(-6.2832f * cutoff / SR), y = 0f;
            for (int i = 0; i < b.Length; i++) { y += a * (b[i] - y); b[i] = y; }
        }

        /// <summary>Mix <paramref name="src"/> into <paramref name="dst"/> with a gain.</summary>
        public static void Mix(float[] dst, float[] src, float gain)
        {
            int n = Mathf.Min(dst.Length, src.Length);
            for (int i = 0; i < n; i++) dst[i] += src[i] * gain;
        }

        /// <summary>Scale so the loudest sample sits at <paramref name="peak"/>, with a soft clip on top.</summary>
        public static void Normalize(float[] b, float peak = 0.85f)
        {
            float m = 0.0001f;
            foreach (var v in b) m = Mathf.Max(m, Mathf.Abs(v));
            float k = peak / m;
            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * k * 1.1f) / (float)Math.Tanh(1.1f) * peak;
        }

        /// <summary>A loop rendered with a tail: fold everything past <paramref name="loopSamples"/> back onto the start.</summary>
        public static float[] FoldLoop(float[] b, int loopSamples)
        {
            var o = new float[loopSamples];
            for (int i = 0; i < b.Length; i++) o[i % loopSamples] += b[i];
            return o;
        }

        /// <summary>Make a Unity clip (main thread only).</summary>
        public static AudioClip Clip(string name, float[] data)
        {
            var c = AudioClip.Create(name, data.Length, 1, SR, false);
            c.SetData(data, 0);
            return c;
        }
    }
}

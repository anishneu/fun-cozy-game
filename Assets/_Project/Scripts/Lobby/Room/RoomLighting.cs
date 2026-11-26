using System;
using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The lofi mood of the drawing room: a painted "darkness" layer over the whole room with soft
    /// pools of light cut out around every lamp, the TV, the window and the fairy lights, plus warm
    /// glows on top. How dark it gets follows the time of day (warm late afternoon, golden dusk,
    /// deep blue night) and the weather (rain makes it moodier).
    /// Time of day follows the real clock; "-cozyEvening 0..1" on the command line pins it (tests).
    /// </summary>
    public sealed class RoomLighting : MonoBehaviour
    {
        public struct LightSource
        {
            public Vector3 Position;
            public float Radius, Strength;
            public Color Glow;
            public float GlowSize;
            public bool Flicker;
        }

        /// <summary>0 = day, ~0.6 = dusk, 1 = night. The lobby never goes below a warm afternoon.</summary>
        public float Evening { get; private set; } = 0.6f;
        public float Rain;

        static float? _pinned;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _pinned = null;

        /// <summary>Pin the time of day (0..1), or null to follow the clock.</summary>
        public static void Pin(float? evening) => _pinned = evening;

        SpriteRenderer _dark;
        bool _multiply, _additive;
        MaterialPropertyBlock _block;
        static readonly int TintId = Shader.PropertyToID("_Tint");

        /// <summary>Custom sprite shaders read their color from _Tint (sprite colors don't reach them as vertex color).</summary>
        void Tint(SpriteRenderer r, Color c, bool custom)
        {
            if (!custom) { r.color = c; return; }
            _block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_block);
            _block.SetColor(TintId, c);
            r.SetPropertyBlock(_block);
        }

        static Material _multiplyMat, _additiveMat;
        static Material Mat(ref Material cache, string shader)
        {
            if (cache != null) return cache;
            var sh = Resources.Load<Shader>("Shaders/" + shader);
            if (sh == null || !sh.isSupported) return null;
            cache = new Material(sh) { name = shader };
            return cache;
        }
        readonly List<(SpriteRenderer r, LightSource l, float phase)> _glows = new();

        public static RoomLighting Build(Transform parent, IReadOnlyList<LightSource> lights)
        {
            var go = new GameObject("RoomLighting");
            go.transform.SetParent(parent, false);
            var rl = go.AddComponent<RoomLighting>();
            rl.Create(lights);
            return rl;
        }

        void Create(IReadOnlyList<LightSource> lights)
        {
            ReadPinFromCommandLine();
            // The darkness layer lies in the camera's image plane (camera tilt 22 degrees), so a light's
            // pool lands exactly where the light appears on screen.
            var rot = Quaternion.Euler(22f, 0f, 0f);
            var center = new Vector3(0f, 1.3f, 1.0f);
            const float width = 18f, height = 10f, ppu = 16f;
            int w = Mathf.RoundToInt(width * ppu), h = Mathf.RoundToInt(height * ppu);

            var go = new GameObject("Darkness");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(center - rot * Vector3.forward * 8f, rot);

            var local = new List<(Vector2 p, float r, float s)>();
            foreach (var l in lights)
            {
                var lp = go.transform.InverseTransformPoint(l.Position);
                local.Add((new Vector2(lp.x * ppu + w / 2f, lp.y * ppu + h / 2f), l.Radius * ppu, l.Strength));
            }

            var p = new Painter(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float lit = 0f;
                    foreach (var (lp, r, s) in local)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), lp) / r;
                        if (d < 1f) lit += s * (1f - d) * (1f - d);
                    }
                    // Corners and the near floor sink into shadow (a painterly vignette).
                    float ex = Mathf.Abs(x / (float)w - 0.5f) * 2f, ey = y / (float)h;
                    float vignette = Mathf.Clamp01((ex - 0.55f) * 1.4f) * 0.5f + Mathf.Clamp01((0.25f - ey) * 2.4f) * 0.35f;
                    // Contrasty falloff: lit areas clear completely (keeping their warm, saturated
                    // colors) and only real shadow takes the tint, instead of a half-tint everywhere.
                    float a = Mathf.Clamp01(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.9f, 1f - lit)) + vignette);
                    p.Blend(x, y, Color.white, a);
                }
            _dark = go.AddComponent<SpriteRenderer>();
            _dark.sprite = p.ToSprite(new Vector2(0.5f, 0.5f), ppu);
            _dark.sortingOrder = 250;
            // True multiply keeps colors rich (an alpha overlay would just fog them); falls back if unavailable.
            var mul = Mat(ref _multiplyMat, "CozySpriteMultiply");
            if (mul != null) { _dark.sharedMaterial = mul; _multiply = true; }
            var add = Mat(ref _additiveMat, "CozySpriteAdditive");

            // Warm glows over the darkness for the light sources themselves.
            int i = 0;
            foreach (var l in lights)
            {
                if (l.GlowSize <= 0f) continue;
                var g = new GameObject("Glow");
                g.transform.SetParent(transform, false);
                g.transform.SetPositionAndRotation(l.Position, rot);
                g.transform.localScale = Vector3.one * l.GlowSize;
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteKit.SoftCircle;
                sr.sortingOrder = 260;
                if (add != null) { sr.sharedMaterial = add; _additive = true; }
                _glows.Add((sr, l, i++ * 1.7f));
            }
        }

        static void ReadPinFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-cozyEvening" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    _pinned = Mathf.Clamp01(v);
        }

        /// <summary>Evening amount from the local clock: warm afternoon by day, dusk 17-19h, night after.</summary>
        public static float FromClock(DateTime now)
        {
            float hour = now.Hour + now.Minute / 60f;
            float night;
            if (hour >= 8f && hour < 16.5f) night = 0f;
            else if (hour >= 16.5f && hour < 20f) night = Mathf.InverseLerp(16.5f, 20f, hour);
            else if (hour >= 6f && hour < 8f) night = 1f - Mathf.InverseLerp(6f, 8f, hour);
            else night = 1f;
            return Mathf.Lerp(0.3f, 1f, night);
        }

        void Update()
        {
            float target = _pinned ?? FromClock(DateTime.Now);
            Evening = Mathf.MoveTowards(Evening, target, Time.deltaTime * 0.05f);
            if (Time.timeSinceLevelLoad < 0.5f) Evening = target;

            float ev = Evening;
            // Day: soft warm shade. Dusk: rosy violet. Night: deep blue.
            var dusk = new Color(0.32f, 0.16f, 0.3f);
            var night = new Color(0.06f, 0.06f, 0.2f);
            var day = new Color(0.4f, 0.24f, 0.22f);
            var tint = ev < 0.6f ? Color.Lerp(day, dusk, Mathf.InverseLerp(0.3f, 0.6f, ev)) : Color.Lerp(dusk, night, Mathf.InverseLerp(0.6f, 1f, ev));
            float alpha = Mathf.Lerp(0.22f, 0.62f, Mathf.InverseLerp(0.3f, 1f, ev)) + Rain * 0.08f;
            if (_dark != null)
            {
                if (_multiply)
                {
                    // Multiply tint: warm amber by day, rosy violet at dusk, deep blue at night.
                    var mDay = new Color(0.96f, 0.84f, 0.74f);
                    var mDusk = new Color(0.58f, 0.44f, 0.72f);
                    var mNight = new Color(0.26f, 0.26f, 0.58f);
                    var m = ev < 0.6f ? Color.Lerp(mDay, mDusk, Mathf.InverseLerp(0.3f, 0.6f, ev)) : Color.Lerp(mDusk, mNight, Mathf.InverseLerp(0.6f, 1f, ev));
                    Tint(_dark, new Color(m.r, m.g, m.b, Mathf.Clamp01(Mathf.Lerp(0.55f, 0.85f, Mathf.InverseLerp(0.3f, 1f, ev)) + Rain * 0.1f)), true);
                }
                else _dark.color = new Color(tint.r, tint.g, tint.b, alpha);
            }

            float lampOn = Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.3f, 0.9f, ev));
            foreach (var (r, l, phase) in _glows)
            {
                if (r == null) continue;
                float flicker = l.Flicker ? 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 3f, phase) : 1f;
                var c = l.Glow;
                // Additive light is much stronger than an alpha overlay, so it gets a gentler strength.
                Tint(r, new Color(c.r, c.g, c.b, c.a * lampOn * flicker * (_additive ? 0.32f : 1f)), _additive);
            }
        }
    }
}

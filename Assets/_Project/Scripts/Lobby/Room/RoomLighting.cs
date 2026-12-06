using System;
using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The mood of the lobby: a multiply "shade" over the room, with pools of light cut out around
    /// the light sources and warm glows on top.
    ///   Day (7:00-17:00 on the real clock): the lamps are off and daylight comes through the window.
    ///     Sunny is bright and warm; cloudy, snowy and windy are softer; rain is grey and moody.
    ///   Evening (17:00-19:30) and dawn (5:30-7:00): golden-rosy light, and the lamps come on.
    ///   Night: with the floor lamp on, the whole room is warmly lit (a light, golden shade, brightest
    ///     around the lamp); with it off, a calm, dimmer blue that's still easy to see in, with the TV
    ///     and the coffee machine glowing. Gloomy weather deepens the shade a little.
    ///   The lamp works by day too: a little warmer and brighter.
    /// "-cozyEvening 0..1" on the command line pins the time of day (tests).
    /// </summary>
    public sealed class RoomLighting : MonoBehaviour
    {
        public enum Kind { Always, Lamp, Daylight }

        public struct LightSource
        {
            public Vector3 Position;
            public float Radius, Strength;
            public Color Glow;
            public float GlowSize;
            public bool Flicker;
            public Kind Type;
        }

        /// <summary>0.3 = day, ~0.6 = dusk, 1 = night.</summary>
        public float Evening { get; private set; } = 0.6f;
        /// <summary>From the weather: rain (0..1), overall gloom (0..1) and direct sun (0..1).</summary>
        public float Rain, Gloom, Sun = 1f;
        /// <summary>How much the lamps are on (0 by day, 1 after dark).</summary>
        public float LampsOn { get; private set; }

        static float? _pinned;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _pinned = null;

        /// <summary>Pin the time of day (0..1), or null to follow the clock.</summary>
        public static void Pin(float? evening) => _pinned = evening;

        // four shades: lamp light on / off x daylight on / off, blended by how much of each there is
        readonly SpriteRenderer[,] _shades = new SpriteRenderer[2, 2];

        /// <summary>The player's lamp switch: null follows the time of day, true / false forces it.
        /// It holds until the next sunrise or sunset, then the lamp goes back to automatic.</summary>
        public bool? LampOverride { get; private set; }
        bool _autoWasOn;
        /// <summary>Whether the lamp is (or is turning) on.</summary>
        public bool LampIsOn => (LampOverride ?? _autoWasOn);
        public void SetLamp(bool on) => LampOverride = on;
        bool _multiply, _additive, _snap;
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
        // over the painted lampshade (it's drawn lit): darkens it while the lamp is off
        readonly List<SpriteRenderer> _shadeOff = new();

        public static RoomLighting Build(Transform parent, IReadOnlyList<LightSource> lights)
        {
            var go = new GameObject("RoomLighting");
            go.transform.SetParent(parent, false);
            var rl = go.AddComponent<RoomLighting>();
            rl.Create(lights);
            return rl;
        }

        /// <summary>Settle the time of day and the lamps at once (screenshots).</summary>
        public void Snap() => _snap = true;

        /// <summary>A shade layer in the camera's image plane: a soft vignette, minus the pools of the chosen lights.</summary>
        SpriteRenderer Shade(string name, IReadOnlyList<LightSource> lights, Func<LightSource, bool> include, int order)
        {
            var rot = Quaternion.Euler(22f, 0f, 0f);
            var center = new Vector3(0f, 1.3f, 1.0f);
            const float width = 18f, height = 10f, ppu = 16f;
            int w = Mathf.RoundToInt(width * ppu), h = Mathf.RoundToInt(height * ppu);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(center - rot * Vector3.forward * 8f, rot);
            var local = new List<(Vector2 p, float r, float s)>();
            foreach (var l in lights)
            {
                if (!include(l)) continue;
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
                    // the far corners and the near floor sink a little into shadow (a soft vignette)
                    float ex = Mathf.Abs(x / (float)w - 0.5f) * 2f, ey = y / (float)h;
                    float vignette = Mathf.Clamp01((ex - 0.6f) * 1.2f) * 0.35f + Mathf.Clamp01((0.22f - ey) * 2.2f) * 0.25f;
                    float a = Mathf.Clamp01(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.9f, 1f - lit)) * 0.85f + 0.15f + vignette);
                    p.Blend(x, y, Color.white, a);
                }
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = p.ToSprite(new Vector2(0.5f, 0.5f), ppu);
            sr.sortingOrder = order;
            // true multiply keeps colors rich (an alpha overlay would just fog them); falls back if unavailable
            var mul = Mat(ref _multiplyMat, "CozySpriteMultiply");
            if (mul != null) { sr.sharedMaterial = mul; _multiply = true; }
            return sr;
        }

        /// <summary>The scene's color grading (its color filter tints the picture too).</summary>
        public CozyLookHandle Look;

        static readonly int CharLightId = Shader.PropertyToID("_CozyCharLight");
        static Material _charMat;

        /// <summary>How much of the light's hue the people shed (1 = all of it): they keep the colors picked
        /// for them (silver hair stays silver under the lamp) but still darken and brighten with the room,
        /// with a trace of its warmth or chill left so they sit in it.</summary>
        const float KeepColors = 0.8f;

        void OnDestroy()
        {
            CharacterVisual.SceneMaterial = null;
            Shader.SetGlobalVector(CharLightId, Vector4.zero);
        }

        /// <summary>
        /// The color that takes the room's tint back off the people: the shade's multiply (at a typical
        /// spot in the room, half its full strength) times the color filter, then per channel how far
        /// that is from a grey of the same brightness.
        /// </summary>
        void UpdateCharacterLight(Color shade, float strength)
        {
            if (_charMat == null) return;
            const float typical = 0.5f;
            var m = Color.Lerp(Color.white, shade, strength * typical);
            var f = Look != null ? Look.Filter : Color.white;
            var tint = new Vector3(m.r * f.r, m.g * f.g, m.b * f.b);
            float lum = 0.3f * tint.x + 0.59f * tint.y + 0.11f * tint.z;
            Vector4 k = Vector4.one;
            for (int i = 0; i < 3; i++)
                k[i] = Mathf.Lerp(tint[i], lum, KeepColors) / Mathf.Max(0.05f, tint[i]);
            Shader.SetGlobalVector(CharLightId, k);
        }

        void Create(IReadOnlyList<LightSource> lights)
        {
            // The people draw with a shader that can take the room's tint back off them.
            if (_charMat == null)
            {
                var sh = Resources.Load<Shader>("Shaders/CozyCharacterSprite");
                if (sh != null && sh.isSupported) _charMat = new Material(sh) { name = "CozyCharacterSprite" };
            }
            CharacterVisual.SceneMaterial = _charMat;
            if (_pinned == null) RoomPrefs.ApplyTime();   // the player's chosen time of day (Settings > Room)
            ReadPinFromCommandLine();
            // Every mix of lamp light and daylight (the TV and the coffee machine always glow).
            for (int lamp = 0; lamp < 2; lamp++)
                for (int day = 0; day < 2; day++)
                {
                    bool withLamp = lamp == 1, withDay = day == 1;
                    _shades[lamp, day] = Shade("Shade" + lamp + day, lights,
                        l => l.Type == Kind.Always || (l.Type == Kind.Lamp && withLamp) || (l.Type == Kind.Daylight && withDay), 250 + lamp * 2 + day);
                }
            var add = Mat(ref _additiveMat, "CozySpriteAdditive");
            var rot = Quaternion.Euler(22f, 0f, 0f);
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
                if (l.Type == Kind.Lamp)
                {
                    var off = new GameObject("LampshadeOff");
                    off.transform.SetParent(transform, false);
                    off.transform.SetPositionAndRotation(l.Position + rot * new Vector3(0f, -0.05f, 0f), rot);
                    off.transform.localScale = new Vector3(1.15f, 1.0f, 1f);
                    var osr = off.AddComponent<SpriteRenderer>();
                    osr.sprite = SpriteKit.SoftCircle;
                    osr.sortingOrder = 249;
                    var mul = Mat(ref _multiplyMat, "CozySpriteMultiply");
                    if (mul != null) osr.sharedMaterial = mul;
                    _shadeOff.Add(osr);
                }
            }
        }

        static void ReadPinFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-cozyEvening" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    _pinned = Mathf.Clamp01(v);
        }

        /// <summary>Time of day from the local clock: 0.3 by day (7-17h), dusk 17-19:30h, night after, dawn 5:30-7h.</summary>
        public static float FromClock(DateTime now)
        {
            float hour = now.Hour + now.Minute / 60f;
            float night;
            if (hour >= 7f && hour < 17f) night = 0f;
            else if (hour >= 17f && hour < 19.5f) night = Mathf.InverseLerp(17f, 19.5f, hour);
            else if (hour >= 5.5f && hour < 7f) night = 1f - Mathf.InverseLerp(5.5f, 7f, hour);
            else night = 1f;
            return Mathf.Lerp(0.3f, 1f, night);
        }

        void Update()
        {
            float target = _pinned ?? FromClock(DateTime.Now);
            Evening = Mathf.MoveTowards(Evening, target, Time.deltaTime * 0.05f);
            if (Time.timeSinceLevelLoad < 0.5f || _snap) Evening = target;

            float ev = Evening;
            float dusk = Mathf.InverseLerp(0.3f, 0.6f, ev);    // 0 day .. 1 golden hour
            float night = Mathf.InverseLerp(0.6f, 1f, ev);      // 0 dusk .. 1 night
            // the lamps come on through the evening and stay on after dark (off by day)
            float autoLamp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.7f, ev));
            bool autoOn = autoLamp > 0.5f;
            if (autoOn != _autoWasOn) { _autoWasOn = autoOn; LampOverride = null; }   // sunrise / sunset resets the switch
            float lampTarget = LampOverride.HasValue ? (LampOverride.Value ? 1f : 0f) : autoLamp;
            LampsOn = _snap || Time.timeSinceLevelLoad < 0.5f ? lampTarget : Mathf.MoveTowards(LampsOn, lampTarget, Time.deltaTime * (LampOverride.HasValue ? 3f : 0.5f));
            _snap = false;

            float gloom = Mathf.Clamp01(Gloom);
            float lamp01 = Mathf.Clamp01(LampsOn);
            // The lamp is the room's main light: switching it changes the whole room at any time of day.
            // (The shade multiplies the room by its color, so a lamp-off color is clearly darker and
            // cooler, a lamp-on color light and warm.)
            // lamp OFF: day a dim, cool room lit only by the window; dusk dusky rose; night a blue dark
            var dayOffC = Color.Lerp(new Color(0.66f, 0.66f, 0.7f), new Color(0.58f, 0.62f, 0.74f), gloom);
            float dayOffS = Mathf.Lerp(0.55f, 0.65f, gloom);
            var duskOffC = new Color(0.72f, 0.52f, 0.52f);
            const float duskOffS = 0.66f;
            var nightOffC = new Color(0.36f, 0.4f, 0.64f);
            float nightOffS = 0.78f + gloom * 0.04f;
            // lamp ON: a warm, well lit room (a touch golden at dusk and night)
            var dayOnC = Color.Lerp(new Color(1f, 0.92f, 0.8f), new Color(0.86f, 0.86f, 0.9f), gloom * 0.6f);
            float dayOnS = Mathf.Lerp(0.18f, 0.35f, gloom);
            var duskOnC = new Color(1f, 0.8f, 0.62f);
            const float duskOnS = 0.38f;
            var nightOnC = new Color(1f, 0.82f, 0.6f);
            float nightOnS = 0.42f + gloom * 0.04f;

            var offC = Color.Lerp(Color.Lerp(dayOffC, duskOffC, dusk), nightOffC, night);
            float offS = Mathf.Lerp(Mathf.Lerp(dayOffS, duskOffS, dusk), nightOffS, night);
            var onC = Color.Lerp(Color.Lerp(dayOnC, duskOnC, dusk), nightOnC, night);
            float onS = Mathf.Lerp(Mathf.Lerp(dayOnS, duskOnS, dusk), nightOnS, night);
            var c = Color.Lerp(offC, onC, lamp01);
            float strength = Mathf.Lerp(offS, onS, lamp01);
            float daylight = 1f - night;
            UpdateCharacterLight(c, strength);
            for (int lamp = 0; lamp < 2; lamp++)
                for (int day = 0; day < 2; day++)
                {
                    float wgt = (lamp == 1 ? LampsOn : 1f - LampsOn) * (day == 1 ? daylight : 1f - daylight);
                    var sr = _shades[lamp, day];
                    if (_multiply) Tint(sr, new Color(c.r, c.g, c.b, strength * wgt), true);
                    else sr.color = new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.4f, strength * 0.4f * wgt);
                }

            foreach (var (r, l, phase) in _glows)
            {
                if (r == null) continue;
                float on = l.Type == Kind.Lamp ? LampsOn
                    : l.Type == Kind.Daylight ? (1f - night) * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(Sun))
                    : Mathf.Lerp(0.5f, 1f, Mathf.Max(night, gloom));
                float flicker = l.Flicker ? 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 3f, phase) : 1f;
                var gc = l.Glow;
                Tint(r, new Color(gc.r, gc.g, gc.b, gc.a * on * flicker * (_additive ? (l.Type == Kind.Lamp ? Mathf.Lerp(0.7f, 0.55f, night) : 0.36f) : 1f)), _additive);
            }
            foreach (var osr in _shadeOff)
            {
                if (osr == null) continue;
                var dark = new Color(0.36f, 0.32f, 0.34f, 0.8f * (1f - LampsOn));
                if (_multiply) Tint(osr, dark, true);
                else osr.color = new Color(0f, 0f, 0f, 0.4f * (1f - LampsOn));
            }
        }
    }
}

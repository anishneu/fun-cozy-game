using System;
using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Lobby
{
    public enum Weather { Sunny, Rainy, Snowy, Windy }

    /// <summary>
    /// The daytime world outside the window and front door, with weather you can read at a glance:
    ///   Sunny: blue sky, sun and rays, a few white clouds, birds, a warm sunbeam on the floor.
    ///   Rainy: grey overcast sky, heavy dark clouds, misty haze, dense rain, lit city windows,
    ///          ripples in porch puddles, drops on the glass, a dimmer, cooler room.
    ///   Snowy: pale sky, light clouds, big drifting flakes, white rooftops, porch and a snow mound on the sill, frosty glass.
    ///   Windy: bright sky with racing clouds, swaying trees, leaves flying past (a few blow inside), billowing curtains.
    /// Everything sits behind the back wall and only shows through the window and door openings.
    /// </summary>
    public sealed class WindowWeather : MonoBehaviour
    {
        sealed class Particle
        {
            public Transform T;
            public SpriteRenderer R;
            public float Speed, Phase, Size;
        }

        public Weather Current { get; private set; }
        public float NextChangeIn;
        public event Action<Weather> Changed;

        float _sun, _rain, _snow, _wind, _snowPile;

        /// <summary>Time of day from RoomLighting: 0 day, ~0.6 dusk, 1 night.</summary>
        public float Evening = 0.3f;
        public float RainAmount => _rain;
        readonly List<Particle> _stars = new();
        SpriteRenderer _street;

        /// <summary>Blend a color across day / dusk / night.</summary>
        Color Tod(Color day, Color dusk, Color night) =>
            Evening < 0.6f ? Color.Lerp(day, dusk, Mathf.InverseLerp(0.3f, 0.6f, Evening)) : Color.Lerp(dusk, night, Mathf.InverseLerp(0.6f, 1f, Evening));
        public List<Curtain> Curtains = new();
        /// <summary>The view through the window in the room picture (tinted for the time of day and weather).</summary>
        public SpriteRenderer View, DoorView;
        SpriteRenderer _frost;
        readonly List<Particle> _leaves = new(), _leavesIn = new(), _streaks = new();
        static readonly Color[] LeafColors = { new(0.95f, 0.62f, 0.3f), new(0.86f, 0.4f, 0.3f), new(0.98f, 0.8f, 0.35f), new(0.55f, 0.72f, 0.38f) };
        CozyLookHandle _look;
        SpriteRenderer _sky, _glow, _skyline, _lights, _caps, _trees, _sunDisc, _rays, _patch, _sillSnow, _porch, _porchSnow, _haze;
        readonly List<SpriteRenderer> _clouds = new();
        readonly List<Particle> _rainDrops = new(), _flakes = new(), _glass = new(), _motes = new(), _birds = new(), _ripples = new();
        float _birdTimer = 4f;

        const float MinX = 0.1f, MaxX = 6.2f, MinY = -0.4f, MaxY = 3.1f, Z = 3.7f;

        public static WindowWeather Build(Transform parent, CozyLookHandle look, Weather start, float nextChangeIn)
        {
            var go = new GameObject("WindowWeather");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<WindowWeather>();
            w._look = look;
            w.Current = start;
            w.NextChangeIn = nextChangeIn > 0 ? nextChangeIn : UnityEngine.Random.Range(70f, 120f);
            w._sun = start == Weather.Sunny ? 1 : 0;
            w._rain = start == Weather.Rainy ? 1 : 0;
            w._snow = start == Weather.Snowy ? 1 : 0;
            w._wind = start == Weather.Windy ? 1 : 0;
            w._snowPile = start == Weather.Snowy ? 0.8f : 0f;
            w.BuildLayers();
            return w;
        }

        SpriteRenderer Put(Sprite sprite, Vector3 pos, Vector2 scale, int order, Color color, bool flat = false, string name = null)
        {
            var go = new GameObject(name ?? sprite.name);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = flat ? Quaternion.Euler(90f, 0, 0) : Face;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        /// <summary>Facing the tilted lobby camera, like the rest of the room art.</summary>
        static readonly Quaternion Face = Quaternion.Euler(LobbyArt.Tilt, 0f, 0f);

        static Sprite Ring => SpriteKit.Get("weather_ring", () =>
        {
            var p = new Painter(64, 64);
            p.Ring(32, 32, 26, 3f, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 64f);
        });

        void BuildLayers()
        {
            var rnd = new System.Random(12);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            _sky = Put(SpriteKit.Square, new Vector3(2.5f, 1.2f, 6.2f), new Vector2(18f, 10f), -420, Color.white, name: "Sky");
            _glow = Put(SpriteKit.SoftCircle, new Vector3(2.5f, 0.2f, 6.1f), new Vector2(16f, 6f), -419, Color.white, name: "Horizon");
            for (int i = 0; i < 26; i++)
            {
                float s = R(0.025f, 0.06f);
                var st = Put(SpriteKit.SoftCircle, new Vector3(R(-0.5f, 6f), R(1.0f, 2.6f), 6.0f), new Vector2(s, s), -418, new Color(1, 1, 1, 0), name: "Star");
                _stars.Add(new Particle { T = st.transform, R = st, Phase = R(0f, 10f), Size = s });
            }
            _rays = Put(LobbyArt.SunRays, new Vector3(1.6f, 1.3f, 5.3f), new Vector2(1.9f, 1.9f), -417, Color.white);
            _sunDisc = Put(SpriteKit.Circle, new Vector3(1.6f, 1.3f, 5.3f), new Vector2(0.42f, 0.42f), -416, Color.white);
            for (int i = 0; i < 9; i++)
            {
                float s = R(0.8f, 1.35f);
                _clouds.Add(Put(LobbyArt.Cloud, new Vector3(-0.8f + i * 0.8f, R(0.95f, 1.45f), 5.0f - i * 0.02f), Vector2.one, -415 + i % 3, Color.white));
            }
            _skyline = Put(LobbyArt.Skyline, new Vector3(2.6f, -1.05f, 4.6f), Vector2.one, -410, Color.white);
            _lights = Put(LobbyArt.SkylineLights, new Vector3(2.6f, -1.05f, 4.59f), Vector2.one, -409, new Color(1, 1, 1, 0));
            _caps = Put(LobbyArt.SnowCaps, new Vector3(2.6f, -1.05f, 4.58f), Vector2.one, -408, new Color(1, 1, 1, 0));
            _trees = Put(LobbyArt.Trees, new Vector3(2.6f, -1.2f, 4.3f), Vector2.one, -405, Color.white);
            _haze = Put(SpriteKit.Square, new Vector3(2.6f, 1.2f, 4.05f), new Vector2(9f, 6f), -380, new Color(1, 1, 1, 0), name: "Haze");
            _street = Put(SpriteKit.Square, new Vector3(3f, -0.004f, 5.5f), new Vector2(14f, 4.4f), -404, LobbyArt.Hex(0x8C9A86), true, "Street");
            _porch = Put(SpriteKit.Square, new Vector3(5.35f, -0.002f, 4.3f), new Vector2(2.2f, 2.0f), -403, LobbyArt.Hex(0xB9A9A2), true, "Porch");
            _porchSnow = Put(SpriteKit.Square, new Vector3(5.35f, -0.001f, 4.3f), new Vector2(2.2f, 2.0f), -402, new Color(1, 1, 1, 0), true, "PorchSnow");
            for (int i = 0; i < 6; i++)
            {
                var r = Put(Ring, new Vector3(R(4.6f, 6.1f), 0.002f, R(3.5f, 5.0f)), Vector2.one * 0.1f, -401, new Color(1, 1, 1, 0), true, "Ripple");
                _ripples.Add(new Particle { T = r.transform, R = r, Phase = R(0f, 1f) });
            }

            for (int i = 0; i < 220; i++)
            {
                var r = Put(LobbyArt.RainStreak, RandomInBox(), new Vector2(1f, R(1f, 1.6f)), -300, new Color(0.85f, 0.9f, 1f, 0f));
                r.transform.rotation = Face * Quaternion.Euler(0, 0, -10f);
                _rainDrops.Add(new Particle { T = r.transform, R = r, Speed = R(7.5f, 9.5f) });
            }
            for (int i = 0; i < 160; i++)
            {
                float s = R(0.08f, 0.16f);
                var f = Put(SpriteKit.SoftCircle, RandomInBox(), new Vector2(s, s), -300, new Color(1, 1, 1, 0));
                _flakes.Add(new Particle { T = f.transform, R = f, Speed = R(0.35f, 0.75f), Phase = R(0f, 10f), Size = s });
            }
            for (int i = 0; i < 16; i++)
            {
                var d = Put(LobbyArt.Droplet, new Vector3(R(0.72f, 1.68f), R(1.45f, 2.3f), 3.27f), Vector2.one, -158, new Color(0.85f, 0.93f, 1f, 0f));
                _glass.Add(new Particle { T = d.transform, R = d, Speed = R(0.03f, 0.12f) });
            }
            for (int i = 0; i < 4; i++)
            {
                var b = Put(LobbyArt.Bird, new Vector3(-1f, 1.2f, 5f), Vector2.one, -414, new Color(0.25f, 0.2f, 0.3f, 0f));
                _birds.Add(new Particle { T = b.transform, R = b, Phase = i * 0.7f });
            }

            // Glass reflections, frost and drops sit just behind the room picture, so only the glass shows them.
            Put(LobbyArt.GlassShine, new Vector3(1.19f, 1.88f, 3.285f), new Vector2(0.9f, 1.0f), -160, Color.white, name: "GlassShine");

            // Inside the room: sunbeam on the floor, snow on the sill, dust in the light.
            _patch = Put(LobbyArt.LightPatch, new Vector3(1.05f, 0f, 1.1f), Vector2.one, -230, new Color(1, 1, 1, 0), false, "Sunbeam");
            _sillSnow = Put(LobbyArt.SnowMound, new Vector3(1.29f, 1.41f, 3.25f), new Vector2(0.62f, 0f), -91, Color.white, name: "SillSnow");
            _frost = Put(LobbyArt.Frost, new Vector3(1.19f, 1.88f, 3.284f), new Vector2(1.02f, 1.12f), -159, new Color(1, 1, 1, 0), name: "Frost");

            // Wind: leaves flying past outside, a few blowing in through the window, curly gust lines.
            for (int i = 0; i < 26; i++)
            {
                var l = Put(LobbyArt.LeafBit, RandomInBox(), Vector2.one, -300, new Color(1, 1, 1, 0));
                _leaves.Add(new Particle { T = l.transform, R = l, Speed = R(2.5f, 4.5f), Phase = R(0f, 10f), Size = (float)rnd.Next(0, LeafColors.Length) });
            }
            for (int i = 0; i < 7; i++)
            {
                var l = Put(LobbyArt.LeafBit, new Vector3(1.3f, 1.6f, 3.1f), Vector2.one, 4, new Color(1, 1, 1, 0));
                _leavesIn.Add(new Particle { T = l.transform, R = l, Speed = R(0.6f, 1.1f), Phase = R(0f, 1f), Size = (float)rnd.Next(0, LeafColors.Length) });
            }
            for (int i = 0; i < 4; i++)
            {
                var s = Put(LobbyArt.WindStreak, new Vector3(R(-4f, 4f), R(1.6f, 2.6f), R(0.5f, 2.5f)), Vector2.one, 3, new Color(1, 1, 1, 0));
                _streaks.Add(new Particle { T = s.transform, R = s, Speed = R(1.5f, 2.5f), Phase = R(0f, 10f) });
            }
            for (int i = 0; i < 12; i++)
            {
                var m = Put(SpriteKit.SoftCircle, new Vector3(R(0.6f, 2.4f), R(0.4f, 2.2f), R(1.9f, 2.8f)), Vector2.one * 0.05f, 2, new Color(1f, 0.95f, 0.8f, 0f));
                _motes.Add(new Particle { T = m.transform, R = m, Phase = R(0f, 10f), Speed = R(0.05f, 0.15f) });
            }
        }

        static Vector3 RandomInBox() => new(UnityEngine.Random.Range(MinX, MaxX), UnityEngine.Random.Range(MinY, MaxY), Z + UnityEngine.Random.Range(-0.1f, 0.2f));

        public void ForceWeather(Weather w)
        {
            if (w == Current) return;
            Current = w;
            NextChangeIn = UnityEngine.Random.Range(80f, 150f);
            Changed?.Invoke(w);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            NextChangeIn -= dt;
            if (NextChangeIn <= 0f)
            {
                var options = new List<Weather> { Weather.Sunny, Weather.Rainy, Weather.Snowy, Weather.Windy };
                options.Remove(Current);
                ForceWeather(options[UnityEngine.Random.Range(0, options.Count)]);
            }

            float k = dt * 0.4f;
            _sun = Mathf.MoveTowards(_sun, Current == Weather.Sunny ? 1 : 0, k);
            _rain = Mathf.MoveTowards(_rain, Current == Weather.Rainy ? 1 : 0, k);
            _snow = Mathf.MoveTowards(_snow, Current == Weather.Snowy ? 1 : 0, k);
            _wind = Mathf.MoveTowards(_wind, Current == Weather.Windy ? 1 : 0, k);
            foreach (var c in Curtains) if (c != null) c.Wind = _wind;
            _snowPile = Mathf.MoveTowards(_snowPile, Current == Weather.Snowy ? 1f : 0f, dt * (Current == Weather.Snowy ? 0.03f : 0.05f));

            // ---- Sky & city ----
            float nightness = Mathf.InverseLerp(0.55f, 1f, Evening);
            _sky.color = Tod(Mix(new Color(0.55f, 0.7f, 0.92f), new Color(0.47f, 0.5f, 0.57f), new Color(0.6f, 0.65f, 0.76f), new Color(0.56f, 0.72f, 0.92f)),
                Mix(new Color(0.86f, 0.6f, 0.62f), new Color(0.45f, 0.4f, 0.5f), new Color(0.72f, 0.62f, 0.72f)),
                Mix(new Color(0.13f, 0.14f, 0.3f), new Color(0.14f, 0.14f, 0.22f), new Color(0.2f, 0.22f, 0.36f)));
            var horizon = Tod(Mix(new Color(1f, 0.9f, 0.8f), new Color(0.6f, 0.63f, 0.69f), new Color(0.78f, 0.81f, 0.88f)),
                Mix(new Color(1f, 0.74f, 0.52f), new Color(0.62f, 0.5f, 0.55f), new Color(0.9f, 0.75f, 0.72f)),
                Mix(new Color(0.42f, 0.3f, 0.5f), new Color(0.26f, 0.24f, 0.34f), new Color(0.36f, 0.34f, 0.5f)));
            _glow.color = new Color(horizon.r, horizon.g, horizon.b, 0.95f);
            _skyline.color = Tod(Mix(Color.white, new Color(0.6f, 0.63f, 0.72f), new Color(0.9f, 0.92f, 0.98f)), new Color(0.66f, 0.52f, 0.62f), new Color(0.3f, 0.28f, 0.44f));
            _lights.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Max(_rain * 0.85f + _snow * 0.35f, Mathf.InverseLerp(0.5f, 0.85f, Evening))));
            _street.color = Tod(LobbyArt.Hex(0x8C9A86), LobbyArt.Hex(0x7A6F78), LobbyArt.Hex(0x3A3A52));
            foreach (var s in _stars)
            {
                float tw = 0.6f + 0.4f * Mathf.Sin(Time.time * 1.7f + s.Phase);
                s.R.color = new Color(1f, 0.97f, 0.88f, nightness * (1f - _rain) * (1f - _snow * 0.6f) * tw);
            }
            _caps.color = new Color(1, 1, 1, _snowPile);
            _trees.color = Tod(Mix(Color.white, new Color(0.62f, 0.68f, 0.74f), new Color(0.88f, 0.94f, 1f)), new Color(0.62f, 0.5f, 0.55f), new Color(0.22f, 0.23f, 0.36f));
            _haze.color = Mix(new Color(1, 1, 1, 0f), new Color(0.6f, 0.64f, 0.72f, 0.38f), new Color(0.75f, 0.79f, 0.88f, 0.18f));
            _porch.color = Color.Lerp(Color.Lerp(LobbyArt.Hex(0xB9A9A2), LobbyArt.Hex(0x7E7480), _rain), LobbyArt.Hex(0x44425A), nightness);
            _porchSnow.color = new Color(1, 1, 1, _snowPile * 0.9f);
            _sillSnow.transform.localScale = new Vector3(0.62f, _snowPile, 1f);
            if (View != null)
            {
                // The sunny view from the room picture; in rain, snow and at night it gives way to the
                // live outdoor scene behind it (grey skies, snowy rooftops, lit windows, stars).
                float away = Mathf.Max(_rain * 0.85f, Mathf.Max(_snow * 0.92f, Mathf.InverseLerp(0.5f, 0.9f, Evening) * 0.85f));
                var tint = Color.Lerp(_trees.color, Color.white, 0.25f * (1f - _rain) * (1f - Evening));
                tint.a = 1f - Mathf.Clamp01(away);
                View.color = tint;
                if (DoorView != null) DoorView.color = tint;
            }
            _frost.color = new Color(1, 1, 1, _snow * 0.9f);
            _trees.transform.localRotation = Face * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 2.2f) * 1.8f * _wind);
            UpdateWind(dt);

            // The sun sinks and turns orange at dusk; at night it's a pale moon (hidden by rain).
            var disc = Tod(new Color(1f, 0.93f, 0.62f), new Color(1f, 0.7f, 0.45f), new Color(0.98f, 0.95f, 0.84f));
            _sunDisc.color = new Color(disc.r, disc.g, disc.b, Mathf.Lerp(_sun, 1f - _rain * 0.9f, nightness));
            _sunDisc.transform.localScale = Vector3.one * Mathf.Lerp(0.42f, 0.3f, nightness);
            _sunDisc.transform.position = new Vector3(1.6f, Mathf.Lerp(1.3f, 1.05f, Mathf.InverseLerp(0.3f, 0.6f, Evening) * (1f - nightness)) + nightness * 0.45f, 5.3f);
            _rays.color = new Color(1f, 0.85f, 0.6f, 0.45f * _sun * (1f - nightness));
            _rays.transform.Rotate(0, 0, 6f * dt);

            // Clouds: a few white puffs when sunny; a full heavy cover when raining; soft grey when snowing.
            for (int i = 0; i < _clouds.Count; i++)
            {
                var c = _clouds[i];
                float sunnyAlpha = i < 3 ? 0.95f : 0f;
                var col = Mix(new Color(1f, 1f, 1f, sunnyAlpha), new Color(0.42f, 0.44f, 0.52f, 1f), new Color(0.88f, 0.89f, 0.94f, 1f), new Color(1f, 1f, 1f, i < 6 ? 0.95f : 0f));
                c.color = col * Tod(Color.white, new Color(1f, 0.8f, 0.8f), new Color(0.42f, 0.42f, 0.6f));
                var p = c.transform.position;
                p.x += dt * (0.06f + _rain * 0.12f + _wind * 0.9f);
                if (p.x > 6.4f) p.x = -1.2f;
                c.transform.position = p;
            }

            // ---- Precipitation ----
            foreach (var r in _rainDrops)
            {
                var p = r.T.position;
                p.y -= r.Speed * dt;
                p.x -= r.Speed * 0.17f * dt;
                if (p.y < MinY) { p = RandomInBox(); p.y = MaxY; }
                r.T.position = p;
                r.R.color = new Color(0.85f, 0.9f, 1f, 0.8f * _rain);
            }
            foreach (var f in _flakes)
            {
                var p = f.T.position;
                p.y -= f.Speed * dt;
                p.x += Mathf.Sin(Time.time * 1.2f + f.Phase) * 0.3f * dt;
                if (p.y < MinY) { p = RandomInBox(); p.y = MaxY; }
                f.T.position = p;
                f.R.color = new Color(1, 1, 1, _snow);
            }
            foreach (var g in _glass)
            {
                var p = g.T.position;
                p.y -= g.Speed * dt * (0.5f + Mathf.PerlinNoise(p.x * 5f, Time.time) * 2f);
                if (p.y < 1.15f) p = new Vector3(UnityEngine.Random.Range(0.72f, 1.88f), 2.15f, p.z);
                g.T.position = p;
                g.R.color = new Color(0.85f, 0.93f, 1f, 0.75f * _rain);
            }
            foreach (var r in _ripples)
            {
                float t = (Time.time * 0.8f + r.Phase) % 1f;
                r.T.localScale = Vector3.one * Mathf.Lerp(0.05f, 0.35f, t);
                r.R.color = new Color(0.85f, 0.9f, 1f, (1f - t) * 0.7f * _rain);
            }

            // ---- Birds on sunny days ----
            _birdTimer -= dt;
            if (_birdTimer <= 0f && _sun > 0.8f && Evening < 0.6f)
            {
                _birdTimer = UnityEngine.Random.Range(8f, 16f);
                float y = UnityEngine.Random.Range(1.0f, 1.35f);
                for (int i = 0; i < _birds.Count; i++) _birds[i].T.position = new Vector3(-0.8f - i * 0.35f, y + (i % 2) * 0.12f, 5f);
            }
            foreach (var b in _birds)
            {
                var p = b.T.position;
                if (p.x < 6.5f) p.x += 0.9f * dt;
                b.T.position = p;
                b.T.localScale = new Vector3(1f, Mathf.Sin(Time.time * 9f + b.Phase) > 0f ? 1f : -1f, 1f);
                b.R.color = new Color(0.25f, 0.2f, 0.3f, _sun * (p.x < 6.4f ? 1 : 0));
            }

            // ---- Inside: sunbeam, dust, room tint ----
            var patch = Mix(new Color(1f, 0.82f, 0.55f, 0.42f), new Color(0.6f, 0.7f, 0.95f, 0.05f), new Color(0.88f, 0.93f, 1f, 0.2f), new Color(1f, 0.88f, 0.65f, 0.28f));
            _patch.color = Color.Lerp(patch, new Color(0.7f, 0.78f, 1f, 0.12f * (1f - _rain)), nightness);
            foreach (var m in _motes)
            {
                var p = m.T.position;
                p.y += Mathf.Sin(Time.time * 0.5f + m.Phase) * m.Speed * dt;
                p.x += Mathf.Cos(Time.time * 0.3f + m.Phase) * m.Speed * dt;
                m.T.position = p;
                m.R.color = new Color(1f, 0.95f, 0.8f, 0.55f * Mathf.Max(_sun, 0.35f) * (0.5f + 0.5f * Mathf.Sin(Time.time + m.Phase)));
            }

            // The room's darkness and lamp pools come from RoomLighting; this is just a gentle weather grade.
            _look?.SetTint(Mix(new Color(1f, 0.97f, 0.93f), new Color(0.9f, 0.92f, 1f), new Color(0.97f, 0.99f, 1.03f)),
                _sun * 0.03f - _rain * 0.12f);
        }

        void UpdateWind(float dt)
        {
            foreach (var l in _leaves)
            {
                var p = l.T.position;
                p.x += l.Speed * dt * (0.6f + 0.6f * Mathf.PerlinNoise(Time.time, l.Phase));
                p.y += Mathf.Sin(Time.time * 3f + l.Phase) * 0.8f * dt - 0.25f * dt;
                if (p.x > MaxX || p.y < MinY) { p = RandomInBox(); p.x = MinX - 0.5f; }
                l.T.position = p;
                l.T.Rotate(0, 0, 400f * dt);
                var c = LeafColors[(int)l.Size];
                l.R.color = new Color(c.r, c.g, c.b, _wind);
            }
            // A few leaves blow in through the window, tumble across the room and settle on the floor.
            foreach (var l in _leavesIn)
            {
                float t = (Time.time * 0.12f * l.Speed + l.Phase) % 1f;
                var start = new Vector3(0.8f + l.Phase * 1.0f, 1.9f, 3.1f);
                var end = new Vector3(2.5f + l.Phase * 3f, 0.02f, 0.4f + l.Phase * 1.5f);
                var p = Vector3.Lerp(start, end, Mathf.SmoothStep(0, 1, Mathf.Min(1f, t * 1.4f)));
                p.y += Mathf.Sin(t * 14f + l.Phase * 6f) * 0.15f * (1f - t);
                l.T.position = p;
                l.T.localRotation = Face * Quaternion.Euler(0, 0, t < 0.7f ? t * 900f : 20f);
                var c = LeafColors[(int)l.Size];
                l.R.color = new Color(c.r, c.g, c.b, _wind * Mathf.Clamp01((1f - t) * 4f));
            }
            foreach (var s in _streaks)
            {
                var p = s.T.position;
                p.x += s.Speed * dt;
                if (p.x > 6.5f) p = new Vector3(-6.5f, UnityEngine.Random.Range(1.6f, 2.7f), p.z);
                s.T.position = p;
                s.R.color = new Color(1, 1, 1, 0.3f * _wind * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.5f + s.Phase)));
            }
        }

        Color Mix(Color sunny, Color rainy, Color snowy) => Mix(sunny, rainy, snowy, sunny);

        Color Mix(Color sunny, Color rainy, Color snowy, Color windy)
        {
            float total = Mathf.Max(0.0001f, _sun + _rain + _snow + _wind);
            return (sunny * _sun + rainy * _rain + snowy * _snow + windy * _wind) / total;
        }
    }
}

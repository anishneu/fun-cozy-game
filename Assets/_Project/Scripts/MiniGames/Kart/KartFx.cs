using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>
    /// Kart effects, all camera-facing sprites that move, grow and fade: dust from sliding or
    /// off-road wheels, sparks where karts (or a kart and a wall) bang together, and wind streaks
    /// while slipstreaming.
    /// </summary>
    public static class KartFx
    {
        static readonly Dictionary<string, Sprite> Cache = new();

        static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }

        static Sprite Spark => Get("spark", () =>
        {
            var p = new Painter(48, 48);
            p.Polygon(Color.white, new Vector2(24, 1), new Vector2(27, 21), new Vector2(47, 24), new Vector2(27, 27), new Vector2(24, 47), new Vector2(21, 27), new Vector2(1, 24), new Vector2(21, 21));
            return p.ToSprite(new Vector2(0.5f, 0.5f), 48f);
        });

        static Sprite Streak => Get("streak", () =>
        {
            var p = new Painter(16, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 16; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - 8f) / 8f;
                    p.Blend(x, y, Color.white, Mathf.Clamp01(1f - d) * Mathf.Sin((y + 0.5f) / 64f * Mathf.PI));
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 64f);
        });

        static Bit Make(string name, Sprite sprite, Vector3 pos, float size, Color color, float life, Vector3 vel, float grow)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 80;
            var b = go.AddComponent<Bit>();
            b.Sr = sr; b.Color = color; b.Life = life; b.Vel = vel; b.Size = size; b.Grow = grow;
            go.transform.localScale = Vector3.one * size;
            return b;
        }

        /// <summary>A puff of dust (sliding wheels, off-road, landing).</summary>
        public static void Dust(Vector3 pos, Vector3 drift, float size = 0.7f)
        {
            var c = new Color(0.86f, 0.8f, 0.68f, 0.55f);
            Make("Dust", SpriteKit.SoftCircle, pos + Vector3.up * 0.25f, size, c, Random.Range(0.45f, 0.7f), drift + Vector3.up * 0.6f, 1.6f);
        }

        /// <summary>A burst of sparks at a bang; bigger hits throw more and brighter.</summary>
        public static void Sparks(Vector3 pos, float strength)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(strength * 0.8f), 4, 14);
            for (int i = 0; i < n; i++)
            {
                var dir = Random.insideUnitSphere;
                dir.y = Mathf.Abs(dir.y) + 0.3f;
                var c = Color.Lerp(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.55f, 0.2f), Random.value);
                var b = Make("Spark", Spark, pos + Vector3.up * 0.4f, Random.Range(0.18f, 0.32f), c, Random.Range(0.25f, 0.45f), dir.normalized * Random.Range(3f, 7f), -0.6f);
                b.Gravity = 9f;
                b.Spin = Random.Range(-720f, 720f);
            }
            Make("Flash", SpriteKit.SoftCircle, pos + Vector3.up * 0.4f, 1.2f + strength * 0.05f, new Color(1f, 0.9f, 0.6f, 0.8f), 0.15f, Vector3.zero, 1.2f);
        }

        /// <summary>A drift spark from a rear wheel (blue, orange, purple as the mini-turbo charges).</summary>
        public static void DriftSpark(Vector3 pos, Vector3 vel, Color color, int level)
        {
            var b = Make("DriftSpark", Spark, pos + Vector3.up * 0.15f, 0.12f + level * 0.05f, color, 0.22f, vel + Random.insideUnitSphere * 1.2f + Vector3.up * 1.5f, -0.4f);
            b.Gravity = 6f;
            b.Spin = Random.Range(-500f, 500f);
            if (level >= 2 && Random.value < 0.4f)
                Make("DriftGlow", SpriteKit.SoftCircle, pos + Vector3.up * 0.2f, 0.5f + level * 0.15f, new Color(color.r, color.g, color.b, 0.45f), 0.12f, Vector3.zero, 0.6f);
        }

        /// <summary>A thin streak of wind sliding back past a slipstreaming kart.</summary>
        public static void Wind(Vector3 pos, Vector3 back)
        {
            var b = Make("Wind", Streak, pos, 0.9f, new Color(1f, 1f, 1f, 0.45f), 0.3f, back * 14f, 0f);
            b.AlongVelocity = true;
        }

        /// <summary>One effect sprite: moves, falls, spins, grows and fades, facing the camera.</summary>
        public sealed class Bit : MonoBehaviour
        {
            public SpriteRenderer Sr;
            public Color Color;
            public Vector3 Vel;
            public float Life, Size, Grow, Gravity, Spin;
            public bool AlongVelocity;
            float _t;

            void LateUpdate()
            {
                float dt = Time.deltaTime;
                _t += dt;
                float k = _t / Life;
                if (k >= 1f) { Destroy(gameObject); return; }
                Vel += Vector3.down * Gravity * dt;
                transform.position += Vel * dt;
                var cam = Camera.main;
                if (cam != null)
                {
                    float roll = Spin * _t;
                    if (AlongVelocity)
                    {
                        var sv = cam.WorldToScreenPoint(transform.position + Vel) - cam.WorldToScreenPoint(transform.position);
                        roll = Mathf.Atan2(sv.y, sv.x) * Mathf.Rad2Deg - 90f;
                    }
                    transform.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, roll);
                }
                transform.localScale = Vector3.one * Mathf.Max(0.01f, Size * (1f + Grow * k));
                var c = Color;
                c.a *= 1f - k * k;
                Sr.color = c;
            }
        }
    }
}

using System.Collections.Generic;
using CozyGame.Characters;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Combat effects, so every move reads on screen: the slash arc of a swing, sparks where a hit
    /// lands, afterimages behind a dash or dodge, the guard's shield, rings on the floor (war cry,
    /// the target marker), plus the drawn sprites they use. All are camera-facing sprites that
    /// fade and clean themselves up.
    /// </summary>
    public static class CombatFx
    {
        static readonly Dictionary<string, Sprite> Sprites = new();

        static Sprite Get(string key, System.Func<Sprite> make)
        {
            if (!Sprites.TryGetValue(key, out var s) || s == null) Sprites[key] = s = make();
            return s;
        }

        /// <summary>A crescent sweep (white, tinted per use), opening upward, pivot at the arc's center.</summary>
        public static Sprite Crescent => Get("crescent", () =>
        {
            const int W = 256, H = 140;
            var p = new Painter(W, H);
            float cx = W / 2f, cy = 16f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;   // 0 (right) .. 180 (left)
                    if (ang < 8f || ang > 172f) continue;
                    float t = (ang - 8f) / 164f;
                    // thickest a little past the middle, thin at both tips (a brush stroke)
                    float w = 22f * Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI);
                    float d = Mathf.Abs(r - 104f) - w;
                    float cov = Mathf.Clamp01(0.5f - d);
                    if (cov <= 0f) continue;
                    // bright leading edge, softer trailing side
                    float a = cov * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01((r - 104f + w) / (2f * w + 0.01f)));
                    p.Blend(x, y, Color.white, a);
                }
            return p.ToSprite(new Vector2(0.5f, cy / H), 128f);
        });

        /// <summary>A four-point spark.</summary>
        public static Sprite Spark => Get("spark", () =>
        {
            var p = new Painter(96, 96);
            p.Polygon(Color.white, new Vector2(48, 2), new Vector2(56, 40), new Vector2(94, 48), new Vector2(56, 56), new Vector2(48, 94), new Vector2(40, 56), new Vector2(2, 48), new Vector2(40, 40));
            p.Circle(48, 48, 12, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 96f);
        });

        /// <summary>A thin ring (floor markers, war cry).</summary>
        public static Sprite RingSprite => Get("ring", () =>
        {
            var p = new Painter(128, 128);
            p.Ring(64, 64, 58, 6, Color.white);
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });

        /// <summary>A round guard: a soft disc with a bright rim.</summary>
        public static Sprite Shield => Get("shield", () =>
        {
            var p = new Painter(128, 128);
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f));
                    if (d > 62f) continue;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 57f) / 5f);
                    p.Blend(x, y, Color.white, Mathf.Clamp01(0.18f + 0.25f * d / 62f + rim * 0.8f) * Mathf.Clamp01(62f - d));
                }
            return p.ToSprite(new Vector2(0.5f, 0.5f), 128f);
        });

        /// <summary>The thrown star: the UI kit's shuriken where there is one, otherwise a drawn star.</summary>
        public static Sprite Star => Get("star", () => KitArt.Icon(IconKind.Shuriken) ?? Spark);

        static Fx Make(string name, Sprite sprite, Vector3 pos, float size, Color color, float life)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 90;
            float s = size / Mathf.Max(0.001f, sprite.bounds.size.x);
            go.transform.localScale = Vector3.one * s;
            var fx = go.AddComponent<Fx>();
            fx.Renderer = sr;
            fx.Life = life;
            fx.BaseScale = s;
            fx.Color = color;
            return fx;
        }

        /// <summary>The sweep of a sword: a crescent in front of <paramref name="user"/>, toward <paramref name="dir"/>.</summary>
        public static void Slash(Fighter user, Vector3 dir, float range, Color color, bool heavy, bool mirror = false)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = user.transform.forward;
            dir.Normalize();
            var pos = user.Chest + Vector3.up * 0.25f + dir * Mathf.Min(range * 0.55f, 1.2f);
            var fx = Make("Slash", Crescent, pos, range * (heavy ? 1.5f : 1.25f), color, heavy ? 0.24f : 0.18f);
            fx.Grow = 0.35f;
            // tilt the stroke across the screen in the direction of the swing
            var cam = Camera.main;
            float side = cam != null ? Vector3.Dot(dir, cam.transform.right) : 1f;
            fx.Roll = (side >= 0f ? -1f : 1f) * (heavy ? 35f : 20f) * (mirror ? -1f : 1f) + Random.Range(-10f, 10f);
            fx.Flip = (side < 0f) != mirror;   // a back-swing cuts the other way
        }

        /// <summary>Sparks where a hit lands (bigger for a heavy hit, grey on a guard).</summary>
        public static void Hit(Vector3 pos, Color color, float size = 0.7f)
        {
            var fx = Make("HitSpark", Spark, pos, size, color, 0.2f);
            fx.Grow = 0.8f;
            fx.Roll = Random.Range(0f, 45f);
            var core = Make("HitCore", Spark, pos, size * 0.55f, Color.white, 0.14f);
            core.Grow = 0.5f;
            core.Roll = fx.Roll + 45f;
        }

        /// <summary>A copy of the character's current frame that fades where it stood (dash, dodge, charge).</summary>
        public static void Afterimage(Fighter f, Color color)
        {
            if (f.Visual == null) return;
            // a still copy of every part of the rig, in its own sorting group so the parts layer as they do on the fighter
            var go = new GameObject("Afterimage");
            go.transform.SetPositionAndRotation(f.Visual.Paper.position, f.Visual.Paper.rotation);
            var group = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingOrder = -1;
            var parts = new List<SpriteRenderer>();
            foreach (var src in f.Visual.Renderers)
            {
                var p = new GameObject(src.name);
                p.transform.SetParent(go.transform, false);
                p.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
                p.transform.localScale = src.transform.lossyScale;
                var sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = src.sprite;
                sr.color = color;
                sr.sortingOrder = src.sortingOrder;
                parts.Add(sr);
            }
            if (parts.Count == 0) { Object.Destroy(go); return; }
            var fx = go.AddComponent<Fx>();
            fx.Renderer = parts[0];
            fx.Parts = parts.ToArray();
            fx.Life = 0.28f;
            fx.Color = color;
            fx.KeepRotation = true;
        }

        /// <summary>A ring that spreads across the floor (war cry, landing).</summary>
        public static void FloorRing(Vector3 pos, float radius, Color color, float life = 0.6f)
        {
            var fx = Make("FloorRing", RingSprite, pos + Vector3.up * 0.06f, radius * 2f * 0.3f, color, life);
            fx.Flat = true;
            fx.Grow = 1f / 0.3f - 1f;
        }

        /// <summary>A heavy strike gathering: a faint ring at its reach, and a second ring that fills out
        /// to meet it over <paramref name="seconds"/> (when they meet, the blade lands). Wide arcs
        /// (a cleave) read as the whole circle; the inner ring leans toward <paramref name="dir"/>.</summary>
        public static void Telegraph(Vector3 pos, Vector3 dir, float reach, float arc, Color color, float seconds)
        {
            dir.y = 0f;
            var at = pos + Vector3.up * 0.07f + (arc < 200f && dir.sqrMagnitude > 0.01f ? dir.normalized * reach * 0.35f : Vector3.zero);
            float outerSize = (arc < 200f ? reach * 1.3f : reach * 2f);
            var outer = Make("TelegraphEdge", RingSprite, at, outerSize, new Color(color.r, color.g, color.b, color.a * 0.55f), seconds + 0.05f);
            outer.KeepRotation = true;
            outer.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var fill = Make("TelegraphFill", RingSprite, at, outerSize * 0.2f, color, seconds + 0.05f);
            fill.Flat = true;
            fill.Grow = 4f;   // 0.2 -> 1.0 of the edge by the time it lands
        }

        /// <summary>A shout or a slam: a fast double ring and a burst of sparks at the feet.</summary>
        public static void Shockwave(Vector3 pos, float radius, Color color)
        {
            FloorRing(pos, radius, color, 0.45f);
            FloorRing(pos, radius * 0.6f, new Color(1f, 1f, 1f, color.a * 0.7f), 0.3f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Hit(pos + new Vector3(Mathf.Cos(a), 0.4f, Mathf.Sin(a)) * radius * 0.5f, color, 0.6f);
            }
        }

        /// <summary>A lasting floor marker (the player's target): call Place every frame, it hides when not placed.</summary>
        public static FloorMarker Marker(Color color) => FloorMarker.Create(color);

        /// <summary>A lasting guard shield in front of a character (shown while it blocks).</summary>
        public static SpriteRenderer GuardShield(Transform parent)
        {
            var go = new GameObject("GuardShield");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Shield;
            sr.sortingOrder = 95;
            sr.enabled = false;
            return sr;
        }

        /// <summary>A short-lived effect sprite: faces the camera (or lies flat), grows and fades.</summary>
        public sealed class Fx : MonoBehaviour
        {
            public SpriteRenderer Renderer;
            /// <summary>More renderers that fade with it (an afterimage of a whole rig).</summary>
            public SpriteRenderer[] Parts;
            public float Life = 0.2f, BaseScale = 1f, Grow, Roll;
            public bool Flat, Flip, KeepRotation;
            public Color Color;
            float _t;

            void LateUpdate()
            {
                _t += Time.deltaTime;
                float k = Mathf.Clamp01(_t / Life);
                if (k >= 1f) { Destroy(gameObject); return; }
                var cam = Camera.main;
                if (!KeepRotation)
                {
                    if (Flat) transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    else if (cam != null) transform.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, Roll);
                    float s = BaseScale * (1f + Grow * Mathf.Sqrt(k));
                    transform.localScale = new Vector3(Flip ? -s : s, s, s);
                }
                var c = Color;
                c.a *= 1f - k * k;
                Renderer.color = c;
                if (Parts != null) foreach (var p in Parts) p.color = c;
            }
        }
    }

    /// <summary>A pulsing ring on the floor under a target.</summary>
    public sealed class FloorMarker : MonoBehaviour
    {
        SpriteRenderer _sr;
        Color _color;
        bool _placed;

        public static FloorMarker Create(Color color)
        {
            var go = new GameObject("TargetMarker");
            var m = go.AddComponent<FloorMarker>();
            m._sr = go.AddComponent<SpriteRenderer>();
            m._sr.sprite = CombatFx.RingSprite;
            m._sr.sortingOrder = 5;
            m._color = color;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return m;
        }

        public void Place(Vector3 pos, float radius)
        {
            _placed = true;
            transform.position = pos + Vector3.up * 0.05f;
            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 9f);
            transform.localScale = Vector3.one * radius * 2f * pulse;
        }

        void LateUpdate()
        {
            _sr.enabled = _placed;
            var c = _color;
            c.a *= 0.75f + 0.25f * Mathf.Sin(Time.time * 9f);
            _sr.color = c;
            _placed = false;
        }
    }
}

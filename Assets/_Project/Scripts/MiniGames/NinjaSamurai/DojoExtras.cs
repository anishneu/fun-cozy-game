using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Extra things around the dojo: onigiri (rice balls) that heal whoever walks over them and
    /// come back a while later, and bushes to hide in (enemies can't spot you inside unless they're
    /// close; the leaves rustle when someone pushes in).
    /// </summary>
    public static class DojoExtras
    {
        public static readonly Vector3[] PickupSpots = { new(-15f, 0, -15f), new(15f, 0, 15f), new(-15f, 0, 15f), new(15f, 0, -15f) };
        public static readonly Vector3[] BushSpots = { new(-8f, 0, -12f), new(8f, 0, 12f), new(-16f, 0, 10f), new(16f, 0, -10f), new(-4f, 0, 8f), new(4f, 0, -8f) };

        public static void Build(Transform root, NinjaSamuraiMatch match)
        {
            var g = new GameObject("DojoExtras").transform;
            g.SetParent(root, false);
            foreach (var p in PickupSpots) HealthPickup.Create(g, p, match);
            foreach (var p in BushSpots) BushPatch.Create(g, p, 2.2f);
        }
    }

    /// <summary>An onigiri on a little plate: walk over it to heal; it comes back after a while.</summary>
    public sealed class HealthPickup : MonoBehaviour
    {
        public static readonly List<HealthPickup> Active = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        public float Heal = 60f, Respawn = 18f;
        public bool Available => _food.activeSelf;

        NinjaSamuraiMatch _match;
        GameObject _food;
        float _backAt;

        public static HealthPickup Create(Transform parent, Vector3 pos, NinjaSamuraiMatch match)
        {
            var root = new GameObject("Onigiri");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var h = root.AddComponent<HealthPickup>();
            h._match = match;
            MaterialKit.Prim(PrimitiveType.Cylinder, "Plate", root.transform, new Vector3(0, 0.05f, 0), new Vector3(1.1f, 0.04f, 1.1f), new Color(0.85f, 0.32f, 0.26f), false);
            h._food = new GameObject("Food");
            h._food.transform.SetParent(root.transform, false);
            h._food.transform.localPosition = new Vector3(0, 0.75f, 0);
            // a rice triangle (a squashed sphere), a strip of nori, and a soft glow under it
            MaterialKit.Prim(PrimitiveType.Sphere, "Rice", h._food.transform, Vector3.zero, new Vector3(0.62f, 0.56f, 0.34f), new Color(0.98f, 0.97f, 0.93f), false);
            MaterialKit.Prim(PrimitiveType.Cube, "Nori", h._food.transform, new Vector3(0, -0.14f, 0), new Vector3(0.34f, 0.26f, 0.36f), new Color(0.12f, 0.2f, 0.14f), false);
            MaterialKit.Glow(PrimitiveType.Sphere, "Glow", h._food.transform, new Vector3(0, -0.55f, 0), new Vector3(0.9f, 0.08f, 0.9f), new Color(0.5f, 1f, 0.6f), 1.2f);
            foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);
            Active.Add(h);
            return h;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            if (!_food.activeSelf)
            {
                if (Time.time >= _backAt) _food.SetActive(true);
                return;
            }
            _food.transform.localPosition = new Vector3(0, 0.75f + Mathf.Sin(Time.time * 2.5f) * 0.12f, 0);
            _food.transform.Rotate(0, 70f * Time.deltaTime, 0);
            if (_match == null || !_match.Playing) return;
            foreach (var f in _match.Fighters)
            {
                if (f.IsDown || f.Hp >= f.MaxHp - 1f) continue;
                var d = f.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > 1.3f) continue;
                float healed = Mathf.Min(Heal, f.MaxHp - f.Hp);
                f.Hp += healed;
                _match.PlayNear(Sfx.Heal, transform.position);
                WorldUI.Instance.Pop(f.transform, Vector3.up * (f.Visual.TotalHeight + 0.15f), "+" + Mathf.CeilToInt(healed), new Color(0.5f, 1f, 0.6f), 30);
                CombatFx.FloorRing(transform.position, 1.6f, new Color(0.5f, 1f, 0.6f, 0.8f), 0.45f);
                _food.SetActive(false);
                _backAt = Time.time + Respawn;
                break;
            }
        }
    }

    /// <summary>A clump of bushes: anyone inside is hidden from enemies further than a few meters away.</summary>
    public sealed class BushPatch : MonoBehaviour
    {
        static readonly List<BushPatch> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        float _radius, _rustle;
        readonly List<Transform> _leaves = new();
        int _inside;

        public static bool Contains(Vector3 p)
        {
            foreach (var b in All)
            {
                var d = p - b.transform.position;
                d.y = 0f;
                if (d.magnitude < b._radius) return true;
            }
            return false;
        }

        public static BushPatch Create(Transform parent, Vector3 pos, float radius)
        {
            var root = new GameObject("Bush");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var b = root.AddComponent<BushPatch>();
            b._radius = radius;
            var rng = new System.Random(Mathf.RoundToInt(pos.x * 31 + pos.z * 17));
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f + (float)rng.NextDouble();
                float r = i == 0 ? 0f : radius * (0.45f + 0.35f * (float)rng.NextDouble());
                float s = 1.5f + (float)rng.NextDouble() * 0.9f;
                var c = Color.Lerp(new Color(0.24f, 0.5f, 0.28f), new Color(0.38f, 0.62f, 0.3f), (float)rng.NextDouble());
                var leaf = MaterialKit.Prim(PrimitiveType.Sphere, "Leaves", root.transform, new Vector3(Mathf.Cos(a) * r, s * 0.42f, Mathf.Sin(a) * r), new Vector3(s, s * 0.85f, s), c, false);
                var col = leaf.GetComponent<Collider>();
                if (col != null) Destroy(col);
                b._leaves.Add(leaf.transform);
            }
            All.Add(b);
            return b;
        }

        void OnDestroy() => All.Remove(this);

        void Update()
        {
            // rustle when someone pushes in
            int inside = 0;
            var match = GetComponentInParent<NinjaSamuraiMatch>();
            if (match != null)
                foreach (var f in match.Fighters)
                {
                    var d = f.transform.position - transform.position;
                    d.y = 0f;
                    if (d.magnitude < _radius) inside++;
                }
            if (inside > _inside) _rustle = 1f;
            _inside = inside;
            _rustle = Mathf.MoveTowards(_rustle, 0f, Time.deltaTime * 2f);
            for (int i = 0; i < _leaves.Count; i++)
                _leaves[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 25f + i) * 8f * _rustle, 0f, Mathf.Cos(Time.time * 22f + i) * 8f * _rustle);
        }
    }
}

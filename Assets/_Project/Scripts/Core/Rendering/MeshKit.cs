using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Flat-shaded low-poly meshes built in code: cones (mountains, pine tiers, flags),
    /// faceted spheres (tree canopies, clouds, balloons) and jittered rocks.
    /// Meshes are cached and shared; color comes from MaterialKit.Paint per renderer.
    /// </summary>
    public static class MeshKit
    {
        static readonly Dictionary<string, Mesh> Cache = new();

        static Mesh Get(string key, System.Func<Mesh> make)
        {
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            m.name = key;
            Cache[key] = m;
            return m;
        }

        /// <summary>Cone with base radius 0.5 at y=0 and apex at y=1.</summary>
        public static Mesh Cone(int sides = 7) => Get("cone" + sides, () =>
        {
            var b = new Builder(Vector3.up * 0.35f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                b.Tri(p0, Vector3.up, p1);
                b.Tri(p0, p1, Vector3.zero, Vector3.up * 2f);
            }
            return b.Build();
        });

        /// <summary>Faceted sphere of radius 0.5; jitter &gt; 0 makes lumpy rocks.</summary>
        public static Mesh Sphere(int segments = 7, int rings = 5, float jitter = 0f, int seed = 0) => Get($"sphere{segments}_{rings}_{jitter}_{seed}", () =>
        {
            var rng = new System.Random(seed);
            var grid = new Vector3[rings + 1, segments];
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s < segments; s++)
                {
                    float theta = Mathf.PI * 2f * s / segments;
                    var p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta)) * 0.5f;
                    if (jitter > 0f && r > 0 && r < rings) p *= 1f + ((float)rng.NextDouble() - 0.5f) * jitter;
                    grid[r, s] = p;
                }
            }
            var b = new Builder(Vector3.zero);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segments; s++)
                {
                    int n = (s + 1) % segments;
                    var a = grid[r, s]; var c = grid[r, n]; var d = grid[r + 1, s]; var e = grid[r + 1, n];
                    if (r > 0) b.Tri(a, c, d);
                    if (r < rings - 1) b.Tri(c, e, d);
                }
            return b.Build();
        });

        public static GameObject Spawn(Mesh mesh, string name, Transform parent, Vector3 position, Vector3 scale, Color color,
            Quaternion? rotation = null, bool collider = false, Material material = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material != null ? material : MaterialKit.Opaque;
            MaterialKit.Paint(mr, color, material == MaterialKit.Emissive ? color * 2f : (Color?)null);
            if (collider) go.AddComponent<MeshCollider>().convex = true;
            return go;
        }

        /// <summary>Collects triangles with their own vertices (flat shading) and fixes winding to face outward.</summary>
        sealed class Builder
        {
            readonly List<Vector3> _v = new();
            readonly List<int> _t = new();
            readonly Vector3 _center;

            public Builder(Vector3 center) => _center = center;

            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3? inside = null)
            {
                var n = Vector3.Cross(b - a, c - a);
                var centroid = (a + b + c) / 3f;
                if (Vector3.Dot(n, centroid - (inside ?? _center)) < 0f) (b, c) = (c, b);
                int i = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c);
                _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            }

            public Mesh Build()
            {
                var m = new Mesh();
                m.SetVertices(_v);
                m.SetTriangles(_t, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}

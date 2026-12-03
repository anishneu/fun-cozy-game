using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>
    /// A closed Catmull-Rom loop sampled every ~2 m. Builds the road mesh, red/white barriers,
    /// start line and scenery, and answers "where am I on the track?" queries.
    /// Sample 0 is the start/finish line. Driving direction is increasing index.
    /// ART: swap the generated road/barriers for a modelled track; keep the centerline points.
    /// </summary>
    public sealed class KartTrack
    {
        public static readonly Vector2[] DefaultLayout =
        {
            new(-40, -30), new(0, -34), new(40, -30), new(58, -12), new(60, 10), new(45, 28), new(20, 30),
            new(5, 15), new(-10, 5), new(-30, 20), new(-52, 18), new(-60, -5), new(-55, -24),
        };

        public readonly List<Vector3> Points = new();
        public readonly List<Vector3> Tangents = new();
        public float HalfWidth;
        public float SampleSpacing = 2f;
        public int Count => Points.Count;

        public int Wrap(int i) => ((i % Count) + Count) % Count;
        public Vector3 Point(int i) => Points[Wrap(i)];
        public Vector3 Tangent(int i) => Tangents[Wrap(i)];
        public Vector3 Right(int i) => Vector3.Cross(Vector3.up, Tangent(i));

        public int Nearest(Vector3 pos, int hint, int back = 8, int forward = 24)
        {
            int best = Wrap(hint);
            float bestSq = float.MaxValue;
            for (int k = -back; k <= forward; k++)
            {
                int i = Wrap(hint + k);
                var d = Points[i] - pos;
                d.y = 0;
                float sq = d.sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        public static KartTrack Build(Transform root, Vector2[] layout, float width)
        {
            var t = new KartTrack { HalfWidth = width / 2f };
            t.Sample(layout);
            t.BuildRoad(root);
            t.BuildBarriers(root);
            t.BuildStartLine(root);
            return t;
        }

        void Sample(Vector2[] c)
        {
            var raw = new List<Vector3>();
            int n = c.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 p0 = V(c[(i - 1 + n) % n]), p1 = V(c[i]), p2 = V(c[(i + 1) % n]), p3 = V(c[(i + 2) % n]);
                int steps = Mathf.Max(4, Mathf.CeilToInt(Vector3.Distance(p1, p2) / SampleSpacing));
                for (int s = 0; s < steps; s++)
                {
                    float u = s / (float)steps;
                    raw.Add(CatmullRom(p0, p1, p2, p3, u));
                }
            }

            // Rotate so sample 0 sits on the first straight (start line).
            var start = new Vector3(-18f, 0, -32f);
            int startIdx = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < raw.Count; i++)
            {
                float sq = (raw[i] - start).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; startIdx = i; }
            }
            for (int i = 0; i < raw.Count; i++) Points.Add(raw[(i + startIdx) % raw.Count]);
            for (int i = 0; i < Points.Count; i++)
                Tangents.Add((Points[(i + 1) % Points.Count] - Points[(i - 1 + Points.Count) % Points.Count]).normalized);

            float total = 0;
            for (int i = 0; i < Points.Count; i++) total += Vector3.Distance(Points[i], Points[(i + 1) % Points.Count]);
            SampleSpacing = total / Points.Count;
        }

        static Vector3 V(Vector2 v) => new(v.x, 0, v.y);

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        void BuildRoad(Transform root)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();
            for (int i = 0; i <= Count; i++)
            {
                var p = Point(i);
                var r = Right(i);
                verts.Add(p - r * HalfWidth + Vector3.up * 0.02f);
                verts.Add(p + r * HalfWidth + Vector3.up * 0.02f);
                uvs.Add(new Vector2(0, i));
                uvs.Add(new Vector2(1, i));
                if (i == Count) break;
                int b = i * 2;
                tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
            }
            var mesh = new Mesh { name = "Road" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("Road");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialKit.Opaque;
            MaterialKit.Paint(mr, new Color(0.33f, 0.32f, 0.36f));

            // White edge lines: continuous strips that follow the curve.
            var lineColors = new[] { new Color(0.95f, 0.94f, 0.9f) };
            Ribbon(go.transform, "EdgeLine", -(HalfWidth - 0.05f), -(HalfWidth - 0.25f), 0.03f, 0f, _ => 0, lineColors, false);
            Ribbon(go.transform, "EdgeLine", HalfWidth - 0.25f, HalfWidth - 0.05f, 0.03f, 0f, _ => 0, lineColors, false);

            // Dashed center line.
            for (int i = 0; i < Count; i += 3)
            {
                var p = Point(i);
                var dash = MaterialKit.Box("Dash", go.transform, p + Vector3.up * 0.03f, new Vector3(0.25f, 0.01f, SampleSpacing * 1.2f), new Color(0.95f, 0.92f, 0.8f), false);
                dash.transform.rotation = Quaternion.LookRotation(Tangent(i));
            }
        }

        void BuildBarriers(Transform root)
        {
            var parent = new GameObject("Barriers").transform;
            parent.SetParent(root, false);
            var colors = new[] { new Color(0.85f, 0.25f, 0.22f), new Color(0.96f, 0.94f, 0.9f) };
            // a solid, continuous wall on each side (red and white blocks every two samples);
            // each block joins its neighbours exactly, so curves have no gaps or overlaps
            float o = HalfWidth + 0.35f;
            Ribbon(parent, "Barrier", -o - 0.3f, -o + 0.3f, 0f, 0.7f, i => (i / 2) % 2, colors, true);
            Ribbon(parent, "Barrier", o - 0.3f, o + 0.3f, 0f, 0.7f, i => (i / 2) % 2, colors, true);
        }

        /// <summary>
        /// A strip along the track between two offsets from the center line (inner &lt; outer, negative
        /// is left), at height y; with a height it's a wall (top and both sides). Each segment's color
        /// comes from <paramref name="colorOf"/> (-1 skips it). Neighbouring segments share their edges
        /// (offset along the averaged direction), so bends stay seamless.
        /// </summary>
        public void Ribbon(Transform parent, string name, float inner, float outer, float y, float height, System.Func<int, int> colorOf, Color[] colors, bool collider)
        {
            for (int k = 0; k < colors.Length; k++)
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)   // a-b-c-d clockwise seen from the front
                {
                    int n = verts.Count;
                    verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                    tris.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                }
                for (int i = 0; i < Count; i++)
                {
                    if (colorOf(i) != k) continue;
                    var up = Vector3.up * (y + height);
                    var lo0 = Point(i) + Right(i) * inner; var hi0 = Point(i) + Right(i) * outer;
                    var lo1 = Point(i + 1) + Right(i + 1) * inner; var hi1 = Point(i + 1) + Right(i + 1) * outer;
                    Quad(lo0 + up, lo1 + up, hi1 + up, hi0 + up);   // top
                    if (height > 0f)
                    {
                        var dn = Vector3.up * y;
                        Quad(hi0 + dn, hi0 + up, hi1 + up, hi1 + dn);   // outer side
                        Quad(lo0 + dn, lo1 + dn, lo1 + up, lo0 + up);   // inner side
                    }
                }
                if (verts.Count == 0) continue;
                var mesh = new Mesh { name = name };
                mesh.indexFormat = verts.Count > 60000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(verts);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = MaterialKit.Opaque;
                MaterialKit.Paint(mr, colors[k]);
                if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        void BuildStartLine(Transform root)
        {
            var p = Point(0);
            var r = Right(0);
            var rot = Quaternion.LookRotation(Tangent(0));
            int tiles = 12;
            float w = HalfWidth * 2f / tiles;
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < tiles; i++)
                {
                    var pos = p - r * HalfWidth + r * (w * (i + 0.5f)) + Tangent(0) * (row - 0.5f) * w + Vector3.up * 0.03f;
                    var tile = MaterialKit.Box("Checker", root, pos, new Vector3(w, 0.01f, w), (i + row) % 2 == 0 ? Color.white : new Color(0.1f, 0.1f, 0.1f), false);
                    tile.transform.rotation = rot;
                }

            var arch = new GameObject("StartArch").transform;
            arch.SetParent(root, false);
            arch.SetPositionAndRotation(p, rot);
            MaterialKit.Box("PillarL", arch, new Vector3(-HalfWidth - 1.2f, 2.5f, 0), new Vector3(0.6f, 5f, 0.6f), new Color(0.9f, 0.5f, 0.3f));
            MaterialKit.Box("PillarR", arch, new Vector3(HalfWidth + 1.2f, 2.5f, 0), new Vector3(0.6f, 5f, 0.6f), new Color(0.9f, 0.5f, 0.3f));
            MaterialKit.Box("Banner", arch, new Vector3(0, 5f, 0), new Vector3(HalfWidth * 2f + 3f, 1.1f, 0.3f), new Color(0.98f, 0.85f, 0.45f), false);
            for (int i = 0; i < 5; i++)
                MaterialKit.Glow(PrimitiveType.Sphere, "Bulb", arch, new Vector3(-4f + i * 2f, 4.3f, -0.2f), Vector3.one * 0.3f, new Color(1f, 0.6f, 0.3f), 3f);
        }

        void BuildScenery(Transform root)
        {
            var s = new GameObject("Scenery").transform;
            s.SetParent(root, false);
            MaterialKit.Box("Grass", s, new Vector3(0, -0.1f, 0), new Vector3(320f, 0.2f, 240f), new Color(0.45f, 0.68f, 0.38f), false);

            var rng = new System.Random(7);
            int placed = 0;
            for (int attempt = 0; attempt < 600 && placed < 140; attempt++)
            {
                var pos = new Vector3((float)rng.NextDouble() * 200f - 100f, 0, (float)rng.NextDouble() * 150f - 75f);
                int near = Nearest(pos, 0, 0, Count - 1);
                if ((Point(near) - pos).magnitude < HalfWidth + 5f) continue;
                placed++;
                float h = 2f + (float)rng.NextDouble() * 3f;
                MaterialKit.Prim(PrimitiveType.Cylinder, "Trunk", s, pos + Vector3.up * h * 0.3f, new Vector3(0.4f, h * 0.3f, 0.4f), new Color(0.45f, 0.3f, 0.2f), false);
                var leafColor = Color.Lerp(new Color(0.3f, 0.6f, 0.3f), new Color(0.55f, 0.75f, 0.35f), (float)rng.NextDouble());
                MaterialKit.Prim(PrimitiveType.Sphere, "Leaves", s, pos + Vector3.up * (h * 0.75f), Vector3.one * (1.6f + h * 0.35f), leafColor, false);
            }
            foreach (var p in new[] { new Vector3(-120, 0, 90), new Vector3(30, 0, 120), new Vector3(130, 0, 40), new Vector3(-140, 0, -60) })
                MaterialKit.Prim(PrimitiveType.Sphere, "Hill", s, p, new Vector3(90f, 40f, 70f), new Color(0.5f, 0.7f, 0.45f), false);
        }
    }
}

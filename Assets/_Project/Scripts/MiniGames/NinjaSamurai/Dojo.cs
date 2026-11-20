using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Builds the dojo: a 40x40 walled courtyard with gates to the north and south (the
    /// ninjas' escape zones lie just outside them), pillars and paper screens for cover,
    /// and the crown in a glass cage at the center.
    /// ART: replace with a modelled dojo; keep the spawn/escape/guard positions.
    /// </summary>
    public sealed class Dojo
    {
        public readonly List<Vector3> NinjaSpawns = new() { new(-17f, 0, -3f), new(-17f, 0, 0f), new(-17f, 0, 3f) };
        public readonly List<Vector3> SamuraiSpawns = new() { new(10f, 0, -3f), new(10f, 0, 0f), new(10f, 0, 3f) };
        public readonly List<Vector3> EscapeZones = new() { new(0, 0, 25f), new(0, 0, -25f) };
        public const float EscapeRadius = 3.2f;
        public Bounds NavBounds = new(Vector3.zero, new Vector3(68f, 8f, 68f));
        public Vector3 PedestalTop = new(0, 1.15f, 0);

        static readonly Color Plaster = new(0.93f, 0.9f, 0.84f);
        static readonly Color DarkWood = new(0.32f, 0.22f, 0.16f);
        static readonly Color Torii = new(0.82f, 0.25f, 0.18f);

        Transform _root;

        public Vector3 CageAttackPoint(int index)
        {
            float a = (index * 137.5f + 20f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.3f;
        }

        public Vector3 GuardPost(int index)
        {
            float a = (index * 120f + 30f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4.8f;
        }

        public Vector3 NearestEscape(Vector3 from)
        {
            return (EscapeZones[0] - from).sqrMagnitude < (EscapeZones[1] - from).sqrMagnitude ? EscapeZones[0] : EscapeZones[1];
        }

        public static Dojo Build(Transform root)
        {
            var d = new Dojo { _root = root };
            d.BuildGround();
            d.BuildWalls();
            d.BuildCover();
            d.BuildCenter();
            return d;
        }

        void BuildGround()
        {
            var g = Group("Ground");
            MaterialKit.Box("Courtyard", g, new Vector3(0, -0.1f, 0), new Vector3(80f, 0.2f, 80f), new Color(0.55f, 0.58f, 0.42f));
            MaterialKit.Box("Floor", g, new Vector3(0, -0.095f, 0), new Vector3(40f, 0.2f, 40f), new Color(0.72f, 0.54f, 0.36f), false);
            for (int i = 0; i < 20; i++)
                MaterialKit.Box("Plank", g, new Vector3(-19f + i * 2f, 0.007f, 0), new Vector3(0.04f, 0.004f, 40f), new Color(0.6f, 0.44f, 0.29f), false);
            for (int x = -2; x <= 2; x++)
                for (int z = -2; z <= 2; z++)
                {
                    if (Mathf.Abs(x) + Mathf.Abs(z) == 0) continue;
                    var c = (x + z) % 2 == 0 ? new Color(0.72f, 0.75f, 0.5f) : new Color(0.8f, 0.78f, 0.56f);
                    MaterialKit.Box("Tatami", g, new Vector3(x * 2.2f, 0.01f, z * 2.2f), new Vector3(2.1f, 0.01f, 2.1f), c, false);
                }

            // Invisible outer boundary so nobody runs off into the void.
            foreach (var (pos, size) in new[]
            {
                (new Vector3(0, 2, 33), new Vector3(68, 4, 1)), (new Vector3(0, 2, -33), new Vector3(68, 4, 1)),
                (new Vector3(33, 2, 0), new Vector3(1, 4, 68)), (new Vector3(-33, 2, 0), new Vector3(1, 4, 68)),
            })
            {
                var b = new GameObject("Boundary");
                b.transform.SetParent(g, false);
                b.transform.position = pos;
                b.AddComponent<BoxCollider>().size = size;
            }

            // Escape zones (glowing green) beyond the north and south gates.
            foreach (var z in EscapeZones)
            {
                MaterialKit.Glow(PrimitiveType.Cylinder, "EscapeZone", g, z + Vector3.up * 0.02f, new Vector3(EscapeRadius * 2f, 0.02f, EscapeRadius * 2f), new Color(0.3f, 1f, 0.5f), 1.2f);
                MaterialKit.Prim(PrimitiveType.Cylinder, "EscapeBeam", g, z + Vector3.up * 3f, new Vector3(EscapeRadius * 1.6f, 3f, EscapeRadius * 1.6f), new Color(0.4f, 1f, 0.6f, 0.12f), false, MaterialKit.Glass);
                MaterialKit.PointLight(g, z + Vector3.up * 1.5f, new Color(0.4f, 1f, 0.6f), 8f, 1.5f);
            }

            // Distant trees for the evening silhouette.
            var rng = new System.Random(3);
            for (int i = 0; i < 40; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 36f + (float)rng.NextDouble() * 14f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = 4f + (float)rng.NextDouble() * 4f;
                MaterialKit.Prim(PrimitiveType.Cylinder, "Trunk", g, p + Vector3.up * h * 0.3f, new Vector3(0.5f, h * 0.3f, 0.5f), DarkWood, false);
                MaterialKit.Prim(PrimitiveType.Sphere, "Canopy", g, p + Vector3.up * h * 0.8f, new Vector3(3f, 2.4f, 3f) * (h / 6f),
                    (i % 3 == 0) ? new Color(0.95f, 0.65f, 0.75f) : new Color(0.35f, 0.5f, 0.32f), false);
            }
        }

        void BuildWalls()
        {
            var w = Group("Walls");
            const float H = 3f, T = 0.6f, E = 20f, Gap = 3f;
            void Wall(Vector3 center, Vector3 size)
            {
                MaterialKit.Box("Wall", w, center, size, Plaster);
                MaterialKit.Box("Beam", w, center + Vector3.up * (size.y / 2f + 0.1f), new Vector3(size.x + 0.2f, 0.2f, size.z + 0.2f), DarkWood, false);
            }
            float segLen = E - Gap;
            float segMid = Gap + segLen / 2f;
            foreach (float z in new[] { E, -E })
            {
                Wall(new Vector3(-segMid, H / 2, z), new Vector3(segLen, H, T));
                Wall(new Vector3(segMid, H / 2, z), new Vector3(segLen, H, T));

                // Torii-style gate.
                float zz = z + Mathf.Sign(z) * 1.2f;
                MaterialKit.Prim(PrimitiveType.Cylinder, "GatePost", w, new Vector3(-3.6f, 2.3f, zz), new Vector3(0.5f, 2.3f, 0.5f), Torii);
                MaterialKit.Prim(PrimitiveType.Cylinder, "GatePost", w, new Vector3(3.6f, 2.3f, zz), new Vector3(0.5f, 2.3f, 0.5f), Torii);
                MaterialKit.Box("GateTop", w, new Vector3(0, 4.7f, zz), new Vector3(9.4f, 0.4f, 0.6f), DarkWood, false);
                MaterialKit.Box("GateBeam", w, new Vector3(0, 4.0f, zz), new Vector3(8.2f, 0.3f, 0.4f), Torii, false);
            }
            Wall(new Vector3(E, H / 2, 0), new Vector3(T, H, E * 2f + T));
            Wall(new Vector3(-E, H / 2, 0), new Vector3(T, H, E * 2f + T));
        }

        void BuildCover()
        {
            var c = Group("Cover");
            foreach (var p in new[] { new Vector3(-7, 0, 7), new Vector3(7, 0, 7), new Vector3(-7, 0, -7), new Vector3(7, 0, -7), new Vector3(-12, 0, 9), new Vector3(12, 0, -9) })
            {
                MaterialKit.Box("Pillar", c, p + Vector3.up * 1.6f, new Vector3(0.8f, 3.2f, 0.8f), DarkWood);
                MaterialKit.Prim(PrimitiveType.Cylinder, "LanternPost", c, p + new Vector3(0.9f, 0.6f, 0), new Vector3(0.12f, 0.6f, 0.12f), DarkWood, false);
                MaterialKit.Glow(PrimitiveType.Sphere, "Lantern", c, p + new Vector3(0.9f, 1.35f, 0), new Vector3(0.45f, 0.55f, 0.45f), new Color(1f, 0.55f, 0.3f), 2.5f);
                MaterialKit.PointLight(c, p + new Vector3(0.9f, 1.6f, 0), new Color(1f, 0.6f, 0.35f), 7f, 1.3f);
            }

            void Screen(Vector3 center, float length, bool alongX)
            {
                var size = alongX ? new Vector3(length, 2.6f, 0.15f) : new Vector3(0.15f, 2.6f, length);
                MaterialKit.Box("Shoji", c, center + Vector3.up * 1.3f, size, new Color(0.97f, 0.94f, 0.86f));
                int bars = Mathf.RoundToInt(length / 1f);
                for (int i = 1; i < bars; i++)
                {
                    float off = -length / 2f + i * (length / bars);
                    var barPos = center + Vector3.up * 1.3f + (alongX ? new Vector3(off, 0, 0) : new Vector3(0, 0, off));
                    MaterialKit.Box("Bar", c, barPos, alongX ? new Vector3(0.05f, 2.6f, 0.2f) : new Vector3(0.2f, 2.6f, 0.05f), DarkWood, false);
                }
                MaterialKit.Box("Rail", c, center + Vector3.up * 2.65f, alongX ? new Vector3(length, 0.1f, 0.22f) : new Vector3(0.22f, 0.1f, length), DarkWood, false);
            }
            Screen(new Vector3(0, 0, 12f), 7f, true);
            Screen(new Vector3(0, 0, -12f), 7f, true);
            Screen(new Vector3(-10f, 0, 13f), 5f, false);
            Screen(new Vector3(10f, 0, -13f), 5f, false);
            Screen(new Vector3(-12f, 0, -6f), 4f, true);
            Screen(new Vector3(12f, 0, 6f), 4f, true);

            foreach (var (p, s) in new[] { (new Vector3(-5f, 0, 3.5f), new Vector3(2.4f, 1.1f, 1f)), (new Vector3(5f, 0, -3.5f), new Vector3(2.4f, 1.1f, 1f)), (new Vector3(-14f, 0, 4f), new Vector3(1.2f, 1.2f, 1.2f)), (new Vector3(14f, 0, -4f), new Vector3(1.2f, 1.2f, 1.2f)) })
                MaterialKit.Box("Crate", c, p + Vector3.up * s.y / 2f, s, new Color(0.6f, 0.45f, 0.3f));
        }

        void BuildCenter()
        {
            var c = Group("Center");
            MaterialKit.Prim(PrimitiveType.Cylinder, "Dais", c, new Vector3(0, 0.06f, 0), new Vector3(7f, 0.06f, 7f), new Color(0.55f, 0.38f, 0.26f));
            MaterialKit.Prim(PrimitiveType.Cylinder, "Pedestal", c, new Vector3(0, 0.5f, 0), new Vector3(0.8f, 0.5f, 0.8f), new Color(0.9f, 0.88f, 0.82f));
            MaterialKit.Prim(PrimitiveType.Cylinder, "Cushion", c, new Vector3(0, 1.03f, 0), new Vector3(0.75f, 0.04f, 0.75f), new Color(0.75f, 0.15f, 0.2f), false);
        }

        Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_root, false);
            return t;
        }
    }
}

using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>
    /// Dresses the kart track in layers for depth:
    ///   far:  snow-capped low-poly mountains, the ocean with sailboats, drifting clouds, hot-air balloons
    ///   mid:  pine and round-tree forests, palms on the beach, a lighthouse, rocks, hills
    ///   near: rumble strips, a grandstand with a cheering crowd, bunting, tire stacks
    /// ART: replace with a modelled environment; the track centerline is all the race needs.
    /// </summary>
    public static class KartScenery
    {
        const float ShoreZ = -46f;

        static readonly Color Grass = new(0.47f, 0.71f, 0.42f);
        static readonly Color Sand = new(0.95f, 0.87f, 0.66f);
        static readonly Color Sea = new(0.25f, 0.62f, 0.8f);
        static readonly Color Trunk = new(0.47f, 0.33f, 0.24f);

        public static void Build(Transform root, KartTrack track)
        {
            var rng = new System.Random(42);
            var s = new GameObject("Scenery").transform;
            s.SetParent(root, false);

            Ground(s, rng);
            Ocean(s, rng);
            Mountains(s, rng);
            Forest(s, track, rng);
            Beach(s, rng);
            RumbleStrips(s, track);
            Grandstand(s, track, rng);
            Bunting(s, track);
            TireStacks(s, track, rng);
            Sky(s, rng);
        }

        static float R(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static void Ground(Transform s, System.Random rng)
        {
            MaterialKit.Box("Grass", s, new Vector3(0, -0.1f, 80f), new Vector3(700f, 0.2f, 260f), Grass, false);
            for (int i = 0; i < 40; i++)
            {
                var c = Color.Lerp(Grass * 0.9f, new Color(0.6f, 0.78f, 0.45f), (float)rng.NextDouble());
                c.a = 1f;
                MaterialKit.Prim(PrimitiveType.Cylinder, "Patch", s, new Vector3(R(rng, -140, 140), 0.005f, R(rng, -40, 120)), new Vector3(R(rng, 8, 22), 0.005f, R(rng, 8, 22)), c, false);
            }
            // Rolling hills in the middle distance.
            for (int i = 0; i < 14; i++)
            {
                float a = R(rng, 0.15f, Mathf.PI - 0.15f);
                float d = R(rng, 85f, 120f);
                var p = new Vector3(Mathf.Cos(a) * d * 1.3f, -2f, Mathf.Sin(a) * d * 0.9f + 10f);
                MeshKit.Spawn(MeshKit.Sphere(9, 5), "Hill", s, p, new Vector3(R(rng, 30, 55), R(rng, 12, 22), R(rng, 25, 40)),
                    Color.Lerp(new Color(0.42f, 0.66f, 0.4f), new Color(0.55f, 0.74f, 0.45f), (float)rng.NextDouble()));
            }
        }

        static void Ocean(Transform s, System.Random rng)
        {
            MaterialKit.Box("Beach", s, new Vector3(0, -0.06f, ShoreZ - 7f), new Vector3(700f, 0.2f, 16f), Sand, false);
            MaterialKit.Box("WetSand", s, new Vector3(0, -0.07f, ShoreZ - 15.5f), new Vector3(700f, 0.2f, 3f), Sand * 0.85f + new Color(0, 0, 0, 0.15f), false);
            MaterialKit.Box("Sea", s, new Vector3(0, -0.25f, ShoreZ - 200f), new Vector3(900f, 0.2f, 370f), Sea, false);
            MaterialKit.Box("DeepSea", s, new Vector3(0, -0.22f, ShoreZ - 260f), new Vector3(900f, 0.2f, 250f), Sea * 0.8f + new Color(0, 0, 0, 0.2f), false);

            var waves = new GameObject("Waves").AddComponent<Waves>();
            waves.transform.SetParent(s, false);
            for (int i = 0; i < 46; i++)
            {
                var foam = MaterialKit.Box("Foam", waves.transform, new Vector3(R(rng, -160, 160), -0.12f, ShoreZ - R(rng, 17, 30)),
                    new Vector3(R(rng, 6, 14), 0.06f, 0.35f), new Color(0.95f, 0.98f, 1f), false);
                waves.Add(foam.transform);
            }

            // Sailboats.
            for (int i = 0; i < 3; i++)
            {
                var boat = new GameObject("Sailboat").transform;
                boat.SetParent(s, false);
                boat.localPosition = new Vector3(R(rng, -120, 120), 0f, ShoreZ - R(rng, 60, 140));
                boat.localRotation = Quaternion.Euler(0, R(rng, 0, 360), 0);
                MaterialKit.Box("Hull", boat, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.8f, 5f), new Color(0.95f, 0.92f, 0.86f), false);
                MaterialKit.Box("Stripe", boat, new Vector3(0, 0.45f, 0), new Vector3(1.65f, 0.15f, 5.05f), new Color(0.85f, 0.35f, 0.35f), false);
                MaterialKit.Box("Mast", boat, new Vector3(0, 3.5f, 0.3f), new Vector3(0.15f, 6f, 0.15f), Trunk, false);
                MeshKit.Spawn(MeshKit.Cone(3), "Sail", boat, new Vector3(0, 1.0f, 0.1f), new Vector3(0.2f, 6f, 4f), Color.white);
                boat.gameObject.AddComponent<Bob>().Amplitude = 0.25f;
            }

            // Lighthouse on rocks.
            var lh = new GameObject("Lighthouse").transform;
            lh.SetParent(s, false);
            lh.localPosition = new Vector3(95f, 0, ShoreZ - 18f);
            for (int i = 0; i < 6; i++)
                MeshKit.Spawn(MeshKit.Sphere(6, 4, 0.5f, i), "Rock", lh, new Vector3(R(rng, -5, 5), 0.5f, R(rng, -5, 5)), Vector3.one * R(rng, 3, 6), new Color(0.55f, 0.53f, 0.56f));
            for (int i = 0; i < 6; i++)
            {
                float radius = 2.6f - i * 0.22f;
                MaterialKit.Prim(PrimitiveType.Cylinder, "Tier", lh, new Vector3(0, 2f + i * 2.4f, 0), new Vector3(radius, 1.2f, radius),
                    i % 2 == 0 ? new Color(0.96f, 0.95f, 0.92f) : new Color(0.86f, 0.3f, 0.28f), false);
            }
            MaterialKit.Glow(PrimitiveType.Cylinder, "Lamp", lh, new Vector3(0, 16.3f, 0), new Vector3(1.8f, 1f, 1.8f), new Color(1f, 0.9f, 0.55f), 2f);
            MeshKit.Spawn(MeshKit.Cone(8), "Roof", lh, new Vector3(0, 17.3f, 0), new Vector3(2.6f, 2f, 2.6f), new Color(0.86f, 0.3f, 0.28f));
            var beam = MaterialKit.Prim(PrimitiveType.Cube, "Beam", lh, new Vector3(0, 16.3f, 0), new Vector3(0.6f, 0.6f, 30f), new Color(1f, 0.95f, 0.7f, 0.18f), false, MaterialKit.Glass);
            beam.AddComponent<Spin>().DegreesPerSecond = 40f;
        }

        static void Mountains(Transform s, System.Random rng)
        {
            var palette = new[] { new Color(0.55f, 0.55f, 0.7f), new Color(0.48f, 0.52f, 0.66f), new Color(0.6f, 0.58f, 0.72f), new Color(0.45f, 0.58f, 0.6f) };
            for (int i = 0; i < 16; i++)
            {
                // A ring of peaks behind the track, open to the ocean in the south.
                float a = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, i / 15f) + R(rng, -0.08f, 0.08f);
                float d = R(rng, 190f, 270f);
                var p = new Vector3(Mathf.Cos(a) * d * 1.25f, -1f, Mathf.Sin(a) * d * 0.95f + 20f);
                float radius = R(rng, 70f, 130f), height = R(rng, 60f, 120f);
                var col = palette[i % palette.Length];
                MeshKit.Spawn(MeshKit.Cone(7), "Mountain", s, p, new Vector3(radius, height, radius), col, Quaternion.Euler(0, R(rng, 0, 360), 0));
                float capH = height * 0.32f;
                MeshKit.Spawn(MeshKit.Cone(7), "SnowCap", s, p + Vector3.up * (height - capH - 0.5f), new Vector3(radius * 0.33f, capH + 0.6f, radius * 0.33f),
                    new Color(0.97f, 0.97f, 1f), Quaternion.Euler(0, R(rng, 0, 360), 0));
            }
        }

        static void Forest(Transform s, KartTrack track, System.Random rng)
        {
            int placed = 0;
            for (int attempt = 0; attempt < 2500 && placed < 260; attempt++)
            {
                var pos = new Vector3(R(rng, -150, 150), 0, R(rng, ShoreZ + 4f, 140));
                int near = track.Nearest(pos, 0, 0, track.Count - 1);
                if ((track.Point(near) - pos).magnitude < track.HalfWidth + 7f) continue;
                if (Mathf.Abs(pos.x + 18f) < 14f && pos.z < -14f && pos.z > -30f) continue; // grandstand area
                placed++;
                float size = R(rng, 0.8f, 1.9f) * (pos.magnitude > 80f ? 1.4f : 1f);
                if (rng.NextDouble() < 0.55) Pine(s, pos, size, rng);
                else RoundTree(s, pos, size, rng);
            }
            for (int i = 0; i < 40; i++)
            {
                var pos = new Vector3(R(rng, -150, 150), 0, R(rng, ShoreZ, 140));
                int near = track.Nearest(pos, 0, 0, track.Count - 1);
                if ((track.Point(near) - pos).magnitude < track.HalfWidth + 4f) continue;
                MeshKit.Spawn(MeshKit.Sphere(6, 4, 0.55f, i), "Rock", s, pos + Vector3.up * 0.3f, new Vector3(R(rng, 1, 3), R(rng, 0.8f, 2), R(rng, 1, 3)),
                    Color.Lerp(new Color(0.58f, 0.56f, 0.6f), new Color(0.7f, 0.68f, 0.7f), (float)rng.NextDouble()), Quaternion.Euler(0, R(rng, 0, 360), 0));
            }
        }

        static void Pine(Transform s, Vector3 pos, float size, System.Random rng)
        {
            var t = new GameObject("Pine").transform;
            t.SetParent(s, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * size;
            MaterialKit.Prim(PrimitiveType.Cylinder, "Trunk", t, new Vector3(0, 1f, 0), new Vector3(0.6f, 1f, 0.6f), Trunk, false);
            var green = Color.Lerp(new Color(0.22f, 0.48f, 0.36f), new Color(0.3f, 0.58f, 0.38f), (float)rng.NextDouble());
            for (int i = 0; i < 3; i++)
                MeshKit.Spawn(MeshKit.Cone(7), "Tier", t, new Vector3(0, 1.6f + i * 1.9f, 0), new Vector3(5.2f - i * 1.3f, 3.6f - i * 0.4f, 5.2f - i * 1.3f),
                    green * (1f - i * 0.04f) + new Color(0, 0, 0, i * 0.04f), Quaternion.Euler(0, R(rng, 0, 60), 0));
        }

        static void RoundTree(Transform s, Vector3 pos, float size, System.Random rng)
        {
            var t = new GameObject("Tree").transform;
            t.SetParent(s, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * size;
            MaterialKit.Prim(PrimitiveType.Cylinder, "Trunk", t, new Vector3(0, 1.5f, 0), new Vector3(0.7f, 1.5f, 0.7f), Trunk, false);
            bool blossom = rng.NextDouble() < 0.18;
            var leaf = blossom ? new Color(0.97f, 0.7f, 0.78f) : Color.Lerp(new Color(0.38f, 0.65f, 0.36f), new Color(0.55f, 0.76f, 0.38f), (float)rng.NextDouble());
            MeshKit.Spawn(MeshKit.Sphere(7, 5), "Canopy", t, new Vector3(0, 4.6f, 0), new Vector3(5f, 4.4f, 5f), leaf);
            MeshKit.Spawn(MeshKit.Sphere(7, 5), "Canopy2", t, new Vector3(1.4f, 3.8f, 0.6f), new Vector3(3.2f, 2.8f, 3.2f), leaf * 0.93f + new Color(0, 0, 0, 0.07f));
            MeshKit.Spawn(MeshKit.Sphere(7, 5), "Canopy3", t, new Vector3(-1.2f, 4.0f, -0.8f), new Vector3(3f, 2.6f, 3f), leaf * 1.05f);
        }

        static void Beach(Transform s, System.Random rng)
        {
            for (int i = 0; i < 16; i++)
            {
                var pos = new Vector3(R(rng, -120, 120), 0, ShoreZ - R(rng, 2, 11));
                if (Mathf.Abs(pos.x - 95f) < 12f) continue;
                Palm(s, pos, R(rng, 0.9f, 1.3f), rng);
            }
            // Beach umbrellas.
            var colors = new[] { new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.8f, 0.4f), new Color(0.5f, 0.75f, 0.95f) };
            for (int i = 0; i < 8; i++)
            {
                var pos = new Vector3(R(rng, -100, 80), 0, ShoreZ - R(rng, 4, 10));
                MaterialKit.Prim(PrimitiveType.Cylinder, "Pole", s, pos + Vector3.up * 1.2f, new Vector3(0.1f, 1.2f, 0.1f), Color.white, false);
                MeshKit.Spawn(MeshKit.Cone(8), "Umbrella", s, pos + Vector3.up * 2.2f, new Vector3(3f, 0.8f, 3f), colors[i % colors.Length]);
                MaterialKit.Box("Towel", s, pos + new Vector3(1.4f, 0.02f, 0.4f), new Vector3(1f, 0.02f, 2f), colors[(i + 1) % colors.Length], false);
            }
        }

        static void Palm(Transform s, Vector3 pos, float size, System.Random rng)
        {
            var t = new GameObject("Palm").transform;
            t.SetParent(s, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * size;
            t.localRotation = Quaternion.Euler(0, R(rng, 0, 360), 0);
            var p = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                var seg = MaterialKit.Prim(PrimitiveType.Cylinder, "Trunk", t, p + new Vector3(0, 0.6f, 0), new Vector3(0.5f - i * 0.04f, 0.6f, 0.5f - i * 0.04f), Trunk * (i % 2 == 0 ? 1f : 0.9f) + new Color(0, 0, 0, 0.1f), false);
                seg.transform.localRotation = Quaternion.Euler(0, 0, -i * 3f);
                p += new Vector3(i * 0.12f, 1.15f, 0);
            }
            for (int i = 0; i < 7; i++)
            {
                var leaf = MeshKit.Spawn(MeshKit.Sphere(6, 4), "Frond", t, p + new Vector3(0, 0.2f, 0), new Vector3(0.9f, 0.25f, 4.2f),
                    new Color(0.33f, 0.62f, 0.32f), Quaternion.Euler(25f, i * 51f, 0));
                leaf.transform.localPosition += leaf.transform.forward * 1.6f;
            }
            for (int i = 0; i < 3; i++)
                MeshKit.Spawn(MeshKit.Sphere(6, 4), "Coconut", t, p + new Vector3(Mathf.Cos(i * 2.1f) * 0.35f, -0.2f, Mathf.Sin(i * 2.1f) * 0.35f), Vector3.one * 0.4f, new Color(0.45f, 0.32f, 0.2f));
        }

        static void RumbleStrips(Transform s, KartTrack track)
        {
            var parent = new GameObject("Curbs").transform;
            parent.SetParent(s, false);
            for (int i = 0; i < track.Count; i++)
            {
                // Only where the track bends.
                float bend = Vector3.Angle(track.Tangent(i - 3), track.Tangent(i + 3));
                if (bend < 14f) continue;
                var a = track.Point(i);
                var b = track.Point(i + 1);
                var rot = Quaternion.LookRotation(b - a);
                var right = track.Right(i);
                var color = i % 2 == 0 ? new Color(0.92f, 0.28f, 0.26f) : Color.white;
                foreach (float side in new[] { -1f, 1f })
                {
                    var c = MaterialKit.Box("Curb", parent, (a + b) * 0.5f + right * side * (track.HalfWidth - 0.45f) + Vector3.up * 0.035f,
                        new Vector3(0.9f, 0.05f, (b - a).magnitude * 1.02f), color, false);
                    c.transform.rotation = rot;
                }
            }
        }

        static void Grandstand(Transform s, KartTrack track, System.Random rng)
        {
            int i0 = track.Count - 6;
            var p = track.Point(i0) - track.Right(i0) * (track.HalfWidth + 7f);
            var g = new GameObject("Grandstand").transform;
            g.SetParent(s, false);
            g.position = p;
            g.rotation = Quaternion.LookRotation(track.Right(i0));

            var crowd = g.gameObject.AddComponent<Crowd>();
            var shirt = new[] { new Color(0.95f, 0.5f, 0.45f), new Color(0.5f, 0.7f, 0.95f), new Color(0.98f, 0.82f, 0.4f), new Color(0.6f, 0.85f, 0.6f), new Color(0.8f, 0.6f, 0.95f), Color.white };
            var skin = new[] { new Color(0.96f, 0.82f, 0.7f), new Color(0.82f, 0.6f, 0.45f), new Color(0.55f, 0.38f, 0.26f) };
            for (int row = 0; row < 4; row++)
            {
                MaterialKit.Box("Step", g, new Vector3(0, 0.4f + row * 0.8f, -row * 1.4f), new Vector3(22f, 0.8f + row * 1.6f, 1.4f), new Color(0.72f, 0.74f, 0.8f) * (1f - row * 0.04f) + new Color(0, 0, 0, row * 0.04f));
                for (int k = 0; k < 16; k++)
                {
                    if (rng.NextDouble() < 0.2) continue;
                    var fan = new GameObject("Fan").transform;
                    fan.SetParent(g, false);
                    fan.localPosition = new Vector3(-10f + k * 1.3f + R(rng, -0.2f, 0.2f), 0.8f + row * 1.6f + 0.4f, -row * 1.4f);
                    MaterialKit.Prim(PrimitiveType.Capsule, "Body", fan, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.45f, 0.5f), shirt[rng.Next(shirt.Length)], false);
                    MaterialKit.Prim(PrimitiveType.Sphere, "Head", fan, new Vector3(0, 1.15f, 0), Vector3.one * 0.5f, skin[rng.Next(skin.Length)], false);
                    crowd.Add(fan);
                }
            }
            MaterialKit.Box("Roof", g, new Vector3(0, 8.2f, -2.5f), new Vector3(23f, 0.3f, 7f), new Color(0.9f, 0.4f, 0.38f));
            foreach (float x in new[] { -11f, 11f })
                MaterialKit.Box("Post", g, new Vector3(x, 4f, -5.4f), new Vector3(0.3f, 8f, 0.3f), Color.white);
            for (int k = 0; k < 8; k++)
                MaterialKit.Box("RoofStripe", g, new Vector3(-10.1f + k * 2.9f, 8.38f, -2.5f), new Vector3(1.45f, 0.05f, 7.02f), Color.white, false);
        }

        static void Bunting(Transform s, KartTrack track)
        {
            var colors = new[] { new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.82f, 0.4f), new Color(0.5f, 0.75f, 0.95f), new Color(0.6f, 0.85f, 0.6f) };
            for (int i = 6; i < track.Count; i += 9)
            {
                if (Vector3.Angle(track.Tangent(i - 3), track.Tangent(i + 3)) > 12f) continue; // straights only
                foreach (float side in new[] { -1f, 1f })
                {
                    var basePos = track.Point(i) + track.Right(i) * side * (track.HalfWidth + 1.4f);
                    MaterialKit.Prim(PrimitiveType.Cylinder, "Pole", s, basePos + Vector3.up * 2f, new Vector3(0.15f, 2f, 0.15f), Color.white, false);
                    var next = track.Point(i + 9) + track.Right(i + 9) * side * (track.HalfWidth + 1.4f);
                    for (int f = 1; f < 8; f++)
                    {
                        float t = f / 8f;
                        var pos = Vector3.Lerp(basePos, next, t) + Vector3.up * (3.9f - Mathf.Sin(t * Mathf.PI) * 0.8f);
                        MeshKit.Spawn(MeshKit.Cone(3), "Pennant", s, pos, new Vector3(0.6f, 0.7f, 0.08f), colors[f % colors.Length],
                            Quaternion.LookRotation(next - basePos) * Quaternion.Euler(0, 0, 180f));
                    }
                }
            }
        }

        static void TireStacks(Transform s, KartTrack track, System.Random rng)
        {
            for (int i = 0; i < track.Count; i += 7)
            {
                if (Vector3.Angle(track.Tangent(i - 4), track.Tangent(i + 4)) < 30f) continue;
                // Outside of the bend.
                float turn = Vector3.SignedAngle(track.Tangent(i - 4), track.Tangent(i + 4), Vector3.up);
                var side = turn > 0 ? -1f : 1f;
                var p = track.Point(i) + track.Right(i) * side * (track.HalfWidth + 2.2f);
                for (int k = 0; k < 3; k++)
                    MaterialKit.Prim(PrimitiveType.Cylinder, "Tire", s, p + Vector3.up * (0.2f + k * 0.4f), new Vector3(1.1f, 0.2f, 1.1f),
                        k % 2 == 0 ? new Color(0.15f, 0.15f, 0.17f) : new Color(0.92f, 0.3f, 0.28f), false);
            }
        }

        static void Sky(Transform s, System.Random rng)
        {
            var clouds = new GameObject("Clouds").transform;
            clouds.SetParent(s, false);
            for (int i = 0; i < 22; i++)
            {
                var c = new GameObject("Cloud").transform;
                c.SetParent(clouds, false);
                c.localPosition = new Vector3(R(rng, -250, 250), R(rng, 45, 85), R(rng, -150, 260));
                for (int k = 0; k < 5; k++)
                    MeshKit.Spawn(MeshKit.Sphere(7, 5), "Puff", c, new Vector3(R(rng, -9, 9), R(rng, -1.5f, 2f), R(rng, -4, 4)),
                        new Vector3(R(rng, 9, 16), R(rng, 6, 9), R(rng, 8, 12)), new Color(1f, 1f, 1f));
                c.gameObject.AddComponent<Drift>().Speed = R(rng, 1f, 3f);
            }

            var colors = new[] { new Color(0.95f, 0.45f, 0.45f), new Color(0.98f, 0.8f, 0.4f), new Color(0.6f, 0.5f, 0.9f) };
            for (int i = 0; i < 4; i++)
            {
                var b = new GameObject("Balloon").transform;
                b.SetParent(s, false);
                b.localPosition = new Vector3(R(rng, -90, 90), R(rng, 25, 40), R(rng, 40, 110));
                MeshKit.Spawn(MeshKit.Sphere(8, 6), "Envelope", b, new Vector3(0, 4f, 0), new Vector3(7f, 8f, 7f), colors[i % colors.Length]);
                MeshKit.Spawn(MeshKit.Sphere(8, 6), "Band", b, new Vector3(0, 4f, 0), new Vector3(7.1f, 2f, 7.1f), Color.white);
                MaterialKit.Box("Basket", b, new Vector3(0, -1.2f, 0), new Vector3(1.4f, 1f, 1.4f), Trunk, false);
                foreach (var dx in new[] { -0.6f, 0.6f })
                    MaterialKit.Box("Rope", b, new Vector3(dx, 0.4f, 0), new Vector3(0.05f, 2.4f, 0.05f), Trunk, false);
                b.gameObject.AddComponent<Bob>().Amplitude = 1.2f;
                b.gameObject.AddComponent<Drift>().Speed = 0.8f;
            }
        }
    }

    /// <summary>Foam lines sliding up the beach and fading.</summary>
    public sealed class Waves : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 home, float phase)> _foam = new();
        public void Add(Transform t) => _foam.Add((t, t.localPosition, Random.value * 10f));

        void Update()
        {
            foreach (var (t, home, phase) in _foam)
            {
                float k = (Time.time * 0.25f + phase) % 1f;
                t.localPosition = home + new Vector3(0, 0, k * 6f);
                t.localScale = new Vector3(t.localScale.x, 0.06f, Mathf.Lerp(0.6f, 0.05f, k));
            }
        }
    }

    public sealed class Bob : MonoBehaviour
    {
        public float Amplitude = 0.3f, Speed = 0.6f;
        Vector3 _home;
        float _phase;
        void Start() { _home = transform.localPosition; _phase = Random.value * 10f; }
        void Update()
        {
            transform.localPosition = new Vector3(transform.localPosition.x, _home.y + Mathf.Sin(Time.time * Speed + _phase) * Amplitude, transform.localPosition.z);
            transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * Speed * 0.7f + _phase) * 2f, transform.localEulerAngles.y, Mathf.Cos(Time.time * Speed * 0.8f + _phase) * 2f);
        }
    }

    public sealed class Drift : MonoBehaviour
    {
        public float Speed = 2f;
        void Update()
        {
            var p = transform.localPosition;
            p.x += Speed * Time.deltaTime;
            if (p.x > 280f) p.x = -280f;
            transform.localPosition = p;
        }
    }

    public sealed class Spin : MonoBehaviour
    {
        public float DegreesPerSecond = 30f;
        void Update() => transform.Rotate(0, DegreesPerSecond * Time.deltaTime, 0, Space.World);
    }

    /// <summary>Grandstand fans bouncing; they go wild when a kart passes.</summary>
    public sealed class Crowd : MonoBehaviour
    {
        readonly List<(Transform t, Vector3 home, float phase)> _fans = new();
        public void Add(Transform t) => _fans.Add((t, t.localPosition, Random.value * 10f));

        void Update()
        {
            float excitement = 0.08f;
            foreach (var k in RaceManager.ActiveKarts)
                if (k != null && (k.transform.position - transform.position).sqrMagnitude < 30f * 30f) excitement = 0.35f;
            foreach (var (t, home, phase) in _fans)
                t.localPosition = home + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * (5f + excitement * 10f) + phase)) * excitement;
        }
    }
}

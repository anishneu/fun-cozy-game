using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>
    /// The kart's look and its little animations: chunky low-poly body painted in the driver's
    /// colors, wheels that spin and steer, headlights, a racing number, exhaust pipes with
    /// boost flames, a back flag, and dust puffs when drifting or boosting.
    /// ART: replace Build() with a modelled kart; keep the wheel pivots for the animation.
    /// </summary>
    public sealed class KartVisual : MonoBehaviour
    {
        KartController _kart;
        readonly List<Transform> _wheels = new();
        readonly List<Transform> _steer = new();
        readonly List<Transform> _flames = new();
        readonly List<(Transform t, MeshRenderer r)> _dust = new();
        Transform _flag;
        float _wheelSpin, _dustTimer;
        int _dustNext;

        static readonly Color Rubber = new(0.13f, 0.13f, 0.15f);
        static readonly Color Metal = new(0.72f, 0.74f, 0.8f);

        public static KartVisual Build(Transform body, KartController kart, Color paint, Color trim, int number)
        {
            var v = body.gameObject.AddComponent<KartVisual>();
            v._kart = kart;
            v.BuildParts(body, paint, trim, number);
            return v;
        }

        void BuildParts(Transform b, Color paint, Color trim, int number)
        {
            var dark = new Color(paint.r * 0.75f, paint.g * 0.75f, paint.b * 0.75f);

            // Chassis: a low tub, side pods, rounded nose and a rear engine cover.
            MaterialKit.Box("Floor", b, new Vector3(0, 0.2f, 0), new Vector3(1.15f, 0.12f, 2.1f), new Color(0.2f, 0.2f, 0.24f), false);
            MaterialKit.Box("Tub", b, new Vector3(0, 0.36f, -0.1f), new Vector3(1.0f, 0.26f, 1.4f), paint, false);
            foreach (float x in new[] { -0.56f, 0.56f })
            {
                MeshKit.Spawn(MeshKit.Sphere(8, 5), "SidePod", b, new Vector3(x, 0.36f, -0.05f), new Vector3(0.38f, 0.3f, 1.2f), dark);
                MaterialKit.Box("Stripe", b, new Vector3(x * 1.02f, 0.42f, -0.05f), new Vector3(0.05f, 0.07f, 1.0f), trim, false);
            }
            MeshKit.Spawn(MeshKit.Sphere(8, 5), "Nose", b, new Vector3(0, 0.34f, 0.82f), new Vector3(0.95f, 0.36f, 0.9f), paint);
            MaterialKit.Box("Bumper", b, new Vector3(0, 0.24f, 1.18f), new Vector3(1.4f, 0.14f, 0.16f), trim, false);
            MaterialKit.Box("Engine", b, new Vector3(0, 0.5f, -0.88f), new Vector3(0.8f, 0.34f, 0.5f), new Color(0.3f, 0.3f, 0.34f), false);
            MaterialKit.Box("Spoiler", b, new Vector3(0, 0.88f, -1.02f), new Vector3(1.3f, 0.07f, 0.34f), trim, false);
            foreach (float x in new[] { -0.4f, 0.4f })
                MaterialKit.Box("SpoilerPost", b, new Vector3(x, 0.72f, -1.0f), new Vector3(0.07f, 0.3f, 0.12f), dark, false);

            // Racing number on the nose.
            MaterialKit.Prim(PrimitiveType.Cylinder, "NumberDisc", b, new Vector3(0, 0.53f, 0.86f), new Vector3(0.36f, 0.01f, 0.36f), Color.white, false)
                .transform.localRotation = Quaternion.Euler(-14f, 0, 0);
            for (int i = 0; i < Mathf.Clamp(number, 1, 6); i++)
                MaterialKit.Box("Pip", b, new Vector3(-0.1f + (i % 3) * 0.1f, 0.545f, 0.8f + (i / 3) * 0.1f), new Vector3(0.06f, 0.02f, 0.06f), Rubber, false);

            // Headlights.
            foreach (float x in new[] { -0.32f, 0.32f })
                MaterialKit.Glow(PrimitiveType.Sphere, "Headlight", b, new Vector3(x, 0.4f, 1.18f), new Vector3(0.18f, 0.14f, 0.08f), new Color(1f, 0.95f, 0.75f), 3f);

            // Seat + steering wheel.
            MaterialKit.Box("Seat", b, new Vector3(0, 0.62f, -0.42f), new Vector3(0.62f, 0.5f, 0.14f), new Color(0.22f, 0.2f, 0.24f), false);
            MaterialKit.Box("Column", b, new Vector3(0, 0.6f, 0.4f), new Vector3(0.06f, 0.06f, 0.4f), Metal, false).transform.localRotation = Quaternion.Euler(-35f, 0, 0);
            MaterialKit.Prim(PrimitiveType.Cylinder, "SteeringWheel", b, new Vector3(0, 0.72f, 0.28f), new Vector3(0.36f, 0.02f, 0.36f), Rubber, false)
                .transform.localRotation = Quaternion.Euler(-55f, 0, 0);

            // Exhausts + boost flames.
            foreach (float x in new[] { -0.25f, 0.25f })
            {
                var pipe = MaterialKit.Prim(PrimitiveType.Cylinder, "Exhaust", b, new Vector3(x, 0.48f, -1.15f), new Vector3(0.14f, 0.16f, 0.14f), Metal, false);
                pipe.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var flame = MeshKit.Spawn(MeshKit.Cone(6), "Flame", b, new Vector3(x, 0.48f, -1.3f), new Vector3(0.22f, 0.7f, 0.22f),
                    new Color(1f, 0.6f, 0.2f), Quaternion.Euler(-90f, 0, 0), material: MaterialKit.Emissive);
                flame.SetActive(false);
                _flames.Add(flame.transform);
            }

            // Wheels with hubcaps; the front pair steers.
            foreach (var p in new[] { new Vector3(-0.72f, 0.26f, 0.68f), new Vector3(0.72f, 0.26f, 0.68f), new Vector3(-0.72f, 0.26f, -0.66f), new Vector3(0.72f, 0.26f, -0.66f) })
            {
                var pivot = new GameObject("WheelPivot").transform;
                pivot.SetParent(b, false);
                pivot.localPosition = p;
                var spin = new GameObject("Spin").transform;
                spin.SetParent(pivot, false);
                bool rear = p.z < 0;
                float d = rear ? 0.56f : 0.5f;
                MaterialKit.Prim(PrimitiveType.Cylinder, "Tire", spin, Vector3.zero, new Vector3(d, 0.14f, d), Rubber, false)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90f);
                MaterialKit.Prim(PrimitiveType.Cylinder, "Hub", spin, new Vector3(Mathf.Sign(p.x) * 0.1f, 0, 0), new Vector3(d * 0.5f, 0.03f, d * 0.5f), trim, false)
                    .transform.localRotation = Quaternion.Euler(0, 0, 90f);
                MaterialKit.Box("Spoke", spin, new Vector3(Mathf.Sign(p.x) * 0.12f, 0, 0), new Vector3(0.02f, d * 0.45f, 0.05f), Metal, false);
                MeshKit.Spawn(MeshKit.Sphere(8, 4), "Fender", b, p + new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.32f, d * 1.1f), dark);
                _wheels.Add(spin);
                if (!rear) _steer.Add(pivot);
            }

            // Little flag on a whip antenna.
            MaterialKit.Box("Antenna", b, new Vector3(-0.42f, 1.1f, -0.95f), new Vector3(0.025f, 1.0f, 0.025f), Metal, false);
            _flag = new GameObject("FlagPivot").transform;
            _flag.SetParent(b, false);
            _flag.localPosition = new Vector3(-0.42f, 1.5f, -0.95f);
            MeshKit.Spawn(MeshKit.Cone(3), "Flag", _flag, new Vector3(0, 0, -0.18f), new Vector3(0.05f, 0.4f, 0.28f), trim, Quaternion.Euler(-90f, 0, 0));

            // Kart shadow.
            var shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(b, false);
            shadow.transform.localPosition = new Vector3(0, 0.03f, 0);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            shadow.transform.localScale = new Vector3(1.9f, 3.0f, 1f);
            shadow.sprite = SpriteKit.ShadowBlob;
            shadow.color = new Color(0.05f, 0.05f, 0.1f, 0.45f);
            shadow.sortingOrder = -120;

            // Dust puff pool (world space).
            for (int i = 0; i < 14; i++)
            {
                var puff = MeshKit.Spawn(MeshKit.Sphere(6, 4), "Dust", null, Vector3.zero, Vector3.one * 0.4f, new Color(0.85f, 0.8f, 0.72f, 0f), material: MaterialKit.Glass);
                MaterialKit.Matte(puff.GetComponent<MeshRenderer>());
                puff.SetActive(false);
                _dust.Add((puff.transform, puff.GetComponent<MeshRenderer>()));
            }
        }

        void Update()
        {
            if (_kart == null) return;
            float dt = Time.deltaTime;
            float speed = _kart.Speed;
            float steer = _kart.Input != null ? Mathf.Clamp(_kart.Input.Steer, -1f, 1f) : 0f;

            _wheelSpin += speed / 0.26f * Mathf.Rad2Deg * dt;
            foreach (var w in _wheels) w.localRotation = Quaternion.Euler(_wheelSpin, 0, 0);
            foreach (var p in _steer) p.localRotation = Quaternion.Euler(0, steer * 24f, 0);

            bool boosting = _kart.IsBoosting;
            foreach (var f in _flames)
            {
                if (f.gameObject.activeSelf != boosting) f.gameObject.SetActive(boosting);
                if (boosting) f.localScale = new Vector3(0.22f, 0.5f + Mathf.PerlinNoise(Time.time * 20f, f.localPosition.x * 10f) * 0.6f, 0.22f);
            }

            _flag.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * (6f + Mathf.Abs(speed) * 0.6f)) * 18f, 0);

            // Dust when boosting or turning hard at speed.
            _dustTimer -= dt;
            if (Mathf.Abs(speed) > 7f && boosting && _dustTimer <= 0f)
            {
                _dustTimer = 0.09f;
                var (t, r) = _dust[_dustNext];
                _dustNext = (_dustNext + 1) % _dust.Count;
                float side = (_dustNext % 2 == 0) ? -0.7f : 0.7f;
                t.position = transform.TransformPoint(new Vector3(side, 0.15f, -0.8f));
                t.localScale = Vector3.one * 0.12f;
                t.gameObject.SetActive(true);
            }
            foreach (var (t, r) in _dust)
            {
                if (!t.gameObject.activeSelf) continue;
                float s = t.localScale.x + dt * 1.1f;
                t.localScale = Vector3.one * s;
                t.position += Vector3.up * dt * 0.6f;
                float a = Mathf.Clamp01(1f - (s - 0.12f) / 0.45f) * 0.35f;
                MaterialKit.Paint(r, new Color(1f, 0.97f, 0.92f, a));
                if (a <= 0.01f) t.gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            foreach (var (t, _) in _dust) if (t != null) Destroy(t.gameObject);
        }
    }
}

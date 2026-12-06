using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.NinjaSamurai
{
    /// <summary>The glass cage around the crown. Ninjas break it with melee hits; left alone for a
    /// few seconds (the guards drove them off) the glass slowly knits back together.</summary>
    public sealed class CrownCage : MonoBehaviour
    {
        public float MaxHp = 25f;
        public float Hp { get; private set; }
        public bool Intact => Hp > 0f;
        /// <summary>Seconds without a strike before the glass starts to mend, and HP mended per second.</summary>
        public float MendDelay = 4f, MendPerSecond = 0.6f;
        /// <summary>Guards this close when it shatters are stunned by the flying glass, for this long.</summary>
        public float ShatterStunRadius = 3.6f, ShatterStun = 0.7f;
        float _lastStruckAt = -10f;

        readonly List<GameObject> _panels = new();
        NinjaSamuraiMatch _match;
        float _flashUntil;
        static readonly Color GlassColor = new(0.7f, 0.9f, 1f, 0.32f);

        public static CrownCage Build(Transform parent, NinjaSamuraiMatch match, float maxHp)
        {
            var go = new GameObject("CrownCage");
            go.transform.SetParent(parent, false);
            var cage = go.AddComponent<CrownCage>();
            cage._match = match;
            cage.MaxHp = maxHp;
            cage.Hp = maxHp;
            const float half = 1.6f, h = 3f;
            cage.Panel(new Vector3(0, h / 2, half), new Vector3(half * 2, h, 0.12f));
            cage.Panel(new Vector3(0, h / 2, -half), new Vector3(half * 2, h, 0.12f));
            cage.Panel(new Vector3(half, h / 2, 0), new Vector3(0.12f, h, half * 2));
            cage.Panel(new Vector3(-half, h / 2, 0), new Vector3(0.12f, h, half * 2));
            cage.Panel(new Vector3(0, h + 0.06f, 0), new Vector3(half * 2 + 0.1f, 0.12f, half * 2 + 0.1f));
            foreach (var c in new[] { new Vector3(half, 0, half), new Vector3(-half, 0, half), new Vector3(half, 0, -half), new Vector3(-half, 0, -half) })
                MaterialKit.Box("Post", go.transform, c + Vector3.up * 1.55f, new Vector3(0.14f, 3.1f, 0.14f), new Color(0.95f, 0.78f, 0.3f), false);
            return cage;
        }

        void Panel(Vector3 pos, Vector3 size)
        {
            var p = MaterialKit.Prim(PrimitiveType.Cube, "Glass", transform, pos, size, GlassColor, true, MaterialKit.Glass);
            _panels.Add(p);
        }

        public float DistanceFrom(Vector3 p)
        {
            var d = p - transform.position;
            d.y = 0;
            return Mathf.Max(0f, Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.z)) - 1.6f);
        }

        public void Damage(float amount, Fighter by)
        {
            if (!Intact) return;
            Hp -= amount;
            _lastStruckAt = Time.time;
            _flashUntil = Time.time + 0.12f;
            if (Hp <= 0f) Shatter(by);
        }

        /// <summary>The crown came home: the glass panels rise again with <paramref name="fraction"/> of their strength.</summary>
        public void Reseal(float fraction)
        {
            if (Intact) return;
            Hp = Mathf.Max(1f, MaxHp * fraction);
            _lastStruckAt = Time.time;
            _flashUntil = Time.time + 0.3f;
            foreach (var p in _panels) p.SetActive(true);
            CombatFx.FloorRing(transform.position, 3f, new Color(0.7f, 0.92f, 1f, 0.9f), 0.5f);
            _match.PlayNear(Sfx.CageHit, transform.position);
        }

        void Update()
        {
            if (!Intact) return;
            if (_match != null && _match.Playing && Hp < MaxHp && Time.time - _lastStruckAt > MendDelay)
                Hp = Mathf.Min(MaxHp, Hp + MendPerSecond * Time.deltaTime);
            var c = Time.time < _flashUntil ? new Color(1f, 1f, 1f, 0.6f) : Color.Lerp(new Color(1f, 0.6f, 0.6f, 0.45f), GlassColor, Hp / MaxHp);
            foreach (var p in _panels) MaterialKit.Paint(p.GetComponent<Renderer>(), c);
        }

        void Shatter(Fighter by)
        {
            foreach (var p in _panels) p.SetActive(false);
            for (int i = 0; i < 28; i++)
            {
                var pos = transform.position + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.3f, 3f), Random.Range(-1.6f, 1.6f));
                var shard = MaterialKit.Prim(PrimitiveType.Cube, "Shard", null, pos, Vector3.one * Random.Range(0.12f, 0.3f), GlassColor, true, MaterialKit.Glass);
                var rb = shard.AddComponent<Rigidbody>();
                rb.linearVelocity = (pos - transform.position).normalized * Random.Range(3f, 7f) + Vector3.up * 3f;
                rb.angularVelocity = Random.insideUnitSphere * 10f;
                shard.layer = 2; // Ignore Raycast
                Destroy(shard, 2.5f);
            }
            // Flying glass stuns nearby guards: the ninjas' window to grab the crown.
            foreach (var f in _match.Fighters)
                if (f.Team == CozyGame.Core.Team.Samurai && !f.IsDown && DistanceFrom(f.transform.position) < ShatterStunRadius)
                    f.Stun(ShatterStun);
            _match.OnCageBroken(by);
        }
    }

    /// <summary>The crown: sits on its pedestal, gets carried, gets dropped, gets returned.</summary>
    public sealed class Crown : MonoBehaviour
    {
        public enum State { OnPedestal, Carried, Dropped }

        public State Current { get; private set; } = State.OnPedestal;
        public Fighter Carrier { get; private set; }
        public Vector3 PedestalPos;
        public float DroppedReturnSeconds = 15f;

        float _droppedAt;
        Vector3 _dropPos;

        public static Crown Build(Transform parent, Vector3 pedestalTop)
        {
            var go = new GameObject("Crown");
            go.transform.SetParent(parent, false);
            var gold = new Color(1f, 0.8f, 0.25f);
            MaterialKit.Glow(PrimitiveType.Cylinder, "Band", go.transform, Vector3.zero, new Vector3(0.55f, 0.1f, 0.55f), gold, 1.3f);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f;
                var spike = MaterialKit.Glow(PrimitiveType.Cube, "Point", go.transform, new Vector3(Mathf.Cos(a) * 0.24f, 0.17f, Mathf.Sin(a) * 0.24f), new Vector3(0.09f, 0.22f, 0.09f), gold, 1.3f);
                spike.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                MaterialKit.Glow(PrimitiveType.Sphere, "Gem", go.transform, new Vector3(Mathf.Cos(a) * 0.24f, 0.3f, Mathf.Sin(a) * 0.24f), Vector3.one * 0.07f, new Color(0.9f, 0.2f, 0.3f), 2f);
            }
            MaterialKit.PointLight(go.transform, Vector3.up * 0.5f, new Color(1f, 0.85f, 0.4f), 4f, 1.5f);
            var crown = go.AddComponent<Crown>();
            crown.PedestalPos = pedestalTop;
            go.transform.position = pedestalTop;
            return crown;
        }

        public Vector3 Position => transform.position;

        public void PickUp(Fighter f)
        {
            Current = State.Carried;
            Carrier = f;
        }

        public void Drop(Vector3 at)
        {
            Current = State.Dropped;
            Carrier = null;
            _dropPos = new Vector3(at.x, 0.4f, at.z);
            _droppedAt = Time.time;
        }

        public void ReturnToPedestal()
        {
            Current = State.OnPedestal;
            Carrier = null;
        }

        void Update()
        {
            float bob = Mathf.Sin(Time.time * 2.5f) * 0.08f;
            switch (Current)
            {
                case State.OnPedestal:
                    transform.position = PedestalPos + Vector3.up * bob;
                    break;
                case State.Carried:
                    if (Carrier == null) { Drop(transform.position); break; }
                    transform.position = Carrier.transform.position + Vector3.up * (Carrier.Visual.TotalHeight + 0.45f);
                    break;
                case State.Dropped:
                    transform.position = _dropPos + Vector3.up * bob;
                    if (Time.time - _droppedAt > DroppedReturnSeconds)
                    {
                        ReturnToPedestal();
                        Toasts.Show("The crown returned to its pedestal.");
                    }
                    break;
            }
            transform.Rotate(0, 60f * Time.deltaTime, 0, Space.World);
        }
    }

    /// <summary>Smoke bomb cloud. Fighters inside can't be seen by bots or by the enemy team's name tags.</summary>
    public sealed class SmokeCloud : MonoBehaviour
    {
        static readonly List<SmokeCloud> Active = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();

        float _radius, _until, _born;
        readonly List<Transform> _puffs = new();

        public static bool Contains(Vector3 p)
        {
            foreach (var s in Active)
            {
                var d = p - s.transform.position;
                d.y = 0;
                if (d.magnitude < s._radius) return true;
            }
            return false;
        }

        public static void Spawn(Vector3 pos, float radius, float duration)
        {
            var go = new GameObject("SmokeCloud");
            go.transform.position = new Vector3(pos.x, 0, pos.z);
            var s = go.AddComponent<SmokeCloud>();
            s._radius = radius;
            s._born = Time.time;
            s._until = Time.time + duration;
            for (int i = 0; i < 9; i++)
            {
                var offset = new Vector3(Random.Range(-1f, 1f), Random.Range(0.3f, 1.2f), Random.Range(-1f, 1f)) * radius * 0.55f;
                var puff = MaterialKit.Prim(PrimitiveType.Sphere, "Puff", go.transform, offset, Vector3.one * radius * Random.Range(0.8f, 1.2f),
                    new Color(0.55f, 0.55f, 0.6f, 0.6f), false, MaterialKit.Glass);
                MaterialKit.Matte(puff.GetComponent<Renderer>());
                s._puffs.Add(puff.transform);
            }
            Active.Add(s);
        }

        void Update()
        {
            float life = Mathf.InverseLerp(_born, _until, Time.time);
            float alpha = life < 0.1f ? life / 0.1f : life > 0.8f ? (1f - life) / 0.2f : 1f;
            var cam = Camera.main;
            for (int i = 0; i < _puffs.Count; i++)
            {
                var p = _puffs[i];
                p.localPosition += new Vector3(Mathf.Sin(Time.time + i), 0.3f, Mathf.Cos(Time.time * 0.8f + i)) * (0.15f * Time.deltaTime);
                // Puffs thin out around the camera, so a cloud never blinds the player behind it.
                float near = 1f;
                if (cam != null)
                {
                    float r = p.localScale.x * 0.5f, d = Vector3.Distance(cam.transform.position, p.position);
                    near = Mathf.Lerp(0.12f, 1f, Mathf.Clamp01((d - r) / 3f));
                }
                MaterialKit.Paint(p.GetComponent<Renderer>(), new Color(0.6f, 0.6f, 0.66f, 0.4f * alpha * near));
            }
            if (Time.time > _until) Destroy(gameObject);
        }

        void OnDestroy() => Active.Remove(this);
    }

    /// <summary>Thrown shuriken. Hits the first enemy fighter, stops at walls.</summary>
    /// <summary>A thrown star: a spinning steel shuriken with a short trail, flying flat at chest height.</summary>
    public sealed class Projectile : MonoBehaviour
    {
        Fighter _owner;
        float _damage, _speed, _until;
        int _slot;
        Vector3 _dir;
        Transform _star;

        public static void Spawn(Fighter owner, Vector3 dir, float damage, float speed, float life, Color color, int slot = -1)
        {
            var go = new GameObject("Shuriken");
            go.transform.position = owner.Chest + dir * 0.7f;
            var p = go.AddComponent<Projectile>();
            p._owner = owner;
            p._dir = dir;
            p._damage = damage;
            p._speed = speed;
            p._slot = slot;
            p._until = Time.time + life;

            // the star faces the camera and spins
            var star = new GameObject("Star");
            star.transform.SetParent(go.transform, false);
            var sr = star.AddComponent<SpriteRenderer>();
            sr.sprite = CombatFx.Star;
            sr.color = Color.Lerp(color, Color.white, 0.25f);
            sr.sortingOrder = 92;
            star.transform.localScale = Vector3.one * (0.5f / Mathf.Max(0.01f, sr.sprite.bounds.size.x));
            p._star = star.transform;

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.startWidth = 0.18f;
            trail.endWidth = 0f;
            trail.material = TrailMaterial;
            trail.startColor = new Color(color.r, color.g, color.b, 0.7f);
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.numCapVertices = 2;
        }

        static Material _trailMat;
        static Material TrailMaterial => _trailMat != null ? _trailMat : _trailMat = new Material(Shader.Find("Sprites/Default"));

        void Update()
        {
            float step = _speed * Time.deltaTime;
            var cam = Camera.main;
            if (cam != null) _star.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, -Time.time * 1400f);
            if (Time.time > _until || _owner == null) { Destroy(gameObject); return; }

            foreach (var f in _owner.Match.Fighters)
            {
                if (f.Team == _owner.Team || f.IsDown) continue;
                var toF = f.Chest - transform.position;
                toF.y = 0f;
                float along = Vector3.Dot(toF, _dir);
                if (along < -0.3f || along > step + 0.3f) continue;
                if ((toF - _dir * along).magnitude < 0.55f)
                {
                    if (f.Dodging) continue;   // flies past a dodging target
                    // a perfect parry sends the star back at whoever threw it
                    bool reflect = f.PerfectGuard && Vector3.Dot(f.transform.forward, -_dir) > 0f;
                    if (f.TakeHit(_owner, _damage, _dir * 2.5f, _slot, true) || !reflect)
                    {
                        Destroy(gameObject);
                        return;
                    }
                    var thrower = _owner;
                    _owner = f;
                    _slot = -1;
                    _dir = thrower != null && !thrower.IsDown ? (thrower.Chest - transform.position).WithY(0f).normalized : -_dir;
                    _until = Time.time + 1.2f;
                    var sr = _star.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.color = new Color(1f, 0.85f, 0.45f);
                    break;
                }
            }

            // walls, pillars, the cage (not people: they're checked above)
            foreach (var hit in Physics.RaycastAll(transform.position, _dir, step, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponent<CharacterController>() != null || hit.collider.GetComponentInParent<Fighter>() != null) continue;
                CombatFx.Hit(hit.point, new Color(0.85f, 0.88f, 0.95f), 0.35f);
                Destroy(gameObject);
                return;
            }
            transform.position += _dir * step;
        }
    }
}

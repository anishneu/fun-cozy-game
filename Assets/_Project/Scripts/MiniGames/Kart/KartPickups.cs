using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>Spinning box that gives a random item to a kart without one, then respawns.</summary>
    public sealed class ItemBox : MonoBehaviour
    {
        Renderer _renderer;
        Collider _trigger;
        float _respawnAt;

        public static ItemBox Create(Transform parent, Vector3 position)
        {
            var go = MaterialKit.Glow(PrimitiveType.Cube, "ItemBox", parent, position + Vector3.up * 0.9f, Vector3.one * 1.1f, new Color(0.55f, 0.75f, 1f), 1.8f);
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = Vector3.one * 1.4f;
            var box = go.AddComponent<ItemBox>();
            box._renderer = go.GetComponent<Renderer>();
            box._trigger = col;
            return box;
        }

        void Update()
        {
            transform.Rotate(25f * Time.deltaTime, 70f * Time.deltaTime, 0);
            if (!_renderer.enabled && Time.time > _respawnAt)
            {
                _renderer.enabled = true;
                _trigger.enabled = true;
            }
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<KartController>() : null;
            if (kart == null) return;
            _renderer.enabled = false;
            _trigger.enabled = false;
            _respawnAt = Time.time + 4f;
            KartFx.Sparks(transform.position, 6f);
            if (kart.IsLocal) Audio.Play(Sfx.ItemBox);
            if (kart.HeldItem != null || kart.ItemRolling) return;
            // the further back you are, the more helpful the item (the HUD spins a roulette meanwhile)
            kart.GiveItem(KartItemSet.Instance.PickFor(kart));
        }
    }

    /// <summary>Glowing arrow pad on the road that gives a short boost.</summary>
    public sealed class BoostPad : MonoBehaviour
    {
        public static BoostPad Create(Transform parent, Vector3 position, Quaternion rotation)
        {
            var root = new GameObject("BoostPad");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, rotation);
            MaterialKit.Glow(PrimitiveType.Cube, "Pad", root.transform, new Vector3(0, 0.04f, 0), new Vector3(3.2f, 0.04f, 3.6f), new Color(1f, 0.55f, 0.15f), 1.5f);
            for (int i = 0; i < 3; i++)
            {
                var chev = MaterialKit.Glow(PrimitiveType.Cube, "Arrow", root.transform, new Vector3(0, 0.08f, -1f + i * 0.9f), new Vector3(1.6f, 0.02f, 0.25f), new Color(1f, 0.9f, 0.5f), 3f);
                chev.transform.localRotation = Quaternion.Euler(0, 0, 0);
            }
            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0, 0.5f, 0);
            col.size = new Vector3(3.2f, 1f, 3.6f);
            return root.AddComponent<BoostPad>();
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<KartController>() : null;
            if (kart == null) return;
            kart.Boost(1.1f, 1.4f);
            if (kart.IsLocal) Audio.Play(Sfx.Boost, 0.8f);
        }
    }

    /// <summary>Shell fired forward; bounces off barriers and spins out the first kart it hits.</summary>
    public sealed class ShellProjectile : MonoBehaviour
    {
        KartController _owner;
        ShellItem _def;
        Vector3 _dir;
        float _born;
        int _bounces;

        public static void Fire(KartController owner, ShellItem def)
        {
            var fwd = owner.transform.forward;
            var go = MaterialKit.Glow(PrimitiveType.Sphere, "Shell", null, owner.transform.position + fwd * 2.2f + Vector3.up * 0.45f, Vector3.one * 0.7f, def.color, 1.4f);
            var shell = go.AddComponent<ShellProjectile>();
            shell._owner = owner;
            shell._def = def;
            shell._dir = fwd;
            shell._born = Time.time;
            if (owner.IsLocal) Audio.Play(Sfx.ShellFire);
        }

        void FixedUpdate()
        {
            float step = _def.speed * Time.fixedDeltaTime;
            if (Time.time - _born > _def.lifetime) { Destroy(gameObject); return; }

            if (Physics.SphereCast(transform.position, 0.35f, _dir, out var hit, step, ~0, QueryTriggerInteraction.Ignore))
            {
                var kart = hit.collider.attachedRigidbody != null ? hit.collider.attachedRigidbody.GetComponent<KartController>() : null;
                if (kart != null)
                {
                    if (kart != _owner || Time.time - _born > 0.6f)
                    {
                        kart.TrySpin(_def.spinSeconds);
                        Destroy(gameObject);
                        return;
                    }
                    transform.position += _dir * step;
                    return;
                }
                var n = hit.normal;
                n.y = 0;
                if (n.sqrMagnitude < 0.001f) { Destroy(gameObject); return; }
                _dir = Vector3.Reflect(_dir, n.normalized).normalized;
                transform.position = hit.point + n.normalized * 0.4f + Vector3.up * (0.45f - hit.point.y);
                if (++_bounces > _def.maxBounces) Destroy(gameObject);
                return;
            }
            transform.position += _dir * step;
            transform.Rotate(0, 720f * Time.fixedDeltaTime, 0);
        }
    }
}

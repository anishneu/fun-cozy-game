using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>Drop a banana peel behind you; whoever drives over it spins out.</summary>
    public sealed class BananaItem : KartItem
    {
        public float spinSeconds = 1.1f;

        protected override IconKind DefaultIcon => IconKind.Drop;

        public override void Use(KartController user)
        {
            BananaPeel.Drop(user, spinSeconds);
            if (user.IsLocal) Audio.Play(Sfx.Banana);
        }

        /// <summary>Bots drop it when someone's right behind them.</summary>
        public override bool AiWantsToUse(KartController user) => user.Race.KartBehind(user, 14f) || Random.value < 0.01f;
    }

    /// <summary>The peel on the road: a little yellow curve that spins out the next kart over it.</summary>
    public sealed class BananaPeel : MonoBehaviour
    {
        KartController _owner;
        float _spin, _born;

        public static void Drop(KartController owner, float spinSeconds)
        {
            var root = new GameObject("BananaPeel");
            root.transform.position = owner.transform.position - owner.transform.forward * 2.4f + Vector3.up * 0.05f;
            root.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var yellow = new Color(1f, 0.86f, 0.22f);
            for (int i = -1; i <= 1; i++)
            {
                var piece = MaterialKit.Prim(PrimitiveType.Capsule, "Peel", root.transform, new Vector3(i * 0.28f, 0.14f, Mathf.Abs(i) * -0.12f),
                    new Vector3(0.22f, 0.32f, 0.22f), yellow, false);
                piece.transform.localRotation = Quaternion.Euler(80f, i * 35f, 0);
                var c = piece.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.9f;
            col.center = new Vector3(0, 0.5f, 0);
            var peel = root.AddComponent<BananaPeel>();
            peel._owner = owner;
            peel._spin = spinSeconds;
            peel._born = Time.time;
            Destroy(root, 40f);
        }

        void OnTriggerEnter(Collider other)
        {
            var kart = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<KartController>() : null;
            if (kart == null || (kart == _owner && Time.time - _born < 1f)) return;
            kart.TrySpin(_spin);
            KartFx.Dust(transform.position, Vector3.up, 1f);
            Destroy(gameObject);
        }
    }
}

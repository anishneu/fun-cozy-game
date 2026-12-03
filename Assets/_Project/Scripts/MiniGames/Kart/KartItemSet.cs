using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>Items that item boxes can give. Edit Resources/Data/Kart/ItemSet.asset.</summary>
    [CreateAssetMenu(menuName = "Cozy Central/Kart/Item Set", fileName = "ItemSet")]
    public sealed class KartItemSet : ScriptableObject
    {
        public const string ResourcePath = "Data/Kart/ItemSet";

        public List<KartItem> items = new();

        public static KartItemSet Instance => DataLoader.Load(ResourcePath, CreateDefault);

        public KartItem RandomItem() => items.Count == 0 ? null : items[Random.Range(0, items.Count)];

        static BananaItem _banana;
        static BubbleItem _bubble;

        /// <summary>
        /// An item for this kart: the leaders mostly get things to defend with (bananas, shells), the
        /// ones at the back things to catch up with (turbos, a bubble). Includes the asset's items
        /// plus the banana and the bubble.
        /// </summary>
        public KartItem PickFor(KartController kart)
        {
            if (_banana == null) { _banana = CreateInstance<BananaItem>(); _banana.name = _banana.displayName = "Banana"; _banana.color = new Color(1f, 0.88f, 0.25f); }
            if (_bubble == null) { _bubble = CreateInstance<BubbleItem>(); _bubble.name = _bubble.displayName = "Bubble"; _bubble.color = new Color(0.55f, 0.85f, 1f); }
            int racers = Mathf.Max(1, kart.Race != null ? kart.Race.Karts.Count : 1);
            float back = racers <= 1 ? 0.5f : (kart.Race.PositionOf(kart) - 1f) / (racers - 1f);   // 0 = first, 1 = last
            var pool = new List<(KartItem item, float weight)>();
            foreach (var it in items)
            {
                if (it == null) continue;
                float w = it is TurboItem ? Mathf.Lerp(10f, 45f, back) : it is ShellItem ? Mathf.Lerp(40f, 25f, back) : 20f;
                pool.Add((it, w));
            }
            pool.Add((_banana, Mathf.Lerp(40f, 8f, back)));
            pool.Add((_bubble, Mathf.Lerp(10f, 22f, back)));
            float total = 0f;
            foreach (var (_, w) in pool) total += w;
            float r = Random.value * total;
            foreach (var (it, w) in pool) { if ((r -= w) <= 0f) return it; }
            return pool[pool.Count - 1].item;
        }

        public static KartItemSet CreateDefault()
        {
            var set = CreateInstance<KartItemSet>();
            set.name = "ItemSet (default)";
            var turbo = CreateInstance<TurboItem>();
            turbo.name = turbo.displayName = "Turbo";
            turbo.color = new Color(1f, 0.6f, 0.2f);
            var shell = CreateInstance<ShellItem>();
            shell.name = shell.displayName = "Shell";
            shell.color = new Color(0.35f, 0.85f, 0.45f);
            set.items.Add(turbo);
            set.items.Add(shell);
            return set;
        }
    }
}

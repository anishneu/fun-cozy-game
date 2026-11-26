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

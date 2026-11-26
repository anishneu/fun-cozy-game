using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>Base class for kart items. Add a new item by subclassing and adding it to the ItemSet.</summary>
    public abstract class KartItem : ScriptableObject
    {
        public string displayName = "Item";
        public Color color = Color.white;
        [Tooltip("HUD icon. Leave as None to use the item's default.")]
        public IconKind icon;

        public IconKind Icon => icon != IconKind.None ? icon : DefaultIcon;
        protected virtual IconKind DefaultIcon => IconKind.Star;

        public abstract void Use(KartController user);

        /// <summary>Should an AI driver use this item right now?</summary>
        public virtual bool AiWantsToUse(KartController user) => true;
    }
}

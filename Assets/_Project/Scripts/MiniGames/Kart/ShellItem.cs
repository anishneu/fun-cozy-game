using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    [CreateAssetMenu(menuName = "Cozy Central/Kart/Shell Item", fileName = "Shell")]
    public sealed class ShellItem : KartItem
    {
        public float speed = 42f;
        public float lifetime = 4f;
        public float spinSeconds = 1.3f;
        public int maxBounces = 4;

        protected override IconKind DefaultIcon => IconKind.Shell;

        public override void Use(KartController user) => ShellProjectile.Fire(user, this);

        public override bool AiWantsToUse(KartController user) => user.Race.KartAhead(user, 35f);
    }
}

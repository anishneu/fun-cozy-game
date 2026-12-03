using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    /// <summary>A bubble around your kart that pops instead of the next spin-out (shell, banana, crash).</summary>
    public sealed class BubbleItem : KartItem
    {
        public float seconds = 9f;

        protected override IconKind DefaultIcon => IconKind.Shield;

        public override void Use(KartController user)
        {
            user.Shield(seconds);
            if (user.IsLocal) Audio.Play(Sfx.Shield);
        }

        public override bool AiWantsToUse(KartController user) => user.Race.KartBehind(user, 18f) || Random.value < 0.005f;
    }

}

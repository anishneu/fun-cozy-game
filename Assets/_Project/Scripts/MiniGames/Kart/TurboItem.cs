using System.Collections.Generic;
using CozyGame.Core;
using UnityEngine;

namespace CozyGame.Kart
{
    [CreateAssetMenu(menuName = "Cozy Central/Kart/Turbo Item", fileName = "Turbo")]
    public sealed class TurboItem : KartItem
    {
        public float seconds = 1.6f;
        public float power = 1.55f;

        protected override IconKind DefaultIcon => IconKind.Bolt;

        public override void Use(KartController user)
        {
            user.Boost(seconds, power);
            if (user.IsLocal) Audio.Play(Sfx.Boost);
        }

        public override bool AiWantsToUse(KartController user) => Mathf.Abs(user.Input.Steer) < 0.35f;
    }
}

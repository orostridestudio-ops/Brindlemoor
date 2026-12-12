using UnityEngine;

namespace Gloomdelve
{
    /// <summary>A clot the Wyrmheart flings: a lobbed shot (1) that tumbles in the air and bursts where it comes down,
    /// leaving nothing on the floor.</summary>
    public class Clot : BossShot
    {
        public SpriteAnim burstAnim;

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (burstAnim != null) Fx.PlayAnim(burstAnim, pos, 1f);
            Sfx.Play("splash", pos, 0.6f, 1.2f);
        }
    }
}

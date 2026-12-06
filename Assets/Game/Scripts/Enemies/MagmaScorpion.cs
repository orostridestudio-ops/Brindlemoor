using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: the magma scorpion - plates of basalt joined by glowing seams, its tail curled over its back
    /// with a molten sting. It walks the floors back and forth (the snake's patrol, Snake). When the player comes within
    /// reach it stops, draws its tail up high and the sting blazes, pincers open (the tell, 'biteWindup'), then strikes
    /// forward over its head: 1 harm. Two blows. Touching it does nothing; the lava does not burn it.
    /// </summary>
    public class MagmaScorpion : Snake
    {
        [Tooltip("Pictures: walking a / b, the tail up (the tell), the sting struck forward.")] public Sprite[] frames;
        float step;

        /// <summary>Tail drawn up, about to strike (the tell).</summary>
        public bool Telling => melee == MeleePhase.Windup;

        public override bool LavaProof => true;
        protected override string RearSound => "lava_hiss";

        protected override void OnMeleeWindup()
        {
            base.OnMeleeWindup();
            Fx.Sparks(new Vector2(pos.x - facing * 0.2f, pos.y + size.y + 0.3f), new Color(1f, 0.6f, 0.2f), 4, 1.5f);
        }

        public override void Tick(float dt)
        {
            step += dt * Mathf.Abs(vel.x);
            base.Tick(dt);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = melee == MeleePhase.Windup ? 2 : melee == MeleePhase.Strike ? 3
                  : (int)(step * 2.2f) % 2;
            sr.sprite = frames[f];
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Mossroot: a moss turtle. It plods along the floor, moss growing on its shell. Close by it draws its head back (the
    /// tell) and snaps - the snake's bite (Snake), 1 harm. Stomped, it pulls into its shell: no harm to it, but the turtle
    /// is now a shell on the floor (TurtleShell) - pick it up and throw it, and it slides along and knocks into whatever
    /// it meets. Left alone a few seconds the turtle comes out again. Two blows kill it. Touching it does nothing.
    /// </summary>
    public class MossTurtle : Snake
    {
        [Tooltip("Pictures: walking a / b, head drawn back (the tell), snapping.")] public Sprite[] frames;
        [Tooltip("What it turns into when stomped.")] public string shellId = "turtleshell";

        protected override string RearSound => "hiss";

        public override bool TakeDamage(in DamageInfo d)
        {
            if (!Dead && d.type == DamageType.Stomp && World != null)
            {
                // into its shell: the shell takes its place on the floor
                var s = World.SpawnById(shellId, pos) as Item;
                if (s != null)
                {
                    s.facing = facing;
                    Sfx.Play("thud", pos, 0.6f, 1.4f);
                    Fx.Dust(pos, 3);
                    Despawn();
                    return true;
                }
            }
            return base.TakeDamage(d);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = melee == MeleePhase.Windup ? 2 : melee == MeleePhase.Strike ? 3
                  : Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * 4f) % 2 : 0;
            sr.sprite = frames[f];
        }

        public bool Telling => melee == MeleePhase.Windup;
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A moss turtle pulled into its shell (MossTurtle). An item: pick it up and throw it - it slides far along the floor
    /// and knocks into what it meets (1 harm). Left lying still a few seconds, its eyes peek out (the warning), then the
    /// turtle comes out and walks again. While carried it stays in.
    /// </summary>
    public class TurtleShell : Item
    {
        [Tooltip("Seconds lying still before the turtle comes out.")] public float wakeTime = 3.5f;
        [Tooltip("For this last part of the wait its eyes peek out.")] public float peekTime = 0.9f;
        public string turtleId = "mossturtle";
        public Sprite shutSprite, peekSprite;
        float still;

        public bool Peeking => still > wakeTime - peekTime;

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            if (holder != null || !grounded || vel.sqrMagnitude > 0.05f) { still = 0f; return; }
            still += dt;
            if (still < wakeTime) return;
            // out it comes
            var t = World.SpawnById(turtleId, pos) as Enemy;
            if (t != null) t.facing = facing != 0 ? facing : 1;
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var want = Peeking && peekSprite != null ? peekSprite : shutSprite;
            if (want != null) sr.sprite = want;
        }
    }
}

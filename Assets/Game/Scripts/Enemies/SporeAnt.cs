using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sporegloom: an ant the fungus has taken over - a stalk growing from its back, it staggers along the floor. When the
    /// player comes close it doubles up (the tell), then lunges and bites: 1 harm (the snake's bite, Snake). Dead, its
    /// body sprouts a bounce cap where it fell (BounceCap) - one more springboard in the dark. One blow.
    /// </summary>
    public class SporeAnt : Snake
    {
        [Tooltip("Pictures: walking a / b, doubled up (the tell), biting.")] public Sprite[] frames;
        [Tooltip("What its body grows into when it dies on the floor.")] public string sproutId = "bouncecap";
        float wobble;

        /// <summary>Doubled up, about to lunge (the tell).</summary>
        public bool Telling => melee == MeleePhase.Windup;

        protected override string RearSound => "hiss";

        public override void OnSpawn()
        {
            base.OnSpawn();
            wobble = Random.value * 6f;
        }

        public override void Tick(float dt)
        {
            // it staggers: its pace comes and goes
            wobble += dt;
            speed = 1.3f * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(wobble * 2.6f)));
            base.Tick(dt);
        }

        protected override void Die(in DamageInfo d)
        {
            if (!summoned) Sprout();
            base.Die(d);
        }

        /// <summary>A bounce cap on the floor where it lay - unless one stands there already, or the cell is not open floor.</summary>
        void Sprout()
        {
            // (on the floor or the wooden platform where it stood: the blow that kills it may have lifted it a little already)
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x), y = Mathf.RoundToInt(pos.y);
            if (Mathf.Abs(pos.y - y) > 0.3f || !g.IsEmpty(x, y) || !(g.IsSolid(x, y - 1) || g.IsPlatformTop(x, y - 1)) || g.IsSpike(x, y)) return;
            var at = new Vector2(x + 0.5f, y);
            foreach (var e in World.Entities)
                if (!e.Dead && e is BounceCap && Mathf.Abs(e.pos.x - at.x) < 1.4f && Mathf.Abs(e.pos.y - at.y) < 0.5f) return;
            if (World.SpawnById(sproutId, at) == null) return;
            Fx.Debris(new Vector2(at.x, at.y + 0.3f), new Color(0.45f, 1f, 0.85f), 10);
            LevelLighting.Flash(at, new Color(0.45f, 1f, 0.85f), 3f, 1f, 0.4f);
            Sfx.Play("boing", at, 0.5f, 1.3f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = melee == MeleePhase.Windup ? 2 : melee == MeleePhase.Strike ? 3
                  : Mathf.Abs(vel.x) > 0.05f ? (int)(wobble * 7f) % 2 : 0;
            sr.sprite = frames[f];
        }
    }
}

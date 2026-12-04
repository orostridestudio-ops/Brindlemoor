using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>A lump of roof rock coming down (a timber prop gave): it falls, hurts whatever it lands on - creatures
    /// 'creatureDamage', the player 'playerDamage' - and shatters where it lands, leaving nothing.</summary>
    public class FallingRock : Entity
    {
        public int creatureDamage = 3;
        public int playerDamage = 2;
        public float gravity = 30f;
        public Sprite[] frames;
        readonly List<Entity> hit = new List<Entity>();
        static readonly List<Entity> near = new List<Entity>();

        public override bool IsHazard => true;

        public override void Tick(float dt)
        {
            var b = StepPhysics(dt, gravity);
            World.Query(Bounds, near, e => e != this && !e.Dead && (e is PlayerController || e.IsEnemy));
            foreach (var e in near)
            {
                if (hit.Contains(e) || e.pos.y > pos.y + 0.2f) continue;
                hit.Add(e);
                int dmg = e is PlayerController ? playerDamage : creatureDamage;
                e.TakeDamage(new DamageInfo(dmg, DamageType.Falling, this, new Vector2(Mathf.Sign(e.pos.x - pos.x + 0.01f) * 2f, 2f), "falling rock"));
            }
            if (b.landed || grounded || pos.y < -2f)
            {
                Fx.Debris(Center, new Color(0.45f, 0.34f, 0.36f), 5);
                Sfx.Play("thud", pos, 0.7f, 0.8f);
                Despawn();
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frames != null && frames.Length > 0) sr.sprite = frames[(World.Frame / 4) % frames.Length];
        }
    }
}

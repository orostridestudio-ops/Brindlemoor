using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>A streak of a star orb's light, standing still: it hurts (1) whoever touches it, and fades out.</summary>
    public class StarTrail : Entity
    {
        public float life = 2f;
        public int damage = 1;
        float age;
        public override void OnSpawn() { base.OnSpawn(); age = 0f; }
        public override void Tick(float dt)
        {
            age += dt;
            if (age >= life) { Despawn(); return; }
            var p = World.Player;
            if (p != null && !p.IsDead && !p.DashSafe && age > 0.1f && p.Bounds.Overlaps(Bounds))
                p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(Mathf.Sign(p.pos.x - pos.x + 0.01f) * 4f, 5f), "a star orb's light"));
        }
        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01((life - age) / 0.6f));
        }
    }
}

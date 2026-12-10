using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Aeon's rift: a column of silver light from the floor to the ceiling that comes out of a wall of the hall and
    /// sweeps across it to the other (1 to whoever it passes): stand between two of them, or dash through one.
    /// </summary>
    public class AeonRift : Entity
    {
        int dir;
        float speed;
        Entity owner;
        float height = 8f;

        public override bool IsHazard => true;
        public int Dir => dir;

        public void Run(int towards, float tilesPerSecond, Entity from)
        {
            dir = towards; speed = tilesPerSecond; owner = from;
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x), y = Mathf.FloorToInt(pos.y);
            while (y < g.Height - 1 && !g.IsSolid(x, y)) y++;
            height = Mathf.Max(2f, y - pos.y);
            size = new Vector2(0.7f, height);
            if (sr != null) { sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(sr.sprite != null ? sr.sprite.bounds.size.x : 1.4f, height); }
            Sfx.Play("whip", pos, 0.8f, 0.5f);
        }

        public override void Tick(float dt)
        {
            pos.x += dir * speed * dt;
            var g = World.Grid;
            if (pos.x < 1f || pos.x > g.Width - 1f) { Despawn(); return; }
            var p = World.Player;
            if (p != null && !p.IsDead && !p.DashSafe && p.Bounds.Overlaps(Bounds))
                p.TakeDamage(new DamageInfo(1, DamageType.Contact, owner != null ? owner : this, new Vector2(dir * 6f, 5f), "a rift in time"));
            if (World.Frame % 4 == 0) Fx.Sparks(new Vector2(pos.x, pos.y + Random.Range(0f, height)), new Color(0.75f, 0.92f, 1f), 1, 1.5f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.75f + 0.25f * Mathf.Sin(Time.time * 25f));
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}

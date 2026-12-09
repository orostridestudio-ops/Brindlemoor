using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sandsunk Tombs: one cell of quicksand in the floor. Walking through it is slow, and whoever stays in it
    /// sinks: after 'sinkTime' seconds in the sand (the cells of one pool count together) the player is pulled
    /// under, hurt and thrown back out. A jump gets out of it - so a pool is crossed in hops, not on foot.
    /// A bomb that comes to rest on it is swallowed before it can go off: bombs are for firm ground.
    /// Sand Striders (StatModifiers.sandGrip) make the wearer walk on it as on stone.
    /// Placed by the level generator (AreaConfig.quicksandChance) on long plain floors, clear of pits and doors.
    /// </summary>
    public class Quicksand : Entity
    {
        [Tooltip("Movement speed lost while standing in it (0.5 = half speed).")] [Range(0, 0.9f)] public float slow = 0.55f;
        [Tooltip("Seconds in the sand before it pulls the player under.")] public float sinkTime = 2f;
        public int damage = 1;
        public SpriteAnim animFlow;

        // the cells of a pool share one clock: stepping from one cell to the next does not start it again
        static float sunk;
        static int lastFrame = -100;
        // the sand in front of a player sinking in this cell: a second picture of it, drawn over the player's legs
        SpriteRenderer front;
        /// <summary>Its sand is drawn over the legs of a player sinking in it (tests).</summary>
        public bool SandInFront => front != null && front.enabled;

        public override bool IsHazard => true;

        /// <summary>How long the player has been in the sand (seconds; 0 when out of it).</summary>
        public static float SunkFor(World w) => w != null && Mathf.Abs(w.Frame - lastFrame) <= 3 ? sunk : 0f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            anim?.Play(animFlow);
        }

        /// <summary>A bomb lying on the sand sinks into it and is gone (no blast).</summary>
        void SwallowBombs()
        {
            Bomb sunkBomb = null;
            foreach (var e in World.Entities)
                if (e is Bomb b && !b.Dead && b.grounded && Overlaps(b)) { sunkBomb = b; break; }
            if (sunkBomb == null) return;
            Fx.Dust(sunkBomb.pos, 8);
            Fx.Text(sunkBomb.Center + Vector2.up * 0.6f, "Swallowed", new Color(1f, 0.85f, 0.5f), 0.8f);
            Sfx.Play("sand_sink", pos, 0.8f, 0.6f);
            sunkBomb.Despawn();
        }

        public override void Tick(float dt)
        {
            SwallowBombs();
            var p = World.Player;
            if (p == null || p.IsDead || !p.grounded || !Overlaps(p)) return;
            var run = RunSession.Current;
            if (run != null && run.stats.sandGrip > 0f) return;
            p.SlowWhileIn(slow);
            int frame = World.Frame;
            if (frame == lastFrame) return;                     // another cell of the pool already counted this step
            if (Mathf.Abs(frame - lastFrame) > 3) sunk = 0f;
            lastFrame = frame;
            sunk += dt;
            float k = Mathf.Clamp01(sunk / sinkTime);
            // what the player sees: the bar over the head running out, the body going down into the sand, and more
            // sand thrown up round it the deeper it goes
            p.SinkIn(k);
            if (frame % Mathf.Max(2, 9 - (int)(k * 7f)) == 0) Fx.Dust(new Vector2(p.pos.x + Random.Range(-0.3f, 0.3f), pos.y + 0.1f), 1);
            if (sunk < sinkTime) return;
            sunk = 0f;
            p.SinkIn(0f);
            // pulled under: it costs health, and the sand spits the player back out
            p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(0f, 11f), "quicksand"));
            Fx.Dust(p.pos, 10);
            Sfx.Play("sand_sink", pos, 0.8f, 0.7f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var p = World != null ? World.Player : null;
            bool on = p != null && !p.IsDead && p.SinkDepth > 0f && Overlaps(p);
            if (on && front == null)
            {
                var go = new GameObject("SandFront");
                go.transform.SetParent(sr.transform, false);
                front = go.AddComponent<SpriteRenderer>();
                front.sharedMaterial = sr.sharedMaterial;
                front.sortingLayerID = sr.sortingLayerID;
            }
            if (front == null) return;
            front.enabled = on;
            if (!on) return;
            var body = p.GetComponentInChildren<SpriteRenderer>();
            front.sortingOrder = (body != null ? body.sortingOrder : 21) + 2;
            front.sprite = sr.sprite; front.flipX = sr.flipX; front.color = sr.color;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}

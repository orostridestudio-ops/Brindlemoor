using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frostdeep: a hole in the rock that a freezing wind blows out of, on a beat. First snow whirls at its mouth (the
    /// warning), then it blows for a while, pushing whoever is in front of it (up to 'reach' cells, or the first rock)
    /// away from the wall, and loose things too; then it rests. It does no harm itself: it is the ice underfoot and
    /// what lies beyond that do. Whoever wears the Ice Pick digs in and is not moved while on their feet. A cell of
    /// the wall (Dirt); a bomb takes it. Placed by the level generator (AreaConfig.gustVentChance).
    /// </summary>
    public class GustVent : Entity, ITileBound
    {
        [Tooltip("Seconds of rest between gusts.")] public float restTime = 2.5f;
        [Tooltip("Seconds snow whirls at its mouth before it blows (the warning).")] public float tellTime = 0.7f;
        [Tooltip("Seconds it blows.")] public float blowTime = 1.2f;
        [Tooltip("How far out from the wall it pushes, in cells (less where rock is in the way).")] public int reach = 6;
        [Tooltip("How fast it pushes (a run is 6.4).")] public float push = 5.2f;
        [Tooltip("Pictures: still, about to blow.")] public Sprite[] frames;

        enum Phase { Rest, Tell, Blow }
        Phase phase;
        float timer;
        Vector2Int cell;
        int dir = 1;
        static readonly List<Entity> near = new List<Entity>();

        public bool Blowing => phase == Phase.Blow;
        public bool Telling => phase == Phase.Tell;
        public int Dir => dir;
        /// <summary>The band in front of it that it blows along.</summary>
        public Rect Band => new Rect(dir > 0 ? cell.x + 1f : cell.x - Length, cell.y - 0.05f, Length, 1.3f);
        float Length
        {
            get
            {
                var g = World.Grid;
                int n = 0;
                while (n < reach && !g.IsSolid(cell.x + dir * (n + 1), cell.y)) n++;
                return n;
            }
        }

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            dir = sp.dir >= 0 ? 1 : -1;
            facing = dir;
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
            // vents side by side do not blow together
            timer = restTime * (sp.param % 7) / 7f + 0.4f;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            World.RegisterTileEntity(cell.x, cell.y, this);
        }

        /// <summary>Tests: blows right away (after its warning).</summary>
        public void BlowNow() { phase = Phase.Tell; timer = tellTime; }
        /// <summary>Tests: keeps still.</summary>
        public void Hold() { phase = Phase.Rest; timer = 999f; }

        public override void Tick(float dt)
        {
            if (World.Grid.Get(cell.x, cell.y) == TileType.Empty) { Despawn(); return; }
            timer -= dt;
            var mouth = new Vector2(dir > 0 ? cell.x + 1f : cell.x, cell.y);
            switch (phase)
            {
                case Phase.Rest:
                    if (timer <= 0f) { phase = Phase.Tell; timer = tellTime; Sfx.Play("gust", pos, 0.25f, 1.5f); }
                    break;
                case Phase.Tell:
                    if (World.Frame % 4 == 0) Fx.Gust(mouth, dir, 1f, 1, 2.5f);
                    if (timer <= 0f) { phase = Phase.Blow; timer = blowTime; Sfx.Play("gust", pos, 0.8f); }
                    break;
                case Phase.Blow:
                    if (World.Frame % 2 == 0) Fx.Gust(mouth, dir, 1.2f, 2);
                    Blow(dt);
                    if (timer <= 0f) { phase = Phase.Rest; timer = restTime; }
                    break;
            }
        }

        void Blow(float dt)
        {
            var band = Band;
            if (band.width <= 0f) return;
            World.Query(band, near);
            foreach (var e in near)
            {
                if (e is PlayerController p)
                {
                    if (p.IsDead) continue;
                    var st = RunSession.Current != null ? RunSession.Current.stats : null;
                    var mode = p.motor.mode;
                    bool holding = mode == MotorMode.Hang || mode == MotorMode.PullUp || mode == MotorMode.Climb || mode == MotorMode.Cling || mode == MotorMode.Vine;
                    if (st != null && st.icePick > 0f && (p.grounded || holding)) continue;      // (the Ice Pick digs in: on the feet, or holding on)
                    if (st != null && st.beltGrip > 0f && p.grounded) continue;                  // (the Heavy Boots: too heavy to blow along)
                    p.Push(dir * push * dt);
                }
                else if (e.IsItem && (World.Player == null || World.Player.held != e))
                    e.vel.x = Mathf.MoveTowards(e.vel.x, dir * push, 20f * dt);
            }
        }

        /// <summary>A bomb took the rock it is in.</summary>
        public void OnTileDestroyed() => Despawn();

        public override void OnWhipped(PlayerController p, int damage, int whipDir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 2) return;
            sr.sprite = frames[phase == Phase.Rest ? 0 : 1];
        }
    }
}

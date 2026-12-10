using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: a tick block - one cell of a bridge of sandstone blocks over a gap, each with a clock face. The
    /// blocks are of two kinds, tick (a gold face) and tock (a night face), and on the beat of the clock they take turns:
    /// every 'beat' seconds the tick blocks are there and the tock blocks gone, then the other way round. A block that is
    /// about to go blinks first ('warnTime'; twice as long with the Pocket Watch). While there it is part of the grid
    /// (TileType.CartDeck: stand on it, walk on it); gone, only a faint dashed outline shows where it comes back. It never
    /// comes back into someone: it waits until its cell is clear. It hurts nobody - whoever stands on it when it goes
    /// falls. All tick blocks of a level keep the same clock.
    /// </summary>
    public class TickBlock : Entity, ITileBound
    {
        [Tooltip("Seconds each kind stays before the other takes its turn.")] public float beat = 1.5f;
        [Tooltip("Seconds it blinks before it goes.")] public float warnTime = 0.5f;
        [Tooltip("Tick there, tick gone, tock there, tock gone.")] public Sprite[] frames;

        Vector2Int cell;
        bool tock;          // which kind: tick (false) or tock (true)
        bool there;
        readonly List<Entity> near = new List<Entity>();

        /// <summary>A tock block (the night face), not a tick block.</summary>
        public bool Tock => tock;
        /// <summary>Solid now (part of the grid).</summary>
        public bool There => there;
        public Vector2Int Cell => cell;
        public override bool IsHazard => false;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell; tock = sp.param % 2 == 1;
            pos = new Vector2(cell.x + 0.5f, cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(1f, 1f);
            there = false;
            Step();
        }

        /// <summary>The clock of the level, the same for every block: whose turn it is, and how long it has left.</summary>
        float Clock => World != null ? World.Frame * Time.fixedDeltaTime : 0f;
        bool TickTurn => Mathf.FloorToInt(Clock / beat) % 2 == 0;
        float TurnLeft => beat - Mathf.Repeat(Clock, beat);
        float Warn => RunSession.Current != null && RunSession.Current.stats.watchSense > 0f ? warnTime * 2f : warnTime;
        bool MyTurn => TickTurn != tock;
        /// <summary>Blinking: there, and its turn is nearly over.</summary>
        public bool Warning => there && MyTurn && TurnLeft <= Warn;

        public override void Tick(float dt) => Step();

        void Step()
        {
            if (AutoTest.Active) return;          // (the test bot replays a plan made on the level without them)
            var g = World.Grid;
            if (there && !MyTurn) Go(g);
            else if (!there && MyTurn && Clear()) Come(g);
            else if (there && g.Get(cell.x, cell.y) != TileType.CartDeck) there = false;      // (taken out from under it)
        }

        void Come(TileGrid g)
        {
            if (!g.IsEmpty(cell.x, cell.y)) return;
            g.Set(cell.x, cell.y, TileType.CartDeck);
            World.RegisterTileEntity(cell.x, cell.y, this);
            there = true;
            Sfx.Play("tick", pos, 0.35f, tock ? 0.8f : 1.25f);
        }

        void Go(TileGrid g)
        {
            if (g.Get(cell.x, cell.y) == TileType.CartDeck) g.Set(cell.x, cell.y, TileType.Empty);
            there = false;
            Fx.Dust(new Vector2(cell.x + 0.5f, cell.y + 0.5f), 2);
        }

        /// <summary>Nobody (the player, a creature, a thing lying about) in its cell.</summary>
        bool Clear()
        {
            var r = new Rect(cell.x + 0.02f, cell.y + 0.02f, 0.96f, 0.96f);
            World.Query(r, near);
            foreach (var e in near)
            {
                if (e == this || e.Dead || e is TickBlock) continue;
                if (e is PlayerController || e.IsEnemy || e.IsItem) return false;
            }
            return true;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            sr.sprite = frames[(tock ? 2 : 0) + (there ? 0 : 1)];
            // the last moment of its turn: it blinks
            sr.color = Warning && ((int)(Time.time * 12f) % 2 == 0) ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
        public void OnTileDestroyed() { }

        void OnDestroy()
        {
            var w = World;
            if (there && w != null && w.Grid != null && w.Grid.Get(cell.x, cell.y) == TileType.CartDeck) w.Grid.Set(cell.x, cell.y, TileType.Empty);
        }
    }
}

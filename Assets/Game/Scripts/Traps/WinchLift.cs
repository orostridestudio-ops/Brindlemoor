using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a winch lift, a plank deck three cells wide hung on ropes in a shaft, a winch wheel on it. Strike the
    /// winch or the deck (the blade, something thrown) and it travels to the other end of its shaft at 'speed', carrying
    /// whoever stands on it; there it stops. Left empty, after 'waitTime' it goes back to the end nearer the player, so
    /// it is always waiting where the player comes to it. At rest its deck is part of the grid (TileType.CartDeck: stand
    /// on it, walk on it); while it travels it carries its riders itself. It is laid by the room templates ('L' its deck
    /// at the foot of the shaft, 'l' a cell of the row it stops at on top) in side rooms only: the route check never needs it.
    /// Spawn point: the left cell of its deck at the bottom; param = the row it stops at on top.
    /// </summary>
    public class WinchLift : Entity, ITileBound
    {
        public const int Width = 3;
        [Tooltip("Cells a second.")] public float speed = 3f;
        [Tooltip("Seconds it waits at an end, empty, before it goes back towards the player.")] public float waitTime = 1.5f;
        public Sprite deckSprite, ropeSprite;
        [Tooltip("The winch wheel turning: two pictures.")] public Sprite[] winchFrames;

        int x0, bottom, top;
        float y;                 // the deck's row (fractional while it travels)
        int moving;              // +1 up, -1 down, 0 still
        float wait;
        bool inGrid;
        readonly List<Entity> riders = new List<Entity>();
        static readonly List<Entity> near = new List<Entity>();
        SpriteRenderer winch;
        readonly List<SpriteRenderer> ropes = new List<SpriteRenderer>();

        public bool Moving => moving != 0;
        public float DeckRow => y;
        public int Bottom => bottom;
        public int Top => top;
        /// <summary>The end it stands still at (-1 bottom, +1 top, 0 travelling).</summary>
        public int AtEnd => moving != 0 ? 0 : Mathf.Approximately(y, bottom) ? -1 : Mathf.Approximately(y, top) ? 1 : 0;
        public override bool CanBeHitByItems => true;
        public override bool IsHazard => false;

        public override void Configure(SpawnPoint sp)
        {
            x0 = sp.cell.x; bottom = sp.cell.y; top = Mathf.Max(sp.param, bottom + 1);
            y = bottom;
            pos = new Vector2(x0 + Width * 0.5f, y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(Width, 1.6f);
            if (sr != null)
            {
                sr.sprite = deckSprite;
                winch = Part(winchFrames != null && winchFrames.Length > 0 ? winchFrames[0] : null, 1);
                for (int side = 0; side < 2; side++) ropes.Add(Part(ropeSprite, -1));
            }
            Lay(true);
        }

        SpriteRenderer Part(Sprite s, int order)
        {
            var go = new GameObject("part");
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + order;
            if (r.sprite == null) r.enabled = false;
            return r;
        }

        /// <summary>Puts its deck into the grid (at rest, at a whole row) or takes it out (to travel).</summary>
        void Lay(bool on)
        {
            var g = World.Grid;
            int row = Mathf.RoundToInt(y);
            for (int k = 0; k < Width; k++)
            {
                if (on)
                {
                    LiftOut(x0 + k, row);
                    g.Set(x0 + k, row, TileType.CartDeck);
                    World.RegisterTileEntity(x0 + k, row, this);
                }
                else if (g.Get(x0 + k, row) == TileType.CartDeck) g.Set(x0 + k, row, TileType.Empty);
            }
            inGrid = on;
        }

        void LiftOut(int cx, int row)
        {
            World.Query(new Rect(cx + 0.02f, row + 0.02f, 0.96f, 0.96f), near);
            foreach (var e in near)
            {
                if (e == this || e.Dead || e.pos.y >= row + 1f) continue;
                var at = new Vector2(e.pos.x, row + 1f);
                if (e is PlayerController p) p.Teleport(at); else e.pos = at;
            }
        }

        /// <summary>Struck: off to the other end.</summary>
        public void Call()
        {
            if (moving != 0) return;
            int end = AtEnd;
            Go(end > 0 ? -1 : 1);
        }

        void Go(int dir)
        {
            if (moving != 0) return;
            Riders(riders);
            moving = dir;
            wait = 0f;
            Lay(false);
            Sfx.Play("creak", pos, 0.7f, dir > 0 ? 1.1f : 0.9f);
        }

        void Riders(List<Entity> into)
        {
            into.Clear();
            float topY = y + 1f;
            World.Query(new Rect(x0 - 0.3f, topY - 0.2f, Width + 0.6f, 0.6f), near);
            foreach (var e in near)
                if (e != this && !e.Dead && Mathf.Abs(e.pos.y - topY) < 0.15f && e.pos.x >= x0 - 0.05f && e.pos.x <= x0 + Width + 0.05f &&
                    (e is PlayerController || e.IsEnemy || e.IsItem))
                    into.Add(e);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) => Call();

        public override bool TakeDamage(in DamageInfo d)
        {
            if (d.source is Item) { Call(); return true; }
            return false;
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
        public void OnTileDestroyed() { }

        public override void Tick(float dt)
        {
            var p = World.Player;
            if (moving == 0)
            {
                Riders(riders);
                if (p == null || p.IsDead || riders.Contains(p)) { wait = 0f; return; }
                // empty: back to the end nearer the player
                int want = p.pos.y > (bottom + top) * 0.5f + 0.5f ? 1 : -1;
                if (want == AtEnd || AtEnd == 0) { wait = 0f; return; }
                wait += dt;
                if (wait >= waitTime) Go(want);
                return;
            }
            float target = moving > 0 ? top : bottom;
            y = Mathf.MoveTowards(y, target, speed * dt);
            pos = new Vector2(x0 + Width * 0.5f, y);
            float deckTop = y + 1f;
            // its riders go with it (one that jumps or walks off is let go)
            for (int i = riders.Count - 1; i >= 0; i--)
            {
                var e = riders[i];
                bool on = e != null && !e.Dead && e.pos.x >= x0 - 0.1f && e.pos.x <= x0 + Width + 0.1f && e.pos.y > deckTop - 0.45f && e.pos.y < deckTop + 0.3f;
                if (on && e is PlayerController pc) on = pc.motor.vel.y <= 0.5f && pc.motor.mode == MotorMode.Normal;
                if (!on) { riders.RemoveAt(i); continue; }
                if (e is PlayerController pl) pl.Carry(deckTop);
                else { e.pos.y = deckTop; e.vel.y = 0f; e.grounded = true; }
            }
            if (World.Frame % 10 == 0) Sfx.Play("gear_grind", pos, 0.2f, 0.7f);
            if (Mathf.Approximately(y, target))
            {
                y = target; moving = 0; wait = 0f;
                Lay(true);
                Sfx.Play("thud", pos, 0.6f, 0.8f);
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            Vector2 at = transform.position;
            if (winch != null)
            {
                winch.transform.position = new Vector3(at.x, at.y + 1f, 0f);
                if (winchFrames != null && winchFrames.Length > 1) winch.sprite = winchFrames[moving != 0 ? (int)(Time.time * 8f) % 2 : 0];
            }
            // the ropes, from the deck's ends up to the top of the shaft
            float h = top + 2f - (at.y + 0.9f);
            for (int s = 0; s < ropes.Count; s++)
            {
                var r = ropes[s];
                if (r == null || r.sprite == null) continue;
                r.transform.localScale = new Vector3(1f, Mathf.Max(0.1f, h), 1f);          // (one cell of rope, stretched)
                r.transform.position = new Vector3(at.x + (s == 0 ? -1.34f : 1.34f), at.y + 0.9f + h * 0.5f, 0f);
            }
        }
    }
}

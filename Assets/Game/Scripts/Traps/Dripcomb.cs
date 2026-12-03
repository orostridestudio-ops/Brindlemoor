using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive trap: a cell of comb under the ceiling, full of honey. When someone passes under it (in line with it,
    /// nothing between) it swells and trembles a moment - the warning - then lets a glob of honey drop (1, and a puddle
    /// where it lands); it fills again after a few seconds. Anything thrown at it or a bomb breaks it; the blade does if
    /// it reaches. Spawned at the cell under the ceiling.
    /// </summary>
    public class Dripcomb : Entity
    {
        public string globId = "honeyglob";
        [Tooltip("How far below it someone is seen (cells).")] public int reach = 9;
        [Tooltip("Seconds it swells before the glob drops: the warning.")] public float swell = 0.5f;
        [Tooltip("Seconds it takes to fill again.")] public float refill = 3.2f;
        [Tooltip("Pictures: full, swelling, empty.")] public Sprite[] frames;

        enum State { Full, Swell, Empty }
        State state;
        float timer;
        int shown = -1;

        public bool Swelling => state == State.Swell;
        public bool Empty => state == State.Empty;
        public override bool IsHazard => true;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            pos.y = sp.cell.y + 1f - 0.5f;          // hanging from the ceiling over the cell
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Full;
        }

        public override void Tick(float dt)
        {
            var g = World.Grid;
            if (!g.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y) + 1)) { Break(); return; }        // its ceiling is gone
            timer -= dt;
            switch (state)
            {
                case State.Full:
                    if (AutoTest.Active) return;            // the test bot replays a plan made without them
                    var p = World.Player;
                    if (p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < 0.8f && p.pos.y < pos.y && pos.y - p.pos.y < reach
                        && World.LineClear(new Vector2(pos.x, pos.y - 0.2f), p.Center))
                    {
                        state = State.Swell; timer = swell;
                        Sfx.Play("drip_swell", pos, 0.6f);
                    }
                    break;
                case State.Swell:
                    if (timer <= 0f)
                    {
                        var s = World.SpawnById(globId, new Vector2(pos.x, pos.y - 0.4f)) as BossShot;
                        if (s != null) { s.vel = new Vector2(0f, -2f); s.owner = this; }
                        Sfx.Play("drip_fall", pos, 0.7f);
                        state = State.Empty; timer = refill;
                    }
                    break;
                case State.Empty:
                    if (timer <= 0f) state = State.Full;
                    break;
            }
        }

        void Break()
        {
            Fx.Debris(pos, HoneyCoat.Amber, 6);
            Sfx.Play("bramble_cut", pos, 0.6f, 1.4f);
            Despawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) => Break();
        public override bool TakeDamage(in DamageInfo d) { if (d.type == DamageType.Thrown || d.type == DamageType.Whip || d.type == DamageType.Arrow) { Break(); return true; } return false; }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) => Break();

        protected override void LateUpdate()
        {
            base.LateUpdate();
            int f = state == State.Swell ? 1 : state == State.Empty ? 2 : 0;
            if (sr != null && frames != null && f < frames.Length && f != shown) { shown = f; sr.sprite = frames[f]; }
            if (sr != null) sr.transform.localPosition = state == State.Swell ? new Vector3(Mathf.Sin(Time.time * 50f) * 0.04f, 0f, 0f) : Vector3.zero;
        }
    }
}

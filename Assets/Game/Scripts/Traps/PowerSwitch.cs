using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks: a switch on a post, standing on the floor. Strike it - the blade, a thrown thing, an arrow, a pebble,
    /// a blast - and its lever flips and it works the machine it is wired to: an iron door opens (PowerDoor), an arc
    /// coil goes dead a while (ArcCoil), a run of conveyor belt turns round. A Tinker strikes it too, to set a machine
    /// right that someone has meddled with. The wire is laid by the level generator (Works.Fill): SpawnPoint.text is the
    /// cell of the machine ("x,y").
    /// </summary>
    public class PowerSwitch : Entity
    {
        [Tooltip("Seconds after a flip before it can be flipped again (one swing of the blade is one flip).")] public float cooldown = 0.35f;
        [Tooltip("Pictures: lever left, lever right.")] public Sprite[] frames;

        Vector2Int target;
        bool wired;
        bool lever;
        float wait;
        IPowered machine;
        static readonly List<Entity> near = new List<Entity>();

        /// <summary>Which way its lever leans (it flips at each strike).</summary>
        public bool Lever => lever;
        public Vector2Int Target => target;
        public IPowered Machine => Resolve();
        /// <summary>A Tinker may come to strike it: its machine is out of order and the player's Spark Wrench has not locked it.</summary>
        public bool WantsTinker => Resolve() is IPowered m && m.OutOfOrder && !lockedByWrench;
        bool lockedByWrench;

        public override bool CanBeHitByItems => true;
        public override bool IsHazard => false;

        public override void Configure(SpawnPoint sp)
        {
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
            wired = TryParse(sp.text, out target);
        }

        /// <summary>Tests: wires it to the machine in this cell.</summary>
        public void Wire(Vector2Int cell) { target = cell; wired = true; machine = null; }

        static bool TryParse(string s, out Vector2Int c)
        {
            c = default;
            if (string.IsNullOrEmpty(s)) return false;
            var parts = s.Split(',');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int x) || !int.TryParse(parts[1], out int y)) return false;
            c = new Vector2Int(x, y);
            return true;
        }

        /// <summary>The machine in the target cell: a door or coil there, or the belt lying there.</summary>
        IPowered Resolve()
        {
            if (!wired) return null;
            if (machine is Entity me && !me.Dead) return machine;
            machine = null;
            World.Query(new Rect(target.x + 0.1f, target.y + 0.05f, 0.8f, 0.9f), near);
            foreach (var e in near)
                if (e is PowerDoor || e is ArcCoil) { machine = (IPowered)e; return machine; }
            foreach (var e in near)
                if (e is Conveyor c) { machine = BeltRun.For(c); return machine; }
            return null;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (wait > 0f) return false;
            bool byPlayer = d.source is PlayerController || (d.source is Item it && it.thrower is PlayerController) || d.source is Arrow || d.source is Bomb;
            Flip(byPlayer);
            return true;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) => TakeDamage(new DamageInfo(damage, DamageType.Whip, p, Vector2.zero, "a blade"));

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) => Flip(true);

        /// <summary>Flips the lever and works the machine. 'byPlayer': the player did it (a Spark Wrench then locks it
        /// against Tinkers).</summary>
        public void Flip(bool byPlayer)
        {
            if (wait > 0f) return;
            wait = cooldown;
            lever = !lever;
            Sfx.Play("switch", pos, 0.9f, lever ? 1.1f : 0.95f);
            Fx.Sparks(new Vector2(pos.x, pos.y + 0.7f), new Color(1f, 0.85f, 0.4f), 5, 2.5f);
            var m = Resolve();
            m?.Power(this);
            lockedByWrench = byPlayer && RunSession.Current != null && RunSession.Current.stats.sparkWrench > 0f && m != null && m.OutOfOrder;
        }

        public override void Tick(float dt)
        {
            if (wait > 0f) wait -= dt;
            if (lockedByWrench && Resolve() is IPowered m && !m.OutOfOrder) lockedByWrench = false;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frames != null && frames.Length >= 2) sr.sprite = frames[lever ? 1 : 0];
        }
    }

    /// <summary>A run of conveyor belt cells side by side in one row, worked as one machine by a switch: each strike
    /// turns the whole run round. Out of order while it runs the other way from how it was laid.</summary>
    public class BeltRun : IPowered
    {
        readonly List<Conveyor> belts = new List<Conveyor>();
        readonly int laidDir;
        static readonly List<Entity> near = new List<Entity>();
        static readonly Dictionary<Conveyor, BeltRun> runs = new Dictionary<Conveyor, BeltRun>();

        BeltRun(Conveyor first)
        {
            laidDir = first.dir;
            var w = first.World;
            int row = Mathf.FloorToInt(first.pos.y + 0.01f);
            int x0 = Mathf.FloorToInt(first.pos.x);
            belts.Add(first);
            foreach (int step in new[] { -1, 1 })
                for (int x = x0 + step; ; x += step)
                {
                    w.Query(new Rect(x + 0.3f, row + 0.02f, 0.4f, 0.4f), near);
                    Conveyor c = null;
                    foreach (var e in near) if (e is Conveyor cc && !cc.Dead && Mathf.FloorToInt(cc.pos.y + 0.01f) == row) { c = cc; break; }
                    if (c == null) break;
                    belts.Add(c);
                }
        }

        public static BeltRun For(Conveyor c)
        {
            if (runs.TryGetValue(c, out var r) && r.belts.Count > 0 && !r.belts[0].Dead) return r;
            r = new BeltRun(c);
            foreach (var b in r.belts) runs[b] = r;
            return r;
        }

        public int Count => belts.Count;
        public int Dir => belts.Count > 0 ? belts[0].dir : 0;
        public bool OutOfOrder => belts.Count > 0 && belts[0].dir != laidDir;

        public void Power(PowerSwitch by)
        {
            foreach (var b in belts) if (b != null && !b.Dead) b.Reverse();
            Sfx.Play("gear_grind", by.pos, 0.6f, 1.3f);
        }
    }
}

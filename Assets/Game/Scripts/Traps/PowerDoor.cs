using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>Something a switch works (PowerSwitch): an iron door, an arc coil, a run of conveyor belt.</summary>
    public interface IPowered
    {
        /// <summary>The switch was struck.</summary>
        void Power(PowerSwitch by);
        /// <summary>It is in a state someone set and the works would set back (a belt turned round, a coil switched
        /// off): a Tinker goes to put it right.</summary>
        bool OutOfOrder { get; }
    }

    /// <summary>
    /// Gearworks: an iron door, a column of cells (TileType.PowerDoor: solid, no bomb breaks it) in a frame of bedrock.
    /// Its switch (PowerSwitch) opens it: it rises 'riseTime', stays up 'openTime' (longer for whoever carries the
    /// Spark Wrench), shakes 'shakeTime' (the warning) and drops in 'dropTime'. Its cells are open air from the moment it
    /// starts to rise until it starts to drop; then they are iron again, and whoever is in the way is pushed out to the
    /// side they stand on - the door never crushes. The route check plans with the doors open (the switch is always on
    /// the near side) and proves that without them the way is shut (LevelValidator, Works.PowerGate).
    /// Drawn behind the rock (sorting order below the terrain): rising, it slides up into the bedrock over it.
    /// </summary>
    public class PowerDoor : Entity, ITileBound, IPowered
    {
        public float riseTime = 0.4f;
        [Tooltip("Seconds it stays fully open.")] public float openTime = 3f;
        [Tooltip("Seconds it stays fully open for whoever carries the Spark Wrench.")] public float wrenchOpenTime = 5.5f;
        [Tooltip("Seconds it shakes before it drops (the warning).")] public float shakeTime = 0.6f;
        public float dropTime = 0.5f;

        enum Phase { Shut, Rise, Open, Shake, Drop }
        Phase phase = Phase.Shut;
        float timer;
        bool held;
        Vector2Int cell;
        int height = 3;
        static readonly List<Entity> near = new List<Entity>();

        public bool IsOpen => phase == Phase.Rise || phase == Phase.Open || phase == Phase.Shake;
        public bool Shaking => phase == Phase.Shake;
        public Vector2Int Cell => cell;
        public int Height => height;
        public bool OutOfOrder => false;          // (it shuts by itself)
        /// <summary>Seconds left before it starts to drop (0 when shut).</summary>
        public float TimeLeft => phase == Phase.Rise ? timer + OpenFor + shakeTime : phase == Phase.Open ? timer + shakeTime : phase == Phase.Shake ? timer : 0f;

        float OpenFor => RunSession.Current != null && RunSession.Current.stats.sparkWrench > 0f ? wrenchOpenTime : openTime;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            height = Mathf.Max(1, sp.param);
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            var g = World.Grid;
            for (int k = 0; k < height; k++)
            {
                if (g.Get(cell.x, cell.y + k) != TileType.PowerDoor) g.Set(cell.x, cell.y + k, TileType.PowerDoor);
                World.RegisterTileEntity(cell.x, cell.y + k, this);
            }
        }

        /// <summary>The switch was struck: it opens (or, open already, stays up the full time again).</summary>
        public void Power(PowerSwitch by)
        {
            switch (phase)
            {
                case Phase.Shut:
                case Phase.Drop:
                    phase = Phase.Rise; timer = riseTime;
                    SetCells(TileType.Empty);
                    Sfx.Play("gate_open", pos + Vector2.up, 0.8f, 1.3f);
                    break;
                case Phase.Open:
                case Phase.Shake:
                    phase = Phase.Open; timer = OpenFor;
                    break;
            }
        }

        /// <summary>The test bot (and tests): up, and it stays up.</summary>
        public void HoldOpen()
        {
            held = true;
            if (phase == Phase.Shut || phase == Phase.Drop) { phase = Phase.Rise; timer = riseTime; SetCells(TileType.Empty); }
        }

        public override void Tick(float dt)
        {
            if (phase == Phase.Shut) return;
            timer -= dt;
            if (held && phase != Phase.Rise) { phase = Phase.Open; timer = 1f; return; }
            if (phase == Phase.Open && World.Frame % 30 == 0) Sfx.Play("tick", pos + Vector2.up, 0.35f, timer < 1f ? 1.5f : 1.1f);
            if (phase == Phase.Shake && World.Frame % 10 == 0) Sfx.Play("tick", pos + Vector2.up, 0.6f, 1.8f);
            if (timer > 0f) return;
            switch (phase)
            {
                case Phase.Rise: phase = Phase.Open; timer = OpenFor; break;
                case Phase.Open: phase = Phase.Shake; timer = shakeTime; break;
                case Phase.Shake:
                    phase = Phase.Drop; timer = dropTime;
                    ClearDoorway();
                    SetCells(TileType.PowerDoor);
                    Sfx.Play("door_close", pos + Vector2.up, 0.9f, 0.8f);
                    break;
                case Phase.Drop:
                    phase = Phase.Shut;
                    Fx.Dust(pos, 4);
                    Sfx.Play("metal_clank", pos, 0.8f, 0.8f);
                    break;
            }
        }

        void SetCells(TileType t)
        {
            var g = World.Grid;
            for (int k = 0; k < height; k++)
            {
                g.Set(cell.x, cell.y + k, t);
                if (t == TileType.PowerDoor) World.RegisterTileEntity(cell.x, cell.y + k, this);
            }
        }

        /// <summary>Pushes whoever stands in the doorway out to the side they are on (never crushed).</summary>
        void ClearDoorway()
        {
            var r = new Rect(cell.x, cell.y, 1f, height);
            World.Query(r, near);
            foreach (var e in near)
            {
                if (e == this || e.Dead || !(e is PlayerController || e.IsEnemy || e.IsItem)) continue;
                int side = e.pos.x >= cell.x + 0.5f ? 1 : -1;
                float half = e.size.x * 0.5f;
                float x = side > 0 ? cell.x + 1f + half + 0.02f : cell.x - half - 0.02f;
                if (e is PlayerController p) p.Teleport(new Vector2(x, e.pos.y));
                else e.pos = new Vector2(x, e.pos.y);
            }
        }

        /// <summary>Nothing breaks it.</summary>
        public void OnTileDestroyed() { }
        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            // how far up it is (0 shut, 1 all the way into the rock over it)
            float up = phase switch
            {
                Phase.Rise => 1f - Mathf.Clamp01(timer / riseTime),
                Phase.Open => 1f,
                Phase.Shake => 0.94f,
                Phase.Drop => Mathf.Clamp01(timer / dropTime),
                _ => 0f,
            };
            float shake = phase == Phase.Shake ? (World.Frame % 4 < 2 ? 0.04f : -0.04f) : 0f;
            sr.transform.localPosition = new Vector3(shake, up * height, 0f);
        }
    }
}

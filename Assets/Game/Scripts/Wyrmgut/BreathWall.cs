using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: a breathing wall, a column of muscle (TileType.PowerDoor while shut: solid, no bomb breaks it) between a
    /// bedrock roof and floor. It breathes by itself on a beat: open 'openTime' (its lips drawn back into roof and floor),
    /// a twitch 'twitchTime' (the warning: the lips swell and brighten - still open), then it shuts for 'shutTime'.
    /// Shutting, it pushes whoever is in the gap out to the side they stand on - it never crushes and never hurts.
    /// The route check plans with the walls open and proves the way shut without them (LevelValidator, Gut.BreathGate),
    /// as for Gearworks' iron doors. Placed by room templates ('b'); walls side by side start half a breath apart.
    /// </summary>
    public class BreathWall : Entity, ITileBound
    {
        [Tooltip("Seconds it stands open.")] public float openTime = 2f;
        [Tooltip("Seconds it twitches before it shuts (the warning; still open).")] public float twitchTime = 0.5f;
        [Tooltip("Seconds it stays shut.")] public float shutTime = 1.5f;
        [Tooltip("Pictures: open, twitching, half shut, shut.")] public Sprite[] frames;

        enum Phase { Open, Twitch, Shut }
        Phase phase = Phase.Open;
        float timer;
        bool held;
        float halfway;              // seconds left of the half-shut picture after a change (shutting or opening)
        Vector2Int cell;
        int height = 3;
        int shown = -1;
        static readonly List<Entity> near = new List<Entity>();

        public bool IsOpen => phase != Phase.Shut;
        public bool Twitching => phase == Phase.Twitch;
        public Vector2Int Cell => cell;
        public int Height => height;
        /// <summary>One whole breath: open, twitch and shut.</summary>
        public float Period => openTime + twitchTime + shutTime;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            height = Mathf.Max(1, sp.param);
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
            // the second of two walls starts shut, half a breath on from the first: never both shut at once
            if (sp.dir == 1) { phase = Phase.Shut; timer = shutTime; }
            else { phase = Phase.Open; timer = openTime; }
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            SetCells(phase == Phase.Shut ? TileType.PowerDoor : TileType.Empty);
        }

        /// <summary>The test bot (and tests): it stays open.</summary>
        public void HoldOpen()
        {
            held = true;
            if (phase == Phase.Shut) Open();
            phase = Phase.Open; timer = openTime;
        }

        public override void Tick(float dt)
        {
            halfway -= dt;
            if (held) { phase = Phase.Open; timer = openTime; return; }
            timer -= dt;
            if (timer > 0f) return;
            switch (phase)
            {
                case Phase.Open:
                    phase = Phase.Twitch; timer = twitchTime;
                    Sfx.Play("heart_throb", pos + Vector2.up * height * 0.5f, 0.55f, 1.25f);
                    break;
                case Phase.Twitch:
                    phase = Phase.Shut; timer = shutTime; halfway = 0.12f;
                    ClearGap();
                    SetCells(TileType.PowerDoor);
                    Sfx.Play("gulp", pos + Vector2.up * height * 0.5f, 0.8f, 0.7f);
                    break;
                case Phase.Shut:
                    Open();
                    break;
            }
        }

        void Open()
        {
            phase = Phase.Open; timer = openTime; halfway = 0.12f;
            SetCells(TileType.Empty);
            Sfx.Play("heart_throb", pos + Vector2.up * height * 0.5f, 0.4f, 0.8f);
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

        /// <summary>Pushes whoever stands in the gap out to the side they are on (never crushed, never hurt).</summary>
        void ClearGap()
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
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = halfway > 0f ? 2 : phase == Phase.Open ? 0 : phase == Phase.Twitch ? 1 : 3;
            float quiver = phase == Phase.Twitch ? (World.Frame % 4 < 2 ? 0.03f : -0.03f) : 0f;
            sr.transform.localPosition = new Vector3(quiver, 0f, 0f);
            if (f == shown) return;
            shown = f;
            sr.sprite = frames[f];
        }
    }
}

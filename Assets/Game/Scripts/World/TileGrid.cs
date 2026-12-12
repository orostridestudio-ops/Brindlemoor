using System;

namespace Gloomdelve
{
    public enum TileType : byte
    {
        Empty = 0,
        Dirt = 1,        // destructible
        Bedrock = 2,     // indestructible, distinct visuals
        Platform = 3,    // one-way wooden platform
        Ladder = 4,      // climbable; top-most ladder cell acts as a one-way platform
        Spikes = 5,      // non-solid; kills when falling into it
        ArrowTrap = 6,   // solid destructible block with a trap entity
        GoldVein = 7,    // dirt with gold inside (drops gold when destroyed)
        GemVein = 8,     // dirt with a gem inside
        VentBlock = 9,   // solid destructible block with a flame vent entity
        Brick = 10,      // destructible stone brick (final vault)
        Rubble = 11,     // cracked rubble: blocks the way, cleared by bombs (bomb puzzle gates)
        ThinIce = 12,    // a sheet of ice over a drop (Frostdeep): solid, but whatever stands on it too long breaks it (ThinIce)
        IceBlock = 13,   // a block of ice at rest (Frostdeep): solid; a blow sends it sliding (IceBlock)
        PowerDoor = 14,  // a shut door: solid, unbreakable - an iron door (Gearworks) a switch opens a few seconds (PowerDoor), a breathing wall (Wyrmgut) that opens on its breath (BreathWall)
        CartDeck = 15,   // the deck of a rail cart (Gearworks): solid, unbreakable; moves along its rail (RailCart)
        LooseRock = 16,  // loose roof rock held up by a timber prop (Emberdeep): solid; falls when its prop goes (TimberProp)
        GasPocket = 17,  // a pocket of mine gas in the rock (Emberdeep): solid; fire sets it off, the blast breaks rubble (GasPocket)
    }

    /// <summary>Pure data tile grid. (0,0) is bottom-left; y goes up. Out of bounds counts as bedrock.</summary>
    public sealed class TileGrid
    {
        public readonly int Width, Height;
        readonly TileType[] tiles;
        readonly byte[] ropes;

        public event Action<int, int> TileChanged;

        /// <summary>The Mirrormere's two worlds (null in every other level): a body sinking through one band's lake comes
        /// up out of the other's (MirrorInfo).</summary>
        public MirrorInfo mirror;
        /// <summary>A hall whose ground keeps its shape (the tutorial): only these cells can be broken - by a bomb or by
        /// anything else. Null: every cell breaks as its kind allows. (Set from the hall's "breakable" mark.)</summary>
        public System.Collections.Generic.HashSet<UnityEngine.Vector2Int> breakableOnly;

        public TileGrid(int width, int height)
        {
            Width = width; Height = height;
            tiles = new TileType[width * height];
            ropes = new byte[width * height];
        }

        public TileGrid Clone()
        {
            var g = new TileGrid(Width, Height);
            Array.Copy(tiles, g.tiles, tiles.Length);
            g.HasThinIce = HasThinIce;
            g.mirror = mirror;
            g.breakableOnly = breakableOnly;
            Array.Copy(ropes, g.ropes, ropes.Length);
            g.vines.AddRange(vines);
            if (vineAt != null) g.vineAt = (byte[])vineAt.Clone();
            if (honey != null) g.honey = (bool[])honey.Clone();
            if (snow != null) g.snow = (bool[])snow.Clone();
            g.rails.AddRange(rails);
            if (basin != null)
            {
                g.basin = (byte[])basin.Clone();
                g.pools.AddRange(pools);
            }
            return g;
        }

        // ------------------------------------------------------------------ honey (Waxhive)
        // A cell of rock or wax coated in honey: whoever jumps against it in the air sticks to it (PlayerMotor: clinging)
        // and can climb it. The coat counts only while the cell is solid (a bomb takes the wall and its honey).

        bool[] honey;
        public bool HasHoney => honey != null;

        /// <summary>Coats (or uncoats) a cell in honey.</summary>
        public void SetHoney(int x, int y, bool on)
        {
            if (!InBounds(x, y)) return;
            if (honey == null) { if (!on) return; honey = new bool[Width * Height]; }
            honey[y * Width + x] = on;
        }

        /// <summary>A solid cell coated in honey (sticks whoever jumps against it).</summary>
        public bool IsHoney(int x, int y) => honey != null && InBounds(x, y) && honey[y * Width + x] && IsSolid(x, y);

        // ------------------------------------------------------------------ snow (Frostdeep)
        // A cell of open air with a snowdrift lying in it (Snowdrift keeps it): footing there does not slide
        // (PlayerMotor), for the player and the route check alike.
        bool[] snow;

        public void SetSnow(int x, int y, bool on)
        {
            if (!InBounds(x, y)) return;
            if (snow == null) { if (!on) return; snow = new bool[Width * Height]; }
            snow[y * Width + x] = on;
        }

        /// <summary>A snowdrift lies in this cell.</summary>
        public bool IsSnow(int x, int y) => snow != null && InBounds(x, y) && snow[y * Width + x];

        // ------------------------------------------------------------------ rails (Gearworks)
        // A rail runs level across a pit, in the row of the floor at its two ends: a cart (RailCart, 'CartWidth' cells
        // of TileType.CartDeck) rides it from end to end. The grid knows where each rail runs and where its cart is
        // (its deck cells); the route check rides the cart the way the player does (LevelValidator: K.Ride).

        /// <summary>One rail: its row and the first and last cell it runs over.</summary>
        public struct RailDef
        {
            public int row, x0, x1;
            public int Length => x1 - x0 + 1;
        }

        /// <summary>How many cells wide a cart's deck is.</summary>
        public const int CartWidth = 3;

        readonly System.Collections.Generic.List<RailDef> rails = new System.Collections.Generic.List<RailDef>();
        public int RailCount => rails.Count;
        public RailDef GetRail(int i) => rails[i];
        public bool HasRails => rails.Count > 0;

        /// <summary>A rail along row 'row' over cells x0..x1 (longer than a cart).</summary>
        public int AddRail(int row, int x0, int x1)
        {
            if (!InBounds(x0, row) || !InBounds(x1, row) || x1 - x0 + 1 <= CartWidth) return -1;
            rails.Add(new RailDef { row = row, x0 = x0, x1 = x1 });
            return rails.Count - 1;
        }

        /// <summary>The rail whose end is the cell 'side' (-1 left, +1 right) of this cell of ground, or -1: the ledge
        /// cell right next to where the rail starts.</summary>
        public int RailBeside(int x, int row, int side)
        {
            for (int i = 0; i < rails.Count; i++)
            {
                var r = rails[i];
                if (r.row != row) continue;
                if (side > 0 && r.x0 == x + 1) return i;
                if (side < 0 && r.x1 == x - 1) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------ vines (Briarwood Canopy)
        // A vine is stretched level across a gap, from one rock (or a stake on a ledge) to another: it fills the cells
        // of its row between them, and the motor catches it there (PlayerMotor: hand over hand along it), so the route
        // check crosses on it exactly as the player does. The vine itself is drawn by Vine (an entity) - the grid
        // only knows where it runs.

        /// <summary>One vine: the row it runs along (the hands close at y + 0.5), its ends (x0 the left edge of its
        /// first cell, x1 the right edge of its last) and the two cells it is tied to: blow either away and it falls.</summary>
        public struct VineDef
        {
            public int row;
            public float x0, x1;
            public UnityEngine.Vector2Int tieL, tieR;
            public bool cut;
            public float HandY => row + 0.5f;
        }

        readonly System.Collections.Generic.List<VineDef> vines = new System.Collections.Generic.List<VineDef>();
        byte[] vineAt;
        public int VineCount => vines.Count;
        public VineDef GetVine(int i) => vines[i];

        /// <summary>A vine along row 'row' over cells x0..x1, tied to the cells tieL and tieR.</summary>
        public int AddVine(int row, int x0, int x1, UnityEngine.Vector2Int tieL, UnityEngine.Vector2Int tieR)
        {
            if (vines.Count >= 250 || !InBounds(x0, row) || !InBounds(x1, row) || x1 < x0) return -1;
            if (vineAt == null) vineAt = new byte[Width * Height];
            vines.Add(new VineDef { row = row, x0 = x0, x1 = x1 + 1, tieL = tieL, tieR = tieR });
            for (int x = x0; x <= x1; x++) vineAt[row * Width + x] = (byte)vines.Count;
            return vines.Count - 1;
        }

        /// <summary>A vine is gone (what it is tied to blown away): nothing catches it any more.</summary>
        public void CutVine(int i)
        {
            if (vineAt == null || i < 0 || i >= vines.Count) return;
            for (int k = 0; k < vineAt.Length; k++) if (vineAt[k] == i + 1) vineAt[k] = 0;
            var v = vines[i]; v.cut = true; vines[i] = v;
        }

        /// <summary>The vine running through this cell, or -1.</summary>
        public int VineAt(int x, int y) => vineAt != null && InBounds(x, y) ? vineAt[y * Width + x] - 1 : -1;

        // ------------------------------------------------------------------ water (Drowned Grotto)
        // A pool is a basin of cells water can stand in (from its floor up to the highest the tide brings it) and the
        // height of its surface now. A cell is water while it is not solid and lies under that surface. The motor
        // reads it (PlayerMotor: swimming), so the route check sees the water exactly as the player meets it.

        /// <summary>One body of water: its surface now, how low and how high the tide takes it, and its tide's beat.</summary>
        public struct Pool
        {
            public float level, low, high;
            /// <summary>Seconds of one tide (low -> high -> low). 0 = it stays where it is (a boss moves it).</summary>
            public float period;
            /// <summary>Where in its tide it starts (0..1): pools side by side do not rise together.</summary>
            public float phase;
            public int xMin, xMax, yMin, yMax;
            /// <summary>Lava, not water (Cinderfall Caldera): nobody swims in it, it burns whoever falls in. It never has a tide.</summary>
            public bool lava;
        }

        byte[] basin;           // 0 = no pool here, else the pool's index + 1
        readonly System.Collections.Generic.List<Pool> pools = new System.Collections.Generic.List<Pool>();

        public int PoolCount => pools.Count;
        public Pool GetPool(int i) => pools[i];
        public void SetPool(int i, Pool p) => pools[i] = p;

        /// <summary>A new pool over these basin cells (they must not belong to another), its surface at its low tide.</summary>
        public int AddPool(System.Collections.Generic.IList<UnityEngine.Vector2Int> cells, float low, float high, float period, float phase, bool lava = false)
        {
            if (basin == null) basin = new byte[Width * Height];
            if (pools.Count >= 254 || cells == null || cells.Count == 0) return -1;
            int idx = pools.Count;
            var p = new Pool { level = low, low = low, high = Math.Max(low, high), period = lava ? 0f : period, phase = phase, lava = lava, xMin = int.MaxValue, yMin = int.MaxValue, xMax = int.MinValue, yMax = int.MinValue };
            foreach (var c in cells)
            {
                if (!InBounds(c.x, c.y)) continue;
                basin[c.y * Width + c.x] = (byte)(idx + 1);
                p.xMin = Math.Min(p.xMin, c.x); p.xMax = Math.Max(p.xMax, c.x); p.yMin = Math.Min(p.yMin, c.y); p.yMax = Math.Max(p.yMax, c.y);
            }
            pools.Add(p);
            runDirty = true;
            return idx;
        }

        // where the water of each cell's column stops going up: the top of the run of cells of the same pool, not rock
        // (above it: rock, or air that is no part of this pool - an air pocket under a ceiling). Worked out again when
        // a tile or a pool changes.
        short[] runTop;
        bool runDirty = true;

        int RunTop(int x, int y)
        {
            if (runDirty || runTop == null)
            {
                runDirty = false;
                if (runTop == null || runTop.Length != Width * Height) runTop = new short[Width * Height];
                for (int cx = 0; cx < Width; cx++)
                {
                    int cy = Height - 1;
                    while (cy >= 0)
                    {
                        int p = PoolAt(cx, cy);
                        if (p < 0 || IsSolid(cx, cy)) { runTop[cy * Width + cx] = (short)cy; cy--; continue; }
                        int top = cy + 1;           // this run (going down) of the same pool's open cells has its top here
                        while (cy >= 0 && PoolAt(cx, cy) == p && !IsSolid(cx, cy)) { runTop[cy * Width + cx] = (short)top; cy--; }
                    }
                }
            }
            return runTop[y * Width + x];
        }

        /// <summary>The pool whose basin holds this cell, or -1.</summary>
        public int PoolAt(int x, int y) => basin != null && InBounds(x, y) ? basin[y * Width + x] - 1 : -1;

        /// <summary>The height of the water's surface over this cell (its pool's level - or, where the water fills its
        /// column up to rock or to a pocket of air, the top of that), or -infinity where no pool is.</summary>
        public float SurfaceAt(int x, int y) => Surface(x, y, false);

        /// <summary>The height of the lava's surface over this cell, as SurfaceAt is for water; -infinity where no lava is.</summary>
        public float LavaSurfaceAt(int x, int y) => Surface(x, y, true);

        float Surface(int x, int y, bool lava)
        {
            int p = PoolAt(x, y);
            if (p < 0 || pools[p].lava != lava) return float.NegativeInfinity;
            float level = pools[p].level;
            return IsSolid(x, y) ? level : Math.Min(level, RunTop(x, y));
        }

        /// <summary>Rock that holds a pool in - beside its water or under it, not part of its basin - never breaks (drawn
        /// as bedrock, LevelRenderer): a hole in it would leave the water standing in the air. Only plain rock counts
        /// (dirt, its veins, brick); rubble a bomb must clear and the blocks with something in them keep their ways.</summary>
        public bool HoldsPool(int x, int y)
        {
            if (basin == null || !InBounds(x, y) || PoolAt(x, y) >= 0) return false;
            var t = Get(x, y);
            if (t != TileType.Dirt && t != TileType.GoldVein && t != TileType.GemVein && t != TileType.Brick) return false;
            return PoolAt(x - 1, y) >= 0 || PoolAt(x + 1, y) >= 0 || PoolAt(x, y + 1) >= 0;
        }

        /// <summary>The level has lava somewhere.</summary>
        public bool HasLava { get { for (int i = 0; i < pools.Count; i++) if (pools[i].lava) return true; return false; } }

        /// <summary>This cell is (mostly) lava.</summary>
        public bool IsLava(int x, int y) => !IsSolid(x, y) && y + 0.5f < LavaSurfaceAt(x, y);

        /// <summary>The point lies in lava.</summary>
        public bool InLava(float x, float y)
        {
            if (basin == null) return false;
            int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
            return !IsSolid(cx, cy) && y < LavaSurfaceAt(cx, cy);
        }

        /// <summary>This cell is (mostly) under water now.</summary>
        public bool IsWater(int x, int y) => !IsSolid(x, y) && y + 0.5f < SurfaceAt(x, y);

        /// <summary>The point lies under water now.</summary>
        public bool InWater(float x, float y)
        {
            int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
            return !IsSolid(cx, cy) && y < SurfaceAt(cx, cy);
        }

        /// <summary>The surface of the water at a point: its own cell's pool, or the pool of the cell just below (a point
        /// a little above the water still knows where the water is). -infinity where none.</summary>
        public float SurfaceNear(float x, float y)
        {
            int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
            float s = SurfaceAt(cx, cy);
            return float.IsNegativeInfinity(s) ? SurfaceAt(cx, cy - 1) : s;
        }

        /// <summary>Moves every pool that has a tide to where its tide is at this time (seconds). A pool rises a little
        /// faster than it falls and rests a moment at both ends.</summary>
        public void Tide(float time)
        {
            for (int i = 0; i < pools.Count; i++)
            {
                var p = pools[i];
                if (p.period <= 0f || p.high <= p.low) continue;
                float t = (time / p.period + p.phase) % 1f;
                // 0-.35 low, .35-.5 rising, .5-.8 high, .8-1 falling
                float k = t < 0.35f ? 0f : t < 0.5f ? (t - 0.35f) / 0.15f : t < 0.8f ? 1f : 1f - (t - 0.8f) / 0.2f;
                k = k * k * (3f - 2f * k);
                p.level = p.low + (p.high - p.low) * k;
                pools[i] = p;
            }
        }

        /// <summary>Every pool back at its low tide (where the route check measured it).</summary>
        public void LowTide()
        {
            for (int i = 0; i < pools.Count; i++) { var p = pools[i]; p.level = p.low; pools[i] = p; }
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public TileType Get(int x, int y) => InBounds(x, y) ? tiles[y * Width + x] : TileType.Bedrock;

        public void Set(int x, int y, TileType t)
        {
            if (!InBounds(x, y)) return;
            int i = y * Width + x;
            if (tiles[i] == t) return;
            tiles[i] = t;
            if (t == TileType.ThinIce) HasThinIce = true;
            runDirty = true;
            TileChanged?.Invoke(x, y);
        }

        /// <summary>Set without raising change events (used during generation).</summary>
        public void SetRaw(int x, int y, TileType t)
        {
            if (InBounds(x, y)) { tiles[y * Width + x] = t; runDirty = true; if (t == TileType.ThinIce) HasThinIce = true; }
        }

        public static bool IsSolidType(TileType t) =>
            t == TileType.Dirt || t == TileType.Bedrock || t == TileType.ArrowTrap || t == TileType.GoldVein ||
            t == TileType.GemVein || t == TileType.VentBlock || t == TileType.Brick || t == TileType.Rubble ||
            t == TileType.ThinIce || t == TileType.IceBlock || t == TileType.PowerDoor || t == TileType.CartDeck ||
            t == TileType.LooseRock || t == TileType.GasPocket;

        /// <summary>The grid has thin ice somewhere (the route check then tries a run across it).</summary>
        public bool HasThinIce { get; private set; }

        public bool IsSolid(int x, int y) => IsSolidType(Get(x, y));

        /// <summary>One-way surface you can stand on from above.</summary>
        public bool IsPlatformTop(int x, int y)
        {
            var t = Get(x, y);
            if (t == TileType.Platform) return true;
            if (t == TileType.Ladder && Get(x, y + 1) != TileType.Ladder) return true;
            return false;
        }

        public bool IsLadder(int x, int y) => Get(x, y) == TileType.Ladder;
        public bool HasRope(int x, int y) => InBounds(x, y) && ropes[y * Width + x] > 0;
        public bool IsClimbable(int x, int y) => Get(x, y) == TileType.Ladder || HasRope(x, y);
        public bool IsSpike(int x, int y) => Get(x, y) == TileType.Spikes;
        public bool IsEmpty(int x, int y) => Get(x, y) == TileType.Empty;

        public bool IsDestructible(int x, int y)
        {
            if (!InBounds(x, y)) return false;
            // (the Mirrormere's lake shores, the floor along each world's lake, never break: a hole in one is a way
            // through the lake, and it must be a hole in the other too, or the way comes up inside its rock)
            if (mirror != null && (y == mirror.aLake || y == mirror.bLake)) return false;
            if (HoldsPool(x, y)) return false;
            if (breakableOnly != null && !breakableOnly.Contains(new UnityEngine.Vector2Int(x, y))) return false;
            var t = Get(x, y);
            return t != TileType.Empty && t != TileType.Bedrock && t != TileType.PowerDoor && t != TileType.CartDeck;
        }

        public void AddRope(int x, int y, int delta)
        {
            if (!InBounds(x, y)) return;
            int i = y * Width + x;
            int v = ropes[i] + delta;
            ropes[i] = (byte)Math.Max(0, Math.Min(255, v));
        }
    }
}

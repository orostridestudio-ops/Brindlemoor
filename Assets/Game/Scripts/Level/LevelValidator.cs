using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Gloomdelve
{
    public class ValidationResult
    {
        public bool ok;
        public bool exitReachable;
        public bool shopReachable = true;
        public bool goalReachable = true;
        /// <summary>True when a gear gate could be bypassed without the required gear (rejected).</summary>
        public bool bypassed;
        public int nodes;
        public int simulations;
        public double ms;
        public string reason = "";
    }

    /// <summary>
    /// Proves a level can be finished with the basic move set (no bombs, no ropes) by running the REAL PlayerMotor
    /// over a library of input patterns (walks, jumps of several heights and run-ups, ledge hangs, ladder climbs,
    /// platform drops) and searching the graph of resting states. Spikes and falls that would hurt are forbidden.
    /// The recorded inputs can be replayed by the bot in the actual game to confirm the result.
    /// </summary>
    public static class LevelValidator
    {
        enum K : byte { Walk, WalkRelease, Jump, CrawlHang, Drop, ClimbUp, ClimbDown, ClimbJump, HangUp, HangJump, HangDrop, WalkGlide, VineJump, ClingUp, ClingDown, ClingJump, ClingDrop, Run, Ride }

        struct Pattern
        {
            public K kind; public int dir; public int hold; public int runUp; public int delay; public bool walk;
            /// <summary>VineJump: which way along the vine the hands go, and so which way it lets go (walk: dropped, not jumped off).</summary>
            public int dir2;
            public Pattern(K k, int dir = 0, int hold = 0, int runUp = 0, int delay = 0, bool walk = false, int dir2 = 0)
            { kind = k; this.dir = dir; this.hold = hold; this.runUp = runUp; this.delay = delay; this.walk = walk; this.dir2 = dir2; }
        }

        struct Node { public MotorState state; public int parent; public int pattern; }

        static readonly Pattern[] groundPatterns, climbPatterns, hangPatterns, glidePatterns, swimPatterns, vinePatterns, clingPatterns;
        const int MaxFrames = 260;
        /// <summary>The most frames the proof stands on any one cell of thin ice (it breaks at 0.9 s: ThinIce.breakTime).</summary>
        const int ThinIceFrames = 30;

        static LevelValidator()
        {
            var g = new List<Pattern>();
            foreach (int d in new[] { -1, 1 })
            {
                g.Add(new Pattern(K.Walk, d));
                g.Add(new Pattern(K.WalkRelease, d));
                g.Add(new Pattern(K.Walk, d, walk: true));
                g.Add(new Pattern(K.CrawlHang, d));
            }
            foreach (int hold in new[] { 4, 10, 30 }) g.Add(new Pattern(K.Jump, 0, hold));
            foreach (int d in new[] { -1, 1 })
            {
                foreach (int hold in new[] { 4, 10, 30 })
                    foreach (int run in new[] { 0, 10 })
                        g.Add(new Pattern(K.Jump, d, hold, run));
                g.Add(new Pattern(K.Jump, d, 30, 0, 8));
                g.Add(new Pattern(K.Jump, d, 30, 0, 16));
                g.Add(new Pattern(K.Jump, d, 30, 0, 0, true));
                g.Add(new Pattern(K.Jump, d, 12, 0, 0, true));
            }
            // over thin ice (Frostdeep): run on without stopping until there is firm ground underfoot again
            foreach (int d in new[] { -1, 1 }) g.Add(new Pattern(K.Run, d));
            // onto a rail cart (Gearworks), ride it over the pit and walk off at the far end
            foreach (int d in new[] { -1, 1 }) g.Add(new Pattern(K.Ride, d));
            g.Add(new Pattern(K.Drop));
            g.Add(new Pattern(K.ClimbUp));
            g.Add(new Pattern(K.ClimbDown));
            groundPatterns = g.ToArray();

            // Extra patterns only tried when the glider is available: keep JUMP held through the whole fall.
            var gl = new List<Pattern>();
            foreach (int d in new[] { -1, 1 })
            {
                gl.Add(new Pattern(K.Jump, d, 240, 0));
                gl.Add(new Pattern(K.Jump, d, 240, 10));
                gl.Add(new Pattern(K.Jump, d, 240, 0, 14));
                gl.Add(new Pattern(K.WalkGlide, d));
            }
            gl.Add(new Pattern(K.Jump, 0, 240));
            glidePatterns = gl.ToArray();

            // Extra patterns only tried in the water: a long swim up (jump held), straight or to a side, starting at
            // once or after a stretch of swimming along the bottom - to a ledge or a way on high in a flooded room.
            var sw = new List<Pattern>();
            foreach (int hold in new[] { 60, 110 })
            {
                sw.Add(new Pattern(K.Jump, 0, hold));
                foreach (int d in new[] { -1, 1 })
                {
                    sw.Add(new Pattern(K.Jump, d, hold));
                    sw.Add(new Pattern(K.Jump, d, hold, 20));
                    sw.Add(new Pattern(K.Jump, d, hold, 0, 30));
                }
            }
            swimPatterns = sw.ToArray();

            // Extra patterns only tried where vines are stretched (Briarwood Canopy): a jump with up held catches a vine
            // on the way; hand over hand one way for a while (or to its end), then let go - with a jump, or dropped -
            // up held on, so the next vine along is caught too, and crossed the same.
            var vn = new List<Pattern>();
            foreach (int d in new[] { -1, 0, 1 })
                foreach (int run in new[] { 0, 10 })
                {
                    if (d == 0 && run > 0) continue;
                    foreach (int d2 in new[] { -1, 1 })
                        foreach (int along in new[] { 15, 45, 999 })
                            foreach (bool drop in new[] { false, true })
                                vn.Add(new Pattern(K.VineJump, d, 30, run, along, drop, d2));
                }
            vinePatterns = vn.ToArray();

            climbPatterns = new[]
            {
                new Pattern(K.ClimbUp), new Pattern(K.ClimbDown),
                new Pattern(K.ClimbJump, -1, 30), new Pattern(K.ClimbJump, 0, 30), new Pattern(K.ClimbJump, 1, 30),
                new Pattern(K.ClimbJump, -1, 30, 0, 10), new Pattern(K.ClimbJump, 1, 30, 0, 10),
            };
            // Stuck to a honey wall (Waxhive): climb it, slide down it, let go, or leap off it - straight away, held
            // on the way out, or turned back towards the wall after a moment (to the wall across a shaft, or the
            // same one higher up).
            clingPatterns = new[]
            {
                new Pattern(K.ClingUp), new Pattern(K.ClingDown), new Pattern(K.ClingDrop),
                new Pattern(K.ClingJump, 0, 30), new Pattern(K.ClingJump, 0, 10),
                new Pattern(K.ClingJump, 1, 30), new Pattern(K.ClingJump, 1, 10),
                new Pattern(K.ClingJump, -1, 30, 0, 10), new Pattern(K.ClingJump, -1, 30, 0, 20),
            };
            hangPatterns = new[]
            {
                new Pattern(K.HangUp), new Pattern(K.HangDrop),
                new Pattern(K.HangJump, 0, 30), new Pattern(K.HangJump, -1, 30, 0, 12), new Pattern(K.HangJump, 1, 30, 0, 12),
                new Pattern(K.HangJump, -1, 30), new Pattern(K.HangJump, 1, 30),
            };
        }

        public struct Options
        {
            public MotorStats stats;
            public float fallLimit;
            public float speedMult;
            public float jumpMult;
            public float heavySpeed;
            public int maxNodes;
            public int ropeRise;
            public int ropeLength;
            public bool glide;
            /// <summary>Ground grip of the level (LevelData.grip): the proof and the bot slide exactly like the player.</summary>
            public float grip;
            /// <summary>The vines are not used (proving a vine gate cannot be crossed without them).</summary>
            public bool noVines;
            /// <summary>Honey does not stick (proving a honey gate cannot be crossed without clinging).</summary>
            public bool noHoney;
            /// <summary>No riding the carts / rafts (proving a lava gate cannot be crossed without its raft).</summary>
            public bool noRide;
        }

        public static Options DefaultOptions(PlayerConfig cfg) => new Options
        {
            stats = cfg.motor, fallLimit = cfg.fallDamageHeight, speedMult = 1f, jumpMult = 1f, heavySpeed = cfg.heavyCarrySpeed, maxNodes = 6000,
            ropeRise = cfg.ropeThrowHeight, ropeLength = cfg.ropeLength
        };

        // ------------------------------------------------------------------ public API

        /// <summary>Validates entrance -> exit (and entrance -> shop when the level has one).</summary>
        /// <summary>
        /// The level as it is once the player has used the required gear: rubble cleared by bombs and ropes hooked
        /// where a rope thrown from each rope spot would really hook (same code as the rope itself).
        /// </summary>
        public static TileGrid GearGrid(LevelData d, Options o)
        {
            if (d.gateCount <= 0 && !d.grid.HasRails) return d.grid;
            var g = d.grid.Clone();
            Works.TakeCarts(g);                     // (the carts are ridden: K.Ride)
            if (d.gateCount <= 0) return g;
            if (Works.DoorGate(d.gateGear)) Works.OpenDoors(g);        // (strike the switch, the door opens; a breathing wall opens by itself)
            for (int y = 0; y < g.Height; y++)
                for (int x = 0; x < g.Width; x++)
                    if (g.Get(x, y) == TileType.Rubble) g.SetRaw(x, y, TileType.Empty);
            Mine.ClearPockets(g);                   // (fire or a bomb clears a gas pocket as it does rubble)
            foreach (var s in d.ropeSpots)
            {
                int anchor = RopeProjectile.SimulateThrow(g, s.x, s.y, o.ropeRise);
                if (anchor < 0) continue;
                foreach (var c in RopeProjectile.ComputeCells(g, s.x, anchor, o.ropeLength)) g.AddRope(c.x, c.y, 1);
            }
            return g;
        }

        /// <summary>Options with the level's required gear available (e.g. glider -> gliding allowed).</summary>
        public static Options WithGear(LevelData d, Options o)
        {
            if (d.gateCount > 0) GearRegistry.Get(d.gateGear)?.ApplyToValidator(ref o);
            o.grip = d.grip;
            return o;
        }

        public static ValidationResult Validate(LevelData d, Options baseOptions)
        {
            var sw = Stopwatch.StartNew();
            var r = new ValidationResult();
            baseOptions.grip = d.grip;
            var noGear = baseOptions;
            var noGearGrid = d.gateGear == Floe.IceGate ? Floe.WithoutThinIce(d.grid) : d.grid;       // (an ice gate without its ice)
            if (noGearGrid.HasRails) { if (noGearGrid == d.grid) noGearGrid = d.grid.Clone(); Works.TakeCarts(noGearGrid); }        // (doors stay shut)
            noGear.glide = false;
            noGear.noVines = d.gateGear == "vine";
            noGear.noHoney = d.gateGear == "honey";
            noGear.noRide = d.gateGear == Caldera.LavaGate;
            var o = WithGear(d, baseOptions);
            var grid = GearGrid(d, o);
            var start = MotorState.At(new Vector2(d.entrance.x + 0.5f, d.entrance.y));
            var shops = d.shopRects;
            bool needShop = shops.Count > 0;
            bool shopFound = !needShop, exitFound = false;
            Vector2Int exit = d.exit;

            Search(grid, start, o, s =>
            {
                if (!exitFound && IsAtCell(s, exit)) exitFound = true;
                if (!shopFound && s.mode == MotorMode.Normal && s.grounded)
                {
                    var c = new Vector2Int(Mathf.FloorToInt(s.pos.x), Mathf.FloorToInt(s.pos.y + 0.01f));
                    foreach (var rr in shops) if (rr.Contains(c)) { shopFound = true; break; }
                }
                return exitFound && shopFound;
            }, out var stats, null);

            r.nodes = stats.nodes; r.simulations = stats.sims;
            r.exitReachable = exitFound;
            r.shopReachable = shopFound;
            if (d.goal.HasValue)
            {
                // Final level: entrance -> goal, then goal -> exit while carrying the heavy Heartstone.
                var plan = PlanFinal(d, o, out string why);
                r.goalReachable = plan != null;
                if (plan == null) r.reason += why;
                r.exitReachable = r.goalReachable;
            }
            if (d.gatesWanted > 0 && d.gateCount == 0) { r.reason += "no gear gate placed; "; r.ok = false; r.ms = sw.Elapsed.TotalMilliseconds; return r; }
            // (a mirror gate is a wall from floor to roof of its world: there is no way round it there to look for)
            if (d.gateCount > 0 && r.exitReachable && d.gateGear != Mirrormere.Gate)
            {
                // The puzzle must be mandatory: without the gear the exit has to be out of reach.
                int found = Search(noGearGrid, start, noGear, s => IsAtCell(s, exit), out _, null);
                r.bypassed = found >= 0;
                if (r.bypassed) r.reason += "gate can be bypassed without " + d.gateGear + "; ";
            }
            r.ok = r.exitReachable && r.shopReachable && r.goalReachable && !r.bypassed;
            if (!r.exitReachable && !d.goal.HasValue) r.reason += "exit unreachable; ";
            if (!r.shopReachable) r.reason += "shop unreachable; ";
            r.ms = sw.Elapsed.TotalMilliseconds;
            return r;
        }

        public static bool IsAtCell(in MotorState s, Vector2Int c) =>
            s.mode == MotorMode.Normal && s.grounded && Mathf.Abs(s.pos.x - (c.x + 0.5f)) < 0.55f && Mathf.Abs(s.pos.y - c.y) < 0.05f;

        /// <summary>Input frames from start to the first resting state satisfying goal, or null.</summary>
        public static List<MotorInput> FindPath(TileGrid g, MotorState start, Options o, Func<MotorState, bool> goal, out MotorState end)
        {
            int found = Search(g, start, o, goal, out _, null, true);
            end = start;
            if (found < 0) return null;
            return Reconstruct(g, o, found, out end);
        }

        /// <summary>Full bot plan for the final level (walk to Heartstone, pick it up, carry it out).</summary>
        public static List<FrameInput> PlanFinal(LevelData d, Options o, out string reason)
        {
            reason = "";
            o.grip = d.grip;
            var g = d.grid;
            if (!d.goal.HasValue)
            {
                // a last level with no stone lying in it (its keeper carries it): the way is simply entrance -> gate
                var straight = PlanToExit(d, o);
                if (straight == null) reason = "exit unreachable; ";
                return straight;
            }
            var start = MotorState.At(new Vector2(d.entrance.x + 0.5f, d.entrance.y));
            var goal = d.goal.Value;
            var p1 = FindPath(g, start, o, s => IsAtCell(s, goal), out var atGoal);
            if (p1 == null) { reason = "heartstone unreachable; "; return null; }
            var frames = ToFrames(p1);
            // crouch + attack = pick up, then stand
            var s2 = atGoal;
            var pick = new MotorInput { down = true, speedMult = o.speedMult, jumpMult = o.jumpMult, grip = o.grip };
            PlayerMotor.Step(ref s2, pick, g, o.stats, GameConst.Dt);
            frames.Add(new FrameInput { down = true, attackPressed = true });
            var heavy = o;
            heavy.speedMult = o.speedMult * (o.heavySpeed > 0f ? o.heavySpeed : 1f);
            for (int i = 0; i < 3; i++)
            {
                PlayerMotor.Step(ref s2, new MotorInput { speedMult = heavy.speedMult, jumpMult = heavy.jumpMult, grip = o.grip }, g, o.stats, GameConst.Dt);
                frames.Add(default);
            }
            var p2 = FindPath(g, s2, heavy, s => IsAtCell(s, d.exit), out _);
            if (p2 == null) { reason = "exit unreachable while carrying the Heartstone; "; return null; }
            frames.AddRange(ToFrames(p2));
            frames.Add(new FrameInput { interactPressed = true });
            return frames;
        }

        /// <summary>Bot plan for a normal level: inputs from the entrance to the exit door, ending with "enter".</summary>
        public static List<FrameInput> PlanToExit(LevelData d, Options o)
        {
            var start = MotorState.At(new Vector2(d.entrance.x + 0.5f, d.entrance.y));
            o = WithGear(d, o);
            var p = FindPath(GearGrid(d, o), start, o, s => IsAtCell(s, d.exit), out _);
            if (p == null) return null;
            var frames = ToFrames(p);
            frames.Add(new FrameInput { interactPressed = true });
            return frames;
        }

        public static List<FrameInput> ToFrames(List<MotorInput> inputs)
        {
            var list = new List<FrameInput>(inputs.Count);
            foreach (var i in inputs)
                list.Add(new FrameInput { x = i.x, up = i.up, down = i.down, walk = i.walk, jumpPressed = i.jumpPressed, jumpHeld = i.jumpHeld });
            return list;
        }

        // ------------------------------------------------------------------ search

        public struct SearchStats { public int nodes; public int sims; }

        [ThreadStatic] static List<Node> nodes;
        [ThreadStatic] static TileGrid lastGrid;

        static int Key(TileGrid g, in MotorState s)
        {
            int cx = Mathf.Clamp(Mathf.FloorToInt(s.pos.x), 0, g.Width - 1);
            int cy = Mathf.Clamp(Mathf.FloorToInt(s.pos.y + 0.01f), 0, g.Height - 1);
            int m = s.mode == MotorMode.Climb ? 1 : s.mode == MotorMode.Hang ? (s.hangDir < 0 ? 2 : 3) : s.mode == MotorMode.Cling ? (s.hangDir < 0 ? 4 : 5) : 0;
            return ((cy * g.Width) + cx) * 6 + m;
        }

        static int Search(TileGrid g, MotorState start, Options o, Func<MotorState, bool> goal, out SearchStats st, List<MotorInput> unused, bool keepNodes = false)
        {
            st = default;
            if (nodes == null) nodes = new List<Node>(4096);
            nodes.Clear();
            lastGrid = g;
            var visited = new bool[g.Width * g.Height * 6];
            var q = new Queue<int>();
            nodes.Add(new Node { state = start, parent = -1, pattern = -1 });
            visited[Key(g, start)] = true;
            q.Enqueue(0);
            if (goal(start)) return 0;
            while (q.Count > 0)
            {
                int n = q.Dequeue();
                var s = nodes[n].state;
                var pats = s.mode == MotorMode.Climb ? climbPatterns : s.mode == MotorMode.Hang ? hangPatterns : s.mode == MotorMode.Cling ? clingPatterns : groundPatterns;
                int baseIdx = s.mode == MotorMode.Climb ? 1000 : s.mode == MotorMode.Hang ? 2000 : s.mode == MotorMode.Cling ? 6000 : 0;
                // (in the water the long swims are tried as well; with the glider, the glides)
                var extras = s.mode == MotorMode.Normal && s.swimming ? swimPatterns : o.glide && s.mode == MotorMode.Normal ? glidePatterns
                    : !o.noVines && g.VineCount > 0 && (s.mode == MotorMode.Normal || s.mode == MotorMode.Vine) ? vinePatterns : null;      // (a plain jump may end on a vine too)
                int extraBase = extras == swimPatterns ? 4000 : extras == vinePatterns ? 5000 : 3000;
                int total = pats.Length + (extras != null ? extras.Length : 0);
                for (int pi = 0; pi < total; pi++)
                {
                    bool extra = pi >= pats.Length;
                    var pat = extra ? extras[pi - pats.Length] : pats[pi];
                    if (!Applicable(pat, s, g)) continue;
                    st.sims++;
                    if (!Simulate(g, s, pat, o, out var end, null)) continue;
                    int k = Key(g, end);
                    if (visited[k]) continue;
                    visited[k] = true;
                    nodes.Add(new Node { state = end, parent = n, pattern = extra ? extraBase + (pi - pats.Length) : baseIdx + pi });
                    int idx = nodes.Count - 1;
                    st.nodes = nodes.Count;
                    if (goal(end)) return idx;
                    if (nodes.Count >= o.maxNodes) return -1;
                    q.Enqueue(idx);
                }
            }
            st.nodes = nodes.Count;
            return -1;
        }

        static Pattern GetPattern(int id)
        {
            if (id >= 6000) return clingPatterns[id - 6000];
            if (id >= 5000) return vinePatterns[id - 5000];
            if (id >= 4000) return swimPatterns[id - 4000];
            if (id >= 3000) return glidePatterns[id - 3000];
            if (id >= 2000) return hangPatterns[id - 2000];
            if (id >= 1000) return climbPatterns[id - 1000];
            return groundPatterns[id];
        }

        static List<MotorInput> Reconstruct(TileGrid g, Options o, int idx, out MotorState end)
        {
            var chain = new List<int>();
            for (int i = idx; i > 0; i = nodes[i].parent) chain.Add(i);
            chain.Reverse();
            var inputs = new List<MotorInput>();
            end = nodes[idx].state;
            foreach (int i in chain)
            {
                var from = nodes[nodes[i].parent].state;
                Simulate(g, from, GetPattern(nodes[i].pattern), o, out _, inputs);
            }
            return inputs;
        }

        // ------------------------------------------------------------------ pattern simulation

        static bool Applicable(in Pattern p, in MotorState s, TileGrid g)
        {
            int cx = Mathf.FloorToInt(s.pos.x);
            switch (p.kind)
            {
                case K.Run:
                {
                    // only where thin ice lies ahead underfoot
                    if (!g.HasThinIce || s.mode != MotorMode.Normal || !s.grounded) return false;
                    int row = Mathf.FloorToInt(s.pos.y - 0.02f);
                    for (int k = 0; k <= 3; k++) if (g.Get(cx + p.dir * k, row) == TileType.ThinIce) return true;
                    return false;
                }
                case K.Ride:
                {
                    // only on the ledge beside the end of a rail (or a cell back from it)
                    if (!g.HasRails || s.mode != MotorMode.Normal || !s.grounded) return false;
                    int row = Mathf.FloorToInt(s.pos.y - 0.02f);
                    return g.RailBeside(cx, row, p.dir) >= 0 || g.RailBeside(cx + p.dir, row, p.dir) >= 0;
                }
                case K.Drop:
                {
                    int row = Mathf.FloorToInt(s.pos.y - 0.02f);
                    return s.grounded && g.IsPlatformTop(cx, row) && !g.IsSolid(cx, row);
                }
                case K.ClimbUp:
                    return s.mode == MotorMode.Climb || g.IsClimbable(cx, Mathf.FloorToInt(s.pos.y + 0.3f));
                case K.ClimbDown:
                    return s.mode == MotorMode.Climb || g.IsLadder(cx, Mathf.FloorToInt(s.pos.y - 0.05f));
                case K.CrawlHang:
                {
                    // only near an edge in that direction
                    int row = Mathf.FloorToInt(s.pos.y - 0.02f);
                    int nx = Mathf.FloorToInt(s.pos.x + p.dir * 0.9f);
                    return !g.IsSolid(nx, row) && !g.IsPlatformTop(nx, row);
                }
            }
            return true;
        }

        /// <summary>
        /// A ride on a rail cart (RailCart, same numbers): walk on to the middle of its deck (it waits at this end - an
        /// empty cart always rolls to the end nearer the player), stand while it rolls to the far end, walk off there.
        /// The grid has no carts in it (Works.TakeCarts): the walk on is made with the cart at the near end, the walk off
        /// with it at the far end (Works.WithCartAt).
        /// </summary>
        static bool SimulateRide(TileGrid g, MotorState s, int dir, Options o, out MotorState end, List<MotorInput> record)
        {
            end = s;
            if (o.noRide) return false;
            int row = Mathf.FloorToInt(s.pos.y - 0.02f), cx = Mathf.FloorToInt(s.pos.x);
            int ri = g.RailBeside(cx, row, dir);
            if (ri < 0) ri = g.RailBeside(cx + dir, row, dir);
            if (ri < 0) return false;
            var r = g.GetRail(ri);
            var near = Works.WithCartAt(g, ri, -dir);
            var far = Works.WithCartAt(g, ri, dir);
            float deckL = dir > 0 ? r.x0 : r.x1 + 1 - TileGrid.CartWidth;
            float middle = deckL + TileGrid.CartWidth * 0.5f;
            var neutral = new MotorInput { speedMult = o.speedMult, jumpMult = o.jumpMult, glide = o.glide, grip = o.grip, noVines = o.noVines, noHoney = o.noHoney };
            bool Bad(in MotorState st) => st.hitSpikes || st.hitLava || st.pos.y < row + 0.9f || (st.landed && st.fallDistance >= o.fallLimit);

            // on to the deck, to its middle
            int f = 0, boarded = -1;
            bool released = false;
            for (; ; f++)
            {
                if (f > 120) return false;
                var i = neutral;
                if (!released && dir * (s.pos.x - middle) < -0.35f) i.x = dir; else released = true;
                record?.Add(i);
                PlayerMotor.Step(ref s, i, near, o.stats, GameConst.Dt);
                if (Bad(s)) return false;
                if (boarded < 0 && s.grounded && s.pos.x >= deckL - 0.05f && s.pos.x <= deckL + TileGrid.CartWidth + 0.05f) boarded = f;
                if (released && IsRest(s)) break;
            }
            if (boarded < 0 || s.pos.x < deckL || s.pos.x > deckL + TileGrid.CartWidth) return false;
            // stand while it rolls (it sets off 'BoardDelay' after someone steps on; a few frames to spare)
            float shift = r.Length - TileGrid.CartWidth;
            int arrive = boarded + Mathf.CeilToInt((RailCart.BoardDelay + shift / RailCart.Speed) / GameConst.Dt) + 8;
            for (; f < arrive; f++) record?.Add(neutral);
            s.pos.x += dir * shift;
            // and off at the far end, on to firm ground
            released = false;
            for (int k = 0; ; k++)
            {
                if (k > 120) return false;
                var i = neutral;
                int fx = Mathf.FloorToInt(s.pos.x);
                bool off = dir > 0 ? fx > r.x1 : fx < r.x0;
                if (!released && !(off && s.grounded && Mathf.Abs(s.pos.x - (fx + 0.5f)) < 0.3f)) i.x = dir; else released = true;
                record?.Add(i);
                PlayerMotor.Step(ref s, i, far, o.stats, GameConst.Dt);
                if (Bad(s)) return false;
                if (released && IsRest(s)) break;
            }
            int ex = Mathf.FloorToInt(s.pos.x);
            if (dir > 0 ? ex <= r.x1 : ex >= r.x0) return false;
            end = s;
            return true;
        }

        static bool IsRest(in MotorState s)
        {
            switch (s.mode)
            {
                case MotorMode.Normal: return s.grounded && Mathf.Abs(s.vel.x) < 0.01f && s.jumpBuffer <= 0f;
                case MotorMode.Climb: return s.vel.y == 0f && s.jumpBuffer <= 0f;
                case MotorMode.Hang: return s.jumpBuffer <= 0f;
                case MotorMode.Cling: return s.vel.y == 0f && s.jumpBuffer <= 0f;
                default: return false;
            }
        }

        static bool Simulate(TileGrid g, MotorState s, Pattern p, Options o, out MotorState end, List<MotorInput> record)
        {
            if (p.kind == K.Ride) return SimulateRide(g, s, p.dir, o, out end, record);
            end = s;
            int startCX = Mathf.FloorToInt(s.pos.x);
            int startProbe = Mathf.FloorToInt(s.pos.y + 0.3f);
            MotorMode startMode = s.mode;
            int startHang = s.hangDir;
            bool released = false, airborneSeen = false, climbing = s.mode == MotorMode.Climb;
            int jumpFrame = p.runUp;
            var neutral = new MotorInput { speedMult = o.speedMult, jumpMult = o.jumpMult, glide = o.glide, grip = o.grip, noVines = o.noVines, noHoney = o.noHoney };
            int swingFrames = 0, catches = 0, letGoAt = -1;
            int iceX = -1, iceY = -1, iceFrames = 0;

            for (int f = 0; f < MaxFrames; f++)
            {
                MotorInput i = neutral;
                if (!released)
                {
                    switch (p.kind)
                    {
                        case K.Run:
                        {
                            // on until firm ground (not thin ice) a cell or more on, or a wall stops it
                            int row = Mathf.FloorToInt(s.pos.y - 0.02f), cx = Mathf.FloorToInt(s.pos.x);
                            if (f > 3 && s.grounded && s.mode == MotorMode.Normal && ((cx != startCX && g.Get(cx, row) != TileType.ThinIce) || Mathf.Abs(s.vel.x) < 0.01f))
                            { released = true; break; }
                            if (f > 200) return false;
                            i.x = p.dir;
                            break;
                        }
                        case K.Walk:
                        case K.WalkRelease:
                            if (s.mode != MotorMode.Normal || (f > 0 && s.grounded && (Mathf.FloorToInt(s.pos.x) != startCX)) ||
                                (p.kind == K.WalkRelease && !s.grounded) || (airborneSeen && s.grounded) ||
                                (f > 3 && s.grounded && Mathf.Abs(s.vel.x) < 0.01f))
                                released = true;
                            else { i.x = p.dir; i.walk = p.walk; }
                            if (!s.grounded) airborneSeen = true;
                            break;
                        case K.Jump:
                        case K.ClimbJump:
                        case K.HangJump:
                            if (f > jumpFrame && (s.mode == MotorMode.Hang || s.mode == MotorMode.Climb || (s.mode == MotorMode.Cling && !s.grabbedThisStep && f > 1) || (airborneSeen && s.grounded)))
                            { released = true; break; }
                            if (f > jumpFrame && !s.grounded) airborneSeen = true;
                            if (f < jumpFrame) i.x = p.dir;
                            else
                            {
                                if (f == jumpFrame) i.jumpPressed = true;
                                i.jumpHeld = f < jumpFrame + p.hold;
                                if (f >= jumpFrame + p.delay) i.x = p.dir;
                                i.walk = p.walk;
                            }
                            if (f > jumpFrame + 200) released = true;
                            break;
                        case K.VineJump:
                            // 1. the jump, up held, until a vine is caught (landing first: no vine there - nothing new)
                            if (s.mode == MotorMode.Vine)
                            {
                                if (swingFrames == 0) catches++;
                                if (catches > 3) return false;
                                swingFrames++;
                                // 2. along it one way so long (or to where it stops), then let go: a jump, or dropped
                                i.x = p.dir2;
                                if (swingFrames > p.delay || (swingFrames > 3 && Mathf.Abs(s.vel.x) < 0.01f))
                                {
                                    if (p.walk) i.down = true; else { i.jumpPressed = true; i.jumpHeld = true; }
                                    letGoAt = f; swingFrames = 0;
                                }
                                break;
                            }
                            if (catches == 0)
                            {
                                if (f > jumpFrame && !s.grounded) airborneSeen = true;
                                if (airborneSeen && s.grounded) return false;
                                if (f < jumpFrame) i.x = p.dir;
                                else
                                {
                                    if (f == jumpFrame) i.jumpPressed = true;
                                    i.jumpHeld = f < jumpFrame + p.hold;
                                    i.x = p.dir; i.up = true;
                                }
                                if (f > jumpFrame + 120) return false;
                                break;
                            }
                            // 3. in the air after letting go: on the same way, up held (the next vine), until down
                            if (s.grounded) { released = true; break; }
                            i.x = p.dir2; i.up = true; i.jumpHeld = f < letGoAt + 12;
                            break;
                        case K.WalkGlide:
                            // walk off a ledge with JUMP held (no press): glide down
                            if (s.mode != MotorMode.Normal || (airborneSeen && s.grounded) || (f > 3 && s.grounded && Mathf.Abs(s.vel.x) < 0.01f))
                            { released = true; break; }
                            if (!s.grounded) airborneSeen = true;
                            i.x = p.dir; i.jumpHeld = true;
                            if (f > 240) released = true;
                            break;
                        case K.CrawlHang:
                            if (s.mode == MotorMode.Hang) { released = true; break; }
                            if (f > 90) return false;
                            i.down = true; i.x = p.dir;
                            break;
                        case K.Drop:
                            if (f == 0) { i.down = true; i.jumpPressed = true; i.jumpHeld = true; }
                            else if (f < 4) i.down = true;
                            else released = true;
                            break;
                        case K.ClimbUp:
                            if (s.mode == MotorMode.Climb) climbing = true;
                            if (climbing && (s.mode != MotorMode.Climb || Mathf.FloorToInt(s.pos.y + 0.3f) != startProbe || (f > 2 && s.vel.y == 0f)))
                            { released = true; break; }
                            if (!climbing && f > 4) return false;
                            i.up = true;
                            break;
                        case K.ClimbDown:
                            if (s.mode == MotorMode.Climb) climbing = true;
                            if (climbing && f > 1 && (s.mode != MotorMode.Climb || Mathf.FloorToInt(s.pos.y + 0.3f) != startProbe))
                            { released = true; break; }
                            if (!climbing && f > 4) return false;
                            i.down = true;
                            break;
                        case K.HangUp:
                            if (s.mode == MotorMode.Normal) { released = true; break; }
                            if (f > 60) return false;
                            i.up = true;
                            break;
                        case K.HangDrop:
                            if (f == 0) i.down = true; else released = true;
                            break;
                        case K.ClingUp:
                            // up until the hands stop (the honey ends) or it is over the top onto the floor
                            if (s.mode == MotorMode.Normal || (s.mode == MotorMode.Cling && f > 2 && s.vel.y == 0f)) { released = true; break; }
                            if (f > 240) return false;
                            i.up = true;
                            break;
                        case K.ClingDown:
                            if (s.mode != MotorMode.Cling || (f > 2 && s.vel.y == 0f)) { released = true; break; }
                            if (f > 240) return false;
                            i.down = true;
                            break;
                        case K.ClingDrop:
                            if (f == 0) i.x = -startHang; else released = true;
                            break;
                        case K.ClingJump:
                        {
                            // jump off; then held away (dir 1), let be (0) or turned back towards the wall (-1) after the delay
                            if (f > 0 && (s.mode == MotorMode.Hang || s.mode == MotorMode.Climb || s.mode == MotorMode.Cling || (airborneSeen && s.grounded)))
                            { released = true; break; }
                            if (f > 0 && !s.grounded) airborneSeen = true;
                            if (f == 0) i.jumpPressed = true;
                            i.jumpHeld = f < p.hold;
                            if (f >= p.delay) i.x = p.dir * -startHang;
                            if (f > 200) released = true;
                            break;
                        }
                    }
                }

                record?.Add(i);
                PlayerMotor.Step(ref s, i, g, o.stats, GameConst.Dt);
                if (s.hitSpikes || s.hitLava) return false;
                if (g.HasThinIce)
                {
                    // never long on one cell of thin ice (it would break), never resting on it
                    int ix = Mathf.FloorToInt(s.pos.x), iy = Mathf.FloorToInt(s.pos.y - 0.02f);
                    if (s.mode == MotorMode.Normal && s.grounded && g.Get(ix, iy) == TileType.ThinIce)
                    {
                        if (ix == iceX && iy == iceY) iceFrames++; else { iceX = ix; iceY = iy; iceFrames = 1; }
                        if (iceFrames > ThinIceFrames || (released && IsRest(s))) return false;
                    }
                    else iceFrames = 0;
                }
                if (s.landed && s.fallDistance >= o.fallLimit) return false;
                if (s.pos.y < 0.5f || s.pos.x < 0.5f || s.pos.x > g.Width - 0.5f) return false;
                if (released && IsRest(s))
                {
                    end = s;
                    return true;
                }
            }
            return false;
        }
    }
}

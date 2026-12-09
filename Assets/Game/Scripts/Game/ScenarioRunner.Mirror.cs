using System.Collections;
using System.IO;
using UnityEngine;

namespace Gloomdelve
{
    public static partial class ScenarioRunner
    {
        // ------------------------------------------------------------------ The Mirrormere
        // A map of two worlds (MirrorInfo): B, the one below, in rows 2..11 (its lake under its floor at row 2), empty
        // rows 12..15, A in rows 16..25 (its lake under its floor at row 16). Both floors have the same two holes; A has
        // a wall at column 13 floor to roof, B has none.
        static readonly MirrorInfo MirrorWalkInfo = new MirrorInfo { bLake = 2, bTop = 12, aLake = 16, aTop = 26 };

        static void MirrorWalkMap(char[,] m)
        {
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < 26; y++) m[x, y] = '.';
            foreach (int floor in new[] { 2, 16 })
                for (int x = 1; x < W - 1; x++) m[x, floor] = (x == 8 || x == 9 || x == 17 || x == 18) ? '.' : '#';
            for (int x = 1; x < W - 1; x++) m[x, 11] = 'X';            // B's roof
            for (int y = 2; y < 12; y++) { m[0, y] = 'X'; m[W - 1, y] = 'X'; }
            for (int y = 17; y < 26; y++) m[13, y] = 'X';                // the wall that shuts the way above
            m[3, 17] = 'S';
            m[22, 17] = 'G';
        }

        static IEnumerator MirrorWalkCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.Expect(mi != null && Object.FindAnyObjectByType<MirrorView>() != null, "the level has its mirror and the view that draws the world below");
            int hp0 = c.run.health;
            bool wasBelow = false, cameUpPast = false;
            float lowestSeen = 99f;
            string shots = OutDir;
            c.Bot(Seq((420, F(x: 1))));
            for (int f = 0; f < 420; f++)
            {
                yield return new WaitForFixedUpdate();
                if (c.p.pos.y < mi.bTop) wasBelow = true;
                if (wasBelow && c.p.pos.y >= mi.aLake && c.p.pos.x > 14f) cameUpPast = true;
                lowestSeen = Mathf.Min(lowestSeen, MirrorInfo.Seen(c.p.pos).y);
                if (f == 40 || f == 120 || f == 200)
                    ScreenCapture.CaptureScreenshot(Path.Combine(shots, $"mirror_walk_{f}.png"));
                if (cameUpPast && c.p.grounded && c.p.pos.x > 20f) break;
            }
            yield return new WaitForSecondsRealtime(0.3f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shots, "mirror_walk_end.png"));
            c.Expect(wasBelow, $"the climber went through the lake into the world below (lowest seen {lowestSeen:0.0})");
            c.Expect(cameUpPast, $"and came up into the world above past the wall (at {c.p.pos.x:0.0}, {c.p.pos.y:0.0})");
            c.Expect(c.run.health == hp0, $"the dive does not hurt ({hp0} -> {c.run.health})");
        }

        /// <summary>A blast on the shore of the world below: the shore stays (it once broke there and not above, and the
        /// player standing in the hole sank, came up inside the rock above, was pushed back down, sank... for ever).</summary>
        static IEnumerator MirrorShoreCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            var g = c.world.Grid;
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, mi.aLake + 1f);
            g.Set(22, mi.bLake + 1, TileType.Dirt);
            yield return c.Frames(10);
            c.world.Explode(new Vector2(22.5f, mi.bLake + 0.6f), 2.5f, null);
            yield return c.Frames(5);
            c.Expect(g.IsSolid(22, mi.bLake) && g.IsSolid(22, mi.aLake) && g.IsSolid(21, mi.bLake) && g.IsSolid(23, mi.bLake),
                "the blast left the shore of the world below whole, and the world above's over it");
            c.Expect(!g.IsSolid(22, mi.bLake + 1), "(it did break what stood on the shore)");
            c.run.health = Mathf.Max(c.run.health, 8);
            c.Teleport(22.5f, mi.bLake + 1f);
            int swaps = 0; bool below = true; float lo = 99f, hi = -99f;
            for (int f = 0; f < 150; f++)
            {
                yield return new WaitForFixedUpdate();
                bool b = mi.InB(c.p.pos.y);
                if (b != below) swaps++;
                below = b;
                if (f > 30) { lo = Mathf.Min(lo, c.p.pos.y); hi = Mathf.Max(hi, c.p.pos.y); }
                if (f == 60) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_shore.png"));
            }
            c.Expect(swaps == 0 && hi - lo < 0.05f && c.p.grounded, $"standing where the blast was, the player stays put in the world below ({swaps} trips through the lake, y {lo:0.00}..{hi:0.00})");
        }

        /// <summary>A ladder in each world at x 22: above, the up key climbs it; below (drawn upside down, the ladder
        /// hanging down the screen from the floor) the down key does - the key that points the way it goes on screen.</summary>
        static IEnumerator MirrorKeysCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            var g = c.world.Grid;
            for (int k = 1; k <= 6; k++) { g.Set(22, mi.aLake + k, TileType.Ladder); g.Set(22, mi.bLake + k, TileType.Ladder); }
            foreach (bool below in new[] { false, true })
            {
                int lake = below ? mi.bLake : mi.aLake;
                foreach (bool keyUp in new[] { true, false })
                {
                    c.Bot(Seq((10, F())));
                    c.Teleport(22.5f, lake + 1f);
                    yield return c.Frames(15);
                    float seen0 = MirrorInfo.Seen(c.p.pos).y, y0 = c.p.pos.y;
                    c.Bot(Seq((40, F(up: keyUp, down: !keyUp)), (5, F())));
                    yield return c.Frames(45);
                    float seenMove = MirrorInfo.Seen(c.p.pos).y - seen0;
                    string w = below ? "below" : "above", key = keyUp ? "up" : "down";
                    // the key that points the way the ladder runs on screen climbs it, and on screen the climber goes that way
                    bool shouldClimb = below ? !keyUp : keyUp;
                    if (shouldClimb)
                        c.Expect(c.p.pos.y > y0 + 1.5f && (keyUp ? seenMove > 1.5f : seenMove < -1.5f), $"{w}, the {key} key climbs the ladder - {key} on the screen ({seenMove:+0.0;-0.0} seen)");
                    else
                        c.Expect(c.p.pos.y < y0 + 0.2f, $"{w}, the {key} key does not climb it (moved {c.p.pos.y - y0:+0.0;-0.0})");
                }
            }
        }

        /// <summary>Through the hole at x 8..9 of MirrorWalkMap, the way a player takes it: on, straight down, and back.</summary>
        static IEnumerator MirrorDiveCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            // walking on: into the hole and out onto the ground past it below, with the key held all the way
            c.Bot(Seq((10, F())));
            c.Teleport(5.5f, mi.aLake + 1f);
            yield return c.Frames(10);
            int trips = 0, landedAt = -1; bool below = false;
            for (int f = 0; f < 120 && landedAt < 0; f++)
            {
                c.Bot(Seq((1, F(x: 1))));
                yield return new WaitForFixedUpdate();
                bool b = mi.InB(c.p.pos.y);
                if (b != below) trips++;
                below = b;
                if (b && c.p.grounded && c.p.pos.x > 10f) landedAt = f;
            }
            c.Expect(landedAt >= 0 && trips == 1, $"walking on, the player went through once and stood on the far side below after {landedAt} steps ({trips} trips through the lake, at {c.p.pos.x:0.0}, {c.p.pos.y:0.0})");

            // let go over the hole: how far clear of the shore it comes up below
            c.Bot(Seq((10, F())));
            c.Teleport(9f, mi.aLake + 1f);
            float peak = -99f; below = false;
            for (int f = 0; f < 60; f++)
            {
                yield return new WaitForFixedUpdate();
                if (mi.InB(c.p.pos.y)) { below = true; peak = Mathf.Max(peak, c.p.pos.y); }
                else if (below) break;
            }
            float clear = peak - (mi.bLake + 1f);
            c.Expect(below && clear >= 0.8f, $"let go in the hole, the feet came up {clear:0.00} over the shore below (a tile clear: room to step onto it)");

            // turned back: in through the hole, then the other key - onto the near side's ground below
            c.Bot(Seq((10, F())));
            c.Teleport(5.5f, mi.aLake + 1f);
            yield return c.Frames(10);
            bool through = false, back = false;
            for (int f = 0; f < 150 && !back; f++)
            {
                c.Bot(Seq((1, F(x: through ? -1 : 1))));
                yield return new WaitForFixedUpdate();
                if (mi.InB(c.p.pos.y)) through = true;
                if (through && mi.InB(c.p.pos.y) && c.p.grounded && c.p.pos.x < 8f) back = true;
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_dive_back.png"));
            c.Expect(back, $"turned back once through, it stepped onto the near side's ground below (at {c.p.pos.x:0.0}, {c.p.pos.y:0.0})");
        }

        // ------------------------------------------------------------------ The Mirrormere's bosses
        // Their halls in the two worlds of MirrorWalkInfo: B's floor at row 2, A's at row 16, 32 cells wide. Mirth and
        // Mourn's is all lake, its face sealed; the Reflection's floors are bare bedrock from wall to wall.
        static void MirrorHall(char[,] m, bool lake)
        {
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < 26; y++) m[x, y] = '.';
            // (the lake hall has no ground: all of it is the lake's sealed face - MirrorSealedInfo)
            foreach (int floor in new[] { 2, 16 })
                for (int x = 1; x < W - 1; x++) m[x, floor] = lake ? '.' : 'X';
            for (int x = 1; x < W - 1; x++) m[x, 11] = 'X';            // B's roof
            m[3, lake ? 16 : 17] = 'S';
            m[W - 4, lake ? 16 : 17] = 'G';
        }

        /// <summary>Mirth and Mourn's hall: the two worlds of MirrorWalkInfo, the lake's face sealed (the floor of both).</summary>
        static readonly MirrorInfo MirrorSealedInfo = new MirrorInfo { bLake = 2, bTop = 12, aLake = 16, aTop = 26, sealedFace = true };

        /// <summary>Clears what a move left behind and puts the player at x on the floor of the world asked.</summary>
        static IEnumerator MirrorSettle(Ctx c, float x, bool below)
        {
            foreach (var e in c.world.Entities) if (!e.Dead && (e is BossShot || e is Bomb)) e.Despawn();
            c.Bot(Seq((10, F())));
            c.run.health = Mathf.Max(c.run.health, 8);
            var mi = c.world.Grid.mirror;
            c.Teleport(x, (below ? mi.bLake : mi.aLake) + 1f);
            yield return c.Frames(40);
        }

        /// <summary>The bot's dodge for things falling on its floor: it heads for the spot on [lo, hi] farthest from
        /// where any of them will come down through its body's height (or a hand of shadow will come up).</summary>
        static void WeaveFeathers(Ctx c, float lo, float hi)
        {
            // each feather sweeps a stretch of x while it passes the body's height: from where it reaches the head to
            // where it reaches the feet (or from where it is now, when it is already that low)
            var spans = new System.Collections.Generic.List<Vector2>();
            float head = c.p.pos.y + 1f, feet = c.p.pos.y - 0.2f;
            foreach (var e in c.world.Entities)
                if (e is BossShot s && !s.Dead && s.vel.y < -0.1f && s.pos.y > feet)
                {
                    float k = s.vel.x / -s.vel.y;
                    float xa = s.pos.y > head ? s.pos.x + k * (s.pos.y - head) : s.pos.x, xb = s.pos.x + k * (s.pos.y - feet);
                    spans.Add(new Vector2(Mathf.Min(xa, xb), Mathf.Max(xa, xb)));
                }
            // (and the hands of shadow coming up out of its floor: their own columns)
            foreach (var e in c.world.Entities)
                if (e is BossShot s && !s.Dead && s.displayName == "a hand of shadow" && Mathf.Abs(s.pos.y - c.p.pos.y) < 1f)
                    spans.Add(new Vector2(s.pos.x - 0.75f, s.pos.x + 0.75f));
            float best = c.p.pos.x, bestD = -99f;
            for (float x = lo; x <= hi; x += 0.1f)
            {
                float d = 99f;
                foreach (var sp in spans) d = Mathf.Min(d, x < sp.x ? sp.x - x : x > sp.y ? x - sp.y : 0f);
                d -= Mathf.Abs(x - c.p.pos.x) * 0.05f;        // (of two as good, the nearer)
                if (d > bestD) { bestD = d; best = x; }
            }
            float dx = best - c.p.pos.x;
            c.Bot(Seq((1, F(x: Mathf.Abs(dx) < 0.15f ? 0 : dx > 0 ? 1 : -1))));
        }

        /// <summary>The bot's dodge for things running along the floor (the broken moon's horns): a low one coming close is
        /// jumped; a high one (over the head) is let pass standing.</summary>
        static void JumpLowBlades(Ctx c)
        {
            if (!c.p.grounded) return;
            foreach (var e in c.world.Entities)
                if (e is BossShot s && !s.Dead && s.hang <= 0f && Mathf.Abs(s.vel.x) > 1f && s.pos.y - c.p.pos.y < 0.6f && s.pos.y - c.p.pos.y > -0.5f &&
                    Mathf.Sign(c.p.pos.x - s.pos.x) == Mathf.Sign(s.vel.x) && Mathf.Abs(c.p.pos.x - s.pos.x) < Mathf.Abs(s.vel.x) * 0.3f + 0.6f)
                { c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (1, F()))); return; }
        }

        /// <summary>The bot's dodge for the blades of night: each is aimed at where it stands - a steep one coming down at it,
        /// a few steps on, away from where it came; a low, flat one, a jump as it comes, out of its line.</summary>
        static void DodgeBlades(Ctx c, float hi = 24f)
        {
            int step = 0; bool jump = false, stayDown = false;
            foreach (var e in c.world.Entities)
                if (e is SpiritShot bs && !bs.Dead && bs.displayName == "a blade of night" && bs.hang <= 0f && bs.vel.sqrMagnitude > 1f &&
                    Vector2.Dot(bs.vel, c.p.Center - bs.Center) > 0f)
                {
                    if (Mathf.Abs(bs.vel.y) > Mathf.Abs(bs.vel.x) * 0.5f) step = bs.vel.x >= 0f ? 1 : -1;
                    else
                    {
                        // (a flat one passes the player's x at some height: low - jump it; high, aimed at a jump - stay down)
                        float yAt = bs.Center.y + bs.vel.y * ((c.p.Center.x - bs.Center.x) / bs.vel.x);
                        float d = (bs.Center - c.p.Center).magnitude;
                        if (yAt > c.p.pos.y + 1.2f) { if (d < bs.vel.magnitude * 0.7f) stayDown = true; }
                        else if (d < bs.vel.magnitude * 0.33f + 0.5f) jump = true;
                    }
                }
            if (stayDown) jump = false;
            if (step != 0 && (c.p.pos.x + step < 1.8f || c.p.pos.x + step > hi)) step = -step;
            if (jump && c.p.grounded) c.Bot(Seq((1, F(jp: true, jh: true)), (22, F(jh: true)), (1, F())));
            else if (step != 0 && c.p.grounded) c.Bot(Seq((1, F(x: step))));
        }

        static IEnumerator MirthMournCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(7f, mi.aLake + 1f);
            // five moon lamps along the hall, as in its own (their reflections under the lake)
            var beams = new System.Collections.Generic.List<MoonBeam>();
            foreach (int lx in new[] { 3, 9, 15, 21, 27 }) { c.Spawn<MoonLamp>(Mirrormere.LampId, lx, mi.aLake); beams.Add(c.Spawn<MoonBeam>(Mirrormere.BeamId, lx, mi.bLake)); }
            bool BeamsQuiet() { foreach (var bm in beams) if (bm != null && bm.Warning) return false; return true; }
            var b = c.Spawn<MoonSpirit>("moonspirit", 16, mi.aLake + 1);
            c.Expect(b != null && b.Night != null, "mirth and mourn came: the white spirit above, the dark one under the lake");
            if (b == null || b.Night == null) yield break;
            b.holdMoves = true;
            yield return c.Frames(60);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_idle.png"));
            c.Expect(!mi.InB(b.pos.y) && mi.InB(b.Night.pos.y) && b.maxHealth == 20, $"white above, dark below, one bar of 20 (white y {b.pos.y:0.0}, dark y {b.Night.pos.y:0.0}, bar {b.maxHealth})");
            {
                int h0 = b.health;
                b.Night.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test"));
                c.Expect(b.health == h0, $"while the white one is fought, a blow on the dark one is turned aside ({h0} -> {b.health})");
                int hp = c.run.health;
                c.Teleport(b.pos.x, b.pos.y + 1f);
                yield return c.Frames(30);
                c.Expect(c.run.health == hp, "touching the spirit does no harm");
                // the hall's floor is the lake's sealed face: dropped on it, the player stands on it and stays above
                c.Teleport(15f, mi.aLake + 2.5f);
                yield return c.Frames(60);
                c.Expect(!mi.InB(c.p.pos.y) && c.p.grounded && Mathf.Abs(c.p.pos.y - mi.aLake) < 0.1f,
                    $"the sealed lake bears the player: no way through to the world below (y {c.p.pos.y:0.00}, lake {mi.aLake}, grounded {c.p.grounded})");
                // ... and a jump from it rises as from any floor
                float top = c.p.pos.y;
                c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (30, F())));
                for (int i = 0; i < 50; i++) { yield return new WaitForFixedUpdate(); top = Mathf.Max(top, c.p.pos.y); }
                c.Expect(top - mi.aLake > 1.5f, $"a jump from the sealed face rises as from a floor ({top - mi.aLake:0.00} up)");
            }

            int cd = 0, swings = 0;
            // strikes the one fought from the floor while it rests low beside the player
            IEnumerator Strike(Entity who, int frames)
            {
                for (int i = 0; i < 240 && b.Resting && Mathf.Abs(who.pos.x - c.p.pos.x) > 1.9f; i++)
                {
                    float d = who.pos.x - c.p.pos.x;
                    c.Bot(Seq((1, F(x: d > 0 ? 1 : -1))));
                    yield return new WaitForFixedUpdate();
                }
                for (int i = 0; i < frames && !b.Dead && b.Resting && !b.InTransition; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (--cd > 0) continue;
                    swings++; cd = 18;
                    float d = who.pos.x - c.p.pos.x;
                    c.Bot(Seq((1, F(x: d > 0 ? 1 : -1, atk: true)), (16, F())));
                }
            }
            IEnumerator RunMove(int k, bool below, float x, string shot)
            {
                yield return MirrorSettle(c, x, below);
                for (int i = 0; i < 200 && !b.Resting; i++) yield return new WaitForFixedUpdate();
                yield return MirrorSettle(c, x, below);
                int h0 = c.run.health;
                bool shotTaken = false;
                string hitNote = null;
                int walk = -1;
                var warnedAt = new int[beams.Count]; for (int j = 0; j < warnedAt.Length; j++) warnedAt[j] = -1;
                b.MoveNow(k);
                for (int i = 0; i < 300; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (k == 0 || (k == 9 && !below) || k == 7) WeaveFeathers(c, 1.6f, 10.4f);
                    if (k == 1) WeaveFeathers(c, 1.6f, 10.4f);       // (the fan's orbs come down slantwise: into the widest gap between them)
                    if (k == 2 && b.Casting) c.Bot(Seq((1, F(x: b.SmiteX < c.p.pos.x ? 1 : -1))));
                    if (k == 3) DodgeBlades(c);
                    if (k == 4)
                    {
                        // (on the move after the "!": the hands come up where the player was)
                        if (c.p.pos.x < 8.5f) walk = 1; else if (c.p.pos.x > 23f) walk = -1;      // (clear of the moon lamps at 3 and 28)
                        c.Bot(Seq((1, F(x: walk))));
                    }
                    if (k == 5) WeaveFeathers(c, 1.6f, 14f);
                    if (k == 9 && below)
                    {
                        // the song: the lamps one after another, in time - between two of them is clear
                        for (int j = 0; j < beams.Count; j++) if (beams[j] != null && beams[j].Warning && warnedAt[j] < 0) warnedAt[j] = i;
                    }
                    if (!shotTaken && i == 50) { shotTaken = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, shot)); }
                    if (c.run.health < h0 && hitNote == null)
                    {
                        hitNote = $" hit at frame {i}, player {c.p.Center.x:0.0},{c.p.Center.y:0.0} grounded {c.p.grounded}";
                        foreach (var e in c.world.Entities) if (e is BossShot s && !s.Dead) hitNote += $"; {s.displayName} {s.Center.x:0.0},{s.Center.y:0.0} v {s.vel.x:0.0},{s.vel.y:0.0}";
                    }
                    if (i > 40 && b.Resting && c.Count<BossShot>() == 0 && BeamsQuiet() && (k != 9 || i > 200)) break;
                }
                c.Bot(Seq((1, F())));
                c.Expect(c.run.health == h0, $"{shot.Replace(".png", "").Replace("boss_mirthmourn_", "")}: dodged ({h0} -> {c.run.health}){hitNote}");
                if (k == 9 && below)
                {
                    // (a lamp broken above - a blade on it while the white one was fought - has gone out below: it is not sung)
                    var order = new System.Collections.Generic.List<int>();
                    int lit = 0;
                    for (int j = 0; j < beams.Count; j++) if (beams[j] != null && !beams[j].IsOut) { lit++; order.Add(warnedAt[j]); }
                    bool all = lit >= 2 && order.TrueForAll(v => v >= 0), inTime = true;
                    var sorted = new System.Collections.Generic.List<int>(order); sorted.Sort();
                    for (int j = 1; j < sorted.Count; j++) if (sorted[j] - sorted[j - 1] < 20) inTime = false;
                    c.Expect(all && inTime, $"the song: every lamp still alight goes, one after another in time ({lit} alight, warned at frames {string.Join(", ", order)})");
                }
            }

            // ---- phase 1, the white one: light rain, the fan, the smite; the dark one's orbs out of the lake
            yield return RunMove(0, false, 7f, "boss_mirthmourn_rain.png");
            yield return RunMove(1, false, 7f, "boss_mirthmourn_fan.png");
            yield return RunMove(2, false, 7f, "boss_mirthmourn_smite.png");
            yield return RunMove(9, false, 7f, "boss_mirthmourn_orbs.png");
            {
                int s0 = b.health;
                yield return MirrorSettle(c, 7f, false);
                yield return Strike(b, 90);
                c.Expect(b.health < s0, $"resting low after its move, the white one is struck from the floor ({s0} -> {b.health})");
            }
            // down to half: the dark one's hands pull the player into the world below
            for (int i = 0; i < 40 && b.Now == MoonSpirit.Phase.White; i++)
            {
                yield return MirrorSettle(c, 7f, false);
                b.MoveNow(i % 3);
                for (int f = 0; f < 260 && !b.Resting; f++)
                {
                    yield return new WaitForFixedUpdate();
                    WeaveFeathers(c, 1.6f, 10.4f);

                    if (b.Casting && i % 3 == 2) c.Bot(Seq((1, F(x: b.SmiteX < c.p.pos.x ? 1 : -1))));
                }
                yield return Strike(b, 70);
            }
            c.Expect(b.health == 10 && b.Now == MoonSpirit.Phase.PullDown, $"half of the bar gone, the pull begins (health {b.health}, {b.Now})");
            for (int i = 0; i < 200 && b.Now != MoonSpirit.Phase.Night; i++) yield return new WaitForFixedUpdate();
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_pulled.png"));
            c.Expect(b.Now == MoonSpirit.Phase.Night && mi.InB(c.p.pos.y), $"pulled down through the lake: now the dark one, in the world below (player y {c.p.pos.y:0.0})");
            {
                int h0 = b.health;
                b.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test"));
                c.Expect(b.health == h0, "now a blow on the white one is turned aside");
            }

            // ---- phase 1, the dark one: the blades, the hands, nightfall; the white one's song
            yield return RunMove(3, true, 8f, "boss_mirthmourn_blades.png");
            yield return RunMove(4, true, 8f, "boss_mirthmourn_hands.png");
            yield return RunMove(5, true, 8f, "boss_mirthmourn_nightfall.png");
            yield return RunMove(9, true, 6f, "boss_mirthmourn_song.png");      // (between the lamps at 3 and 9)
            for (int i = 0; i < 50 && b.Now == MoonSpirit.Phase.Night; i++)
            {
                yield return MirrorSettle(c, 8f, true);
                yield return Strike(b.Night, 80);
            }
            // (the merging: the dark one comes up into the world above and the two stand either side before they join)
            bool bothAbove = false;
            string mergeNote = "";
            for (int i = 0; i < 400 && b.Now != MoonSpirit.Phase.Eclipse; i++)
            {
                yield return new WaitForFixedUpdate();
                if (b.Now == MoonSpirit.Phase.Merge && i % 20 == 0)
                    mergeNote += $" [{i}: night {(b.Night == null ? "none" : $"{b.Night.pos.x:0.0},{b.Night.pos.y:0.0}{(b.Night.Dead ? " dead" : "")}")}, white {b.pos.x:0.0},{b.pos.y:0.0}]";
                if (b.Night != null && !b.Night.Dead && !mi.InB(b.Night.pos.y) && !mi.InB(b.pos.y) && Mathf.Abs(b.Night.pos.x - b.pos.x) > 6f)
                {
                    if (!bothAbove) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_merging.png"));
                    bothAbove = true;
                }
            }
            c.Expect(bothAbove, $"the merging: the dark one rose into the world above and the two stood either side of the hall before they joined{mergeNote}");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_merged.png"));
            c.Expect(b.Now == MoonSpirit.Phase.Eclipse && !mi.InB(c.p.pos.y) && b.maxHealth == 24 && b.health == 24 && (b.Night == null || b.Night.Dead),
                $"the dark one beaten: lifted back up, and the two come up as one with 24 (phase {b.Now}, player above {!mi.InB(c.p.pos.y)}, health {b.health}/{b.maxHealth})");

            // ---- phase 2: the row of hands (a gap in it), the broken moon, then struck down
            {
                yield return MirrorSettle(c, 7f, false);
                for (int i = 0; i < 300 && !b.Resting; i++) yield return new WaitForFixedUpdate();
                yield return MirrorSettle(c, 7f, false);
                int h0 = c.run.health;
                b.MoveNow(10);
                string hitNote = null;
                bool movedOff = false;
                for (int i = 0; i < 420; i++)
                {
                    yield return new WaitForFixedUpdate();
                    WeaveFeathers(c, Mathf.Max(1.6f, c.p.pos.x - 2.2f), Mathf.Min(24f, c.p.pos.x + 2.2f));       // (the fingertips show the whole row: it steps into the nearest gap)
                    if (b.Relocating) movedOff = true;
                    if (c.run.health < h0 && hitNote == null)
                    {
                        hitNote = $" hit at frame {i}, player {c.p.pos.x:0.00},{c.p.pos.y:0.00} vy {c.p.vel.y:0.0} grounded {c.p.grounded}";
                        foreach (var e in c.world.Entities) if (e is BossShot s && !s.Dead && Mathf.Abs(s.pos.x - c.p.pos.x) < 3f) hitNote += $"; {s.displayName} {s.pos.x:0.0},{s.pos.y:0.0} hang {s.hang:0.00}";
                    }
                    if (i == 70) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_handrow.png"));
                    if (i > 60 && b.Resting) break;
                }
                c.Expect(c.run.health == h0, $"the row of hands: dodged, standing in a gap of the row ({h0} -> {c.run.health}){hitNote}");
                c.Expect(movedOff, "after its move the merged one glides off to rest a few steps away, not where the player waited");
            }
            {
                yield return MirrorSettle(c, 5f, false);
                for (int i = 0; i < 200 && !b.Resting; i++) yield return new WaitForFixedUpdate();
                yield return MirrorSettle(c, 5f, false);
                int h0 = c.run.health;
                b.MoveNow(8);
                string hornNote = null, trace = "";
                var horns = new System.Collections.Generic.List<MoonHorn>();
                for (int i = 0; i < 330; i++)
                {
                    yield return new WaitForFixedUpdate();
                    JumpLowBlades(c);
                    foreach (var e in c.world.Entities) if (e is MoonHorn mh && !mh.Dead && !horns.Contains(mh)) horns.Add(mh);
                    if (i >= 80 && i <= 116 && i % 4 == 0)
                    {
                        trace += $" | f{i} p {c.p.pos.x:0.0},{c.p.pos.y:0.00} g {(c.p.grounded ? 1 : 0)}";
                        foreach (var e in c.world.Entities) if (e is MoonHorn mh && !mh.Dead) trace += $" h {mh.pos.x:0.0},{mh.pos.y:0.0} v {mh.vel.x:0.0} hang {mh.hang:0.0}";
                    }
                    if (c.run.health < h0 && hornNote == null)
                    {
                        hornNote = $" hit at frame {i}, player {c.p.pos.x:0.00},{c.p.pos.y:0.00} grounded {c.p.grounded}";
                        foreach (var e in c.world.Entities) if (e is MoonHorn mh && !mh.Dead) hornNote += $"; horn {mh.pos.x:0.0},{mh.pos.y:0.0} v {mh.vel.x:0.0}";
                    }
                    if (i == 60) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_horns.png"));
                    if (i > 60 && c.Count<MoonHorn>() == 0) break;
                }
                c.Expect(c.run.health == h0, $"the broken moon: the low horn jumped, the high one let pass ({h0} -> {c.run.health}){hornNote}{trace}");
                c.Expect(horns.Count == 2 && horns.TrueForAll(h => h.Caught), $"the broken moon: both horns came home to it, off the walls - neither broke ({horns.FindAll(h => h.Caught).Count} of {horns.Count} caught)");
            }
            // (the sweep of light: across and back, the orbs falling behind it - stand between, step over)
            {
                yield return MirrorSettle(c, 12f, false);
                for (int i = 0; i < 200 && !b.Resting; i++) yield return new WaitForFixedUpdate();
                yield return MirrorSettle(c, 12f, false);
                int h0 = c.run.health;
                b.MoveNow(11);
                string hitNote = null;
                bool swept = false;
                for (int i = 0; i < 600; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.Sweeping) swept = true;
                    WeaveFeathers(c, Mathf.Max(1.6f, c.p.pos.x - 2.2f), Mathf.Min(c.world.Grid.Width - 1.6f, c.p.pos.x + 2.2f));      // (the nearest gap: the orbs come one by one)
                    if (c.run.health < h0 && hitNote == null)
                    {
                        hitNote = $" hit at frame {i}, player {c.p.pos.x:0.00},{c.p.pos.y:0.00}";
                        foreach (var e in c.world.Entities) if (e is BossShot s && !s.Dead && Mathf.Abs(s.pos.x - c.p.pos.x) < 3f) hitNote += $"; {s.displayName} {s.pos.x:0.0},{s.pos.y:0.0} hang {s.hang:0.00}";
                    }
                    if (i == 120) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_sweep.png"));
                    if (i > 60 && swept && !b.Sweeping && c.Count<BossShot>() == 0) break;
                }
                c.Expect(swept && c.run.health == h0, $"the sweep of light: across and back, every orb stepped from ({h0} -> {c.run.health}){hitNote}");
            }
            // (the merged one's five fast blades)
            {
                yield return MirrorSettle(c, 14f, false);
                for (int i = 0; i < 300 && !b.Resting; i++) yield return new WaitForFixedUpdate();
                yield return MirrorSettle(c, 14f, false);
                int h0 = c.run.health, called = 0;
                string trace = "";
                int run = b.pos.x > c.p.pos.x ? 1 : -1;      // (towards it and on under it: the room it has is the far side)
                b.MoveNow(3);
                string hitNote = null;
                for (int i = 0; i < 300; i++)
                {
                    yield return new WaitForFixedUpdate();
                    int n = 0;
                    foreach (var e in c.world.Entities) if (e is SpiritShot bs && !bs.Dead && bs.displayName == "a blade of night") n++;
                    called = Mathf.Max(called, n);
                    // (five, fast, each at where the player is as it is let go: it keeps running, and turns at a wall)
                    if (c.p.pos.x < 3f) run = 1; else if (c.p.pos.x > c.world.Grid.Width - 3f) run = -1;
                    c.Bot(Seq((1, F(x: run))));
                    if (i % 6 == 0 && i > 30 && i < 200)
                    {
                        trace += $" | f{i} p {c.p.pos.x:0.0},{c.p.pos.y:0.0}";
                        foreach (var e in c.world.Entities) if (e is SpiritShot bs && !bs.Dead && bs.hang <= 0f) trace += $" b {bs.Center.x:0.0},{bs.Center.y:0.0} v {bs.vel.x:0},{bs.vel.y:0}";
                    }
                    if (c.run.health < h0 && hitNote == null) hitNote = $" hit at frame {i}, player {c.p.pos.x:0.00},{c.p.pos.y:0.00}{trace}";
                    if (i > 60 && b.Resting && c.Count<BossShot>() == 0) break;
                }
                c.Expect(called == 5 && c.run.health == h0, $"the merged one's blades: five called up, all dodged ({called}; {h0} -> {c.run.health}){hitNote}");
            }
            for (int round = 0; round < 70 && !b.Dead; round++)
            {
                yield return MirrorSettle(c, 7f, false);
                yield return Strike(b, 80);
            }
            c.Expect(b.Dead, $"struck after its moves, mirth and mourn is beaten (health {b.health}, swings {swings})");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_mirthmourn_dead.png"));
        }

        static IEnumerator ReflectionCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(8.5f, mi.aLake + 1f);
            var b = c.Spawn<Reflection>("reflection", 20, mi.aLake + 1);
            c.Expect(b != null, "the reflection came");
            if (b == null) yield break;
            b.holdMoves = true;
            yield return c.Frames(60);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_idle.png"));
            int swings = 0;

            // ---- stomping it: two in a row count, a third is answered - "!", a cut straight up (1 harm) that throws off
            {
                int hp = c.run.health;
                c.Expect(!b.CounterStomp(c.p) && !b.CounterStomp(c.p), "the reflection: two stomps in a row count");
                c.Teleport(b.pos.x, b.pos.y + b.size.y + 0.3f);
                bool countered = b.CounterStomp(c.p);
                yield return c.Frames(3);
                c.Expect(countered && b.Countering && c.run.health == hp - 1 && c.p.vel.y > 4f && Mathf.Abs(c.p.vel.x) > 3f,
                    $"the reflection: a third stomp is answered - a cut up that hurts and throws off (health {hp} -> {c.run.health}, v {c.p.vel.x:0.0},{c.p.vel.y:0.0})");
                yield return new WaitForSecondsRealtime(0.05f);
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "counter_reflection.png"));
                c.p.godMode = true;
                yield return c.Frames(Mathf.CeilToInt(b.stompCounterWindow / GameConst.Dt) + 20);
                c.p.godMode = false;
                c.Expect(!b.CounterStomp(c.p), "the reflection: its head left alone a moment, a stomp counts again");
                yield return c.Frames(Mathf.CeilToInt(b.stompCounterWindow / GameConst.Dt) + 5);
                b.health = b.maxHealth;
                c.run.health = 10;
            }

            // walks up to it and strikes while it gets over its move
            IEnumerator Strike(int frames, int maxHits)
            {
                int cd = 0, h0 = b.health;
                for (int i = 0; i < frames && !b.Dead && !b.Flipping && h0 - b.health < maxHits; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!b.Recovering) break;
                    float d = b.pos.x - c.p.pos.x;
                    if (--cd > 0) continue;
                    if (Mathf.Abs(d) < 1.3f && Mathf.Abs(b.pos.y - c.p.pos.y) < 0.6f) { swings++; cd = 18; c.Bot(Seq((1, F(x: d > 0 ? 1 : -1, atk: true)), (16, F()))); }
                    else c.Bot(Seq((1, F(x: d > 0 ? 1 : -1))));
                }
                c.Bot(Seq((1, F())));
            }
            // waits for it to be ready, then sets the two of them apart on the floor of its world
            IEnumerator Apart(float px, float bx)
            {
                for (int i = 0; i < 300 && !b.Ready; i++) yield return new WaitForFixedUpdate();
                bool below = mi.InB(b.pos.y);
                b.pos = new Vector2(bx, (below ? mi.bLake : mi.aLake) + 1f); b.vel = Vector2.zero;
                yield return MirrorSettle(c, px, below);
            }

            // a move (0 slash, 1 bomb, 2 sling: two stones, 3 leaps: three; below: 4 dash cut, 5 drop with its two shadows,
            // 6 sling volley: four stones, 7 hammer) with its dodge, struck after
            IEnumerator Move(int k, bool firstTime, int maxHits = 99, bool dashDodge = false)
            {
                yield return Apart(k == 0 ? 10f : 8f, k == 0 ? 16f : k == 4 || k == 5 ? 14f : 18f);
                int h0 = c.run.health;
                bool warned = false, done = false, ran = false, jumped = false;
                bool ran2 = false; int shotAt = -1;
                bool wasMarking = false; int marks = 0, stones = 0, shadowsSeen = 0, thrustsSeen = 0, dashes = 0;
                bool dropped = false;
                var dodgedShadow = new System.Collections.Generic.HashSet<int>();
                var seenStones = new System.Collections.Generic.HashSet<BossShot>();
                string note = "";
                var heldSeen = new System.Collections.Generic.HashSet<string>(); int bombStillHeld = 0; Vector2 heldAt = Vector2.zero; float bombJump = -1f;
                b.MoveNow(k);
                for (int i = 0; i < 400; i++)
                {
                    yield return new WaitForFixedUpdate();
                    heldSeen.Add(b.HeldNow);
                    if (b.HeldNow == "bomb") heldAt = b.HeldAt;
                    if (bombJump < 0f) foreach (var e in c.world.Entities) if (e is Bomb hb && !hb.Dead && heldAt != Vector2.zero) bombJump = Vector2.Distance(hb.pos, heldAt);
                    if (b.HeldNow == "bomb" && c.Count<Bomb>() > 0) bombStillHeld++;
                    int away = c.p.pos.x >= b.pos.x ? 1 : -1;
                    switch (k)
                    {
                        case 0:
                            if (b.SlashWarning && !ran) { ran = true; warned = true; c.Bot(Seq((26, F(x: away)), (1, F()))); if (firstTime) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_slash.png")); }
                            if (b.Slashing) done = true;
                            break;
                        case 1:
                            foreach (var e in c.world.Entities)
                                if (e is Bomb bo && !bo.Dead)
                                {
                                    note = $"bomb at {bo.pos.x:0.0},{bo.pos.y:0.0} player {c.p.pos.x:0.0},{c.p.pos.y:0.0} boss {b.pos.x:0.0}";
                                    warned = true;
                                    if (!ran) { ran = true; c.Bot(Seq((50, F(x: away)), (1, F()))); }      // (it comes down where the player stood: away from it)
                                }
                            if (warned && c.Count<Bomb>() == 0) done = true;
                            if (firstTime && b.HoldingBomb && !jumped) { jumped = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_bomb_hold.png")); }
                            if (firstTime && warned && c.Count<Bomb>() > 0 && !ran2) { ran2 = true; shotAt = i + 6; }
                            if (firstTime && i == shotAt) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_bomb.png"));
                            break;
                        case 2:     // two stones (above), four (below): each jumped as it comes close
                        case 6:
                            if (b.Aiming) { warned = true; if (firstTime && i == 10) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, k == 6 ? "boss_reflection_volley.png" : "boss_reflection_sling.png")); }
                            foreach (var e in c.world.Entities)
                                if (e is BossShot st && !st.Dead)
                                {
                                    seenStones.Add(st);
                                    if (c.p.grounded && Mathf.Abs(st.pos.x - c.p.pos.x) < 3.2f) c.Bot(Seq((1, F(jp: true, jh: true)), (20, F(jh: true)), (1, F())));
                                }
                            stones = seenStones.Count;
                            if (warned && b.Recovering) done = stones == (k == 6 ? b.slingShotsBelow : b.slingShots);
                            break;
                        case 3:     // three leaps: each "!" and aimed at where the player is - it runs on under it each time
                            if (b.Marking && !wasMarking)
                            {
                                marks++;
                                warned = Mathf.Abs(b.MarkAt.x - c.p.pos.x) < 0.2f;
                                c.Bot(Seq((28, F(x: -away)), (1, F())));
                                if (firstTime && marks == 1) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_leap.png"));
                            }
                            wasMarking = b.Marking;
                            if (b.Leaping && marks == b.leaps) done = true;
                            break;
                        case 4:     // the dash cut: jumped over as it comes
                            if (b.DashWarning) { warned = true; if (firstTime && i == 5) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_dashcut.png")); }
                            if (b.Dashing) { done = true; if (!jumped && Mathf.Abs(b.pos.x - c.p.pos.x) < 4.5f) { jumped = true; c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (1, F()))); } }
                            break;
                        case 5:     // the drop: each shadow marks where the player is ("!") and dives there - off the spot, or a dash
                                    // through it as it comes; then it drops, and two shadows run out both ways where it lands - jumped
                            if (b.OnRope && firstTime && i == 12) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_rope.png"));
                            if (b.Hanging)
                            {
                                warned = true;
                                shadowsSeen = Mathf.Max(shadowsSeen, b.ShadowsHanging + b.ShadowsDropped);
                                if (firstTime && !ran) { ran = true; shotAt = i + 16; }      // (once its shadows have shown)
                                if (firstTime && i == shotAt) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_hang.png"));
                            }
                            for (int sh = 0; sh < b.ShadowCount; sh++)
                            {
                                if (b.ShadowIsThrust(sh) || dodgedShadow.Contains(sh)) continue;
                                var tg = b.ShadowTarget(sh);
                                if (tg.x < 0f) continue;
                                if (dashDodge)
                                {
                                    // stand, and dash through it just as it comes down on the spot
                                    if (b.ShadowFalling(sh) && Vector2.Distance(b.ShadowPos(sh), tg) < 1.9f)
                                    { dodgedShadow.Add(sh); dashes++; c.Bot(Seq((1, F(x: tg.x < 16f ? 1 : -1, dash: true)), (12, F()), (1, F()))); }
                                }
                                else
                                {
                                    // off the marked spot, towards the middle of the hall
                                    dodgedShadow.Add(sh);
                                    int off = tg.x < 16f ? 1 : -1;
                                    c.Bot(Seq((22, F(x: off)), (1, F())));
                                }
                            }
                            if (b.Dropping) dropped = true;
                            thrustsSeen = Mathf.Max(thrustsSeen, b.ThrustShadows);
                            for (int sh = 0; sh < b.ShadowCount; sh++)
                                if (b.ShadowIsThrust(sh) && b.ShadowFalling(sh) && b.ShadowShown(sh) && c.p.grounded && Mathf.Abs(b.ShadowPos(sh).x - c.p.pos.x) < 2.4f
                                    && (b.ShadowPos(sh).x - c.p.pos.x) * (b.ShadowPos(sh).x - b.pos.x) <= 0.01f)
                                    c.Bot(Seq((1, F(jp: true, jh: true)), (20, F(jh: true)), (1, F())));
                            if (firstTime && b.ThrustShadows == 2 && !jumped) { jumped = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_thrust.png")); }
                            if (dropped && b.ThrustShadows == 0 && thrustsSeen == 2) done = shadowsSeen == 2;
                            break;
                        case 7:     // the hammer: "!", straight up, "!" at the top (the spot set) - off it as it dives; then jump the waves
                            if (b.HammerWarning) warned = true;
                            if (b.HammerLocked && !jumped) { jumped = true; if (firstTime) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_hammer.png")); }
                            if (b.HammerLocked && !ran)
                            {
                                ran = true;
                                c.Bot(Seq((26, F(x: away)), (1, F())));
                            }
                            foreach (var e in c.world.Entities)
                                if (e is BossShot w && !w.Dead && w.onFloor && w.owner == b)
                                {
                                    seenStones.Add(w); stones = seenStones.Count;
                                    if (firstTime && stones == 2 && !ran2) { ran2 = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_hammer_waves.png")); }
                                    if (c.p.grounded && Mathf.Abs(w.pos.x - c.p.pos.x) < 2f && (w.pos.x - c.p.pos.x) * w.vel.x < 0f)
                                        c.Bot(Seq((1, F(jp: true, jh: true)), (20, F(jh: true)), (1, F())));
                                }
                            if (b.HammerDown) done = true;
                            break;
                    }
                    if (done && b.Recovering && c.Count<BossShot>() == 0 && c.Count<Bomb>() == 0 && c.p.grounded) break;
                }
                // what it holds is drawn apart from its body, and only the thing of this move: the blade to cut (slash, dash
                // cut, drop), the sling to shoot, the bomb until it is thrown, nothing for its leaps or its hammer
                string own = k == 0 || k == 4 || k == 5 ? "blade" : k == 2 || k == 6 ? "sling" : k == 1 ? "bomb" : "";
                bool onlyOwn = true; foreach (var hs in heldSeen) if (hs != "" && hs != own) onlyOwn = false;
                if (k == 1) c.Expect(bombJump >= 0f && bombJump < 0.3f, $"move 1: the bomb leaves its hand from where it was seen held ({bombJump:0.00} cells off)");
                c.Expect(onlyOwn && (own == "" || heldSeen.Contains(own)) && bombStillHeld <= 2,
                    $"move {k}: holds only {(own == "" ? "nothing (the hammer is its own)" : "the " + own)} (seen: {string.Join(",", heldSeen)}; bomb still in hand after the throw {bombStillHeld} frames)");
                c.Expect(warned && done && c.run.health == h0 && (k != 7 || stones >= 2), $"move {k}{(dashDodge ? " (dashing through the shadows)" : "")}: warned and dodged (warned {warned}, done {done}, health {h0} -> {c.run.health}, leaps {marks}, stones {stones}, shadows {shadowsSeen}, running out {thrustsSeen}, dashes {dashes}) {note}");
                int bh = b.health;
                yield return Strike(320, maxHits);
                if (firstTime) c.Expect(b.health < bh, $"move {k}: struck after it ({bh} -> {b.health})");
            }
            for (int k = 0; k < 4; k++) yield return Move(k, true, 1);

            // ---- the sling from close by: it leaps back (never a dash), and the stone flies from further off
            for (int pass = 0; pass < 2; pass++)
            {
                yield return Apart(pass == 0 ? 10f : 27f, pass == 0 ? 12.5f : 29.5f);       // (pass 1: its back to the wall)
                c.p.godMode = true;
                int bo0 = b.backedOff; float shotFrom = -1f; bool backing = false, groundDash = false, shot = false;
                var seen = new System.Collections.Generic.HashSet<Entity>();
                b.MoveNow(2);
                for (int i = 0; i < 300 && !b.AfterMove; i++)
                {
                    yield return new WaitForFixedUpdate();
                    backing |= b.BackingOff;
                    groundDash |= b.grounded && Mathf.Abs(b.vel.x) > 3f;
                    if (backing && pass == 0 && !shot && !b.grounded) { shot = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_backoff.png")); }
                    foreach (var e in c.world.Entities)
                        if (e is BossShot w && !w.Dead && w.owner == b && seen.Add(w) && shotFrom < 0f) shotFrom = Mathf.Abs(b.pos.x - c.p.pos.x);
                }
                c.p.godMode = false;
                c.Expect(backing && b.backedOff > bo0 && !groundDash && shotFrom >= b.keepAway * 0.8f,
                    $"the sling with the player {(pass == 0 ? "close" : "close and its back to the wall")}: it leaps back (no dash: {!groundDash}) and the stone flies from {shotFrom:0.0} cells (leaps {b.backedOff - bo0})");
                c.run.health = 10;
            }

            // ---- closed in on while it aims: it leaps back, and its aim keeps its time - the stone flies from the air
            {
                yield return Apart(9f, 18f);
                c.p.godMode = true;
                b.MoveNow(2);
                bool airShot = false; int bo0 = b.backedOff;
                var seen = new System.Collections.Generic.HashSet<Entity>();
                for (int i = 0; i < 12; i++) yield return new WaitForFixedUpdate();          // (aiming from the floor, the player far)
                c.Teleport(b.pos.x - 2f, c.p.pos.y);
                for (int i = 0; i < 300 && !b.AfterMove; i++)
                {
                    yield return new WaitForFixedUpdate();
                    foreach (var e in c.world.Entities)
                        if (e is BossShot w && !w.Dead && w.owner == b && seen.Add(w) && b.BackingOff && !b.grounded) airShot = true;
                }
                c.p.godMode = false;
                c.Expect(b.backedOff > bo0 && airShot, $"closed in on as it aims: it leaps back and the stone flies from the air on time (leaps {b.backedOff - bo0}, from the air {airShot})");
                c.run.health = 10;
                yield return c.Frames(60);
            }

            // ---- chased down while it has the sling up (running at it, swinging when in reach): it leaps back each time
            //      the player closes in, both stones still fly, and it takes no blow
            {
                yield return Apart(10f, 12.5f);
                c.p.godMode = true;
                int bo0 = b.backedOff, bh = b.health, cd = 0;
                var stones = new System.Collections.Generic.HashSet<Entity>();
                b.MoveNow(2);
                for (int i = 0; i < 400 && !b.AfterMove; i++)
                {
                    yield return new WaitForFixedUpdate();
                    foreach (var e in c.world.Entities) if (e is BossShot w && !w.Dead && w.owner == b) stones.Add(w);
                    float d = b.pos.x - c.p.pos.x;
                    if (--cd <= 0 && Mathf.Abs(d) < 1.6f) { cd = 18; c.Bot(Seq((1, F(x: d > 0 ? 1 : -1, atk: true)), (2, F(x: d > 0 ? 1 : -1)))); }
                    else if (cd <= 15) c.Bot(Seq((1, F(x: d > 0 ? 1 : -1))));
                }
                c.p.godMode = false;
                c.Bot(Seq((10, F())));
                c.Expect(b.AfterMove && stones.Count == 2 && b.health == bh && b.backedOff - bo0 >= 2,
                    $"the sling chased down, swinging at it: it leaps back each time ({b.backedOff - bo0}), both stones fly ({stones.Count}), no blow lands ({bh} -> {b.health})");
                c.run.health = 10;
                yield return c.Frames(60);
            }

            // ---- it dashes away from a blow while it waits between moves - but never in the rest right after a move
            {
                yield return Apart(10.8f, 12f);
                b.testDodge = true;
                int bh = b.health; float bx = b.pos.x;
                bool dodged = false;
                c.Bot(Seq((1, F(x: 1, atk: true)), (20, F())));
                for (int i = 0; i < 30; i++) { yield return new WaitForFixedUpdate(); dodged |= b.Dodging; }
                c.Expect(dodged && b.health == bh && Mathf.Abs(b.pos.x - bx) > 2f, $"swung at while it waits, it dashes away unhurt (dodged {dodged}, health {bh} -> {b.health}, moved {Mathf.Abs(b.pos.x - bx):0.0})");
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_dodge.png"));
                yield return c.Frames(Mathf.CeilToInt(b.dodgeCooldown / GameConst.Dt) + 10);
                // a sling stone, taken (the player can't be hurt for this), then a swing in the rest after it - from close by
                // (it backed off to shoot: the player is put next to it)
                yield return Apart(10.8f, 12f);
                c.p.godMode = true;
                b.MoveNow(2);
                for (int i = 0; i < 200 && !b.AfterMove; i++) yield return new WaitForFixedUpdate();
                c.Teleport(b.pos.x - 1.2f, b.pos.y);
                bh = b.health; dodged = false;
                c.Bot(Seq((1, F(x: 1, atk: true)), (20, F())));
                for (int i = 0; i < 20; i++) { yield return new WaitForFixedUpdate(); dodged |= b.Dodging; }
                c.p.godMode = false;
                c.Expect(!dodged && b.health < bh, $"in the rest after its move it does not dodge: the blow lands (dodged {dodged}, health {bh} -> {b.health})");
                b.testDodge = false;
                c.run.health = 10;
            }

            // ---- at half its strength the hall turns over: both through the mirror, the same places, and there it stays
            {
                yield return Apart(8f, 14f);
                c.Expect(b.FlipsDone == 0 && b.HealthFraction > 0.5f, $"(not turned yet: flips {b.FlipsDone}, health {b.health})");
                bool pAbove = !mi.InB(c.p.pos.y), bAbove = !mi.InB(b.pos.y);
                float px = c.p.pos.x, bx = b.pos.x;
                int h0 = c.run.health;
                b.health = Mathf.FloorToInt(b.maxHealth * 0.5f);
                for (int i = 0; i < 200 && b.FlipsDone < 1; i++) { yield return new WaitForFixedUpdate(); px = c.p.pos.x; bx = b.pos.x; }
                float maxTip = 0f; bool shotCracks = false, shotFall = false, sawBelowMidFall = false;
                for (int i = 0; i < 200 && b.Flipping; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!shotCracks && b.FallProgress < 0f && i > 30) { shotCracks = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_cracks.png")); }
                    if (c.p.mirrorPosed)
                    {
                        float tip = Mathf.Abs(Mathf.DeltaAngle(0f, c.p.mirrorSpin));
                        if (mi.InB(c.p.pos.y)) { tip = 180f - tip; sawBelowMidFall |= b.FallProgress < 0.95f; }
                        maxTip = Mathf.Max(maxTip, tip);
                    }
                    if (!shotFall && b.FallProgress > 0.3f) { shotFall = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_falling.png")); }
                }
                c.Expect(maxTip > 80f && sawBelowMidFall && !c.p.mirrorPosed, $"the mirror breaks and the player tumbles through it, put below mid-fall, and stands as always after (most tipped {maxTip:0}deg, below mid-fall {sawBelowMidFall}, still posed {c.p.mirrorPosed})");
                yield return c.Frames(30);
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_turned.png"));
                c.Expect(b.FlipsDone == 1 && mi.InB(c.p.pos.y) == pAbove && mi.InB(b.pos.y) == bAbove && Mathf.Abs(c.p.pos.x - px) < 0.5f && Mathf.Abs(b.pos.x - bx) < 0.5f && c.run.health == h0,
                    $"at half its strength the hall turns over: player and reflection through the mirror at the same places, unhurt (flips {b.FlipsDone}, player in B {mi.InB(c.p.pos.y)}, reflection in B {mi.InB(b.pos.y)}, health {h0} -> {c.run.health})");
            }
            // below, its other moves, each warned, dodged and struck after
            for (int k = 4; k < 8; k++) yield return Move(k, true, 1);
            yield return Move(5, false, 1, dashDodge: true);
            // the hammer: running off as soon as it leaps is no use - at the top it marks where the player is then
            {
                yield return Apart(8f, 18f);
                int h0 = c.run.health; bool ranEarly = false;
                b.MoveNow(7);
                for (int i = 0; i < 200; i++)
                {
                    yield return new WaitForFixedUpdate();
                    int away = c.p.pos.x >= b.pos.x ? 1 : -1;
                    if (b.HammerLeaping && !ranEarly) { ranEarly = true; c.Bot(Seq((14, F(x: away)), (1, F()))); }      // (gone before the top)
                    if (b.Recovering && ranEarly) break;
                }
                c.Expect(ranEarly && c.run.health < h0, $"the hammer: running off as it leaps, then standing, it marks the player at the top and dives onto them (health {h0} -> {c.run.health})");
                c.run.health = 10;
                yield return c.Frames(60);
            }

            // ---- and on, move after move, struck after each - dodging blows as it waits - until it is dead, down there
            b.testDodge = true;
            for (int round = 0; round < 90 && !b.Dead; round++) yield return Move(4 + round % 4, false);
            c.Expect(b.Dead, $"struck after each move, the reflection dies (health {b.health}, swings {swings}, flips {b.FlipsDone})");
            c.Expect(b.FlipsDone == 1 && mi.InB(c.p.pos.y), $"it turned the hall over once, and the fight ended in the world below (flips {b.FlipsDone}, player in B {mi.InB(c.p.pos.y)})");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_dead.png"));
        }

        // ------------------------------------------------------------------ The Mirrormere's creatures and its lamp
        // The walk map's two worlds without the wall, A's roof brought down to row 22 (things hang from it in reach).
        static void MirrorPond(char[,] m)
        {
            MirrorWalkMap(m);
            for (int y = 17; y < 26; y++) m[13, y] = '.';
            for (int x = 1; x < W - 1; x++) m[x, 22] = 'X';
        }

        static IEnumerator MirrorHeronCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            var heron = c.Spawn<Heron>("heron", 4, mi.aLake + 1);
            var shadow = c.Spawn<ShadowHeron>("shadowheron", 4, mi.bLake + 1);
            yield return c.Frames(2);
            c.Expect(heron != null && shadow != null && heron.Shadow == shadow, "the heron stands above, its shadow at the same place below");
            if (heron == null || shadow == null) yield break;
            // the shadow's lunge: "!", then it throws itself ahead beak first - stepping back clears it
            shadow.StunBy(0.75f);       // (it waits while the player is put in place)
            yield return MirrorSettle(c, 6.6f, true);
            {
                int h0 = c.run.health; bool wound = false;
                for (int i = 0; i < 90 && !wound; i++) { yield return new WaitForFixedUpdate(); wound = shadow.Winding; }
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_heron_windup.png"));
                c.Bot(Seq((26, F(x: 1)), (1, F())));
                yield return c.Frames(60);
                c.Expect(wound && c.run.health == h0, $"the shadow heron draws its neck back first, and stepping back clears its lunge (wound {wound}, health {h0} -> {c.run.health})");
            }
            shadow.StunBy(0.75f);       // (it waits while the player is put in place)
            yield return MirrorSettle(c, 6.6f, true);
            {
                int h0 = c.run.health;
                for (int i = 0; i < 150 && c.run.health == h0; i++) yield return new WaitForFixedUpdate();
                c.Expect(c.run.health == h0 - 1, $"standing there, the lunge's beak hurts, 1 ({h0} -> {c.run.health})");
                c.Teleport(12.5f, mi.bLake + 1f);
                for (int i = 0; i < 300 && Mathf.Abs(shadow.pos.x - shadow.Home) > 0.1f; i++) yield return new WaitForFixedUpdate();
                c.Expect(Mathf.Abs(shadow.pos.x - shadow.Home) <= 0.1f && heron.Shadow == shadow, $"after its lunge the shadow walks back to its place under the heron (at {shadow.pos.x:0.00}, place {shadow.Home:0.00})");
            }
            // the heron above never strikes; a blow on it stuns its shadow; killed, the shadow goes with it
            yield return MirrorSettle(c, 5.6f, false);
            {
                int h0 = c.run.health;
                yield return c.Frames(90);
                c.Expect(c.run.health == h0, $"the heron itself never strikes ({h0} -> {c.run.health})");
                c.Bot(Seq((1, F(x: -1, atk: true)), (20, F())));
                yield return c.Frames(8);
                c.Expect(shadow.Stunned, "a blow on the heron stuns its shadow below");
                for (int i = 0; i < 300 && !heron.Dead; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (i % 24 != 0) continue;
                    float d = heron.pos.x - c.p.pos.x;
                    c.Bot(Mathf.Abs(d) < 1.3f ? Seq((1, F(x: d > 0 ? 1 : -1, atk: true)), (20, F())) : Seq((12, F(x: d > 0 ? 1 : -1)), (1, F())));
                }
                yield return c.Frames(20);
                c.Expect(heron.Dead && shadow.Dead, $"two blows kill the heron, and its shadow is gone with it (heron dead {heron.Dead}, shadow dead {shadow.Dead})");
            }
        }

        static IEnumerator MirrorSwallowCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            yield return MirrorSettle(c, 6.5f, false);
            var s = c.Spawn<MirrorSwallow>("swallow", 9, 21);
            c.Expect(s != null, "a mirror swallow hangs asleep under the roof");
            if (s == null) yield break;
            {
                int h0 = c.run.health; bool aimed = false, darted = false;
                for (int i = 0; i < 400 && !aimed; i++) { yield return new WaitForFixedUpdate(); aimed = s.Aiming; }
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_swallow_aim.png"));
                c.Bot(Seq((22, F(x: -1)), (1, F())));
                for (int i = 0; i < 90; i++) { yield return new WaitForFixedUpdate(); if (s.Darting) darted = true; }
                c.Expect(aimed && darted && c.run.health == h0, $"it stops (\"!\"), then darts at where the player was; stepping off clears it (aimed {aimed}, darted {darted}, health {h0} -> {c.run.health})");
            }
            {
                // standing on the line, the dart hurts
                int h0 = c.run.health;
                c.Bot(Seq((1, F())));
                for (int i = 0; i < 500 && c.run.health == h0; i++) yield return new WaitForFixedUpdate();
                c.Expect(c.run.health < h0, $"standing still, the dart hurts ({h0} -> {c.run.health})");
            }
        }

        static IEnumerator MirrorGlassCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            yield return MirrorSettle(c, 5.5f, false);
            var g = c.Spawn<MoonGlass>("moonglass", 9, 21);
            c.Expect(g != null, "a hanging glass hangs from the roof");
            if (g == null) yield break;
            {
                int h0 = c.run.health; bool glint = false, bolt = false;
                for (int i = 0; i < 300 && !glint; i++) { yield return new WaitForFixedUpdate(); glint = g.Glinting; }
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_glass_glint.png"));
                // (thrown where the player stands when it leaves the glass: stepped off once it flies)
                for (int i = 0; i < 90 && !bolt; i++) { yield return new WaitForFixedUpdate(); bolt = c.Count<BossShot>() > 0; }
                c.Bot(Seq((20, F(x: -1)), (1, F())));
                yield return c.Frames(80);
                c.Expect(glint && bolt && c.run.health == h0, $"the glass flashes, then throws a bolt where the player stood; stepping off clears it (glint {glint}, bolt {bolt}, health {h0} -> {c.run.health})");
            }
            g.TakeDamage(new DamageInfo(1, DamageType.Thrown, c.p, Vector2.zero, "a rock"));
            yield return c.Frames(10);
            c.Expect(g.Dead, "something thrown breaks it");
        }

        static IEnumerator MirrorKoiCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            var k = c.Spawn<MoonKoi>(Mirrormere.KoiId, 17, mi.aLake, param: 2);
            c.Expect(k != null, "a moon koi under the gap");
            if (k == null) yield break;
            c.Expect(!k.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test")), "under the lake it can't be struck");
            yield return MirrorSettle(c, 20.4f, false);
            {
                int h0 = c.run.health; bool rippled = false, leapt = false;
                for (int i = 0; i < 300 && !rippled; i++) { yield return new WaitForFixedUpdate(); rippled = k.Rippling; }
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_koi_ripple.png"));
                c.Bot(Seq((20, F(x: 1)), (1, F())));
                for (int i = 0; i < 120; i++) { yield return new WaitForFixedUpdate(); if (k.Leaping) leapt = true; if (i == 12) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_koi_leap.png")); }
                c.Expect(rippled && leapt && c.run.health == h0, $"the lake ripples, then the koi leaps out; stepping back from the gap clears it (ripple {rippled}, leap {leapt}, health {h0} -> {c.run.health})");
            }
        }

        static IEnumerator MirrorKoiFlopCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            var k = c.Spawn<MoonKoi>(Mirrormere.KoiId, 17, mi.aLake, param: 2);
            c.Expect(k != null, "a moon koi under the gap");
            if (k == null) yield break;
            // the player to the left of the gap: the koi leaps that way and comes down on the rock beside it
            yield return MirrorSettle(c, 14.5f, false);
            c.Bot(Seq((600, F())));
            int h0 = c.run.health; bool stranded = false;
            for (int i = 0; i < 400 && !stranded; i++) { yield return new WaitForFixedUpdate(); stranded = k.Stranded; }
            c.Expect(stranded && !k.Dead, $"the leap came down on rock and the koi lies there (stranded {stranded}, at {k.pos})");
            if (!stranded) yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_koi_flop.png"));
            yield return c.Frames(20);
            c.Expect(k.Stranded && !k.Attacking && c.run.health == h0, $"flopping on the rock it bites no one (health {h0} -> {c.run.health})");
            int hp = k.health;
            c.Expect(k.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test")) && k.health == hp - 1, $"a blow lands on it there ({hp} -> {k.health})");
            bool under = false;
            for (int i = 0; i < 400 && !under; i++) { yield return new WaitForFixedUpdate(); under = !k.Stranded && !k.Leaping && !k.Rippling; }
            c.Expect(under && !k.Dead, $"then it hops back into its gap and is gone under the lake (at {k.pos})");
        }

        static IEnumerator MirrorRabbitCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            yield return MirrorSettle(c, 3.5f, false);
            var r = c.Spawn<MoonRabbit>("moonrabbit", 7, mi.aLake + 1);
            c.Expect(r != null, "a moon rabbit");
            if (r == null) yield break;
            {
                int h0 = c.run.health; bool raised = false, slammed = false;
                for (int i = 0; i < 400 && !raised; i++) { yield return new WaitForFixedUpdate(); raised = r.Raising; }
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_rabbit_raise.png"));
                yield return c.Frames(14);
                c.Bot(Seq((1, F(jp: true, jh: true)), (20, F(jh: true)), (1, F())));
                for (int i = 0; i < 60; i++) { yield return new WaitForFixedUpdate(); if (r.Slamming) slammed = true; }
                c.Expect(raised && slammed && c.run.health == h0, $"it lifts the pestle, then slams it: a jump clears the ring (raised {raised}, slammed {slammed}, health {h0} -> {c.run.health})");
            }
            {
                int h0 = c.run.health;
                c.Bot(Seq((1, F())));
                for (int i = 0; i < 300 && c.run.health == h0; i++) yield return new WaitForFixedUpdate();
                c.Expect(c.run.health == h0 - 1, $"standing on its floor, the ring hurts, 1 ({h0} -> {c.run.health})");
            }
        }

        static IEnumerator MirrorLampCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            var lamp = c.Spawn<MoonLamp>(Mirrormere.LampId, 4, mi.aLake + 1);
            var beam = c.Spawn<MoonBeam>(Mirrormere.BeamId, 4, mi.bLake + 1);
            c.Expect(lamp != null && beam != null, "a moon lamp above and its beam below");
            if (lamp == null || beam == null) yield break;
            // up above the lamp is only light: jumping about it the whole while is safe
            yield return MirrorSettle(c, 4.5f, false);
            {
                int h0 = c.run.health;
                c.Bot(Seq((260, F(jp: true, jh: true))));
                yield return c.Frames(260);
                c.Expect(c.run.health == h0, $"the lamp above never hurts ({h0} -> {c.run.health})");
            }
            // below, near it, it flickers and a ring warns how far its wave goes: stepping out of the ring clears it
            IEnumerator WaitWarning() { for (int i = 0; i < 300 && !beam.Warning; i++) yield return new WaitForFixedUpdate(); }
            IEnumerator WaitWave() { int w0 = beam.Waves; for (int i = 0; i < 120 && beam.Waves == w0; i++) yield return new WaitForFixedUpdate(); yield return c.Frames(10); }
            yield return MirrorSettle(c, 5.5f, true);
            {
                // (a fresh warning: one going on already when the player was put here is let pass)
                if (beam.Warning) yield return WaitWave();
                c.run.health = Mathf.Max(c.run.health, 8);
                for (int i = 0; i < 300 && !beam.Warning; i++) yield return new WaitForFixedUpdate();
                int h0 = c.run.health, w0 = beam.Waves;
                bool warned = beam.Warning;
                c.Bot(Seq((40, F(x: -1)), (1, F())));
                yield return WaitWave();
                c.Expect(warned && beam.Waves > w0 && c.run.health == h0, $"near the lamp below, a ring warns first, then the wave goes out - stepping out of the ring clears it (warned {warned}, waves {w0} -> {beam.Waves}, at {c.p.pos.x:0.0}, health {h0} -> {c.run.health})");
            }
            // standing inside the ring, the wave hurts
            yield return MirrorSettle(c, 5.5f, true);
            {
                int h0 = c.run.health;
                yield return WaitWarning();
                yield return WaitWave();
                c.Expect(c.run.health == h0 - 1, $"standing in the ring, the wave hurts, 1 ({h0} -> {c.run.health})");
            }
            // the Moonsilk Veil keeps it off
            yield return MirrorSettle(c, 5.5f, true);
            {
                c.run.stats.beamWard = 1f;
                int h0 = c.run.health;
                yield return WaitWarning();
                yield return WaitWave();
                c.Expect(c.run.health == h0, $"with the Moonsilk Veil the wave does not hurt ({h0} -> {c.run.health})");
                c.run.stats.beamWard = 0f;
            }
            // the Quicksilver Lens: the other world shows faintly over this one (a picture)
            c.run.stats.mirrorSight = 1f;
            yield return MirrorSettle(c, 6.5f, false);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "mirror_lens.png"));
            c.run.stats.mirrorSight = 0f;
            // something thrown at the lamp breaks it, and its beam goes out
            lamp.TakeDamage(new DamageInfo(1, DamageType.Thrown, c.p, Vector2.zero, "a rock"));
            yield return c.Frames(10);
            c.Expect(lamp.Broken && beam.IsOut, $"a thrown thing breaks the lamp and its beam goes out (broken {lamp.Broken}, out {beam.IsOut})");
        }
    }
}

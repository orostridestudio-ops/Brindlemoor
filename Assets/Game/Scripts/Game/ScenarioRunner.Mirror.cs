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
        // Their halls in the two worlds of MirrorWalkInfo: B's floor at row 2, A's at row 16, 32 cells wide. The Twin
        // Swan's floors have its lake between them (x 11..20); the Reflection's are bare bedrock from wall to wall.
        static void MirrorHall(char[,] m, bool lake)
        {
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < 26; y++) m[x, y] = '.';
            foreach (int floor in new[] { 2, 16 })
                for (int x = 1; x < W - 1; x++) m[x, floor] = lake ? (x >= 11 && x <= 20 ? '.' : '#') : 'X';
            for (int x = 1; x < W - 1; x++) m[x, 11] = 'X';            // B's roof
            m[3, 17] = 'S';
            m[W - 4, 17] = 'G';
        }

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

        /// <summary>The bot's dodge for the Reflection's rain of shards: of the shards in the air, the wave lowest down is
        /// the one to get out from under - into the middle of its gap.</summary>
        static void DodgeShards(Ctx c)
        {
            float low = 999f;
            foreach (var e in c.world.Entities) if (e is BossShot s && !s.Dead && s.vel.y < -0.1f && s.pos.y > c.p.pos.y - 0.2f) low = Mathf.Min(low, s.pos.y);
            if (low > 900f) { c.Bot(Seq((1, F()))); return; }
            var xs = new System.Collections.Generic.List<float>();
            foreach (var e in c.world.Entities) if (e is BossShot s && !s.Dead && s.vel.y < -0.1f && s.pos.y < low + 1f) xs.Add(s.pos.x);
            xs.Sort();
            // the widest space between two shards of that wave (or between a shard and a wall)
            float best = c.p.pos.x, bestW = -1f, prev = 1.2f;
            xs.Add(c.world.Grid.Width - 1.2f);
            foreach (float x in xs) { if (x - prev > bestW) { bestW = x - prev; best = (x + prev) * 0.5f; } prev = x; }
            float dx = best - c.p.pos.x;
            c.Bot(Seq((1, F(x: Mathf.Abs(dx) < 0.15f ? 0 : dx > 0 ? 1 : -1))));
        }

        /// <summary>The bot's dodge for things falling on its floor: it heads for the spot on [lo, hi] farthest from
        /// where any of them will come down through its body's height.</summary>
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

        static IEnumerator TwinSwanCase(Ctx c)
        {
            var mi = c.world.Grid.mirror;
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(6.5f, mi.aLake + 1f);
            c.Spawn<MoonLamp>(Mirrormere.LampId, 5, mi.aLake + 1);
            var beam = c.Spawn<MoonBeam>(Mirrormere.BeamId, 5, mi.bLake + 1);
            var b = c.Spawn<TwinSwan>("twinswan", 16, mi.aLake + 1);
            c.Expect(b != null && b.Shadow != null, "the twin swan came, and its shadow under the lake");
            if (b == null || b.Shadow == null) yield break;
            b.holdMoves = true;
            yield return c.Frames(60);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_idle.png"));
            c.Expect(!mi.InB(b.pos.y) && mi.InB(b.Shadow.pos.y), $"the swan swims the lake above, its shadow the lake below (swan y {b.pos.y:0.0}, shadow y {b.Shadow.pos.y:0.0})");

            // ---- blows on the swan glance off; the shadow is the one hurt
            {
                int h0 = b.health;
                b.Shadow.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test"));
                int afterShadow = b.health;
                b.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test"));
                c.Expect(afterShadow == h0 - 1 && b.health == afterShadow, $"a blow on the shadow hurts the swan, a blow on the swan glances off ({h0} -> {afterShadow} -> {b.health})");
            }

            // ---- stomping its shadow: two in a row count, a third is answered - "!", a wing beat that throws off (1 harm)
            {
                var sh = b.Shadow;
                yield return MirrorSettle(c, 6f, true);
                int hp = c.run.health;
                c.Expect(!sh.CounterStomp(c.p) && !sh.CounterStomp(c.p), "the shadow: two stomps in a row count");
                c.Teleport(sh.pos.x, sh.pos.y + sh.size.y + 0.3f);
                bool countered = sh.CounterStomp(c.p);
                yield return c.Frames(3);
                c.Expect(countered && sh.Countering && c.run.health == hp - 1 && Mathf.Abs(c.p.vel.x) > 4f,
                    $"the shadow: a third stomp is answered - a wing beat that hurts and throws off (health {hp} -> {c.run.health}, vx {c.p.vel.x:0.0})");
                yield return new WaitForSecondsRealtime(0.05f);
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "counter_twinswan.png"));
                c.p.godMode = true;
                yield return c.Frames(Mathf.CeilToInt(b.stompCounterWindow / GameConst.Dt) + 20);
                c.p.godMode = false;
                c.Expect(!sh.CounterStomp(c.p), "the shadow: its head left alone a moment, a stomp counts again");
                yield return c.Frames(Mathf.CeilToInt(b.stompCounterWindow / GameConst.Dt) + 5);
                b.health = b.maxHealth;
            }

            int cd = 0, swings = 0;
            // strikes the shadow with the blade from the end of the floor by the lake, in the shadow's world, while the
            // swan rests (it drifts to the player's side of the lake)
            IEnumerator StrikeShadow(int frames)
            {
                yield return MirrorSettle(c, 10.4f, b.Above);
                // (resting it drifts to the player's side of the lake: wait for the shadow to come in reach)
                for (int i = 0; i < 240 && b.Shadow != null && b.Shadow.pos.x - b.Shadow.size.x * 0.5f > 11.4f; i++) yield return new WaitForFixedUpdate();
                for (int i = 0; i < frames && !b.Dead && b.Resting; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (--cd > 0) continue;
                    swings++; cd = 18;
                    c.Bot(Seq((1, F(x: 1, atk: true)), (16, F())));
                }
            }

            // ---- the wing gust: a wind along the floor of its own world, away from the lake; no harm
            yield return MirrorSettle(c, 9f, false);
            {
                int h0 = c.run.health; float x0 = c.p.pos.x;
                b.MoveNow(0);
                bool gusted = false;
                for (int i = 0; i < 180; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.Gusting) gusted = true;
                    if (i == 70) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_gust.png"));
                    if (gusted && !b.Gusting) break;
                }
                c.Expect(gusted && c.p.pos.x < x0 - 1f && c.run.health == h0, $"its wing gust drives the player in its world away from the lake, unhurt (x {x0:0.0} -> {c.p.pos.x:0.0}, health {h0} -> {c.run.health})");
            }
            int s0 = b.health;
            yield return StrikeShadow(70);
            c.Expect(b.health < s0, $"resting after a move, its shadow is struck from the floor by the lake ({s0} -> {b.health})");

            // ---- the peck through the mirror: a mark under the player (here in the world below); stepping off clears it
            yield return MirrorSettle(c, 6f, true);
            {
                int h0 = c.run.health;
                b.MoveNow(1);
                c.Expect(b.PeckWarning && Mathf.Abs(b.PeckFoot.x - c.p.pos.x) < 0.1f && Mathf.Abs(b.PeckFoot.y - (mi.bLake + 1)) < 0.1f, $"\"!\" over the swan, and the beak will come up under the player in the other world (at {b.PeckFoot.x:0.0}, {b.PeckFoot.y:0.0})");
                c.Bot(Seq((22, F(x: 1)), (1, F())));       // (towards the lake: away from the moon lamp's ring)
                bool pecked = false;
                for (int i = 0; i < 120; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.Pecking) pecked = true;
                    if (i == 20) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_peck.png"));
                    if (pecked && !b.Pecking) break;
                }
                c.Expect(pecked && c.run.health == h0, $"moving on clears the beak (health {h0} -> {c.run.health})");
            }
            {
                // (and staying on it is a blow)
                yield return MirrorSettle(c, 6f, true);
                int h0 = c.run.health;
                b.MoveNow(1);
                for (int i = 0; i < 120 && c.run.health == h0; i++) yield return new WaitForFixedUpdate();
                c.Expect(c.run.health == h0 - 1, $"standing still the beak hurts, 1 ({h0} -> {c.run.health})");
                for (int i = 0; i < 120 && !b.Resting; i++) yield return new WaitForFixedUpdate();
            }
            yield return StrikeShadow(70);

            // ---- feathers: they drift down slantwise over the player's world; weaving between them clears them
            yield return MirrorSettle(c, 6f, false);
            {
                int h0 = c.run.health, most = 0;
                b.MoveNow(2);
                for (int i = 0; i < 260; i++)
                {
                    yield return new WaitForFixedUpdate();
                    int n = 0; foreach (var e in c.world.Entities) if (e is BossShot s && !s.Dead && s.displayName == "a feather") n++;
                    most = Mathf.Max(most, n);
                    WeaveFeathers(c, 1.6f, 10.4f);
                    if (i == 60) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_feathers.png"));
                    if (i > 30 && n == 0) break;
                }
                c.Expect(most == b.feathers && c.run.health == h0, $"{b.feathers} feathers drift down over the player, and weaving between them clears them (most {most}, health {h0} -> {c.run.health})");
            }
            yield return StrikeShadow(70);

            // ---- the song: every moon lamp below gives out its wave at once - out of the ring, unhurt
            yield return MirrorSettle(c, 7f, true);
            {
                int h0 = c.run.health, w0 = beam != null ? beam.Waves : 0;
                b.MoveNow(3);
                yield return c.Frames(2);
                bool warned = beam != null && beam.Warning;
                if (warned) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_song.png"));
                c.Bot(Seq((20, F(x: 1)), (1, F())));
                for (int i = 0; i < 120; i++) yield return new WaitForFixedUpdate();
                c.Expect(warned && beam.Waves > w0 && c.run.health == h0, $"its song sets the moon lamp below going at once, and stepping out of its ring is safe (warned {warned}, waves {w0} -> {(beam != null ? beam.Waves : 0)}, at {c.p.pos.x:0.0}, health {h0} -> {c.run.health})");
            }
            yield return StrikeShadow(70);

            // ---- the dive: swan and shadow change worlds; the shadow can't be hurt mid-dive
            yield return MirrorSettle(c, 9f, false);
            {
                bool wasAbove = b.Above;
                int h0 = b.health;
                b.MoveNow(4);
                yield return c.Frames(10);
                b.Shadow.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test"));
                c.Expect(b.health == h0, $"mid-dive the shadow can't be hurt ({h0} -> {b.health})");
                for (int i = 0; i < 200 && !b.Resting; i++) yield return new WaitForFixedUpdate();
                c.Expect(b.Above != wasAbove && mi.InB(b.pos.y) == wasAbove && mi.InB(b.Shadow.pos.y) != wasAbove, $"after its dive the swan swims the other lake and its shadow this one (above {wasAbove} -> {b.Above})");
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_swapped.png"));
            }
            yield return StrikeShadow(70);

            // ---- and on, move after move with the shadow struck after each, until it is dead
            for (int round = 0; round < 60 && !b.Dead; round++)
            {
                int k = round % 5;
                if (k == 3) { yield return StrikeShadow(70); continue; }
                yield return MirrorSettle(c, k == 2 ? 6f : 8f, k == 1);
                int h0 = c.run.health;
                b.MoveNow(k);
                for (int i = 0; i < 260 && !b.Resting; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (k == 1 && b.PeckWarning) c.Bot(Seq((1, F(x: c.p.pos.x < 9.6f ? 1 : 0))));     // (towards the lake, away from the lamp's ring)
                    if (k == 2) WeaveFeathers(c, 1.6f, 10.4f);
                }
                if (k == 2) for (int i = 0; i < 200 && c.Count<BossShot>() > 0; i++) { yield return new WaitForFixedUpdate(); WeaveFeathers(c, 1.6f, 10.4f); }
                c.Expect(c.run.health == h0, $"round {round}: move {k} dodged ({h0} -> {c.run.health})");
                yield return StrikeShadow(70);
            }
            c.Expect(b.Dead, $"struck on its shadow after each move, the twin swan dies (health {b.health}, swings {swings})");
            yield return c.Frames(30);
            c.Expect(b.Shadow == null || b.Shadow.Dead, "its shadow is gone with it");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_twinswan_dead.png"));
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

            // a move (0 slash, 1 bomb, 2 sling, 3 leap; below: 4 dash cut, 5 drop, 6 broken mirror) with its dodge, struck after
            IEnumerator Move(int k, bool firstTime, int maxHits = 99)
            {
                yield return Apart(k == 0 ? 10f : 8f, k == 0 ? 16f : k == 4 || k == 5 ? 14f : 18f);
                int h0 = c.run.health;
                bool warned = false, done = false, ran = false, jumped = false;
                bool ran2 = false; int shotAt = -1;
                string note = "";
                b.MoveNow(k);
                for (int i = 0; i < 400; i++)
                {
                    yield return new WaitForFixedUpdate();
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
                        case 2:
                            if (b.Aiming) { warned = true; if (firstTime && i == 10) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_sling.png")); }
                            // the stone: jumped when it is close
                            foreach (var e in c.world.Entities)
                                if (e is BossShot st && !st.Dead && !jumped && Mathf.Abs(st.pos.x - c.p.pos.x) < 3.2f) { jumped = true; c.Bot(Seq((1, F(jp: true, jh: true)), (20, F(jh: true)), (1, F()))); }
                            if (!b.Aiming && warned) done = true;
                            break;
                        case 3:
                            if (b.Marking && !ran) { ran = true; warned = Mathf.Abs(b.MarkAt.x - c.p.pos.x) < 0.2f; c.Bot(Seq((28, F(x: -away)), (1, F()))); if (firstTime) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_leap.png")); }
                            if (b.Leaping) done = true;
                            break;
                        case 4:     // the dash cut: jumped over as it comes
                            if (b.DashWarning) { warned = true; if (firstTime && i == 5) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_dashcut.png")); }
                            if (b.Dashing) { done = true; if (!jumped && Mathf.Abs(b.pos.x - c.p.pos.x) < 4.5f) { jumped = true; c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (1, F()))); } }
                            break;
                        case 5:     // the drop: a step aside once it hangs
                            if (b.OnRope && firstTime && i == 12) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_rope.png"));
                            if (b.Hanging && !ran) { ran = true; warned = true; c.Bot(Seq((22, F(x: c.p.pos.x > 16f ? -1 : 1)), (1, F()))); if (firstTime) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_hang.png")); }
                            if (b.Dropping) done = true;
                            break;
                        case 6:     // the broken mirror: into the gap of the lowest wave in the air
                            if (b.ShardWarning) warned = true;
                            if (b.Raining) done = true;
                            if (warned) DodgeShards(c);
                            if (firstTime && b.Raining && i % 40 == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_reflection_shards.png"));
                            break;
                    }
                    if (done && b.Recovering && c.Count<BossShot>() == 0 && c.Count<Bomb>() == 0 && c.p.grounded) break;
                }
                c.Expect(warned && done && c.run.health == h0, $"move {k}: warned and dodged (warned {warned}, done {done}, health {h0} -> {c.run.health}) {note}");
                int bh = b.health;
                yield return Strike(320, maxHits);
                if (firstTime) c.Expect(b.health < bh, $"move {k}: struck after it ({bh} -> {b.health})");
            }
            for (int k = 0; k < 4; k++) yield return Move(k, true, 1);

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
                // a sling stone, taken (the player can't be hurt for this), then a swing in the rest after it
                yield return Apart(10.8f, 12f);
                c.p.godMode = true;
                b.MoveNow(2);
                for (int i = 0; i < 120 && !b.AfterMove; i++) yield return new WaitForFixedUpdate();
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
            for (int k = 4; k < 7; k++) yield return Move(k, true, 1);

            // ---- and on, move after move, struck after each - dodging blows as it waits - until it is dead, down there
            b.testDodge = true;
            for (int round = 0; round < 90 && !b.Dead; round++) yield return Move(4 + round % 3, false);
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

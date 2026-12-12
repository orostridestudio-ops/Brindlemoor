using System.Collections;
using System.IO;
using UnityEngine;

namespace Gloomdelve
{
    public static partial class ScenarioRunner
    {
        // ------------------------------------------------------------------ Wyrmgut

        /// <summary>A breathing wall three cells tall at column 14 (rows 1-3), bedrock over it up to the roof.</summary>
        static void BreathWallMap(char[,] m)
        {
            Set(m, 3, 1, 'S');
            for (int y = 4; y <= 8; y++) Set(m, 14, y, 'X');
        }

        /// <summary>Frames from now until the wall's cells are shut ('shut') or open again (or -1 after 'max').</summary>
        static IEnumerator WallTurnsAfter(BreathWall w, bool shut, int max, int[] result)
        {
            result[0] = -1;
            for (int i = 0; i < max; i++)
            {
                yield return new WaitForFixedUpdate();
                if ((w.World.Grid.Get(w.Cell.x, w.Cell.y) == TileType.PowerDoor) == shut) { result[0] = i; yield break; }
            }
        }

        static IEnumerator BreathWallCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            var g = c.world.Grid;
            c.Bot(Seq((10, F())));
            c.Teleport(6.5f, 1f);
            var wall = c.Spawn<BreathWall>(Gut.WallId, 14, 1, 3);
            c.Expect(wall != null && wall.IsOpen && g.Get(14, 1) == TileType.Empty && g.Get(14, 3) == TileType.Empty && g.Get(14, 4) == TileType.Bedrock,
                "a breathing wall three cells tall under bedrock, open at first");
            if (wall == null) yield break;
            int h0 = c.run.health;

            // ---- it breathes by itself: open, a twitch (still open), shut, open again - on the beat
            var res = new int[1];
            bool twitched = false;
            int shutAt = -1;
            for (int i = 0; i < 300 && shutAt < 0; i++)
            {
                yield return new WaitForFixedUpdate();
                if (wall.Twitching && g.Get(14, 2) == TileType.Empty) twitched = true;
                if (g.Get(14, 2) == TileType.PowerDoor) shutAt = i;
            }
            float wantShut = (wall.openTime + wall.twitchTime) / Time.fixedDeltaTime;
            c.Expect(twitched && shutAt >= 0 && Mathf.Abs(shutAt - wantShut) <= 4, $"it twitches open, then shuts on its own after about {wantShut * Time.fixedDeltaTime:0.0} s (after {shutAt} frames)");
            c.Expect(!c.world.DestroyTile(14, 2) && g.Get(14, 2) == TileType.PowerDoor, "a blast does not break it");

            // ---- shut, it stops the player
            c.Teleport(11.5f, 1f);
            c.Bot(Seq((40, F(x: 1))));
            yield return c.Frames(40);
            c.Expect(c.p.pos.x < 14f, $"shut, it stops the player (at x {c.p.pos.x:0.0})");
            yield return WallTurnsAfter(wall, false, 200, res);
            float wantOpen = wall.shutTime / Time.fixedDeltaTime - 40;
            c.Expect(res[0] >= 0 && Mathf.Abs(res[0] - wantOpen) <= 5, $"it opens again after about {wall.shutTime:0.0} s shut");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_wall_open.png"));

            // ---- open: walk straight through (key input only), unhurt
            c.Bot(Seq((60, F(x: 1)), (10, F())));
            int passedAt = -1;
            for (int i = 0; i < 70 && passedAt < 0; i++)
            {
                yield return new WaitForFixedUpdate();
                if (c.p.pos.x > 15.6f) passedAt = i;
            }
            c.Expect(passedAt > 0 && c.run.health == h0, $"while it is open the player walks through (in {passedAt} frames, health {h0} -> {c.run.health})");

            // ---- standing in the gap when it shuts: pushed out to their side, not crushed, not hurt
            yield return WallTurnsAfter(wall, false, 300, res);
            c.Teleport(14.4f, 1f);
            c.Bot(Seq((300, F())));
            yield return WallTurnsAfter(wall, true, 300, res);
            yield return c.Frames(10);
            int px = Mathf.FloorToInt(c.p.pos.x);
            c.Expect(res[0] >= 0 && px != 14 && !g.IsSolid(px, Mathf.FloorToInt(c.p.pos.y + 0.1f)) && !c.p.IsDead && c.run.health == h0,
                $"whoever stands in the gap is pushed out to their side, unhurt (player at {c.p.pos.x:0.00},{c.p.pos.y:0.00}, health {c.run.health})");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_wall_shut.png"));
            wall.Despawn();

            // ---- the second of two walls starts shut, half a breath on: the two are never shut at once
            var a = c.Spawn<BreathWall>(Gut.WallId, 14, 1, 3, null, 0);
            var b = c.Spawn<BreathWall>(Gut.WallId, 20, 1, 3, null, 1);
            yield return c.Frames(1);
            c.Expect(a.IsOpen && !b.IsOpen && g.Get(20, 1) == TileType.PowerDoor, "of two walls side by side, the second starts shut");
            bool both = false;
            for (int i = 0; i < 400; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!a.IsOpen && !b.IsOpen) both = true;
            }
            c.Expect(!both, "two walls side by side are never shut at the same time");
            a.Despawn(); b.Despawn();
        }

        static IEnumerator TapewormCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(10);
            var w = c.Spawn<Tapeworm>(Gut.TapewormId, 12, 1);
            c.Expect(w != null, "a tapeworm in its hole");
            if (w == null) yield break;

            // ---- far off: it stays down its hole, and down there a blow does nothing
            yield return c.Frames(60);
            c.Expect(w.InHole && !w.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test")) && !w.Dead, "far off it stays in its hole, where a blow does not reach it");

            // ---- standing in reach: it peeks, rears with its tell, lashes for 1
            int h0 = c.run.health;
            c.Teleport(10.5f, 1f);
            bool told = false; int hitAt = -1;
            for (int i = 0; i < 90 && hitAt < 0; i++)
            {
                yield return new WaitForFixedUpdate();
                if (w.Now == Tapeworm.State.Tell) { if (!told) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_tapeworm_tell.png")); told = true; }
                if (c.run.health < h0) hitAt = i;
            }
            c.Expect(told && hitAt > 0 && h0 - c.run.health == 1, $"near it, it rears back (the tell), then lashes along the floor for 1 (health {h0} -> {c.run.health})");

            // ---- the next time: backing off on the tell, the lash falls short
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(200);
            {
                int hs = c.run.health;
                c.Teleport(10.5f, 1f);
                bool dodged = false;
                for (int i = 0; i < 120; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!dodged && w.Now == Tapeworm.State.Tell) { dodged = true; c.Bot(Seq((40, F(x: -1)), (60, F()))); }
                }
                c.Expect(dodged && c.run.health == hs, $"backing off while it rears, the lash falls short (health {hs} -> {c.run.health})");
            }

            // ---- lying out after the lash: one blow kills it
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(200);
            c.Teleport(10.5f, 1f);
            bool outSeen = false, backed = false;
            for (int i = 0; i < 160 && !outSeen; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!backed && w.Now == Tapeworm.State.Tell) { backed = true; c.Bot(Seq((30, F(x: -1)), (60, F()))); }      // (out of the lash's reach)
                if (w.Now == Tapeworm.State.Out) outSeen = true;
            }
            if (outSeen)
            {
                c.Teleport(11.2f, 1f);
                c.p.facing = 1;
                c.Bot(Seq((1, F(atk: true)), (20, F())));
                yield return c.Frames(21);
            }
            c.Expect(outSeen && w.Dead, "lying out after its lash, one blow kills it");

            // ---- by a wall: it never lashes into the rock - with the player between it and a wall too near, it stays down;
            //      on its open side it lashes as ever
            var g = c.world.Grid;
            for (int y = 1; y <= 3; y++) g.Set(22, y, TileType.Bedrock);          // a wall two cells right of its hole (hole at 20)
            var w2 = c.Spawn<Tapeworm>(Gut.TapewormId, 20, 1);
            c.Bot(Seq((10, F())));
            c.Teleport(21.5f, 1f);
            bool cameOut = false;
            for (int i = 0; i < 150; i++) { yield return new WaitForFixedUpdate(); if (!w2.InHole) cameOut = true; }
            c.Expect(!cameOut && !w2.RoomToLash(1), "with a wall in the way of its lash (the player by the wall), it stays down its hole");
            c.Teleport(18.5f, 1f);
            bool toldLeft = false;
            for (int i = 0; i < 90 && !toldLeft; i++) { yield return new WaitForFixedUpdate(); if (w2.Now == Tapeworm.State.Tell && w2.facing < 0) toldLeft = true; }
            c.Expect(toldLeft, "on its open side it comes out and rears that way");
            w2.Despawn();
        }

        static IEnumerator EggFlyCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(9.5f, 1f);
            yield return c.Frames(10);
            var fly = c.Spawn<EggFly>(Gut.FlyId, 14, 6);
            c.Expect(fly != null, "an egg fly under the roof");
            if (fly == null) yield break;

            // ---- with the player about, it goes down, lays an egg on the floor and flies back up
            bool laid = false;
            for (int i = 0; i < 700 && !laid; i++)
            {
                yield return new WaitForFixedUpdate();
                if (fly.Laying && i % 10 == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_eggfly_lay.png"));
                if (fly.Laid > 0) laid = true;
            }
            FlyEgg egg = null;
            foreach (var e in c.world.EntitiesAndNew) if (e is FlyEgg fe && !fe.Dead) egg = fe;
            c.Expect(laid && egg != null && Mathf.Abs(egg.pos.y - 1f) < 0.1f, $"it lays an egg on the floor below it (egg at {(egg != null ? egg.pos.ToString() : "-")})");
            yield return c.Frames(60);
            c.Expect(fly.pos.y > 3f, $"then it flies back up (at {fly.pos.y:0.0})");

            // ---- the egg hatches a maggot; the maggot crawls to the player, rears and bites for 1
            Maggot mg = null;
            for (int i = 0; i < 400 && mg == null; i++)
            {
                yield return new WaitForFixedUpdate();
                foreach (var e in c.world.EntitiesAndNew) if (e is Maggot m && !m.Dead) mg = m;
            }
            c.Expect(mg != null && (egg == null || egg.Dead), "the egg hatches a maggot");
            if (mg == null) yield break;
            fly.Despawn();
            int h0 = c.run.health;
            for (int i = 0; i < 700 && c.run.health == h0; i++) yield return new WaitForFixedUpdate();
            c.Expect(h0 - c.run.health == 1, $"the maggot crawls to the player and bites for 1 (health {h0} -> {c.run.health})");

            // ---- one blow kills the maggot
            yield return c.Frames(60);
            c.p.facing = mg.pos.x >= c.p.pos.x ? 1 : -1;
            c.Teleport(mg.pos.x - c.p.facing * 0.7f, 1f);
            c.Bot(Seq((1, F(atk: true)), (20, F())));
            yield return c.Frames(21);
            c.Expect(mg.Dead, "one blow kills the maggot");

            // ---- an egg broken before it hatches gives nothing
            var egg2 = c.Spawn<FlyEgg>(Gut.EggId, 9, 1);
            yield return c.Frames(5);
            egg2.TakeDamage(new DamageInfo(1, DamageType.Whip, c.p, Vector2.zero, "test"));
            yield return c.Frames(Mathf.CeilToInt(egg2.hatchTime * 50f) + 20);
            int maggots = 0;
            foreach (var e in c.world.EntitiesAndNew) if (e is Maggot m && !m.Dead) maggots++;
            c.Expect(egg2.Dead && maggots == 0, "an egg broken first hatches nothing");
        }

        static IEnumerator BloodCellCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(6.5f, 1f);
            yield return c.Frames(10);
            var cell = c.Spawn<BloodCell>(Gut.CellId, 11, 4);
            c.Expect(cell != null, "a white blood cell");
            if (cell == null) yield break;

            // ---- it drifts after the player, squashes with its tell, swells for 1
            int h0 = c.run.health;
            bool told = false;
            for (int i = 0; i < 400 && c.run.health == h0; i++)
            {
                yield return new WaitForFixedUpdate();
                if (cell.Now == BloodCell.S.Tell) told = true;
                if (cell.Swelling) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_bloodcell_swell.png"));
            }
            c.Expect(told && h0 - c.run.health == 1, $"it drifts to the player, squashes stiff (the tell), then swells for 1 (health {h0} -> {c.run.health})");

            // ---- tired after the swell: two blows kill it
            for (int i = 0; i < 60 && cell.Now != BloodCell.S.Tired; i++) yield return new WaitForFixedUpdate();
            yield return c.Frames(60);
            for (int k = 0; k < 2 && !cell.Dead; k++)
            {
                c.p.facing = cell.pos.x >= c.p.pos.x ? 1 : -1;
                c.Teleport(cell.pos.x - c.p.facing * 0.8f, 1f);
                c.Bot(Seq((1, F(atk: true)), (24, F())));
                yield return c.Frames(25);
            }
            bool killed = cell.Dead;

            // ---- a second one: walking away on its tell, the swell misses
            var cell2 = c.Spawn<BloodCell>(Gut.CellId, 14, 2);
            c.Bot(Seq((10, F())));
            c.Teleport(11.5f, 1f);
            yield return c.Frames(60);
            int hs = c.run.health;
            bool dodged = false;
            for (int i = 0; i < 400 && !dodged; i++)
            {
                yield return new WaitForFixedUpdate();
                if (cell2.Now == BloodCell.S.Tell) { dodged = true; c.Bot(Seq((45, F(x: cell2.pos.x >= c.p.pos.x ? -1 : 1)), (40, F()))); }
            }
            yield return c.Frames(85);
            c.Expect(killed, "tired after its swell, two blows kill it");
            c.Expect(dodged && c.run.health >= hs, $"walking away while it squashes, the swell misses (health {hs} -> {c.run.health})");
            cell2.Despawn();
        }

        /// <summary>A new thing's card stops the game until a key puts it away: real key presses (Space), as a player.</summary>
        static IEnumerator CardKeyCase(Ctx c)
        {
            var hud = c.dir.hud;
            var prevBg = UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior;
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            var kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("ScenarioKeys");
            c.p.bot = null;
            HUD.cardWaitsForTests = true;
            hud.Gain("card_key_test", "Bomb Bag", null, 1, "Bombs. They open walls, floors and most things that stand in the way.", true);
            for (int i = 0; i < 60 && !hud.CardModal; i++) yield return new WaitForSecondsRealtime(0.05f);
            HUD.cardWaitsForTests = false;
            yield return new WaitForSecondsRealtime(0.8f);
            c.Expect(hud.CardModal && Time.timeScale == 0f, $"the card is up and the game stands still (modal {hud.CardModal}, time scale {Time.timeScale})");
            yield return Keys(kb, 0.15f, UnityEngine.InputSystem.Key.Space);
            yield return Keys(kb, 0.3f);
            bool gone = !hud.CardModal && Time.timeScale > 0f;
            c.Expect(gone, $"Space puts it away and the game goes on (modal {hud.CardModal}, time scale {Time.timeScale}, input {(c.dir.input != null)})");
            UnityEngine.InputSystem.InputSystem.RemoveDevice(kb);
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = prevBg;
            if (!gone) { hud.ClearCards(); Time.timeScale = 1f; }
        }

        static IEnumerator MacrophageCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(10);
            var m = c.Spawn<Macrophage>(Gut.MacrophageId, 12, 1);
            c.Expect(m != null, "a macrophage on the floor");
            if (m == null) yield break;

            // ---- a rock thrown at it is swallowed, then spat straight back at the player
            var rock = c.Spawn<Item>("rock", Mathf.FloorToInt(m.pos.x) - 3, 1);
            yield return c.Frames(2);
            rock.pos = rock.prevPos = new Vector2(m.pos.x - 2.5f, 1.3f);
            rock.Throw(c.p, new Vector2(12f, 1f));
            bool ate = false;
            for (int i = 0; i < 60 && !ate; i++) { yield return new WaitForFixedUpdate(); if (m.Swallowed == rock) ate = true; }
            c.Expect(ate && m.Now == Macrophage.S.Full && !m.Dead && m.health == m.maxHealth, "a rock thrown at it is swallowed whole - it is not hurt");
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_macrophage_full.png"));
            float rx0 = 0f; bool spat = false;
            for (int i = 0; i < 80 && !spat; i++) { yield return new WaitForFixedUpdate(); if (m.Swallowed == null && !rock.Dead && rock.vel.x < -2f) { spat = true; rx0 = rock.pos.x; } }
            c.Expect(spat, $"a moment later it spits the rock back towards the player (rock moving {rock.vel.x:0.0} cells/s)");
            yield return c.Frames(60);

            // ---- close by, it draws up (the tell) and lashes along the floor for 1
            c.Bot(Seq((10, F())));
            m.pos = m.prevPos = new Vector2(12.5f, 1f);
            c.Teleport(10.8f, 1f);
            yield return c.Frames(90);           // (the player's grace after the rock, if it hit)
            c.run.health = 10;
            c.Teleport(10.8f, 1f);
            int h0 = c.run.health; bool told = false;
            for (int i = 0; i < 120 && c.run.health == h0; i++) { yield return new WaitForFixedUpdate(); if (m.Now == Macrophage.S.Tell) told = true; if (m.Now == Macrophage.S.Lash) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_macrophage_lash.png")); }
            c.Expect(told && h0 - c.run.health == 1, $"close by it draws up (the tell) and lashes for 1 (health {h0} -> {c.run.health})");

            // ---- three blows kill it (the player out of harm's way for this: its lash would knock them about between blows)
            yield return c.Frames(80);
            c.p.godMode = true;
            int blows = 0;
            for (int k = 0; k < 6 && !m.Dead; k++)
            {
                c.p.facing = m.pos.x >= c.p.pos.x ? 1 : -1;
                c.Teleport(m.pos.x - c.p.facing * 0.9f, 1f);
                int hp = m.health;
                c.Bot(Seq((1, F(atk: true)), (24, F())));
                yield return c.Frames(25);
                if (m.Dead || m.health < hp) blows++;
            }
            c.p.godMode = false;
            c.Expect(m.Dead && blows == 3, $"three blows kill it ({blows} blows)");

            // ---- a bomb it swallows goes off inside it: that is the end of it
            var m2 = c.Spawn<Macrophage>(Gut.MacrophageId, 16, 1);
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(10);
            var bomb = c.Spawn<Bomb>("bomb", Mathf.FloorToInt(m2.pos.x) - 3, 1);
            yield return c.Frames(2);
            bomb.pos = bomb.prevPos = new Vector2(m2.pos.x - 2.5f, 1.3f);
            bomb.Light(null, 0f);
            bomb.Throw(c.p, new Vector2(12f, 1f));
            bool ateBomb = false;
            for (int i = 0; i < 60 && !ateBomb; i++) { yield return new WaitForFixedUpdate(); if (m2.Swallowed == bomb) ateBomb = true; }
            for (int i = 0; i < 200 && !m2.Dead; i++) yield return new WaitForFixedUpdate();
            c.Expect(ateBomb && m2.Dead, "a bomb it swallows goes off inside it and kills it");
        }

        /// <summary>A wall at column 3 (rows 1-4) for a vein to grow out of; a pillar of rock at column 12 its jet stops at.</summary>
        static void VeinMap(char[,] m)
        {
            Set(m, 20, 1, 'S');
            for (int y = 1; y <= 4; y++) Set(m, 3, y, 'X');
            for (int y = 1; y <= 2; y++) Set(m, 12, y, 'X');
        }

        static IEnumerator SpurtVeinCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(20.5f, 1f);
            yield return c.Frames(10);
            var v = c.Spawn<SpurtVein>(Gut.VeinId, 4, 1, 0, null, 1);        // on the wall at column 3, facing right
            c.Expect(v != null, "a spurting vein on a wall");
            if (v == null) yield break;

            // ---- out of its reach (behind the rock pillar) nothing happens
            yield return c.Frames(80);
            c.Expect(v.Now == SpurtVein.S.Beat, "with the player beyond the rock in front of it, it only beats");

            // ---- in front of it: it swells (the tell), spurts along the floor as far as the pillar, for 1
            int h0 = c.run.health;
            c.Teleport(8.5f, 1f);
            bool told = false, spurted = false;
            for (int i = 0; i < 120 && c.run.health == h0; i++)
            {
                yield return new WaitForFixedUpdate();
                if (v.Now == SpurtVein.S.Tell) told = true;
                if (v.Spurting) { if (!spurted) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_vein_spurt.png")); spurted = true; }
            }
            c.Expect(told && spurted && h0 - c.run.health == 1, $"in front of it, it swells, then spurts for 1 (health {h0} -> {c.run.health})");
            c.Expect(v.JetCells == 8, $"its jet runs out to the rock and stops there ({v.JetCells} cells)");

            // ---- the next time: jumping as it swells, the jet passes under
            c.Bot(Seq((10, F())));
            c.Teleport(20.5f, 1f);
            yield return c.Frames(Mathf.CeilToInt(v.restTime * 50f) + 100);
            {
                int hs = c.run.health;
                c.Teleport(8.5f, 1f);
                bool jumped = false;
                for (int i = 0; i < 120; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!jumped && v.Now == SpurtVein.S.Tell) { jumped = true; c.Bot(Seq((Mathf.RoundToInt(v.tellTime * 50f) - 7, F()), (1, F(jp: true, jh: true)), (30, F(jh: true)), (40, F()))); }
                }
                c.Expect(jumped && c.run.health == hs, $"jumping as it spurts, the jet passes under (health {hs} -> {c.run.health})");
            }

            // ---- the next time: crouching as it swells, the jet passes over
            c.Bot(Seq((10, F())));
            c.Teleport(20.5f, 1f);
            yield return c.Frames(Mathf.CeilToInt(v.restTime * 50f) + 100);
            {
                int hs = c.run.health;
                c.Teleport(8.5f, 1f);
                bool ducked = false, wasCrouched = false;
                for (int i = 0; i < 120; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!ducked && v.Now == SpurtVein.S.Tell) { ducked = true; c.Bot(Seq((60, F(down: true)), (20, F()))); }
                    if (v.Spurting && c.p.Crouching) wasCrouched = true;
                }
                c.Expect(ducked && wasCrouched && c.run.health == hs, $"crouching as it spurts, the jet passes over (health {hs} -> {c.run.health})");
            }

            // ---- one stroke cuts it open
            c.Bot(Seq((10, F())));
            c.Teleport(5.4f, 1f);
            yield return c.Frames(5);
            c.p.facing = -1;
            c.Bot(Seq((1, F(atk: true)), (24, F())));
            yield return c.Frames(25);
            c.Expect(v.Now == SpurtVein.S.Cut || v.Dead, "one stroke cuts it open");
            yield return c.Frames(80);
            c.Expect(v.Dead, "and a moment later it is gone");
        }

        static IEnumerator VilliCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(10);
            var v = c.Spawn<Villi>(Gut.VilliId, 8, 1, 4);           // cells 8..11
            c.Expect(v != null && v.Width == 4, "a carpet of villi four cells wide");
            if (v == null) yield break;

            // ---- standing on it: the hairs stand stiff (the warning), wrap the feet, hold, then squeeze for 1
            int h0 = c.run.health;
            c.Teleport(9.5f, 1f);
            c.Bot(Seq((20, F()), (120, F(x: 1))));      // (it tries to walk off once held: it cannot)
            bool stiff = false, held = false; int stiffAt = -1, gripAt = -1;
            float xHeld = 0f;
            for (int i = 0; i < 160; i++)
            {
                yield return new WaitForFixedUpdate();
                if (v.Stiff && stiffAt < 0) { stiff = true; stiffAt = i; }
                if (v.Gripping && gripAt < 0) { gripAt = i; xHeld = c.p.pos.x; }
                if (v.Gripping && i == gripAt + 40) held = Mathf.Abs(c.p.pos.x - xHeld) < 0.05f;
                if (i == stiffAt + 10) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_villi_stiff.png"));
                if (i == gripAt + 20) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_villi_grip.png"));
            }
            float wantGrip = v.warnTime / Time.fixedDeltaTime;
            c.Expect(stiff && gripAt > 0 && Mathf.Abs(gripAt - stiffAt - wantGrip) <= 3, $"it warns, then wraps the feet {v.warnTime:0.0} s later (stiff at {stiffAt}, grip at {gripAt})");
            c.Expect(held, "wrapped, the player cannot walk away");
            c.Expect(v.Squeezes == 1 && h0 - c.run.health == v.damage, $"after the hold it squeezes for {v.damage} (health {h0} -> {c.run.health})");

            // ---- stepping on and jumping off while the hairs stand stiff: nothing happens
            c.Bot(Seq((10, F())));
            c.Teleport(4.5f, 1f);
            yield return c.Frames(Mathf.CeilToInt(v.restTime * 50f) + 130);      // (limp again, the player's grace over)
            {
                int hs = c.run.health, s0 = v.Squeezes;
                c.Teleport(9.5f, 1f);
                bool jumped = false;
                for (int i = 0; i < 120; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!jumped && v.Stiff) { jumped = true; c.Bot(Seq((1, F(x: 1, jp: true, jh: true)), (30, F(x: 1, jh: true)), (20, F(x: 1)), (40, F()))); }
                }
                c.Expect(jumped && v.Squeezes == s0 && c.run.health == hs && !v.Gripping && c.p.pos.x > 12f,
                    $"jumping off while it stands stiff is safe (health {hs} -> {c.run.health}, at {c.p.pos.x:0.0})");
            }

            // ---- a stroke cuts it down: walk over the cut carpet with nothing happening
            c.Bot(Seq((10, F())));
            c.Teleport(6.9f, 1f);
            yield return c.Frames(10);
            c.p.facing = 1;
            {
                int hs = c.run.health, s0 = v.Squeezes;
                c.Bot(Seq((1, F(x: 1)), (1, F(atk: true)), (24, F()), (25, F(x: 1)), (60, F())));
                bool everStiff = false;
                for (int i = 0; i < 111; i++) { yield return new WaitForFixedUpdate(); if (v.Stiff) everStiff = true; }
                c.Expect(v.IsCut && !everStiff && v.Squeezes == s0 && c.run.health == hs,
                    $"struck, the hairs are cut down and the carpet does nothing (cut {v.IsCut}, health {hs} -> {c.run.health}, at {c.p.pos.x:0.0})");
            }

            // ---- a blast tears it out
            v.OnExplosion(v.Center, 2f, null, 0, 1);
            yield return c.Frames(2);
            c.Expect(v.Dead, "a blast tears the carpet out");
        }
    }
}

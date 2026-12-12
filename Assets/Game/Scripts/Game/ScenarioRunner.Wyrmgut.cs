using System.Collections;
using System.Collections.Generic;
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

        // ------------------------------------------------------------------ Wyrmgut's boss

        static IEnumerator WyrmgutPiecesCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 20;
            var shop = c.world.config.shop;
            void Wear(string id) => c.run.AddUpgrade(shop.Find(id));
            void Clear() { foreach (var e in c.world.Entities) if (!e.Dead && (e is Enemy || e is BossShot)) e.Despawn(); }
            c.Bot(Seq((6000, F())));
            c.Expect(shop.Find("wormskincloak") != null && shop.Find("hostcharm") != null, "the wormskin cloak and the host charm are in the shop");
            if (shop.Find("wormskincloak") == null || shop.Find("hostcharm") == null) yield break;

            // ---- the wormskin cloak: worms leave the player alone
            Wear("wormskincloak");
            var worm = c.Spawn<Tapeworm>(Gut.TapewormId, 12, 1);
            c.Teleport(13.6f, 1f);
            int hp = c.run.health;
            bool came = false;
            for (int i = 0; i < 180; i++) { yield return new WaitForFixedUpdate(); if (worm != null && !worm.InHole) came = true; }
            c.Expect(worm != null && !came && c.run.health == hp, $"in the wormskin cloak a tapeworm by the player stays down its hole (came out {came}, health {hp} -> {c.run.health})");
            c.run.RemoveUpgrade("wormskincloak");
            for (int i = 0; i < 180 && !came; i++) { yield return new WaitForFixedUpdate(); if (worm != null && !worm.InHole) came = true; }
            c.Expect(came, "out of the cloak, the same tapeworm comes out at the player");
            Clear(); yield return c.Frames(60);
            c.run.health = 20;

            Wear("wormskincloak");
            var sand = c.Spawn<SandWorm>("sandworm", 20, 1);
            c.Teleport(15.5f, 1f);
            hp = c.run.health;
            bool rose = false;
            for (int i = 0; i < 300; i++) { yield return new WaitForFixedUpdate(); if (sand != null && !sand.Buried) rose = true; }
            c.Expect(sand != null && !rose && sand.Shots == 0 && c.run.health == hp, $"in the wormskin cloak a sand worm in sight stays under its mound (rose {rose}, shots {(sand != null ? sand.Shots : -1)})");
            Clear(); yield return c.Frames(10);

            var leech = c.Spawn<Leech>("leech", 8, 8);
            c.Teleport(8.5f, 1f);
            bool dropped = false;
            for (int i = 0; i < 220; i++) { yield return new WaitForFixedUpdate(); if (leech != null && leech.Now != Leech.State.Hang) dropped = true; }
            c.Expect(leech != null && !dropped && c.run.health == hp, $"in the wormskin cloak a leech hanging over the player does not drop ({(leech != null ? leech.Now.ToString() : "none")})");
            c.run.RemoveUpgrade("wormskincloak");
            Clear(); yield return c.Frames(10);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "wyrmgut_pieces.png"));

            // ---- the host charm: blood cells ignore the player
            Wear("hostcharm");
            c.run.health = 20; hp = c.run.health;
            var cell = c.Spawn<BloodCell>(Gut.CellId, 10, 3);
            var mac = c.Spawn<Macrophage>(Gut.MacrophageId, 16, 1);
            c.Teleport(13.5f, 1f);
            Vector2 cell0 = cell != null ? cell.pos : Vector2.zero;
            bool told = false;
            for (int i = 0; i < 240; i++)
            {
                yield return new WaitForFixedUpdate();
                if (cell != null && cell.Now == BloodCell.S.Tell) told = true;
                if (mac != null && mac.Now == Macrophage.S.Tell) told = true;
            }
            float moved = cell != null ? (cell.pos - cell0).magnitude : 0f;
            c.Expect(cell != null && mac != null && !told && moved < 0.5f && c.run.health == hp, $"with the host charm a white blood cell and a macrophage leave the player alone (a tell {told}, the cell drifted {moved:0.0}, health {hp} -> {c.run.health})");
            c.run.RemoveUpgrade("hostcharm");
            bool lashed = false;
            for (int i = 0; i < 300 && !lashed; i++) { yield return new WaitForFixedUpdate(); if (mac != null && mac.Now == Macrophage.S.Tell) lashed = true; }
            c.Expect(lashed, "without the charm the macrophage comes at the player and draws up to lash");
            Clear();
        }

        static IEnumerator ScolexCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(11.5f, 1f);
            var b = c.Spawn<Scolex>("scolex", 15, 1);
            c.Expect(b != null && b.Holes.Count == 3, $"the scolex spawned with three holes ({(b != null ? b.Holes.Count : 0)})");
            if (b == null || b.Holes.Count < 3) yield break;
            b.holdMoves = true;
            float dt = Time.fixedDeltaTime;
            yield return c.Frames(30);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_holes.png"));

            IEnumerator Settle(float px)
            {
                for (int i = 0; i < 600 && b.Now != Scolex.State.Under; i++) yield return new WaitForFixedUpdate();
                foreach (var e in c.world.Entities) if (!e.Dead && e != b && (e is Enemy || e is ScolexTail)) e.Despawn();
                c.Bot(Seq((10, F())));
                c.run.health = Mathf.Max(c.run.health, 8);
                c.Teleport(px, 1f);
                yield return c.Frames(60);
            }
            // a jump timed on her tell: a little before the lash comes
            int jumpIn = -1;
            void JumpOnTell(bool telling, float tell = -1f)
            {
                if (telling && jumpIn == -1) jumpIn = Mathf.Max(1, Mathf.RoundToInt(((tell > 0f ? tell : b.tellTime) - 0.1f) / dt));
                if (jumpIn > 0 && --jumpIn == 0) { c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (10, F()))); jumpIn = -2; }
            }
            int cd = 0;
            bool Strike(Entity target)
            {
                if (--cd > 0) return false;
                var r = target.Bounds;
                float tx = Mathf.Clamp(c.p.pos.x, r.xMin, r.xMax);
                float d = tx - c.p.pos.x;
                if (Mathf.Abs(d) < 0.9f) { cd = 18; c.Bot(Seq((1, F(x: d >= 0 ? 1 : -1, atk: true)), (16, F()))); return true; }
                c.Bot(Seq((1, F(x: d > 0 ? 1 : -1))));
                return false;
            }

            // ---- a jump clears her lash; spent after it, a blow counts and sheds a segment
            {
                yield return Settle(11.5f);
                int h0 = c.run.health, bh = b.health;
                jumpIn = -1;
                b.RiseAt(1);
                bool warned = false, told = false, lashed = false, spent = false, struck = false;
                float segHigh = 0f;
                for (int i = 0; i < 400; i++)
                {
                    yield return new WaitForFixedUpdate();
                    foreach (var e in c.world.Entities)
                        if (e is Proglottid pg && !pg.Dead)
                        {
                            if (segHigh < 3f && pg.pos.y - b.FloorY >= 3f) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_shed.png"));
                            segHigh = Mathf.Max(segHigh, pg.pos.y - b.FloorY);
                        }
                    if (b.Warning) warned = true;
                    if (b.Telling && !told) { told = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_tell.png")); }
                    if (!spent) JumpOnTell(b.Telling);
                    if (b.Lashing) { if (!lashed) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_lash.png")); lashed = true; }
                    if (b.Spent)
                    {
                        if (!spent) { c.Expect(c.run.health == h0, $"a jump timed on her tell clears her lash (health {h0} -> {c.run.health})"); ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_spent.png")); }
                        spent = true;
                        if (Strike(b) && b.health < bh) struck = true;
                        if (b.health < bh) struck = true;
                    }
                    if (spent && b.Now == Scolex.State.Under) break;
                }
                c.Expect(warned && told && lashed, $"a \"!\" over her hole, she rises, rears with her tell and lashes (warned {warned}, told {told}, lashed {lashed})");
                c.Expect(spent && struck && b.ShedCount > 0, $"lying spent after the lash she is struck, and sheds a segment (health {bh} -> {b.health}, shed {b.ShedCount})");
                c.Expect(segHigh > 3f, $"the segment is flung up into the air, where it is seen, not left under her body (up to {segHigh:0.0})");
            }

            // ---- her shed segment is harmless and two blows break it
            {
                Proglottid seg = null;
                foreach (var e in c.world.Entities) if (e is Proglottid pg && !pg.Dead) seg = pg;
                c.Expect(seg != null, "a shed segment crawls on the floor");
                // (the one shed may have caught a stroke meant for her: a whole one for the count)
                if (seg != null) { float sx = seg.pos.x; seg.Despawn(); seg = c.Spawn<Proglottid>("proglottid", Mathf.FloorToInt(sx), 1); yield return c.Frames(5); }
                if (seg != null)
                {
                    // backing off on its "!" is safe; standing still it bites for 1
                    for (int pass = 0; pass < 2; pass++)
                    {
                        c.run.health = 8;
                        int h0 = c.run.health;
                        c.Bot(Seq((10, F())));
                        c.Teleport(seg.pos.x + 0.6f, 1f);
                        bool told = false, bit = false;
                        for (int i = 0; i < 150; i++)
                        {
                            yield return new WaitForFixedUpdate();
                            if (seg.Telling && !told) { told = true; if (pass == 0) c.Bot(Seq((25, F(x: 1)), (1, F()))); }
                            if (seg.Biting) bit = true;
                            if (bit && !seg.Biting) break;
                        }
                        if (pass == 0) c.Expect(told && bit && c.run.health == h0, $"close by it humps up with its \"!\" and bites - backing off on the \"!\" is safe (health {h0} -> {c.run.health})");
                        else c.Expect(bit && h0 - c.run.health == 1, $"standing still by it, its bite costs 1 (health {h0} -> {c.run.health})");
                        yield return c.Frames(90);         // (the player's grace after the bite)
                    }
                    c.p.godMode = true;                     // (two blows to count: its bites would knock the player about between them)
                    seg.health = seg.maxHealth;             // (whole again: the player thrown by its bite may have come down on it)
                    int blows = 0;
                    for (int k = 0; k < 4 && !seg.Dead; k++)
                    {
                        int face = seg.pos.x >= c.p.pos.x ? 1 : -1;
                        c.Teleport(seg.pos.x - face * 0.7f, 1f);
                        int hp = seg.health;
                        c.Bot(Seq((1, F(x: face, atk: true)), (24, F())));
                        yield return c.Frames(25);
                        if (seg.Dead || seg.health < hp) blows++;
                    }
                    c.p.godMode = false;
                    c.Expect(seg.Dead && blows == 2, $"two blows break it ({blows}, dead {seg.Dead}, health {seg.health}, at {seg.pos.x:0.0}, player {c.p.pos.x:0.0})");
                }
            }

            // ---- out of her reach is safe; standing still in reach, her lash hurts (2); her blows do not count before she is spent
            for (int pass = 0; pass < 2; pass++)
            {
                yield return Settle(pass == 0 ? b.Holes[1] - b.lashReach - 0.8f : b.Holes[1] - 1.5f);
                int h0 = c.run.health, bh = b.health;
                b.RiseAt(1);
                bool swung = false;
                for (int i = 0; i < 300 && b.Now != Scolex.State.Spent; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (pass == 1 && b.Telling && !swung) { swung = true; c.Bot(Seq((1, F(x: 1, atk: true)), (16, F()))); }
                }
                if (pass == 0) c.Expect(c.run.health == h0, $"out of her reach her lash is safe (health {h0} -> {c.run.health})");
                else
                {
                    c.Expect(h0 - c.run.health == 2, $"standing in her reach, her lash hurts for 2 (health {h0} -> {c.run.health})");
                    c.Expect(b.health == bh, $"a blow while she rears does not count (health {bh} -> {b.health})");
                }
            }

            // ---- her rise: stepping off the hole on its "!" is safe (and the lash after is jumped); standing on it hurts for 2
            for (int pass = 0; pass < 2; pass++)
            {
                yield return Settle(b.Holes[1]);
                int h0 = c.run.health;
                jumpIn = -1;
                b.RiseAt(1);
                bool stepped = false, rose = false;
                for (int i = 0; i < 300 && b.Now != Scolex.State.Spent; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (pass == 0 && b.Warning && !stepped) { stepped = true; c.Bot(Seq((14, F(x: -1)), (1, F()))); }
                    if (b.Rising) { if (!rose && pass == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_rise.png")); rose = true; }
                    if (pass == 0) JumpOnTell(b.Telling);
                    if (pass == 1 && b.Telling) break;
                }
                if (pass == 0) c.Expect(rose && c.run.health == h0, $"stepping off her hole on its \"!\" clears her rise, and a jump the lash after (health {h0} -> {c.run.health})");
                else c.Expect(rose && h0 - c.run.health == 2, $"standing on her hole, her rise hurts for 2 (health {h0} -> {c.run.health})");
            }

            // ---- a bomb: nothing down her holes, a point when she is out
            {
                yield return Settle(3.5f);
                int bh = b.health;
                b.OnExplosion(new Vector2(b.Holes[1], b.FloorY), 2f, null, 0, 3);
                c.Expect(b.health == bh, $"down her holes a blast does not reach her (health {bh} -> {b.health})");
                b.RiseAt(1);
                for (int i = 0; i < 200 && !b.Telling; i++) yield return new WaitForFixedUpdate();
                b.OnExplosion(new Vector2(b.Holes[1], b.FloorY + 1f), 2f, null, 0, 3);
                c.Expect(b.health == bh - 1, $"out of her hole a blast costs her a point (health {bh} -> {b.health})");
            }

            // ---- wounded: her tail comes up first at another hole and lashes (jumped, then struck lying out), then her head
            {
                yield return Settle(b.Holes[0] + 1.6f);
                b.health = b.maxHealth / 2 - 1;
                int h0 = c.run.health, bh = b.health;
                jumpIn = -1;
                b.RiseAt(1, true);
                var t = b.Tail;
                c.Expect(t != null && t.HoleIndex == 0, $"her tail comes up at the hole by the player ({(t != null ? t.HoleIndex : -1)})");
                bool tailTold = false, tailLashed = false, headToldAfter = false, struckTail = false;
                for (int i = 0; i < 400 && b.Now != Scolex.State.Spent; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (t != null && !t.Dead)
                    {
                        if (t.Telling && !tailTold) { tailTold = true; ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_scolex_tail.png")); }
                        if (!tailLashed) JumpOnTell(t.Telling, t.tellTime);
                        if (t.Lashing) tailLashed = true;
                        if (t.Lying && Strike(t) && b.health < bh) struckTail = true;
                        if (b.health < bh) struckTail = true;
                    }
                    if (b.Telling && tailLashed) headToldAfter = true;
                }
                c.Expect(tailTold && tailLashed && c.run.health == h0, $"her tail rears with its own \"!\" and lashes; a jump clears it (health {h0} -> {c.run.health})");
                c.Expect(struckTail, $"her tail lying out is struck, and that is a blow on her (health {bh} -> {b.health})");
                c.Expect(headToldAfter, "her head rears and lashes after her tail, a beat later");
            }

            // ---- left to her own rounds she is beaten: jump every lash, strike her spent
            {
                yield return Settle(11.5f);
                b.health = 3;
                b.holdMoves = false;
                int h0 = c.run.health;
                jumpIn = -1;
                for (int i = 0; i < 3000 && !b.Dead; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.Warning && Mathf.Abs(c.p.pos.x - b.Holes[b.Hole]) < 1.6f) c.Bot(Seq((10, F(x: c.p.pos.x < 15.5f ? -1 : 1)), (1, F())));
                    if (b.Telling) JumpOnTell(true); else if (jumpIn == -2 && !b.Lashing) jumpIn = -1;
                    if (b.Spent) Strike(b);
                }
                c.Expect(b.Dead, $"left to her own rounds, she is beaten (health lost {h0 - c.run.health})");
            }
            ClearFight(c);
        }

        static IEnumerator WyrmheartCase(Ctx c)
        {
            c.run.health = c.run.maxHealth = 10;
            c.Bot(Seq((10, F())));
            c.Teleport(10.5f, 1f);
            var b = c.Spawn<Wyrmheart>("wyrmheart", 15, 1);
            c.Expect(b != null && b.Valves.Count == 4 && b.health == 20, $"the wyrmheart hangs over the floor with four valves ({(b != null ? b.Valves.Count : 0)}, health {(b != null ? b.health : 0)})");
            if (b == null || b.Valves.Count < 4) yield break;
            b.holdMoves = true;
            float dt = Time.fixedDeltaTime;
            yield return c.Frames(30);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_idle.png"));

            IEnumerator Settle(float px)
            {
                for (int i = 0; i < 600 && b.Now != Wyrmheart.State.Idle; i++) yield return new WaitForFixedUpdate();
                foreach (var e in c.world.Entities) if (!e.Dead && (e is BossShot || e is BloodCell)) e.Despawn();
                c.Bot(Seq((10, F())));
                c.run.health = 10;
                c.Teleport(px, 1f);
                yield return c.Frames(70);
            }
            // jump a wave of its beat coming at the player
            var jumped = new HashSet<BossShot>();
            int waves = 0;
            void JumpWaves()
            {
                foreach (var e in c.world.Entities)
                {
                    if (!(e is BossShot s) || s.Dead || s.displayName != "shockwave" || jumped.Contains(s)) continue;
                    if (Mathf.Sign(c.p.pos.x - s.pos.x) != Mathf.Sign(s.vel.x)) { jumped.Add(s); continue; }
                    // (a faster wave is jumped a little sooner, as a player would)
                    if (Mathf.Abs(s.pos.x - c.p.pos.x) < Mathf.Max(1.5f, Mathf.Abs(s.vel.x) * 0.19f)) { jumped.Add(s); waves++; c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (5, F()))); }
                }
            }
            bool Live<T>() where T : Entity { foreach (var e in c.world.Entities) if (e is T && !e.Dead) return true; return false; }

            // ---- its beat: a jump clears the wave; standing still it hurts for 2
            for (int pass = 0; pass < 2; pass++)
            {
                yield return Settle(10.5f);
                int h0 = c.run.health; waves = 0;
                b.Do(Wyrmheart.Move.Beat);
                bool told = false, sawWave = false;
                for (int i = 0; i < 200; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.Telling && !told) { told = true; if (pass == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_tell.png")); }
                    if (Live<BossShot>()) { if (!sawWave && pass == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_wave.png")); sawWave = true; }
                    if (pass == 0) JumpWaves();
                    if (sawWave && !Live<BossShot>() && b.Now == Wyrmheart.State.Idle) break;
                }
                if (pass == 0) c.Expect(told && waves == 1 && c.run.health == h0, $"it draws in with a \"!\" and beats: a jump clears the wave (waves {waves}, health {h0} -> {c.run.health})");
                else c.Expect(h0 - c.run.health == 2, $"standing still, its wave hurts for 2 (health {h0} -> {c.run.health})");
            }

            // ---- its streams of blood: "!" on the vein that will shoot (either side), then a stream flies across the hall - seen
            // coming, it is crouched under or jumped; standing in its way costs 1
            for (int pass = 0; pass < 3; pass++)
            {
                yield return Settle(10.5f);
                int h0 = c.run.health;
                b.jetPick = pass == 1 ? 1 : 0;
                b.Do(Wyrmheart.Move.Spurt);
                bool shot = false, told = false, acted = false;
                for (int i = 0; i < 300; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.SpurtTelling) told = true;
                    if (b.JetOut) shot = true;
                    if (!acted && pass < 2 && b.StreamComing(c.p.pos.x, pass == 0 ? 3f : 1.8f, out bool _))
                    {
                        acted = true;
                        if (pass == 0) { c.Bot(Seq((Mathf.RoundToInt(0.8f / dt), F(down: true)), (5, F()))); ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_stream_left.png")); }
                        else { c.Bot(Seq((1, F(jp: true, jh: true)), (24, F(jh: true)), (5, F()))); ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_stream_right.png")); }
                    }
                    if (shot && b.Now == Wyrmheart.State.Idle && !b.JetOut) break;
                }
                c.Expect(told && shot, $"a vein swells with a \"!\", then shoots a stream of blood across the hall (told {told}, shot {shot})");
                if (pass == 0) c.Expect(acted && c.run.health == h0, $"seen coming from the left, the stream is crouched under (health {h0} -> {c.run.health})");
                else if (pass == 1) c.Expect(acted && c.run.health == h0, $"seen coming from the right, the stream is jumped (health {h0} -> {c.run.health})");
                else c.Expect(h0 - c.run.health == 1, $"standing in its way costs 1 (health {h0} -> {c.run.health})");
            }
            b.jetPick = -1;

            // ---- its clots: a step into a gap clears them; standing still one lands
            for (int pass = 0; pass < 2; pass++)
            {
                yield return Settle(10.5f);
                int h0 = c.run.health;
                b.Do(Wyrmheart.Move.Clots);
                bool thrown = false;
                for (int i = 0; i < 200; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (!thrown && b.Now == Wyrmheart.State.Clots)
                    {
                        thrown = true;
                        if (pass == 0) c.Bot(Seq((14, F(x: 1)), (60, F())));
                    }
                    if (i == 60 && pass == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_clots.png"));
                    if (thrown && !Live<Clot>() && b.Now == Wyrmheart.State.Idle) break;
                }
                if (pass == 0) c.Expect(thrown && c.run.health == h0, $"a step into a gap between its clots clears them (health {h0} -> {c.run.health})");
                else c.Expect(thrown && h0 - c.run.health == 1, $"standing still, a clot lands for 1 (health {h0} -> {c.run.health})");
            }

            // ---- its draw: it pulls the player in (running against it holds them off), then beats - jumped
            {
                float[] end = new float[2];
                for (int pass = 0; pass < 2; pass++)
                {
                    yield return Settle(6.5f);
                    int h0 = c.run.health; waves = 0;
                    float x0 = c.p.pos.x;
                    b.Do(Wyrmheart.Move.Draw);
                    bool drew = false;
                    for (int i = 0; i < 300; i++)
                    {
                        yield return new WaitForFixedUpdate();
                        if (b.Drawing)
                        {
                            if (!drew && pass == 0) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_draw.png"));
                            drew = true;
                            if (pass == 1) c.Bot(Seq((2, F(x: -1))));
                            end[pass] = c.p.pos.x;
                        }
                        else if (drew) JumpWaves();
                        if (drew && !b.Drawing && !Live<BossShot>() && b.Now == Wyrmheart.State.Idle) break;
                    }
                    if (pass == 0) c.Expect(drew && end[0] - x0 > 2.5f, $"it draws the player towards it (from {x0:0.0} to {end[0]:0.0})");
                    else c.Expect(end[1] < end[0] - 2f && waves >= 1 && c.run.health == h0, $"running against its draw holds the player off ({end[1]:0.0}, still {end[0]:0.0}), and the beat after it is jumped (health {h0} -> {c.run.health})");
                }
            }

            // ---- its pump: two white blood cells
            {
                yield return Settle(4.5f);
                b.Do(Wyrmheart.Move.Pump);
                for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
                int n = c.Count<BloodCell>();
                c.Expect(n == 2, $"it lets two white blood cells loose ({n})");
            }

            // ---- spent: a valve opens and five points on its flap break it
            {
                yield return Settle(10.5f);
                c.p.godMode = true;
                                b.SpendNow(1);
                HeartValve v = null;
                foreach (var x in b.Valves) if (x.Open) v = x;
                c.Expect(v != null, "spent, one of its valves opens");
                yield return c.Frames(10);
                ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_spent.png"));
                int bh = b.health, blows = 0;
                for (int k = 0; k < 10 && v != null && !v.Broken && b.Spent; k++)
                {
                    int face = v.pos.x >= c.p.pos.x ? 1 : -1;
                    c.Teleport(v.pos.x - face * 0.8f, 1f);
                    int hp = b.health;
                    c.Bot(Seq((1, F(x: face, atk: true)), (12, F())));
                    yield return c.Frames(13);
                    if (b.health < hp) blows++;
                }
                c.p.godMode = false;
                c.Expect(v != null && v.Broken && bh - b.health == 5 && blows == 5, $"five blows on its open flap break the valve (blows {blows}, health {bh} -> {b.health}, broken {v != null && v.Broken})");
                if (v != null) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_broken.png"));
            }

            // ---- below a third: it stops in the dark, then three beats running (three jumps), and hangs spent with two valves open
            {
                yield return Settle(10.5f);
                b.health = 6;
                int h0 = c.run.health; waves = 0; jumped.Clear();
                b.Do(Wyrmheart.Move.Flatline);
                bool dark = false, flat = false; int open = 0;
                for (int i = 0; i < 400; i++)
                {
                    yield return new WaitForFixedUpdate();
                    if (b.Flatlining) { flat = true; if (LevelLighting.Instance == null || LevelLighting.Instance.AmbientNow < 0.5f) dark = true; if (i == 20) ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, "boss_wyrmheart_flatline.png")); }
                    JumpWaves();
                    if (b.Spent) { open = 0; foreach (var x in b.Valves) if (x.Open) open++; break; }
                }
                c.Expect(flat && waves == 3 && c.run.health == h0, $"it stops (dark {dark}), then beats three times running - three jumps clear them (waves {waves}, health {h0} -> {c.run.health})");
                c.Expect(open == 2, $"after it, it hangs spent with two valves open ({open})");
            }

            // ---- left to its own moves: striking its open valves beats it
            {
                yield return Settle(10.5f);
                c.p.godMode = true;
                foreach (var x in b.Valves) if (!x.Broken) x.Left = 1;
                b.health = 0; foreach (var x in b.Valves) if (!x.Broken) b.health += x.Left;
                b.holdMoves = false;
                int cd = 0;
                for (int i = 0; i < 6000 && !b.Dead; i++)
                {
                    yield return new WaitForFixedUpdate();
                    HeartValve v = null;
                    foreach (var x in b.Valves) if (x != null && x.Open) v = x;
                    if (v != null && --cd <= 0)
                    {
                        float d = v.pos.x - c.p.pos.x;
                        if (Mathf.Abs(d) < 0.9f) { cd = 14; c.Bot(Seq((1, F(x: d >= 0 ? 1 : -1, atk: true)), (12, F()))); }
                        else c.Bot(Seq((1, F(x: d > 0 ? 1 : -1))));
                    }
                }
                c.p.godMode = false;
                c.Expect(b.Dead, "left to its own moves, striking its open valves beats it");
            }
            LevelLighting.SetAmbientScale(1f);
            ClearFight(c);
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

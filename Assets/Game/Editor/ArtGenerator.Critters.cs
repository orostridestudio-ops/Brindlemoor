using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The creatures that take the plain bat, spider and snake's places in the areas (Docs/NEW_CREATURES.md): the
    /// hanging leech (Drowned Grotto), the flying squirrel and the hedgehog (Briarwood), the stinger bee and the hive
    /// beetle (Waxhive), the mine kobold (Emberdeep). First versions only: every file is the user's from then on.
    /// Creatures face right in the art. (y = 0 is the bottom row.)
    /// </summary>
    public static partial class ArtGenerator
    {
        static readonly Color32 CrOl = C(20, 16, 18),
            LcD = C(34, 52, 34), LcM = C(62, 88, 50), LcL = C(116, 146, 78), LcRed = C(150, 48, 40), LcRedL = C(206, 84, 66), LcRedD = C(98, 28, 30),
            SqFur = C(170, 86, 48), SqFurD = C(112, 52, 30), SqFurL = C(214, 132, 80), SqBelly = C(238, 216, 172), SqSkin = C(196, 120, 80),
            HhSpine = C(104, 80, 58), HhSpineD = C(70, 52, 40), HhTip = C(222, 204, 166), HhFace = C(204, 164, 122), HhFaceD = C(156, 116, 84),
            BeD = C(52, 34, 26), BeBody = C(178, 104, 40), BeBand = C(92, 56, 32), BeGlow = C(255, 220, 120), BeWing = C(214, 232, 255, 170), BeWingL = C(240, 248, 255, 200),
            HbShell = C(48, 36, 30), HbShellL = C(112, 86, 62), HbClaw = C(86, 60, 42), HbClawL = C(140, 104, 72), HbHole = C(70, 40, 16),
            KbSkin = C(142, 142, 130), KbSkinD = C(94, 96, 88), KbEye = C(255, 214, 70), KbCloth = C(84, 72, 96), KbSack = C(152, 120, 78), KbSackD = C(104, 80, 50),
            KbHelm = C(132, 104, 56), KbHelmD = C(88, 66, 34), KbLamp = C(255, 236, 160), KbOre = C(104, 100, 108), KbOreL = C(152, 148, 156), KbOreG = C(236, 180, 70);

        /// <summary>Turns a picture a quarter round to the left: what stood against a wall on its left now stands on
        /// the floor, what pointed right points up.</summary>
        static Px RotateLeft(Px src)
        {
            var p = new Px(src.h, src.w);
            for (int y = 0; y < src.h; y++) for (int x = 0; x < src.w; x++) p.Set(src.h - 1 - y, x, src.Get(x, y));
            return p;
        }

        /// <summary>Turns a picture upside down (a creature hanging from the ceiling).</summary>
        static Px FlipY(Px src)
        {
            var p = new Px(src.w, src.h);
            for (int y = 0; y < src.h; y++) for (int x = 0; x < src.w; x++) p.Set(x, src.h - 1 - y, src.Get(x, y));
            return p;
        }

        // ------------------------------------------------------------------------------------------------ the leech
        /// <summary>The hanging leech (10 x 14): hangs from the top row; 0 / 1 swaying.</summary>
        static Px LeechHangPx(int f)
        {
            var p = new Px(10, 14);
            for (int k = 0; k <= 10; k++)
            {
                float t = k / 10f;
                float x = 5f + (f == 1 ? 1.2f : -0.6f) * t * t;          // the lower end swings
                float r = 1.0f + 0.9f * Mathf.Sin(t * Mathf.PI * 0.9f);
                p.Disc(x, 12.5f - k * 1.0f, r, k % 3 == 1 ? LcM : LcD);
            }
            p.Set(5, 12, LcL); p.Set(5, 9, LcL); p.Set(6, 6, LcL);
            p.Set(f == 1 ? 6 : 5, 3, LcRed);                                   // the red stripe down its belly
            p.Set(f == 1 ? 6 : 4, 2, LcRedL);                                  // its mouth
            p.Outline(CrOl);
            return p;
        }

        /// <summary>The leech crawling (14 x 6): 0 stretched, 1 humped (an inchworm's step); 2 coiled to spring.</summary>
        static Px LeechCrawlPx(int f)
        {
            var p = new Px(14, 7);
            if (f == 2)
            {
                p.Ellipse(7f, 2.6f, 3.4f, 2.4f, LcD);
                p.Ellipse(7f, 3.2f, 2.4f, 1.4f, LcM);
                p.Set(10, 2, LcRedL); p.Set(6, 4, LcL);
            }
            else
            {
                for (int k = 0; k <= 10; k++)
                {
                    float x = 2f + k * (f == 0 ? 1.0f : 0.8f) + (f == 1 ? 1f : 0f);
                    float hump = f == 1 ? Mathf.Sin(k / 10f * Mathf.PI) * 2.2f : 0f;
                    p.Disc(x, 1.4f + hump, 1.2f, k % 3 == 1 ? LcM : LcD);
                }
                p.Set(f == 0 ? 12 : 11, 1, LcRedL);
                p.Set(f == 0 ? 6 : 7, f == 0 ? 2 : 4, LcL);
            }
            p.Outline(CrOl);
            return p;
        }

        /// <summary>The leech on the player (8 x 8): 0 latched (curled, reddening), 1 full (fat, dark red, lying still).</summary>
        static Px LeechBallPx(int f)
        {
            var p = new Px(10, 8);
            if (f == 0)
            {
                p.Ellipse(5f, 3.4f, 3.2f, 2.8f, LcD);
                p.Ellipse(5f, 3.6f, 2.2f, 1.8f, LcRed);
                p.Set(4, 5, LcL); p.Set(6, 2, LcRedL);
            }
            else
            {
                p.Ellipse(5f, 2.8f, 4.2f, 2.6f, LcRedD);
                p.Ellipse(5f, 3.2f, 3.2f, 1.8f, LcRed);
                p.Set(3, 4, LcRedL); p.Set(4, 4, LcRedL); p.Set(8, 2, LcD);
            }
            p.Outline(CrOl);
            return p;
        }

        // ------------------------------------------------------------------------------------------ the flying squirrel
        /// <summary>The flying squirrel (20 x 14 - room in front for the bite), standing: 0 / 1 running, 2 rearing
        /// (the tell), 3 biting (head thrust forward, mouth open).</summary>
        static Px SquirrelPx(int f)
        {
            var p = new Px(20, 14);
            int rise = f == 2 ? 2 : 0, lunge = f == 3 ? 2 : 0, bl = lunge / 2;
            // the tail: a big plume curling up behind
            p.Disc(4.6f, 3.6f, 1.5f, SqFur); p.Disc(3.4f, 5.8f, 1.9f, SqFur); p.Disc(3.6f, 8.4f, 1.8f, SqFurL); p.Disc(5f, 9.8f, 1.1f, SqFurL);
            p.Set(3, 6, SqFurL); p.Set(4, 8, SqFurD);
            // legs
            int a = f == 0 ? 1 : 0, b = f == 1 ? 1 : 0;
            p.Rect(6 + a, 0, 2, 2, SqFurD); p.Rect(10 - b + bl, 0, 2, 2 + rise, SqFurD);
            // body, belly, head (on the bite the head goes forward, the body half as far)
            p.Ellipse(9f + bl, 3.6f + rise * 0.5f, 3.8f, 2.4f + rise * 0.3f, SqFur);
            p.Ellipse(10f + bl, 2.8f + rise * 0.5f, 2.6f, 1.2f, SqBelly);
            p.Disc(13.2f + lunge, 5.8f + rise, 2.4f, SqFur);
            p.Disc(14.2f + lunge, 5.0f + rise, 1.2f, SqBelly);
            p.Set(12 + lunge, 8 + rise, SqFurD); p.Set(12 + lunge, 9 + rise, SqFur);            // the ear
            p.Set(14 + lunge, 6 + rise, CrOl);                                                   // the eye
            if (f == 3)
            {
                // the snout: the upper jaw out front, the lower one dropped open, teeth between
                p.Line(15 + lunge, 6, 16 + lunge, 6, SqFur); p.Set(17 + lunge, 6, CrOl);         // upper jaw, the nose
                p.Set(16 + lunge, 5, C(250, 246, 230));                                          // the upper tooth
                p.Set(15 + lunge, 4, SqFur); p.Set(16 + lunge, 3, SqBelly);                      // the lower jaw, dropped
                p.Set(16 + lunge, 4, C(250, 246, 230));                                          // the lower tooth
            }
            else p.Set(16 + lunge, 5 + rise, CrOl);                                              // the nose
            if (f == 2) { p.Set(15, 4 + rise, SqSkin); p.Set(16, 4 + rise, SqSkin); }            // paws up
            p.Outline(CrOl);
            return p;
        }

        /// <summary>The flying squirrel hanging under the ceiling (its standing picture, upside down).</summary>
        static Px SquirrelHangPx() => FlipY(SquirrelPx(0));

        /// <summary>The flying squirrel gliding (20 x 12): the skin between its legs spread square like a kite, with
        /// a cell of room all round so the outline closes.</summary>
        static Px SquirrelGlidePx()
        {
            var p = new Px(20, 12);
            p.Rect(4, 3, 11, 6, SqFurL);                                         // the spread skin
            for (int x = 4; x < 15; x++) { p.Set(x, 3, SqFur); p.Set(x, 8, SqFur); }
            p.Ellipse(9.5f, 6f, 4f, 2f, SqFur);                                  // the body down the middle
            p.Ellipse(10f, 5.4f, 2.6f, 0.9f, SqBelly);
            p.Set(3, 9, SqFurD); p.Set(15, 9, SqFurD); p.Set(3, 2, SqFurD); p.Set(15, 2, SqFurD);    // the four paws at its corners
            p.Disc(15.6f, 6f, 2f, SqFur); p.Set(15, 8, SqFurD);                  // the head, an ear
            p.Set(16, 7, CrOl); p.Set(17, 6, SqFur); p.Set(18, 6, CrOl);         // the eye, the snout, the nose
            p.Ellipse(2.4f, 6f, 1.6f, 1.2f, SqFur); p.Set(1, 6, SqFurL);         // the tail behind
            p.Outline(CrOl);
            return p;
        }

        // ------------------------------------------------------------------------------------------------ the hedgehog
        /// <summary>The hedgehog (16 x 11): 0 / 1 walking, 2 bristling (the tell), 3 just fired (front spines gone).</summary>
        static Px HedgehogPx(int f)
        {
            var p = new Px(18, 13);
            bool bristle = f >= 2;
            float cx = 8f, cy = 2.2f, rx = bristle ? 6.4f : 5.6f, ry = bristle ? 5.6f : 4.4f;
            // the spines: short strokes out from the body, cream tips
            int n = bristle ? 13 : 9;
            for (int i = 0; i <= n; i++)
            {
                float ang = Mathf.Lerp(0.05f, Mathf.PI * 0.95f, i / (float)n);
                if (f == 3 && ang < 0.9f) continue;                              // the front ones are flying off
                float len = bristle ? 2.6f : 1.4f;
                int x0 = Mathf.RoundToInt(cx + Mathf.Cos(ang) * (rx - 1)), y0 = Mathf.RoundToInt(cy + Mathf.Sin(ang) * (ry - 1));
                int x1 = Mathf.RoundToInt(cx + Mathf.Cos(ang) * (rx + len)), y1 = Mathf.RoundToInt(cy + Mathf.Sin(ang) * (ry + len));
                p.Line(x0, y0, x1, y1, HhSpineD);
                p.Set(x1, y1, HhTip);
            }
            p.Ellipse(cx, cy, rx, ry, HhSpine);
            for (int i = 0; i < 6; i++) p.Set(4 + i * 2, 3 + (i % 2) * 2, HhTip);                // stripes in the coat
            // legs, face
            if (!bristle) { int a = f == 0 ? 1 : 0; p.Rect(5 + a, 0, 2, 1, HhFaceD); p.Rect(10 - a, 0, 2, 1, HhFaceD); }
            p.Ellipse(13.4f, 2.2f, 2.6f, 2f, HhFace);
            p.Line(14, 1, 16, 1, HhFace); p.Set(17, 1, CrOl);                                    // the snout and nose
            p.Set(14, 3, CrOl);                                                                  // the eye
            p.Outline(CrOl);
            return p;
        }

        /// <summary>A hedgehog's spine in flight (7 x 3), pointing right.</summary>
        static Px QuillPx()
        {
            var p = new Px(9, 5) { ox = 1, oy = 1 };            // (room all round for its outline)
            p.Line(0, 1, 4, 1, HhSpineD); p.Set(5, 1, HhTip);
            p.Outline(CrOl);
            return p;
        }

        // ---------------------------------------------------------------------------------------------- the stinger bee
        /// <summary>The stinger bee (16 x 14): 0 / 1 flying (wings), 2 aiming (its tail curled forward, the tip
        /// glowing - the tell), 3 tired (sat on the ground, wings down).</summary>
        static Px StingerBeePx(int f)
        {
            var p = new Px(18, 14);
            int y = f == 3 ? -3 : 0;
            // wings
            if (f == 3) { p.Ellipse(6f, 5f + y + 1, 3.6f, 1.2f, BeWing); }
            else if (f == 1) { p.Ellipse(8f, 11f, 3f, 1.6f, BeWing); p.Ellipse(10f, 10.6f, 2.4f, 1.4f, BeWingL); }
            else { p.Ellipse(7f, 12f, 2.4f, 1.8f, BeWing); p.Ellipse(9.6f, 12f, 2f, 1.8f, BeWingL); }
            if (f == 2)
            {
                // the abdomen bent under the body, its sting forward
                p.Ellipse(8f, 4.2f, 3.6f, 2.4f, BeBody);
                p.Line(6, 3, 6, 5, BeBand); p.Line(9, 2, 9, 5, BeBand);
                p.Line(11, 3, 13, 2, BeD); p.Set(14, 2, BeGlow); p.Set(13, 1, BeGlow);
            }
            else
            {
                p.Ellipse(4.6f, 7f + y, 4f, 2.6f, BeBody);
                p.Line(3, 5 + y, 3, 9 + y, BeBand); p.Line(6, 5 + y, 6, 9 + y, BeBand);
                p.Line(0, 6 + y, 1, 6 + y, BeD);                                                 // the sting
            }
            p.Disc(10f, 8f + y, 2.4f, BeBand);                                                   // thorax
            p.Disc(13.2f, 8.4f + y, 2f, BeD);                                                    // head
            p.Set(14, 9 + y, f == 3 ? BeBand : BeGlow);                                          // the eye (half shut when tired)
            p.Line(13, 10 + y, 15, 12 + y, BeD);                                                 // feeler
            if (f == 3) { p.Rect(8, 0, 1, 2, BeD); p.Rect(11, 0, 1, 2, BeD); }                   // legs on the ground
            else { p.Set(9, 5 + y, BeD); p.Set(11, 5 + y, BeD); }
            p.Outline(CrOl);
            return p;
        }

        /// <summary>A sting in flight (7 x 3), pointing right.</summary>
        static Px StingPx()
        {
            var p = new Px(7, 3);
            p.Line(0, 1, 3, 1, BeD); p.Line(4, 1, 5, 1, BeGlow);
            p.Outline(CrOl);
            return p;
        }

        // ---------------------------------------------------------------------------------------------- the hive beetle
        /// <summary>The hive beetle in its hole (14 x 10): 0 hidden (the hole, two feelers twitching out), 1 the other
        /// twitch, 2 out with its claws raised (the tell), 3 pinching.</summary>
        static Px HiveBeetlePx(int f)
        {
            var p = new Px(14, 10);
            p.Ellipse(0.5f, 5f, 2f, 3.4f, HbHole);                               // the mouth of its hole
            if (f <= 1)
            {
                p.Line(2, 5, 5, f == 0 ? 8 : 7, HbShellL); p.Line(2, 4, 5, f == 0 ? 3 : 2, HbShellL);
                return BeetleFramed(p);
            }
            int reach = f == 3 ? 3 : 0;
            p.Ellipse(3.4f, 5f, 3.8f, 3.4f, HbShell);                            // its shell, half out of the hole
            p.Set(2, 7, HbShellL); p.Set(3, 8, HbShellL); p.Set(4, 7, HbShellL); p.Line(1, 5, 6, 5, CrOl);
            p.Disc(7.4f, 5f, 1.9f, HbShell); p.Set(8, 6, KbEye);                 // head, an eye
            if (f == 2)
            {
                // claws raised and open
                p.Line(8, 7, 10, 9, HbClaw); p.Line(9, 7, 11, 9, HbClaw); p.Line(10, 9, 13, 9, HbClawL); p.Line(11, 9, 12, 7, HbClawL);
                p.Line(8, 3, 10, 1, HbClaw); p.Line(9, 3, 11, 1, HbClaw); p.Line(10, 1, 13, 1, HbClawL); p.Line(11, 1, 12, 3, HbClawL);
            }
            else
            {
                // snapped shut, thrust forward
                p.Line(8, 6, 9 + reach, 6, HbClaw); p.Line(8, 7, 9 + reach, 7, HbClaw); p.Line(8, 4, 9 + reach, 4, HbClaw); p.Line(8, 3, 9 + reach, 3, HbClaw);
                p.Line(10 + reach, 6, 10 + reach, 4, HbClawL); p.Set(11 + reach > 13 ? 13 : 11 + reach, 5, HbClawL);
            }
            return BeetleFramed(p);
        }

        /// <summary>The beetle with a cell of room round it (the claws reach the edges of its 14 x 10), then outlined:
        /// no edge cuts its outline once it is turned to stand on the floor.</summary>
        static Px BeetleFramed(Px src)
        {
            var p = new Px(src.w + 1, src.h + 2);
            for (int y = 0; y < src.h; y++) for (int x = 0; x < src.w; x++) p.Set(x, y + 1, src.Get(x, y));
            p.Outline(CrOl);
            return p;
        }

        // --------------------------------------------------------------------------------------------- the mine kobold
        /// <summary>The kobold standing (14 x 16) - drawn upright, hung upside down by KoboldPx: 0 / 1 holding on,
        /// 2 an ore lump raised behind its head (the tell), 3 throwing, 4 digging ore out of the rock.</summary>
        static Px KoboldUprightPx(int f)
        {
            var p = new Px(14, 16);
            // legs, feet (the feet hold the ceiling once it is turned over)
            p.Rect(5, 0, 1, 3, KbSkinD); p.Rect(8, 0, 1, 3, KbSkinD); p.Rect(4, 0, 2, 1, KbSkinD); p.Rect(8, 0, 2, 1, KbSkinD);
            // the sack on its back, the body
            p.Ellipse(3.4f, 6f, 2.4f, 2.6f, KbSack); p.Set(3, 7, KbSackD); p.Set(2, 5, KbSackD);
            p.Rect(5, 3, 4, 5, KbCloth);
            // the head: ash grey, long ears out to the sides, yellow eyes
            p.Disc(7f, 10f, 2.6f, KbSkin);
            p.Line(3, 11, 4, 10, KbSkin); p.Line(10, 10, 12, 12, KbSkin); p.Set(12, 12, KbSkinD);
            p.Set(8, 10, KbEye); p.Set(6, 10, KbEye);
            p.Set(9, 8, KbSkinD);
            // the helmet, too big, the lamp on its front
            p.Ellipse(7f, 12.6f, 3.6f, 1.6f, KbHelm); p.Line(3, 12, 11, 12, KbHelmD);
            p.Rect(9, 13, 2, 2, KbLamp);
            // arms
            switch (f)
            {
                case 2: p.Line(5, 7, 4, 12, KbSkin); p.Disc(4f, 13.4f, 1.4f, KbOre); p.Set(4, 14, KbOreG); break;     // the lump raised
                case 3: p.Line(9, 7, 12, 8, KbSkin); p.Set(13, 8, KbSkinD); break;                                    // flung forward
                case 4: p.Line(9, 6, 12, 7, KbSkin); p.Line(9, 5, 12, 4, KbSkin); p.Set(13, 6, KbOreL); break;        // both hands at the rock
                default: p.Line(9, 6, 10, 4 + f, KbSkin); p.Line(5, 6, 4, 4 + (1 - f), KbSkin); break;
            }
            p.Outline(CrOl);
            return p;
        }

        /// <summary>The kobold as it is seen: hanging under the ceiling, upside down.</summary>
        static Px KoboldPx(int f) => FlipY(KoboldUprightPx(f));

        /// <summary>A lump of ore (7 x 6): grey rock, a fleck or two of gold.</summary>
        static Px OreLumpPx()
        {
            var p = new Px(9, 8) { ox = 1, oy = 1 };            // (room all round for its outline)
            p.Ellipse(3.2f, 2.6f, 2.6f, 2.2f, KbOre);
            p.Set(2, 3, KbOreL); p.Set(3, 4, KbOreL); p.Set(4, 2, KbOreG); p.Set(2, 1, KbOreG);
            p.Outline(CrOl);
            return p;
        }

        // ---------------------------------------------------------------------------------------------- the clockwork bat
        static readonly Color32 GbBrass = C(186, 146, 70), GbBrassD = C(122, 90, 40), GbBrassL = C(236, 204, 120),
            GbIron = C(116, 122, 132), GbIronD = C(72, 76, 86), GbEye = C(255, 84, 60), GbEyeOff = C(96, 40, 36), GbOl = C(22, 18, 20);

        /// <summary>The clockwork bat of the Gearworks (20 x 18, as a bat): 0 / 1 flying (iron wing plates on brass
        /// struts), 2 hanging folded. A brass body with rivets, a key turning in its back, red lamp eyes.</summary>
        static Px GearBatPx(int f)
        {
            var p = new Px(18, 18);
            if (f < 2)
            {
                int wy = f == 0 ? 8 : 4;
                // wings: iron plates, a brass strut along the top edge
                p.Rect(1, wy, 6, 2, GbIron); p.Rect(0, wy + (f == 0 ? 2 : -1), 3, 2, GbIron);
                p.Rect(11, wy, 6, 2, GbIron); p.Rect(15, wy + (f == 0 ? 2 : -1), 3, 2, GbIron);
                p.Line(1, wy + 1, 6, wy + 1, GbBrassD); p.Line(11, wy + 1, 16, wy + 1, GbBrassD);
                p.Set(3, wy, GbIronD); p.Set(14, wy, GbIronD);                                     // rivets
                p.Ellipse(9, 6.5f, 2.8f, 3.2f, GbBrass);
                p.Set(8, 8, GbBrassL); p.Set(9, 9, GbBrassL);                                     // shine on the brass
                p.Line(7, 5, 11, 5, GbBrassD);                                                    // a seam
                p.Set(7, 10, GbIron); p.Set(11, 10, GbIron);                                      // ears: iron
                p.Set(9, 11, GbIronD); p.Set(9, 12, GbIronD); p.Set(8, 12, GbIron); p.Set(10, 12, GbIron);   // the winding key
                p.Set(8, 7, GbEye); p.Set(10, 7, GbEye);
                p.Set(9, 4, C(230, 230, 230));                                                    // a tooth
            }
            else
            {
                p.Ellipse(9, 9f, 2.6f, 4f, GbBrass);
                p.Rect(6, 7, 1, 5, GbIron); p.Rect(12, 7, 1, 5, GbIron);
                p.Set(8, 15, GbIronD); p.Set(10, 15, GbIronD); p.Set(8, 14, GbBrassD); p.Set(10, 14, GbBrassD);
                p.Line(7, 10, 11, 10, GbBrassD); p.Set(8, 11, GbBrassL);
                p.Set(7, 5, GbIron); p.Set(11, 5, GbIron);
                p.Set(8, 7, GbEye); p.Set(10, 7, GbEye);
            }
            p = WiderBy2(p);                           // (as the bat: room at the sides for the outline)
            p.Outline(GbOl);
            return p;
        }

        /// <summary>What is left of a clockwork bat (16 x 16, an item): the dented body on its side, wings bent;
        /// 0 still, 1 / 2 its eye blinking and sparks at the seam (about to go off).</summary>
        static Px GearWreckPx(int f)
        {
            var p = new Px(16, 16);
            p.Line(1, 1, 5, 3, GbIron); p.Line(1, 2, 5, 4, GbIron); p.Set(2, 1, GbIronD);         // a bent wing
            p.Line(11, 4, 15, 2, GbIron); p.Line(11, 3, 14, 1, GbIron);                          // the other
            p.Ellipse(8f, 3.4f, 3.6f, 2.8f, GbBrass);
            p.Line(5, 3, 11, 3, GbBrassD); p.Set(6, 5, GbBrassL); p.Set(7, 5, GbBrassL);
            p.Set(9, 1, GbBrassD); p.Set(10, 2, GbIronD);                                        // a dent
            p.Set(8, 6, GbIronD); p.Set(8, 7, GbIronD); p.Set(7, 7, GbIron); p.Set(9, 7, GbIron);  // the key, bent up
            p.Set(10, 4, f == 0 ? GbEyeOff : GbEye);
            if (f == 1) { p.Set(5, 6, C(255, 230, 120)); p.Set(4, 7, C(255, 190, 70)); }
            if (f == 2) { p.Set(11, 6, C(255, 230, 120)); p.Set(12, 7, C(255, 190, 70)); p.Set(10, 4, C(255, 200, 180)); }
            p.Outline(GbOl);
            return p;
        }

        // --------------------------------------------------------------------------------------------------- the bell snail
        static readonly Color32 BsBody = C(176, 172, 184), BsBodyD = C(120, 116, 132), BsShell = C(150, 128, 228, 235), BsShellL = C(214, 200, 255, 240),
            BsShellD = C(92, 74, 170, 235), BsGlow = C(250, 244, 255), BsOl = C(30, 22, 46);

        /// <summary>The bell snail standing (16 x 12, drawn upright: it hangs from the roof turned over): 0 / 1
        /// creeping, 2 ringing (the bell lit, shaken a pixel, sound lines), 3 resting (the bell dim).</summary>
        static Px BellSnailUprightPx(int f)
        {
            var p = new Px(16, 12);
            int sx = f == 2 ? 1 : 0;
            // the foot along the ground, the head and its two feelers out front
            p.Rect(2, 0, 11, 2, BsBody); p.Rect(3, 0, 9, 1, BsBodyD);
            if (f == 1) p.Set(1, 0, BsBody); else p.Set(13, 0, BsBody);
            p.Rect(11, 1, 3, 3, BsBody);
            p.Line(12, 4, 12, 6, BsBodyD); p.Line(14, 4, 15, 6, BsBodyD); p.Set(12, 7, BsBody); p.Set(15, 7, BsBody);
            p.Set(13, 2, BsOl);                                                       // the eye
            // the bell: a crystal dome with a flared rim and a knob on top
            Color32 shell = f == 3 ? BsShellD : BsShell, shine = f == 2 ? BsGlow : (f == 3 ? BsShell : BsShellL);
            p.Ellipse(6.5f + sx, 5.6f, 3.6f, 3.8f, shell);
            p.Rect(2 + sx, 2, 10, 1, shell);                                          // the rim
            p.Set(6 + sx, 9, shell); p.Set(7 + sx, 9, shell); p.Set(6 + sx, 10, shell);   // the knob
            p.Line(5 + sx, 4, 5 + sx, 7, shine); p.Set(6 + sx, 8, shine);              // light in the crystal
            if (f == 2) { p.Set(8 + sx, 5, BsGlow); p.Set(7 + sx, 6, BsGlow); }
            p.Outline(BsOl);
            if (f == 2) { p.Set(0, 6, BsShellL); p.Set(0, 8, BsShellL); p.Set(1, 10, BsShellL); }   // sound lines (outside the outline)
            return p;
        }

        /// <summary>The bell snail hanging from the roof (its standing picture upside down).</summary>
        static Px BellSnailPx(int f) => FlipY(BellSnailUprightPx(f));

        /// <summary>The bell snail's note (96 x 96 = its reach of 3 cells each way, white - tinted in the game): 0 the
        /// warning, a dashed ring at the edge of its reach with small bell-ticks; 1 a wave of sound, a solid ring
        /// with a soft inner edge (it is drawn growing out from the snail, three in a row).</summary>
        static Px SoundRingPx(int f)
        {
            var p = new Px(96, 96);
            Color32 w = C(255, 255, 255), soft = C(255, 255, 255, 110);
            for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++)
                {
                    float dx = x + 0.5f - 48f, dy = y + 0.5f - 48f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (f == 0)
                    {
                        // dashes: 16 of them round the ring, a tick pointing in at every second one
                        float a = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) * 16f;
                        bool on = (a % 1f) < 0.55f;
                        if (on && r > 45.5f && r <= 47.5f) p.Set(x, y, w);
                        else if (on && ((int)a % 2 == 0) && (a % 1f) > 0.2f && (a % 1f) < 0.35f && r > 42f && r <= 45.5f) p.Set(x, y, soft);
                    }
                    else
                    {
                        if (r > 44.5f && r <= 47.5f) p.Set(x, y, w);
                        else if (r > 41.5f && r <= 44.5f) p.Set(x, y, soft);
                    }
                }
            return p;
        }

        /// <summary>The Truth Lens's mark over a mimic (9 x 7): a small open eye, its iris red - "this one is looking
        /// back".</summary>
        static Px TruthMarkPx()
        {
            var p = new Px(9, 7);
            Color32 white = C(250, 244, 236), red = C(230, 40, 40), dark = C(120, 10, 16), ol = C(30, 12, 16);
            p.Rect(2, 2, 5, 3, white); p.Set(1, 3, white); p.Set(7, 3, white);        // the almond of the eye
            p.Rect(3, 2, 3, 3, red); p.Set(4, 3, dark);                               // the iris, the pupil
            p.Set(3, 4, C(255, 160, 150));                                            // a glint
            p.Outline(ol);
            return p;
        }

        // ------------------------------------------------------------------------------------------- the walrus hunter
        static readonly Color32 WaSkin = C(150, 110, 92), WaSkinD = C(108, 76, 64), WaFur = C(232, 236, 240), WaFurD = C(176, 186, 198),
            WaParka = C(70, 98, 132), WaParkaD = C(48, 66, 92), WaTusk = C(246, 236, 206), WaMous = C(214, 206, 196), WaBone = C(222, 210, 178),
            WaBoot = C(74, 56, 44), WaOl = C(26, 20, 24);

        /// <summary>The walrus hunter (18 x 18 drawn, 20 x 20 with its outline, facing right): a stout walrus on two feet in a blue parka with a white fur
        /// hood, a bushy moustache, two long tusks, a bone blowpipe. 0 / 1 standing (breathing), 2 aiming (the pipe
        /// up at its lips, cheeks puffed), 3 blowing (cheeks in, a puff at the pipe's end).</summary>
        static Px WalrusPx(int f)
        {
            var p = new Px(18, 18);
            int br = f == 1 ? 1 : 0;
            // boots, the parka (a round body), the fur trim along its hem
            p.Rect(5, 0, 3, 2, WaBoot); p.Rect(10, 0, 3, 2, WaBoot);
            p.Ellipse(9f, 5.5f, 5.2f, 4.6f + br * 0.3f, WaParka);
            p.Line(5, 6, 6, 3, WaParkaD); p.Line(4, 2, 14, 2, WaFur);
            p.Rect(13, 4, 2, 3, WaParkaD);                                            // an arm, front
            // the hood: white fur round the face
            p.Disc(10f, 12f + br * 0.2f, 4.6f, WaFur);
            p.Disc(10.5f, 11.6f, 3.4f, WaSkin);                                       // the face
            p.Set(9, 14, WaFurD); p.Set(12, 15, WaFurD); p.Set(7, 13, WaFurD);
            p.Set(11, 13, WaOl); p.Set(13, 13, WaOl);                                 // the eyes
            p.Set(11, 14, WaSkinD); p.Set(13, 14, WaSkinD);                           // heavy brows
            int puff = f == 2 ? 1 : 0;
            // the moustache: a bushy pad over the tusks (puffed out when it aims)
            p.Ellipse(12.2f, 10.8f, 2.4f + puff * 0.6f, 1.3f + puff * 0.3f, WaMous);
            p.Set(11, 10, WaFurD); p.Set(13, 10, WaFurD);
            // the tusks
            p.Line(11, 9, 11, 6, WaTusk); p.Line(13, 9, 13, 6, WaTusk);
            // the blowpipe: down in its hand, or up at its lips
            if (f >= 2)
            {
                p.Line(14, 11, 17, 11, WaBone); p.Set(14, 12, WaBone);
                if (f == 3) { p.Set(17, 12, WaFur); p.Set(17, 10, WaFur); }
            }
            else p.Line(15, 2, 15, 7, WaBone);
            var q = Padded(p, 1);                                                     // a free pixel round it, so the outline is whole
            q.Outline(WaOl);
            return q;
        }

        /// <summary>An ice dart in flight (8 x 3, 10 x 5 outlined), pointing right: a bone shaft, an ice point, a tuft.</summary>
        static Px IceDartPx()
        {
            var p = new Px(8, 3);
            p.Line(1, 1, 5, 1, WaBone); p.Set(6, 1, C(200, 236, 255)); p.Set(7, 1, C(240, 252, 255));
            p.Set(0, 0, WaFur); p.Set(0, 2, WaFur); p.Set(1, 0, WaFurD); p.Set(1, 2, WaFurD);
            var q = Padded(p, 1);
            q.Outline(WaOl);
            return q;
        }

        // ------------------------------------------------------------------------------------------- the temple cat
        static readonly Color32 CatSt = C(104, 108, 128), CatStL = C(140, 146, 166), CatStD = C(72, 76, 94), CatGold = C(236, 194, 72),
            CatGoldD = C(178, 134, 44), CatEyeDull = C(196, 160, 70), CatEyeLit = C(150, 255, 130), CatMouth = C(40, 20, 28), CatOl = C(22, 20, 28);

        /// <summary>The temple cat statue (20 x 18 drawn, 22 x 20 outlined, facing right), dark basalt with a gold collar
        /// and a gold earring. 0 seated, a statue (dull gold eyes), 1 / 2 prowling low (eyes lit green), 3 the meow (mouth
        /// open, eyes blazing, back arched - the tell), 4 the pounce, stretched out.</summary>
        static Px TempleCatPx(int f)
        {
            var p = new Px(20, 18);
            void Head(float hx, float hy, bool lit, bool open)
            {
                p.Disc(hx, hy, 2.9f, CatSt);
                p.Ellipse(hx + 2f, hy - 1f, 1.6f, 1.2f, CatSt);                      // the muzzle
                // tall pointed ears
                int ex = (int)hx - 2, ey = (int)(hy + 2f);
                p.Rect(ex, ey, 2, 2, CatSt); p.Set(ex, ey + 2, CatSt); p.Set(ex + 1, ey + 1, CatStD);
                p.Rect(ex + 3, ey, 2, 2, CatSt); p.Set(ex + 4, ey + 2, CatSt); p.Set(ex + 4, ey + 1, CatStD);
                p.Set((int)hx - 1, (int)hy + 1, CatStL); p.Set((int)hx, (int)hy + 2, CatStL);
                var eye = lit ? CatEyeLit : CatEyeDull;
                p.Set((int)hx + 1, (int)hy, eye); if (lit) p.Set((int)hx + 2, (int)hy, eye);
                p.Set((int)(hx + 3.5f), (int)(hy - 1f), CatStD);                    // the nose
                if (open) { p.Set((int)hx + 2, (int)hy - 2, CatMouth); p.Set((int)hx + 3, (int)hy - 2, CatMouth); p.Set((int)hx + 3, (int)hy - 3, CatMouth); }
                p.Set((int)hx - 2, (int)hy - 1, CatGold);                             // the earring
            }
            switch (f)
            {
                case 0:
                    // seated upright like a temple idol, tail curled round its feet
                    p.Ellipse(8f, 4f, 4.2f, 4f, CatSt); p.Ellipse(7f, 5f, 2.4f, 2.4f, CatStL);
                    p.Rect(10, 1, 4, 9, CatSt); p.Rect(10, 1, 1, 8, CatStL);
                    p.Rect(11, 0, 2, 4, CatSt); p.Rect(13, 0, 2, 4, CatStD);             // the forelegs
                    p.Line(4, 0, 12, 0, CatStD); p.Set(13, 1, CatStD);                    // the tail round the feet
                    p.Line(10, 9, 14, 9, CatGold); p.Set(12, 8, CatGoldD);              // the collar, a pendant
                    Head(12.5f, 12.5f, false, false);
                    break;
                case 1:
                case 2:
                    // prowling low, head forward, legs stepping
                    int a = f == 1 ? 0 : 1;
                    p.Ellipse(9f, 4.6f, 6.4f, 2.6f, CatSt); p.Ellipse(9f, 5.8f, 5.4f, 1f, CatStL);
                    p.Line(3, 5, 0, 9 - a, CatStD); p.Set(0, 10 - a, CatStD);           // the tail up behind
                    p.Rect(4 + a, 0, 2, 3, CatStD); p.Rect(6 - a, 0, 2, 3, CatSt);
                    p.Rect(12 - a, 0, 2, 3, CatStD); p.Rect(14 + a, 0, 2, 3, CatSt);
                    p.Line(14, 5, 15, 6, CatGold);
                    Head(16f, 7f, true, false);
                    break;
                case 3:
                    // the meow: back arched high, mouth open, eyes blazing
                    p.Ellipse(9f, 6.6f, 5.6f, 3.6f, CatSt); p.Ellipse(9f, 9f, 3.6f, 1.2f, CatStL);       // the back arched up
                    p.Line(3, 7, 1, 12, CatStD); p.Line(1, 12, 2, 14, CatStD);          // the tail stiff up
                    p.Rect(4, 0, 2, 4, CatStD); p.Rect(6, 0, 2, 4, CatSt);
                    p.Rect(12, 0, 2, 4, CatStD); p.Rect(14, 0, 2, 4, CatSt);
                    p.Line(14, 6, 15, 7, CatGold);
                    Head(16f, 9f, true, true);
                    break;
                default:
                    // the pounce: stretched out, forepaws reaching
                    p.Ellipse(9f, 8f, 7f, 2.4f, CatSt); p.Ellipse(9f, 9.2f, 6f, 0.9f, CatStL);
                    p.Line(3, 8, 0, 11, CatStD);                                         // the tail streaming
                    p.Line(4, 6, 1, 3, CatStD); p.Line(5, 6, 2, 3, CatSt);              // hind legs pushing off
                    p.Line(14, 8, 19, 8, CatSt); p.Line(14, 7, 19, 7, CatStD);          // forepaws reaching out ahead
                    p.Set(19, 9, CatSt);
                    p.Line(13, 9, 14, 10, CatGold);
                    Head(14.5f, 12f, true, true);
                    break;
            }
            var q = Padded(p, 1);
            q.Outline(CatOl);
            return q;
        }

        // ------------------------------------------------------------------------------- the jellycap and the spore ant
        static readonly Color32 JcCap = C(70, 190, 170), JcCapL = C(150, 240, 220), JcCapD = C(40, 120, 120), JcSpot = C(220, 255, 240),
            JcTen = C(120, 230, 210), JcTenD = C(60, 150, 150), JcHot = C(235, 255, 250), JcOl = C(16, 24, 34);

        /// <summary>The jellycap (16 x 14 drawn, 18 x 16 outlined): a glowing mushroom cap, its tendrils trailing under it.
        /// 0 / 1 drifting (the tendrils sway), 2 blazing (the tell: cap and tendrils near white), 3 lashing (the cap drawn in,
        /// the tendrils straight down - the lash pictures carry on below).</summary>
        static Px JellyCapPx(int f)
        {
            var p = new Px(16, 14);
            bool hot = f == 2;
            Color32 cap = hot ? JcCapL : JcCap, capL = hot ? JcHot : JcCapL, ten = hot ? JcHot : JcTen;
            float w = f == 3 ? 5.6f : 7f, h = f == 3 ? 4.2f : 3.6f;
            // the dome
            p.Ellipse(8f, 9f, w, h, cap);
            p.Rect(1 + (f == 3 ? 1 : 0), 7, 14 - (f == 3 ? 2 : 0), 2, cap);
            p.Ellipse(7f, 10.5f, w * 0.55f, h * 0.45f, capL);
            p.Line(2 + (f == 3 ? 1 : 0), 7, 13 - (f == 3 ? 1 : 0), 7, JcCapD);                     // the rim
            p.Set(5, 11, JcSpot); p.Set(10, 11, JcSpot); p.Set(8, 12, JcSpot); p.Set(12, 9, JcSpot);
            // the tendrils
            int[] xs = { 4, 7, 9, 12 };
            for (int i = 0; i < xs.Length; i++)
            {
                for (int y = 6; y >= 0; y--)
                {
                    int sway = f == 3 ? 0 : (int)System.Math.Round(System.Math.Sin((6 - y) * 0.8 + i * 1.3 + f * 2.2) * 0.8);
                    if (f != 3 && y < 2 + (i % 2)) break;                                                // short while it drifts
                    p.Set(xs[i] + sway, y, y % 2 == 0 ? ten : (hot ? JcHot : JcTenD));
                }
            }
            var q = Padded(p, 1);
            q.Outline(JcOl);
            return q;
        }

        /// <summary>One cell of the jellycap's lash (5 x 16, hung from its top): a single bright beam, tiled down its
        /// length.</summary>
        static Px JellyLashPx()
        {
            var p = new Px(5, 16);
            for (int y = 0; y < 16; y++)
            {
                p.Set(1, y, (y / 2) % 2 == 0 ? JcHot : JcTen);
                p.Set(2, y, JcHot);
                p.Set(3, y, (y / 2) % 2 == 1 ? JcHot : JcTen);
            }
            p.Set(0, 3, JcTen); p.Set(4, 9, JcTen); p.Set(0, 13, JcTen);
            return p;
        }

        static readonly Color32 AntB = C(104, 56, 46), AntD = C(66, 34, 32), AntL = C(150, 88, 66), AntStalk = C(226, 216, 186),
            AntKnob = C(140, 255, 200), AntKnobD = C(70, 180, 150), AntEye = C(250, 230, 120), AntOl = C(20, 14, 20);

        /// <summary>The spore ant (18 x 14 drawn, 20 x 16 outlined, facing right): head, thorax, a fat abdomen, six legs,
        /// a pale fungal stalk out of its back with a glowing knob. 0 / 1 staggering, 2 doubled up (the tell: head down,
        /// abdomen high), 3 lunging, jaws open.</summary>
        static Px SporeAntPx(int f)
        {
            var p = new Px(18, 14);
            int a = f == 1 ? 1 : 0;
            float ax = 4.5f, ay = f == 2 ? 6.5f : 4.5f, tx = 9.5f, ty = 4f, hx = f == 2 ? 13.5f : f == 3 ? 15f : 14f, hy = f == 2 ? 2.8f : 4.6f;
            // legs (three pairs, the far ones darker)
            for (int i = 0; i < 3; i++)
            {
                int lx = 7 + i * 2 + (f == 3 ? 1 : 0), step = (i + a) % 2 == 0 ? 1 : -1;
                p.Line(lx, 3, lx - 1 + step, 0, AntD);
                p.Line(lx + 1, 3, lx + 2 - step, 0, AntB);
            }
            p.Ellipse(ax, ay, 3.6f, 2.8f, AntB); p.Ellipse(ax - 0.5f, ay + 1f, 2f, 1.2f, AntL);   // the abdomen
            p.Ellipse(tx, ty, 2.4f, 1.6f, AntB); p.Set((int)tx, (int)ty + 1, AntL);                  // the thorax
            p.Disc(hx, hy, 2f, AntB); p.Set((int)hx, (int)hy + 1, AntL);                             // the head
            p.Set((int)hx + 1, (int)hy, AntEye);
            // the jaws
            if (f == 3) { p.Line((int)hx + 1, (int)hy + 1, 17, (int)hy + 2, AntD); p.Set(17, (int)hy + 1, AntD); p.Line((int)hx + 1, (int)hy - 1, 17, (int)hy - 3, AntD); p.Set(17, (int)hy - 2, AntD); }
            else p.Line((int)hx + 2, (int)hy - 1, (int)hx + 3, (int)hy - 2, AntD);
            // antennae, drooping
            p.Line((int)hx, (int)hy + 2, (int)hx + 2, (int)hy + 4, AntD);
            // the fungus: a pale stalk out of its back, a glowing knob
            int sx = (int)tx, sy = (int)ty + 2;
            p.Line(sx, sy, sx - 1, sy + 3, AntStalk); p.Set(sx - 1, sy + 4, AntStalk);
            p.Ellipse(sx - 1f, sy + 5.2f, 2.8f, 1.5f, AntKnob); p.Line(sx - 3, sy + 4, sx + 1, sy + 4, AntKnobD);   // a little glowing cap
            p.Set(sx - 2, sy + 6, C(220, 255, 240));
            // pale fungus breaking through the abdomen
            p.Set((int)ax - 1, (int)ay + 1, AntStalk); p.Set((int)ax + 1, (int)ay + 2, AntStalk); p.Set((int)ax - 2, (int)ay - 1, AntKnobD);
            var q = Padded(p, 1);
            q.Outline(AntOl);
            return q;
        }

        // ------------------------------------------------------------- Sunfall: the mountain goat, the wall lizard, the marmot
        static readonly Color32 GtFur = C(236, 228, 210), GtFurD = C(196, 184, 160), GtFurL = C(252, 248, 238), GtHorn = C(128, 116, 104),
            GtHornD = C(92, 82, 74), GtHoof = C(58, 48, 44), GtEye = C(40, 30, 24), GtNose = C(150, 110, 100), GtOl = C(30, 24, 22);

        /// <summary>The mountain goat (20 x 16 drawn, 22 x 18 outlined, facing right): a shaggy cream goat, a beard, curled
        /// grey horns. 0 / 1 walking, 2 pawing with its horns down (the tell), 3 charging, stretched out, horns first.</summary>
        static Px GoatPx(int f)
        {
            var p = new Px(22, 16);
            int a = f == 1 ? 1 : 0;
            bool down = f >= 2;
            // legs
            if (f == 3) { p.Line(4, 4, 1, 1, GtFurD); p.Line(6, 4, 4, 0, GtFur); p.Line(13, 4, 16, 1, GtFurD); p.Line(14, 4, 17, 2, GtFur); p.Set(1, 0, GtHoof); p.Set(4, 0, GtHoof); p.Set(16, 0, GtHoof); p.Set(17, 1, GtHoof); }
            else
            {
                p.Rect(4 + a, 1, 2, 4, GtFurD); p.Rect(6 - a, 1, 2, 4, GtFur);
                p.Rect(12 - a, 1, 2, 4, GtFurD); p.Rect(f == 2 ? 15 : 14 + a, f == 2 ? 2 : 1, 2, 4, GtFur);
                p.Rect(4 + a, 0, 2, 1, GtHoof); p.Rect(6 - a, 0, 2, 1, GtHoof); p.Rect(12 - a, 0, 2, 1, GtHoof); p.Rect(f == 2 ? 15 : 14 + a, f == 2 ? 1 : 0, 2, 1, GtHoof);
            }
            // the body: shaggy, a fringe hanging under it
            p.Ellipse(9.5f, 7f, 7f, 3.2f, GtFur); p.Ellipse(9f, 8.4f, 5.6f, 1.4f, GtFurL);
            for (int x = 4; x <= 14; x += 2) p.Set(x, 4, GtFurD);
            p.Set(2, 8, GtFurD); p.Set(2, 9, GtFur);                                    // the tail, a tuft
            // the head: up while it walks, low and forward on the tell and the charge
            float hx = down ? 18f : 16.5f, hy = down ? 5.5f : 11f;
            p.Line(14, 8, (int)hx - 1, (int)hy, GtFur); p.Line(14, 9, (int)hx - 1, (int)hy + 1, GtFur); p.Line(15, 8, (int)hx, (int)hy, GtFurD);   // the neck
            p.Ellipse(hx, hy, 2.5f, 2.1f, GtFurL);
            p.Ellipse(hx + 2f, hy - 0.7f, 1.5f, 1.2f, GtFur);                           // the muzzle
            p.Set((int)(hx + 2.5f), (int)(hy - 0.5f), GtNose);
            p.Set((int)hx, (int)hy + 1, GtEye);
            p.Line((int)hx + 1, (int)hy - 2, (int)hx + 1, (int)hy - 4 + (down ? 1 : 0), GtFurD);  // the beard
            // the horns, curled back (forward when it lowers its head)
            if (down) { p.Line((int)hx - 1, (int)hy + 2, (int)hx + 2, (int)hy + 4, GtHorn); p.Line((int)hx + 2, (int)hy + 4, 21, (int)hy + 2, GtHornD); p.Line((int)hx, (int)hy + 2, (int)hx + 2, (int)hy + 3, GtHornD); }
            else { p.Line((int)hx - 1, (int)hy + 2, (int)hx - 3, (int)hy + 4, GtHorn); p.Line((int)hx - 3, (int)hy + 4, (int)hx - 4, (int)hy + 2, GtHornD); p.Set((int)hx, (int)hy + 2, GtHornD); }
            var q = Padded(p, 1);
            q.Outline(GtOl);
            return q;
        }

        static readonly Color32 LzB = C(110, 150, 70), LzD = C(70, 104, 50), LzL = C(170, 200, 110), LzBelly = C(220, 214, 150),
            LzFrill = C(230, 70, 50), LzFrillL = C(255, 170, 90), LzEye = C(250, 220, 80), LzOl = C(22, 30, 18);

        /// <summary>The wall lizard (18 x 7 drawn, 20 x 9 outlined), drawn on the ground facing right, belly down (the game
        /// turns it onto walls and roofs): 0 / 1 crawling, 2 its red throat frill fanned out, mouth open (the tell),
        /// 3 springing, legs out.</summary>
        static Px WallLizardPx(int f)
        {
            var p = new Px(18, 7);
            int a = f == 1 ? 1 : 0;
            // the tail, long and tapering
            p.Line(0, 2, 5, 2, LzD); p.Line(2, 3, 6, 3, LzB);
            // the body, the head
            p.Ellipse(9f, 3f, 3.6f, 1.6f, LzB); p.Line(7, 4, 11, 4, LzL); p.Line(7, 2, 11, 2, LzBelly);
            p.Ellipse(14f, 3.2f, 2.2f, 1.4f, LzB); p.Set(16, 3, LzB); p.Set(14, 4, LzEye); p.Set(15, 4, LzOl);
            // legs
            if (f == 3) { p.Line(7, 2, 5, 0, LzD); p.Line(11, 2, 13, 0, LzD); p.Line(7, 4, 5, 6, LzB); p.Line(11, 4, 13, 6, LzB); }
            else { p.Line(7, 1, 6 + a * 2, 0, LzD); p.Line(11, 1, 12 - a * 2, 0, LzD); }
            if (f == 2)
            {
                // the frill fanned out round the throat, the mouth open
                p.Ellipse(12.5f, 3f, 1.4f, 3f, LzFrill); p.Set(12, 3, LzFrillL); p.Set(12, 1, LzFrillL); p.Set(12, 5, LzFrillL);
                p.Ellipse(14.5f, 3.4f, 1.8f, 1.2f, LzB); p.Set(15, 4, LzEye);
                p.Set(16, 2, LzOl); p.Set(17, 3, LzFrill);
            }
            var q = Padded(p, 1);
            q.Outline(LzOl);
            return q;
        }

        static readonly Color32 MmB = C(150, 104, 62), MmD = C(108, 72, 44), MmL = C(196, 150, 100), MmBelly = C(232, 206, 160),
            MmNose = C(60, 40, 36), MmTooth = C(250, 248, 236), MmOl = C(28, 20, 16);

        /// <summary>The marmot (12 x 14 drawn, 14 x 16 outlined, facing right), stood up on its hind legs: 0 / 1 standing
        /// (breathing), 2 whistling - paws at its mouth, cheeks round (the tell), 3 biting, leaning in.</summary>
        static Px MarmotPx(int f)
        {
            var p = new Px(12, 14);
            int br = f == 1 ? 1 : 0;
            bool lean = f == 3;
            float bx = lean ? 6.5f : 5.5f, by = 5f;
            p.Rect(3, 0, 2, 2, MmD); p.Rect(6, 0, 2, 2, MmD);                             // hind feet
            p.Line(1, 1, 2, 4, MmD);                                                    // the tail
            p.Ellipse(bx, by, 3.6f + br * 0.2f, 4.6f, MmB); p.Ellipse(bx + 0.8f, by - 0.3f, 2f, 3.4f, MmBelly);
            float hx = lean ? 8.5f : 6.5f, hy = lean ? 9.5f : 10.5f;
            p.Disc(hx, hy, 2.6f, MmB); p.Ellipse(hx + 1.6f, hy - 0.8f, 1.4f, 1.2f, MmL);
            p.Set((int)hx - 1, (int)hy + 2, MmD); p.Set((int)hx + 1, (int)hy + 2, MmD);   // the ears
            p.Set((int)hx + 1, (int)hy + 1, MmOl);                                      // the eye
            p.Set((int)(hx + 2.8f), (int)hy - 1, MmNose);
            if (f == 2)
            {
                // cheeks round, mouth a small "o", both paws up at it
                p.Disc(hx + 1.6f, hy - 1f, 1.7f, MmL); p.Set((int)hx + 3, (int)hy - 1, MmOl); p.Set((int)hx + 3, (int)hy - 2, MmOl);
                p.Line((int)bx + 1, (int)by + 2, (int)hx + 2, (int)hy - 3, MmD); p.Line((int)bx + 2, (int)by + 1, (int)hx + 3, (int)hy - 3, MmD);
                p.Set(11, (int)hy + 1, MmTooth); p.Set(11, (int)hy + 3, MmTooth);       // the shrill note
            }
            else if (lean) { p.Set((int)hx + 2, (int)hy - 2, MmTooth); p.Set((int)hx + 3, (int)hy - 2, MmOl); p.Line((int)bx + 2, (int)by + 1, 11, (int)by + 2, MmD); }
            else p.Line((int)bx + 2, (int)by + 2, (int)bx + 3, (int)by + 1, MmD);        // paws folded
            var q = Padded(p, 1);
            q.Outline(MmOl);
            return q;
        }

        // ------------------------------------------------------------------------------------------- the moss turtle
        static readonly Color32 TtShell = C(120, 96, 62), TtShellD = C(84, 64, 42), TtShellL = C(160, 130, 84), TtMoss = C(96, 170, 70),
            TtMossL = C(150, 210, 100), TtSkin = C(128, 150, 96), TtSkinD = C(90, 110, 66), TtEye = C(20, 20, 16), TtBelly = C(206, 196, 140),
            TtOl = C(22, 24, 16);

        /// <summary>The shell with moss on it (shared by the turtle and its pulled-in shell): a dome 13 wide, its rim on
        /// row y0.</summary>
        static void TurtleShellOn(Px p, int x0, int y0)
        {
            for (int y = 0; y <= 5; y++)
            {
                float hw = 6.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - (y / 5.6f) * (y / 5.6f)));
                for (int x = 0; x <= 12; x++) if (Mathf.Abs(x - 6f) <= hw) p.Set(x0 + x, y0 + y, TtShell);
            }
            p.Rect(x0, y0, 13, 1, TtShellD);                                                    // the rim
            p.Line(x0 + 4, y0 + 1, x0 + 4, y0 + 3, TtShellD); p.Line(x0 + 8, y0 + 1, x0 + 8, y0 + 3, TtShellD);
            p.Line(x0 + 2, y0 + 3, x0 + 10, y0 + 3, TtShellD);
            p.Set(x0 + 2, y0 + 2, TtShellL); p.Set(x0 + 6, y0 + 2, TtShellL); p.Set(x0 + 10, y0 + 2, TtShellL); p.Set(x0 + 6, y0 + 4, TtShellL);
            // moss over the top, a couple of tufts
            for (int x = x0 + 3; x <= x0 + 9; x++) p.Set(x, y0 + 5, TtMoss);
            p.Set(x0 + 2, y0 + 4, TtMoss); p.Set(x0 + 10, y0 + 4, TtMoss); p.Set(x0 + 5, y0 + 5, TtMossL); p.Set(x0 + 8, y0 + 5, TtMossL);
            p.Set(x0 + 4, y0 + 6, TtMoss); p.Set(x0 + 7, y0 + 6, TtMossL); p.Set(x0 + 8, y0 + 6, TtMoss);
        }

        /// <summary>The moss turtle (19 x 10 drawn, 21 x 12 outlined, facing right): 0 / 1 plodding, 2 its head drawn back
        /// to the shell (the tell), 3 the neck shot out, jaws open.</summary>
        static Px MossTurtlePx(int f)
        {
            var p = new Px(19, 10);
            int a = f == 1 ? 1 : 0;
            TurtleShellOn(p, 1, 2);
            // legs and a stub of a tail under the rim
            p.Rect(2 + a, 0, 2, 2, TtSkinD); p.Rect(5 - a, 0, 2, 2, TtSkin);
            p.Rect(8 + a, 0, 2, 2, TtSkinD); p.Rect(11 - a, 0, 2, 2, TtSkin);
            p.Set(0, 2, TtSkinD);
            // the head: out on its neck, drawn back, or shot forward
            int hx = f == 2 ? 14 : f == 3 ? 17 : 16, hy = f == 3 ? 3 : 4;
            if (f != 2) { p.Line(13, 3, hx - 1, hy, TtSkin); p.Line(13, 2, hx - 1, hy - 1, TtSkinD); }   // the neck
            p.Disc(hx, hy + 0.5f, 1.8f, TtSkin); p.Set(hx - 1, hy, TtSkinD);
            p.Set(hx + 1, hy + 1, TtEye);
            if (f == 3) { p.Set(hx + 2, hy, TtOl); p.Set(hx + 2, hy - 1, TtSkin); }               // the jaws open
            var q = Padded(p, 1);
            q.Outline(TtOl);
            return q;
        }

        /// <summary>The pulled-in shell (13 x 7 drawn, 15 x 9 outlined): shut, or with its eyes peeking out of the front
        /// and its feet showing (it is about to come out).</summary>
        static Px TurtleShellPx(bool peek)
        {
            var p = new Px(13, 7);
            TurtleShellOn(p, 0, 0);
            if (peek) { p.Set(11, 1, TtSkin); p.Set(12, 1, TtSkin); p.Set(12, 2, TtEye); p.Set(11, 2, TtSkin); }
            var q = Padded(p, 1);
            q.Outline(TtOl);
            return q;
        }

        // ------------------------------------------------------------------------------------------------------- saving
        static void CritterArt(Vector2 pv)
        {
            for (int f = 0; f < 2; f++) Save(LeechHangPx(f), $"Sprites/Enemies/leech_hang_{f}", new Vector2(0.5f, 1f - 0.5f / (14f / 16f)));      // (its top at the roof: body 0.5 tall)
            for (int f = 0; f < 3; f++) Save(LeechCrawlPx(f), $"Sprites/Enemies/leech_crawl_{f}", pv);
            for (int f = 0; f < 2; f++) Save(LeechBallPx(f), $"Sprites/Enemies/leech_ball_{f}", pv);
            for (int f = 0; f < 4; f++) Save(SquirrelPx(f), $"Sprites/Enemies/squirrel_{f}", new Vector2(9f / 20f, pv.y));   // (the body where it stood when 18 wide)
            Save(SquirrelHangPx(), "Sprites/Enemies/squirrel_hang", new Vector2(9f / 20f, 1f - 0.55f / (14f / 16f)));
            Save(SquirrelGlidePx(), "Sprites/Enemies/squirrel_glide", pv);
            for (int f = 0; f < 4; f++) Save(HedgehogPx(f), $"Sprites/Enemies/hedgehog_{f}", pv);
            Save(QuillPx(), "Sprites/Enemies/quill", PCenter);
            for (int f = 0; f < 4; f++) Save(StingerBeePx(f), $"Sprites/Enemies/stingerbee_{f}", pv);
            Save(StingPx(), "Sprites/Enemies/sting", PCenter);
            for (int f = 0; f < 4; f++) Save(RotateLeft(HiveBeetlePx(f)), $"Sprites/Enemies/hivebeetle_{f}", pv);          // (its hole in the floor, claws up)
            for (int f = 0; f < 5; f++) Save(KoboldPx(f), $"Sprites/Enemies/kobold_{f}", new Vector2(0.5f, 0.1f));          // (its feet at the roof: body 0.9 tall)
            Save(OreLumpPx(), "Sprites/Items/orelump", PCenter);
            for (int f = 0; f < 3; f++) Save(GearBatPx(f), $"Sprites/Enemies/gearbat_{f}", new Vector2(0.5f, 1f / 18f));     // (as the bat)
            for (int f = 0; f < 3; f++) Save(GearWreckPx(f), $"Sprites/Items/gearwreck_{f}", new Vector2(0.5f, 1f / 16f));  // (as an item)
            Save(SoundRingPx(0), "Center/soundwarn", PCenter);
            Save(TruthMarkPx(), "Center/truthmark", PCenter);
            for (int f = 0; f < 4; f++) { var w = WalrusPx(f); Save(w, $"Sprites/Enemies/walrus_{f}", PBottom(w, 1)); }
            Save(IceDartPx(), "Sprites/Enemies/icedart", PCenter);
            for (int f = 0; f < 5; f++) { var w = TempleCatPx(f); Save(w, $"Sprites/Enemies/templecat_{f}", PBottom(w, 1)); }
            for (int f = 0; f < 4; f++) { var w = JellyCapPx(f); Save(w, $"Sprites/Enemies/jellycap_{f}", PBottom(w, 1)); }
            Save(JellyLashPx(), "Center/jellylash", new Vector2(0.5f, 1f));          // (with the effects: no shading on its edges, which would show as a seam between cells)
            for (int f = 0; f < 4; f++) { var w = SporeAntPx(f); Save(w, $"Sprites/Enemies/sporeant_{f}", PBottom(w, 1)); }
            for (int f = 0; f < 4; f++) { var w = GoatPx(f); Save(w, $"Sprites/Enemies/goat_{f}", PBottom(w, 1)); }
            for (int f = 0; f < 4; f++) { var w = WallLizardPx(f); Save(w, $"Sprites/Enemies/walllizard_{f}", PBottom(w, 1)); }
            for (int f = 0; f < 4; f++) { var w = MarmotPx(f); Save(w, $"Sprites/Enemies/marmot_{f}", PBottom(w, 1)); }
            for (int f = 0; f < 4; f++) { var w = MossTurtlePx(f); Save(w, $"Sprites/Enemies/mossturtle_{f}", PBottom(w, 1)); }
            for (int f = 0; f < 2; f++) { var w = TurtleShellPx(f == 1); Save(w, $"Sprites/Enemies/turtleshell_{f}", PBottom(w, 1)); }
            Save(SoundRingPx(1), "Center/soundwave", PCenter);
            for (int f = 0; f < 4; f++) Save(BellSnailPx(f), $"Sprites/Enemies/bellsnail_{f}", new Vector2(0.5f, 1f - 0.6f / (12f / 16f)));   // (its foot at the roof: body 0.6 tall)
        }

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewCritters -previewOut dir.</summary>
        public static void PreviewCritters()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/CritterPreview";
            System.IO.Directory.CreateDirectory(dir);
            string P(string n) => System.IO.Path.Combine(dir, n + ".png");
            for (int f = 0; f < 2; f++) AutoShade(LeechHangPx(f)).Save(P($"a_leech_hang_{f}"));
            for (int f = 0; f < 3; f++) AutoShade(LeechCrawlPx(f)).Save(P($"a_leech_crawl_{f}"));
            for (int f = 0; f < 2; f++) AutoShade(LeechBallPx(f)).Save(P($"a_leech_ball_{f}"));
            AutoShade(SquirrelHangPx()).Save(P("b_squirrel_hang"));
            AutoShade(SquirrelGlidePx()).Save(P("b_squirrel_glide"));
            for (int f = 0; f < 4; f++) AutoShade(SquirrelPx(f)).Save(P($"b_squirrel_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(HedgehogPx(f)).Save(P($"c_hedgehog_{f}"));
            QuillPx().Save(P("c_quill"));
            for (int f = 0; f < 4; f++) AutoShade(StingerBeePx(f)).Save(P($"d_stingerbee_{f}"));
            StingPx().Save(P("d_sting"));
            for (int f = 0; f < 4; f++) AutoShade(RotateLeft(HiveBeetlePx(f))).Save(P($"e_hivebeetle_{f}"));
            for (int f = 0; f < 5; f++) AutoShade(KoboldPx(f)).Save(P($"f_kobold_{f}"));
            OreLumpPx().Save(P("f_orelump"));
            for (int f = 0; f < 3; f++) AutoShade(GearBatPx(f)).Save(P($"g_gearbat_{f}"));
            for (int f = 0; f < 3; f++) AutoShade(GearWreckPx(f)).Save(P($"g_gearwreck_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(BellSnailPx(f)).Save(P($"h_bellsnail_{f}"));
            for (int f = 0; f < 2; f++) SoundRingPx(f).Save(P($"h_soundring_{f}"));
            TruthMarkPx().Save(P("i_truthmark"));
            for (int f = 0; f < 4; f++) AutoShade(WalrusPx(f)).Save(P($"j_walrus_{f}"));
            IceDartPx().Save(P("j_icedart"));
            for (int f = 0; f < 5; f++) AutoShade(TempleCatPx(f)).Save(P($"k_templecat_{f}"));
            for (int f = 0; f < 4; f++) JellyCapPx(f).Save(P($"l_jellycap_{f}"));
            JellyLashPx().Save(P("l_jellylash"));
            for (int f = 0; f < 4; f++) AutoShade(SporeAntPx(f)).Save(P($"l_sporeant_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(GoatPx(f)).Save(P($"m_goat_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(WallLizardPx(f)).Save(P($"m_walllizard_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(MarmotPx(f)).Save(P($"m_marmot_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(MossTurtlePx(f)).Save(P($"n_mossturtle_{f}"));
            for (int f = 0; f < 2; f++) AutoShade(TurtleShellPx(f == 1)).Save(P($"n_turtleshell_{f}"));
            UnityEditor.EditorApplication.Exit(0);
        }
    }
}

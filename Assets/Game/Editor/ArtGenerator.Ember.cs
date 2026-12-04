using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Emberdeep made over, a working mine: the timber prop and the loose roof it holds, the gas pocket, the mine torch,
    /// the ore cart on its wooden rail and the buffer at its end, the winch lift (deck, wheel, rope), the tripwire charge,
    /// the Miner and the mine rat, and the Miner's Pick a shop sells for the place. First versions only: every file is the
    /// user's from then on. Creatures face right in the art. (y = 0 is the bottom row.)
    /// </summary>
    public static partial class ArtGenerator
    {
        static readonly Color32 MnOl = C(22, 14, 16),
            MnWood = C(150, 98, 58), MnWoodD = C(96, 58, 34), MnWoodL = C(198, 142, 86), MnWoodDeep = C(62, 36, 24),
            MnIron = C(82, 78, 86), MnIronD = C(52, 48, 56), MnIronL = C(140, 136, 146),
            MnRock = C(96, 74, 80), MnRockD = C(64, 46, 54), MnRockL = C(138, 112, 112),
            MnGas = C(176, 196, 84), MnGasD = C(110, 130, 52), MnGasL = C(228, 240, 150),
            MnFlame = C(255, 150, 50), MnFlameL = C(255, 230, 140), MnFlameD = C(214, 72, 34),
            MnOre = C(110, 120, 150), MnOreL = C(170, 190, 220), MnGold = C(240, 196, 70),
            MnRope = C(186, 156, 104), MnRopeD = C(128, 100, 62),
            MnRed = C(196, 54, 44), MnRedL = C(240, 104, 80), MnRedD = C(128, 32, 30),
            MnSkin = C(220, 164, 128), MnSkinD = C(170, 112, 88), MnCloth = C(78, 92, 128), MnClothD = C(52, 60, 90),
            MnHelm = C(222, 176, 64), MnHelmD = C(156, 116, 40), MnHelmL = C(255, 226, 130), MnLamp = C(255, 246, 190),
            MnFur = C(122, 106, 100), MnFurD = C(84, 70, 70), MnFurL = C(164, 148, 140), MnPink = C(232, 150, 150);

        /// <summary>One cell of a timber prop (16 x 16): a squared post, grain down it, an iron band. 0 whole, 1 split
        /// (struck once: a crack down it and splinters).</summary>
        static Px TimberPostPx(int f)
        {
            var p = new Px(16, 16);
            p.Rect(5, 0, 6, 16, MnWood); p.Rect(5, 0, 1, 16, MnWoodL); p.Rect(10, 0, 1, 16, MnWoodD);
            for (int y = 0; y < 16; y++) if (N(7, y, 33) > 0.55f) p.Set(7, y, MnWoodD);
            for (int y = 0; y < 16; y++) if (N(9, y, 34) > 0.6f) p.Set(9, y, Lerp(MnWood, MnWoodD, 0.5f));
            p.Rect(5, 5, 6, 2, MnIronD); p.Rect(5, 6, 6, 1, MnIron); p.Set(6, 6, MnIronL); p.Set(9, 5, MnIronL);
            if (f == 1)
            {
                int x = 8;
                for (int y = 15; y >= 1; y--) { p.Set(x, y, MnWoodDeep); if (N(x, y, 35) > 0.6f) x = Mathf.Clamp(x + (N(y, x, 36) > 0.5f ? 1 : -1), 6, 9); }
                p.Set(4, 11, MnWoodL); p.Set(3, 12, MnWoodL); p.Set(11, 9, MnWoodL); p.Set(12, 10, MnWoodL);
            }
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The cap of a timber prop (32 x 10): a cross beam under the roof, a wedge each side. Sits on the
        /// top post cell.</summary>
        static Px TimberCapPx()
        {
            var p = new Px(32, 10);
            p.Rect(1, 4, 30, 5, MnWood); p.Rect(1, 8, 30, 1, MnWoodL); p.Rect(1, 4, 30, 1, MnWoodD);
            for (int x = 2; x < 30; x++) if (N(x, 6, 37) > 0.7f) p.Set(x, 6, MnWoodD);
            p.Rect(12, 0, 8, 4, MnWood); p.Rect(12, 0, 1, 4, MnWoodL); p.Rect(19, 0, 1, 4, MnWoodD);    // the joint
            p.Line(10, 0, 12, 3, MnWoodD); p.Line(21, 0, 19, 3, MnWoodD);                               // braces
            foreach (int nx in new[] { 4, 27 }) { p.Set(nx, 6, MnIronL); p.Set(nx, 5, MnIronD); }       // nails
            p.Outline(MnOl);
            return p;
        }

        /// <summary>Loose roof rock (16 x 16): stone cracked into hanging lumps, dark gaps between, grit at its foot.
        /// 0 still, 1 shaking (a pixel lower, dust falling).</summary>
        static Px LooseRockPx(int f)
        {
            var p = new Px(16, 16);
            p.Rect(0, 0, 16, 16, MnRockD);
            // lumps
            var lumps = new (float x, float y, float r)[] { (3.5f, 12.5f, 4.2f), (11f, 13f, 4.5f), (7.5f, 7f, 4.4f), (2.5f, 4f, 3.2f), (13f, 5.5f, 3.6f), (8f, 1.8f, 2.6f) };
            int dy = f == 1 ? -1 : 0;
            foreach (var l in lumps)
            {
                p.Disc(l.x, l.y + dy, l.r, MnRock);
                p.Disc(l.x - 0.8f, l.y + 0.9f + dy, l.r * 0.55f, MnRockL);
            }
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) if (N(x, y, 41) > 0.92f) p.Set(x, y, MnRockD);
            // cracks
            p.Line(0, 9, 6, 10, C(30, 20, 26)); p.Line(6, 10, 9, 15, C(30, 20, 26)); p.Line(6, 10, 15, 9, C(30, 20, 26)); p.Line(10, 9, 9, 3, C(30, 20, 26));
            if (f == 1) { p.Set(4, 0, MnRockL); p.Set(11, 0, MnRockL); p.Set(7, 0, MnRock); }
            return p;
        }

        /// <summary>A lump of falling roof rock (12 x 12), four turns of it.</summary>
        static Px FallRockPx(int f)
        {
            var p = new Px(12, 12);
            float a = f * Mathf.PI / 2f;
            Vector2 R(float x, float y) { float s = Mathf.Sin(a), c = Mathf.Cos(a); x -= 6f; y -= 6f; return new Vector2(x * c - y * s + 6f, x * s + y * c + 6f); }
            var o = R(5.5f, 5.5f); p.Disc(o.x, o.y, 4.6f, MnRock);
            var o2 = R(8f, 7.5f); p.Disc(o2.x, o2.y, 2.6f, MnRock);
            var hl = R(4.5f, 7f); p.Disc(hl.x, hl.y, 2f, MnRockL);
            var cr = R(7f, 4f); p.Set((int)cr.x, (int)cr.y, MnRockD); p.Set((int)cr.x + 1, (int)cr.y, MnRockD);
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The gas pocket (16 x 16): a swollen yellow-green blister in the rock, veins over it, a little
        /// wisp leaking. 0-2 its slow swell, 3 lit (hissing white-hot at the seam).</summary>
        static Px GasPocketPx(int f)
        {
            var p = new Px(16, 16);
            float s = f == 1 ? 0.4f : f == 2 ? 0.8f : f == 3 ? 1f : 0f;
            // the dark seam in the rock it swells out of
            p.Ellipse(8f, 5f, 7f, 3.2f, C(40, 26, 30));
            // three blisters, the big one in front
            var bl = new (float x, float y, float r)[] { (4.6f, 7.2f, 3.2f), (11.6f, 7.6f, 3f), (8f, 6.6f, 4.6f) };
            foreach (var b in bl)
            {
                float r = b.r + s * (b.r / 4.6f);
                p.Disc(b.x, b.y, r, MnGasD);
                p.Disc(b.x - 0.3f, b.y + 0.4f, r - 0.9f, MnGas);
                p.Disc(b.x - r * 0.35f, b.y + r * 0.4f, Mathf.Max(0.8f, r * 0.28f), MnGasL);
            }
            p.Set(6, 9, C(250, 255, 220));
            // the rock lip round its foot
            p.Rect(1, 0, 14, 3, MnRockD); p.Rect(2, 2, 12, 1, MnRock); p.Set(4, 2, MnRockL); p.Set(11, 2, MnRockL);
            if (f == 3)
            {
                // lit: the seam burns white-hot
                for (int x = 3; x < 13; x++) p.Set(x, 3, x % 3 == 0 ? C(255, 255, 230) : MnFlameL);
                p.Set(2, 4, MnFlame); p.Set(13, 4, MnFlame); p.Set(5, 4, MnFlameD); p.Set(10, 4, MnFlameD);
            }
            else
            {
                // a wisp leaking from the top
                int ty = 12 + (int)(s * 1.5f);
                p.Set(8 + (f % 2), ty, C(210, 230, 140, 170)); p.Set(9, ty + 1, C(210, 230, 140, 120)); p.Set(8, ty + 2, C(210, 230, 140, 70));
            }
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The mine torch as an item (16 x 16): a short wooden haft, a head of pitch-soaked rag bound with wire.
        /// The flame is drawn by the game over its head (the wall torch's flame).</summary>
        static Px MineTorchPx()
        {
            var p = ItemCanvas();
            // a straight haft
            p.Rect(7, 1, 1, 8, MnWood); p.Rect(8, 1, 1, 8, MnWoodD);
            p.Set(7, 2, MnWoodL); p.Set(7, 5, MnWoodL);
            // the head of rag wound round it
            for (int y = 8; y < 11; y++) for (int x = 6; x < 10; x++) p.Set(x, y, (x + y) % 2 == 1 ? C(84, 60, 46) : C(110, 80, 58));
            for (int x = 6; x < 10; x++) p.Set(x, 9, C(60, 40, 32));
            // its flame, inside the edge so it keeps its outline
            p.Set(6, 11, MnFlameD); p.Set(7, 11, MnFlame); p.Set(8, 11, MnFlame); p.Set(9, 11, MnFlameD);
            p.Set(6, 12, MnFlame); p.Set(7, 12, MnFlameL); p.Set(8, 12, MnFlameL); p.Set(9, 12, MnFlame);
            p.Set(7, 13, MnFlameL); p.Set(8, 13, C(255, 255, 220)); p.Set(8, 14, MnFlame); p.Set(7, 14, MnFlameD);
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The ore cart (24 x 16, a cell and a half): a deep wooden tub on iron straps, heaped with ore and a
        /// glint of gold, two small iron wheels. A tool to push, nothing to ride.</summary>
        static Px OreCartPx()
        {
            var p = new Px(24, 16);
            // wheels
            foreach (float wx in new[] { 6f, 18f }) { p.Disc(wx, 2.5f, 2.6f, MnIronD); p.Disc(wx, 2.5f, 1.4f, MnIron); p.Set((int)wx, 2, MnIronL); }
            // the tub: wider at the top
            for (int y = 4; y < 12; y++) { int inset = (11 - y) / 3; p.Rect(1 + inset, y, 22 - inset * 2, 1, MnWood); }
            for (int y = 4; y < 12; y++) { int inset = (11 - y) / 3; p.Set(1 + inset, y, MnWoodL); p.Set(22 - inset, y, MnWoodD); }
            p.Rect(2, 7, 20, 1, MnWoodD); p.Rect(1, 11, 22, 1, MnWoodL);
            // iron straps
            foreach (int sx in new[] { 5, 18 }) { p.Rect(sx, 4, 2, 8, MnIronD); p.Set(sx, 10, MnIronL); p.Set(sx, 6, MnIronL); }
            p.Rect(0, 11, 24, 1, MnIron);
            // the heap of ore
            p.Ellipse(12f, 12.5f, 9.5f, 3f, MnOre);
            p.Disc(7f, 13.5f, 2f, MnOreL); p.Disc(15f, 14f, 1.8f, MnOre); p.Disc(16f, 14.2f, 1f, MnOreL);
            p.Set(11, 14, MnGold); p.Set(12, 14, C(255, 236, 150)); p.Set(19, 13, MnGold);
            p.Outline(MnOl);
            return p;
        }

        /// <summary>One cell of the mine rail (16 x 3): two iron rails on a wooden sleeper - plainer and browner than the
        /// works' rail.</summary>
        static Px MineRailPx()
        {
            var p = new Px(16, 3);
            p.Rect(0, 0, 16, 1, MnWoodDeep);
            p.Rect(1, 0, 4, 1, MnWoodD); p.Rect(9, 0, 4, 1, MnWoodD);
            p.Rect(0, 1, 16, 1, MnIronD); p.Rect(0, 2, 16, 1, MnIron);
            p.Set(4, 2, MnIronL); p.Set(12, 2, MnIronL);
            return p;
        }

        /// <summary>The buffer at a rail's end (16 x 16): a heavy timber block on two posts, a red-white board on its face.</summary>
        static Px RailBufferPx()
        {
            var p = new Px(16, 16);
            p.Rect(2, 0, 3, 9, MnWoodD); p.Rect(11, 0, 3, 9, MnWoodD); p.Rect(2, 0, 1, 9, MnWood); p.Rect(11, 0, 1, 9, MnWood);
            p.Rect(1, 8, 14, 5, MnWood); p.Rect(1, 12, 14, 1, MnWoodL); p.Rect(1, 8, 14, 1, MnWoodD);
            for (int x = 2; x < 14; x++) p.Set(x, 10, ((x / 2) % 2 == 0) ? MnRed : C(230, 220, 200));
            for (int x = 2; x < 14; x++) p.Set(x, 11, ((x / 2) % 2 == 0) ? MnRedD : C(190, 180, 160));
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The winch lift's deck (48 x 8, three cells): planks on two cross beams, an iron rail round its edge,
        /// a ring at each end for the ropes.</summary>
        static Px LiftDeckPx()
        {
            var p = new Px(48, 8);
            p.Rect(0, 3, 48, 4, MnWood); p.Rect(0, 6, 48, 1, MnWoodL); p.Rect(0, 3, 48, 1, MnWoodD);
            for (int x = 7; x < 48; x += 8) p.Rect(x, 3, 1, 3, MnWoodD);
            p.Rect(4, 0, 3, 3, MnWoodD); p.Rect(41, 0, 3, 3, MnWoodD);                                     // beams under it
            p.Rect(0, 7, 48, 1, MnIron); p.Set(1, 7, MnIronL); p.Set(46, 7, MnIronL);
            p.Disc(2.5f, 6f, 1.2f, MnIronL); p.Disc(45.5f, 6f, 1.2f, MnIronL);                              // rope rings
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The winch (16 x 16): a spoked wooden wheel on an iron axle, rope wound round its drum, a handle.
        /// 0-1 two turns of it (it turns while the lift travels).</summary>
        static Px WinchPx(int f)
        {
            var p = new Px(16, 16);
            p.Rect(2, 0, 12, 2, MnIronD); p.Rect(3, 1, 10, 1, MnIron);                    // foot
            p.Rect(3, 2, 2, 6, MnIronD); p.Rect(11, 2, 2, 6, MnIronD);                    // stand
            p.Disc(8f, 9f, 6.5f, MnWoodD); p.Disc(8f, 9f, 5.5f, Clear);
            float a0 = f * Mathf.PI / 8f;
            for (int k = 0; k < 4; k++)
            {
                float a = a0 + k * Mathf.PI / 2f;
                p.Line(8, 9, 8 + Mathf.RoundToInt(Mathf.Cos(a) * 5.5f), 9 + Mathf.RoundToInt(Mathf.Sin(a) * 5.5f), MnWood);
            }
            // the rim over the spokes
            for (int k = 0; k < 40; k++) { float a = k * Mathf.PI / 20f; p.Set(8 + Mathf.RoundToInt(Mathf.Cos(a) * 6f), 9 + Mathf.RoundToInt(Mathf.Sin(a) * 6f), MnWood); }
            p.Disc(8f, 9f, 2.4f, MnRope); p.Set(7, 10, C(226, 200, 150)); p.Set(9, 8, MnRopeD);         // the drum of rope
            p.Disc(8f, 9f, 0.9f, MnIronL);
            float ha = a0 + Mathf.PI / 4f;
            int hx = 8 + Mathf.RoundToInt(Mathf.Cos(ha) * 6f), hy = 9 + Mathf.RoundToInt(Mathf.Sin(ha) * 6f);
            p.Set(hx, hy, MnIronL);
            p.Outline(MnOl);
            return p;
        }

        /// <summary>One cell of lift rope (4 x 16): a twisted hemp rope.</summary>
        static Px LiftRopePx()
        {
            var p = new Px(4, 16);
            for (int y = 0; y < 16; y++) { p.Set(1, y, (y % 3 == 0) ? MnRopeD : MnRope); p.Set(2, y, (y % 3 == 1) ? MnRopeD : C(214, 184, 130)); }
            return p;
        }

        /// <summary>The tripwire charge (16 x 16), set in a wall: a plate nailed to the rock, three sticks of blasting
        /// powder lashed to it, a fuse coiled down to the wire's ring. 0 set, 1 lit (fuse sparking).</summary>
        static Px TripChargePx(int f)
        {
            var p = new Px(16, 16);
            p.Rect(2, 2, 12, 12, MnWoodD); p.Rect(3, 3, 10, 10, MnWood); p.Rect(3, 12, 10, 1, MnWoodL);
            foreach (var (nx, ny) in new[] { (3, 3), (12, 3), (3, 12), (12, 12) }) p.Set(nx, ny, MnIronL);
            foreach (int sx in new[] { 4, 7, 10 })
            {
                p.Rect(sx, 5, 2, 7, MnRed); p.Rect(sx, 5, 1, 7, MnRedL); p.Rect(sx, 11, 2, 1, C(232, 210, 170));
            }
            p.Rect(4, 7, 8, 1, MnRope); p.Rect(4, 9, 8, 1, MnRope);
            // the fuse down to the ring at the foot
            p.Line(8, 12, 9, 14, C(60, 50, 44)); p.Line(6, 5, 6, 1, C(60, 50, 44));
            p.Disc(6f, 1f, 1.1f, MnIronL);
            if (f == 1) { p.Set(9, 15, C(255, 255, 220)); p.Set(10, 15, MnFlame); p.Set(8, 15, MnFlameL); p.Set(10, 14, MnFlameD); }
            p.Outline(MnOl);
            return p;
        }

        /// <summary>One cell of trip wire (16 x 4): a thin taut wire a little above the floor, a glint on it.</summary>
        static Px TripWirePx()
        {
            var p = new Px(16, 4);
            p.Rect(0, 1, 16, 1, C(170, 160, 150, 230));
            p.Set(5, 1, C(236, 230, 220)); p.Set(12, 1, C(236, 230, 220));
            return p;
        }

        /// <summary>The Miner (20 x 20): a stocky miner in a brass helmet with a lamp on its brow, blue overalls, a pick.
        /// 0 / 1 walking, 2 pick raised (the warning), 3 pick swung down in front, 4 digging (pick into the wall ahead).</summary>
        static Px MinerPx(int f)
        {
            var p = new Px(20, 20);
            int lA = f == 0 ? 1 : 0, lB = f == 1 ? 1 : 0;
            // boots and legs
            p.Rect(6, lA, 3, 2, C(64, 44, 34)); p.Rect(10, lB, 3, 2, C(64, 44, 34));
            p.Rect(6, 2 + lA, 3, 3, MnClothD); p.Rect(10, 2 + lB, 3, 3, MnCloth);
            // body (overalls) and belt
            p.Rect(5, 5, 9, 6, MnCloth); p.Rect(5, 5, 1, 6, MnClothD); p.Rect(5, 7, 9, 1, C(90, 60, 40)); p.Set(9, 7, MnHelm);
            p.Rect(7, 9, 5, 2, C(120, 100, 80));                                       // shirt at the bib
            // head
            p.Rect(7, 11, 6, 4, MnSkin); p.Rect(7, 11, 6, 1, MnSkinD);
            p.Set(11, 13, MnOl); p.Set(13, 13, MnSkinD); p.Set(13, 12, MnSkin);       // eye, nose
            p.Rect(10, 12, 3, 1, C(96, 64, 46));                                      // moustache
            p.Rect(7, 12, 2, 2, MnSkinD);                                             // the shade at its ear
            // helmet with its lamp
            p.Rect(6, 15, 8, 2, MnHelm); p.Rect(7, 17, 6, 1, MnHelm); p.Rect(6, 15, 9, 1, MnHelmD); p.Set(8, 17, MnHelmL); p.Set(9, 16, MnHelmL);
            p.Rect(13, 15, 2, 2, MnIronD); p.Set(14, 16, MnLamp); p.Set(15, 16, C(255, 246, 190, 160));
            // the pick and its arm
            void Pick(int hx, int hy, int tx, int ty, int ax, int ay, int bx, int by)
            {
                p.Line(hx, hy, tx, ty, MnWood);
                p.Line(ax, ay, bx, by, MnIronL); p.Set(ax, ay, MnIron); p.Set(bx, by, MnIron);
            }
            switch (f)
            {
                case 2: p.Rect(12, 10, 2, 3, MnCloth); Pick(13, 12, 10, 19, 7, 18, 13, 19); break;          // raised over its head
                case 3: p.Rect(12, 8, 3, 2, MnCloth); Pick(14, 9, 18, 5, 19, 8, 17, 2); break;               // swung down in front
                case 4: p.Rect(12, 8, 3, 2, MnCloth); Pick(14, 9, 18, 10, 19, 13, 19, 7); break;             // into the wall ahead
                default: p.Rect(12, 7, 2, 3, MnCloth); Pick(13, 8, 16, 13, 14, 14, 18, 12); break;           // on its shoulder
            }
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The mine rat (16 x 10): a fat grey rat, pink ears, nose and tail. 0 / 1 running, 2 biting (rearing,
        /// teeth out).</summary>
        static Px MineRatPx(int f)
        {
            var p = new Px(16, 10);
            int up = f == 2 ? 1 : 0;
            // tail
            p.Line(0, 3 + (f == 1 ? 1 : 0), 4, 3, MnPink);
            // legs
            int a = f == 0 ? 1 : 0, b = f == 1 ? 1 : 0;
            p.Rect(5 + a, 0, 2, 2, MnFurD); p.Rect(10 - b, 0, 2, 2, MnFurD);
            // body, head
            p.Ellipse(8f, 3.8f + up, 4.4f, 2.6f, MnFur);
            p.Ellipse(7.5f, 4.6f + up, 3f, 1.3f, MnFurL);
            p.Ellipse(12.2f, 4.5f + up * 2, 2.4f, 2f, MnFur);
            p.Set(14, 4 + up * 2, MnPink); p.Set(15, 4 + up * 2, MnPink);                            // nose
            p.Disc(11f, 6.8f + up * 2, 1.2f, MnPink); p.Set(11, 7 + up * 2, MnFurD);                 // ear
            p.Set(13, 5 + up * 2, MnOl);                                                             // eye
            if (f == 2) { p.Set(14, 2 + up * 2, C(250, 246, 230)); p.Set(13, 2 + up * 2, C(250, 246, 230)); }
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The Miner's Pick (16 x 16 item): a pick head of dark iron with a bright edge on an ash haft.</summary>
        static Px MinersPickPx()
        {
            var p = ItemCanvas();
            // the haft, from the bottom left
            for (int i = 0; i < 9; i++) { p.Set(1 + i, 1 + i, MnWood); p.Set(2 + i, 1 + i, MnWoodD); if (i % 3 == 0) p.Set(1 + i, 1 + i, MnWoodL); }
            // the head across its top end, bowed out, both points curling back toward the haft (kept a cell in from the
            // edge so its outline is whole)
            var head = new (int x, int y)[] { (2, 11), (3, 12), (4, 13), (5, 13), (6, 13), (7, 12), (8, 11), (9, 10), (10, 9), (11, 8), (12, 7), (13, 6), (13, 5), (13, 4), (12, 3) };
            foreach (var (x, y) in head) p.Set(x, y, MnIron);
            for (int k = 1; k < head.Length - 1; k++)
            {
                var (x, y) = head[k]; var under = p.Get(x - 1, y - 1);
                if (under.a == 0 || under.Equals(MnWood) || under.Equals(MnWoodD) || under.Equals(MnWoodL)) p.Set(x - 1, y - 1, MnIronD);
            }
            foreach (var (x, y) in new[] { (4, 14), (5, 14), (6, 14), (7, 13), (8, 12), (9, 11), (10, 10), (11, 9), (12, 8), (13, 7), (14, 6), (14, 5) }) p.Set(x, y, MnIronL);
            p.Set(2, 11, C(196, 192, 200)); p.Set(12, 3, C(196, 192, 200));
            p.Outline(MnOl);
            return p;
        }

        /// <summary>The Miner's Pick as it is in the hand (PickGear, swung by HammerSwing): standing on the foot of its
        /// haft, the two-pointed head across the top, points bent down - drawn upright like the hammer's.</summary>
        static Px MinersPickLongPx()
        {
            // (04/12: smaller - the haft 10, the head 10 across, about two thirds of the player's height)
            var p = new Px(14, 16);
            var band = C(64, 60, 70);
            for (int y = 1; y <= 10; y++) { p.Set(6, y, y % 4 == 2 ? MnWoodL : MnWood); p.Set(7, y, MnWoodD); }
            p.Set(6, 1, MnWoodD);                                                                   // the butt
            foreach (int y in new[] { 3, 5 }) { p.Set(6, y, band); p.Set(7, y, band); }           // the grip's binding
            p.Set(6, 11, band); p.Set(7, 11, band);                                                 // the eye of the head
            foreach (int x in new[] { 2, 3, 10, 11 }) p.Set(x, 11, MnIronD);
            for (int x = 2; x <= 11; x++) p.Set(x, 12, MnIron);
            for (int x = 4; x <= 9; x++) p.Set(x, 13, MnIronL);
            p.Set(3, 12, MnIronL); p.Set(10, 12, MnIronL);
            p.Set(2, 10, C(196, 192, 200)); p.Set(11, 10, C(196, 192, 200));                       // the two points, bent down
            p.Outline(MnOl);
            return p;
        }

        static void EmberdeepMineArt(Vector2 pv)
        {
            for (int f = 0; f < 2; f++) Save(TimberPostPx(f), $"Sprites/Traps/timberpost_{f}", new Vector2(0.5f, 0f));
            Save(TimberCapPx(), "Sprites/Traps/timbercap", new Vector2(0.5f, 0f));
            for (int f = 0; f < 2; f++) Save(LooseRockPx(f), $"Sprites/Traps/looserock_{f}", PCenter);
            for (int f = 0; f < 4; f++) Save(FallRockPx(f), $"Sprites/Traps/fallrock_{f}", new Vector2(0.5f, 0f));
            for (int f = 0; f < 4; f++) Save(GasPocketPx(f), $"Sprites/Traps/gaspocket_{f}", new Vector2(0.5f, 0f));
            Save(OreCartPx(), "Sprites/Traps/orecart", new Vector2(0.5f, 0f));
            Save(MineRailPx(), "Sprites/Traps/minerail", new Vector2(0.5f, 0f));
            Save(RailBufferPx(), "Sprites/Traps/railbuffer", new Vector2(0.5f, 0f));
            Save(LiftDeckPx(), "Sprites/Traps/liftdeck", new Vector2(0.5f, -1f));      // (its top is the top of its cell)
            for (int f = 0; f < 2; f++) Save(WinchPx(f), $"Sprites/Traps/winch_{f}", new Vector2(0.5f, 0f));
            Save(LiftRopePx(), "Sprites/Traps/liftrope", PCenter);
            for (int f = 0; f < 2; f++) Save(TripChargePx(f), $"Sprites/Traps/tripcharge_{f}", PCenter);
            Save(TripWirePx(), "Sprites/Traps/tripwire", new Vector2(0.5f, 0f));
            for (int f = 0; f < 5; f++) Save(MinerPx(f), $"Sprites/Enemies/miner_{f}", pv);
            for (int f = 0; f < 3; f++) Save(MineRatPx(f), $"Sprites/Enemies/minerat_{f}", pv);
            Save(MineTorchPx(), "Sprites/Items/minetorch", PItem);
            Save(MinersPickPx(), "Sprites/Items/minerspick", PItem);
            Save(MinersPickLongPx(), "Sprites/Items/minerspick_long", new Vector2(0.5f, 1f / 16f));
        }

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewEmberdeep -previewOut dir
        /// writes each new picture of the place.</summary>
        public static void PreviewEmberdeep()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/EmberPreview";
            System.IO.Directory.CreateDirectory(dir);
            string P(string n) => System.IO.Path.Combine(dir, n + ".png");
            for (int f = 0; f < 2; f++) TimberPostPx(f).Save(P($"timberpost_{f}"));
            TimberCapPx().Save(P("timbercap"));
            for (int f = 0; f < 2; f++) LooseRockPx(f).Save(P($"looserock_{f}"));
            for (int f = 0; f < 4; f++) FallRockPx(f).Save(P($"fallrock_{f}"));
            for (int f = 0; f < 4; f++) GasPocketPx(f).Save(P($"gaspocket_{f}"));
            OreCartPx().Save(P("orecart"));
            MineRailPx().Save(P("minerail"));
            RailBufferPx().Save(P("railbuffer"));
            LiftDeckPx().Save(P("liftdeck"));
            for (int f = 0; f < 2; f++) WinchPx(f).Save(P($"winch_{f}"));
            LiftRopePx().Save(P("liftrope"));
            for (int f = 0; f < 2; f++) TripChargePx(f).Save(P($"tripcharge_{f}"));
            TripWirePx().Save(P("tripwire"));
            for (int f = 0; f < 5; f++) AutoShade(MinerPx(f)).Save(P($"miner_{f}"));
            for (int f = 0; f < 3; f++) AutoShade(MineRatPx(f)).Save(P($"minerat_{f}"));
            AutoShade(CloseUnder(MineTorchPx())).Save(P("minetorch"));
            AutoShade(CloseUnder(MinersPickPx())).Save(P("minerspick"));
        }
    }
}

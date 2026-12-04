using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Gearworks made over, the machines the player works: the iron door, its switch (lever left / right), the rail cart
    /// and its rail, the arc coil (post idle / charged, three flickers of its lightning), the Tinker that mends them, and
    /// the Spark Wrench a shop sells for the place. First versions only: every file is the user's from then on.
    /// Creatures face right in the art.
    /// </summary>
    public static partial class ArtGenerator
    {
        static readonly Color32 GwOl = C(20, 18, 22),
            GwSteel = C(150, 156, 170), GwSteelD = C(92, 98, 114), GwSteelL = C(214, 220, 232), GwIron = C(70, 72, 82), GwIronD = C(46, 46, 54),
            GwBrass = C(206, 160, 74), GwBrassD = C(138, 100, 42), GwBrassL = C(250, 220, 130),
            GwCopper = C(196, 104, 58), GwCopperL = C(238, 156, 98), GwCopperD = C(122, 60, 34),
            GwSpark = C(150, 230, 255), GwSparkL = C(236, 252, 255);

        /// <summary>The iron door (16 x 48, three cells tall): a slab of riveted iron in bands, warning stripes along its
        /// foot, a brass lamp at eye height.</summary>
        static Px PowerDoorPx()
        {
            var p = new Px(16, 48);
            p.Rect(0, 0, 16, 48, GwIron);
            p.Rect(0, 0, 1, 48, GwIronD); p.Rect(15, 0, 1, 48, GwIronD);
            p.Rect(1, 0, 1, 48, Lerp(GwIron, GwSteel, 0.35f));
            // bands across it, each with a lit top edge and a row of rivets
            foreach (int by in new[] { 6, 18, 30, 42 })
            {
                p.Rect(0, by, 16, 3, GwSteelD); p.Rect(0, by + 2, 16, 1, GwSteel);
                for (int x = 2; x < 15; x += 4) { p.Set(x, by + 1, GwSteelL); p.Set(x, by, GwIronD); }
            }
            // scratches
            for (int y = 0; y < 48; y++) for (int x = 2; x < 14; x++) if (N(x, y, 71) > 0.93f) p.Set(x, y, Lerp(GwIron, GwSteel, 0.5f));
            // warning stripes along its foot
            for (int y = 0; y < 5; y++)
                for (int x = 0; x < 16; x++)
                    p.Set(x, y, ((x + y) / 3) % 2 == 0 ? C(232, 186, 48) : C(34, 30, 30));
            p.Rect(0, 5, 16, 1, GwIronD);
            // the lamp
            p.Disc(7.5f, 24f, 2.4f, GwBrassD); p.Disc(7.5f, 24f, 1.5f, C(255, 120, 70)); p.Set(7, 25, C(255, 220, 180));
            p.Outline(GwOl);
            return p;
        }

        /// <summary>The switch (12 x 16): a lever box on a post, on a foot plate. 0 lever left (lamp red), 1 lever right (lamp green).</summary>
        static Px SwitchPx(int f)
        {
            var p = new Px(12, 16);
            p.Rect(1, 0, 10, 2, GwSteelD); p.Rect(1, 1, 10, 1, GwSteel);                 // foot plate
            p.Rect(5, 2, 2, 5, GwSteelD); p.Set(5, 4, GwSteel);                           // post
            p.Rect(2, 7, 8, 5, GwBrass); p.Rect(2, 7, 8, 1, GwBrassD); p.Rect(2, 11, 8, 1, GwBrassL); p.Rect(9, 7, 1, 5, GwBrassD);   // the box
            p.Rect(4, 9, 4, 1, GwIronD);                                                   // its slot
            // the lever, out of the slot, its knob red
            if (f == 0) { p.Line(6, 10, 3, 14, GwSteelL); p.Disc(2.5f, 14.5f, 1.4f, C(214, 60, 50)); }
            else { p.Line(5, 10, 8, 14, GwSteelL); p.Disc(8.5f, 14.5f, 1.4f, C(214, 60, 50)); }
            // the lamp on its face
            p.Set(4, 8, f == 0 ? C(240, 70, 50) : C(90, 240, 110));
            p.Outline(GwOl);
            return p;
        }

        /// <summary>The rail cart (48 x 16, three cells): a flat iron deck on a frame, brass trim, two wheel sets on the rail.</summary>
        static Px RailCartPx()
        {
            var p = new Px(48, 16);
            // the deck: the top four rows, planked with iron, a brass edge
            p.Rect(0, 11, 48, 5, GwSteelD);
            p.Rect(0, 15, 48, 1, GwSteelL); p.Rect(0, 14, 48, 1, GwSteel);
            for (int x = 6; x < 48; x += 8) p.Rect(x, 11, 1, 3, GwIronD);
            p.Rect(0, 11, 48, 1, GwBrassD);
            // the frame under it
            p.Rect(3, 6, 42, 5, GwIron); p.Rect(3, 10, 42, 1, GwIronD);
            for (int x = 8; x < 42; x += 6) p.Line(x, 6, x + 3, 10, GwIronD);
            p.Rect(20, 7, 8, 3, GwBrass); p.Rect(20, 9, 8, 1, GwBrassL);                     // a brass plate in the middle
            // wheels
            foreach (float wx in new[] { 9.5f, 38.5f })
            {
                p.Disc(wx, 3.5f, 3.6f, GwIronD); p.Disc(wx, 3.5f, 2.5f, GwSteelD); p.Disc(wx, 3.5f, 1f, GwBrass);
                p.Set((int)wx - 1, 5, GwSteel);
            }
            p.Outline(GwOl);
            return p;
        }

        /// <summary>One cell of the cart's rail (16 x 3): an iron rail on a dark sleeper.</summary>
        static Px CartRailPx()
        {
            var p = new Px(16, 3);
            p.Rect(0, 0, 16, 1, C(52, 40, 32)); p.Rect(0, 1, 16, 1, GwSteelD); p.Rect(0, 2, 16, 1, GwSteel);
            p.Set(2, 0, C(84, 66, 48)); p.Set(10, 0, C(84, 66, 48)); p.Set(5, 1, GwBrassD); p.Set(13, 1, GwBrassD);
            return p;
        }

        /// <summary>The arc coil's post (12 x 20): a foot, an iron post, copper coils, a ball on top. 0 idle, 1 charged (the
        /// ball and the coils glowing blue).</summary>
        static Px CoilPostPx(int f)
        {
            var p = new Px(12, 20);
            p.Rect(1, 0, 10, 2, GwSteelD); p.Rect(1, 1, 10, 1, GwSteel);
            p.Rect(4, 2, 4, 8, GwIron); p.Rect(4, 2, 1, 8, GwIronD);
            // copper coils round the post
            for (int y = 10; y < 16; y += 2)
            {
                p.Rect(2, y, 8, 1, f == 1 ? Lerp(GwCopperL, GwSpark, 0.4f) : GwCopper);
                p.Rect(2, y + 1, 8, 1, GwCopperD);
            }
            // the ball
            Color32 ball = f == 1 ? GwSpark : GwSteel, ballL = f == 1 ? GwSparkL : GwSteelL;
            p.Disc(5.5f, 17.5f, 2.4f, ball); p.Set(4, 18, ballL); p.Set(5, 19, ballL);
            if (f == 1) { p.Set(1, 18, GwSpark); p.Set(10, 17, GwSpark); p.Set(2, 15, GwSparkL); p.Set(9, 19, GwSparkL); }
            p.Outline(GwOl);
            return p;
        }

        /// <summary>One cell of the arc's lightning (16 x 8, centred): a jagged bright line with a glow round it; three
        /// flickers.</summary>
        static Px CoilArcPx(int f)
        {
            var p = new Px(16, 8);
            int y = 4;
            var pts = new int[17];
            for (int x = 0; x <= 16; x++) { pts[x] = y; y = Mathf.Clamp(y + (int)(N(x, f, 91) * 5f) - 2, 1, 6); }
            pts[0] = 4; pts[16] = 4;
            for (int x = 0; x < 16; x++)
            {
                int a = pts[x], b = pts[x + 1];
                for (int yy = Mathf.Min(a, b) - 1; yy <= Mathf.Max(a, b) + 1; yy++) p.Set(x, yy, C(90, 170, 255, 150));
            }
            for (int x = 0; x < 16; x++) p.Line(x, pts[x], x + 1, pts[x + 1], GwSparkL);
            return p;
        }

        /// <summary>The Tinker (16 x 16): a round brass body on two stubby legs, one big round eye, a wrench as long as it is
        /// tall. 0 / 1 walking, 2 wrench raised over its head, 3 wrench swung down in front.</summary>
        static Px TinkerPx(int f)
        {
            var p = new Px(16, 16);
            // legs: one lifted, then the other
            int lift = f == 0 ? 2 : f == 1 ? 0 : 1, lift2 = f == 1 ? 2 : f == 0 ? 0 : 1;
            p.Rect(4, lift, 2, 3, GwSteelD); p.Rect(4, lift, 3, 1, GwSteel);
            p.Rect(8, lift2, 2, 3, GwSteelD); p.Rect(8, lift2, 3, 1, GwSteel);
            // a round brass body, lit from the top left, a darker rim at its foot
            p.Ellipse(7f, 7f, 4.6f, 4.2f, GwBrassD);
            p.Ellipse(6.8f, 7.4f, 4.1f, 3.7f, GwBrass);
            p.Ellipse(5.8f, 8.6f, 2f, 1.5f, GwBrassL);
            p.Rect(3, 4, 9, 1, GwBrassD);                                                      // the seam round its middle
            p.Disc(9f, 7.5f, 2.2f, GwIronD); p.Disc(9f, 7.5f, 1.5f, C(110, 230, 220)); p.Set(9, 8, C(220, 255, 250));   // the eye
            p.Rect(6, 11, 1, 2, GwSteelD); p.Set(6, 13, C(255, 90, 60));                         // a little antenna
            p.Rect(1, 7, 2, 1, GwBrassD); p.Rect(1, 6, 1, 3, GwBrassD);                         // the wind-up key on its back
            // the wrench
            void Wrench(int x0, int y0, int x1, int y1)
            {
                p.Line(x0, y0, x1, y1, GwSteel);
                p.Disc(x1, y1, 1.6f, GwSteelL); p.Set(x1, y1, GwIronD);
            }
            switch (f)
            {
                case 2: Wrench(10, 7, 6, 15); break;                // up over its head
                case 3: Wrench(10, 6, 15, 2); break;                // down in front
                default: Wrench(11, 5, 14, 10); break;              // carried on its shoulder
            }
            p.Outline(GwOl);
            return p;
        }

        /// <summary>The Spark Wrench (16 x 16 item): a steel wrench, its grip wound in copper, a blue spark at its jaw.</summary>
        static Px SparkWrenchPx()
        {
            var p = ItemCanvas();
            p.Line(3, 2, 10, 9, GwSteel); p.Line(4, 2, 11, 9, GwSteelD); p.Line(3, 3, 10, 10, GwSteelL);
            for (int i = 0; i < 4; i++) { p.Set(3 + i, 2 + i, GwCopper); p.Set(4 + i, 2 + i, GwCopperD); }
            // the jaw, open at the top right
            p.Disc(12f, 11f, 2.8f, GwSteel); p.Disc(12f, 11f, 1.8f, GwSteelD);
            p.Rect(12, 12, 3, 3, Clear); p.Set(11, 12, GwSteelL);
            // the spark
            p.Set(13, 14, GwSparkL); p.Set(12, 14, GwSpark); p.Set(14, 13, GwSpark); p.Set(13, 13, GwSpark); p.Set(14, 14, GwSparkL);   // (in from the edge: room for its outline)
            p.Outline(GwOl);
            return p;
        }

        static void GearworksMachinesArt(Vector2 pv)
        {
            Save(PowerDoorPx(), "Sprites/Traps/powerdoor", new Vector2(0.5f, 0f));
            for (int f = 0; f < 2; f++) Save(SwitchPx(f), $"Sprites/Traps/switch_{f}", new Vector2(0.5f, 0f));
            Save(RailCartPx(), "Sprites/Traps/railcart", new Vector2(0.5f, 0f));
            Save(CartRailPx(), "Sprites/Traps/cartrail", new Vector2(0.5f, 0f));
            for (int f = 0; f < 2; f++) Save(CoilPostPx(f), $"Sprites/Traps/coilpost_{f}", new Vector2(0.5f, 0f));
            for (int f = 0; f < 3; f++) Save(CoilArcPx(f), $"Sprites/Traps/coilarc_{f}", PCenter);
            for (int f = 0; f < 4; f++) Save(TinkerPx(f), $"Sprites/Enemies/tinker_{f}", pv);
            Save(SparkWrenchPx(), "Sprites/Items/sparkwrench", PItem);
        }

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewGearworks -previewOut dir
        /// writes each new picture of the place.</summary>
        public static void PreviewGearworks()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/GearPreview";
            System.IO.Directory.CreateDirectory(dir);
            string P(string n) => System.IO.Path.Combine(dir, n + ".png");
            PowerDoorPx().Save(P("powerdoor"));
            for (int f = 0; f < 2; f++) SwitchPx(f).Save(P($"switch_{f}"));
            RailCartPx().Save(P("railcart"));
            CartRailPx().Save(P("cartrail"));
            for (int f = 0; f < 2; f++) CoilPostPx(f).Save(P($"coilpost_{f}"));
            for (int f = 0; f < 3; f++) CoilArcPx(f).Save(P($"coilarc_{f}"));
            for (int f = 0; f < 4; f++) AutoShade(TinkerPx(f)).Save(P($"tinker_{f}"));
            AutoShade(CloseUnder(SparkWrenchPx())).Save(P("sparkwrench"));
        }
    }
}

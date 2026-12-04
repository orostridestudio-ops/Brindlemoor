using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Frostdeep Hollows, the things that make the place: thin ice (whole, cracking, about to go), the ice block, the
    /// snowdrift, the gust vent in the rock (still, and about to blow), the snow fox that hides in the drifts, and the
    /// Ice Pick a shop sells for the place. First versions only: every file is the user's from then on. Creatures face
    /// right in the art.
    /// </summary>
    public static partial class ArtGenerator
    {
        static readonly Color32 IceOl = C(30, 52, 88), IceD = C(104, 160, 206), IceM = C(156, 210, 240), IceL = C(206, 238, 252), IceW = C(250, 254, 255),
            SnowW = C(244, 249, 255), SnowM = C(212, 226, 242), SnowD = C(160, 184, 214);

        /// <summary>Thin ice (16 x 16, it fills its cell): a sheet of clear ice over nothing, little icicles under its
        /// edge. 0 whole, 1 cracked, 2 cracked right through and chipping.</summary>
        static Px ThinIcePx(int f)
        {
            var p = new Px(16, 16);
            Color32 clear = C(96, 196, 222), clearD = C(52, 132, 176), clearL = C(168, 236, 248), edge = C(36, 92, 140);
            // the sheet: the top five rows, clear turquoise ice; under it nothing but a few icicles
            for (int x = 0; x < 16; x++)
            {
                for (int y = 11; y < 16; y++)
                {
                    var c = Lerp(clearD, clear, (y - 11) / 3f);
                    if (((x + y * 2) % 9) < 2 && y > 11 && y < 15) c = clearL;                   // streaks of shine
                    p.Set(x, y, c);
                }
                p.Set(x, 15, x % 4 == 1 ? IceW : clearL);
                p.Set(x, 11, edge);
                int drip = (int)(N(x, 3, 17) * 3f);
                if (x % 5 == 2) drip += 2;
                for (int y = 10; y > 10 - drip; y--) p.Set(x, y, Lerp(clearD, clearL, (10 - y) / 4f));
            }
            Color32 cr = C(20, 52, 90), crL = C(236, 252, 255);
            if (f >= 1)
            {
                // a crack from the middle out
                p.Line(7, 15, 6, 13, cr); p.Line(6, 13, 8, 11, cr); p.Line(7, 14, 10, 13, cr); p.Line(6, 13, 3, 12, cr);
                p.Set(8, 15, crL); p.Set(7, 13, crL); p.Set(9, 14, crL);
            }
            if (f >= 2)
            {
                p.Line(10, 13, 13, 15, cr); p.Line(3, 12, 1, 15, cr); p.Line(8, 11, 12, 12, cr); p.Line(13, 15, 15, 12, cr);
                p.Set(11, 14, crL); p.Set(2, 14, crL); p.Set(14, 14, crL);
                // chips gone from its edge
                p.Set(0, 11, Clear); p.Set(1, 11, Clear); p.Set(15, 11, Clear); p.Set(9, 11, Clear); p.Set(4, 15, Clear); p.Set(12, 15, Clear);
                for (int y = 4; y < 11; y++) { p.Set(2, y, Clear); p.Set(12, y, Clear); }
            }
            return p;
        }

        /// <summary>The ice block (16 x 16): a cube of clear ice, a shine across it, a few bubbles caught inside.</summary>
        static Px IceBlockPx()
        {
            var p = new Px(16, 16);
            p.Rect(0, 0, 16, 16, IceM);
            p.Rect(1, 1, 14, 14, Lerp(IceM, IceL, 0.35f));
            p.Rect(0, 15, 16, 1, IceW); p.Rect(0, 0, 1, 16, IceL);
            p.Rect(15, 0, 1, 16, IceD); p.Rect(0, 0, 16, 1, IceD);
            for (int i = 0; i < 16; i++) { p.Set(3 + i / 2, 13 - i / 2 - (i % 2), IceW); }          // the shine
            for (int i = 0; i < 6; i++) p.Set(8 + i, 9 - i, Lerp(IceL, IceW, 0.5f));
            p.Set(11, 4, IceW); p.Set(5, 6, IceL); p.Set(12, 11, IceL); p.Set(4, 3, IceW);              // bubbles
            p.Outline(IceOl);
            return p;
        }

        /// <summary>A snowdrift (22 x 9): a soft mound of snow lying on the floor.</summary>
        static Px SnowdriftPx()
        {
            var p = new Px(22, 9);
            p.Ellipse(11f, 0.5f, 10.5f, 7.5f, SnowD);
            p.Ellipse(10.5f, 1.2f, 9.6f, 6.6f, SnowM);
            p.Ellipse(9.5f, 2.4f, 7.6f, 5.2f, SnowW);
            p.Set(6, 6, C(255, 255, 255)); p.Set(12, 7, C(255, 255, 255)); p.Set(15, 5, SnowM); p.Set(4, 4, SnowM);
            p.Outline(C(70, 96, 140));
            return p;
        }

        /// <summary>The gust vent (16 x 16, it is a cell of the wall, its mouth to the right): a round hole in the rock,
        /// rimed over. 0 still, 1 about to blow (snow whirling at its mouth).</summary>
        static Px GustVentPx(int f)
        {
            var p = new Px(16, 16);
            Color32 rock = C(70, 88, 124), rockD = C(46, 60, 92), rockL = C(112, 134, 172), hole = C(14, 20, 36);
            p.Rect(0, 0, 16, 16, rock);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) if (N(x, y, 41) > 0.82f) p.Set(x, y, rockD); else if (N(x, y, 43) > 0.88f) p.Set(x, y, rockL);
            p.Ellipse(10f, 8f, 6.2f, 5.6f, IceD);
            p.Ellipse(10.5f, 8f, 5f, 4.5f, rockD);
            p.Ellipse(11f, 8f, 3.8f, 3.4f, hole);
            p.Rect(15, 5, 1, 7, hole);
            // icicles off its lip
            p.Set(8, 2, IceL); p.Set(8, 1, IceM); p.Set(11, 2, IceL); p.Set(13, 3, IceL); p.Set(13, 2, IceM);
            p.Rect(5, 12, 10, 1, IceL); p.Rect(6, 13, 8, 1, IceW);
            if (f == 1)
            {
                // snow whirling at its mouth
                foreach (var (x, y) in new[] { (12, 9), (14, 7), (13, 5), (15, 10), (10, 7), (14, 11), (11, 10) }) p.Set(x, y, SnowW);
                p.Set(13, 8, IceL); p.Set(12, 6, IceL);
            }
            return p;
        }

        /// <summary>The snow fox (26 x 18): 0 only its ears and eyes over a drift (hidden), 1 standing, 2 crouched to spring
        /// (the warning), 3 springing, stretched out, 4 dazed on its side.</summary>
        static Px SnowFoxPx(int f)
        {
            var p = new Px(26, 18);
            Color32 fur = C(240, 246, 252), furM = C(204, 218, 236), furD = C(150, 170, 204), tip = C(52, 60, 86), eye = C(24, 30, 52), nose = C(40, 40, 56);
            void Ears(float hx, float hy)
            {
                // two tall pointed ears, dark at their tips
                foreach (int ex in new[] { (int)hx - 2, (int)hx + 2 })
                {
                    int y = (int)hy;
                    p.Rect(ex - 1, y, 3, 1, fur);
                    p.Rect(ex - 1, y + 1, 3, 1, fur); p.Set(ex, y + 1, furM);
                    p.Rect(ex - 1, y + 2, 2, 1, fur); p.Set(ex, y + 2, furM);
                    p.Set(ex - 1, y + 3, tip); p.Set(ex, y + 3, tip);
                    p.Set(ex - 1, y + 4, tip);
                }
            }
            void Head(float hx, float hy, bool dazed = false)
            {
                p.Ellipse(hx, hy, 3.4f, 2.8f, fur);
                p.Ellipse(hx + 3f, hy - 0.8f, 2.2f, 1.5f, fur);                      // the muzzle
                p.Set((int)(hx + 5f), (int)(hy - 0.5f), nose);
                if (dazed) { p.Set((int)hx + 1, (int)hy + 1, eye); p.Set((int)hx, (int)hy, eye); p.Set((int)hx + 2, (int)hy, eye); p.Set((int)hx + 1, (int)hy - 1, eye); }
                else p.Set((int)hx + 1, (int)hy + 1, eye);
                Ears(hx - 0.5f, hy + 2f);
            }
            void Tail(float x0, float y0, float x1, float y1)
            {
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f;
                    float r = Mathf.Lerp(1.4f, 2.6f, Mathf.Sin(t * Mathf.PI * 0.8f));
                    p.Disc(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t) + Mathf.Sin(t * Mathf.PI) * 2f, r, i > 6 ? SnowW : furM);
                }
            }
            switch (f)
            {
                case 0:
                    // only the ears and the eyes over the snow
                    Ears(13f, 2f);
                    p.Ellipse(13f, 0.6f, 4f, 1.8f, fur); p.Set(12, 1, eye); p.Set(15, 1, eye);
                    break;
                case 1:
                    Tail(3f, 7f, -1f, 10f);
                    p.Ellipse(11f, 7f, 7f, 3.4f, fur); p.Ellipse(11f, 5.6f, 6f, 1.6f, furM);
                    p.Rect(6, 0, 2, 5, furM); p.Rect(9, 0, 2, 5, fur); p.Rect(14, 0, 2, 5, furM); p.Rect(16, 0, 2, 5, fur);
                    Head(19f, 10f);
                    break;
                case 2:
                    // crouched low, tail up, about to spring
                    Tail(4f, 6f, 1f, 12f);
                    p.Ellipse(11f, 4.4f, 7.4f, 3.2f, fur); p.Ellipse(11f, 3f, 6.4f, 1.4f, furM);
                    p.Rect(5, 0, 3, 2, furM); p.Rect(8, 0, 2, 2, fur); p.Rect(15, 0, 2, 2, furM); p.Rect(17, 0, 2, 2, fur);
                    Head(19.5f, 6.5f);
                    break;
                case 3:
                    // springing, stretched out, forelegs reaching
                    Tail(3f, 8f, -1f, 6f);
                    p.Ellipse(12f, 8f, 8.4f, 2.8f, fur); p.Ellipse(12f, 6.8f, 7.4f, 1.2f, furM);
                    p.Line(5, 6, 2, 3, furM); p.Line(6, 6, 3, 3, fur);
                    p.Line(18, 7, 22, 5, fur); p.Line(18, 8, 23, 6, furM);
                    Head(21f, 10.5f);
                    break;
                default:
                    // dazed on its side, legs out
                    Tail(3f, 3f, -1f, 5f);
                    p.Ellipse(11f, 3.4f, 7f, 3.2f, fur); p.Ellipse(11f, 5.6f, 6f, 1.2f, furM);
                    p.Line(8, 6, 7, 9, furM); p.Line(11, 6, 12, 9, fur); p.Line(14, 6, 15, 9, furM);
                    Head(19f, 4f, true);
                    // stars over it
                    Color32 star = C(255, 236, 120);
                    p.Set(17, 11, star); p.Set(21, 12, star); p.Set(19, 13, star);
                    break;
            }
            p.Outline(C(36, 48, 84));
            return p;
        }

        /// <summary>The Ice Pick (16 x 16 item): a short ice axe, its steel head a pick on one side, a blade on the other.</summary>
        static Px IcePickPx()
        {
            var p = ItemCanvas();
            Color32 wood = C(150, 102, 60), woodD = C(98, 64, 36), steel = C(196, 206, 220), steelD = C(120, 132, 156), steelL = C(244, 248, 252), grip = C(60, 90, 140);
            p.Line(4, 1, 10, 11, wood); p.Line(5, 1, 11, 11, woodD);
            p.Line(4, 1, 5, 3, grip); p.Line(5, 1, 6, 3, grip); p.Set(4, 2, grip);
            // the head across the top of the shaft
            p.Line(6, 12, 14, 9, steel); p.Line(6, 13, 13, 10, steelL); p.Line(7, 11, 14, 8, steelD);
            p.Rect(5, 11, 3, 3, steelD); p.Set(6, 13, steelL);
            p.Line(3, 13, 5, 12, steel); p.Line(2, 14, 4, 13, steelD);
            p.Set(14, 9, steelL); p.Set(14, 8, steel);
            p.Outline(C(20, 22, 34));        // dark enough to read on the cave behind it (04/12)
            return p;
        }

        static void FrostdeepArt()
        {
            for (int f = 0; f < 3; f++) Save(ThinIcePx(f), $"Sprites/Traps/thinice_{f}", new Vector2(0.5f, 0f));
            Save(IceBlockPx(), "Sprites/Traps/iceblock", new Vector2(0.5f, 0f));
            Save(SnowdriftPx(), "Sprites/Traps/snowdrift", new Vector2(0.5f, 0f));
            for (int f = 0; f < 2; f++) Save(GustVentPx(f), $"Sprites/Traps/gustvent_{f}", new Vector2(0.5f, 0f));
            for (int f = 0; f < 5; f++) Save(SnowFoxPx(f), $"Sprites/Enemies/snowfox_{f}", new Vector2(0.5f, 0f));
            Save(IcePickPx(), "Sprites/Items/icepick", PItem);
        }

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewFrostdeep -previewOut dir
        /// writes each new picture of the place.</summary>
        public static void PreviewFrostdeep()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/FrostPreview";
            System.IO.Directory.CreateDirectory(dir);
            string P(string n) => System.IO.Path.Combine(dir, n + ".png");
            for (int f = 0; f < 3; f++) ThinIcePx(f).Save(P($"thinice_{f}"));
            IceBlockPx().Save(P("iceblock"));
            SnowdriftPx().Save(P("snowdrift"));
            for (int f = 0; f < 2; f++) GustVentPx(f).Save(P($"gustvent_{f}"));
            for (int f = 0; f < 5; f++) AutoShade(SnowFoxPx(f)).Save(P($"snowfox_{f}"));
            AutoShade(CloseUnder(IcePickPx())).Save(P("icepick"));
        }
    }
}

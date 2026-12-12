using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    public static partial class ArtGenerator
    {
        /// <summary>
        /// The Stilled Hours (approved drafts, kept as files of their own - nothing is drawn over them): its tiles
        /// (TileSetArt "Hours" keeps the files there), the moment moth, the sand wraith, the minute spider, the star orb
        /// and its streak of light, the tick blocks, the pendulum's blade and chain.
        /// </summary>
        static void HoursArt()
        {
            string e = "Sprites/Enemies/", t = "Sprites/Traps/";
            var mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 4; i++) KeepFile(e + "hoursmoth_" + i, mid);       // (3: the moth as light, flying)
            for (int i = 0; i < 4; i++) KeepFile(e + "sandwraith_" + i, null);
            for (int i = 0; i < 2; i++) KeepFile(e + "minutespider_" + i, null);
            for (int i = 0; i < 2; i++) KeepFile(e + "starorb_" + i, null);
            KeepFile(t + "startrail", mid);
            for (int i = 0; i < 4; i++) KeepFile(t + "tickblock_" + i, new Vector2(0.5f, 0f));     // tick there, tick gone, tock there, tock gone
            KeepFile(t + "pendulumblade", mid);
            KeepFile(t + "pendulumchain", mid);
            // its bosses: the Hourless (five poses hung from the same point, the foot of its skirt of sand), its wall of sand,
            // its time bomb (the warning of its reach, the ring where time stands still, its knives); Aeon's ring, its stars, its wave of time, its rift
            string b = "Sprites/Bosses/";
            var skirt = new Vector2(42f / 96f, 6f / 102f);
            for (int i = 0; i < 5; i++) KeepFile(b + "hourless_" + i, skirt);
            // (hung from under the middle of its body, its bottom row a pixel into the floor - as the player's feet stand;
            // gathered in a sheet, the pivot is the one in sheets.json)
            for (int i = 0; i < 4; i++) KeepFile(b + "hourlesswave_" + i, new Vector2(34f / 64f, 1.32f / 48f));      // (and the 0.02 a wave rides over the floor)
            for (int i = 0; i < 4; i++) KeepFile(b + "timebomb_" + i, mid);       // its time bomb turning
            KeepFile(b + "timebombwarn", mid);
            KeepFile(b + "timering", mid);
            KeepFile(b + "hourlessknife", mid);
            KeepFile(b + "sandglass", new Vector2(0.5f, 0f));                             // its rain of hourglasses
            KeepFile(b + "sandglasstrail", mid);
            for (int i = 0; i < 2; i++) KeepFile(b + "sandglassglint_" + i, mid);
            for (int i = 0; i < 3; i++) KeepFile(b + "sandglassburst_" + i, new Vector2(0.5f, 1f / 22f));
            KeepFile(b + "hourlessdial", mid);                                            // its clock: the face, the hands hung from their pins
            KeepFile(b + "hourlesshandlong", new Vector2(3f / 84f, 0.5f));
            KeepFile(b + "hourlesshandshort", new Vector2(3f / 52f, 0.5f));
            KeepFile(b + "aeonring", mid);
            KeepFile(b + "aeonstar", mid);
            for (int i = 0; i < 4; i++) KeepFile(b + "aeonwell_" + i, mid);      // its star well, turning in the ring's hole
            foreach (var k in new[] { "gold", "blue", "rose" })
            {
                for (int i = 0; i < 3; i++) KeepFile(b + "aeonorb" + k + "_" + i, mid);   // its three great stars, twinkling (2: white-hot, about to burst)
                for (int i = 0; i < 4; i++) KeepFile(b + "aeonorbburst" + k + "_" + i, mid);   // and each one's burst
            }
            for (int i = 0; i < 4; i++) KeepFile(b + "aeonjet_" + i, new Vector2(0f, 0.5f));     // its jets: a stretch of the beam, tiled out from the well
            for (int i = 0; i < 2; i++) KeepFile(b + "aeonjetflare_" + i, mid);
            foreach (var k in new[] { "short", "mid", "long" }) KeepFile(b + "aeonjetlight" + k, mid);   // light lying on the face it meets (three lengths)
            for (int i = 0; i < 4; i++) KeepFile(b + "aeonwhitewell_" + i, mid);       // its white hole, turning in the ring's hole
            for (int i = 0; i < 2; i++) KeepFile(b + "aeonmote_" + i, mid);            // the white hole's motes of light (1: white-hot)
            for (int i = 0; i < 4; i++) KeepFile(b + "aeonsmallhole_" + i, mid);       // the small black holes it lets go (bending light)
            for (int i = 0; i < 4; i++) KeepFile(b + "aeoneclipse_" + i, mid);         // the eclipse in its hole, from half its health
            KeepFile(b + "aeonwave", null);
            KeepFile(b + "aeonrift", new Vector2(0.5f, 0f));
            KeepFile("UI/ach_boss_hourless", PCenter);            // (a drawn emblem: its hooded face before its halo of hours)
            Save(BadgeFit(LoadPx(b + "aeonring"), C(20, 20, 40)), "UI/ach_boss_aeon", PCenter);
            // its helper items, and its banner in the Challenge list
            Save(PocketWatchPx(), "Sprites/Items/pocketwatch", PItem);
            Save(HourglassCharmPx(), "Sprites/Items/hourglasscharm", PItem);
            HoursBanner();
        }

        static readonly Color32 HrGoldD = C(120, 80, 30), HrGold = C(196, 140, 54), HrGoldL = C(244, 196, 92), HrGoldH = C(255, 238, 170);
        static readonly Color32 HrNight = C(30, 32, 66), HrNightL = C(60, 68, 120), HrGlass = C(170, 210, 235), HrSand = C(240, 200, 120), HrOl = C(36, 22, 14);

        /// <summary>A little hourglass (w wide, h tall, its foot at x0,y0; y up): gold caps and posts, glass, sand below.</summary>
        static void HrHourglass(Px p, int x0, int y0, int w, int h, bool sandBelow = true)
        {
            p.Rect(x0, y0, w, 1, HrGoldD); p.Rect(x0, y0 + h - 1, w, 1, HrGoldL);
            int mid = y0 + h / 2;
            for (int y = y0 + 1; y < y0 + h - 1; y++)
            {
                float k = Mathf.Abs(y - (y0 + h / 2f - 0.5f)) / (h / 2f - 1f);
                int hw = Mathf.Max(0, Mathf.RoundToInt(k * (w / 2f - 1.5f)));
                int cx = x0 + w / 2;
                for (int x = cx - hw - (w % 2 == 0 ? 1 : 0); x <= cx + hw; x++) p.Set(x, y, HrGlass);
                if (sandBelow && y < mid) for (int x = cx - hw; x <= cx + hw - 1; x++) p.Set(x, y, HrSand);
                if (y > mid + 1 && y < mid + 3) p.Set(cx, y, HrSand);
            }
            for (int y = y0 + 1; y < y0 + h - 1; y++) { p.Set(x0, y, HrGold); p.Set(x0 + w - 1, y, HrGoldD); }
        }

        /// <summary>The Pocket Watch (16 x 16 icon): a round gold case on a ring, a pale face, its hands at a quarter.</summary>
        static Px PocketWatchPx()
        {
            var p = new Px(16, 16);
            p.Disc(7.5f, 6.5f, 6.2f, HrGold);
            p.Disc(7.2f, 6.8f, 5.4f, HrGoldL);
            p.Disc(7.5f, 6.5f, 4.4f, C(236, 230, 210));
            for (int h = 0; h < 12; h += 3)
            {
                float a = h * 30f * Mathf.Deg2Rad;
                p.Set(Mathf.RoundToInt(7.5f + 3.4f * Mathf.Sin(a)), Mathf.RoundToInt(6.5f + 3.4f * Mathf.Cos(a)), HrGoldD);
            }
            p.Line(7, 6, 7, 9, HrNight); p.Line(7, 6, 9, 6, HrNight);
            p.Set(7, 6, HrGoldD);
            p.Rect(7, 12, 2, 2, HrGold); p.Set(6, 14, HrGoldL); p.Set(9, 14, HrGoldL); p.Set(7, 15, HrGoldL); p.Set(8, 15, HrGoldL);   // the crown and its ring
            p.Set(5, 9, HrGoldH); p.Set(4, 8, HrGoldH);
            p.Outline(HrOl);
            return p;
        }

        /// <summary>The Hourglass Charm (16 x 16 icon): a little hourglass on a cord loop, the sand still in its top bulb.</summary>
        static Px HourglassCharmPx()
        {
            var p = new Px(16, 16);
            HrHourglass(p, 4, 1, 8, 11, false);
            // the sand held in the top bulb (it does not run)
            for (int y = 8; y <= 10; y++) for (int x = 5 + (10 - y) / 2; x <= 10 - (10 - y) / 2; x++) p.Set(x, y, HrSand);
            p.Line(6, 12, 5, 14, HrNightL); p.Line(9, 12, 10, 14, HrNightL); p.Line(5, 15, 10, 15, HrNightL);   // the cord
            p.Set(5, 3, HrGoldH);
            p.Outline(HrOl);
            return p;
        }

        /// <summary>The Challenge row's banner: night-blue stone with stars, hourglasses at both ends, a line of gold sand
        /// along the bottom.</summary>
        static void HoursBanner()
        {
            var p = BannerBase(C(46, 50, 88), C(20, 18, 40), C(240, 200, 110), 15);
            BothEnds((X, right) =>
            {
                for (int dx = 2; dx < (right ? 110 : 64); dx++) { p.Set(X(dx), 2, HrSand); if (dx % 3 != 0) p.Set(X(dx), 3, Mix(HrSand, C(20, 18, 40), 0.5f)); }
                foreach (int dx in right ? new[] { 6, 28, 52 } : new[] { 8, 30 })
                {
                    int x = Mathf.Min(X(dx), X(dx + 8));
                    HrHourglass(p, x, 5, 9, 15);
                }
                foreach (int dx in right ? new[] { 20, 41, 64, 80, 96 } : new[] { 19, 44, 56 })
                {
                    int y = 12 + (dx * 7) % 14;
                    p.Set(X(dx), y, HrGoldH); if (dx % 2 == 0) { p.Set(X(dx) + 1, y, HrGoldL); p.Set(X(dx) - 1, y, HrGoldL); p.Set(X(dx), y + 1, HrGoldL); p.Set(X(dx), y - 1, HrGoldL); }
                }
            });
            Save(p, "UI/challenge_hours", PCenter);
        }

        /// <summary>The Stilled Hours' emblem: a gold hourglass on night, its sand still in the top bulb, stars about it.</summary>
        static void EmHours(Px p)
        {
            HrHourglass(p, 9, 4, 14, 24, false);
            for (int y = 18; y <= 25; y++) for (int x = 11 + (25 - y) / 2; x <= 20 - (25 - y) / 2; x++) p.Set(x, y, HrSand);
            foreach (var (x, y) in new[] { (4, 24), (27, 20), (5, 10), (26, 7) }) { p.Set(x, y, HrGoldH); p.Set(x + 1, y, HrGoldL); p.Set(x - 1, y, HrGoldL); p.Set(x, y + 1, HrGoldL); p.Set(x, y - 1, HrGoldL); }
        }

        /// <summary>A picture drawn by hand (an approved draft, a file of its own): only its import settings, hung from
        /// 'pivot' - or, standing, from the lowest row drawn on.</summary>
        static void KeepFile(string rel, Vector2? pivot)
        {
            var px = HandFileThere(rel) ? LoadPx(rel) : new Px(8, 8);
            Save(px, rel, pivot ?? Standing(px));
        }
    }
}

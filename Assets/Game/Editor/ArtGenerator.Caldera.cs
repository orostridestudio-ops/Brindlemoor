using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Cinderfall Caldera (the lava area): drafts for review. The fire salamander and the magma scorpion, the Cinder Tortoise
    /// and Ashwing, the basalt and lava tiles, the cooled crust, the pumice raft, the lava vent, and the area's two
    /// new helper items. CalderaArt saves them into the game (only the files that are missing); PreviewCaldera writes them to a review folder.
    /// </summary>
    public static partial class ArtGenerator
    {
        static readonly Color32 CdOl = C(18, 12, 12), CdFireOl = C(70, 16, 8),
            CdLvDD = C(110, 18, 10), CdLvD = C(178, 44, 14), CdLvM = C(236, 104, 22), CdLvL = C(255, 176, 48), CdLvLL = C(255, 236, 150),
            CdBsDD = C(24, 19, 21), CdBsD = C(42, 35, 37), CdBsM = C(64, 55, 55), CdBsL = C(92, 81, 77), CdBsLL = C(122, 108, 98),
            CdSlB = C(148, 38, 26), CdSlD = C(92, 22, 18), CdSlL = C(196, 70, 36), CdSlSpot = C(255, 156, 40), CdSlBelly = C(244, 196, 96), CdSlEye = C(255, 232, 90),
            CdPhR = C(214, 52, 18), CdPhO = C(252, 124, 28), CdPhY = C(255, 206, 68), CdPhW = C(255, 246, 204),
            CdAsh = C(116, 108, 104), CdAshD = C(74, 68, 66), CdAshL = C(160, 152, 144),
            CdPum = C(150, 132, 112), CdPumD = C(104, 88, 74), CdPumL = C(188, 172, 150), CdPumH = C(64, 50, 44),
            CdObs = C(30, 24, 40), CdObsL = C(84, 66, 120), CdObsH = C(150, 130, 200),
            CdIce = C(120, 196, 255), CdIceD = C(58, 120, 200), CdIceL = C(214, 242, 255), CdGlass = C(190, 220, 236), CdCork = C(150, 104, 62);

        // ------------------------------------------------------------------------------------------------ shading helpers

        /// <summary>Rock seen as pixel art: four steps of basalt, picked by the light (lum, about 0.5..1.3) and a
        /// coarse blotch so the surface reads as stone, not a smooth gradient.</summary>
        static Color32 CdRock(int x, int y, float lum, int seed)
        {
            float v = lum * (0.82f + 0.32f * N(x / 3, y / 3, seed)) + (N(x, y, seed + 7) - 0.5f) * 0.12f;
            return v < 0.62f ? CdBsDD : v < 0.86f ? CdBsD : v < 1.06f ? CdBsM : v < 1.24f ? CdBsL : CdBsLL;
        }

        /// <summary>A rock blob (ellipse), lit from the upper left.</summary>
        static void CdBlob(Px p, float cx, float cy, float rx, float ry, int seed, float lit = 1f)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy > 1f) continue;
                    p.Set(x, y, CdRock(x, y, lit * (0.98f + 0.32f * dy - 0.2f * dx), seed));
                }
        }

        /// <summary>A rock limb: a capsule from a (radius ra) to b (radius rb), shaded round its length.</summary>
        static void CdLimb(Px p, Vector2 a, Vector2 b, float ra, float rb, int seed, float lit = 1f)
        {
            float rmax = Mathf.Max(ra, rb);
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - rmax), x1 = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + rmax);
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - rmax), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + rmax);
            Vector2 ab = b - a; float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / len2);
                    var c = a + ab * t;
                    float r = Mathf.Lerp(ra, rb, t);
                    var d = q - c;
                    if (d.sqrMagnitude > r * r) continue;
                    var n = d / r;
                    p.Set(x, y, CdRock(x, y, lit * (0.98f + 0.32f * n.y - 0.2f * n.x), seed));
                }
        }

        /// <summary>A glowing crack drawn over rock only: a molten line with a dull red rim.</summary>
        static void CdCrack(Px p, int seed, float bright, params Vector2[] pts)
        {
            Color32 core = bright > 1.4f ? CdLvLL : bright > 0.9f ? CdLvL : CdLvM, rim = bright > 0.9f ? CdLvM : CdLvD;
            for (int k = 0; k + 1 < pts.Length; k++)
            {
                Vector2 a = pts[k], b = pts[k + 1];
                int steps = Mathf.CeilToInt((b - a).magnitude * 2f);
                for (int s = 0; s <= steps; s++)
                {
                    var q = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                    int x = Mathf.FloorToInt(q.x), y = Mathf.FloorToInt(q.y);
                    if (!p.Opaque(x, y)) continue;
                    foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (p.Opaque(x + ox, y + oy) && !IsGlow(p.Get(x + ox, y + oy))) p.Set(x + ox, y + oy, rim);
                }
                for (int s = 0; s <= steps; s++)
                {
                    var q = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                    int x = Mathf.FloorToInt(q.x), y = Mathf.FloorToInt(q.y);
                    if (p.Opaque(x, y)) p.Set(x, y, core);
                }
            }
        }

        static bool IsGlow(Color32 c) => c.r > 170 && c.g > 40 && c.b < 160;

        /// <summary>A disc of molten light: white-hot middle, orange, then red at the rim.</summary>
        static void CdGlowDisc(Px p, float cx, float cy, float r, float heat = 1f)
        {
            p.Disc(cx, cy, r, CdLvD);
            p.Disc(cx, cy, r * 0.78f, CdLvM);
            p.Disc(cx - r * 0.1f, cy + r * 0.1f, r * 0.52f, CdLvL);
            if (heat > 0.8f) p.Disc(cx - r * 0.15f, cy + r * 0.15f, r * 0.26f, CdLvLL);
        }

        // ---------------------------------------------------------------------------------------- the fire salamander

        /// <summary>The fire salamander (24 x 14 with outline), seen swimming in the lava with its head out, facing
        /// right; rows 0-2 are the lava line (the game hides what is under it): 0 only the eyes and the top of the head
        /// above the lava, 1 head and neck out, 2 the throat swelled and glowing (the tell), 3 mouth open, spitting.</summary>
        static Px SalamanderPx(int f)
        {
            var p = new Px(22, 13);
            float lift = f == 0 ? -4f : 0f;
            // the neck rising out of the lava
            if (f > 0)
            {
                p.Ellipse(9f, 2.5f, 4.2f, 3.2f, CdSlD);
                p.Ellipse(10.5f, 4.5f, 3.6f, 2.8f, CdSlB);
            }
            // the head: broad and flat, a blunt snout to the right
            float hy = 7f + lift;
            p.Ellipse(13f, hy, 5.6f, 3.1f, CdSlB);
            p.Ellipse(17.6f, hy - 0.4f, 2.8f, 2.3f, CdSlB);
            p.Ellipse(13f, hy + 1.2f, 4.4f, 1.4f, CdSlL);
            // the belly / throat: pale, swelled and lit from inside on the tell
            if (f == 2) { p.Ellipse(15f, hy - 2.6f, 3.6f, 2.6f, CdLvM); p.Ellipse(15f, hy - 2.4f, 2.4f, 1.6f, CdLvL); p.Set(15, (int)(hy - 2), CdLvLL); }
            else if (f > 0) p.Ellipse(15f, hy - 2.2f, 3f, 1.2f, CdSlBelly);
            // the mouth: a line, wide open on the spit
            if (f == 3)
            {
                for (int x = 15; x <= 21; x++) { p.Set(x, (int)hy - 1, CdLvDD); p.Set(x, (int)hy - 2, CdLvD); }
                p.Set(20, (int)hy - 3, CdSlB); p.Set(21, (int)hy, CdSlB);
                p.Disc(21.5f, hy - 1.5f, 1.3f, CdLvL);
            }
            else p.Line(16, (int)hy - 1, 20, (int)hy - 1, CdSlD);
            // spots down its back, the eye on top of the head
            foreach (var (sx, sy) in new[] { (9, 1), (12, 2), (8, -1), (14, 1) }) p.Set(sx, (int)hy + sy, CdSlSpot);
            if (f > 0) { p.Set(7, 4, CdSlSpot); p.Set(10, 5, CdSlSpot); }
            p.Rect(16, (int)hy + 1, 2, 2, CdSlEye); p.Set(17, (int)hy + 1, CdOl);
            // the lava closing round it
            var q = Padded(p, 1);
            q.Outline(CdOl);
            for (int x = 0; x < q.w; x++) for (int y = 0; y < 2; y++) if (q.Get(x, y).a > 0) q.Set(x, y, Px.Clear);
            for (int x = 3; x < q.w - 3; x++) { q.Set(x, 1, (x % 3 == 0) ? CdLvL : CdLvM); q.Set(x, 0, CdLvD); }
            if (f > 0) { q.Set(5, 2, CdLvL); q.Set(16, 2, CdLvL); q.Set(4, 3, CdLvM); }
            return q;
        }

        /// <summary>The lump of magma the salamander spits (8 x 8): crusted on the outside, glowing through.</summary>
        static Px MagmaGlobPx()
        {
            var p = new Px(8, 8);
            CdGlowDisc(p, 4f, 4f, 3.2f);
            p.Set(1, 4, CdBsD); p.Set(2, 6, CdBsD); p.Set(6, 2, CdBsD); p.Set(5, 1, CdBsM);
            p.Outline(CdFireOl);
            return p;
        }

        // ------------------------------------------------------------------------------------------ the magma scorpion

        /// <summary>The magma scorpion (32 x 23 with outline), walking right: plates of basalt joined by glowing seams,
        /// two pincers forward, the tail curled over its back with a molten sting. 0 / 1 walking, 2 the tail drawn up
        /// high and the sting blazing, pincers open (the tell), 3 the sting struck forward over its head.</summary>
        static Px MagmaScorpionPx(int f)
        {
            var p = new Px(30, 21);
            const int S = 47;
            int a = f == 1 ? 1 : 0;
            Color32 leg = CdBsL, legD = CdBsM;
            // the far legs (darker), then the near legs: thin, bent, stepping in turn
            for (int k = 0; k < 4; k++)
            {
                int lx = 9 + k * 3, sw = (k + a) % 2 == 0 ? 1 : 0;
                p.Line(lx + 1, 5, lx + 2 + sw, 3, legD); p.Line(lx + 2 + sw, 3, lx + 2 + sw, 0, legD);
            }
            // the tail: segments rising from the rear and curling forward over the back
            Vector2[] tail = f == 2
                ? new[] { new Vector2(6, 7), new Vector2(3.5f, 10), new Vector2(2.5f, 13.5f), new Vector2(4, 17), new Vector2(7.5f, 18.5f) }
                : f == 3
                ? new[] { new Vector2(6, 7), new Vector2(6, 11), new Vector2(9, 14), new Vector2(13.5f, 15), new Vector2(18, 13.5f) }
                : new[] { new Vector2(6, 7), new Vector2(4, 10), new Vector2(4, 13.5f), new Vector2(6.5f, 16), new Vector2(10, 16.5f) };
            for (int k = 0; k < tail.Length; k++) CdBlob(p, tail[k].x, tail[k].y, 2.1f - k * 0.15f, 2f - k * 0.15f, S + 8 + k, 1.15f);
            for (int k = 0; k + 1 < tail.Length; k++)
            {
                var m = (tail[k] + tail[k + 1]) * 0.5f;
                p.Set((int)m.x, (int)m.y, CdLvM);
            }
            // the sting: a molten bulb and a hooked barb, blazing on the tell and the strike
            var st = tail[tail.Length - 1];
            var dir = (st - tail[tail.Length - 2]).normalized;
            var bulb = st + dir * 2.2f;
            Color32 hot = f >= 2 ? CdLvLL : CdLvL;
            p.Disc(bulb.x, bulb.y, 1.7f, f >= 2 ? CdLvL : CdLvM);
            p.Set((int)bulb.x, (int)bulb.y, hot);
            var barb = bulb + dir * 1.4f + Rot(dir, -90f) * 2.2f;
            p.Line((int)(bulb.x + dir.x), (int)(bulb.y + dir.y), (int)barb.x, (int)barb.y, hot);
            // the body: plates of basalt, glowing seams between
            CdBlob(p, 13f, 6.5f, 7.5f, 3.2f, S, 1.15f);
            for (int k = 0; k < 3; k++) { int sx = 10 + k * 3; for (int y = 5; y <= 8; y++) if (p.Opaque(sx, y)) p.Set(sx, y, y == 8 ? CdLvL : CdLvM); }
            // the head
            CdBlob(p, 21f, 6.5f, 3.2f, 2.7f, S + 5, 1.2f);
            p.Set(22, 8, CdLvLL); p.Set(20, 8, CdLvL);
            // the near legs over the body's edge
            for (int k = 0; k < 4; k++)
            {
                int lx = 8 + k * 3, sw = (k + a) % 2 == 0 ? 0 : 1;
                p.Line(lx, 4, lx - 1 - sw, 2, leg); p.Line(lx - 1 - sw, 2, lx - 1 - sw, 0, leg);
            }
            // the pincer: an arm forward, a big claw; its two fingers part on the tell
            Vector2 cl = f == 3 ? new Vector2(26, 5) : new Vector2(26, 7);
            CdLimb(p, new Vector2(22, 6), cl - new Vector2(1.5f, 0), 1.1f, 1.1f, S + 6, 1.1f);
            CdBlob(p, cl.x, cl.y, 2.4f, 1.9f, S + 6, 1.2f);
            int fx = (int)cl.x + 2, fy = (int)cl.y;
            if (f == 2) { p.Line(fx, fy + 1, fx + 2, fy + 3, CdBsL); p.Line(fx, fy - 1, fx + 2, fy - 2, CdBsL); }
            else { p.Line(fx, fy + 1, fx + 2, fy + 1, CdBsL); p.Set(fx + 2, fy, CdBsL); p.Line(fx, fy - 1, fx + 1, fy - 1, CdBsM); }
            var q = Padded(p, 1);
            q.Outline(CdOl);
            return q;
        }

        // ------------------------------------------------------------------------------------------- the Cinder Tortoise

        /// <summary>The Cinder Tortoise (120 x 96), the normal boss: a tortoise as big as a cottage, its shell a dome of
        /// basalt plates with lava in the seams and a small volcano on its back; a long leathery neck, a hooked beak,
        /// legs like tree stumps. Faces right. 0 standing, 1 walking, 2 the crater glowing and smoking (the tell for
        /// the eruption), 3 erupting (a plume of lava out of the crater; the bombs are their own sprite), 4 drinking
        /// from the lava pool at the side of the hall (neck stretched down to the floor: it refills the crater),
        /// 5 a front foot raised for the stomp, 6 spent: the crater gone dark, head flat on the floor, eyes dull (the
        /// opening).</summary>
        static Px CinderTortoisePose(int f)
        {
            var p = new Px(120, 96);
            const int S = 83;
            int a = f == 1 ? 3 : 0;
            Color32 Skin(float lum) => lum < 0.8f ? C(74, 40, 30) : lum < 1.02f ? C(108, 60, 40) : C(146, 88, 56);
            void SkinLimb(Vector2 s0, Vector2 s1, float r0, float r1, float lit)
            {
                float rmax = Mathf.Max(r0, r1);
                Vector2 ab = s1 - s0; float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
                for (int y = Mathf.FloorToInt(Mathf.Min(s0.y, s1.y) - rmax); y <= Mathf.Max(s0.y, s1.y) + rmax; y++)
                    for (int x = Mathf.FloorToInt(Mathf.Min(s0.x, s1.x) - rmax); x <= Mathf.Max(s0.x, s1.x) + rmax; x++)
                    {
                        var q = new Vector2(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(q - s0, ab) / len2);
                        var d = q - (s0 + ab * t); float r = Mathf.Lerp(r0, r1, t);
                        if (d.sqrMagnitude > r * r) continue;
                        float lum = lit * (0.95f + 0.3f * d.y / r) + (N(x / 2, y / 2, S) - 0.5f) * 0.18f;
                        p.Set(x, y, Skin(lum));
                        if (((x + y * 3) % 7 == 0) && d.sqrMagnitude < r * r * 0.6f) p.Set(x, y, Skin(lum - 0.25f));   // wrinkles
                    }
            }
            void Leg(Vector2 hip, Vector2 foot, float lit)
            {
                // a pillar of a leg straight down to the floor - no foot wider than the leg - its corners a little
                // rounded where it stands, three toenails along the front of its bottom edge
                SkinLimb(hip, foot + new Vector2(0, 9), 8.5f, 8.5f, lit);
                for (int y = (int)foot.y; y <= foot.y + 9; y++)
                    for (int x = (int)foot.x - 8; x <= foot.x + 8; x++)
                    {
                        int up = y - (int)foot.y, side = Mathf.Min(x - ((int)foot.x - 8), ((int)foot.x + 8) - x);
                        if ((up == 0 && side < 2) || (up == 1 && side < 1)) continue;
                        float lum = lit * (0.82f + 0.1f * up / 9f) + (N(x / 2, y / 2, S) - 0.5f) * 0.15f;
                        p.Set(x, y, Skin(lum));
                        if (((x + y * 3) % 7 == 0) && up > 2) p.Set(x, y, Skin(lum - 0.22f));
                    }
                for (int k = -1; k <= 1; k++) { int fx = (int)foot.x + k * 5; p.Rect(fx - 1, (int)foot.y, 3, 2, C(220, 200, 160)); p.Set(fx + 1, (int)foot.y, C(160, 140, 110)); }   // toenails
            }
            // the back legs
            Vector2 fF = f == 5 ? new Vector2(78, 18) : new Vector2(76 + a, 4);
            Leg(new Vector2(30, 24), new Vector2(26 - a, 4), 0.75f);
            Leg(new Vector2(68, 24), new Vector2(66 - a, 4), 0.75f);
            // the neck and head
            Vector2 n0 = new Vector2(86, 36), n1, hd;
            switch (f)
            {
                case 4: n1 = new Vector2(104, 22); hd = new Vector2(110, 8); break;      // drinking
                case 6: n1 = new Vector2(98, 18); hd = new Vector2(108, 7); break;       // flat on the floor
                case 2: case 3: n1 = new Vector2(98, 48); hd = new Vector2(106, 56); break;   // head up, roaring
                default: n1 = new Vector2(99, 42); hd = new Vector2(107, 46); break;
            }
            bool headIn = f == 7;                                                    // the snap's tell: head drawn into the shell
            if (!headIn) {
            SkinLimb(n0, n1, 9f, 7f, 0.95f); SkinLimb(n1, hd, 7f, 6f, 1f);
            // the head: a broad wedge, a hooked beak of black horn, a molten eye
            p.Ellipse(hd.x, hd.y, 8f, 6.2f, Skin(1.05f)); p.Ellipse(hd.x - 1f, hd.y + 2f, 6f, 3f, Skin(1.15f));
            for (int y = -3; y <= 2; y++) for (int x = 0; x <= 5 - Mathf.Abs(y + 1); x++) p.Set((int)hd.x + 6 + x, (int)hd.y + y, x == 5 - Mathf.Abs(y + 1) ? CdBsDD : CdBsD);
            p.Set((int)hd.x + 11, (int)hd.y - 3, CdBsDD); p.Set((int)hd.x + 11, (int)hd.y - 4, CdBsDD);   // the hook
            if (f == 2 || f == 3) { p.Line((int)hd.x + 6, (int)hd.y - 1, (int)hd.x + 10, (int)hd.y - 3, CdLvD); p.Line((int)hd.x + 6, (int)hd.y - 2, (int)hd.x + 9, (int)hd.y - 4, CdLvM); }
            else p.Line((int)hd.x + 6, (int)hd.y - 1, (int)hd.x + 10, (int)hd.y - 2, CdBsDD);
            Color32 eye = f == 6 ? C(120, 90, 70) : CdLvLL;
            p.Rect((int)hd.x + 2, (int)hd.y + 2, 3, 2, eye); p.Set((int)hd.x + 3, (int)hd.y + 2, f == 6 ? CdBsD : CdLvM);
            p.Line((int)hd.x + 1, (int)hd.y + 4, (int)hd.x + 5, (int)hd.y + 4, Skin(0.7f));      // the brow
            if (f == 4) for (int x = 102; x < 120; x++) { p.Set(x, 2, CdLvL); p.Set(x, 1, CdLvM); p.Set(x, 0, CdLvD); }
            }
            // the shell: a dome of plates, lava in the seams
            float cx = 50f, cy = 22f, rx = 44f, ry = 40f;
            for (int y = (int)(cy - 6); y <= cy + ry; y++)
                for (int x = (int)(cx - rx); x <= cx + rx; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy > 1f) continue;
                    p.Set(x, y, CdRock(x, y, 0.92f + 0.3f * dy - 0.22f * dx, S));
                }
            // the rim of the shell, a lip of darker plates
            for (int x = (int)(cx - rx) + 1; x < cx + rx; x++) { p.Set(x, (int)cy - 6, CdBsDD); p.Set(x, (int)cy - 5, CdBsD); if (x % 9 == 0) p.Set(x, (int)cy - 4, CdBsDD); }
            // the plates: rings of seams, brighter when the volcano is awake
            float hot = f == 2 || f == 3 ? 1.2f : f == 6 ? 0.6f : 0.9f;
            for (int ring = 0; ring < 2; ring++)
            {
                float rr = ring == 0 ? 0.55f : 0.82f;
                int n = ring == 0 ? 5 : 8;
                var pts = new Vector2[n + 1];
                for (int k = 0; k <= n; k++)
                {
                    float ang = Mathf.Lerp(8f, 172f, k / (float)n) * Mathf.Deg2Rad;
                    pts[k] = new Vector2(cx + Mathf.Cos(ang) * rx * rr, cy + Mathf.Sin(ang) * ry * rr);
                }
                CdCrack(p, S, hot, pts);
                for (int k = 0; k < n; k++)
                {
                    float ang = Mathf.Lerp(8f, 172f, (k + 0.5f) / n) * Mathf.Deg2Rad;
                    float r2 = ring == 0 ? 0.82f : 0.98f;
                    CdCrack(p, S, hot * 0.9f, new Vector2(cx + Mathf.Cos(ang) * rx * rr, cy + Mathf.Sin(ang) * ry * rr), new Vector2(cx + Mathf.Cos(ang) * rx * r2, cy + Mathf.Sin(ang) * ry * r2));
                }
            }
            // the volcano on its back: a cone of rock, the crater at the top
            float vx = 46f, vb = cy + ry - 8f, vh = 22f;
            for (int y = 0; y < vh; y++)
            {
                float w = Mathf.Lerp(17f, 7f, y / vh);
                for (int x = (int)(vx - w); x <= vx + w; x++) p.Set(x, (int)vb + y, CdRock(x, (int)vb + y, 1.02f + 0.2f * (vx - x) / w, S + 2));
            }
            int cyTop = (int)(vb + vh);
            Color32 lip = f == 6 ? CdBsDD : CdLvD, pool = f == 6 ? CdBsD : f == 2 || f == 3 ? CdLvLL : CdLvL;
            p.Rect((int)vx - 6, cyTop - 1, 13, 2, lip); p.Rect((int)vx - 4, cyTop, 9, 1, pool);
            // runnels of lava down the cone
            if (f != 6) { CdCrack(p, S, hot, new Vector2(vx - 3, cyTop - 1), new Vector2(vx - 6, cyTop - 9), new Vector2(vx - 10, vb + 1)); CdCrack(p, S, hot, new Vector2(vx + 4, cyTop - 1), new Vector2(vx + 7, cyTop - 12)); }
            // smoke on the tell, the plume on the eruption
            if (f == 2) for (int k = 0; k < 10; k++) p.Disc(vx - 2 + N(k, 1, 3) * 8f, cyTop + 4 + k * 1.6f, 2.2f + k * 0.15f, k % 2 == 0 ? CdAsh : CdAshD);
            if (f == 3)
                for (int y = 0; y < 30 && cyTop + y < 96; y++)
                {
                    float w = 3f + y * 0.35f + Mathf.Sin(y * 0.8f) * 1f;
                    for (int x = (int)(vx - w); x <= vx + w; x++)
                    {
                        float v = 1f - Mathf.Abs(x + 0.5f - vx) / w;
                        p.Set(x, cyTop + y, v > 0.7f ? CdLvLL : v > 0.4f ? CdLvL : v > 0.15f ? CdLvM : CdLvD);
                    }
                }
            // the head drawn in: a dark hollow at the front of the shell, two molten eyes in it
            if (headIn)
            {
                p.Ellipse(86f, 24f, 7f, 6f, CdBsDD); p.Ellipse(87f, 23f, 4.5f, 3.5f, C(14, 9, 9));
                p.Rect(87, 24, 2, 2, CdLvLL); p.Rect(91, 24, 2, 2, CdLvLL); p.Set(88, 24, CdLvM); p.Set(92, 24, CdLvM);
            }
            // the front legs over the shell's rim
            Leg(new Vector2(36, 18), new Vector2(34 + a, 4), 0.92f);
            Leg(new Vector2(74, 18), fF, 1f);
            if (f == 5) { p.Set(70, 1, CdLvL); p.Set(88, 1, CdLvL); }
            var q = p.Copy();
            q.Outline(CdOl);
            return q;
        }

        /// <summary>A lava bomb the tortoise's volcano throws (18 x 18): it lands on a marked spot.</summary>
        static Px LavaBombPx()
        {
            var p = new Px(18, 18);
            CdGlowDisc(p, 9f, 9f, 7.6f, 1.2f);
            foreach (var (x, y) in new[] { (3, 10), (4, 13), (12, 3), (14, 6), (6, 3), (13, 13) }) { p.Set(x, y, CdBsD); p.Set(x + 1, y, CdBsM); }
            p.Outline(CdFireOl);
            return p;
        }

        // ---------------------------------------------------------------------------------------------------- Ashwing

        static Vector2 Rot(Vector2 v, float deg) { float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }

        /// <summary>A flame feather: a stroke from a to b, thick at the base, fading from white-gold to red at the tip.</summary>
        static void CdFeather(Px p, Vector2 a, Vector2 b, float r0, float dim)
        {
            int steps = Mathf.CeilToInt((b - a).magnitude * 1.6f);
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)Mathf.Max(1, steps);
                var q = Vector2.Lerp(a, b, t) + Rot(b - a, 90f).normalized * Mathf.Sin(t * 5f) * 0.6f;
                float r = Mathf.Lerp(r0, 0.6f, t * t);
                float h = (1f - t) * dim;
                Color32 col = h > 0.75f ? CdPhY : h > 0.45f ? CdPhO : CdPhR;
                p.Disc(q.x, q.y, r, col);
                if (r > 1.6f && h > 0.6f) p.Disc(q.x, q.y + r * 0.3f, r * 0.4f, h > 0.85f ? CdPhW : CdPhY);
            }
        }

        /// <summary>Ashwing reborn (its second life, after the ash): the same picture burning white and blue. Every warm
        /// colour of its fire goes over to the blue ramp by how bright it was - the brightest pale cyan, then sky blue,
        /// blue, deep blue; greys (the ash, the outline) stay as they are.</summary>
        static Px AshwingReborn(Px src)
        {
            var p = src.Copy();
            Color32 w = C(170, 230, 255), pale = C(90, 175, 250), blue = C(45, 105, 225), deep = C(30, 50, 150), navy = C(18, 22, 70);      // (no pure white: it reads as blue fire, not a blank)
            for (int y = 0; y < p.h; y++)
                for (int x = 0; x < p.w; x++)
                {
                    var c = p.Get(x, y);
                    if (c.a == 0) continue;
                    int mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    if (mx - mn < 40 || c.r < c.b) continue;                            // grey or already cool: kept
                    float l = (c.r * 0.3f + c.g * 0.59f + c.b * 0.11f) / 255f;
                    Color32 n = l > 0.88f ? w : l > 0.6f ? Px.Lerp(pale, w, (l - 0.6f) / 0.28f) : l > 0.42f ? Px.Lerp(blue, pale, (l - 0.42f) / 0.18f)
                              : l > 0.25f ? Px.Lerp(deep, blue, (l - 0.25f) / 0.17f) : Px.Lerp(navy, deep, l / 0.25f);
                    n.a = c.a;
                    p.Set(x, y, n);
                }
            return p;
        }

        /// <summary>Ashwing (100 x 80), the hard boss: a phoenix of living fire. Faces right. 0 wings up, 1 wings down
        /// (the flap), 2 diving down and forward with the wings swept back, 3 the fan: wings thrown forward, a spray of
        /// embers ahead of it (the tell shows the wings drawn back first: pose 0 held). 4 the ash heap it falls into at
        /// half its health (smash it within 3 s), 5 the heap catching fire again: a flame rising out of it (reborn).</summary>
        const int FanRoom = 12;
        /// <summary>Where Ashwing's pictures hang: a little below the bird's middle (frame 3 has room round it).</summary>
        static Vector2 AshwingPivot(int f) => f == 3 ? Px.FramedPivot(100, 80, 50f, 32f, FanRoom) : new Vector2(0.5f, 0.4f);

        static Px AshwingPose(int f)
        {
            // (the fan's wing stands straight up, past the top of the usual sheet: that one picture is given room above)
            var p = f == 3 ? Px.Framed(100, 80, FanRoom) : new Px(100, 80);
            if (f >= 4) return AshHeap(p, f == 5);
            float head = f == 2 ? -38f : 6f;                                       // the way the body points
            var c = new Vector2(52, 40);
            if (f == 2) c = new Vector2(50, 44);
            Vector2 dir = Rot(Vector2.right, head), up = Rot(Vector2.up, head);
            // the tail: long plumes of flame streaming back
            foreach (var (ang, len, w) in new[] { (-12f, 34f, 2.4f), (6f, 38f, 2.8f), (22f, 30f, 2.2f) })
            {
                var tb = c - dir * 9f;
                var tip = tb + Rot(-dir, ang) * len + new Vector2(0, f == 1 ? 3f : f == 0 ? -2f : 0f);
                CdFeather(p, tb, tip, w, 1f);
            }
            // a wing: feathers fanned from the shoulder between two angles (measured from the body's way back)
            void Wing(Vector2 sh, float a0, float a1, float len, float dim)
            {
                // the wing's web: a fan filled from the shoulder, hot at the root, red at the edge
                for (int k = 0; k <= 40; k++)
                {
                    float t = k / 40f;
                    float ang = Mathf.Lerp(a0, a1, t) + head;
                    float l = len * (0.55f + 0.3f * Mathf.Sin(t * Mathf.PI));
                    var d = Rot(Vector2.right, ang);
                    for (float r = 0f; r < l; r += 0.5f)
                    {
                        float h = (1f - r / l) * dim;
                        var q = sh + d * r;
                        p.Set((int)q.x, (int)q.y, h > 0.7f ? CdPhY : h > 0.38f ? CdPhO : CdPhR);
                    }
                }
                // the great feathers along its edge, longest at the tip of the wing
                for (int k = 0; k < 8; k++)
                {
                    float t = k / 7f;
                    float ang = Mathf.Lerp(a0, a1, t) + head;
                    float l0 = len * (0.5f + 0.3f * Mathf.Sin(t * Mathf.PI));
                    float l = len * (0.78f + 0.32f * t);
                    var d = Rot(Vector2.right, ang);
                    CdFeather(p, sh + d * l0, sh + d * l, 2.4f, dim * 0.62f);
                }
            }
            var shB = c + dir * 3f + up * 5f + new Vector2(-2, 1);
            var shF = c + dir * 1f + up * 4f;
            float b0, b1;
            switch (f)
            {
                case 1: b0 = 205f; b1 = 265f; break;     // down
                case 2: b0 = 160f; b1 = 195f; break;     // swept back
                case 3: b0 = 155f; b1 = 95f; break;     // thrown up for the fan: the downstroke turned over
                default: b0 = 95f; b1 = 150f; break;     // up
            }
            float sB = f == 3 ? -1f : 1f;       // (the fan's wing is the downstroke's turned over: its far wing too)
            Wing(shB, b0 - 8f * sB, b1 - 12f * sB, 34f, 0.72f);
            // the body
            p.Ellipse(c.x, c.y, 13f, 9f, CdPhR);
            p.Ellipse(c.x + dir.x * 1f, c.y + dir.y * 1f + 0.5f, 11.5f, 7.5f, CdPhO);
            p.Ellipse(c.x + dir.x * 2f, c.y + dir.y * 2f - 1.5f, 8f, 4.5f, CdPhY);
            p.Ellipse(c.x + dir.x * 3f, c.y + dir.y * 3f - 2f, 4f, 2.2f, CdPhW);
            // the head: crest of flame sweeping back, a hooked golden beak, a white-hot eye
            var hc = c + dir * 13f + up * 6f;
            for (int k = 0; k < 4; k++) CdFeather(p, hc + up * 1f, hc - dir * (10f + k * 3f) + up * (9f - k * 2.4f), 2.2f, 0.95f);
            p.Disc(hc.x, hc.y, 4.8f, CdPhO); p.Disc(hc.x - 0.5f, hc.y + 1f, 3f, CdPhY);
            var bk = hc + dir * 5f - up * 1f;
            p.Disc(bk.x, bk.y, 1.8f, CdLvL); p.Set((int)(bk.x + dir.x * 2f), (int)(bk.y + dir.y * 2f - 1f), CdLvM);
            var ey = hc + dir * 1.5f + up * 1f;
            p.Rect((int)ey.x, (int)ey.y, 2, 2, CdPhW); p.Set((int)ey.x + 1, (int)ey.y, CdOl);
            // the near wing over the body
            Wing(shF, b0, b1, 40f, 1f);
            // embers ahead on the fan
            if (f == 3) for (int k = 0; k < 9; k++) { int x = 74 + (int)(N(k, 1, 5) * 22f), y = 26 + (int)(N(k, 2, 5) * 34f); p.Set(x, y, CdPhY); p.Set(x + 1, y, CdPhO); p.Set(x, y - 1, CdPhR); }
            var q = p.Copy();
            q.Outline(CdFireOl);
            return q;
        }

        static Px AshHeap(Px p, bool kindling)
        {
            // a low heap of grey ash, a few charred plumes sticking out, embers winking in it
            for (int x = 20; x < 80; x++)
            {
                float t = (x - 50f) / 30f;
                int top = (int)(14f * (1f - t * t) + N(x, 0, 9) * 2.4f);
                for (int y = 0; y <= top; y++)
                {
                    float v = 0.7f + 0.5f * y / Mathf.Max(1f, top) + (N(x, y, 4) - 0.5f) * 0.3f;
                    p.Set(x, y, v < 0.8f ? CdAshD : v < 1.08f ? CdAsh : CdAshL);
                }
            }
            foreach (var (x0, x1, y1) in new[] { (34, 26, 20), (60, 70, 21), (46, 42, 24) }) { p.Line(x0, 10, x1, y1, CdAshD); p.Line(x0 + 1, 10, x1 + 1, y1, CdBsDD); }
            for (int k = 0; k < 12; k++) { int x = 26 + (int)(N(k, 3, 6) * 48f), y = 2 + (int)(N(k, 4, 6) * 9f); p.Set(x, y, k % 3 == 0 ? CdLvL : CdLvM); }
            if (kindling)
            {
                // a flame rising from the heap, the bird's shape starting in it
                for (int k = 0; k < 6; k++) CdFeather(p, new Vector2(50 + (k - 2.5f) * 3f, 12), new Vector2(50 + (k - 2.5f) * 5f, 40 + N(k, 7, 3) * 18f), 3.6f, 1f);
                p.Disc(50f, 26f, 6f, CdPhY); p.Disc(50f, 27f, 3.4f, CdPhW);
                CdFeather(p, new Vector2(50, 30), new Vector2(30, 52), 3f, 0.9f); CdFeather(p, new Vector2(50, 30), new Vector2(70, 52), 3f, 0.9f);
                p.Rect(52, 32, 2, 2, CdPhW);
            }
            var q = p.Copy();
            q.Outline(kindling ? CdFireOl : CdOl);
            return q;
        }

        // ------------------------------------------------------------------------------------------------------- tiles

        /// <summary>Basalt ground (16 x 16): dark columnar rock, a faint ember seam in some. v 0..3; top: an ashy crust
        /// on its upper edge (a tile with open air above).</summary>
        static Px BasaltTile(int v, bool top)
        {
            var p = new Px(16, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float col = ((x + v * 3 + (y / 6) * 2) % 6 == 0) ? 0.72f : 1f;        // the joints of the columns
                    p.Set(x, y, CdRock(x + v * 16, y, (0.88f + 0.12f * y / 16f) * col, 91));
                }
            if (v == 1) CdCrack(p, 1, 0.7f, new Vector2(2, 3), new Vector2(6, 6), new Vector2(9, 5));
            if (v == 3) CdCrack(p, 1, 0.7f, new Vector2(10, 11), new Vector2(13, 8));
            if (top)
                for (int x = 0; x < 16; x++)
                {
                    int d = 1 + (int)(N(x, v, 12) * 2.2f);
                    for (int y = 16 - d; y < 16; y++) p.Set(x, y, y == 15 ? CdAshL : CdAsh);
                    if (N(x, v, 13) > 0.8f) p.Set(x, 15 - d, CdAshD);
                }
            return p;
        }

        /// <summary>Lava (16 x 16), column 0..3 of a pattern four cells wide (it joins across and up), frame 0..3: a
        /// glowing current - soft bands along the flow and bright streaks running along it (they repeat every cell, so
        /// the loop of four frames joins); the top has its surface, a soft swell that heaves, and bubbles that swell
        /// and burst.</summary>
        static Px LavaTile(int f, bool top, int col)
        {
            const int W = 64;
            var p = new Px(16, 16);
            float t = f * Mathf.PI * 0.5f;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    int gx = col * 16 + x;
                    float band = Mathf.Sin(y * 0.785f + CdVNoise2(gx, 0, 16, 16, 44, W, 16) * 3f);
                    int sx = Mod(gx - f * 4, 16);
                    bool streak = (y % 5 == (gx / 16 + 1) % 5) && sx < 6;
                    float v = 0.5f + band * 0.18f + CdVNoise2(gx, y, 8, 4, 45, W, 16) * 0.25f;
                    p.Set(x, y, streak ? (sx < 2 ? CdLvLL : CdLvL) : v > 0.72f ? CdLvL : v > 0.5f ? CdLvM : v > 0.36f ? CdLvD : CdLvDD);
                }
            if (!top) return p;
            for (int x = 0; x < 16; x++)
            {
                int gx = col * 16 + x;
                float h = 12.8f + Mathf.Sin(gx * Mathf.PI * 2f / 32f + t) * 0.9f + (CdVNoise2(gx, 0, 16, 16, 27, W, 16) - 0.5f) * 1.2f;
                int crest = Mathf.Clamp(Mathf.RoundToInt(h), 11, 14);
                for (int y = crest + 1; y < 16; y++) p.Set(x, y, Px.Clear);
                p.Set(x, crest, CdLvLL); p.Set(x, crest - 1, CdLvLL); p.Set(x, crest - 2, CdLvL);
            }
            foreach (int bx in new[] { 9, 41 })
            {
                int lx = bx - col * 16;
                if (lx < -2 || lx > 17) continue;
                int k = (f + bx / 16) % 4, cy = 13;
                if (k == 0) { p.Set(lx, cy + 1, CdLvLL); }
                else if (k == 1) { p.Disc(lx + 0.5f, cy + 1.5f, 1.6f, CdLvL); p.Set(lx, cy + 2, CdLvLL); }
                else if (k == 2) { p.Disc(lx + 0.5f, cy + 1.8f, 2.2f, CdLvM); p.Disc(lx + 0.5f, cy + 2f, 1.2f, CdLvL); p.Set(lx - 1, cy + 3, CdLvLL); }
                else { p.Set(lx - 2, cy + 3, CdLvL); p.Set(lx + 2, cy + 3, CdLvL); p.Set(lx, cy + 2, CdLvM); }
            }
            return p;
        }

        /// <summary>Smooth value noise in [0,1) on a grid of 'cell' pixels, repeating every 'period' pixels (so tiles join).</summary>
        static float CdVNoise(int x, int y, int cell, int seed, int period)
        {
            int cells = period / cell;
            int gx = Mod(x, period), gy = Mod(y, period);
            int cx = gx / cell, cy = gy / cell;
            float tx = (gx % cell + 0.5f) / cell, ty = (gy % cell + 0.5f) / cell;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            float G(int i, int j) => N(Mod(i, cells), Mod(j, cells), seed);
            return Mathf.Lerp(Mathf.Lerp(G(cx, cy), G(cx + 1, cy), tx), Mathf.Lerp(G(cx, cy + 1), G(cx + 1, cy + 1), tx), ty);
        }

        static int Mod(int a, int m) => ((a % m) + m) % m;

        /// <summary>Smooth value noise on cells cw x ch pixels, repeating every px pixels across and py up.</summary>
        static float CdVNoise2(int x, int y, int cw, int ch, int seed, int px, int py)
        {
            int nx = px / cw, ny = Mathf.Max(1, py / ch);
            int gx = Mod(x, px), gy = Mod(y, py);
            int cx = gx / cw, cy = gy / ch;
            float tx = (gx % cw + 0.5f) / cw, ty = (gy % ch + 0.5f) / ch;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            float G(int i, int j) => N(Mod(i, nx), Mod(j, ny), seed);
            return Mathf.Lerp(Mathf.Lerp(G(cx, cy), G(cx + 1, cy), tx), Mathf.Lerp(G(cx, cy + 1), G(cx + 1, cy + 1), tx), ty);
        }

        /// <summary>The cooled crust (16 x 16) left where a thing falls into lava: stand on it for 5 s. 0 just set
        /// (still orange-hot at the edges), 1 set black, 2 breaking up (the seams wide and bright, it sinks).</summary>
        static Px CrustTile(int f)
        {
            var p = new Px(16, 16);
            // a flat plate of black crust floating at the lava's crest (rows 9..14), broken into slabs by bright seams
            for (int x = 0; x < 16; x++)
            {
                int top = 13 + (int)(N(x / 3, 0, 56) * 1.6f) - (f == 2 ? 1 : 0), bot = 9;
                if (x == 0 || x == 15) top--;
                for (int y = bot; y <= top; y++) p.Set(x, y, CdRock(x, y, 0.7f + 0.35f * (y - bot) / 5f, 55));
                p.Set(x, top, f == 0 ? CdBsM : CdBsL);
            }
            float hot = f == 0 ? 1.1f : f == 2 ? 1.5f : 0.6f;
            CdCrack(p, 2, hot, new Vector2(5, 9), new Vector2(4.5f, 12), new Vector2(6, 14));
            CdCrack(p, 2, hot, new Vector2(11, 9), new Vector2(11.5f, 11), new Vector2(10, 14));
            if (f == 0) for (int x = 0; x < 16; x += 2) p.Set(x, 9, CdLvL);
            if (f == 2) { for (int x = 0; x < 16; x++) p.Set(x, 9, CdLvM); p.Set(3, 13, CdLvL); p.Set(13, 12, CdLvL); }
            p.Outline(CdOl);
            return p;
        }

        /// <summary>The raft (48 x 32, its pivot 16 px up): a thick slab of basalt, ash on its top, red-hot seams. It is
        /// drawn under the lava (sorting), so the lava's surface - 3 px under the deck's row - cuts across it: half of it
        /// shows above, half is sunk. Its top is flush with the deck the player stands on (the cell over its rail row);
        /// along the waterline the rock is lit red from the lava and splashed.</summary>
        static Px RaftPx()
        {
            var p = new Px(48, 32);
            for (int x = 1; x < 47; x++)
            {
                int top = 30 + (N(x / 3, 0, 31) > 0.6f ? 1 : 0), bot = 1 + (int)(N(x / 4, 1, 31) * 2f);
                int inset = x < 3 || x > 44 ? 2 : x < 5 || x > 42 ? 1 : 0;
                top -= inset; bot += inset;
                for (int y = bot; y <= top; y++)
                {
                    float up = (y - bot) / Mathf.Max(1f, top - bot);
                    Color32 c = y >= top - 1 ? (y == top ? CdAshL : CdAsh) : CdRock(x, y, 0.72f + 0.42f * up, 71);
                    if (y >= 13 && y <= 15) c = y == 15 ? CdLvD : Mul(c, 1.2f);                          // lit red where the lava touches it
                    p.Set(x, y, c);
                }
                if (N(x, 3, 34) > 0.72f) { p.Set(x, 14, CdLvM); p.Set(x, 15, CdLvL); }                // splashes at the waterline
            }
            CdCrack(p, 3, 1f, new Vector2(8, 17), new Vector2(11, 22), new Vector2(9, 27));
            CdCrack(p, 3, 1f, new Vector2(24, 17), new Vector2(22, 21), new Vector2(26, 25), new Vector2(25, 28));
            CdCrack(p, 3, 1f, new Vector2(38, 17), new Vector2(40, 23));
            p.Outline(CdOl);
            return p;
        }

        /// <summary>The wave the Caldera's bosses send along the floor (40 x 28, 3 frames): a curling crest of molten rock.
        /// Nothing about it is cut off: its back trails away to the floor in a thinning tail that breaks into drops, its
        /// front curls over in a lip and falls in a rounded face to the floor; flames off its top, chunks of rock flung
        /// ahead of it. It runs right (mirrored when it runs left).</summary>
        static Px MagmaWavePx(int f)
        {
            const int W = 40, Crest = 27, Foot = 37;
            var p = new Px(W, 28);
            int[] tops = new int[W];
            for (int x = 0; x < W; x++)
            {
                // the back rises from nothing to the crest; the front falls in a rounded curve to the floor
                float h;
                if (x <= Crest) { float u = x / (float)Crest; h = 20f * u * u * (3f - 2f * u); }
                else if (x < Foot) { float u = (x - Crest) / (float)(Foot - Crest); h = 20f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)); }
                else h = -1f;
                if (h > 0f) h += Mathf.Sin(x * 0.9f + f * 2.1f) * 0.8f * Mathf.Clamp01(h / 6f);
                int top = Mathf.RoundToInt(h);
                tops[x] = top;
                if (top < 0) continue;
                // the thin end of the tail breaks up: gaps in it, gone a pixel at a time
                bool tail = x < 9;
                for (int y = 0; y <= top; y++)
                {
                    if (tail && N(x, y + f * 7, 83) < 0.5f - x * 0.05f) continue;
                    float up = y / Mathf.Max(1f, h);
                    float hot = (1f - up) * 0.7f + (x / (float)W) * 0.35f + (N(x, y, 80 + f) - 0.5f) * 0.25f;
                    Color32 c = hot > 0.82f ? CdLvLL : hot > 0.62f ? CdLvL : hot > 0.42f ? CdLvM : hot > 0.26f ? CdLvD : CdBsD;
                    if (up > 0.55f && N(x / 2, y / 2, 81 + f) > 0.62f) c = up > 0.8f ? CdBsM : CdBsD;      // dark rock riding the crest
                    p.Set(x, y, c);
                }
            }
            // the lip curling over the front: a tongue of the crest hanging forward past the face, bright on its underside
            for (int k = 0; k < 4; k++)
            {
                int x = Crest + 4 + k, y0 = 18 - k * 2 + (f == 1 ? 1 : 0);
                if (x >= W) break;
                p.Set(x, y0, k == 3 ? CdLvL : CdLvM); p.Set(x, y0 + 1, CdBsD); if (k < 3) p.Set(x, y0 - 1, CdLvLL);
            }
            // drops shed off the tail behind it
            foreach (var (bx, by) in new[] { (1, 2), (4, 5), (2, 8) })
            {
                int x = bx + (f + bx) % 2, y = by + f;
                p.Set(x, y, CdLvL); p.Set(x, y - 1, CdLvM);
            }
            // flames off the top of the crest, tallest over it, none on the thin tail
            for (int x = 12; x < Foot - 1; x++)
            {
                int fl = (int)(N(x, f, 82) * 6f * Mathf.Clamp01(1f - Mathf.Abs(x - Crest) / 15f) + 0.5f);
                for (int k = 1; k <= fl; k++) p.Set(x, tops[x] + k, k == fl ? CdPhY : CdPhO);
            }
            // chunks flung ahead and up
            foreach (var (bx, by) in new[] { (34, 23), (37, 15), (28, 25), (38, 7) })
            {
                int x = bx + (f == 1 ? 1 : f == 2 ? -1 : 0), y = by + (f == 2 ? 1 : 0);
                if (x > W - 2) x = W - 2;
                p.Rect(x, y, 2, 2, CdBsD); p.Set(x, y + 1, CdBsL);
            }
            p.Outline(CdFireOl);
            return p;
        }

        /// <summary>The lava vent (16 x 16 floor tile): 0 asleep (a dull red crack), 1 waking (the crack bright, the
        /// floor round it glowing, bubbles over it: the tell, 0.7 s).</summary>
        static Px VentTile(int f)
        {
            var p = BasaltTile(2, true);
            float hot = f == 1 ? 1.5f : 0.7f;
            CdCrack(p, 3, hot, new Vector2(8, 15.5f), new Vector2(7, 12), new Vector2(9, 9), new Vector2(7, 5));
            CdCrack(p, 3, hot * 0.8f, new Vector2(7, 12), new Vector2(4, 11));
            CdCrack(p, 3, hot * 0.8f, new Vector2(9, 9), new Vector2(12, 8));
            p.Rect(6, 15, 4, 1, f == 1 ? CdLvLL : CdLvD);
            return p;
        }

        /// <summary>The bubbles over a waking vent and the column it throws (16 x 52): f 0 = the bubbles only,
        /// 1 / 2 = the column of lava 3 tiles tall, spray at the top.</summary>
        static Px VentColumnPx(int f)
        {
            var p = new Px(16, 52);
            if (f == 0)
            {
                p.Disc(6f, 2f, 1.5f, CdLvL); p.Disc(10f, 4f, 1.2f, CdLvM); p.Disc(8f, 7f, 1f, CdLvL); p.Set(8, 7, CdLvLL);
                return p;
            }
            for (int y = 0; y < 48; y++)
            {
                float w = 4.2f - y * 0.03f + Mathf.Sin(y * 0.5f + f * 2f) * 0.8f;
                for (int x = 0; x < 16; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - 8f);
                    if (d > w) continue;
                    float v = 1f - d / w + Mathf.Sin(y * 0.7f + f * 3f) * 0.15f;
                    p.Set(x, y, v > 0.7f ? CdLvLL : v > 0.42f ? CdLvL : v > 0.2f ? CdLvM : CdLvD);
                }
            }
            for (int k = 0; k < 10; k++) { int x = 2 + (int)(N(k, f, 40) * 12f), y = 44 + (int)(N(k, f + 3, 40) * 7f); p.Set(x, y, k % 2 == 0 ? CdLvL : CdLvM); }
            p.Outline(CdFireOl);
            return p;
        }

        // ----------------------------------------------------------------------------------------------- helper items

        /// <summary>Obsidian Boots (16 x 16 icon, the boots about 11 x 12 like the other boots): black volcanic glass
        /// with a violet sheen, a seam of ember at the sole.</summary>
        static Px ObsidianBootsPx()
        {
            var p = new Px(16, 16);
            void Boot(int ox, int oy, bool back)
            {
                Color32 b = back ? Mul(CdObs, 0.8f) : CdObs;
                p.Rect(ox, oy + 3, 4, 7, b);                     // the shaft
                p.Rect(ox, oy + 1, 7, 3, b);                     // the foot
                p.Set(ox + 7, oy + 1, b); p.Set(ox + 7, oy + 2, b);
                p.Rect(ox - 1, oy + 9, 6, 2, back ? CdObs : CdObsL);   // the cuff
                if (!back)
                {
                    p.Line(ox + 1, oy + 8, ox + 1, oy + 4, CdObsL); p.Set(ox + 1, oy + 7, CdObsH);
                    p.Line(ox + 4, oy + 3, ox + 6, oy + 3, CdObsL); p.Set(ox + 5, oy + 3, CdObsH);
                }
                for (int x = ox; x <= ox + 7; x++) p.Set(x, oy, back ? CdLvD : CdLvM);     // the ember seam at the sole
                if (!back) p.Set(ox + 3, oy, CdLvL);
            }
            Boot(7, 4, true);
            Boot(4, 3, false);
            p.Outline(CdOl);
            return p;
        }

        /// <summary>The Frost Flask (12 x 15 icon, also its sprite when thrown): a round glass flask of blue frost, a
        /// cork, rime on the glass.</summary>
        static Px FrostFlaskPx()
        {
            var p = new Px(12, 15);
            p.Disc(6f, 5f, 4.8f, CdGlass);
            p.Disc(6f, 4.4f, 4f, CdIce); p.Ellipse(6f, 2.6f, 3.4f, 1.8f, CdIceD);
            p.Rect(4, 9, 4, 3, CdGlass); p.Rect(5, 9, 2, 2, CdIce);
            p.Rect(4, 12, 4, 2, CdCork); p.Set(4, 13, Mul(CdCork, 0.7f));
            p.Set(3, 7, CdIceL); p.Set(4, 8, CdIceL); p.Set(3, 6, CdIceL); p.Set(8, 3, CdIceL); p.Set(7, 6, CdIceL);
            p.Set(2, 4, Px.C(255, 255, 255)); p.Set(9, 5, CdIceL);
            var q = Padded(p, 1);
            q.Outline(CdOl);
            return q;
        }

        /// <summary>The frost bridge a Frost Flask leaves on the lava (48 x 10): a slab of black glass rimmed with
        /// frost, lasts 8 s.</summary>
        static Px FrostBridgePx()
        {
            var p = new Px(48, 10);
            for (int x = 0; x < 48; x++)
            {
                int top = 7 + (int)(N(x / 2, 0, 61) * 2f);
                for (int y = 1; y <= top; y++) p.Set(x, y, y >= top - 1 ? CdIceL : y >= top - 2 ? CdIce : CdRock(x, y, 0.8f + y * 0.05f, 62));
                if (N(x, 1, 63) > 0.7f) p.Set(x, top + 1, CdIceL);
                p.Set(x, 1, CdIceD);
            }
            p.Outline(CdOl);
            return p;
        }

        /// <summary>The frost bridge as the game shows it (48 x 16, its top at the lava's crest): 0 set, 1 breaking up
        /// (cracked through, lava glowing in the cracks: its last second).</summary>
        static Px FrostBridgeFrame(int f)
        {
            var b = FrostBridgePx();
            var p = new Px(48, 16);
            for (int y = 0; y < b.h; y++) for (int x = 0; x < 48; x++) { var c = b.Get(x, y); if (c.a > 0) p.Set(x, y + 5, c); }
            if (f == 1)
                foreach (int cx in new[] { 9, 22, 35 })
                    for (int y = 6; y < 15; y++) { int x = cx + (int)(Mathf.Sin(y * 1.3f + cx) * 1.5f); if (p.Opaque(x, y)) { p.Set(x, y, y % 3 == 0 ? CdLvL : CdLvM); } }
            return p;
        }

        // Cinderfall Caldera: basalt to stand on (its top ashy), basalt shadowed behind, scorched timber, black glass spikes.
        static readonly Pal Basalt = new Pal
        {
            b = C(64, 55, 55), d = C(42, 35, 37), l = C(92, 81, 77), deep = C(24, 19, 21),
            top = C(116, 108, 104), topL = C(160, 152, 144), topD = C(74, 68, 66),
            rock = C(46, 34, 34), rockD = C(30, 22, 24), rockL = C(70, 52, 48), rockDeep = C(14, 10, 12),
            bg = C(34, 24, 24), bgD = C(22, 15, 16), bgL = C(52, 34, 30),
            wood = C(92, 58, 42), woodD = C(52, 30, 24), woodL = C(134, 86, 58),
            spike = C(30, 24, 40), spikeD = C(14, 10, 20), spikeL = C(84, 66, 120), spikeTip = C(255, 150, 60),
            style = 1, basalt = true
        };

        /// <summary>A tile of basalt ground for the tile set: column rock (BasaltTile, plain), its open faces edged.</summary>
        static Px BasaltGround(int mask, int v, Pal p)
        {
            // (the plain columns only: a glowing seam in every other cell repeats too plainly - the seams are the vents')
            var px = BasaltTile(v == 0 ? 0 : 2, (mask & 1) != 0);
            Edges(px, mask, p, p.deep);
            return px;
        }

        /// <summary>Everything of the Caldera's that is drawn (bosses and items: their own steps).</summary>
        static void CalderaArt()
        {
            var foot = new Vector2(0.5f, 0f);
            for (int f = 0; f < 4; f++) Save(SalamanderPx(f), $"Sprites/Enemies/salamander_{f}", foot);
            Save(MagmaGlobPx(), "Sprites/Enemies/magmaglob", PCenter);
            for (int f = 0; f < 4; f++) Save(MagmaScorpionPx(f), $"Sprites/Enemies/scorpion_{f}", foot);
            // the lava: four columns (its pattern runs over four cells) of four frames, lavatop_ / lava_ (column * 4 + frame)
            for (int c = 0; c < 4; c++) for (int f = 0; f < 4; f++) { Save(LavaTile(f, true, c), $"Sprites/Traps/lavatop_{c * 4 + f}", PCenter); Save(LavaTile(f, false, c), $"Sprites/Traps/lava_{c * 4 + f}", PCenter); }
            for (int f = 0; f < 3; f++) Save(CrustTile(f), $"Sprites/Traps/lavacrust_{f}", new Vector2(0.5f, 0f));
            for (int f = 0; f < 2; f++) Save(FrostBridgeFrame(f), $"Sprites/Traps/frostbridge_{f}", new Vector2(0.5f, 0f));
            Save(RaftPx(), "Sprites/Traps/raft", new Vector2(0.5f, 16f / 32f));
            for (int f = 0; f < 3; f++) Save(MagmaWavePx(f), $"Sprites/Bosses/magmawave_{f}", new Vector2(0.5f, 0f));
            for (int f = 0; f < 2; f++) Save(VentTile(f), $"Sprites/Traps/lavavent_{f}", PCenter);
            Save(VentColumnPx(0), "Sprites/Traps/lavabubbles", foot);
            for (int f = 1; f < 3; f++) Save(VentColumnPx(f), $"Sprites/Traps/lavacolumn_{f - 1}", foot);
            // the bosses: the Cinder Tortoise (the outline under its feet 3 px up the picture) and its lava bombs and their marks; Ashwing
            // (its body a little above its middle: the heap is lifted back down by Ashwing itself) and its embers
            for (int f = 0; f < 8; f++) Save(CinderTortoisePose(f), $"Sprites/Bosses/cindertortoise_{f}", new Vector2(0.5f, 3f / 96f));
            Save(LavaBombPx(), "Sprites/Bosses/lavabomb", PCenter);
            Save(LavaMarkPx(), "Sprites/Bosses/lavamark", foot);
            for (int f = 0; f < 6; f++) Save(AshwingPose(f), $"Sprites/Bosses/ashwing_{f}", AshwingPivot(f));
            for (int f = 0; f < 6; f++) Save(AshwingReborn(AshwingPose(f)), $"Sprites/Bosses/ashwingreborn_{f}", AshwingPivot(f));
            Save(AshEmberPx(), "Sprites/Bosses/ashember", PCenter);
            Save(StarboltPx(), "Sprites/Bosses/starbolt", new Vector2(0.5f, 0.2f));
            // the helper items
            Save(ObsidianBootsPx(), "Sprites/Items/obsidianboots", PItem);
            Save(FrostFlaskPx(), "Sprites/Items/frostflask", PItem);
            // the achievements' badges: each boss whole, a pixel in every four
            Save(BadgeFit(CinderTortoisePose(0), C(46, 22, 16)), "UI/ach_boss_cindertortoise", PCenter);
            Save(BadgeFit(AshwingPose(0), C(34, 26, 26)), "UI/ach_boss_ashwing", PCenter);
            CalderaBanner();
            MirrormereBanner();
        }

        /// <summary>A badge of the whole picture: what is drawn of it, a pixel in every 'step', fitted to 22 x 22.</summary>
        static Px BadgeFit(Px src, Color32 ground)
        {
            int x0 = src.w, y0 = src.h, x1 = -1, y1 = -1;
            for (int y = 0; y < src.h; y++) for (int x = 0; x < src.w; x++)
                if (src.Get(x, y).a > 0) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            int w = x1 - x0 + 1, h = y1 - y0 + 1, step = Mathf.CeilToInt(Mathf.Max(w, h) / 22f);
            return Badge(src, x0, y0, w / step * step, h / step * step, step, ground);
        }

        /// <summary>The Challenge row's banner: black basalt and lava - columns of basalt at the ends, lava along the
        /// bottom with a crust on it, embers rising, a salamander's head out of the lava.</summary>
        static void CalderaBanner()
        {
            var p = BannerBase(C(70, 30, 22), C(26, 18, 18), C(255, 140, 40), 13);
            BothEnds((X, right) =>
            {
                // basalt columns at the very end, their tops at three heights
                for (int k = 0; k < (right ? 4 : 3); k++)
                {
                    int top = BH - 3 - (k * 7) % 12;
                    for (int y = 2; y <= top; y++)
                        for (int i = 0; i < 5; i++)
                        {
                            int x = X(3 + k * 6 + i);
                            p.Set(x, y, i == 0 ? CdBsDD : i == 4 ? CdBsD : (y + k) % 9 == 0 ? CdBsD : i == 1 ? CdBsL : CdBsM);
                        }
                }
                // lava along the bottom, brighter at its top, and a crust floating on it
                for (int dx = right ? 28 : 22; dx < (right ? 120 : 70); dx++)
                {
                    int x = X(dx);
                    float w = Mathf.Sin(dx * 0.5f) * 0.6f;
                    p.Set(x, 2, CdLvD); p.Set(x, 3, CdLvM); p.Set(x, 4, w > 0.2f ? CdLvL : CdLvM);
                    if (dx % 11 == 3) p.Set(x, 5, CdLvLL);
                }
                for (int i = 0; i < 6; i++) { int x = X(right ? 48 + i : 40 + i); p.Set(x, 4, CdBsM); p.Set(x, 5, i == 0 || i == 5 ? CdBsD : CdBsL); }
                // embers rising
                foreach (var (dx, y) in new[] { (30, 9), (36, 14), (44, 11), (52, 19), (61, 8), (70, 16), (84, 12), (96, 21), (104, 10) })
                {
                    if (!right && dx > 64) continue;
                    p.Set(X(dx), y, (dx + y) % 3 == 0 ? CdPhY : CdPhO);
                }
                // a salamander's head out of the lava
                if (right)
                {
                    int x = X(76);
                    for (int i = 0; i < 5; i++) { p.Set(x + i, 5, CdPhR); p.Set(x + i, 6, i == 4 ? CdLvL : CdPhR); }
                    p.Set(x + 3, 7, CdPhR); p.Set(x + 2, 7, CdPhR); p.Set(x + 3, 6, CdOl);
                }
            });
            Save(p, "UI/challenge_caldera", PCenter);
        }

        /// <summary>The mark on the floor where a lava bomb will come down (16 x 6): a ring of glowing cracks.</summary>
        static Px LavaMarkPx()
        {
            var p = new Px(16, 6);
            p.Ellipse(8f, 2f, 7.5f, 2.2f, CdLvD);
            p.Ellipse(8f, 2f, 5.6f, 1.5f, Px.Clear);
            p.Ellipse(8f, 2f, 2.2f, 0.9f, CdLvM);
            foreach (var (x, y) in new[] { (2, 2), (13, 2), (8, 0), (8, 4), (5, 1), (11, 3) }) p.Set(x, y, CdLvL);
            return p;
        }

        /// <summary>An ember of Ashwing's fan (6 x 6).</summary>
        static Px AshEmberPx()
        {
            var p = new Px(6, 6);
            p.Disc(3f, 3f, 2.4f, CdPhO); p.Disc(2.6f, 3.4f, 1.3f, CdPhY); p.Set(2, 3, CdPhW);
            return p;
        }

        /// <summary>A star of reborn Ashwing's starfall (10 x 22): a blue-white head falling straight down, its tail of
        /// blue fire streaming up behind it, sparks shed off the tail.</summary>
        static Px StarboltPx()
        {
            var p = new Px(10, 22);
            Color32 w = C(225, 245, 255), pale = C(130, 200, 255), blue = C(55, 120, 235), deep = C(35, 60, 170);
            for (int y = 4; y < 22; y++)
            {
                float t = (y - 4) / 17f;                                      // 0 at the head, 1 at the tail's end
                float r = Mathf.Lerp(3.2f, 0.6f, t) + Mathf.Sin(y * 1.3f) * 0.35f * t;
                Color32 c = t < 0.25f ? pale : t < 0.6f ? blue : deep;
                p.Ellipse(5f + Mathf.Sin(y * 0.7f) * 0.6f * t, y, r, 0.8f, c);
            }
            p.Disc(5f, 4f, 3.4f, blue); p.Disc(5f, 4.2f, 2.5f, pale); p.Disc(5f, 4f, 1.4f, w);
            foreach (var (x, y) in new[] { (1, 12), (8, 15), (2, 18), (7, 20) }) p.Set(x, y, pale);
            p.Outline(C(20, 26, 70));
            return p;
        }

        // ------------------------------------------------------------------------------------------------------ review

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewCaldera -previewOut dir.</summary>
        public static void PreviewCaldera()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/CalderaPreview";
            System.IO.Directory.CreateDirectory(dir);
            string P(string n) => System.IO.Path.Combine(dir, n + ".png");
            for (int f = 0; f < 4; f++) AutoShade(SalamanderPx(f)).Save(P($"a_salamander_{f}"));
            MagmaGlobPx().Save(P("a_magmaglob"));
            for (int f = 0; f < 4; f++) AutoShade(MagmaScorpionPx(f)).Save(P($"b_scorpion_{f}"));
            for (int f = 0; f < 8; f++) CinderTortoisePose(f).Save(P($"c_tortoise_{f}"));
            LavaBombPx().Save(P("c_lavabomb"));
            for (int f = 0; f < 6; f++) AshwingPose(f).Save(P($"d_ashwing_{f}"));
            for (int f = 0; f < 6; f++) AshwingReborn(AshwingPose(f)).Save(P($"d_ashwingreborn_{f}"));
            StarboltPx().Save(P("d_starbolt"));
            for (int v = 0; v < 4; v++) { BasaltTile(v, false).Save(P($"e_basalt_{v}")); BasaltTile(v, true).Save(P($"e_basalttop_{v}")); }
            for (int c = 0; c < 4; c++) for (int f = 0; f < 4; f++) { LavaTile(f, true, c).Save(P($"e_lavatop_{c}_{f}")); LavaTile(f, false, c).Save(P($"e_lava_{c}_{f}")); }
            for (int f = 0; f < 3; f++) MagmaWavePx(f).Save(P($"h_magmawave_{f}"));
            for (int f = 0; f < 3; f++) CrustTile(f).Save(P($"e_crust_{f}"));
            RaftPx().Save(P("e_raft"));
            for (int f = 0; f < 2; f++) VentTile(f).Save(P($"f_vent_{f}"));
            for (int f = 0; f < 3; f++) VentColumnPx(f).Save(P($"f_ventcolumn_{f}"));
            ObsidianBootsPx().Save(P("g_obsidianboots"));
            FrostFlaskPx().Save(P("g_frostflask"));
            FrostBridgePx().Save(P("g_frostbridge"));
            UnityEditor.EditorApplication.Exit(0);
        }
    }
}

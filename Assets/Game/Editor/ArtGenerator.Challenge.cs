using System;
using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The Challenge list's rows: one banner for each area (350 x 31, shown at twice its size behind a boss's name),
    /// so that a row says at a glance which area its boss guards. Each is the area's own colours, darker in the
    /// middle where the name goes, with that area's things at its two ends - webs and vines, cracks of lava, storm
    /// clouds, icicles, glowing mushrooms, gears, glyphs, crystals, waves, the gold of the last hall. And the
    /// chevron that points at the row in focus. First versions only: every file is the user's from then on.
    /// </summary>
    public static partial class ArtGenerator
    {
        const int BW = 350, BH = 31;

        static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, Mathf.Clamp01(t));

        /// <summary>The ground of a banner: a gradient from 'bottom' to 'top', a little grain, darker in the middle
        /// (where the name is written), a dark rim and a thin line of 'edge' just inside it.</summary>
        static Px BannerBase(Color32 top, Color32 bottom, Color32 edge, int seed)
        {
            var p = new Px(BW, BH);
            for (int y = 0; y < BH; y++)
                for (int x = 0; x < BW; x++)
                {
                    var c = Mix(bottom, top, y / (float)(BH - 1));
                    // the middle third is shaded, smoothly, so the name reads
                    float mid = 1f - Mathf.Abs(x - BW * 0.5f) / (BW * 0.5f);
                    c = Mix(c, C(8, 8, 14), Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((mid - 0.25f) / 0.5f)) * 0.45f);
                    if (N(x, y + seed * 97, 3) < 0.06f) c = Mix(c, C(0, 0, 0), 0.18f);
                    else if (N(x, y + seed * 97, 5) < 0.05f) c = Mix(c, C(255, 255, 255), 0.06f);
                    p.Set(x, y, c);
                }
            var rim = C(10, 8, 14);
            p.Rect(0, 0, BW, 1, rim); p.Rect(0, BH - 1, BW, 1, rim); p.Rect(0, 0, 1, BH, rim); p.Rect(BW - 1, 0, 1, BH, rim);
            p.Rect(1, BH - 2, BW - 2, 1, edge); p.Rect(1, 1, BW - 2, 1, Mix(edge, rim, 0.45f));
            p.Rect(1, 1, 1, BH - 2, Mix(edge, rim, 0.3f)); p.Rect(BW - 2, 1, 1, BH - 2, Mix(edge, rim, 0.3f));
            return p;
        }

        /// <summary>Both ends of a banner: 'draw' is called with x running from the end inwards (0 at the rim) and a
        /// function that turns that into a column on the left end or on the right end.</summary>
        static void BothEnds(Action<Func<int, int>, bool> draw)
        {
            draw(x => x, false);
            draw(x => BW - 1 - x, true);
        }

        /// <summary>
        /// The lock on a Challenge row whose boss has not been met yet (ChallengeLocks): an iron padlock the size of a
        /// boss's badge (24 px) - a rounded shackle, a body lit from the top left, rivets at its corners, a keyhole.
        /// </summary>
        static void ChallengeLockArt()
        {
            const int S = 24;
            var p = new Px(S, S);
            Color32 bodyHi = C(150, 156, 172), body = C(104, 110, 128), bodyLo = C(70, 74, 92), line = C(18, 14, 22),
                    shHi = C(190, 194, 206), sh = C(140, 146, 160), shLo = C(92, 96, 112), hole = C(20, 16, 26), rivet = C(170, 174, 188);
            void At(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < S && y < S) p.Set(x, S - 1 - y, c); }      // (drawn from the top down)
            bool Drawn(int x, int y) => x >= 0 && y >= 0 && x < S && y < S && p.Opaque(x, S - 1 - y);
            // the shackle: an arch three pixels thick
            float cx = 11.5f, cy = 9.5f, rOut = 6.2f, rIn = 3.4f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (y + 0.5f <= cy && d >= rIn && d <= rOut) At(x, y, dx < -1f ? shHi : dx > 2.5f ? shLo : sh);
                    if (y + 0.5f > cy && y < 12 && Mathf.Abs(dx) >= rIn && Mathf.Abs(dx) <= rOut) At(x, y, dx < 0f ? shHi : shLo);
                }
            // the body, its corners cut
            int x0 = 4, x1 = 19, y0 = 11, y1 = 21;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if ((x == x0 || x == x1) && (y == y0 || y == y1)) continue;
                    At(x, y, y == y0 + 1 || x == x0 + 1 ? bodyHi : (y >= y1 - 1 || x >= x1 - 1 ? bodyLo : body));
                }
            // the keyhole: a round head, a slot that widens a little at its foot
            int[,] keyhole = { {11,13},{12,13},{10,14},{11,14},{12,14},{13,14},{10,15},{11,15},{12,15},{13,15},{11,16},{12,16},{11,17},{12,17},{10,18},{11,18},{12,18},{13,18} };
            for (int i = 0; i < keyhole.GetLength(0); i++) At(keyhole[i, 0], keyhole[i, 1], hole);
            At(6, 13, rivet); At(17, 13, rivet); At(6, 19, rivet); At(17, 19, rivet);
            // a dark line round it all
            var edge = new System.Collections.Generic.List<Vector2Int>();
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    if (!Drawn(x, y) && (Drawn(x + 1, y) || Drawn(x - 1, y) || Drawn(x, y + 1) || Drawn(x, y - 1))) edge.Add(new Vector2Int(x, y));
            foreach (var e in edge) At(e.x, e.y, line);
            Save(p, "UI/challenge_lock", PCenter);
        }

        static void ChallengeBannerArt()
        {
            // Mossroot: a mossy cave - vines hanging from the top, grass and little mushrooms below, a web in a corner
            {
                var p = BannerBase(C(48, 62, 40), C(26, 34, 22), C(116, 160, 74), 1);
                BothEnds((X, right) =>
                {
                    // a fringe of moss along the top
                    for (int mx = 2; mx < (right ? 96 : 52); mx++)
                    {
                        int h = 2 + (int)(N(mx, 3, 11) * 3f);
                        for (int i = 0; i < h; i++) p.Set(X(mx), BH - 3 - i, i == h - 1 ? C(60, 100, 40) : C(84, 136, 54));
                    }
                    // thick vines hanging from it, leaves on them
                    foreach (var (vx, len) in new[] { (5, 17), (12, 10), (20, 21), (29, 8), (42, 15), (55, 9), (70, 13), (86, 6) })
                    {
                        if (!right && vx > 30) continue;
                        for (int i = 0; i < len; i++)
                        {
                            int x = X(vx + (int)(Mathf.Sin(i * 0.5f) * 1.2f));
                            p.Set(x, BH - 3 - i, C(70, 112, 44)); p.Set(x + 1, BH - 3 - i, C(46, 80, 32));
                            if (i % 4 == 2) { p.Set(x - 1, BH - 3 - i, C(140, 196, 84)); p.Set(x - 2, BH - 2 - i, C(110, 170, 66)); }
                            if (i % 4 == 0 && i > 0) { p.Set(x + 2, BH - 3 - i, C(140, 196, 84)); p.Set(x + 3, BH - 2 - i, C(110, 170, 66)); }
                        }
                    }
                    for (int gx = 3; gx < (right ? 70 : 34); gx += 3)
                    {
                        int h = 2 + (gx * 7) % 4;
                        for (int i = 0; i < h; i++) p.Set(X(gx + (i == h - 1 ? 1 : 0)), 2 + i, i == h - 1 ? C(140, 196, 82) : C(80, 126, 52));
                    }
                    if (right)
                    {
                        foreach (var mx in new[] { 18, 30, 46 })
                        {
                            p.Rect(X(mx), 2, 2, 5, C(214, 200, 170));
                            p.Ellipse(X(mx) + 0.5f, 7.5f, 3.6f, 2f, C(190, 70, 60));
                            p.Set(X(mx) - 1, 8, C(250, 230, 210)); p.Set(X(mx) + 2, 7, C(250, 230, 210));
                        }
                        // a web in the top corner
                        var web = C(210, 210, 220);
                        foreach (var (ex, ey) in new[] { (26, 0), (18, -9), (8, -15), (0, -18) }) p.Line(X(2), BH - 3, X(2 + ex), BH - 3 + ey, web);
                        foreach (int r in new[] { 7, 13, 19 })
                            for (int a = 0; a <= 90; a += 6) p.Set(X(2 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * r)), BH - 3 - Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * r * 0.75f), C(170, 170, 185));
                    }
                });
                Save(p, "UI/challenge_mossroot", PCenter);
            }
            // Emberdeep: a forge wall - rivets along the top, cracks of lava glowing along the bottom, embers in the air
            {
                var p = BannerBase(C(70, 40, 32), C(36, 20, 18), C(200, 110, 50), 2);
                for (int x = 10; x < BW - 8; x += 22) { p.Set(x, BH - 4, C(150, 120, 100)); p.Set(x + 1, BH - 4, C(90, 70, 60)); }
                BothEnds((X, right) =>
                {
                    int reach = right ? 90 : 60;
                    int y = 3;
                    for (int x = 2; x < reach; x++)
                    {
                        if (x % 6 == 0) y = 2 + (x * 13) % 4;
                        p.Set(X(x), y, C(255, 200, 80)); p.Set(X(x), y + 1, C(240, 110, 40));
                        if (x % 3 == 0) p.Set(X(x), y + 2, C(150, 60, 30));
                    }
                    foreach (var (bx, by) in new[] { (8, 9), (20, 6), (34, 11), (52, 8), (70, 12) })
                        if (bx < reach) { p.Line(X(bx), by, X(bx + 3), by + 4, C(200, 90, 40)); p.Set(X(bx + 3), by + 4, C(255, 180, 70)); }
                    foreach (var (ex, ey) in new[] { (12, 18), (27, 22), (45, 15), (63, 24), (80, 19) })
                        if (ex < reach) p.Set(X(ex), ey, C(255, 170, 60));
                    // a block of brick at the very end
                    for (int by = 4; by < BH - 4; by += 5) p.Rect(right ? BW - 9 : 2, by, 7, 1, C(30, 16, 14));
                });
                Save(p, "UI/challenge_emberdeep", PCenter);
            }
            // Sunfall: storm over the cliffs - heavy clouds at both ends, a bolt of lightning, streaks of rain
            {
                var p = BannerBase(C(70, 66, 120), C(38, 36, 72), C(170, 160, 230), 3);
                for (int x = 6; x < BW - 6; x += 7)
                    if (x < 90 || x > BW - 110) p.Line(x, 4 + (x * 5) % 9, x - 2, 4 + (x * 5) % 9 + 5, C(120, 120, 180));
                BothEnds((X, right) =>
                {
                    foreach (var (cx, cy, r) in new[] { (8f, 26f, 7f), (20f, 28f, 8f), (34f, 26f, 6f), (46f, 28f, 7f), (60f, 27f, 5f) })
                    {
                        if (!right && cx > 36f) continue;
                        p.Disc(X((int)cx), cy, r, C(96, 90, 140)); p.Disc(X((int)cx) + (right ? 1 : -1), cy + 1.5f, r * 0.6f, C(136, 130, 180));
                    }
                    if (right)
                    {
                        int x = 40, y = 20;
                        foreach (var (dx, dy) in new[] { (-4, -5), (3, -2), (-5, -6), (4, -3), (-3, -4) })
                        {
                            p.Line(X(x), y, X(x + dx), y + dy, C(255, 250, 200)); p.Line(X(x) + 1, y, X(x + dx) + 1, y + dy, C(200, 190, 255));
                            x += dx; y += dy;
                        }
                    }
                });
                Save(p, "UI/challenge_sunfall", PCenter);
            }
            // Frostdeep: icicles hanging from the top, drifts of snow along the bottom, frost on the rivets
            {
                var p = BannerBase(C(54, 80, 110), C(26, 40, 62), C(170, 220, 250), 4);
                BothEnds((X, right) =>
                {
                    int reach = right ? 100 : 60;
                    for (int ix = 4; ix < reach; ix += 5)
                    {
                        int len = 3 + (ix * 11) % 7;
                        for (int i = 0; i < len; i++) { p.Set(X(ix), BH - 3 - i, i == len - 1 ? C(250, 255, 255) : C(180, 225, 250)); if (i < len / 2) p.Set(X(ix + 1), BH - 3 - i, C(120, 180, 220)); }
                    }
                    p.Ellipse(X(right ? 26 : 14), 1f, right ? 26f : 14f, 5f, C(220, 236, 250));
                    p.Ellipse(X(right ? 58 : 34), 0.5f, right ? 14f : 8f, 3.5f, C(200, 224, 245));
                    for (int sx = 6; sx < reach; sx += 9) p.Set(X(sx), 10 + (sx * 7) % 12, C(240, 250, 255));
                });
                Save(p, "UI/challenge_frost", PCenter);
            }
            // Sporegloom: a dark wood of fungus - glowing mushrooms at the ends, spores drifting
            {
                var p = BannerBase(C(46, 34, 70), C(22, 16, 36), C(130, 240, 210), 5);
                BothEnds((X, right) =>
                {
                    foreach (var (mx, h, r) in new[] { (10, 10, 6f), (24, 6, 4f), (42, 14, 7f), (60, 8, 4.5f), (78, 11, 5.5f), (94, 5, 3f) })
                    {
                        if (!right && mx > 30) continue;
                        int x0 = X(mx);
                        // the glow it gives off
                        for (int a = 0; a < 360; a += 20) for (float rr = r + 1f; rr < r + 3.5f; rr += 1f) p.Set(x0 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * rr), 2 + h + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * rr * 0.6f), C(40, 70, 80));
                        p.Rect(x0, 2, 2, h, C(214, 204, 184)); p.Rect(x0 + 1, 2, 1, h, C(170, 160, 140));
                        for (int a = 0; a <= 180; a += 6) p.Line(x0 + 1, 2 + h, x0 + 1 + Mathf.RoundToInt(Mathf.Cos(a * Mathf.Deg2Rad) * r), 2 + h + Mathf.RoundToInt(Mathf.Sin(a * Mathf.Deg2Rad) * r * 0.65f), C(110, 72, 166));
                        p.Line(x0 + 1 - (int)r, 2 + h, x0 + 1 + (int)r, 2 + h, C(70, 44, 110));
                        foreach (var (sx, sy) in new[] { (-2, 2), (2, 3), (0, 1), (3, 1) }) if (Mathf.Abs(sx) < r) p.Set(x0 + 1 + sx, 2 + h + sy, C(130, 255, 220));
                    }
                    foreach (var (sx, sy) in new[] { (14, 20), (30, 25), (48, 18), (66, 23), (84, 16), (96, 26) })
                        if (right || sx < 40) { p.Set(X(sx), sy, C(150, 255, 210)); p.Set(X(sx) + 1, sy, C(80, 180, 150)); }
                });
                Save(p, "UI/challenge_sporegloom", PCenter);
            }
            // Gearworks: brass plate - rivets along both edges, great gears turning half out of the ends
            {
                var p = BannerBase(C(84, 70, 46), C(44, 36, 26), C(220, 180, 100), 6);
                for (int x = 6; x < BW - 4; x += 12) { p.Set(x, BH - 4, C(230, 200, 140)); p.Set(x, 3, C(230, 200, 140)); p.Set(x + 1, BH - 5, C(60, 46, 30)); p.Set(x + 1, 2, C(60, 46, 30)); }
                BothEnds((X, right) =>
                {
                    foreach (var (gx, gy, r) in new[] { (6f, 15f, 11f), (right ? 30f : 22f, right ? 8f : 25f, right ? 7f : 5f) })
                    {
                        int cx = X((int)gx);
                        for (int a = 0; a < 360; a += 30) p.Disc(cx + Mathf.Cos(a * Mathf.Deg2Rad) * r, gy + Mathf.Sin(a * Mathf.Deg2Rad) * r, 1.6f, C(150, 120, 70));
                        p.Disc(cx, gy, r - 0.5f, C(120, 96, 56)); p.Disc(cx, gy, r * 0.35f, C(44, 36, 26)); p.Disc(cx - 1, gy + 1, r * 0.15f, C(200, 170, 110));
                    }
                    for (int i = 0; i < 6; i++) p.Line(X(40 + i * 4), 3, X(43 + i * 4), BH - 4, i % 2 == 0 ? C(70, 58, 38) : C(56, 46, 30));
                });
                Save(p, "UI/challenge_gearworks", PCenter);
            }
            // Sandsunk: a tomb wall - a band of blue and gold near the top, rows of glyphs at the ends, sand drifted in
            {
                var p = BannerBase(C(120, 92, 56), C(70, 50, 30), C(240, 200, 110), 7);
                for (int x = 2; x < BW - 2; x++) { p.Set(x, BH - 5, x % 6 < 3 ? C(50, 80, 150) : C(220, 180, 80)); p.Set(x, BH - 6, C(60, 44, 26)); }
                BothEnds((X, right) =>
                {
                    int reach = right ? 100 : 56;
                    for (int gx = 6; gx < reach; gx += 8)
                        for (int row = 0; row < 2; row++)
                        {
                            int y = 8 + row * 9, k = (gx * 3 + row * 5) % 4;
                            var g = C(60, 42, 24);
                            switch (k)
                            {
                                case 0: p.Rect(X(gx), y, 1, 5, g); p.Rect(X(gx) - 1, y + 4, 3, 1, g); break;          // a staff
                                case 1: p.Ellipse(X(gx), y + 2, 2f, 2f, g); p.Set(X(gx), y + 2, C(120, 92, 56)); break;  // an eye
                                case 2: p.Line(X(gx) - 2, y, X(gx), y + 4, g); p.Line(X(gx), y + 4, X(gx) + 2, y, g); break;   // a bird
                                default: p.Rect(X(gx) - 1, y + 1, 3, 3, g); p.Set(X(gx), y + 4, g); break;               // an ankh-ish mark
                            }
                        }
                    p.Ellipse(X(right ? 30 : 16), 0.5f, right ? 34f : 18f, 4f, C(214, 176, 112));
                });
                Save(p, "UI/challenge_sandsunk", PCenter);
            }
            // Geode: a hollow of crystal - clusters of crystal growing in from the ends, glints
            {
                var p = BannerBase(C(36, 40, 84), C(18, 20, 46), C(140, 220, 255), 8);
                BothEnds((X, right) =>
                {
                    foreach (var (cx, len, ang, w) in new[] { (7f, 24f, 80f, 4f), (16f, 17f, 58f, 3f), (3f, 14f, 105f, 2.6f), (24f, 11f, 70f, 2.2f), (38f, 19f, 72f, 3.2f), (50f, 12f, 55f, 2.4f), (64f, 9f, 85f, 1.8f), (78f, 14f, 68f, 2.4f) })
                    {
                        if (!right && cx > 20f) continue;
                        float a = (right ? 180f - ang : ang) * Mathf.Deg2Rad;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        float sx = X((int)cx);
                        for (int i = 0; i <= len; i++)
                        {
                            float t = i / len, r = Mathf.Lerp(w, 0.4f, t);
                            p.Disc(sx + d.x * i, 2 + d.y * i, r, t < 0.3f ? C(60, 120, 190) : t < 0.8f ? C(120, 210, 250) : C(220, 250, 255));
                        }
                    }
                    foreach (var (gx, gy) in new[] { (20, 22), (36, 14), (56, 24), (80, 18) })
                        if (right || gx < 30) { p.Set(X(gx), gy, C(255, 255, 255)); p.Set(X(gx) - 1, gy, C(150, 220, 255)); p.Set(X(gx) + 1, gy, C(150, 220, 255)); p.Set(X(gx), gy - 1, C(150, 220, 255)); p.Set(X(gx), gy + 1, C(150, 220, 255)); }
                });
                Save(p, "UI/challenge_geode", PCenter);
            }
            // Drowned Grotto: under the water - waves along the bottom, coral at the ends, bubbles rising
            {
                var p = BannerBase(C(26, 70, 86), C(12, 34, 48), C(110, 230, 220), 9);
                for (int x = 2; x < BW - 2; x++)
                {
                    int wy = 5 + Mathf.RoundToInt(Mathf.Sin(x * 0.18f) * 1.5f);
                    if (x < 110 || x > BW - 120) { p.Set(x, wy, C(110, 210, 220)); p.Set(x, wy - 1, C(40, 110, 130)); }
                }
                BothEnds((X, right) =>
                {
                    foreach (var (kx, kh) in new[] { (14, 20), (32, 14), (60, 22), (80, 12), (100, 17) })
                    {
                        if (!right && kx > 34) continue;
                        for (int i = 0; i < kh; i++) { int x = X(kx) + Mathf.RoundToInt(Mathf.Sin(i * 0.45f + kx) * 1.5f); p.Set(x, 2 + i, C(50, 140, 90)); p.Set(x + 1, 2 + i, C(30, 100, 66)); }
                    }
                    foreach (var (cx, h) in new[] { (8, 18), (24, 12), (46, 16), (70, 10) })
                    {
                        if (!right && cx > 30) continue;
                        int bx = X(cx);
                        p.Line(bx, 2, bx, 2 + h, C(230, 100, 110));
                        p.Line(bx, 2 + h / 2, bx + (right ? -4 : 4), 2 + h - 2, C(230, 100, 110));
                        p.Line(bx, 2 + h / 3, bx + (right ? 3 : -3), 2 + h / 2 + 2, C(200, 80, 96));
                        p.Set(bx, 2 + h, C(255, 170, 170));
                    }
                    foreach (var (bx, by, r) in new[] { (16f, 18f, 1.6f), (34f, 24f, 1.2f), (54f, 15f, 2f), (72f, 23f, 1.3f), (90f, 19f, 1f) })
                        if (right || bx < 40f) { int x = X((int)bx); p.Disc(x, by, r, C(150, 230, 240)); p.Disc(x, by, r - 0.8f, C(40, 100, 120)); p.Set(x - 1, (int)by + 1, C(240, 255, 255)); }
                });
                Save(p, "UI/challenge_grotto", PCenter);
            }
            // Briarwood Canopy: an old forest in the mist - mossy trunks at the ends, sprays of pointed leaves hanging
            // from the top edge, a long vine, ferns and a bramble at the foot
            {
                var p = BannerBase(C(70, 116, 104), C(30, 58, 50), C(150, 214, 112), 11);
                Color32 lb = C(76, 132, 84), ll = C(120, 174, 102), ld = C(48, 96, 68);
                void Leaf(float x0, float y0, float ang, float len, float wid)
                {
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    int r = (int)len + 2;
                    for (int y = (int)y0 - r; y <= y0 + r; y++)
                        for (int x = (int)x0 - r; x <= x0 + r; x++)
                        {
                            float dx = x + 0.5f - x0, dy = y + 0.5f - y0, u = dx * ca + dy * sa, v = -dx * sa + dy * ca;
                            if (u < 0f || u > len || y < 2 || y > BH - 3 || x < 2 || x > BW - 3) continue;
                            float half = wid * Mathf.Sin(Mathf.PI * Mathf.Pow(u / len, 0.8f));
                            if (Mathf.Abs(v) > half) continue;
                            float up = v * ca;
                            Color32 col = up > 0.25f ? ll : lb;
                            if (Mathf.Abs(v) > half - 0.9f && up <= 0.25f) col = ld;
                            p.Set(x, y, col);
                        }
                }
                void Trunk(int x0, int w)
                {
                    for (int y = 2; y < BH - 2; y++)
                        for (int k = 0; k < w; k++)
                        {
                            int x = x0 + k;
                            if (x < 2 || x > BW - 3) continue;
                            float u = (k + 0.5f) / w;
                            Color32 col = u < 0.25f ? C(104, 132, 110) : u > 0.7f ? C(50, 72, 64) : C(74, 100, 86);
                            if (k == w / 2 && (y / 3) % 2 == 0) col = C(44, 64, 58);                       // a furrow
                            if (u < 0.5f && N(k, y / 2, 31) > 0.55f) col = C(86, 140, 84);                 // moss
                            p.Set(x, y, col);
                        }
                }
                BothEnds((X, right) =>
                {
                    // trunks
                    if (right) { Trunk(X(12) - 8, 9); Trunk(X(64) - 5, 6); }
                    else { Trunk(X(5), 8); Trunk(X(46), 4); }
                    // leaf sprays from the top edge
                    foreach (var (sx, len) in new[] { (4, 7), (18, 10), (30, 6), (42, 9), (56, 7), (72, 11), (90, 6), (104, 8) })
                    {
                        if (!right && sx > 44) continue;
                        float x = X(sx), y = BH - 3, ang = -Mathf.PI / 2f + (right ? 0.25f : -0.25f);
                        for (int k = 0; k <= len; k++)
                        {
                            p.Set((int)x, (int)y, C(52, 72, 56));
                            if (k > 1 && k % 3 == 0) Leaf(x, y, ang + ((k / 3) % 2 == 0 ? 1f : -1f), 5f, 1.8f);
                            x += Mathf.Cos(ang); y += Mathf.Sin(ang);
                            ang += (-Mathf.PI / 2f - ang) * 0.1f;
                        }
                        Leaf(x, y, ang, 6f, 2f);
                    }
                    // a long vine
                    {
                        int vx = X(right ? 36 : 26);
                        for (int i = 0; i < 20; i++) { int x = vx + ((i / 4) % 2); p.Set(x, BH - 3 - i, C(56, 96, 60)); if (i % 5 == 3) Leaf(x, BH - 3 - i, -Mathf.PI / 2f + ((i / 5) % 2 == 0 ? 0.9f : -0.9f), 4f, 1.4f); }
                    }
                    // ferns at the foot
                    foreach (var fx in new[] { 14, 34, 60, 84 })
                    {
                        if (!right && fx > 36) continue;
                        int bx = X(fx);
                        foreach (var (ex, ey) in new[] { (-6, 5), (-3, 8), (3, 8), (6, 5) })
                        {
                            p.Line(bx, 2, bx + ex, 2 + ey, C(70, 128, 74));
                            p.Set(bx + ex, 2 + ey, C(120, 176, 98));
                            p.Set(bx + ex / 2, 2 + ey / 2 + 1, C(100, 160, 90));
                        }
                    }
                    // a bramble with white thorns
                    {
                        int bx = X(right ? 46 : 20);
                        for (int i = 0; i < 9; i++)
                        {
                            int x = bx + Mathf.RoundToInt(Mathf.Sin(i * 0.8f) * 2f), y = 2 + i;
                            p.Set(x, y, C(96, 64, 44)); p.Set(x + 1, y, C(74, 48, 34));
                            if (i % 3 == 1) p.Set(x + (i % 2 == 0 ? 2 : -1), y, C(236, 230, 204));
                        }
                    }
                });
                Save(p, "UI/challenge_briarwood", PCenter);
            }
            // Waxhive: warm amber - walls of comb at the ends, honey dripping from the top edge, a puddle below, a bee
            {
                var p = BannerBase(C(150, 96, 34), C(78, 44, 16), C(255, 206, 96), 12);
                Color32 wax = C(236, 196, 110), cap = C(204, 150, 62), honey = C(240, 164, 40), honeyL = C(255, 214, 100), hole = C(110, 64, 24);
                BothEnds((X, right) =>
                {
                    // comb: a block of six-sided cells at the very end
                    int cols = right ? 7 : 4;
                    for (int cx = 0; cx < cols; cx++)
                        for (int cy = 0; cy < 4; cy++)
                        {
                            float x = X(4 + cx * 6), y = 5 + cy * 7 + (cx % 2) * 3.5f;
                            if (y > BH - 4) continue;
                            for (int yy = (int)y - 3; yy <= y + 3; yy++)
                                for (int xx = (int)x - 3; xx <= x + 3; xx++)
                                {
                                    if (xx < 2 || xx > BW - 3 || yy < 2 || yy > BH - 3) continue;
                                    float dx = Mathf.Abs(xx + 0.5f - x), dy = Mathf.Abs(yy + 0.5f - y);
                                    float hex = Mathf.Max(dx * 0.866f + dy * 0.5f, dy);
                                    if (hex > 3.3f) continue;
                                    int k = cx * 5 + cy * 3;
                                    Color32 col = hex > 2.4f ? wax : k % 4 == 0 ? hole : k % 3 == 0 ? honey : cap;
                                    if (col.Equals(honey) && hex < 1.2f) col = honeyL;
                                    p.Set(xx, yy, col);
                                }
                        }
                    // honey dripping from the top edge
                    foreach (var (dx, len) in new[] { (30, 6), (38, 10), (47, 4), (58, 8), (72, 5), (86, 9), (100, 6) })
                    {
                        if (!right && dx > 48) continue;
                        int x = X(dx);
                        for (int i = 0; i < len; i++) { p.Set(x, BH - 3 - i, honey); if (i < len - 2) p.Set(x + 1, BH - 3 - i, C(200, 120, 30)); }
                        p.Set(x, BH - 3 - len, honey); p.Set(x + 1, BH - 3 - len, honey); p.Set(x, BH - 4 - len, honeyL);
                    }
                    // a puddle on the floor
                    { int x = X(right ? 54 : 34); for (int i = -6; i <= 6; i++) { p.Set(x + i, 2, honey); if (Mathf.Abs(i) < 4) p.Set(x + i, 3, i == -1 ? honeyL : honey); } }
                    // a bee
                    if (right)
                    {
                        int x = X(66), y = 18;
                        p.Set(x - 2, y + 3, C(230, 240, 255)); p.Set(x - 1, y + 3, C(230, 240, 255)); p.Set(x - 1, y + 4, C(230, 240, 255));
                        for (int i = -3; i <= 0; i++) { p.Set(x + i, y, (i % 2 == 0) ? C(42, 32, 26) : C(244, 192, 52)); p.Set(x + i, y + 1, (i % 2 == 0) ? C(42, 32, 26) : C(244, 192, 52)); }
                        p.Set(x + 1, y, C(42, 32, 26)); p.Set(x + 1, y + 1, C(42, 32, 26));
                    }
                });
                Save(p, "UI/challenge_waxhive", PCenter);
            }
            // The Sunken Vault: black stone and gold - a trim of gold, and the Sunstone's light rising at the end
            {
                var p = BannerBase(C(44, 36, 30), C(20, 16, 14), C(255, 210, 110), 10);
                for (int x = 3; x < BW - 3; x++) if (x % 8 < 4) { p.Set(x, BH - 4, C(200, 160, 70)); p.Set(x, 3, C(200, 160, 70)); }
                BothEnds((X, right) =>
                {
                    int cx = X(right ? 26 : 14);
                    for (int a = 0; a < 180; a += 15)
                    {
                        float ang = a * Mathf.Deg2Rad;
                        p.Line(cx, 2, cx + Mathf.RoundToInt(Mathf.Cos(ang) * (right ? 22 : 12)), 2 + Mathf.RoundToInt(Mathf.Sin(ang) * (right ? 22 : 12)), C(150, 110, 50));
                    }
                    p.Disc(cx, 2f, right ? 7f : 4f, C(255, 200, 90)); p.Disc(cx, 2f, right ? 4f : 2f, C(255, 240, 190));
                });
                Save(p, "UI/challenge_vault", PCenter);
            }
            // the chevron that points at the row in focus
            {
                var c = new Px(7, 11);
                for (int i = 0; i < 6; i++) { c.Set(6 - i, 5 + i, C(255, 210, 110)); c.Set(6 - i, 5 - i, C(255, 210, 110)); if (i < 5) { c.Set(5 - i, 5 + i, C(200, 150, 60)); c.Set(5 - i, 5 - i, C(200, 150, 60)); } }
                Save(c, "UI/challenge_chevron", PCenter);
            }
        }
    }
}

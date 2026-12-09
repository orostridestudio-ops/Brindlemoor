using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Briarwood Canopy: its tiles (bark and moss), the vine, the bramble, the snapjaw, its three creatures (canopy
    /// monkey and its nut, briar shrike, leaflurk and its tongue), the Monkey King (with its big fruit), the
    /// Elderbark (its roots, its seed pod), the two things a shop sells for the place
    /// (Briar Gloves, Vine Grip) and the two bosses' achievements. First versions only: every file is the user's from
    /// then on. All creatures face right in the art.
    /// </summary>
    public static partial class ArtGenerator
    {
        // Briarwood Canopy: up in the trees, in the open. What you stand on are islands of blue-grey cobbles under
        // a thick lip of bright grass, what cannot be broken (and the ground under the map) is big dark stone
        // blocks; there is no back wall,
        // only the forest far off in the mist (ForestBackdropArt); thorn-white spikes.
        static readonly Pal Briar = new Pal
        {
            b = C(92, 96, 108), d = C(66, 70, 82), l = C(126, 132, 144), deep = C(34, 34, 42),
            top = C(104, 186, 54), topL = C(176, 230, 90), topD = C(52, 120, 44),
            rock = C(82, 80, 86), rockD = C(60, 58, 64), rockL = C(114, 110, 116), rockDeep = C(32, 30, 36),
            bg = C(44, 72, 40), bgD = C(28, 50, 30), bgL = C(68, 104, 54),
            wood = C(132, 96, 60), woodD = C(86, 60, 36), woodL = C(176, 136, 90),
            spike = C(214, 206, 170), spikeD = C(150, 140, 106), spikeL = C(244, 238, 206), spikeTip = C(255, 252, 236),
            style = 0, vine = true, canopy = true
        };

        /// <summary>
        /// The islands that hang in the open canopy: stones of every size bedded in dark earth (each pixel belongs
        /// to the nearest of a few jittered points - the pattern wraps every 16 px, so no rows or grid show), each
        /// stone lit along its top. A thick lip of bright grass on a top face, rolling over a free corner and down
        /// the side a little; free corners rounded off; the stone darker towards an underside, which is ragged.
        /// </summary>
        static Px IslandStone(int mask, int v, Pal p, int seed)
        {
            var px = new Px(16, 16);
            int s = seed + v * 131;
            bool top = (mask & 1) != 0, right = (mask & 2) != 0, bottom = (mask & 4) != 0, left = (mask & 8) != 0;
            // stone centres: three by three cells of 16/3 px, jittered - the same in both variants (and every tile),
            // so neighbouring tiles always join
            const int G = 3; const float cell = 16f / G;
            var pts = new Vector2[G * G];
            for (int j = 0; j < G; j++)
                for (int i = 0; i < G; i++)
                    pts[j * G + i] = new Vector2((i + 0.2f + N(i, j, seed + 1) * 0.6f) * cell, (j + 0.2f + N(j, i, seed + 2) * 0.6f) * cell);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float d1 = 99f, d2 = 99f; int id = 0; Vector2 c1 = Vector2.zero;
                    for (int k = 0; k < pts.Length; k++)
                        for (int oy = -16; oy <= 16; oy += 16)
                            for (int ox = -16; ox <= 16; ox += 16)
                            {
                                var q = pts[k] + new Vector2(ox, oy);
                                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), q);
                                if (d < d1) { d2 = d1; d1 = d; id = k; c1 = q; }
                                else if (d < d2) d2 = d;
                            }
                    Color32 col;
                    if (d2 - d1 < 1.1f) col = p.deep;                                   // the earth between stones
                    else
                    {
                        float tone = 0.9f + N(id, 0, seed + 7) * 0.22f;                   // (by stone, not by variant: tiles join)
                        float up = (y + 0.5f) - c1.y;                                     // lit on top, shaded under
                        col = Mul(up > 1.2f ? p.l : up < -1.2f ? p.d : p.b, tone);
                        if (d2 - d1 < 1.9f && up < 0f) col = Lerp(col, p.deep, 0.35f);
                    }
                    px.Set(x, y, col);
                }
            // darker towards an underside
            if (bottom)
                for (int y = 0; y < 6; y++)
                    for (int x = 0; x < 16; x++)
                        px.Set(x, y, Lerp(px.Get(x, y), p.deep, (6 - y) / 10f));
            // free corners rounded off
            void Round(int cx, int cy, int sx, int sy, int r)
            {
                for (int y = 0; y < r; y++)
                    for (int x = 0; x < r; x++)
                    {
                        float dx = r - 0.5f - x, dy = r - 0.5f - y;
                        if (dx * dx + dy * dy > r * r) px.Set(cx + sx * x, cy + sy * y, Clear);
                    }
            }
            if (top && left) Round(0, 15, 1, -1, 4);
            if (top && right) Round(15, 15, -1, -1, 4);
            if (bottom && left) Round(0, 0, 1, 1, 5);
            if (bottom && right) Round(15, 0, -1, 1, 5);
            // a ragged underside
            if (bottom)
                for (int x = 0; x < 16; x++)
                {
                    float n = N(x / 2, 7, s + 41);
                    if (n > 0.55f) px.Set(x, 0, Clear);
                    if (n > 0.85f) px.Set(x, 1, Clear);
                }
            // dark rim on a free side
            for (int y = 0; y < 16; y++)
            {
                if (left && px.Get(0, y).a > 0) px.Set(0, y, Lerp(px.Get(0, y), p.deep, 0.6f));
                if (right && px.Get(15, y).a > 0) px.Set(15, y, Lerp(px.Get(15, y), p.deep, 0.7f));
            }
            if (top)
                for (int x = 0; x < 16; x++)
                {
                    // the lip of grass: four or five rows, lumpy, rolling down a free side
                    int depth = 4 + (TileNoise(x / 4f, 0, 4, seed + 3) > 0.5f ? 1 : 0);
                    if ((left && x < 2) || (right && x > 13)) depth += 3;
                    int start = 15;
                    if (left && x == 0 || right && x == 15) start = 13;
                    else if (left && x == 1 || right && x == 14) start = 14;
                    for (int d = 0; d < depth; d++)
                    {
                        int y = start - d;
                        if (y < 0) break;
                        px.Set(x, y, d == 0 ? p.topL : d >= depth - 1 ? p.topD : p.top);
                    }
                    // a drip of grass down the stone now and then
                    if (N(x, 5, s + 13) > 0.8f)
                    {
                        int len = 1 + (int)(N(x, 6, s + 17) * 3);
                        for (int d = 0; d < len; d++) px.Set(x, start - depth - d, d == len - 1 ? p.topD : p.top);
                    }
                }
            return px;
        }

        /// <summary>
        /// The back wall: leaves, deep and layered, darker than anything you can stand on. The third variant has a
        /// gap where the daylight comes through, the fourth a twig across it. Wraps every 16 px both ways.
        /// </summary>
        static Px Foliage(int v, Pal p, int seed)
        {
            var px = new Px(16, 16);
            int s = seed + v * 17 + 300;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float n = TileNoise(x / 4f, y / 4f, 4, s) * 0.65f + TileNoise(x / 2f, y / 2f, 8, s + 7) * 0.35f;
                    px.Set(x, y, n < 0.4f ? p.bgD : n > 0.64f ? p.bgL : p.bg);
                }
            // single leaves over the clumps: a lit upper edge, a dark lower one (drawn wrapped, so tiles join)
            for (int k = 0; k < 7; k++)
            {
                int cx = (int)(N(k, v, s + 1) * 16), cy = (int)(N(v, k, s + 2) * 16);
                bool right = N(k, 3, s + 4) > 0.5f;
                for (int ox = -16; ox <= 16; ox += 16)
                    for (int oy = -16; oy <= 16; oy += 16)
                    {
                        int x = cx + ox, y = cy + oy, dx = right ? 1 : -1;
                        px.Set(x, y, p.bgL); px.Set(x + dx, y, p.bgL); px.Set(x + 2 * dx, y + 1, Lerp(p.bgL, p.bg, 0.4f));
                        px.Set(x, y - 1, p.bgD); px.Set(x + dx, y - 1, p.bgD);
                    }
            }
            if (v == 2)
            {
                // daylight through a ragged gap in the leaves, a few specks of it beside
                Color32 sky = C(112, 150, 90), skyL = C(150, 184, 118), rim = Lerp(p.bgL, sky, 0.45f);
                foreach (var (x, y, rx, ry) in new[] { (6, 9, 2.2f, 1.4f), (9, 7, 1.8f, 1.6f), (10, 10, 1.2f, 1f) }) px.Ellipse(x, y, rx + 0.8f, ry + 0.7f, rim);
                foreach (var (x, y, rx, ry) in new[] { (6, 9, 2.2f, 1.4f), (9, 7, 1.8f, 1.6f), (10, 10, 1.2f, 1f) }) px.Ellipse(x, y, rx, ry, sky);
                px.Set(9, 8, skyL); px.Set(6, 9, skyL);
                px.Set(7, 8, p.bg); px.Set(8, 10, p.bgL); px.Set(11, 8, p.bgL);              // leaves across it
                px.Set(3, 4, rim); px.Set(13, 13, rim);
            }
            if (v == 3)
            {
                Color32 twig = C(54, 42, 30), twigL = C(84, 66, 46);
                px.Line(0, 5, 7, 8, twig); px.Line(7, 8, 15, 10, twig);
                px.Line(0, 6, 7, 9, twigL); px.Line(7, 9, 15, 11, twigL);
                px.Line(5, 8, 3, 12, twig); px.Set(3, 13, p.bgL); px.Set(2, 12, p.bgL); px.Set(11, 11, p.bgL); px.Set(12, 12, p.bgL);
            }
            return px;
        }

        /// <summary>Things on a mossy top face: a fern, little flowers, fallen leaves, pale mushrooms.</summary>
        static Px CanopyFloorDecor(Pal p, int i, int seed)
        {
            var px = new Px(16, 16);
            switch (i)
            {
                case 0: // fern: fronds from one root, leaflets along them
                    foreach (var (ex, ey) in new[] { (2, 6), (6, 9), (10, 9), (14, 5) })
                    {
                        px.Line(8, 0, ex, ey, p.topD);
                        for (int t = 1; t <= 3; t++)
                        {
                            int lx = 8 + (ex - 8) * t / 4, ly = ey * t / 4;
                            px.Set(lx, ly + 1, p.top); px.Set(lx + (ex < 8 ? -1 : 1), ly + 1, p.topL);
                        }
                        px.Set(ex, ey, p.topL);
                    }
                    break;
                case 1: // little flowers
                    foreach (var (x, h, col) in new[] { (4, 4, C(236, 120, 150)), (8, 6, C(250, 214, 96)), (11, 3, C(236, 120, 150)) })
                    {
                        px.Line(x, 0, x, h - 1, p.topD);
                        px.Set(x, h, col); px.Set(x - 1, h, Mul(col, 0.8f)); px.Set(x + 1, h, Mul(col, 0.8f)); px.Set(x, h + 1, Mul(col, 0.85f));
                        px.Set(x, h, C(255, 244, 200));
                        px.Set(x + 1, 1, p.top);
                    }
                    break;
                case 2: // fallen leaves
                    foreach (var (x, col) in new[] { (3, C(196, 120, 52)), (7, C(170, 150, 60)), (11, C(150, 82, 42)) })
                    {
                        px.Set(x, 0, col); px.Set(x + 1, 0, col); px.Set(x + 2, 0, Mul(col, 0.8f)); px.Set(x + 1, 1, Mul(col, 1.1f));
                    }
                    break;
                default: // pale mushrooms
                    px.Rect(5, 0, 1, 2, C(220, 210, 186)); px.Ellipse(5, 2.5f, 2f, 1.1f, C(232, 222, 196)); px.Set(4, 3, C(255, 250, 236));
                    px.Rect(9, 0, 1, 3, C(220, 210, 186)); px.Ellipse(9, 3.5f, 2.4f, 1.3f, C(214, 200, 170)); px.Set(8, 4, C(255, 250, 236));
                    break;
            }
            return px;
        }

        /// <summary>Things hanging under bark: a bunch of leaves, strands of moss, a vine end with a leaf.</summary>
        static Px CanopyCeilingDecor(Pal p, int i, int seed)
        {
            var px = new Px(16, 16);
            if (i == 0)
            {
                foreach (var (x, y) in new[] { (5, 12), (8, 10), (11, 13), (7, 7) })
                {
                    px.Line(x, 15, x, y + 1, p.topD);
                    px.Ellipse(x, y, 1.4f, 1.8f, p.top); px.Set(x - 1, y + 1, p.topL); px.Set(x, y - 2, p.topD);
                }
            }
            else if (i == 1)
            {
                for (int x = 3; x < 13; x += 2)
                {
                    int h = 3 + (int)(N(x, 9, seed) * 8);
                    for (int y = 0; y < h; y++) px.Set(x + (y / 4) % 2, 15 - y, y == h - 1 ? p.topL : y % 3 == 0 ? p.topD : p.top);
                }
            }
            else
            {
                Color32 stem = C(92, 70, 42);
                for (int y = 15; y > 4; y--) px.Set(8 + ((15 - y) / 4) % 2, y, stem);
                px.Ellipse(7, 4, 1.6f, 2.2f, p.top); px.Set(6, 5, p.topL); px.Set(10, 9, p.top); px.Set(11, 9, p.topL);
            }
            return px;
        }

        static readonly Vector2 PFoot = new Vector2(0.5f, 0f);

        /// <summary>
        /// The old forest behind the open canopy (ForestBackdrop; drawn over the camera's misty sky colour, never lit
        /// by the level's lights). Three depths of trunks that run the whole height and wrap both ways - far ones
        /// pale and thin in the mist, near ones huge and dark with furrowed bark, moss, ivy and beards of lichen
        /// hanging off broken branches - the crowns hanging from above, ferns and roots below, and slanting light.
        /// </summary>
        static void ForestBackdropArt()
        {
            int Wrap(int v, int n) => ((v % n) + n) % n;

            // one trunk: furrowed bark (furrows waver and wrap with the tile's height), lit on the left, in shade on the
            // right, moss up its lit side
            void Trunk(Px px, int x0, int w, int H, int seed, Color32 c, Color32 cD, Color32 cL, Color32 furrow, Color32 moss, float mossAmt)
            {
                int W = px.w;
                int furrows = Mathf.Max(1, w / 5);
                for (int y = 0; y < H; y++)
                    for (int k = 0; k < w; k++)
                    {
                        float u = (k + 0.5f) / w;
                        Color32 col = u < 0.18f ? cL : u > 0.72f ? cD : c;
                        if (u > 0.88f) col = Lerp(cD, furrow, 0.4f);
                        for (int f = 0; f < furrows; f++)
                        {
                            float fx = (f + 0.5f) * w / furrows + Mathf.Sin(y * Mathf.PI * 2f * (2 + f % 3) / H + f * 1.7f + seed) * 1.6f
                                     + Mathf.Sin(y * Mathf.PI * 2f * (5 + f % 2) / H + f) * 0.6f;
                            if (Mathf.Abs(k - fx) < 0.7f) col = u > 0.72f ? furrow : Lerp(col, furrow, 0.75f);
                            else if (Mathf.Abs(k - fx - 1f) < 0.5f && u < 0.72f) col = Lerp(col, cL, 0.35f);
                        }
                        if (mossAmt > 0f && u < 0.45f)
                        {
                            float m = TileNoise(k / 3f, y * 8f / H, 8, seed + 77) - u * 0.6f;
                            if (m > 0.62f - mossAmt) col = N(k, y, seed + 3) > 0.7f ? Lerp(moss, cL, 0.3f) : moss;
                        }
                        px.Set(Wrap(x0 + k, W), y, col);
                    }
            }

            // a broken branch reaching up and out from a trunk, with lichen hanging from it
            void Branch(Px px, int x, int y, int dir, int len, int thick, int H, Color32 c, Color32 cL, Color32 lichen, int seed)
            {
                int W = px.w;
                for (int k = 0; k < len; k++)
                {
                    int t = Mathf.Max(1, thick - k * thick / len);
                    int bx = x + dir * k, by = y + k / 2;
                    for (int j = 0; j < t; j++) px.Set(Wrap(bx, W), Wrap(by + j, H), j == t - 1 ? cL : c);
                    if (k > 2 && N(k, 1, seed) > 0.6f)
                    {
                        int hang = 3 + (int)(N(k, 2, seed) * 10);
                        for (int d = 1; d <= hang; d++) if (N(k, d, seed + 5) > 0.15f) px.Set(Wrap(bx, W), Wrap(by - d, H), lichen);
                    }
                }
            }

            // ivy winding up a trunk
            void Ivy(Px px, int x0, int w, int H, int seed, Color32 leaf, Color32 leafL, Color32 stem)
            {
                int W = px.w;
                for (int y = 0; y < H; y++)
                {
                    int k = (int)((Mathf.Sin(y * Mathf.PI * 2f * 3f / H + seed) * 0.5f + 0.5f) * (w - 1));
                    px.Set(Wrap(x0 + k, W), y, stem);
                    if (y % 4 == 0 && N(y, 1, seed) > 0.25f)
                    {
                        int side = N(y, 2, seed) > 0.5f ? 1 : -1;
                        px.Set(Wrap(x0 + k + side, W), y, leaf); px.Set(Wrap(x0 + k + side * 2, W), y, leafL);
                        px.Set(Wrap(x0 + k + side, W), Wrap(y + 1, H), leaf);
                    }
                }
            }

            // ---- far: thin pale trunks deep in the mist, and a few bare branches
            {
                const int W = 192, H = 128;
                var px = new Px(W, H);
                var trunks = new[] { (6, 7, 0.22f), (30, 5, 0.16f), (52, 10, 0.3f), (81, 6, 0.2f), (104, 8, 0.26f), (131, 5, 0.15f), (150, 12, 0.34f), (176, 6, 0.2f) };
                Color32 mist = C(150, 196, 206), deep = C(72, 112, 122);
                int i = 0;
                foreach (var (x, w, d) in trunks)
                {
                    Color32 c = Lerp(mist, deep, d), cD = Lerp(mist, deep, d + 0.07f), cL = Lerp(mist, deep, d - 0.06f);
                    Trunk(px, x, w, H, 11 + i, c, cD, cL, Lerp(mist, deep, d + 0.12f), c, 0f);
                    if (i % 3 == 1) Branch(px, x + w, 30 + i * 13, 1, 10, 2, H, cD, cL, cL, 40 + i);
                    i++;
                }
                Save(px, "Sky/forest_far", PCenter);
            }

            // ---- middle: grey-green trunks, mossy, with broken branches and lichen
            {
                const int W = 224, H = 160;
                var px = new Px(W, H);
                Color32 c = C(98, 132, 128), cD = C(80, 112, 112), cL = C(126, 158, 148), fur = C(66, 94, 98), moss = C(96, 142, 104), lichen = C(150, 180, 150);
                var trunks = new[] { (14, 16), (84, 22), (150, 13), (196, 18) };
                int i = 0;
                foreach (var (x, w) in trunks)
                {
                    Trunk(px, x, w, H, 21 + i, c, cD, cL, fur, moss, 0.18f);
                    Branch(px, i % 2 == 0 ? x + w : x - 1, 40 + i * 31, i % 2 == 0 ? 1 : -1, 16 + i * 2, 4, H, cD, cL, lichen, 60 + i);
                    i++;
                }
                Save(px, "Sky/forest_mid", PCenter);
            }

            // ---- near: two huge old trunks, deep-furrowed, thick with moss and ivy, lichen beards off a branch
            {
                const int W = 320, H = 192;
                var px = new Px(W, H);
                Color32 c = C(62, 86, 76), cD = C(46, 66, 62), cL = C(88, 114, 96), fur = C(34, 50, 48), moss = C(74, 120, 70), lichen = C(122, 156, 118);
                Trunk(px, 36, 48, H, 31, c, cD, cL, fur, moss, 0.28f);
                Trunk(px, 214, 26, H, 32, c, cD, cL, fur, moss, 0.22f);
                Ivy(px, 40, 30, H, 3, C(70, 128, 64), C(110, 168, 84), C(48, 74, 44));
                Branch(px, 84, 120, 1, 26, 7, H, cD, cL, lichen, 70);
                Branch(px, 213, 50, -1, 18, 5, H, cD, cL, lichen, 71);
                Save(px, "Sky/forest_near", PCenter);
            }

            // ---- canopy: the crowns seen from below - a dark mass of leaves overhead, and sprays of pointed leaves
            // hanging down from it on little twigs, in three layers (far back dark, front light). Every leaf is a
            // drawn leaf: an almond shape along its own angle, lit on its upper side, a darker rim under, a midrib.
            {
                const int W = 256, H = 128;
                var px = new Px(W, H);
                void Leaf(float x0, float y0, float ang, float len, float wid, Color32 body, Color32 lit, Color32 dark)
                {
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    int r = (int)len + 2;
                    for (int y = (int)y0 - r; y <= y0 + r; y++)
                        for (int x = (int)x0 - r; x <= x0 + r; x++)
                        {
                            float dx = x + 0.5f - x0, dy = y + 0.5f - y0;
                            float u = dx * ca + dy * sa, v = -dx * sa + dy * ca;          // along the leaf, across it
                            if (u < 0f || u > len) continue;
                            float half = wid * Mathf.Sin(Mathf.PI * Mathf.Pow(u / len, 0.8f));
                            if (Mathf.Abs(v) > half || y < 0 || y >= H) continue;
                            // which side faces up: the one whose normal points up
                            float upSide = v * ca;                                         // > 0: the upper half
                            Color32 col = upSide > 0.25f ? lit : body;
                            if (Mathf.Abs(v) > half - 0.9f && upSide <= 0.25f) col = dark;
                            else if (Mathf.Abs(v) < 0.45f && u > 1f && u < len - 1.5f) col = Lerp(body, dark, 0.45f);
                            px.Set(Wrap(x, W), y, col);
                        }
                }
                // a spray: a twig drooping from (x, y), leaves on alternate sides along it, the last one at its tip
                void Spray(float x, float y, int seed, float size, Color32 body, Color32 lit, Color32 dark, Color32 twig)
                {
                    float ang = -Mathf.PI / 2f + (N(seed, 1, 961) - 0.5f) * 1.3f;
                    int len = (int)(size * (0.7f + N(seed, 2, 961) * 0.5f));
                    var at = new Vector2(x, y);
                    var leaves = new System.Collections.Generic.List<Vector4>();
                    for (int k = 0; k <= len; k++)
                    {
                        px.Set(Wrap((int)at.x, W), (int)at.y, twig);
                        if (k > 1 && k % 3 == 0)
                        {
                            float side = (k / 3) % 2 == 0 ? 1f : -1f;
                            leaves.Add(new Vector4(at.x, at.y, ang + side * (0.9f + N(seed, k, 962) * 0.3f), 6f + N(seed, k, 963) * 2.5f));
                        }
                        ang += (-Mathf.PI / 2f - ang) * 0.06f;                              // it droops as it goes
                        at += new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    }
                    leaves.Add(new Vector4(at.x, at.y, ang, 8f));
                    foreach (var l in leaves) Leaf(l.x, l.y, l.z, l.w, 2.4f, body, lit, dark);
                }
                // overhead: the dark underside of the crowns, its lower edge a gentle wave
                for (int x = 0; x < W; x++)
                {
                    int e = 92 + (int)(Mathf.Sin(x * Mathf.PI * 2f * 3f / W) * 4f + Mathf.Sin(x * Mathf.PI * 2f * 7f / W + 1f) * 2f);
                    for (int y = e; y < H; y++) px.Set(x, y, C(34, 68, 58));
                }
                // three layers of sprays hanging from it
                var layers = new[]
                {
                    (y: 96f, n: 26, size: 16f, body: C(42, 82, 64), lit: C(54, 98, 72), dark: C(32, 64, 54), twig: C(40, 60, 50)),
                    (y: 90f, n: 22, size: 22f, body: C(58, 108, 76), lit: C(80, 136, 88), dark: C(42, 84, 64), twig: C(54, 70, 54)),
                    (y: 86f, n: 16, size: 28f, body: C(76, 132, 84), lit: C(116, 170, 100), dark: C(52, 100, 70), twig: C(66, 82, 60)),
                };
                int li = 0;
                foreach (var L in layers)
                {
                    for (int k = 0; k < L.n; k++)
                    {
                        float x = (k + N(k, li, 970) * 0.8f) * W / L.n;
                        Spray(x, L.y + (N(k, li, 971) - 0.5f) * 6f, 1000 + li * 100 + k, L.size, L.body, L.lit, L.dark, L.twig);
                    }
                    li++;
                }
                // a few vines hanging further than the leaves
                for (int k = 0; k < 5; k++)
                {
                    int x0 = (int)(N(k, 4, 980) * W), y0 = 80;
                    int len = 30 + (int)(N(k, 5, 980) * 30);
                    for (int d = 0; d < len; d++)
                    {
                        int vx = Wrap(x0 + ((d / 7) % 2), W), vy = y0 - d;
                        if (vy < 0) break;
                        px.Set(vx, vy, C(46, 88, 58));
                        if (d > 20 && d % 7 == 3) Leaf(vx, vy, -Mathf.PI / 2f + ((d / 7) % 2 == 0 ? 0.9f : -0.9f), 5f, 1.8f, C(76, 132, 84), C(116, 170, 100), C(52, 100, 70));
                    }
                }
                Save(px, "Sky/forest_canopy", PCenter);
            }

            // ---- undergrowth: ferns and roots, thick dark ground under them
            {
                const int W = 256, H = 96;
                var px = new Px(W, H);
                Color32 ground = C(38, 70, 58), dk = C(50, 92, 70), mid = C(70, 122, 82), lt = C(104, 156, 96), root = C(66, 82, 70);
                for (int y = 0; y < 36; y++)
                    for (int x = 0; x < W; x++)
                        if (y < 30 + TileNoise(x / 6f, 0, 43, 911) * 8f) px.Set(x, y, TileNoise(x / 3f, y / 3f, 86, 912) > 0.55f ? dk : ground);
                // roots arching out of the ground
                for (int r = 0; r < 5; r++)
                {
                    int x0 = (int)(N(r, 1, 913) * W), span = 18 + (int)(N(r, 2, 913) * 22), hgt = 6 + (int)(N(r, 3, 913) * 8);
                    for (int k = 0; k <= span; k++)
                    {
                        int y = 30 + (int)(Mathf.Sin(k * Mathf.PI / span) * hgt);
                        for (int t = 0; t < 3; t++) px.Set(Wrap(x0 + k, W), y - t, t == 0 ? C(92, 108, 90) : root);
                    }
                }
                // ferns: arching fronds with leaflets
                for (int f = 0; f < 24; f++)
                {
                    int bx = (int)(N(f, 1, 914) * W), by = 30;
                    int fronds = 4 + (int)(N(f, 2, 914) * 3);
                    for (int q = 0; q < fronds; q++)
                    {
                        float ang = Mathf.Lerp(0.35f, 2.8f, (q + 0.5f) / fronds), len = 14f + N(f, q + 3, 914) * 18f;
                        for (int k = 0; k < len; k++)
                        {
                            float t = k / len;
                            float x = bx + Mathf.Cos(ang) * k, y = by + Mathf.Sin(ang) * k - t * t * len * 0.45f;
                            int ix = Wrap((int)x, W), iy = (int)y;
                            px.Set(ix, iy, mid);
                            if (k % 2 == 0 && k > 2) { px.Set(ix, iy + 1, lt); px.Set(ix, iy - 1, dk); }
                        }
                    }
                }
                Save(px, "Sky/forest_under", PCenter);
            }

            // ---- light: a few slanting shafts, strongest at the top, gone by the bottom
            {
                const int W = 160, H = 64;
                var px = new Px(W, H);
                foreach (var (x0, w, a) in new[] { (12, 14, 92), (70, 22, 70), (122, 10, 84) })
                    for (int y = 0; y < H; y++)
                    {
                        float fall = y / (float)(H - 1);
                        float xs = x0 + (H - 1 - y) * 0.35f;
                        for (int k = -2; k < w + 2; k++)
                        {
                            float soft = k < 0 || k >= w ? 0.4f : 1f;
                            int alpha = (int)(a * fall * soft);
                            if (alpha <= 2) continue;
                            int x = Wrap((int)(xs + k), W);
                            var old = px.Get(x, y);
                            px.Set(x, y, C(255, 250, 214, Mathf.Min(255, old.a + alpha)));
                        }
                    }
                Save(px, "Sky/forest_shafts", PCenter);
            }
        }

        static void BriarwoodArt()
        {
            ForestBackdropArt();
            Color32 ol = C(20, 18, 12);
            Color32 leaf = C(78, 146, 64), leafL = C(140, 200, 98), leafD = C(40, 92, 40), stem = C(92, 70, 42), thorn = C(232, 226, 196);

            // vine: one tile of it stretched level (tiled along its length; the hands close on its middle) - two
            // stems twisted round each other, leaves hanging off it
            {
                var p = new Px(16, 8);
                Color32 stemL = C(128, 100, 60), stemD = C(64, 46, 26);
                for (int x = 0; x < 16; x++)
                {
                    // the two stems cross every 8 px: each is up a pixel for half the way, down for the other half
                    int a = (x / 4) % 2, b = 1 - a;
                    p.Set(x, 4 + a, stem); p.Set(x, 3 + b, stemD);
                    if (x % 4 == 1) p.Set(x, 5 + a, stemL);
                }
                foreach (int x in new[] { 2, 10 }) { p.Set(x, 2, leaf); p.Set(x + 1, 2, leafD); p.Set(x, 1, leafL); p.Set(x + 1, 1, leaf); p.Set(x + 1, 0, leafD); }
                foreach (int x in new[] { 6, 14 }) { p.Set(x, 6, leafL); p.Set(x + 1, 6, leaf); p.Set(x + 1, 7, leafD); }
                Save(p, "Sprites/Traps/vinerope", new Vector2(0.5f, 0.5f));
            }
            // the stake a vine is tied to on a ledge: a peeled pole (tiled up to the vine), lashed where the vine meets it
            {
                var p = new Px(8, 16);
                Color32 wood = C(150, 112, 70), woodL = C(196, 156, 102), woodD = C(98, 70, 42);
                for (int y = 0; y < 16; y++)
                    for (int x = 2; x <= 5; x++)
                        p.Set(x, y, x == 2 ? woodL : x == 5 ? woodD : ((y + x * 3) % 7 == 0 ? woodD : wood));
                foreach (int y in new[] { 5, 13 }) { p.Set(3, y, woodD); p.Set(4, y, woodD); }
                Save(p, "Sprites/Traps/vinestake", new Vector2(0.5f, 0f));
            }

            // bramble: 0 grown, 1 a cut stump, 2 sprouting
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(16, 13);
                if (f == 0)
                {
                    foreach (var (x0, h) in new[] { (3, 10), (6, 12), (9, 11), (12, 9) })
                        for (int y = 0; y < h; y++) { int x = x0 + ((y / 3) % 2 == 0 ? 0 : 1); p.Set(x, y, stem); if (y % 3 == 1) { p.Set(x - 1, y, thorn); p.Set(x + 1, y + 1, thorn); } }
                    p.Ellipse(5f, 9f, 3f, 2f, leafD); p.Ellipse(11f, 8f, 3f, 2f, leaf); p.Ellipse(8f, 11f, 2.5f, 1.5f, leaf);
                    p.Set(4, 10, thorn); p.Set(12, 9, thorn); p.Set(8, 12, thorn);
                }
                else if (f == 1)
                {
                    foreach (int x in new[] { 4, 7, 10, 12 }) { p.Rect(x, 0, 1, 2, stem); p.Set(x, 2, C(180, 150, 100)); }
                    p.Set(6, 0, leafD); p.Set(11, 0, leafD);
                }
                else
                {
                    foreach (int x in new[] { 5, 8, 11 }) { p.Rect(x, 0, 1, 3, C(110, 160, 70)); p.Set(x - 1, 3, leafL); p.Set(x + 1, 3, leafL); }
                }
                p.Outline(ol);
                Save(p, $"Sprites/Traps/bramble_{f}", PFoot);
            }

            // snapjaw: 0 open (petals flat, teeth up), 1 trembling (petals rising), 2 shut (a bud with teeth)
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(18, 12);
                Color32 pet = C(196, 70, 86), petD = C(130, 40, 56), petL = C(238, 130, 140), inner = C(250, 210, 120), tooth = C(250, 248, 232);
                if (f < 2)
                {
                    int lift = f == 1 ? 2 : 0;
                    p.Ellipse(9f, 1.5f, 8f, 1.6f, leafD);
                    p.Line(1, 2, 7, 2 + lift, pet); p.Line(1, 1, 7, 1 + lift, petD); p.Line(1, 3 + lift / 2, 6, 3 + lift, petL);
                    p.Line(16, 2, 10, 2 + lift, pet); p.Line(16, 1, 10, 1 + lift, petD); p.Line(16, 3 + lift / 2, 11, 3 + lift, petL);
                    p.Disc(8.5f, 2.5f, 2f, inner);
                    for (int x = 2; x < 16; x += 2) if (x < 7 || x > 10) p.Set(x, 3 + lift * (x < 9 ? x : 17 - x) / 7, tooth);
                }
                else
                {
                    p.Ellipse(9f, 1.5f, 6f, 1.5f, leafD);
                    p.Ellipse(8.5f, 5.5f, 4.5f, 4.5f, pet); p.Ellipse(7.5f, 6.5f, 2.5f, 3f, petL); p.Rect(4, 5, 10, 1, petD);
                    for (int x = 5; x < 13; x += 2) { p.Set(x, 6, tooth); p.Set(x + 1, 4, tooth); }
                }
                p.Outline(ol);
                Save(p, $"Sprites/Traps/snapjaw_{f}", PFoot);
            }

            // canopy monkey: 0 / 1 walking, 2 a nut raised to throw
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(16, 16);
                Color32 fur = C(150, 96, 52), furD = C(102, 62, 32), face = C(228, 190, 150), eye = C(24, 16, 12);
                int s = f == 1 ? 1 : 0;
                p.Line(3, 5, 1 - s, 11, furD); p.Line(1 - s, 11, 2, 13, furD);                  // tail curled up behind
                p.Ellipse(8f, 6f, 3.6f, 3.4f, fur);
                p.Rect(5 + s, 0, 2, 3, furD); p.Rect(10 - s, 0, 2, 3, furD);                       // legs
                p.Disc(10f, 11f, 3.2f, fur); p.Disc(11f, 10.5f, 2f, face);                       // head and face
                p.Set(11, 11, eye); p.Set(13, 11, eye); p.Set(12, 9, furD);
                p.Disc(8f, 13.6f, 1f, furD);                                                      // ear
                if (f == 2) { p.Line(9, 7, 11, 13, furD); p.Disc(11.5f, 14.5f, 1.4f, C(140, 96, 50)); }
                else p.Line(10, 6, 12, 3, furD);
                p.Outline(ol);
                Save(p, $"Sprites/Enemies/monkey_{f}", PFoot);
            }
            {
                var p = new Px(8, 8) { ox = 1, oy = 1 };        // (room all round for its outline)
                p.Disc(2.8f, 2.6f, 2.4f, C(150, 104, 56)); p.Set(2, 4, C(200, 160, 100)); p.Set(3, 1, C(96, 62, 30));
                p.Outline(ol);
                Save(p, "Sprites/Bosses/nut", PCenter);
            }

            // briar shrike: 0 wings up, 1 wings down, 2 darting (wings swept back)
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(16, 10);
                Color32 grey = C(158, 162, 172), greyL = C(214, 216, 222), blk = C(34, 32, 36), beak = C(52, 46, 46), white = C(240, 240, 236);
                int dx = f == 2 ? 1 : 0;
                p.Rect(0, 4, 4, 1, blk); p.Line(0, 5, 3, 5, blk); p.Set(0, 3, blk);                       // a long tail
                p.Ellipse(6.5f + dx, 4.5f, 3.8f, 2.3f, grey); p.Ellipse(6.8f + dx, 3.6f, 3f, 1.3f, greyL);  // body, pale breast
                p.Disc(10.5f + dx, 5.8f, 2.2f, grey);                                                     // head
                p.Rect(9 + dx, 6, 4, 1, blk); p.Set(11 + dx, 6, C(250, 240, 220));                         // the black mask, an eye in it
                p.Set(13 + dx, 6, beak); p.Set(13 + dx, 5, beak); p.Set(14 + dx, 5, beak); p.Set(14 + dx, 4, beak);  // hooked beak
                p.Set(6 + dx, 1, beak); p.Set(8 + dx, 1, beak);                                           // feet
                if (f == 0) { p.Ellipse(5.5f, 7.6f, 3.2f, 1.5f, blk); p.Set(6, 8, white); p.Set(7, 8, white); }
                else if (f == 1) { p.Ellipse(5.5f, 2.6f, 3.2f, 1.3f, blk); p.Set(6, 2, white); }
                else { p.Ellipse(4.5f, 5.6f, 3.6f, 1f, blk); p.Set(5, 6, white); }
                p.Outline(C(24, 22, 26, 230));
                Save(p, $"Sprites/Enemies/shrike_{f}", PFoot);
            }

            // leaflurk: 0 / 1 walking, 2 mouth open (the tongue goes out)
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(20, 10);
                Color32 sk = C(96, 170, 70), skD = C(56, 112, 44), skL = C(160, 216, 110), eye = C(250, 210, 70);
                int s = f == 1 ? 1 : 0;
                p.Line(0, 4, 4, 3, skD); p.Set(0, 5, skD);                                        // tail
                p.Ellipse(9f, 3.5f, 5.5f, 2.4f, sk); p.Rect(5, 5, 8, 1, skL);
                p.Rect(5 + s, 0, 1, 2, skD); p.Rect(12 - s, 0, 1, 2, skD);
                p.Ellipse(16f, 4.5f, 3f, 2.2f, sk);
                p.Disc(16f, 6f, 1.2f, eye); p.Set(16, 6, C(20, 16, 12));
                if (f == 2) { p.Rect(17, 3, 3, 1, C(30, 16, 16)); p.Set(19, 4, C(220, 90, 110)); }
                p.Outline(C(24, 40, 20));
                Save(p, $"Sprites/Enemies/leaflurk_{f}", PFoot);
            }
            {
                var p = new Px(16, 3);
                p.Rect(0, 1, 15, 1, C(220, 90, 110)); p.Rect(0, 0, 14, 1, C(170, 60, 80)); p.Disc(14.5f, 1.2f, 1.3f, C(240, 120, 140));
                Save(p, "Sprites/Enemies/leaflurk_tongue", new Vector2(0f, 0.5f));
            }

            // the Monkey King (ArtGenerator.BriarBosses): 0 crouched, 1 leaping, 2 hanging upside down from the canopy,
            // 3 landing slam, 4 dazed (sat down), 5 hooting (calling the troop), 6 / 7 loping, 8 / 9 hand over hand along
            // his bough; and the big fruit he hurls down
            for (int f = 0; f < 10; f++) Save(MonkeyKingPose(f), $"Sprites/Bosses/monkeyking_{f}", PFoot);
            Save(KingBough(), "Sprites/Bosses/kingbough", new Vector2(0.5f, 1f));     // hung from its top edge, under the ceiling
            {
                var p = new Px(13, 13) { ox = 1, oy = 1 };      // (room all round for its outline)
                p.Disc(5f, 4.8f, 4.3f, C(236, 160, 46)); p.Ellipse(5.8f, 3.6f, 2.6f, 2f, C(206, 120, 36)); p.Disc(3.6f, 6.4f, 1.5f, C(252, 214, 120));
                p.Rect(5, 9, 1, 2, C(92, 70, 42)); p.Ellipse(7.5f, 9.6f, 2f, 0.9f, C(78, 146, 64));
                p.Outline(ol);
                Save(p, "Sprites/Bosses/bigfruit", PCenter);
            }
            // the Elderbark (ArtGenerator.BriarBosses): the tree on the back wall of its hall, its roots on the floor
            // line - 0 watching, 1 roaring, 2 staggered (the heartwood split open); the seed pods its crown drops
            for (int f = 0; f < 3; f++) Save(ElderbarkPose(f), $"Sprites/Bosses/elderbark_{f}", PFoot);
            {
                var p = new Px(11, 13) { ox = 1, oy = 1 };      // (room all round for its outline)
                p.Ellipse(4.5f, 4.5f, 3.6f, 4.4f, C(150, 112, 60)); p.Ellipse(3.6f, 5.4f, 1.6f, 2.6f, C(196, 156, 96));
                p.Rect(4, 9, 1, 2, stem);
                p.Outline(ol);
                Save(p, "Sprites/Bosses/seedpod", PCenter);
            }

            // its roots: 0 the floor cracking where a spear will come up, 1 the spear; the lash, its base in the floor (0 breaking
            // out, 1 reared over, 2 coming down, 3 down along the floor)
            {
                var p = new Px(16, 4);
                p.Line(2, 0, 6, 2, C(40, 28, 18)); p.Line(6, 2, 9, 0, C(40, 28, 18)); p.Line(9, 0, 13, 2, C(40, 28, 18));
                p.Set(5, 3, C(120, 90, 60)); p.Set(11, 3, C(120, 90, 60));
                Save(p, "Sprites/Bosses/rootspike_0", PFoot);
            }
            Save(ElderSpear(), "Sprites/Bosses/rootspike_1", PFoot);
            for (int f = 0; f < 4; f++) Save(ElderLash(f), $"Sprites/Bosses/rootlash_{f}", new Vector2(8f / 80f, 0f));

            // the shop's two pieces for the place
            {
                var p = new Px(16, 16);
                Color32 lea = C(150, 104, 62), leaD = C(100, 66, 38), leaL = C(196, 150, 100);
                p.Rect(3, 1, 7, 7, lea); p.Rect(4, 8, 2, 5, lea); p.Rect(6, 8, 2, 6, lea); p.Rect(8, 8, 2, 5, lea); p.Rect(10, 4, 3, 3, lea);
                p.Rect(3, 1, 7, 2, leaD); p.Rect(4, 3, 1, 4, leaL);
                p.Set(5, 12, thorn); p.Set(9, 11, thorn);
                p.Outline(ol);
                Save(p, "Sprites/Items/briargloves", PItem);
            }
            {
                var p = new Px(16, 16);
                for (int i = 0; i < 12; i++) { int x = 3 + i, y = 2 + (int)(Mathf.Sin(i * 0.6f) * 2f + 6); p.Set(x, y, stem); p.Set(x, y - 1, C(70, 52, 30)); }
                p.Disc(4f, 9f, 2.4f, leaf); p.Disc(12f, 6f, 2.2f, leafL); p.Disc(8f, 12f, 1.8f, leaf);
                p.Disc(8f, 4f, 2.6f, C(200, 170, 90)); p.Disc(8f, 4f, 1.2f, C(110, 80, 40));     // the ring it is tied to
                p.Outline(ol);
                Save(p, "Sprites/Items/vinegrip", PItem);
            }
        }

        static void BriarwoodAchievementArt()
        {
            // the Monkey King's head and crown, and the Elderbark's face, each on a dark leaf-green ground
            Save(Badge(MonkeyKingPose(0), 19, 11, 24, 24, 1, C(26, 40, 22)), "UI/ach_boss_monkeyking", PCenter);
            Save(Badge(ElderbarkPose(1), 152, 22, 96, 96, 4, C(24, 30, 18)), "UI/ach_boss_elderbark", PCenter);
        }
    }
}

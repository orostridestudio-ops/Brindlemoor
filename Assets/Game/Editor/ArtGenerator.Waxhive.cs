using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// Waxhive: its tiles (wax comb, propolis), the honey glaze, the honey puddle, the full comb and its glob, its
    /// three creatures (worker bee, honey grub, soldier bee), the Hive Queen (with her stinger), the Waxmoth (its silk,
    /// its wing dust), the two things a shop sells for the place (Beekeeper's Veil, Comb Hooks) and the two bosses'
    /// achievements. First versions only: every file is the user's from then on. All creatures face right in the art.
    /// </summary>
    public static partial class ArtGenerator
    {
        // Waxhive: what you stand on is wax comb, its cells capped or full of honey or eaten empty; what cannot be
        // broken is dark propolis; the back wall is old comb in shadow; spikes are dark stingers.
        static readonly Pal Hive = new Pal
        {
            b = C(204, 154, 66), d = C(112, 66, 26), l = C(240, 202, 116), deep = C(66, 38, 16),
            top = C(236, 188, 86), topL = C(254, 230, 150), topD = C(176, 116, 42),
            rock = C(96, 58, 34), rockD = C(68, 40, 24), rockL = C(130, 84, 48), rockDeep = C(36, 20, 12),
            bg = C(86, 54, 22), bgD = C(60, 36, 14), bgL = C(116, 76, 34),
            wood = C(150, 104, 58), woodD = C(92, 60, 32), woodL = C(192, 146, 86),
            spike = C(64, 46, 32), spikeD = C(36, 24, 16), spikeL = C(116, 90, 62), spikeTip = C(250, 222, 140),
            style = 0, comb = true
        };

        static readonly Color32 HoneyC = C(240, 164, 40), HoneyL = C(255, 214, 100), HoneyD = C(178, 102, 20);

        /// <summary>
        /// The comb: six-sided cells (each pixel belongs to the nearest centre of a lattice that wraps every 16 px, so
        /// neighbouring tiles join) behind walls of pale wax. A wall is lit along its top-left and shaded at its
        /// foot; inside a cell the wall casts a shadow over its upper part (the cell is deep). A cell is capped (a
        /// pale dome), full of honey (amber with a shine) or eaten empty (dark). The back wall is the same comb in
        /// shadow, every cell empty. Exposed faces get the usual edges; a top face a thick lip of wax with drips.
        /// </summary>
        static Px Comb(int mask, int v, Pal p, int seed, bool back = false)
        {
            var px = new Px(16, 16);
            int s = seed + v * 131;
            // two cells to a tile, a tile wide: centres at (0,0) and (8,8), every 16 px. The distance is measured by
            // the hexagon itself, so the walls run upright and at the 2:1 slope of pixel art: crisp six-sided cells.
            var pts = new[] { new Vector2(0f, 0f), new Vector2(8f, 8f) };
            Color32 wallL = back ? C(120, 78, 34) : C(252, 226, 156), wall = back ? C(98, 62, 26) : C(232, 188, 98), wallD = back ? C(70, 42, 16) : C(176, 118, 42);
            Color32 deepC = back ? C(28, 15, 6) : C(66, 34, 10), emptyC = back ? C(44, 25, 10) : C(104, 58, 20);
            Color32 capD = C(206, 150, 56), cap = C(236, 192, 104), capL = C(252, 228, 160);
            Color32 honD = C(178, 92, 12), hon = C(232, 146, 26), honL = C(255, 200, 80), shine = C(255, 246, 200);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = 99f, d2 = 99f; Vector2 c1 = Vector2.zero; int id = 0;
                    for (int k = 0; k < pts.Length; k++)
                        for (int oy = -16; oy <= 16; oy += 16)
                            for (int ox = -16; ox <= 16; ox += 16)
                            {
                                var cc = pts[k] + new Vector2(ox, oy);
                                float ddx = Mathf.Abs(q.x - cc.x), ddy = Mathf.Abs(q.y - cc.y);
                                // the hexagon 16 wide and 12 tall (upright sides 4 high, 2:1 slants) is the unit
                                float d = Mathf.Max(ddx / 8f, (ddx * 0.5f + ddy) / 6f) * 7f;
                                if (d < d1) { d2 = d1; d1 = d; c1 = cc; id = k; }
                                else if (d < d2) d2 = d;
                            }
                    // a cell's own number: the same for the copies of a centre across the tile edge
                    int cx = Mathf.RoundToInt(((c1.x % 16f) + 16f) % 16f), cy = Mathf.RoundToInt(((c1.y % 16f) + 16f) % 16f);
                    float r = N(cx + v * 3, cy, s);
                    float edge = d2 - d1;
                    Vector2 off = q - c1;
                    Color32 col;
                    if (edge < 1.6f)
                    {
                        // the wax wall: lit on the side facing up-left, shaded facing down-right
                        float facing = -off.x * 0.5f + off.y * 0.8f;
                        col = edge < 0.7f ? (facing > 1f ? wallD : wallL) : (facing > 0f ? wall : wallL);
                    }
                    else
                    {
                        float depth = edge;                                  // 1.6 at the wall, grows to the middle
                        bool shadow = off.y > 1f && depth < 4f;              // the wall's shadow over the upper part of the cell
                        int kind = back ? 0 : r < 0.25f ? 0 : r < 0.65f ? 1 : 2;     // 0 empty, 1 honey, 2 capped
                        if (kind == 0) col = shadow || depth < 3f ? deepC : emptyC;
                        else if (kind == 1)
                        {
                            col = shadow ? honD : (off.y < -2.5f ? hon : Lerp(hon, honL, 0.45f));
                            if (!shadow && off.x < -0.5f && off.x > -4f && off.y < 1f && off.y > -1.5f) col = honL;
                            if (off.x > -3.5f && off.x < -2f && off.y > -0.5f && off.y < 1f) col = shine;
                        }
                        else
                        {
                            // a dome: lit up-left, a ring of shade where it meets the wall
                            float lit = -off.x * 0.45f + off.y * 0.55f;
                            col = depth < 2.4f ? capD : lit > 1.8f ? capL : lit < -1.8f ? capD : cap;
                        }
                    }
                    px.Set(x, y, col);
                }
            if (back) return px;
            Edges(px, mask, p, p.deep);
            if ((mask & 1) != 0)
                for (int x = 0; x < 16; x++)
                {
                    if (px.Get(x, 15).a == 0) continue;
                    int depth = 2 + (N(x, 3, s) > 0.6f ? 1 : 0);
                    for (int d = 0; d < depth; d++) px.Set(x, 15 - d, d == 0 ? p.topL : d == depth - 1 ? p.topD : p.top);
                    if (N(x, 9, s) > 0.8f) { int len = 1 + (int)(N(x, 11, s) * 3f); for (int k = 0; k < len; k++) px.Set(x, 15 - depth - k, k == len - 1 ? honD : hon); }
                }
            return px;
        }

        // ------------------------------------------------------------------ shaded shapes for the bosses

        /// <summary>Fills an ellipse turned by 'ang' (radians), handing the colour function its own coordinates
        /// (u along its long axis, v across, both -1..1) and how much light falls there (lit from the top-left).</summary>
        static void Blob(Px p, float cx, float cy, float rx, float ry, float ang, System.Func<float, float, float, Color32> col)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            int r = (int)Mathf.Max(rx, ry) + 2;
            for (int y = (int)cy - r; y <= cy + r; y++)
                for (int x = (int)cx - r; x <= cx + r; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;
                    float u = lx / rx, v = ly / ry, d = u * u + v * v;
                    if (d > 1f) continue;
                    float nz = Mathf.Sqrt(1f - d), nx = u * ca - v * sa, ny = u * sa + v * ca;
                    float light = Mathf.Clamp01(-nx * 0.45f + ny * 0.6f + nz * 0.62f);
                    var c = col(u, v, light);
                    if (c.a > 0) p.Set(x, y, c);
                }
        }

        static Color32 Ramp(float l, Color32 dark, Color32 mid, Color32 light)
            => l < 0.42f ? Lerp(dark, Mul(dark, 0.8f), (0.42f - l) * 1.5f) : l < 0.72f ? mid : l < 0.92f ? light : Lerp(light, C(255, 255, 255), 0.45f);

        static void Thick(Px p, float x0, float y0, float x1, float y1, float w0, float w1, Color32 col)
        {
            int n = Mathf.CeilToInt(Vector2.Distance(new Vector2(x0, y0), new Vector2(x1, y1)) * 2f) + 1;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                p.Disc(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), Mathf.Lerp(w0, w1, t) * 0.5f, col);
            }
        }

        /// <summary>A bee seen from the side, facing right, centred at (x0, y0): striped abdomen behind, fuzzy thorax,
        /// dark head with a big eye. wing 0 up, 1 down, 2 swept back; s scales it.</summary>
        static void BeeBody(Px p, float x0, float y0, float s, int wing, Color32 yellow, Color32 black, Color32 fuzz, bool stingDown = false)
        {
            Color32 wingC = C(220, 234, 255, 160), wingL = C(250, 252, 255, 200);
            // wings behind the body
            if (wing == 0) { p.Ellipse(x0 - 0.6f * s, y0 + 2.6f * s, 2.6f * s, 1.3f * s, wingC); p.Ellipse(x0 - 0.3f * s, y0 + 3f * s, 1.4f * s, 0.6f * s, wingL); }
            else if (wing == 1) { p.Ellipse(x0 - 1.2f * s, y0 + 1.5f * s, 2.8f * s, 1f * s, wingC); }
            else { p.Ellipse(x0 - 2.2f * s, y0 + 1.8f * s, 3f * s, 0.8f * s, wingC); }
            // abdomen, striped
            float ax = x0 - 2.6f * s, ay = y0 - (stingDown ? 0.6f * s : 0f);
            float rx = 2.9f * s, ry = 2.2f * s;
            for (int y = (int)(ay - ry) - 1; y <= ay + ry + 1; y++)
                for (int x = (int)(ax - rx) - 1; x <= ax + rx + 1; x++)
                {
                    float dx = (x + 0.5f - ax) / rx, dy = (y + 0.5f - ay) / ry;
                    if (dx * dx + dy * dy > 1f) continue;
                    int band = Mathf.FloorToInt((x + 0.5f - ax + rx) / Mathf.Max(1.6f, 1.2f * s));
                    Color32 col = band % 2 == 0 ? yellow : black;
                    if (dy > 0.45f) col = Lerp(col, C(255, 255, 255), 0.18f);
                    if (dy < -0.5f) col = Mul(col, 0.8f);
                    p.Set(x, y, col);
                }
            // the sting
            if (stingDown) p.Line((int)(ax - rx * 0.5f), (int)(ay - ry), (int)(ax - rx * 0.6f), (int)(ay - ry - 1.6f * s), C(40, 30, 24));
            else p.Line((int)(ax - rx), (int)ay, (int)(ax - rx - 1.4f * s), (int)(ay - 0.4f * s), C(40, 30, 24));
            // thorax, fuzzy
            p.Disc(x0 + 0.4f * s, y0 + 0.3f * s, 1.8f * s, fuzz);
            p.Disc(x0 + 0.1f * s, y0 + 0.9f * s, 0.9f * s, Lerp(fuzz, C(255, 255, 255), 0.25f));
            // head and eye, antenna
            p.Disc(x0 + 2.5f * s, y0 + 0.2f * s, 1.35f * s, black);
            p.Disc(x0 + 2.8f * s, y0 + 0.5f * s, 0.7f * s, C(70, 60, 80));
            p.Set((int)(x0 + 2.9f * s), (int)(y0 + 0.8f * s), C(210, 220, 240));
            p.Line((int)(x0 + 2.8f * s), (int)(y0 + 1.4f * s), (int)(x0 + 3.6f * s), (int)(y0 + 2.6f * s), black);
            // legs
            for (int i = 0; i < 3; i++) p.Line((int)(x0 - 0.4f * s + i * 0.8f * s), (int)(y0 - 1.2f * s), (int)(x0 - 0.8f * s + i * 0.9f * s), (int)(y0 - 2f * s), C(40, 30, 24));
        }

        /// <summary>A fat larva lying along the floor, facing right: segments from tail to head.</summary>
        static void Larva(Px p, float x0, float x1, float y0, float r, float bob, Color32 body, Color32 line, Color32 head, int frame)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / (r * 0.95f)));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float x = Mathf.Lerp(x0, x1, t);
                float rr = r * (0.65f + 0.35f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 0.8f, t)));
                float y = y0 + rr + Mathf.Sin(t * 6.3f + frame * 1.6f) * bob;
                p.Disc(x, y, rr, body);
                p.Disc(x - rr * 0.2f, y + rr * 0.35f, rr * 0.45f, Lerp(body, C(255, 255, 255), 0.35f));
                if (i > 0) p.Line((int)(x - rr * 0.55f), (int)(y - rr * 0.8f), (int)(x - rr * 0.55f), (int)(y + rr * 0.8f), line);
            }
            float hy = y0 + r * 0.9f + Mathf.Sin(6.3f + frame * 1.6f) * bob;
            p.Disc(x1 + r * 0.55f, hy, r * 0.62f, head);
            p.Set((int)(x1 + r * 0.8f), (int)(hy + r * 0.2f), C(20, 14, 10));
        }

        /// <summary>Pixels of air the honey on a wall runs out past the cell's edge, each side (HoneyCoat's frames are this much wider than a cell).</summary>
        public const int HoneyRim = 4;

        static void WaxhiveArt()
        {
            Color32 ol = C(30, 18, 8);
            Color32 yellow = C(244, 192, 52), black = C(42, 32, 26), fuzz = C(196, 140, 62);

            // honey on a wall of comb: 0 the left face, 1 the right, 2 both (drawn over the tile; foot pivot). Darker and
            // redder than the wax, glossy, and it runs out past the edge of the wall in a wavy rim with drops hanging
            // from it - so a wall that can be climbed reads apart from plain wax at a glance. Each frame is the cell
            // with HoneyRim pixels of air either side.
            {
                Color32 hOl = C(56, 22, 6), hDeep = C(150, 58, 8), hMid = C(206, 98, 14), hLit = C(240, 146, 30);
                Color32 hGlint = C(255, 236, 170), hWhite = C(255, 252, 230);
                int fw = HoneyRim + 16 + HoneyRim;
                Px Face(int side)
                {
                    var p = new Px(fw, 16);
                    // i: how far into the cell from its open face (below 0: out in the air); r: the row from the top
                    void Put(int i, int r, Color32 c)
                    {
                        int x = side == 0 ? HoneyRim + i : HoneyRim + 15 - i;
                        if (x >= 0 && x < fw && r >= 0 && r < 16) p.Set(x, 15 - r, c);
                    }
                    for (int r = 0; r < 16; r++)
                    {
                        int bulge = 1 + (int)Mathf.Round(1.2f + 1.2f * Mathf.Sin(r * 0.55f + side * 1.7f));     // 1..3 px out
                        int thick = 5 + (int)Mathf.Round(Mathf.Sin(r * 0.8f + side));
                        for (int i = -bulge; i < thick; i++)
                            Put(i, r, i == -bulge ? hOl : i == -bulge + 1 ? hLit : i >= thick - 1 ? hDeep : hMid);
                    }
                    for (int r = 2; r < 13; r++) Put(1, r, r % 5 != 0 ? hGlint : hWhite);       // the long streak of light
                    foreach (var (i, r) in new[] { (3, 4), (2, 11), (6, 7) }) Put(i, r, hWhite);
                    foreach (var (i, r0, len) in new[] { (-1, 12, 4), (-2, 5, 3) })               // drops hanging off the rim
                    {
                        for (int k = 0; k < len - 1; k++) Put(i, r0 + k, hMid);
                        Put(i, r0 + len - 1, hDeep);
                    }
                    return p;
                }
                var left = Face(0); var right = Face(1);
                var both = new Px(fw, 16);
                for (int k = 0; k < both.c.Length; k++) both.c[k] = right.c[k].a > 0 ? right.c[k] : left.c[k];
                Save(left, "Sprites/Traps/honeycoat_0", PFoot);
                Save(right, "Sprites/Traps/honeycoat_1", PFoot);
                Save(both, "Sprites/Traps/honeycoat_2", PFoot);
            }

            // honey puddle on the floor
            {
                var p = new Px(16, 5);
                p.Ellipse(8f, 1.6f, 7.6f, 1.8f, HoneyD);
                p.Ellipse(8f, 2f, 7f, 1.5f, HoneyC);
                p.Ellipse(6f, 2.6f, 3f, 0.7f, HoneyL);
                p.Set(11, 3, C(255, 250, 220));
                Save(p, "Sprites/Traps/honeypuddle", PFoot);
            }

            // full comb under the ceiling: 0 full, 1 swelling (a fat drop hangs), 2 empty
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(12, 10);
                for (int i = 0; i < 3; i++)
                {
                    float cx = 2.5f + i * 3.5f, cy = 7.5f - (i % 2) * 1.5f;
                    p.Disc(cx, cy, 2.1f, Hive.l);
                    p.Disc(cx, cy, 1.3f, f == 2 ? Hive.d : HoneyC);
                    if (f != 2) p.Set((int)cx - 1, (int)cy + 1, HoneyL);
                }
                p.Rect(0, 9, 12, 1, Hive.l);
                if (f == 0) { p.Disc(6f, 4.2f, 1.2f, HoneyC); p.Set(6, 4, HoneyL); }
                if (f == 1) { p.Ellipse(6f, 2.6f, 2f, 2.4f, HoneyC); p.Rect(5, 4, 2, 2, HoneyC); p.Set(5, 3, HoneyL); p.Set(5, 2, HoneyL); }
                p.Outline(ol);
                Save(p, $"Sprites/Traps/dripcomb_{f}", PFoot);
            }

            // a glob of honey (dropped by a full comb and by the Hive Queen)
            {
                var p = new Px(10, 11) { ox = 1, oy = 1 };      // (room all round for its outline)
                p.Disc(4f, 3.5f, 3f, HoneyC); p.Rect(3, 5, 2, 3, HoneyC); p.Set(4, 8, HoneyC);
                p.Disc(3f, 4.3f, 1.1f, HoneyL); p.Set(5, 2, HoneyD); p.Set(4, 1, HoneyD);
                p.Outline(ol);
                Save(p, "Sprites/Bosses/honeyglob", PCenter);
            }

            // a stinger, pointing right
            {
                var p = new Px(10, 3);
                for (int x = 0; x < 10; x++) { p.Set(x, 1, x > 7 ? C(250, 226, 150) : C(70, 52, 36)); if (x < 6) p.Set(x, x < 3 ? 2 : 0, C(110, 84, 58)); }
                Save(p, "Sprites/Bosses/stinger", PCenter);
            }

            // sticky silk: a tangled ball trailing a thread (flies right)
            {
                var p = new Px(10, 7);
                p.Line(0, 3, 5, 3, C(230, 226, 210)); p.Line(0, 4, 3, 2, C(200, 196, 180));
                p.Disc(6.5f, 3.5f, 2.6f, C(236, 232, 218));
                p.Line(5, 2, 8, 5, C(190, 186, 170)); p.Line(5, 5, 8, 2, C(190, 186, 170));
                p.Set(6, 4, C(255, 255, 250));
                Save(p, "Sprites/Bosses/silkshot", PCenter);
            }

            // wing dust: a loose puff of fine scales, white - tinted and faded at runtime
            {
                var p = new Px(36, 30);
                Color32 w = C(255, 255, 255, 120), wl = C(255, 255, 255, 220), wd = C(255, 255, 255, 60);
                p.Disc(18, 15, 10f, wd); p.Disc(10, 13, 6.5f, wd); p.Disc(26, 14, 7f, wd); p.Disc(17, 22, 6f, wd);
                p.Disc(18, 15, 6f, w); p.Disc(11, 13, 3.5f, w); p.Disc(25, 15, 4f, w);
                for (int i = 0; i < 60; i++)
                {
                    int x = 2 + (int)(N(i, 5, 77) * 32f), y = 2 + (int)(N(i, 11, 43) * 26f);
                    p.Set(x, y, wl);
                }
                Save(p, "Center/mothdust", PCenter);
            }

            // worker bee: 0 / 1 wings, 2 darting (wings back)
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(14, 12);
                BeeBody(p, 7f, 5f, 1f, f, yellow, black, fuzz);
                p.Outline(ol);
                Save(p, $"Sprites/Enemies/bee_{f}", PFoot);
            }

            // honey grub: 0 / 1 crawling, 2 curled into a ball
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(16, 11);
                Color32 body = C(246, 232, 196), line = C(204, 180, 136), head = C(176, 120, 52);
                if (f < 2) Larva(p, 2f, 12f, 0f, 3.2f, 0.5f, body, line, head, f);
                else
                {
                    p.Disc(8f, 5f, 4.8f, body);
                    p.Disc(7f, 6.5f, 2f, Lerp(body, C(255, 255, 255), 0.4f));
                    for (int k = 0; k < 4; k++) { float a = k * 1.57f; p.Line(8, 5, 8 + (int)(Mathf.Cos(a) * 4.5f), 5 + (int)(Mathf.Sin(a) * 4.5f), line); }
                    p.Disc(10.5f, 4f, 1.6f, head);
                    p.Set(6, 8, HoneyC); p.Set(5, 7, HoneyC);       // honey seeping
                }
                p.Outline(ol);
                Save(p, $"Sprites/Enemies/honeygrub_{f}", PFoot);
            }

            // soldier bee: 0 / 1 hovering, 2 plunging sting first
            for (int f = 0; f < 3; f++)
            {
                var p = new Px(18, 16);
                Color32 red = C(178, 84, 40), dark = C(48, 26, 20), rfuzz = C(150, 92, 52);
                if (f < 2) BeeBody(p, 9.5f, 7f, 1.35f, f, red, dark, rfuzz);
                else BeeBody(p, 9.5f, 8.5f, 1.35f, 2, red, dark, rfuzz, true);
                // its mandibles, open
                p.Set(15, 6, C(220, 200, 160)); p.Set(16, 7, C(220, 200, 160));
                p.Outline(ol);
                Save(p, $"Sprites/Enemies/soldierbee_{f}", PFoot);
            }

            // the Hive Queen: 0 / 1 hovering (wings up / down), 2 diving (abdomen curled under, sting first),
            // 3 her sting stuck in the floor, 4 calling (wings spread, forelegs raised)
            for (int f = 0; f < 5; f++)
            {
                var p = QueenPose(f);
                p.Outline(ol);
                Save(p, $"Sprites/Bosses/hivequeen_{f}", PFoot);
            }

            // the Waxmoth: 0 / 1 grub crawling, 2 grub rearing, 3 grub dazed, 4 cocoon,
            // 5 / 6 moth flying (wings up / down), 7 moth swooping, 8 moth spent on the floor
            for (int f = 0; f < 9; f++)
            {
                var p = f <= 4 ? WaxGrubPose(f) : MothPose(f);
                p.Outline(ol);
                Save(p, $"Sprites/Bosses/waxmoth_{f}", PFoot);
            }

            // Beekeeper's Veil: a wide straw hat with a fine veil hanging from the brim
            {
                var p = new Px(16, 16);
                p.Ellipse(8f, 11f, 7.5f, 1.6f, C(214, 186, 120)); p.Ellipse(8f, 13f, 3.6f, 2.4f, C(232, 206, 140)); p.Rect(5, 12, 7, 1, C(150, 110, 60));
                for (int y = 2; y < 10; y++)
                    for (int x = 2; x < 15; x++)
                        if ((x + y) % 2 == 0 && Mathf.Abs(x - 8) < 6 - (10 - y) * 0.15f) p.Set(x, y, C(236, 236, 226, 200));
                p.Line(2, 2, 14, 2, C(200, 200, 190));
                p.Outline(ol);
                Save(p, "Sprites/Items/beekeeperveil", PItem);
            }
            // Comb Hooks: a pair of iron hooks on a grip of wax comb
            {
                var p = new Px(16, 16);
                for (int k = 0; k < 2; k++)
                {
                    int x0 = 3 + k * 7;
                    p.Rect(x0, 2, 3, 6, C(214, 160, 70)); p.Set(x0 + 1, 4, C(240, 200, 110)); p.Set(x0 + 1, 6, HoneyC);
                    p.Rect(x0 + 1, 8, 1, 5, C(150, 150, 160));
                    p.Line(x0 + 1, 13, x0 + 3, 13, C(150, 150, 160)); p.Set(x0 + 3, 12, C(200, 200, 210)); p.Set(x0 + 3, 11, C(200, 200, 210));
                }
                p.Outline(ol);
                Save(p, "Sprites/Items/combhooks", PItem);
            }

            WaxhiveAchievementArt();
        }

        // ------------------------------------------------------------------ the two bosses, drawn large and shaded

        /// <summary>Like Blob, but where something is drawn already its colour is mixed in by the alpha (a wing seen
        /// through) instead of leaving a hole.</summary>
        static void Glass(Px p, float cx, float cy, float rx, float ry, float ang, System.Func<float, float, float, Color32> col)
        {
            var under = p.Copy();
            Blob(p, cx, cy, rx, ry, ang, col);
            for (int y = 0; y < p.h; y++)
                for (int x = 0; x < p.w; x++)
                {
                    var was = under.Get(x, y); var now = p.Get(x, y);
                    if (was.a == 255 && now.a < 255 && !now.Equals(was))
                    {
                        var m = Lerp(was, now, now.a / 255f * 0.8f); m.a = 255;
                        p.Set(x, y, m);
                    }
                }
        }

        static Color32 WingCol(float u, float v, float l)
        {
            if (u * u + v * v > 0.8f) return C(236, 244, 255, 190);
            if (Mathf.Abs(v - 0.2f * u) < 0.08f || Mathf.Abs(v + 0.45f - 0.1f * u) < 0.07f || (((u + 1f) * 3f) % 1f) < 0.1f) return C(150, 172, 210, 200);
            return l > 0.85f ? C(250, 252, 255, 170) : C(200, 222, 255, 120);
        }

        static Px QueenPose(int f)
        {
            var p = new Px(92, 84);         // (tall enough for her wings raised: no tip is cut off)
            Color32 goldD = C(162, 88, 14), gold = C(236, 166, 38), goldL = C(255, 216, 96);
            Color32 blkD = C(22, 15, 14), blk = C(50, 36, 32), blkL = C(98, 80, 70);
            Color32 furD = C(118, 66, 26), fur = C(186, 118, 46), furL = C(236, 178, 92);
            Color32 hdD = C(20, 14, 18), hd = C(48, 38, 46), hdL = C(102, 92, 108);
            bool curled = f == 2 || f == 3;
            var T = f == 2 ? new Vector2(54f, 52f) : f == 3 ? new Vector2(54f, 38f) : new Vector2(54f, 30f);      // (diving she is still in the air: the whole sting shows)
            float abd = curled ? -Mathf.PI / 2f + 0.45f : Mathf.PI + 0.35f;
            float wb, wf;
            switch (f) { case 0: wb = 1.95f; wf = 1.6f; break; case 1: wb = 2.75f; wf = 2.5f; break; case 2: wb = 2.55f; wf = 2.3f; break; case 3: wb = 2.95f; wf = 3.1f; break; default: wb = 1.75f; wf = 1.15f; break; }
            Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            var wp = T + new Vector2(-2f, 6f);

            // the far pair of wings
            Glass(p, wp.x + Dir(wb).x * 15f, wp.y + Dir(wb).y * 15f, 19f, 6.5f, wb, WingCol);
            // abdomen: banded gold and black, and the sting
            var ad = Dir(abd);
            var A = T + ad * 23f;
            Blob(p, A.x, A.y, 19f, 13.5f, abd, (u, v, l) =>
            {
                int band = Mathf.FloorToInt((u + 1.2f) * 3f);
                bool dark = band % 2 == 1 && u > -0.75f;
                var c = dark ? Ramp(l, blkD, blk, blkL) : Ramp(l, goldD, gold, goldL);
                if ((((u + 1.2f) * 3f) % 1f) < 0.12f && u > -0.75f) c = Mul(c, 0.75f);        // the fold between two rings
                return c;
            });
            var tipB = A + ad * 18f;
            Thick(p, tipB.x, tipB.y, tipB.x + ad.x * 13f, tipB.y + ad.y * 13f, 3.4f, 0.9f, C(38, 24, 20));
            Thick(p, tipB.x - ad.y * 0.8f, tipB.y + ad.x * 0.8f, tipB.x + ad.x * 10f - ad.y * 0.5f, tipB.y + ad.y * 10f + ad.x * 0.5f, 0.9f, 0.6f, C(150, 120, 100));
            // legs, jointed, under the thorax
            for (int i = 0; i < 3; i++)
            {
                var hip = T + new Vector2(-4f + i * 4f, -7f);
                Vector2 knee, foot;
                if (f == 4 && i > 0) { knee = hip + new Vector2(5f + i * 2f, 5f); foot = knee + new Vector2(6f, 6f); }
                else if (f == 3) { knee = hip + new Vector2(-6f + i * 6f, -5f); foot = knee + new Vector2(-4f + i * 4f, -9f); }
                else { knee = hip + new Vector2(-3f + i * 2f, -7f); foot = knee + new Vector2(-5f + i * 3f, -6f); }
                Thick(p, hip.x, hip.y, knee.x, knee.y, 3f, 2.4f, blk);
                Thick(p, knee.x, knee.y, foot.x, foot.y, 2.2f, 1.2f, blk);
                p.Set((int)knee.x, (int)knee.y, blkL);
                p.Set((int)foot.x + 1, (int)foot.y, blkL);
            }
            // thorax, thick fur
            Blob(p, T.x, T.y, 10.5f, 10f, 0f, (u, v, l) =>
            {
                var c = Ramp(l, furD, fur, furL);
                if (N((int)(u * 14f) + 40, (int)(v * 14f) + 40, 17) > 0.78f) c = Lerp(c, furL, 0.6f);
                return c;
            });
            // head, with a great red eye, mandibles and elbowed feelers
            var H = curled ? T + new Vector2(12f, -2f) : T + new Vector2(13f, 2f);
            Blob(p, H.x, H.y, 8f, 8.5f, 0f, (u, v, l) => Ramp(l, hdD, hd, hdL));
            Blob(p, H.x + 1.5f, H.y + 1.5f, 3.8f, 5.6f, 0.3f, (u, v, l) => Ramp(l, C(104, 12, 16), C(200, 34, 40), C(255, 120, 100)));
            p.Set((int)H.x, (int)H.y + 4, C(255, 236, 230)); p.Set((int)H.x + 1, (int)H.y + 4, C(255, 200, 190));
            float jaw = f == 4 ? 1.6f : 1f;
            Thick(p, H.x + 5f, H.y - 4f, H.x + 10f, H.y - 6f * jaw, 2.6f, 1.8f, C(120, 74, 24));
            Thick(p, H.x + 10f, H.y - 6f * jaw, H.x + 8f, H.y - 9f * jaw, 1.8f, 1f, C(120, 74, 24));
            Thick(p, H.x + 5f, H.y - 2f, H.x + 11f, H.y - 1f, 2.4f, 1.6f, C(176, 122, 44));
            Thick(p, H.x + 11f, H.y - 1f, H.x + 10f, H.y - 4f, 1.6f, 1f, C(176, 122, 44));
            Thick(p, H.x + 1f, H.y + 7f, H.x + 6f, H.y + 14f, 1.6f, 1.4f, blk);
            Thick(p, H.x + 6f, H.y + 14f, H.x + 14f, H.y + 16f, 1.4f, 1.4f, blk);
            p.Disc(H.x + 14.5f, H.y + 16f, 1.3f, blk);
            // the crown of wax and gold
            {
                int cx0 = (int)H.x - 6, cy0 = (int)(H.y + 7f);
                for (int x = 0; x < 11; x++)
                {
                    p.Set(cx0 + x, cy0, goldD); p.Set(cx0 + x, cy0 + 1, gold); p.Set(cx0 + x, cy0 + 2, x < 4 ? goldL : gold);
                }
                foreach (int sx in new[] { 0, 3, 6, 9 })
                {
                    p.Rect(cx0 + sx, cy0 + 3, 2, 2, gold); p.Set(cx0 + sx, cy0 + 5, goldL); p.Set(cx0 + sx, cy0 + 6, C(255, 240, 180));
                }
                p.Disc(cx0 + 5.5f, cy0 + 1.5f, 1.3f, C(210, 30, 56)); p.Set(cx0 + 5, cy0 + 2, C(255, 190, 200));
            }
            // the near pair of wings over it all
            Glass(p, wp.x + Dir(wf).x * 17f, wp.y + Dir(wf).y * 17f, 21f, 7f, wf, WingCol);
            if (f == 3)
                foreach (var (sx, sy) in new[] { (-4, 13), (2, 16), (7, 12) })
                { var s = H + new Vector2(sx, sy); p.Set((int)s.x, (int)s.y, C(255, 255, 220)); p.Set((int)s.x + 1, (int)s.y, C(255, 230, 120)); p.Set((int)s.x, (int)s.y + 1, C(255, 230, 120)); }
            return p;
        }

        static Px WaxGrubPose(int f)
        {
            var p = new Px(92, 48);
            if (f == 4)
            {
                // the cocoon: a great bale of silk, wound round and round, threads trailing to the floor
                Blob(p, 44f, 21f, 36f, 20f, 0.05f, (u, v, l) =>
                {
                    var c = Ramp(l, C(176, 170, 152), C(222, 218, 204), C(246, 244, 236));
                    if ((((u * 5f + v * 2.6f) % 1f) + 1f) % 1f < 0.12f) c = Mul(c, 0.84f);
                    if ((((u * 3.2f - v * 3.5f) % 1f) + 1f) % 1f < 0.08f) c = Mul(c, 0.9f);
                    return c;
                });
                for (int i = 0; i < 6; i++) p.Line(14 + i * 12, 2, 18 + i * 12 + (i % 2) * 3, 0, C(210, 206, 192));
                return p;
            }
            Color32 skD = C(168, 150, 120), sk = C(224, 210, 184), skL = C(248, 242, 226);
            Color32 hdD = C(66, 36, 16), hd = C(120, 72, 30), hdL = C(178, 122, 60);
            float bob = f == 3 ? 0f : 1.1f;
            var segs = new System.Collections.Generic.List<Vector3>();     // x, y, radius
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f, r = 9f + 3.2f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 0.85f, t));
                if (f == 2 && i >= 4)
                {
                    int k = i - 3;
                    segs.Add(new Vector3(8f + 3f * 6.4f + k * 5f, r + k * 5.4f, r - k * 0.5f));
                }
                else segs.Add(new Vector3(8f + i * 6.4f, r + Mathf.Sin(t * 6.3f + f * 1.7f) * bob, r));
            }
            // prolegs under the body
            foreach (var s in segs) if (s.y - s.z < 2f) { p.Rect((int)s.x - 1, 0, 3, 2, C(150, 128, 100)); p.Set((int)s.x, 0, C(110, 90, 70)); }
            foreach (var s in segs)
                Blob(p, s.x, s.y, 5.8f, s.z, f == 2 && s.y > 14f ? 0.7f : 0f, (u, v, l) =>
                {
                    var c = Ramp(l, skD, sk, skL);
                    if (v > 0.62f) c = Lerp(c, C(150, 124, 92), 0.55f);                                // the darker back
                    if (u * u * 4f + (v + 0.1f) * (v + 0.1f) * 22f < 0.35f) c = C(96, 62, 40);            // a breathing hole
                    if (u < -0.82f) c = Mul(c, 0.85f);                                                      // the fold before it
                    return c;
                });
            var last = segs[segs.Count - 1];
            var H = f == 2 ? new Vector2(last.x + 6f, last.y + 6f) : new Vector2(last.x + 9f, f == 3 ? last.y - 2f : last.y + 1f);
            // head capsule
            Blob(p, H.x, H.y, 8.6f, 9.6f, f == 2 ? 0.5f : 0f, (u, v, l) =>
            {
                var c = Ramp(l, hdD, hd, hdL);
                if (Mathf.Abs(v - 0.15f) < 0.07f || Mathf.Abs(u + 0.1f) < 0.05f) c = Mul(c, 0.78f);     // the plates of the shell
                return c;
            });
            // eyes: a cluster of small black ones, two of them glowing
            if (f == 3)
            {
                foreach (var (ex, ey) in new[] { (2, 3), (5, 2) }) { p.Set((int)H.x + ex - 1, (int)H.y + ey - 1, C(255, 255, 255)); p.Set((int)H.x + ex + 1, (int)H.y + ey + 1, C(255, 255, 255)); p.Set((int)H.x + ex, (int)H.y + ey, C(255, 255, 255)); p.Set((int)H.x + ex - 1, (int)H.y + ey + 1, C(255, 255, 255)); p.Set((int)H.x + ex + 1, (int)H.y + ey - 1, C(255, 255, 255)); }
                foreach (var (sx, sy) in new[] { (-2, 14), (4, 16), (9, 13) }) { p.Set((int)H.x + sx, (int)H.y + sy, C(255, 255, 220)); p.Set((int)H.x + sx + 1, (int)H.y + sy, C(255, 230, 120)); }
            }
            else
            {
                p.Disc(H.x + 3f, H.y + 3f, 1.6f, C(255, 160, 40)); p.Set((int)H.x + 3, (int)H.y + 3, C(255, 240, 190));
                p.Disc(H.x + 6f, H.y + 1.5f, 1.3f, C(255, 140, 30));
                p.Set((int)H.x + 1, (int)H.y + 5, C(20, 12, 8)); p.Set((int)H.x + 5, (int)H.y + 5, C(20, 12, 8));
            }
            // mandibles: two great hooks, wider when it rears
            float open = f == 2 ? 2f : f == 3 ? 0.5f : 1f;
            Color32 md = C(40, 24, 12), ml = C(150, 100, 50);
            var jaw = f == 2 ? new Vector2(H.x + 5f, H.y + 2f) : new Vector2(H.x + 6f, H.y - 3f);
            Thick(p, jaw.x, jaw.y, jaw.x + 7f, jaw.y - 3f * open, 3.4f, 2.4f, md);
            Thick(p, jaw.x + 7f, jaw.y - 3f * open, jaw.x + 5f, jaw.y - 7f * open, 2.4f, 1f, md);
            Thick(p, jaw.x, jaw.y + 3f, jaw.x + 8f, jaw.y + 3f + 2f * open, 3.2f, 2.2f, md);
            Thick(p, jaw.x + 8f, jaw.y + 3f + 2f * open, jaw.x + 7f, jaw.y + 0.5f, 2.2f, 1f, md);
            p.Line((int)jaw.x + 1, (int)jaw.y + 1, (int)jaw.x + 6, (int)(jaw.y - 2f * open), ml);
            return p;
        }

        static Px MothPose(int f)
        {
            // (tall enough for a wing raised all the way: no tip is cut off)
            var p = new Px(112, 96);
            bool spent = f == 8;
            var B = spent ? new Vector2(62f, 13f) : new Vector2(60f, 30f);
            Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            System.Func<float, float, float, Color32> Wing(float spotU, bool hind) => (u, v, l) =>
            {
                Color32 c = hind ? Ramp(l, C(110, 76, 62), C(160, 118, 98), C(200, 164, 140)) : Ramp(l, C(96, 80, 64), C(148, 128, 104), C(192, 174, 148));
                if (Mathf.Abs(u + 0.2f) < 0.07f || Mathf.Abs(u - 0.75f + v * 0.1f) < 0.05f) c = C(78, 60, 46);          // dark bands
                if (N((int)(u * 30f) + 50, (int)(v * 30f) + 50, hind ? 5 : 9) > 0.86f) c = Lerp(c, C(230, 220, 200), 0.4f);   // dust
                if (u * u + v * v > 0.84f) c = C(218, 204, 180);                                                          // the fringe
                float dx = (u - spotU) * (hind ? 22f : 30f), dy = (v - 0.05f) * (hind ? 12f : 13f), dd = dx * dx + dy * dy;
                if (dd < 30f) c = dd < 2f ? C(255, 246, 226) : dd < 9f ? C(26, 18, 14) : dd < 18f ? C(236, 150, 40) : C(64, 42, 28);  // the eye spot
                return c;
            };
            void Pair(Vector2 pivot, float fore, float hind, float squash)
            {
                Blob(p, pivot.x + Dir(hind).x * 19f, pivot.y + Dir(hind).y * 19f, 22f, 12f * squash, hind, Wing(0.25f, true));
                Blob(p, pivot.x + Dir(fore).x * 27f, pivot.y + Dir(fore).y * 27f, 30f, 13f * squash, fore, Wing(0.45f, false));
            }
            // spent on the floor: seen from the side like the rest, its wings let down over its back to rest their tips on the floor
            if (spent) Pair(B + new Vector2(2f, 6f), Mathf.PI + 0.2f, Mathf.PI + 0.02f, 0.9f);
            else if (f == 5) Pair(B + new Vector2(2f, 4f), 1.95f, 2.5f, 1f);
            else if (f == 6) Pair(B + new Vector2(2f, 3f), 3.55f, 3.3f, 1f);
            // furry abdomen with rings, thorax, head with great glowing eyes
            Blob(p, B.x - 13f, B.y - 1f, 13f, 7f, 0.12f, (u, v, l) =>
            {
                var c = Ramp(l, C(116, 96, 76), C(170, 150, 124), C(212, 196, 170));
                if ((((u + 1f) * 3.5f) % 1f) < 0.16f) c = Mul(c, 0.8f);
                return c;
            });
            for (int i = 0; i < 3; i++) { var hip = B + new Vector2(-1f + i * 3.5f, -5f); Thick(p, hip.x, hip.y, hip.x - 2f + i * 2f, hip.y - 6f, 1.6f, 1.1f, C(70, 56, 44)); }
            Blob(p, B.x + 3f, B.y + 1f, 8.5f, 8.5f, 0f, (u, v, l) =>
            {
                var c = Ramp(l, C(140, 118, 94), C(204, 186, 156), C(238, 228, 206));
                if (N((int)(u * 12f) + 30, (int)(v * 12f) + 30, 23) > 0.75f) c = Lerp(c, C(250, 244, 230), 0.5f);
                return c;
            });
            var H = B + new Vector2(12f, 2f);
            Blob(p, H.x, H.y, 5.6f, 6f, 0f, (u, v, l) => Ramp(l, C(120, 100, 80), C(176, 156, 128), C(214, 200, 176)));
            Blob(p, H.x + 1.6f, H.y + 0.5f, 3.2f, 3.8f, 0f, (u, v, l) => Ramp(l, C(150, 56, 10), C(240, 136, 30), C(255, 224, 130)));
            p.Set((int)H.x + 1, (int)H.y + 2, C(255, 255, 230));
            // feathered feelers
            for (int side = 0; side < 2; side++)
            {
                Vector2 a = H + new Vector2(1f + side * 2f, 5f), b = H + new Vector2(8f + side * 5f, 17f - side * 3f);
                p.Line((int)a.x, (int)a.y, (int)b.x, (int)b.y, C(120, 100, 76));
                for (int k = 1; k < 6; k++) { var q = Vector2.Lerp(a, b, k / 6f); p.Set((int)q.x - 1, (int)q.y + 1, C(160, 140, 110)); p.Set((int)q.x + 1, (int)q.y - 1, C(160, 140, 110)); }
            }
            // the near wings, when swept back or folded down they come over the body
            if (f == 7) Pair(B + new Vector2(2f, 4f), 2.85f, 3.05f, 0.85f);
            if (spent) foreach (var (sx, sy) in new[] { (-2, 12), (4, 15), (9, 11) }) { var s = H + new Vector2(sx, sy); p.Set((int)s.x, (int)s.y, C(255, 255, 220)); p.Set((int)s.x + 1, (int)s.y, C(255, 230, 120)); }
            return p;
        }

        static void FillTri(Px p, Vector2 a, Vector2 b, Vector2 c, Color32 col)
        {
            int x0 = (int)Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = (int)Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1;
            int y0 = (int)Mathf.Min(a.y, Mathf.Min(b.y, c.y)), y1 = (int)Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1;
            float Side(Vector2 u, Vector2 v, Vector2 q) => (v.x - u.x) * (q.y - u.y) - (v.y - u.y) * (q.x - u.x);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = Side(a, b, q), d2 = Side(b, c, q), d3 = Side(c, a, q);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos)) p.Set(x, y, col);
                }
        }

        static void WaxhiveAchievementArt()
        {
            {
                var v = new Px(24, 24);
                v.Rect(0, 0, 24, 24, C(60, 36, 14));
                for (int i = 0; i < 4; i++) v.Disc(4 + i * 6, 3, 2.6f, C(110, 70, 26));
                v.Disc(12f, 11f, 6.5f, C(52, 32, 22));                                                  // her head
                v.Disc(14.5f, 12f, 3f, C(90, 70, 90)); v.Set(15, 13, C(220, 230, 250));
                v.Line(9, 16, 6, 21, C(52, 32, 22)); v.Line(15, 16, 18, 21, C(52, 32, 22));
                v.Rect(7, 17, 11, 3, C(255, 214, 80)); for (int i = 0; i < 4; i++) v.Set(7 + i * 3, 20, C(255, 214, 80));   // the crown
                v.Set(12, 18, C(220, 60, 60));
                Save(v, "UI/ach_boss_hivequeen", PCenter);
            }
            {
                var v = new Px(24, 24);
                v.Rect(0, 0, 24, 24, C(28, 24, 30));
                v.Rect(10, 2, 4, 9, C(240, 226, 190)); v.Set(12, 11, C(40, 30, 24));                     // a snuffed candle
                v.Line(12, 12, 13, 15, C(150, 150, 160)); v.Line(13, 15, 12, 18, C(130, 130, 140));     // its smoke
                v.Ellipse(7f, 16f, 5.5f, 3.5f, C(150, 132, 110)); v.Ellipse(17f, 16f, 5.5f, 3.5f, C(150, 132, 110));
                v.Disc(6f, 16f, 1.4f, C(60, 44, 34)); v.Disc(18f, 16f, 1.4f, C(60, 44, 34));
                v.Ellipse(12f, 16f, 1.6f, 4f, C(186, 168, 140));
                Save(v, "UI/ach_boss_waxmoth", PCenter);
            }
        }
    }
}

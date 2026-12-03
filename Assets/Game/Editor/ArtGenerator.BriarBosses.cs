using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The Briarwood's two bosses, drawn for ArtGenerator.Briarwood: the Elderbark, an ancient tree too big for its
    /// hall that never moves, its bark in long ridges of grain, fighting with its roots; and the Monkey King, drawn
    /// like the canopy's monkeys, only a king.
    /// </summary>
    public static partial class ArtGenerator
    {
        /// <summary>A 24 x 24 badge cut from a picture: the w x h box at (x, y), one pixel taken every 'step',
        /// laid on a ground colour.</summary>
        static Px Badge(Px src, int x, int y, int w, int h, int step, Color32 ground)
        {
            var v = new Px(24, 24);
            v.Rect(0, 0, 24, 24, ground);
            int ox = (24 - w / step) / 2, oy = (24 - h / step) / 2;
            for (int j = 0; j < h / step; j++)
                for (int i = 0; i < w / step; i++)
                {
                    var c = src.Get(x + i * step + step / 2, y + j * step + step / 2);
                    if (c.a > 0) v.Set(ox + i, oy + j, c);
                }
            return v;
        }

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewBriarBosses -previewOut dir
        /// writes the tree's three pictures, its roots, and the tree with a spear and a lash in front of its trunk.</summary>
        public static void PreviewBriarBosses()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/BossPreview";
            System.IO.Directory.CreateDirectory(dir);
            for (int f = 0; f < 3; f++) ElderbarkPose(f).Save(System.IO.Path.Combine(dir, $"elderbark_{f}.png"));
            {
                var t = ElderbarkPose(0);
                void Over(Px q, int ox) { for (int y = 0; y < q.h; y++) for (int x = 0; x < q.w; x++) { var c = q.Get(x, y); if (c.a > 0) t.Set(ox + x, y, c); } }
                Over(ElderSpear(), 160); Over(ElderLash(1), 214);
                t.Save(System.IO.Path.Combine(dir, "roots_tree.png"));
                for (int f = 0; f < 4; f++) ElderLash(f).Save(System.IO.Path.Combine(dir, $"roots_lash{f}.png"));
                ElderSpear().Save(System.IO.Path.Combine(dir, "roots_spear.png"));
            }
            for (int f = 0; f < 10; f++) MonkeyKingPose(f).Save(System.IO.Path.Combine(dir, $"monkeyking_{f}.png"));
            // the Monkey King hanging from his bough
            var m = new Px(128, 70);
            void Put(Px q, int ox, int oy) { for (int y = 0; y < q.h; y++) for (int x = 0; x < q.w; x++) { var c = q.Get(x, y); if (c.a > 0) m.Set(ox + x, oy + y, c); } }
            Put(MonkeyKingPose(8), 40, 70 - 22 - 48 + 8);
            Put(KingBough(), 0, 48);
            m.Save(System.IO.Path.Combine(dir, "monkeyking_hang.png"));
        }

        // ------------------------------------------------------------------ the Elderbark

        static readonly Color32 EbOl = C(18, 12, 8);
        static readonly Color32 WdCrack = C(30, 19, 12), WdD = C(66, 45, 28), WdM = C(96, 66, 41), WdL = C(132, 96, 60), WdLL = C(164, 126, 82), EbPit = C(14, 8, 6);
        static readonly Color32 LfDD = C(22, 48, 26), LfD = C(38, 78, 38), LfM = C(62, 116, 50), LfL = C(100, 158, 66), LfLL = C(150, 200, 96);

        /// <summary>Wood: bark in long ridges along the grain, deep furrows between them (wavering, now and then
        /// broken), each ridge lit on its left edge and shaded on its right. 'along' runs with the grain, 'across'
        /// over it; lum darkens or lightens the whole.</summary>
        static Color32 Wood(float along, float across, int seed, float lum)
        {
            // the grain wanders, and the ridges are of uneven width (a second wave squeezes and spreads them)
            float wob = Mathf.Sin(along * 0.045f + seed) * 3f + Mathf.Sin(along * 0.13f + seed * 2.3f) * 1.2f + (SmoothN(along / 30f, across / 30f, seed + 3) - 0.5f) * 6f;
            float u = across + wob;
            float a = u / 9f + 0.32f * Mathf.Sin(u * 0.19f + seed) + 0.18f * Mathf.Sin(u * 0.47f + seed * 1.7f);
            int strand = Mathf.FloorToInt(a);
            float fr = a - strand;
            // each ridge is broken into plates of bark, the breaks at their own spacing
            float seg = 14f + N(strand, 7, seed) * 16f;
            float sp = along / seg + N(strand, 9, seed) * 3f;
            float sf = sp - Mathf.Floor(sp);
            int plate = Mathf.FloorToInt(sp);
            bool furrow = fr < 0.13f && N(strand + 500, plate, seed) > 0.25f;
            bool brk = sf < 0.055f && fr > 0.12f && N(strand, plate + 40, seed) > 0.35f;
            if (furrow || brk) return Mul(WdCrack, Mathf.Clamp(lum, 0.6f, 1f));
            // round over each ridge, lit on its left; plates lift a little at their top; big soft patches of light and shade
            float v = 1f - Mathf.Abs(fr - 0.38f) / 0.62f;
            v += (sf > 0.85f ? 0.12f : 0f) + (N(strand, plate, seed + 11) - 0.5f) * 0.25f;
            v += (SmoothN(along / 22f, across / 16f, seed + 17) - 0.5f) * 0.55f;
            v += (lum - 0.88f) * 1.6f;
            Color32 c = v > 0.92f ? WdLL : v > 0.62f ? WdL : v > 0.3f ? WdM : v > 0.02f ? WdD : Mul(WdD, 0.75f);
            return c;
        }

        /// <summary>Smooth value noise: N blended between whole steps.</summary>
        static float SmoothN(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = x - x0, ty = y - y0;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            float a = Mathf.Lerp(N(x0, y0, seed), N(x0 + 1, y0, seed), tx);
            float b = Mathf.Lerp(N(x0, y0 + 1, seed), N(x0 + 1, y0 + 1, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        /// <summary>A knot in the wood: rings round a dark heart.</summary>
        static void Knot(Px p, float cx, float cy, float r)
        {
            p.Ellipse(cx, cy, r * 1.3f, r, WdCrack); p.Ellipse(cx, cy, r * 1.05f, r * 0.8f, WdD);
            p.Ellipse(cx, cy, r * 0.75f, r * 0.55f, WdCrack); p.Ellipse(cx, cy, r * 0.45f, r * 0.32f, EbPit);
            p.Line(Mathf.RoundToInt(cx - r * 1.1f), Mathf.RoundToInt(cy + r * 0.6f), Mathf.RoundToInt(cx - r * 0.4f), Mathf.RoundToInt(cy + r * 0.9f), WdL);
        }

        /// <summary>A clump of leaves lit from the top-left, its rim broken into leaf tips.</summary>
        static void LeafClump(Px p, float cx, float cy, float r, int seed, float shade)
        {
            for (int y = (int)(cy - r - 3); y <= cy + r + 3; y++)
                for (int x = (int)(cx - r - 3); x <= cx + r + 3; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float ang = Mathf.Atan2(dy, dx);
                    float tips = 1f + 0.16f * Mathf.Abs(Mathf.Sin(ang * (5f + seed % 3) + seed));     // pointed leaf tips round the rim
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (r * tips);
                    if (d > 1f || y < 0 || x < 0 || x >= p.w || y >= p.h) continue;
                    float l = (-dx * 0.55f + dy * 0.75f) / r + (1f - d) * 0.45f;                       // lit from the top-left
                    l += (N(x / 3, y / 2, seed) - 0.5f) * 0.35f;                                        // leaves within the clump
                    Color32 c = l > 0.62f ? LfLL : l > 0.28f ? LfL : l > -0.1f ? LfM : l > -0.45f ? LfD : LfDD;
                    p.Set(x, y, Mul(c, shade));
                }
        }

        /// <summary>The Elderbark: an ancient tree that fills the back wall of its hall (25 tiles by 10; 400 x 160) and
        /// never moves: a trunk as wide as a house rising out of roots that grip the floor, two great boughs going up
        /// out of sight, a crown of leaves over it all, and a face in the bark - a heavy brow, two eyes deep in it, a
        /// split for a mouth, and below it the heartwood knot. Its weapons are its roots (ElderSpear, ElderLash). 0 watching,
        /// 1 roaring (eyes ablaze, the mouth torn open), 2 staggered (eyes dim, the knot split open and glowing: the
        /// opening).</summary>
        static Px ElderbarkPose(int f)
        {
            const int BW = 400, BH = 160;
            const float X = 200f;
            var p = new Px(BW, BH);
            float TrunkHalf(int y) => y < 30 ? 50f + Mathf.Pow((30f - y) / 30f, 2f) * 40f : 50f - (y - 30) * 0.07f;
            // the roots along the floor, their grain running out from the trunk
            foreach (var (s, len, h, seed) in new[] { (-1f, 150f, 16f, 11), (1f, 146f, 15f, 12), (-1f, 110f, 22f, 13), (1f, 104f, 21f, 14) })
                for (int y = 0; y < 40; y++)
                    for (int x = 0; x < BW; x++)
                    {
                        float d = (x - X) * s - 30f;
                        if (d < 0f || d > len) continue;
                        float t = d / len;
                        float top = h * Mathf.Pow(1f - t, 0.8f) + 2f + Mathf.Sin(t * 9f + seed) * 1.5f * (1f - t);
                        if (y > top) continue;
                        float lum = 0.75f + 0.4f * (y / Mathf.Max(1f, top));
                        p.Set(x, y, Wood(d, y * 1.6f, seed, lum));
                    }
            // the boughs, rising out of the trunk to either side
            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k <= 60; k++)
                {
                    float t = k / 60f;
                    float bx = X + s * (24f + t * 140f), by = 92f + Mathf.Sin(t * 1.5f) * 22f;
                    float r = Mathf.Lerp(28f, 9f, t);
                    for (int y = (int)(by - r); y <= by + r; y++)
                        for (int x = (int)(bx - r); x <= bx + r; x++)
                        {
                            if ((x - bx) * (x - bx) + (y - by) * (y - by) > r * r || x < 0 || x >= BW || y >= BH) continue;
                            float lum = 0.8f + 0.35f * (y - by + r) / (2f * r);
                            p.Set(x, y, Wood(t * 160f + (y - by) * 0.3f * s, (y - by) * 1.2f - (x - bx) * 0.4f * s, 21, lum));
                        }
                }
            // the trunk, grain running up it, lit from the left
            for (int y = 0; y < 124; y++)
                for (int x = 0; x < BW; x++)
                {
                    float hw = TrunkHalf(y);
                    if (Mathf.Abs(x - X) > hw) continue;
                    float u = (x - X) / hw;
                    float lum = Mathf.Lerp(1.08f, 0.68f, (u + 1f) * 0.5f) * (0.86f + 0.2f * y / 140f);
                    p.Set(x, y, Wood(y, (x - X) * (1f + 0.3f * Mathf.Abs(u)), 7, lum));
                }
            Knot(p, 164f, 112f, 5f); Knot(p, 236f, 36f, 4f); Knot(p, 120f, 128f, 4f);
            // the crown: clumps of leaves heaped over the boughs into a dome, its edge all leaf tips (nothing cut off by
            // the picture's edge), the back ones darker
            float Dome(float x) => 157f - 24f * Mathf.Pow((x - X) / 195f, 2f);
            for (int i = 0; i < 150; i++)
            {
                float r = 10f + N(i, 3, 811) * 9f;
                float cx = Mathf.Clamp(6f + N(i, 1, 811) * 388f, r * 1.2f + 2f, BW - r * 1.2f - 2f);
                float top = Dome(cx) - r;
                float cy = Mathf.Lerp(106f, top, N(i, 2, 811));
                float shade = 0.72f + 0.28f * Mathf.Clamp01((cy - 106f) / 40f);
                LeafClump(p, cx, cy, r, i, shade);
            }
            for (int i = 0; i < 30; i++)
            {
                float r = 8f + N(i, 6, 812) * 5f;
                float cx = Mathf.Clamp(20f + N(i, 4, 812) * 360f, r * 1.2f + 2f, BW - r * 1.2f - 2f);
                float cy = Mathf.Lerp(112f, Dome(cx) - r - 3f, N(i, 5, 812) * 0.7f);
                LeafClump(p, cx, cy, r, i + 100, 1f);
            }
            for (int i = 0; i < 20; i++)
            {
                int bx = 20 + (int)(N(i, 5, 901) * 360f), by = 126 + (int)(N(i, 6, 901) * 30f);
                var c = p.Get(bx, by);
                if (c.g > c.r + 15) { p.Disc(bx, by, 1.3f, C(196, 40, 52)); p.Set(bx, by + 1, C(255, 150, 150)); }
            }
            // the face: a heavy brow of bark, two eyes deep under it, a split for a mouth
            Color32 eye = f == 1 ? C(255, 236, 150) : f == 2 ? C(110, 80, 30) : C(255, 196, 70);
            for (int x = 152; x <= 248; x++)
            {
                int by = Mathf.RoundToInt(98f + Mathf.Abs(x - X) * 0.17f);
                for (int y = by; y < by + 9; y++) p.Set(x, y, Wood(x * 0.8f, y * 2.2f, 33, y == by + 8 ? 1.12f : 1.02f));
                p.Set(x, by + 9, WdLL);
                for (int y = by - 6; y < by; y++) p.Set(x, y, Mul(p.Get(x, y), 0.45f));
            }
            foreach (int side in new[] { -1, 1 })
            {
                float ex = X + side * 24f, ey = 88f;
                p.Ellipse(ex, ey, 15f, 8f, WdCrack); p.Ellipse(ex, ey, 13f, 6.5f, EbPit);
                int glow = f == 1 ? 5 : f == 2 ? 2 : 4;
                p.Ellipse(ex + side * 1f, ey, glow + 2f, glow * 0.7f + 0.5f, eye);
                if (f != 2) p.Ellipse(ex + side * 1f, ey + 0.5f, glow * 0.5f, glow * 0.35f, C(255, 250, 220));
            }
            int open = f == 1 ? 13 : 5;
            for (int x = 166; x <= 234; x++)
            {
                float t = (x - 166) / 68f;
                int my = 60 + Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * 3f);
                int hh = Mathf.RoundToInt(open * Mathf.Sin(t * Mathf.PI));
                for (int y = my - hh; y <= my + 2; y++) p.Set(x, y, EbPit);
                if (x % 7 == 0 && hh > 2) { p.Line(x, my + 2, x + 1, my - 2, C(196, 168, 120)); p.Line(x + 3, my - hh, x + 4, my - hh + 4, C(196, 168, 120)); }
                p.Set(x, my + 3, WdLL);
            }
            // the heartwood knot in its chest: shut, or split open and glowing
            if (f == 2)
            {
                p.Ellipse(X, 30f, 15f, 11f, WdCrack); p.Ellipse(X, 30f, 11f, 8f, C(120, 60, 10)); p.Ellipse(X, 30f, 8f, 5.5f, C(250, 170, 50)); p.Ellipse(X, 31f, 4f, 2.5f, C(255, 240, 180));
                p.Line(200, 41, 192, 50, WdCrack); p.Line(200, 19, 208, 10, WdCrack);
            }
            else Knot(p, X, 30f, 11f);
            p.Outline(EbOl);
            return p;
        }

        /// <summary>The wood of a root it attacks with: young moss-green root (it reads against the brown trunk and the
        /// blue-green forest behind), red thorns.</summary>
        static Color32 RootWood(float along, float across, int seed, float lum, float mid) => Lerp(Wood(along, across, seed, lum), C(104, 146, 66), 0.45f);
        static readonly Color32 RootThorn = C(214, 44, 58), RootThornD = C(120, 20, 30);

        /// <summary>A root along a smooth curve through 'pts' (from its base to its tip), r0 thick at the base thinning
        /// to r1, its grain running along it, lit on its upper side, thorns every so often.</summary>
        static void DrawRoot(Px p, Vector2[] pts, float r0, float r1, int seed)
        {
            Vector2 At(float u)
            {
                float f = u * (pts.Length - 1);
                int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, pts.Length - 2);
                float t = f - i;
                Vector2 a = pts[Mathf.Max(0, i - 1)], b = pts[i], c = pts[i + 1], d = pts[Mathf.Min(pts.Length - 1, i + 2)];
                return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
            }
            const int Steps = 260;
            float along = 0f;
            Vector2 prev = At(0f);
            for (int k = 0; k <= Steps; k++)
            {
                float u = k / (float)Steps;
                var c = At(u);
                along += (c - prev).magnitude; prev = c;
                var dir = (At(Mathf.Min(1f, u + 0.004f)) - At(Mathf.Max(0f, u - 0.004f))).normalized;
                var n = new Vector2(-dir.y, dir.x);
                if (n.y < 0f) n = -n;                                 // n points up: the lit side
                float r = Mathf.Lerp(r0, r1, Mathf.Pow(u, 0.8f));
                for (float o = -r; o <= r; o += 0.4f)
                {
                    var q = c + n * o;
                    int x = Mathf.FloorToInt(q.x), y = Mathf.FloorToInt(q.y);
                    if (x < 0 || y < 0 || x >= p.w || y >= p.h) continue;
                    p.Set(x, y, RootWood(along, o * 2.4f + 3f, seed, Mathf.Lerp(0.72f, 1.1f, (o / r + 1f) * 0.5f), Mathf.Abs(o) / r));
                }
                if (k % 26 == 13 && u < 0.88f)
                    foreach (int side in new[] { 1, -1 })
                    {
                        if ((k / 26 + (side > 0 ? 0 : 1)) % 2 == 0) continue;
                        var th = c + n * side * (r + 1.3f);
                        int tx = Mathf.FloorToInt(th.x), ty = Mathf.FloorToInt(th.y);
                        p.Set(tx, ty, RootThorn);
                        var th2 = c + n * side * (r + 0.4f);
                        p.Set(Mathf.FloorToInt(th2.x), Mathf.FloorToInt(th2.y), RootThornD);
                    }
            }
        }

        /// <summary>The spear (16 x 44): a root bursting straight up out of the floor, thorned, to a point.</summary>
        static Px ElderSpear()
        {
            var p = new Px(16, 44);
            DrawRoot(p, new[] { new Vector2(8f, -2f), new Vector2(7.2f, 12f), new Vector2(8.8f, 26f), new Vector2(8f, 43f) }, 5.6f, 0.5f, 61);
            p.Outline(EbOl);
            return p;
        }

        /// <summary>The lash (80 x 60, its base at (8, 0) in the floor): 0 breaking out of the floor, 1 reared up and
        /// curled over (the warning), 2 coming down, 3 down along the floor, its tip on the ground.</summary>
        static Px ElderLash(int f)
        {
            var p = new Px(80, 60);
            Vector2[] pts;
            switch (f)
            {
                case 0: pts = new[] { new Vector2(8f, -3f), new Vector2(9f, 6f), new Vector2(8f, 14f), new Vector2(11f, 20f) }; break;
                case 1: pts = new[] { new Vector2(8f, -3f), new Vector2(6f, 18f), new Vector2(11f, 38f), new Vector2(24f, 52f), new Vector2(40f, 54f), new Vector2(50f, 44f), new Vector2(51f, 34f) }; break;
                case 2: pts = new[] { new Vector2(8f, -3f), new Vector2(13f, 14f), new Vector2(26f, 26f), new Vector2(42f, 29f), new Vector2(58f, 22f), new Vector2(70f, 11f) }; break;
                default: pts = new[] { new Vector2(8f, -3f), new Vector2(14f, 4f), new Vector2(28f, 5.5f), new Vector2(44f, 5f), new Vector2(60f, 3.5f), new Vector2(74f, 1.2f) }; break;
            }
            DrawRoot(p, pts, 6.5f, 1.1f, 63);
            // the floor broken where it came up
            foreach (var (dx, dy) in new[] { (1, 0), (3, 1), (14, 0), (16, 1) }) p.Set(dx, dy, C(92, 70, 46));
            p.Outline(EbOl);
            return p;
        }


        /// <summary>The bough across the top of the Monkey King's clearing that he hangs from (128 x 22, laid end to end
        /// under the ceiling): a branch with its grain running along it, tufts of leaves on top, a few hanging below.</summary>
        static Px KingBough()
        {
            var p = new Px(128, 22);
            for (int x = 0; x < 128; x++)
            {
                float mid = 8f + Mathf.Sin(x * 0.07f) * 0.8f;
                for (int y = 0; y < 22; y++)
                {
                    float d = y + 0.5f - mid;
                    if (Mathf.Abs(d) > 3.2f) continue;
                    p.Set(x, y, Wood(x * 1.3f, d * 2.6f + 4f, 71, Mathf.Lerp(0.7f, 1.06f, (d + 3.2f) / 6.4f)));
                }
            }
            for (int k = 0; k < 9; k++)
            {
                float cx = 6f + k * 14.5f + N(k, 1, 77) * 4f;
                LeafClump(p, cx, 12.5f, 3f + N(k, 2, 77) * 1.6f, k + 300, 0.95f);
                if (k % 3 == 1) { p.Line((int)cx + 3, 4, (int)cx + 4, 1, WdD); LeafClump(p, cx + 4.5f, 1.8f, 1.8f, k + 400, 0.85f); }
            }
            p.Outline(EbOl);
            return p;
        }

        // ------------------------------------------------------------------ the Monkey King

        static readonly Color32 MkOl = C(30, 16, 10);
        static readonly Color32 MkFurD = C(120, 70, 30), MkFur = C(176, 112, 52), MkFurL = C(220, 160, 86);
        static readonly Color32 MkFace = C(236, 196, 152), MkFaceD = C(196, 146, 104), MkEye = C(24, 16, 12);
        static readonly Color32 MkGold = C(240, 186, 52), MkGoldD = C(176, 112, 24), MkGoldL = C(255, 236, 150);
        static readonly Color32 MkCape = C(76, 136, 58), MkCapeD = C(46, 92, 40), MkCapeL = C(120, 180, 86);

        /// <summary>A shape lit from the top-left: the dark of it, the body offset down-right, a light at the top-left.</summary>
        static void Lit(Px p, float cx, float cy, float rx, float ry, Color32 d, Color32 m, Color32 l)
        {
            p.Ellipse(cx, cy, rx, ry, d);
            p.Ellipse(cx - rx * 0.12f, cy + ry * 0.12f, rx * 0.86f, ry * 0.86f, m);
            p.Ellipse(cx - rx * 0.35f, cy + ry * 0.4f, rx * 0.4f, ry * 0.3f, l);
        }

        /// <summary>A furred limb: the shadow side, the fur over it nudged up-left, a lit streak along the top.</summary>
        static void MkLimb(Px p, Vector2 a, Vector2 b, float w, bool near)
        {
            Thick(p, a.x, a.y, b.x, b.y, w, w * 0.85f, MkFurD);
            Thick(p, a.x - 0.4f, a.y + 0.5f, b.x - 0.4f, b.y + 0.5f, w * 0.62f, w * 0.52f, near ? MkFur : Mul(MkFur, 0.82f));
        }

        static void MkHand(Px p, Vector2 h, float r, bool near)
        {
            p.Disc(h.x, h.y + 1f, r, MkFaceD);
            if (near) p.Disc(h.x - 0.4f, h.y + 1.4f, r * 0.6f, MkFace);
        }

        /// <summary>The Monkey King's head (centred on h): fur, a ruff of fluff round the face, the face shaded under
        /// the brow and the muzzle, the eyes with a glint, the gold circlet with its red stone.</summary>
        static void MkHead(Px p, Vector2 head, int f)
        {
            // the head: fur, a ruff of lighter fluff round the face, the face shaded under the brow and the muzzle
            Lit(p, head.x, head.y, 6.5f, 6f, MkFurD, MkFur, MkFurL);
            p.Disc(head.x - 1f, head.y - 4.5f, 2f, MkFurL); p.Disc(head.x + 5.5f, head.y - 4f, 1.6f, MkFur);
            p.Disc(head.x - 6f, head.y + 1f, 2f, MkFaceD); p.Disc(head.x - 6.3f, head.y + 1.3f, 1f, MkFace);
            p.Ellipse(head.x + 2.5f, head.y - 1f, 4.2f, 3.8f, MkFaceD);
            p.Ellipse(head.x + 2.1f, head.y - 0.4f, 3.5f, 3.1f, MkFace);
            p.Ellipse(head.x + 4.5f, head.y - 2.5f, 2.6f, 2f, MkFaceD);
            p.Ellipse(head.x + 4.2f, head.y - 2.1f, 1.7f, 1.2f, C(222, 178, 136));
            p.Set((int)head.x + 6, (int)head.y - 2, MkEye);
            foreach (int ex in new[] { 2, 5 })
            {
                p.Set((int)head.x + ex, (int)head.y, MkEye);
                p.Set((int)head.x + ex, (int)head.y + 1, f == 4 ? MkEye : C(255, 250, 236));
            }
            p.Line((int)head.x + 1, (int)head.y + 2, (int)head.x + 6, (int)head.y + 2, MkFurD);
            if (f == 5 || f == 3) { p.Ellipse(head.x + 5f, head.y - 4f, 1.8f, 1.4f, C(110, 30, 30)); p.Set((int)head.x + 5, (int)head.y - 3, C(250, 246, 230)); }
            // the gold circlet: a lit band, three points, the red stone
            for (int x = -5; x <= 5; x++) { p.Set((int)head.x + x, (int)head.y + 4, MkGoldD); p.Set((int)head.x + x, (int)head.y + 5, x < 0 ? MkGoldL : MkGold); }
            foreach (int x in new[] { -4, 0, 4 }) { p.Set((int)head.x + x, (int)head.y + 6, MkGold); p.Set((int)head.x + x, (int)head.y + 7, MkGoldL); }
            p.Set((int)head.x, (int)head.y + 5, C(210, 30, 50)); p.Set((int)head.x, (int)head.y + 6, C(255, 120, 130));
        }

        /// <summary>The Monkey King (48 x 48, facing right): the canopy's monkey grown big and lordly - golden fur, a
        /// pale face, a gold circlet with a red stone, a cape of leaves over his shoulders, a long ringed tail. 0
        /// crouched on a perch, 1 leaping (stretched out), 2 hanging upside down from a bough, 3 landing slam (both fists on the floor), 4 dazed (sat down, stars), 5 hooting (arms up, calling the
        /// troop), 6 / 7 loping on all fours, 8 / 9 going hand over hand along the bough (upside down). </summary>
        static Px MonkeyKingPose(int f)
        {
            var p = new Px(48, 48);
            if (f == 2 || f == 8 || f == 9)
            {
                // hanging upside down from a bough: the crouch turned over; going hand over hand along it: the walk
                // turned over (the nut he throws is its own sprite)
                var q = MonkeyKingPose(f == 2 ? 0 : f - 2);
                for (int y = 0; y < q.h; y++) for (int x = 0; x < q.w; x++) { var c = q.Get(x, y); if (c.a > 0) p.Set(x, q.h - 1 - y, c); }
                return p;
            }
            Vector2 body, head, tail0, tail1, tail2;
            Vector2 armA, handA, armB, handB, legA, footA, legB, footB;
            switch (f)
            {
                case 1:
                    body = new Vector2(22, 22); head = new Vector2(34, 26);
                    tail0 = new Vector2(12, 20); tail1 = new Vector2(3, 24); tail2 = new Vector2(4, 32);
                    armA = new Vector2(30, 24); handA = new Vector2(43, 29); armB = new Vector2(28, 22); handB = new Vector2(40, 32);
                    legA = new Vector2(16, 17); footA = new Vector2(6, 13); legB = new Vector2(18, 16); footB = new Vector2(9, 10);
                    break;
                case 3:
                    body = new Vector2(22, 13); head = new Vector2(32, 16);
                    tail0 = new Vector2(12, 12); tail1 = new Vector2(5, 17); tail2 = new Vector2(7, 25);
                    armA = new Vector2(28, 15); handA = new Vector2(36, 2); armB = new Vector2(25, 14); handB = new Vector2(30, 2);
                    legA = new Vector2(16, 8); footA = new Vector2(12, 1); legB = new Vector2(19, 8); footB = new Vector2(18, 1);
                    break;
                case 4:
                    body = new Vector2(21, 8); head = new Vector2(24, 19);
                    tail0 = new Vector2(14, 4); tail1 = new Vector2(6, 7); tail2 = new Vector2(7, 16);
                    armA = new Vector2(26, 11); handA = new Vector2(31, 2); armB = new Vector2(23, 11); handB = new Vector2(27, 3);
                    legA = new Vector2(24, 3); footA = new Vector2(35, 1); legB = new Vector2(22, 3); footB = new Vector2(31, 1);
                    break;
                case 5:
                    body = new Vector2(22, 17); head = new Vector2(25, 30);
                    tail0 = new Vector2(16, 12); tail1 = new Vector2(8, 10); tail2 = new Vector2(6, 18);
                    armA = new Vector2(27, 22); handA = new Vector2(34, 36); armB = new Vector2(18, 22); handB = new Vector2(12, 35);
                    legA = new Vector2(24, 9); footA = new Vector2(28, 1); legB = new Vector2(19, 9); footB = new Vector2(16, 1);
                    break;
                case 6:   // loping on all fours: near hand and far foot forward
                    body = new Vector2(21, 15); head = new Vector2(30, 22);
                    tail0 = new Vector2(12, 13); tail1 = new Vector2(4, 17); tail2 = new Vector2(5, 26);
                    armA = new Vector2(27, 16); handA = new Vector2(35, 2); armB = new Vector2(24, 15); handB = new Vector2(26, 2);
                    legA = new Vector2(16, 10); footA = new Vector2(10, 2); legB = new Vector2(19, 10); footB = new Vector2(22, 1);
                    break;
                case 7:   // ... and the other pair
                    body = new Vector2(21, 14); head = new Vector2(30, 21);
                    tail0 = new Vector2(12, 12); tail1 = new Vector2(3, 15); tail2 = new Vector2(3, 24);
                    armA = new Vector2(27, 15); handA = new Vector2(29, 1); armB = new Vector2(24, 14); handB = new Vector2(34, 2);
                    legA = new Vector2(16, 9); footA = new Vector2(19, 1); legB = new Vector2(19, 9); footB = new Vector2(12, 2);
                    break;
                default:
                    body = new Vector2(21, 14); head = new Vector2(30, 21);
                    tail0 = new Vector2(12, 12); tail1 = new Vector2(4, 16); tail2 = new Vector2(6, 25);
                    armA = new Vector2(27, 15); handA = new Vector2(33, 2); armB = new Vector2(24, 14); handB = new Vector2(28, 2);
                    legA = new Vector2(16, 9); footA = new Vector2(13, 1); legB = new Vector2(19, 9); footB = new Vector2(20, 1);
                    break;
            }
            // the tail: dark fur ringed with lighter bands, a pale tuft at the tip (wrapped round the bough when hanging)
            for (int k = 0; k <= 24; k++)
            {
                float t = k / 24f;
                Vector2 c = t < 0.5f ? Vector2.Lerp(tail0, tail1, t * 2f) : Vector2.Lerp(tail1, tail2, t * 2f - 1f);
                float r = Mathf.Lerp(1.7f, 1.2f, t);
                p.Disc(c.x, c.y, r, MkFurD);
                if (k % 6 < 3) p.Disc(c.x - 0.3f, c.y + 0.3f, r * 0.55f, MkFur);
            }
            p.Disc(tail2.x + 1f, tail2.y + 1f, 2f, MkFur); p.Disc(tail2.x + 0.6f, tail2.y + 1.5f, 1.1f, MkFurL);
            // the far limbs, in shadow
            MkLimb(p, armB, handB, 3.4f, false); MkHand(p, handB, 2f, false);
            MkLimb(p, legB, footB, 3.6f, false); p.Ellipse(footB.x + 1f, footB.y + 0.5f, 2.6f, 1.2f, MkFaceD);
            // the body: shadowed under, lit on the back, a pale belly
            Lit(p, body.x, body.y, 8.5f, 7f, MkFurD, MkFur, MkFurL);
            p.Ellipse(body.x + 2f, body.y - 1f, 4f, 4.5f, MkFaceD); p.Ellipse(body.x + 1.6f, body.y - 0.4f, 3.1f, 3.6f, MkFace);
            p.Set((int)body.x - 5, (int)body.y + 3, MkFurL); p.Set((int)body.x - 3, (int)body.y + 5, MkFurL); p.Set((int)body.x - 6, (int)body.y + 1, MkFurL);
            // the cape of leaves over his shoulders: each leaf shaded, lit along one edge, a vein down it
            for (int k = 0; k < 5; k++)
            {
                var lc = body + new Vector2(-6f + k * 3.2f, 5f - Mathf.Abs(k - 2) * 0.8f);
                p.Ellipse(lc.x, lc.y, 2.6f, 3.4f, MkCapeD);
                p.Ellipse(lc.x - 0.5f, lc.y + 0.5f, 1.8f, 2.6f, MkCape);
                p.Set((int)lc.x - 1, (int)lc.y + 2, MkCapeL); p.Set((int)lc.x - 1, (int)lc.y + 1, MkCapeL);
                p.Set((int)lc.x, (int)lc.y - 2, Mul(MkCapeD, 0.7f));
            }
            MkLimb(p, legA, footA, 4f, true); p.Ellipse(footA.x + 1f, footA.y + 0.5f, 2.8f, 1.3f, MkFaceD); p.Ellipse(footA.x + 0.6f, footA.y + 0.9f, 1.8f, 0.8f, MkFace);
            MkHead(p, head, f);
            MkLimb(p, armA, handA, 3.8f, true); MkHand(p, handA, 2.2f, true);
            if (f == 4) foreach (var (sx, sy) in new[] { (18, 28), (24, 30), (30, 28) }) { p.Set(sx, sy, C(255, 246, 200)); p.Set(sx + 1, sy, C(255, 220, 120)); p.Set(sx, sy + 1, C(255, 220, 120)); }
            if (f == 3) foreach (var (dx, dy) in new[] { (26, 3), (40, 4), (24, 6), (42, 7) }) p.Set(dx, dy, C(130, 104, 70));
            p.Outline(MkOl);
            return p;
        }
    }
}

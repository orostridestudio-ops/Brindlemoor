using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The choosing screen's cards (AreaChoiceScreen): each area's emblem - a framed square with one sign of the place
    /// on its own dark ground (UI/areacard_{tile set}, 32 x 32) - and the card they sit on, a sheet of parchment with
    /// scrolls in its corners (UI/areacard_back, cut in nine so it can be any size). Like every picture they are files
    /// of their own once made (only a missing one is drawn).
    /// </summary>
    public static partial class ArtGenerator
    {
        public const int EmblemSize = 32;
        public const int CardBackW = 48, CardBackH = 60, CardBackBorder = 12;

        /// <summary>The tile sets of the areas that have an emblem.</summary>
        public static readonly string[] EmblemSets = { "Mossroot", "Briarwood", "Emberdeep", "Caldera", "Frost", "Geode", "Grotto", "Gearworks", "Sandsunk", "Sporegloom", "Sunfall", "Waxhive", "Mirrormere", "Hours", "Wyrmgut" };

        /// <summary>Draws the emblems and the card that are missing.</summary>
        static void AreaCards()
        {
            foreach (var set in EmblemSets)
                Save(EmblemPx(set), "UI/areacard_" + set.ToLowerInvariant(), PCenter);
            Save(CardBackPx(), "UI/areacard_back", PCenter, new Vector4(CardBackBorder, CardBackBorder, CardBackBorder, CardBackBorder));
        }

        /// <summary>Every area of the catalogue once, with its tile set.</summary>
        static List<(AreaConfig, string)> CardAreas(GameConfig cfg)
        {
            var list = new List<(AreaConfig, string)>();
            var seen = new HashSet<AreaConfig>();
            if (cfg == null || cfg.stages == null) return list;
            foreach (var st in cfg.stages)
            {
                if (st == null || st.area == null || !seen.Add(st.area)) continue;
                var (_, _, set) = ProjectBuilder.ChallengeTheme(st.area, false);
                if (!string.IsNullOrEmpty(set)) list.Add((st.area, set));
            }
            return list;
        }

        // ---------------------------------------------------------------- drawing helpers (y up, pixel centres)

        static bool EmInside(float[] xy, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = xy.Length - 2; i < xy.Length; j = i, i += 2)
            {
                float xi = xy[i], yi = xy[i + 1], xj = xy[j], yj = xy[j + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        /// <summary>A filled shape lit from the top left: its lit side 'hi', its middle 'mid', its far side 'lo'.</summary>
        static void EmShape(Px p, float[] xy, Color32 hi, Color32 mid, Color32 lo, float band = 0.3f)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            for (int i = 0; i < xy.Length; i += 2) { x0 = Mathf.Min(x0, xy[i]); x1 = Mathf.Max(x1, xy[i]); y0 = Mathf.Min(y0, xy[i + 1]); y1 = Mathf.Max(y1, xy[i + 1]); }
            float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, r = Mathf.Max(1f, Mathf.Max(x1 - x0, y1 - y0) / 2f);
            for (int y = Mathf.FloorToInt(y0); y <= Mathf.CeilToInt(y1); y++)
                for (int x = Mathf.FloorToInt(x0); x <= Mathf.CeilToInt(x1); x++)
                {
                    if (!EmInside(xy, x + 0.5f, y + 0.5f)) continue;
                    float t = ((cx - (x + 0.5f)) + ((y + 0.5f) - cy)) / (r * 1.4f);
                    p.Set(x, y, t > band ? hi : t < -band ? lo : mid);
                }
        }

        static void EmFlat(Px p, float[] xy, Color32 col) => EmShape(p, xy, col, col, col);

        static void EmBall(Px p, float cx, float cy, float r, Color32 hi, Color32 mid, Color32 lo)
        {
            for (int y = Mathf.FloorToInt(cy - r); y <= Mathf.CeilToInt(cy + r); y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= Mathf.CeilToInt(cx + r); x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy > r * r) continue;
                    float t = (-dx + dy) / (r * 1.2f);
                    p.Set(x, y, t > 0.3f ? hi : t < -0.35f ? lo : mid);
                }
        }

        static float[] EmRot(float[] xy, float cx, float cy, float deg)
        {
            float a = deg * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            var o = new float[xy.Length];
            for (int i = 0; i < xy.Length; i += 2)
            {
                float dx = xy[i] - cx, dy = xy[i + 1] - cy;
                o[i] = cx + dx * ca - dy * sa; o[i + 1] = cy + dx * sa + dy * ca;
            }
            return o;
        }

        static float[] EmHex(float cx, float cy, float r)
        {
            var o = new float[12];
            for (int k = 0; k < 6; k++) { float a = k * 60f * Mathf.Deg2Rad; o[2 * k] = cx + Mathf.Cos(a) * r; o[2 * k + 1] = cy + Mathf.Sin(a) * r; }
            return o;
        }

        static void EmThick(Px p, int x0, int y0, int x1, int y1, Color32 col, Color32 side)
        {
            p.Line(x0 + 1, y0, x1 + 1, y1, side);
            p.Line(x0, y0, x1, y1, col);
        }

        // ---------------------------------------------------------------- the emblems

        /// <summary>Each place's ground colours (top, bottom) and its sign.</summary>
        public static Px EmblemPx(string set)
        {
            const int S = EmblemSize;
            var sign = new Px(S, S);
            Color32 top, bottom;
            switch (set)
            {
                case "Mossroot":   top = C(46, 58, 34); bottom = C(26, 30, 20); EmSprout(sign); break;
                case "Briarwood":  top = C(24, 54, 40); bottom = C(12, 26, 22); EmLeaf(sign); break;
                case "Emberdeep":  top = C(70, 32, 24); bottom = C(30, 14, 14); EmPick(sign); break;
                case "Caldera":    top = C(86, 26, 16); bottom = C(28, 10, 12); EmVolcano(sign); break;
                case "Frost":      top = C(34, 60, 104); bottom = C(16, 24, 52); EmFlake(sign); break;
                case "Geode":      top = C(52, 32, 86); bottom = C(20, 14, 40); EmCrystals(sign); break;
                case "Grotto":     top = C(22, 66, 74); bottom = C(10, 28, 38); EmDrop(sign); break;
                case "Gearworks":  top = C(60, 48, 38); bottom = C(26, 22, 22); EmGear(sign); break;
                case "Sandsunk":   top = C(120, 70, 60); bottom = C(52, 30, 44); EmPyramid(sign); break;
                case "Sporegloom": top = C(44, 30, 70); bottom = C(18, 12, 32); EmShroom(sign); break;
                case "Sunfall":    top = C(108, 140, 196); bottom = C(240, 168, 108); EmSunPeak(sign); break;
                case "Waxhive":    top = C(92, 56, 20); bottom = C(40, 22, 10); EmComb(sign); break;
                case "Mirrormere": top = C(48, 56, 92); bottom = C(26, 14, 52); EmMirror(sign); break;
                case "Hours":      top = C(46, 50, 88); bottom = C(20, 18, 40); EmHours(sign); break;
                default:           top = C(60, 60, 60); bottom = C(20, 20, 20); break;
            }
            sign.Outline(C(20, 14, 18));
            var p = new Px(S, S);
            // the ground: a soft fall from its top colour to its bottom one, a few motes of light
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float t = y / (float)(S - 1);
                    var c = Lerp(bottom, top, t);
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(S / 2f, S / 2f)) / (S * 0.7f);
                    p.Set(x, y, Mul(c, 1.15f - d * 0.45f));
                }
            if (set != "Sunfall")
                for (int k = 0; k < 7; k++)
                {
                    int x = 4 + (int)(N(k, 3, 41) * 24), y = 4 + (int)(N(k, 7, 43) * 24);
                    p.Set(x, y, Mul(Lerp(top, C(255, 255, 255), 0.5f), 1f));
                }
            p.Blit(sign, 0, 0);
            EmFrame(p);
            return p;
        }

        /// <summary>The emblem's wooden frame: dark rim, a lit bevel (lighter on its top and left), dark inner line.</summary>
        static void EmFrame(Px p)
        {
            int S = p.w;
            var rim = C(40, 26, 22); var lit = C(176, 128, 84); var wood = C(132, 90, 58); var shade = C(92, 60, 40); var inner = C(30, 20, 18);
            for (int i = 0; i < S; i++)
            {
                p.Set(i, 0, rim); p.Set(i, S - 1, rim); p.Set(0, i, rim); p.Set(S - 1, i, rim);
                if (i >= 1 && i <= S - 2)
                {
                    p.Set(i, S - 2, lit); p.Set(1, i, lit);
                    p.Set(i, 1, shade); p.Set(S - 2, i, shade);
                }
                if (i >= 2 && i <= S - 3)
                {
                    p.Set(i, S - 3, wood); p.Set(2, i, wood); p.Set(i, 2, wood); p.Set(S - 3, i, wood);
                }
                if (i >= 3 && i <= S - 4)
                {
                    p.Set(i, S - 4, inner); p.Set(3, i, inner); p.Set(i, 3, inner); p.Set(S - 4, i, inner);
                }
            }
            // the corners cut round
            p.Set(0, 0, Clear); p.Set(S - 1, 0, Clear); p.Set(0, S - 1, Clear); p.Set(S - 1, S - 1, Clear);
        }

        static void EmSprout(Px p)
        {
            // a mound of earth with roots, a sprout of two leaves out of it
            EmShape(p, new float[] { 5, 5, 8, 10, 13, 12, 19, 12, 24, 10, 27, 5 }, C(150, 104, 66), C(116, 78, 48), C(80, 52, 34));
            p.Line(10, 6, 7, 4, C(70, 46, 30)); p.Line(22, 6, 26, 4, C(70, 46, 30));
            EmThick(p, 16, 11, 16, 19, C(120, 180, 70), C(70, 120, 44));
            EmShape(p, new float[] { 16, 17, 11, 19, 6, 24, 9, 25, 14, 22 }, C(170, 220, 100), C(110, 176, 64), C(64, 120, 44));
            EmShape(p, new float[] { 17, 19, 21, 23, 26, 26, 27, 23, 22, 19 }, C(170, 220, 100), C(110, 176, 64), C(64, 120, 44));
            p.Line(8, 24, 14, 21, C(70, 130, 50)); p.Line(25, 24, 20, 21, C(70, 130, 50));
        }

        static void EmLeaf(Px p)
        {
            // one broad leaf across the square, its rib and veins, a thorned stalk
            var leaf = EmRot(new float[] { 6, 16, 10, 20, 16, 22, 23, 20, 28, 16, 23, 12, 16, 10, 10, 12 }, 16, 16, 40f);
            EmShape(p, leaf, C(140, 230, 120), C(60, 170, 90), C(30, 110, 70));
            var rib = C(24, 90, 56);
            p.Line(8, 8, 24, 24, rib);
            for (int k = 0; k < 3; k++) { int b = 11 + k * 4; p.Line(b, b, b - 3, b + 3, rib); p.Line(b + 1, b + 1, b + 4, b - 2, rib); }
            EmThick(p, 3, 3, 8, 8, C(110, 74, 44), C(74, 48, 30));
            p.Set(4, 6, C(110, 74, 44)); p.Set(7, 4, C(110, 74, 44));
        }

        static void EmPick(Px p)
        {
            // a miner's pick, an ember beside it
            for (int k = 0; k < 2; k++) p.Line(7 + k, 5, 22 + k, 20, k == 0 ? C(170, 120, 72) : C(110, 72, 44));
            var head = new float[] { 9, 22, 14, 26, 20, 27, 26, 25, 29, 21, 24, 22, 19, 23, 14, 23 };
            EmShape(p, EmRot(head, 20, 22, -8f), C(220, 224, 230), C(150, 156, 170), C(90, 94, 110));
            EmBall(p, 24, 9, 3.2f, C(255, 236, 140), C(255, 160, 50), C(200, 70, 30));
            p.Set(27, 14, C(255, 190, 80)); p.Set(20, 6, C(255, 140, 60)); p.Set(28, 6, C(255, 120, 50));
        }

        static void EmVolcano(Px p)
        {
            // a cone of dark rock, its crater full of lava running down, a spray of fire above
            EmShape(p, new float[] { 3, 4, 29, 4, 20, 17, 12, 17 }, C(110, 86, 82), C(70, 54, 54), C(42, 32, 34));
            EmFlat(p, new float[] { 12, 17, 20, 17, 18, 15, 14, 15 }, C(255, 150, 40));
            p.Line(15, 15, 12, 9, C(255, 110, 30)); p.Line(17, 15, 20, 7, C(255, 110, 30)); p.Line(16, 15, 16, 12, C(255, 170, 60));
            EmBall(p, 16, 21, 3f, C(255, 240, 150), C(255, 170, 50), C(230, 90, 30));
            EmBall(p, 11, 25, 2f, C(255, 220, 120), C(255, 140, 40), C(210, 70, 30));
            EmBall(p, 21, 26, 2.2f, C(255, 220, 120), C(255, 140, 40), C(210, 70, 30));
            p.Set(16, 28, C(255, 200, 90)); p.Set(7, 22, C(255, 140, 60)); p.Set(25, 21, C(255, 140, 60));
        }

        static void EmFlake(Px p)
        {
            // a six-armed flake of frost
            var lit = C(236, 248, 255); var ice = C(150, 210, 250);
            for (int k = 0; k < 6; k++)
            {
                float a = (90f + k * 60f) * Mathf.Deg2Rad;
                int ex = Mathf.RoundToInt(16 + Mathf.Cos(a) * 11), ey = Mathf.RoundToInt(16 + Mathf.Sin(a) * 11);
                p.Line(16, 16, ex, ey, k < 3 ? lit : ice);
                float bx = 16 + Mathf.Cos(a) * 7, by = 16 + Mathf.Sin(a) * 7;
                for (int s = -1; s <= 1; s += 2)
                {
                    float b = a + s * 50f * Mathf.Deg2Rad;
                    p.Line(Mathf.RoundToInt(bx), Mathf.RoundToInt(by), Mathf.RoundToInt(bx + Mathf.Cos(b) * 3.5f), Mathf.RoundToInt(by + Mathf.Sin(b) * 3.5f), ice);
                }
            }
            EmFlat(p, EmHex(16, 16, 2.6f), lit);
        }

        static void EmCrystal(Px p, float cx, float bottom, float w, float h, float deg)
        {
            var left = new float[] { cx - w, bottom, cx - w, bottom + h - w, cx, bottom + h, cx, bottom };
            var right = new float[] { cx, bottom, cx, bottom + h, cx + w, bottom + h - w, cx + w, bottom };
            EmFlat(p, EmRot(left, cx, bottom, deg), C(220, 170, 255));
            EmFlat(p, EmRot(right, cx, bottom, deg), C(140, 80, 210));
        }

        static void EmCrystals(Px p)
        {
            // three crystals out of one bed of rock
            EmCrystal(p, 10, 6, 3f, 13f, 24f);
            EmCrystal(p, 22, 6, 3f, 14f, -22f);
            EmCrystal(p, 16, 5, 4f, 21f, 0f);
            EmShape(p, new float[] { 5, 4, 27, 4, 24, 8, 8, 8 }, C(110, 96, 120), C(78, 66, 90), C(50, 42, 60));
            p.Set(14, 20, C(255, 255, 255)); p.Set(14, 21, C(255, 255, 255));
        }

        static void EmDrop(Px p)
        {
            // a drop of water, a ripple under it
            var drop = new List<float>();
            for (int k = 0; k <= 12; k++) { float a = Mathf.PI * (1.15f + k / 12f * 0.7f) - Mathf.PI; float r = 7.5f; drop.Add(16 + Mathf.Cos(a + Mathf.PI) * r); drop.Add(14 + Mathf.Sin(a + Mathf.PI) * r); }
            drop.Add(16); drop.Add(28);
            EmShape(p, drop.ToArray(), C(170, 240, 240), C(70, 190, 210), C(30, 120, 160));
            p.Set(12, 15, C(240, 255, 255)); p.Set(12, 16, C(240, 255, 255)); p.Set(13, 18, C(240, 255, 255));
            p.Line(6, 4, 10, 4, C(90, 200, 210)); p.Line(22, 4, 26, 4, C(90, 200, 210));
        }

        static void EmGear(Px p)
        {
            // a brass gear with eight teeth and a hole through it
            for (int k = 0; k < 8; k++)
                EmShape(p, EmRot(new float[] { 14, 23, 18, 23, 18, 28, 14, 28 }, 16, 16, k * 45f + 22.5f), C(240, 200, 110), C(196, 150, 70), C(130, 92, 44));
            EmBall(p, 16, 16, 9f, C(240, 200, 110), C(196, 150, 70), C(130, 92, 44));
            p.Disc(16, 16, 6f, C(150, 108, 52));
            p.Disc(16, 16, 3f, Clear);
        }

        static void EmPyramid(Px p)
        {
            // the sun low behind a pyramid of sand-stone
            EmBall(p, 22, 21, 5.5f, C(255, 236, 170), C(250, 200, 110), C(230, 160, 80));
            EmFlat(p, new float[] { 3, 5, 16, 22, 16, 5 }, C(240, 206, 140));
            EmFlat(p, new float[] { 16, 5, 16, 22, 29, 5 }, C(176, 132, 82));
            for (int y = 8; y < 20; y += 3)
                for (int x = 3; x < 30; x++)
                    if (p.Opaque(x, y) && ((x + y) % 7 != 0)) p.Set(x, y, Mul(p.Get(x, y), 0.85f));
            p.Rect(13, 5, 6, 4, C(70, 44, 34));
        }

        static void EmShroom(Px p)
        {
            // a glowing mushroom, spores rising off it
            p.Rect(13, 5, 6, 10, C(220, 210, 230));
            p.Rect(17, 5, 2, 10, C(170, 160, 190));
            var cap = new List<float>();
            for (int k = 0; k <= 16; k++) { float a = Mathf.PI * k / 16f; cap.Add(16 + Mathf.Cos(a) * 11); cap.Add(14 + Mathf.Sin(a) * 9); }
            EmShape(p, cap.ToArray(), C(170, 255, 250), C(70, 210, 220), C(40, 140, 170));
            p.Disc(11, 18, 1.6f, C(230, 255, 255)); p.Disc(19, 20, 1.4f, C(230, 255, 255)); p.Disc(23, 16, 1.2f, C(230, 255, 255));
            p.Set(7, 25, C(170, 255, 240)); p.Set(25, 27, C(170, 255, 240)); p.Set(16, 28, C(200, 255, 250));
        }

        static void EmSunPeak(Px p)
        {
            // the sun over a snow-capped peak
            EmBall(p, 19, 18, 6f, C(255, 250, 200), C(255, 220, 110), C(250, 180, 80));
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                p.Line(Mathf.RoundToInt(19 + Mathf.Cos(a) * 8), Mathf.RoundToInt(18 + Mathf.Sin(a) * 8), Mathf.RoundToInt(19 + Mathf.Cos(a) * 10), Mathf.RoundToInt(18 + Mathf.Sin(a) * 10), C(255, 236, 150));
            }
            EmShape(p, new float[] { 2, 4, 11, 19, 15, 13, 21, 21, 30, 4 }, C(170, 150, 170), C(120, 100, 130), C(80, 66, 96));
            EmFlat(p, new float[] { 9, 16, 11, 19, 13, 16, 12, 15 }, C(250, 250, 255));
            EmFlat(p, new float[] { 18, 17, 21, 21, 24, 17, 22, 16 }, C(250, 250, 255));
        }

        static void EmComb(Px p)
        {
            // cells of a comb, one of them dripping honey
            float r = 5.2f, dx = r * 1.5f, dy = r * 0.866f;
            var cells = new (float, float)[] { (16 - dx, 16 + dy), (16, 16 + 2 * dy), (16 + dx, 16 + dy), (16 - dx, 16 - dy), (16 + dx, 16 - dy), (16, 16) };
            foreach (var (x, y) in cells)
            {
                EmFlat(p, EmHex(x, y, r), C(150, 96, 30));
                EmShape(p, EmHex(x, y, r - 1.4f), C(255, 214, 90), C(240, 170, 40), C(200, 120, 30));
            }
            EmFlat(p, EmHex(16, 16, r - 1.4f), C(120, 70, 20));
            p.Rect(15, 6, 2, 6, C(240, 170, 40));
            EmBall(p, 16, 5, 2f, C(255, 220, 110), C(240, 170, 40), C(200, 120, 30));
        }

        // ---------------------------------------------------------------- the card

        /// <summary>A sheet of parchment, its edge dark, scrolls in its four corners (sliced at CardBackBorder).</summary>
        public static Px CardBackPx()
        {
            int W = CardBackW, H = CardBackH;
            var p = new Px(W, H);
            var edge = C(118, 84, 60); var face = C(242, 228, 198); var low = C(224, 204, 168); var scroll = C(198, 166, 124);
            p.Rect(1, 1, W - 2, H - 2, face);
            p.Rect(1, 1, W - 2, 2, low);
            for (int i = 2; i < W - 2; i++) { p.Set(i, 0, edge); p.Set(i, H - 1, edge); }
            for (int i = 2; i < H - 2; i++) { p.Set(0, i, edge); p.Set(W - 1, i, edge); }
            p.Set(1, 1, edge); p.Set(W - 2, 1, edge); p.Set(1, H - 2, edge); p.Set(W - 2, H - 2, edge);
            // a scroll: two arms along the edges from the corner, curled at their ends
            void Scroll(int sx, int sy)
            {
                int X(int v) => sx > 0 ? W - 1 - v : v;
                int Y(int v) => sy > 0 ? H - 1 - v : v;
                for (int k = 4; k <= 9; k++) { p.Set(X(k), Y(4), scroll); p.Set(X(4), Y(k), scroll); }
                p.Set(X(10), Y(5), scroll); p.Set(X(10), Y(6), scroll); p.Set(X(9), Y(6), scroll);
                p.Set(X(5), Y(10), scroll); p.Set(X(6), Y(10), scroll); p.Set(X(6), Y(9), scroll);
                p.Set(X(6), Y(6), scroll);
            }
            Scroll(0, 0); Scroll(1, 0); Scroll(0, 1); Scroll(1, 1);
            return p;
        }

        /// <summary>For review only: -executeMethod Gloomdelve.EditorTools.ArtGenerator.PreviewAreaCards -previewOut dir.</summary>
        public static void PreviewAreaCards()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-previewOut");
            string dir = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Temp/areacards";
            Directory.CreateDirectory(dir);
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Game/Data/GameConfig.asset");
            foreach (var (area, set) in CardAreas(cfg))
            {
                EmblemPx(set).Save(Path.Combine(dir, "card_" + set.ToLowerInvariant() + ".png"));
                File.WriteAllText(Path.Combine(dir, "card_" + set.ToLowerInvariant() + ".txt"), area.displayName);
            }
            CardBackPx().Save(Path.Combine(dir, "back.png"));
        }
    }
}

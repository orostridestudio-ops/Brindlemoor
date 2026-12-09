using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The Mirrormere: the moonlit marsh (silver stone under moss) and its reflection under the lake (violet glass
    /// edged in sea-green). The ground and back-wall tiles are hand-kept files (approved drafts); what is drawn here
    /// fills only the files that are missing - the bedrock, bricks, ladders, spikes and the rest of the tile set.
    /// </summary>
    public static partial class ArtGenerator
    {
        // the marsh: silver-grey stone, a lip of moss, pale reeds behind, silver spikes
        static readonly Pal MirrorSilver = new Pal
        {
            b = C(150, 158, 170), d = C(98, 104, 120), l = C(196, 204, 214), deep = C(78, 82, 98),
            top = C(110, 170, 120), topL = C(150, 206, 140), topD = C(70, 120, 86),
            rock = C(84, 90, 108), rockD = C(58, 62, 78), rockL = C(120, 128, 148), rockDeep = C(30, 32, 44),
            bg = C(70, 76, 96), bgD = C(56, 62, 80), bgL = C(86, 94, 112),
            wood = C(132, 120, 104), woodD = C(84, 74, 64), woodL = C(178, 166, 146),
            spike = C(206, 214, 226), spikeD = C(120, 128, 146), spikeL = C(246, 250, 255), spikeTip = C(255, 255, 255),
            style = 0
        };

        // the reflection: violet glass with a sea-green lip, a starry dark behind, glass spikes
        static readonly Pal MirrorGlass = new Pal
        {
            b = C(48, 34, 92), d = C(34, 24, 68), l = C(86, 70, 150), deep = C(24, 16, 50),
            top = C(92, 230, 218), topL = C(190, 255, 246), topD = C(50, 150, 150),
            rock = C(36, 26, 72), rockD = C(24, 16, 50), rockL = C(70, 56, 128), rockDeep = C(8, 4, 22),
            bg = C(22, 14, 44), bgD = C(16, 10, 34), bgL = C(34, 24, 62),
            wood = C(96, 80, 150), woodD = C(60, 48, 104), woodL = C(140, 124, 196),
            spike = C(120, 236, 226), spikeD = C(60, 150, 160), spikeL = C(210, 255, 250), spikeTip = C(255, 255, 255),
            style = 1
        };
    
        /// <summary>The lake's face (Tiles/Mirrormere/mirror_0..3, 16 x 8, hung from its top edge): bright where the
        /// moon lies on it, darkening into the violet of the world below; a few glints that move between frames.</summary>
        static void MirrorFaceArt()
        {
            var cols = new[] { C(216, 226, 240), C(246, 250, 255), C(168, 186, 222), C(120, 132, 196), C(86, 84, 168), C(60, 56, 140), C(44, 36, 110), C(34, 26, 86) };
            for (int v = 0; v < 4; v++)
            {
                var p = new Px(16, 8);
                for (int r = 0; r < 8; r++)
                    for (int x = 0; x < 16; x++) p.Set(x, 7 - r, cols[r]);
                for (int x = 0; x < 16; x++)
                {
                    if ((x + v * 5) % 7 == 0) { p.Set(x, 6, C(255, 255, 255)); if (x + 1 < 16) p.Set(x + 1, 6, C(255, 255, 255)); }
                    if ((x + v * 3) % 9 == 2) p.Set(x, 4, C(200, 220, 255));
                }
                Save(p, $"Tiles/Mirrormere/mirror_{v}", new Vector2(0.5f, 1f));
            }
        }
    
        /// <summary>A hand-kept picture of the Mirrormere (approved drafts, files of their own): its import settings,
        /// hung from 'pivot' - or, standing, from the lowest row drawn on. Nothing is drawn over a file that is there.</summary>
        static void KeepMirrormere(string rel, Vector2? pivot = null)
        {
            var px = HandFileThere(rel) ? LoadPx(rel) : new Px(8, 8);
            Save(px, rel, pivot ?? Standing(px));
        }

        /// <summary>The Mirrormere's creatures and its moon lamp (ArtGenerator: with the other areas' creatures).</summary>
        static void MirrormereArt()
        {
            string e = "Sprites/Enemies/", t = "Sprites/Traps/";
            var mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 2; i++) { KeepMirrormere($"{e}heron_{i}"); KeepMirrormere($"{e}shadowheron_{i}"); KeepMirrormere($"{e}swallow_{i}"); }
            KeepMirrormere($"{e}shadowheron_2");       // (its strike: neck thrust out, beak first)
            for (int i = 0; i < 3; i++) { KeepMirrormere($"{e}moonglass_{i}"); KeepMirrormere($"{e}koi_{i}"); KeepMirrormere($"{e}koibelow_{i}"); }
            for (int i = 0; i < 2; i++) { KeepMirrormere($"{e}koiflop_{i}"); KeepMirrormere($"{e}koibelowflop_{i}"); }      // (stranded on rock: lying, curled)
            for (int i = 0; i < 4; i++) { KeepMirrormere($"{e}moonrabbit_{i}"); KeepMirrormere($"{e}moonrabbitbelow_{i}"); }
            KeepMirrormere(e + "moonglass_bolt", mid); KeepMirrormere(e + "koi_ripple", mid);
            for (int i = 0; i < 3; i++) { KeepMirrormere($"{t}moonlamp_{i}"); KeepMirrormere($"{t}moonlampbelow_{i}"); }
            KeepMirrormere("Sprites/Items/moonsilkveil", PItem); KeepMirrormere("Sprites/Items/quicksilverlens", PItem);
            // the bosses: Mirth and Mourn - the laughing white spirit, the sorrowful dark one and the two as one (each:
            // floating, floating with the wings a little up, casting; hung from the tips of their trailing veils), the
            // pieces of their moves; the Reflection (its body alone in each picture, its arm reaching out to the right in
            // the slash, the sling and the throw; the blade and the sling are pictures of their own, laid over it)
            string b = "Sprites/Bosses/";
            var foot = new Vector2(0.5f, 0f);
            for (int i = 0; i < 3; i++) { KeepMirrormere($"{b}moonspirit_{i}", foot); KeepMirrormere($"{b}nightspirit_{i}", foot); KeepMirrormere($"{b}eclipsespirit_{i}", foot); }
            foreach (var n in new[] { "lightorb", "darkorb", "lightpillar", "moonhorn", "nighthorn", "nightblade" }) KeepMirrormere(b + n, mid);
            for (int i = 0; i < 3; i++) KeepMirrormere($"{b}shadowhand_{i}", foot);      // (rising out of the floor)
            var sizes = new[] { 32, 32, 58, 44, 44 };
            for (int i = 0; i < 5; i++) KeepMirrormere($"{b}reflection_{i}", new Vector2(16f / sizes[i], HandFileThere($"{b}reflection_{i}") ? Standing(LoadPx($"{b}reflection_{i}")).y : 0f));
            // what it holds, apart from its body (laid over the slash and the sling pictures: the same size, hung the same)
            KeepMirrormere($"{b}reflection_blade", new Vector2(16f / 58f, 7f / 32f));
            KeepMirrormere($"{b}reflection_sling", new Vector2(16f / 44f, 7f / 34f));
            // its run: the player's four steps in its colours (in a sheet: hung as sheets.json says - its feet where the
            // player's are, the lowest dark row a pixel into the floor and the glow a row under that)
            for (int i = 0; i < 4; i++) KeepMirrormere($"{b}reflection_run_{i}");
        }
    
        /// <summary>The Mirrormere's banner for the Challenge list (UI/challenge_mirrormere): silver reeds and a moon
        /// above a still line of lake at the middle, and below it the same turned over, violet edged in sea-green.</summary>
        static void MirrormereBanner()
        {
            var p = BannerBase(C(40, 44, 72), C(18, 12, 36), C(190, 220, 255), 14);
            Color32 lake = C(230, 240, 255), lake2 = C(150, 170, 220), reed = C(150, 158, 170), reedL = C(196, 204, 214), sh = C(62, 36, 108), shL = C(110, 236, 226);
            int mid = BH / 2;
            BothEnds((X, right) =>
            {
                for (int dx = 2; dx < (right ? 120 : 70); dx++) { int x = X(dx); p.Set(x, mid, lake); if (dx % 5 != 0) p.Set(x, mid - 1, lake2); }
                // reeds above the lake and their violet reflections under it
                foreach (int dx in right ? new[] { 4, 7, 11, 16, 30, 33, 58 } : new[] { 5, 9, 14, 26 })
                {
                    int x = X(dx), h = 4 + (dx * 7) % 6;
                    for (int y = 1; y <= h; y++) { p.Set(x, mid + y, y == h ? reedL : reed); p.Set(x, mid - 1 - y, y == h ? shL : sh); }
                }
                // a crescent moon over the lake, and its reflection
                if (right)
                {
                    int cx = X(44);
                    for (int y = -3; y <= 3; y++)
                        for (int x = -3; x <= 3; x++)
                        {
                            bool inMoon = x * x + y * y <= 9 && (x - 1) * (x - 1) + (y - 1) * (y - 1) > 6;
                            if (!inMoon) continue;
                            p.Set(cx + x, mid + 8 + y, C(240, 244, 255));
                            p.Set(cx + x, mid - 9 - y, shL);
                        }
                }
            });
            Save(p, "UI/challenge_mirrormere", PCenter);
        }

        /// <summary>The Mirrormere's emblem (when its hand-kept card is missing): a crescent moon over a line of lake,
        /// and its reflection under it in violet.</summary>
        static void EmMirror(Px p)
        {
            for (int x = 3; x < 29; x++) { p.Set(x, 15, C(240, 246, 255)); p.Set(x, 14, C(150, 170, 220)); }
            for (int y = -7; y <= 7; y++)
                for (int x = -7; x <= 7; x++)
                {
                    bool moon = x * x + y * y <= 42 && (x - 3) * (x - 3) + (y - 2) * (y - 2) > 30;
                    if (!moon) continue;
                    if (16 + y + 8 < 32) p.Set(16 + x, 24 + y / 2, C(236, 240, 255));
                    p.Set(16 + x, 6 - y / 2, C(110, 236, 226));
                }
        }
    }
}

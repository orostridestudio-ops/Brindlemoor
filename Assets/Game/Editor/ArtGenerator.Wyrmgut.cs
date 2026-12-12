using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    public static partial class ArtGenerator
    {
        /// <summary>Wyrmgut's colours: wet flesh, bone, a dark maroon back wall. Its tile files are hand-kept (approved
        /// drafts); this palette only draws a file that has gone missing.</summary>
        static readonly Pal Flesh = new Pal
        {
            b = C(162, 54, 64), d = C(124, 34, 48), l = C(200, 86, 90), deep = C(40, 9, 18),
            top = C(200, 86, 90), topL = C(232, 128, 124), topD = C(162, 54, 64),
            rock = C(196, 178, 146), rockD = C(150, 128, 104), rockL = C(232, 220, 190), rockDeep = C(58, 40, 40),
            bg = C(40, 10, 20), bgD = C(28, 7, 14), bgL = C(54, 14, 26),
            wood = C(196, 178, 146), woodD = C(150, 128, 104), woodL = C(232, 220, 190),
            spike = C(232, 220, 190), spikeD = C(196, 178, 146), spikeL = C(248, 242, 222), spikeTip = C(248, 242, 222),
        };

        /// <summary>
        /// Wyrmgut (approved drafts, kept as files of their own - nothing is drawn over them): the breathing wall (open,
        /// twitching, half shut, shut: 16 x 48, standing on its bottom cell) and the villi carpet (one cell: swaying, swaying
        /// the other way, stiff, wrapped tight). Its tiles are TileSetArt "Wyrmgut"; its card is UI/areacard_wyrmgut.
        /// </summary>
        static void WyrmgutArt()
        {
            string t = "Sprites/Traps/";
            var foot = new Vector2(0.5f, 0f);
            for (int i = 0; i < 4; i++) KeepFile(t + "breathwall_" + i, foot);
            for (int i = 0; i < 4; i++) KeepFile(t + "villi_" + i, new Vector2(0.5f, 2f / 15f));      // (its bed sunk two pixels into the floor)
            // its creatures: the tapeworm (40 x 24, standing on its hole, ten pixels in from the left), the egg fly (drawn
            // about its middle), its egg, the maggot, the white blood cell (drawn about its middle) and its swell
            string e = "Sprites/Enemies/";
            var mid = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < 4; i++) KeepFile(e + "tapeworm_" + i, new Vector2(10f / 40f, 2f / 24f));
            for (int i = 0; i < 3; i++) KeepFile(e + "eggfly_" + i, mid);
            // (standing ones: the rim along the bottom a pixel into the floor, as every creature and the player stand)
            for (int i = 0; i < 2; i++) KeepFile(e + "flyegg_" + i, new Vector2(0.5f, 1f / 10f));
            for (int i = 0; i < 3; i++) KeepFile(e + "maggot_" + i, new Vector2(0.5f, 1f / 8f));
            for (int i = 0; i < 4; i++) KeepFile(e + "bloodcell_" + i, mid);
            KeepFile(e + "bloodcellswell", mid);
            // the macrophage (44 x 20, standing, its body's middle 13 px in), the spurting vein (20 x 28, grown out of a wall
            // on its left: its pivot 6 px out from the wall face, on the floor), the jet's lengths and its splash
            for (int i = 0; i < 6; i++) KeepFile(e + "macrophage_" + i, new Vector2(13f / 44f, 1f / 20f));
            for (int i = 0; i < 5; i++) KeepFile(e + "vein_" + i, new Vector2(6f / 20f, 0f));
            for (int i = 0; i < 2; i++) KeepFile(e + "veinjet_" + i, mid);
            KeepFile(e + "veinsplash", mid);
            // the Scolex (112 x 72, her hole 24 px in, its middle on the floor 3 px up), her tail (56 x 72, its hole 17 px
            // in), an empty hole (32 x 10) and her shed segment (16 x 9, standing a pixel into the floor); her badge
            string b = "Sprites/Bosses/";
            for (int i = 0; i < 5; i++) KeepFile(b + "scolex_" + i, new Vector2(24f / 112f, 3f / 72f));
            for (int i = 0; i < 3; i++) KeepFile(b + "scolextail_" + i, new Vector2(17f / 56f, 3f / 72f));
            KeepFile(b + "scolexhole", new Vector2(0.5f, 3f / 10f));
            for (int i = 0; i < 2; i++) KeepFile(b + "proglottid_" + i, new Vector2(0.5f, 1f / 9f));
            KeepFile("UI/ach_boss_scolex", PCenter);           // (her badge: her head from the front, a drawn emblem)
            // the Wyrmheart (112 x 146, hung by the top of its picture from the roof), its valves (shut 16 x 16, open 20 x 60 and
            // broken 16 x 22, each about the valve itself), its flesh wave (32 x 24, on the floor), its clot and the clot's
            // burst (on the floor); its badge
            for (int i = 0; i < 4; i++) KeepFile(b + "wyrmheart_" + i, new Vector2(0.5f, 1f));
            KeepFile(b + "heartvalve_0", mid);
            KeepFile(b + "heartvalve_1", new Vector2(0.5f, 52f / 60f));
            KeepFile(b + "heartvalve_2", new Vector2(0.5f, 14f / 22f));
            for (int i = 0; i < 2; i++) KeepFile(b + "fleshwave_" + i, new Vector2(0.5f, 1f / 24f));
            for (int i = 0; i < 2; i++) KeepFile(b + "clot_" + i, mid);
            for (int i = 0; i < 3; i++) KeepFile(b + "clotburst_" + i, new Vector2(0.5f, 2f / 14f));
            KeepFile("UI/ach_boss_wyrmheart", PCenter);        // (its badge: the heart and its vessels, a drawn emblem)
            // its Challenge banner; its vein lamp in place of a torch: the vessel on the wall (12 x 14, its pivot in the node's
            // hollow, 7.5 px up) and the glow beating in it (8 x 8, its pivot a pixel over its middle: a torch's flame sits a
            // pixel above the bracket's pivot)
            KeepFile("UI/challenge_wyrmgut", PCenter);
            // its two pieces in the shop: the Wormskin Cloak, the Host Charm
            KeepFile("Sprites/Items/wormskincloak", PItem);
            KeepFile("Sprites/Items/hostcharm", PItem);
            KeepFile("Sprites/Props/veinlamp", new Vector2(0.5f, 7.5f / 14f));
            for (int i = 0; i < 3; i++) KeepFile("Sprites/Props/veinlamp_glow_" + i, new Vector2(0.5f, 4.5f / 8f));
        }
    }
}

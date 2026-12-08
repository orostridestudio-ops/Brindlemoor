using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The pieces of the playing screen (OcarinaScreen): the Willow Flute's picture (the ocarina's is with the fir
    /// it falls from), a hole (a disc, tinted by the screen: blue at rest, bright while it sounds) and the head of a
    /// written note (a slanted oval).
    /// </summary>
    public static partial class ArtGenerator
    {
        static void OcarinaUiArt()
        {
            {
                // the Willow Flute (Pip's, for one who never found the ocarina): a straight wooden flute lying along, the
                // mouthpiece at the left with its slot, six holes in two threes, a darker band near the end; its picture in
                // the shop, the bag and on the playing screen
                string[] rows =
                {
                    "wlllllkklllllllllllllllrlld",
                    "lbbbbbbbkbkbkbbkbkbkbbbrbbd",
                    "bbbbbbbbbbbbbbbbbbbbbbbrbbd",
                    ".dbbbbbbbbbbbbbbbbbbbbbrbbd",
                    "...dddddddddddddddddddddddd",
                };
                var pal = new System.Collections.Generic.Dictionary<char, Color32> { { 'b', C(170, 112, 60) }, { 'l', C(214, 160, 96) }, { 'w', C(240, 214, 160) }, { 'd', C(104, 62, 34) }, { 'k', C(34, 20, 14) }, { 'r', C(122, 74, 40) } };
                var o = new Px(rows[0].Length, rows.Length);
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        if (pal.TryGetValue(rows[y][x], out var col)) o.Set(x, rows.Length - 1 - y, col);
                var q = Padded(o, 2);
                q.Outline(C(12, 14, 30));
                Save(q, "Sprites/Items/" + Villagers.KeyFlute, new Vector2(0.5f, 1f / q.h));       // (stands on a shelf: its foot is the lowest row drawn on, the outline's)
            }
            {
                var p = new Px(28, 28);
                p.Disc(13.5f, 13.5f, 13.5f, C(150, 160, 190));
                p.Disc(13.5f, 13.5f, 12f, C(255, 255, 255));
                p.Disc(13.5f, 15f, 9f, C(236, 240, 250));
                p.Disc(10f, 18f, 3f, C(255, 255, 255));
                Save(p, "UI/ocarina_hole", PCenter);
            }
            {
                var p = new Px(14, 10);
                for (int y = 0; y < 10; y++)
                    for (int x = 0; x < 14; x++)
                    {
                        float dx = x - 6.5f, dy = y - 4.5f;
                        float rx = dx * 0.94f + dy * 0.34f, ry = -dx * 0.34f + dy * 0.94f;        // tilted a little, as written notes are
                        if ((rx * rx) / 42f + (ry * ry) / 14f <= 1f) p.Set(x, y, C(255, 255, 255));
                    }
                Save(p, "UI/note_head", PCenter);
            }
        }
    }
}

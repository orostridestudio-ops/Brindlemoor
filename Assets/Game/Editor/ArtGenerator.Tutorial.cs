using UnityEngine;
using static Gloomdelve.EditorTools.Px;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The tutorial's picture boards (TutorialBoard): a wooden frame round a sheet of old paper, the buttons' place
    /// on the left (one step) or along the top (two steps), the picture on the rest. The pictures themselves are the
    /// user's files (Sprites/Tutorial/board_*): what is drawn here is only the empty board, for a board whose file is
    /// not there yet.
    /// </summary>
    public static partial class ArtGenerator
    {
        /// <summary>Every board, in the order of the lessons; the ones of two steps are wider and taller.</summary>
        public static readonly string[] TutorialBoards = { "move", "jump", "grab", "edge", "plank", "frozen", "dash", "throw", "ladderdown", "bomb", "rope", "walk", "swim" };
        static readonly string[] TwoStepBoards = { "edge", "frozen", "throw", "rope", "walk" };

        static void TutorialBoardArt()
        {
            Color32 woodD = C(52, 34, 24), wood = C(112, 74, 44), woodL = C(150, 104, 62), paper = C(232, 219, 190), paper2 = C(222, 207, 176),
                    ghost = C(150, 128, 104), nail = C(190, 170, 120);
            foreach (var name in TutorialBoards)
            {
                bool two = System.Array.IndexOf(TwoStepBoards, name) >= 0;
                int w = two ? 140 : 104, h = two ? 62 : 52;
                var p = new Px(w, h);
                p.Rect(0, 0, w, h, woodD);
                p.Rect(1, 1, w - 2, h - 2, wood);
                for (int y = 2; y < h - 2; y += 3) p.Line(1, y, w - 2, y, y % 2 == 1 ? woodL : wood);
                p.Rect(4, 4, w - 8, h - 8, woodD);
                p.Rect(5, 5, w - 10, h - 10, paper);
                for (int y = 5; y < h - 5; y++)
                    for (int x = 5; x < w - 5; x++)
                        if (N(x, y, 7) > 0.93f) p.Set(x, y, paper2);
                // the dotted line between the buttons and the picture (y counts up from the bottom here)
                if (two) { for (int x = 8; x < w - 8; x += 3) p.Set(x, h - 22, ghost); for (int y = 7; y < h - 24; y += 3) p.Set(w / 2, y, ghost); }
                else for (int y = 8; y < h - 8; y += 3) p.Set(34, y, ghost);
                p.Set(2, 2, nail); p.Set(w - 3, 2, nail); p.Set(2, h - 3, nail); p.Set(w - 3, h - 3, nail);
                Save(p, "Sprites/Tutorial/board_" + name, new Vector2(0.5f, 0.5f));
            }
            // the block of ice a frozen snake lies in (Snake.Frozen): clear enough to see the snake through it
            {
                const int W = 20, H = 15;
                var p = new Px(W, H);
                Color32 body = C(206, 232, 244, 120), rim = C(112, 166, 198, 230), lite = C(250, 254, 255, 230), deep = C(150, 196, 222, 150);
                p.Rect(0, 0, W, H, body);
                p.Rect(1, 1, W - 2, 3, deep);
                for (int x = 0; x < W; x++) { p.Set(x, 0, rim); p.Set(x, H - 1, rim); }
                for (int y = 0; y < H; y++) { p.Set(0, y, rim); p.Set(W - 1, y, rim); }
                p.Line(2, H - 3, 6, H - 3, lite); p.Set(2, H - 4, lite); p.Set(2, H - 5, lite);
                p.Line(W - 4, 3, W - 3, 5, lite);
                Save(p, "Sprites/Tutorial/frozen_ice", new Vector2(0.5f, 0f));
            }
        }
    }
}

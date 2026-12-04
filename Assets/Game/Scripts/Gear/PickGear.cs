using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Miner's Pick (a blueprint at Hilde's, sold for the mines): gear for the use button, never used up. A swing
    /// brings it down on the cell in front of the body and that cell breaks, whatever rock it is (dirt, rubble, brick, veins, ice, the roof rock of a prop...). UP + use: the cell over
    /// the head; DOWN + use, standing: the cell under the feet. Only what nothing breaks stays (bedrock, the iron doors
    /// and cart decks of the works). A creature in front takes 1 damage. The shop offer puts it in the gear wheel
    /// (ShopOffer.gear).
    /// </summary>
    public class PickGear : GearBehaviour
    {
        public const string Id = "minerspick";
        public const int Damage = 1;
        /// <summary>How far in front a creature is struck, the time from the button to the blow, and the rest before the next.</summary>
        public const float Reach = 1.2f, WindUp = 0.1f, Rest = 0.35f;

        static float readyAt;
        static readonly List<Entity> tmp = new List<Entity>();

        public override void Use(PlayerController p, FrameInput fi)
        {
            if (p == null || p.World == null || Time.time < readyAt) return;
            readyAt = Time.time + Rest;
            int aim = fi.up ? 1 : fi.down && p.grounded ? -1 : 0;
            p.PlayThrowAnim(0.25f);
            Sfx.Play("heavy_swing", p.pos, 0.6f, 1.2f);
            var def = p.World.config != null ? p.World.config.FindGear(Id) : null;
            HammerSwing.Begin(p, def != null ? (def.inHand != null ? def.inHand : def.icon) : null, WindUp, (pl, facing) => Strike(pl, facing, aim));
        }

        /// <summary>The blow lands: aim 0 in front, 1 over the head, -1 under the feet.</summary>
        public static void Strike(PlayerController p, int facing, int aim)
        {
            if (p == null || p.World == null || p.IsDead) return;
            facing = facing >= 0 ? 1 : -1;
            var w = p.World;
            if (aim == 0)
            {
                var hit = facing > 0 ? new Rect(p.pos.x, p.pos.y, Reach, p.size.y) : new Rect(p.pos.x - Reach, p.pos.y, Reach, p.size.y);
                w.Query(hit, tmp);
                foreach (var e in tmp)
                {
                    if (e == null || e == p || e.Dead || e == p.held) continue;
                    if (e is Pickup || e is Door || e is ShopItem || e is Sign || e is Treasure) continue;
                    e.OnWhipped(p, Damage, facing);
                    Fx.Sparks(e.Center, new Color(1f, 0.85f, 0.5f), 4, 3f);
                }
            }
            int row = BodyRow(p);
            if (aim > 0) BreakWall(w, Mathf.FloorToInt(p.pos.x), row + 1);
            else if (aim < 0) BreakWall(w, Mathf.FloorToInt(p.pos.x), Mathf.FloorToInt(p.pos.y - 0.1f));
            else BreakWall(w, FrontColumn(p, facing), row);
        }

        /// <summary>The row of cells the player's body is in (it is one cell tall).</summary>
        public static int BodyRow(PlayerController p) => Mathf.FloorToInt(p.pos.y + 0.1f);

        /// <summary>The column just in front of the player: the cell its front edge faces, up to half a cell away.</summary>
        public static int FrontColumn(PlayerController p, int facing) => Mathf.FloorToInt(p.pos.x + facing * (p.size.x * 0.5f + 0.55f));

        /// <summary>A blow of a pick or the hammer on a cell: rock breaks, what nothing breaks rings. True when it broke.</summary>
        public static bool BreakWall(World w, int x, int y)
        {
            var t = w.Grid.Get(x, y);
            if (!TileGrid.IsSolidType(t)) return false;
            var at = new Vector2(x + 0.5f, y + 0.5f);
            if (!w.Grid.IsDestructible(x, y))
            {
                Fx.Sparks(at, new Color(0.8f, 0.85f, 0.95f), 5, 3f);
                Sfx.Play("clang", at, 0.6f, 1.2f);
                return false;
            }
            w.DestroyTile(x, y);
            Fx.Dust(at, 4);
            Sfx.Play("crack", at, 0.8f, 1.1f);
            return true;
        }
    }
}

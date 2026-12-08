using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Frost Flasks, sold in the Cinderfall Caldera two at a time (the shop offer FrostFlaskGear.OfferId gives the
    /// gear and the flasks: ShopItem.Apply). Use: throw one, like a bomb. UP + use: throw it high. Into lava it
    /// freezes a bridge three cells wide for 8 s (FrostFlask). Bought for one climb; what is not thrown is lost with it.
    /// </summary>
    public class FrostFlaskGear : GearBehaviour
    {
        /// <summary>The gear id (EquipmentDef), the counter of flasks left, and the shop offer.</summary>
        public const string Id = "frostflask", AmmoId = "frostflasks", OfferId = "frostflask";

        public override int Ammo(RunState run) => run.GetResource(AmmoId);

        public override void Use(PlayerController p, FrameInput fi)
        {
            var run = RunSession.Current;
            if (run == null) return;
            if (run.GetResource(AmmoId) <= 0)
            {
                Sfx.Play("error", p.pos);
                Fx.Text(p.Center + Vector2.up * 0.9f, "No flasks", new Color(1f, 0.5f, 0.45f), 0.9f);
                return;
            }
            var prefab = p.World.config.prefabs.Get(Id) as FrostFlask;
            if (prefab == null) return;
            var f = p.World.Spawn(prefab, p.HoldPos);
            if (f == null) return;
            run.AddResource(AmmoId, -1);
            var cfg = p.cfg;
            Vector2 v = fi.up ? new Vector2(p.facing * cfg.bombThrowUpVelocity.x, cfg.bombThrowUpVelocity.y)
                              : new Vector2(p.facing * cfg.bombThrowVelocity.x, cfg.bombThrowVelocity.y);
            v.x += p.vel.x * 0.4f;
            f.Throw(p, v);
            p.PlayThrowAnim(0.2f);
            Sfx.Play("throw", p.pos);
        }
    }
}

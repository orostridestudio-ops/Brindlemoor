using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: a crust of cooled lava over the surface - where a rock, pot or crate fell in (one cell,
    /// 'life' 5 s) or a Frost Flask broke (three cells of frosted glass, 8 s). Its cells are part of the grid while it
    /// lasts (TileType.CartDeck: stand on it, walk on it); its last second it glows through its seams and then sinks,
    /// and whoever stands on it goes in. Never in the route check (it is made by the player).
    /// </summary>
    public class LavaCrust : Entity, ITileBound
    {
        [Tooltip("Seconds it holds (a rock, pot or crate).")] public float life = 5f;
        [Tooltip("Seconds of its last glow before it sinks.")] public float warnTime = 1f;
        [Tooltip("Just set (still hot at the edges), set, breaking up: one cell.")] public Sprite[] crustFrames;
        [Tooltip("The Frost Flask's bridge (three cells): set, breaking up.")] public Sprite[] frostFrames;

        int x0, row, width = 1;
        bool frost;
        float t;
        bool laid;

        public override bool IsHazard => false;

        /// <summary>A crust over the lava at cells x0 .. x0+width-1 of 'row' (each cell must be lava now; those that are not
        /// are left as they are). frost: the Frost Flask's bridge.</summary>
        public static LavaCrust Lay(World w, int x0, int row, int width, bool frost)
        {
            var g = w.Grid;
            int a = x0, b = x0 + width - 1;
            while (a <= b && !g.IsLava(a, row)) a++;
            while (b >= a && !g.IsLava(b, row)) b--;
            if (a > b) return null;
            var c = w.SpawnById("lavacrust", new Vector2(a, row)) as LavaCrust;
            if (c == null) return null;
            c.Begin(a, row, b - a + 1, frost);
            return c;
        }

        void Begin(int x, int r, int wdt, bool frostBridge)
        {
            x0 = x; row = r; width = wdt; frost = frostBridge;
            if (frost) life = 8f;
            pos = new Vector2(x0 + width * 0.5f, row);
            size = new Vector2(width, 1f);
            var g = World.Grid;
            for (int k = 0; k < width; k++)
                if (g.IsLava(x0 + k, row)) { g.Set(x0 + k, row, TileType.CartDeck); World.RegisterTileEntity(x0 + k, row, this); }
            laid = true;
            Fx.Smoke(new Vector2(pos.x, row + 1f), 3);
            Sfx.Play(frost ? "ice_crack" : "lava_hiss", pos, 0.7f);
        }

        public override void Tick(float dt)
        {
            if (!laid) return;
            t += dt;
            if (t >= life) Sink();
        }

        void Sink()
        {
            var g = World.Grid;
            for (int k = 0; k < width; k++) if (g.Get(x0 + k, row) == TileType.CartDeck) g.Set(x0 + k, row, TileType.Empty);
            Fx.Sparks(new Vector2(pos.x, row + 0.9f), new Color(1f, 0.55f, 0.15f), 4 * width, 3f);
            laid = false;
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var frames = frost ? frostFrames : crustFrames;
            if (frames == null || frames.Length == 0) return;
            bool warn = t >= life - warnTime;
            int i = frost ? (warn ? 1 : 0) : warn ? 2 : t < 0.8f ? 0 : 1;
            sr.sprite = frames[Mathf.Min(i, frames.Length - 1)];
            if (warn) transform.position += new Vector3(Mathf.Sin(Time.time * 40f) * 0.03f, 0f, 0f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
        public void OnTileDestroyed() { }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: a Frost Flask (FrostFlaskGear), thrown like a bomb. Into lava, it bursts and freezes a
    /// bridge of black glass three cells wide over the surface where it went in, for 8 s (LavaCrust, frost). Anywhere
    /// else it breaks in a puff of frost and is wasted. It hurts nobody.
    /// </summary>
    public class FrostFlask : Item
    {
        [Tooltip("Cells of lava the bridge covers.")] public int bridgeWidth = 3;
        float age;

        public override void OnSpawn()
        {
            base.OnSpawn();
            age = 0f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead || holder != null) return;
            age += dt;
            var g = World.Grid;
            if (g.InLava(Center.x, pos.y + 0.1f)) return;           // (the lava's view takes it: FellInLava)
            if ((grounded && age > 0.05f) || age > 5f) Shatter();
        }

        public override void FellInLava(int surfaceRow)
        {
            if (Dead) return;
            int x = Mathf.FloorToInt(Center.x);
            LavaCrust.Lay(World, x - bridgeWidth / 2, surfaceRow, bridgeWidth, true);
            Fx.Sparks(new Vector2(Center.x, surfaceRow + 0.9f), new Color(0.75f, 0.92f, 1f), 12, 3.5f);
            Fx.Smoke(new Vector2(Center.x, surfaceRow + 1f), 4);
            Despawn();
        }

        void Shatter()
        {
            Fx.Sparks(Center, new Color(0.75f, 0.92f, 1f), 10, 3f);
            Sfx.Play("ice_break", pos, 0.6f, 1.4f);
            Despawn();
        }

        /// <summary>It freezes the lava; it does not hurt what it hits.</summary>
        protected override void HitEntities() { }
    }
}

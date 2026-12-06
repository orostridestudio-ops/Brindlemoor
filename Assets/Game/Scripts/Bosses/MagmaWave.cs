using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: the wave the Cinder Tortoise's stomp and Ashwing's meteor send along the floor - a curling
    /// crest of molten rock (Boss.shockId "magmawave"). It is a shockwave like any other (jump it; its harm and its
    /// reach are the shot's), only heavier to look at: it throws up rock chips, embers and dust as it runs, and glows.
    /// </summary>
    public class MagmaWave : BossShot
    {
        static readonly Color Rock = new Color(0.25f, 0.2f, 0.2f), Glow = new Color(1f, 0.55f, 0.18f);

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            int k = World.Frame;
            if (k % 3 == 0) Fx.Debris(new Vector2(pos.x, pos.y + 0.3f), Rock, 1);
            if (k % 2 == 0) Fx.Embers(new Vector2(pos.x - Mathf.Sign(vel.x) * 0.3f, pos.y + 0.6f), 1);
            if (k % 5 == 0) Fx.Dust(pos, 1);
            if (k % 4 == 0) Fx.Sparks(new Vector2(pos.x - Mathf.Sign(vel.x) * 0.5f, pos.y + 0.05f), Glow, 1, 1.5f);
        }
    }
}

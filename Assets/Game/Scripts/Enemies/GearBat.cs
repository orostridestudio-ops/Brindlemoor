using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks: the clockwork bat. It flies and swoops just as a bat does (only the swoop hurts). Killed, it falls
    /// as a wreck that ticks and sparks for 2 s, then blows up like a bomb - get clear, or pick the wreck up and throw
    /// it somewhere useful. The wreck is a Bomb, lit as it falls (so it chains, and a scrap beetle will eat it).
    /// </summary>
    public class GearBat : Bat
    {
        public string wreckId = "gearwreck";

        protected override void Die(in DamageInfo d)
        {
            Vector2 at = Center;
            var w = World;
            base.Die(d);
            Sfx.Play("clang", at, 0.6f, 1.3f);
            Fx.Sparks(at, new Color(1f, 0.85f, 0.35f), 6, 3f);
            var wreck = w != null ? w.SpawnById(wreckId, at) as Bomb : null;
            if (wreck == null) return;
            wreck.vel = new Vector2(0f, 2f);
            wreck.Light(null, 0f);
        }
    }
}

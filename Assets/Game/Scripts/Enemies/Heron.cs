using UnityEngine;

namespace Gloomdelve
{
    // The Mirrormere's creatures. What lives under the lake lives the right way up in the simulation; MirrorView shows
    // it upside down. A creature only ever finds the player in its own world (the two are far apart in the grid, with
    // rock between): an attack never reaches across the lake but a dash that sinks into it, or the koi's leap.

    /// <summary>
    /// The silver heron: stands in the shallows of the marsh, fishing. It never attacks. Under the lake its shadow
    /// stands where it stands (ShadowHeron) - and that one strikes. A blow on the heron stuns its shadow a while;
    /// the heron's death takes its shadow with it. Two blows.
    /// </summary>
    public class Heron : Enemy
    {
        [Tooltip("Pictures: standing, the head dipped (it fishes now and then).")] public Sprite[] frames;
        [Tooltip("Seconds its shadow is stunned by a blow on the heron.")] public float shadowStun = 2.5f;
        float fishT;

        public override bool Attacking => false;
        protected override bool CanCrossMirror => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            fishT = Random.value * 4f;
        }

        /// <summary>Its shadow under the lake (found by place: the same column, the same floor seen in the other world).</summary>
        public ShadowHeron Shadow
        {
            get
            {
                var m = World.Grid.mirror;
                if (m == null) return null;
                Vector2 at = new Vector2(pos.x, pos.y - (m.aLake - m.bLake));
                ShadowHeron best = null; float bd = 1.6f;
                foreach (var e in World.Entities)
                    if (e is ShadowHeron s && !s.Dead) { float d = Vector2.Distance(new Vector2(s.Home, s.pos.y), at); if (d < bd) { bd = d; best = s; } }     // (by its place: a lunge takes it off it a moment)
                return best;
            }
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            fishT += dt;
            if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        protected override void OnHurt(in DamageInfo d)
        {
            base.OnHurt(d);
            var s = Shadow;
            if (s != null) s.StunBy(shadowStun);
        }

        protected override void Die(in DamageInfo d)
        {
            var s = Shadow;
            if (s != null) s.Fade();
            base.Die(d);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 2) return;
            sr.sprite = frames[(fishT % 4f) > 3.4f ? 1 : 0];
        }
    }
}

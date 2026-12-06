using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: the fire salamander. It lives in a lava pool, only its eyes above the surface, drifting from
    /// one end to the other. When it sees the player it lifts its head out (it can be hit now - a thrown rock, the blade
    /// from the bank), swells its throat till it glows (the tell, 'puffTime'), then spits a lump of magma in an arc at
    /// where the player stood: 1 harm. Then it sinks again. Under the lava nothing touches it. One blow. Lava cannot hurt it.
    /// </summary>
    public class Salamander : Enemy
    {
        public float sight = 7.5f;
        public float riseTime = 0.3f, puffTime = 0.5f, spitTime = 0.3f, coolTime = 2.4f;
        public float swimSpeed = 0.7f;
        public string globId = "magmaglob";
        public float globFall = 22f;
        [Tooltip("Pictures: under (eyes only), head out, throat swelled (the tell), spitting.")] public Sprite[] frames;

        public enum State { Under, Rise, Puff, Spit }
        public State Now { get; private set; }
        public int Spat { get; private set; }
        float t, cool;
        int pool = -1;
        Vector2 aimAt;

        public override bool LavaProof => true;
        public override bool Attacking => false;              // the glob does the harm
        public override bool IsStompable => Now != State.Under && base.IsStompable;
        public override bool CanBeHitByItems => Now != State.Under && base.CanBeHitByItems;
        /// <summary>Head out of the lava: it can be hit.</summary>
        public bool Exposed => Now != State.Under;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            facing = sp.dir != 0 ? sp.dir : 1;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            cool = 1f;
            Now = State.Under;
            var g = World.Grid;
            pool = g.PoolAt(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y + 0.1f));
            if (pool < 0) pool = g.PoolAt(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y - 0.5f));
            Settle();
        }

        /// <summary>Its feet on the lava line (the picture's bottom rows are the lava round it).</summary>
        void Settle()
        {
            var g = World.Grid;
            if (pool < 0 || pool >= g.PoolCount) return;
            pos.y = g.GetPool(pool).level - 0.15f;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (Now == State.Under && d.type != DamageType.Explosion) return false;       // under the lava: nothing reaches it
            return base.TakeDamage(d);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var g = World.Grid;
            if (pool < 0 || pool >= g.PoolCount || !g.GetPool(pool).lava) { Despawn(); return; }       // (no lava under it: not where it belongs)
            var pl = g.GetPool(pool);
            t -= dt; cool -= dt;
            var p = Player;
            if (stunTimer > 0f && Now != State.Under) { Now = State.Under; cool = coolTime; }
            switch (Now)
            {
                case State.Rise:
                    if (t <= 0f) { Now = State.Puff; t = puffTime; Sfx.Play("lava_hiss", pos, 0.35f, 1.6f); Fx.Text(new Vector2(pos.x, pos.y + 1.2f), "!", new Color(1f, 0.6f, 0.2f), 0.45f); }
                    break;
                case State.Puff:
                    if (p != null && !p.IsDead) { aimAt = p.Center; if (Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1; }
                    if (t <= 0f) { Spit(); Now = State.Spit; t = spitTime; }
                    break;
                case State.Spit:
                    if (t <= 0f) { Now = State.Under; cool = coolTime; }
                    break;
                default:
                    // drift along its pool, turning at the ends
                    float nx = pos.x + facing * swimSpeed * dt;
                    if (nx < pl.xMin + 0.5f || nx > pl.xMax + 0.5f || !g.IsLava(Mathf.FloorToInt(nx + facing * 0.3f), Mathf.FloorToInt(pl.level - 0.01f))) facing = -facing;
                    else pos.x = nx;
                    if (cool <= 0f && SeesPlayer(sight))
                    {
                        Now = State.Rise; t = riseTime;
                        facing = p.pos.x > pos.x ? 1 : -1;
                        Fx.Sparks(new Vector2(pos.x, pl.level), new Color(1f, 0.55f, 0.15f), 4, 2f);
                    }
                    break;
            }
            vel = Vector2.zero;
            Settle();
        }

        void Spit()
        {
            Spat++;
            var from = new Vector2(pos.x + facing * 0.55f, pos.y + 0.55f);
            var s = World.SpawnById(globId, from) as BossShot;
            Sfx.Play("lava_burst", pos, 0.45f, 1.5f);
            if (s == null) return;
            // a lob that comes down on where the player stood
            float dx = aimAt.x - from.x, dy = aimAt.y - from.y;
            float T = Mathf.Clamp(Mathf.Abs(dx) / 6.5f, 0.55f, 1.25f);
            s.fall = globFall;
            s.vel = new Vector2(dx / T, (dy + 0.5f * globFall * T * T) / T);
            s.owner = this;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            sr.sprite = frames[Now == State.Puff ? 2 : Now == State.Spit ? 3 : Now == State.Rise ? 1 : 0];
        }
    }
}

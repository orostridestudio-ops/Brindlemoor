using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The heron's shadow, under the lake where the heron stands above. It sees the player on its floor within reach,
    /// draws its neck back (0.5 s, "!" as every creature's windup), then lunges: it throws itself about two cells ahead
    /// with its beak out (its stab picture) - the beak hits, 1 harm - and walks back to its place under the heron
    /// (where the heron finds it). Two blows; a blow on the heron above stuns it.
    /// </summary>
    public class ShadowHeron : Enemy
    {
        [Tooltip("Pictures: standing, the neck drawn back (winding up), the stab.")] public Sprite[] frames;
        [Tooltip("How far the lunge carries it (cells).")] public float lunge = 2.2f;
        [Tooltip("How far its beak reaches past its middle in the stab picture (cells).")] public float beak = 0.75f;
        public float windup = 0.5f;
        public float stabTime = 0.22f;
        public float recover = 1.2f;
        public float walkBack = 1.6f;
        bool stabbed, homeSet;
        float home;

        public bool Winding => melee == MeleePhase.Windup;
        public bool Lunging => melee == MeleePhase.Strike;
        public bool Stunned => stunTimer > 0f;
        /// <summary>Its place under the heron, where it goes back to after a lunge.</summary>
        public float Home => home;
        public override bool Attacking => false;           // (the beak hurts, not the body: Tick)
        protected override bool CanCrossMirror => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
        }

        public void StunBy(float t)
        {
            stunTimer = Mathf.Max(stunTimer, t);
            Fx.Sparks(Center + new Vector2(0f, 0.6f), new Color(0.6f, 1f, 0.95f), 6, 1.2f);
        }

        /// <summary>The heron above is gone: so is its shadow (no reward of its own).</summary>
        public void Fade()
        {
            if (Dead) return;
            Fx.Sparks(Center, new Color(0.5f, 0.4f, 0.9f), 10, 2f);
            Despawn();
        }

        /// <summary>The floor goes on one step ahead (it never lunges off a ledge or into the lake).</summary>
        bool FloorAhead(int dir)
        {
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x + dir * (size.x * 0.5f + 0.1f)), y = Mathf.FloorToInt(pos.y + 0.1f);
            return g.IsSolid(x, y - 1) && !g.IsSolid(x, y);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (!homeSet && grounded) { homeSet = true; home = pos.x; }     // (its place: where it first stands)
            var p = Player;
            bool moving = false;
            if (stunTimer <= 0f && grounded && homeSet)
            {
                bool near = melee == MeleePhase.None && Mathf.Abs(pos.x - home) < 0.3f && p != null && !p.IsDead
                            && Mathf.Abs(p.pos.x - pos.x) < lunge + beak + 0.3f && Mathf.Abs(p.pos.y - pos.y) < 1.2f && World.LineClear(Center, p.Center);
                if (near && Mathf.Abs(p.pos.x - pos.x) > 0.1f) facing = p.pos.x > pos.x ? 1 : -1;
                if (Melee(dt, near, windup, stabTime, recover))
                {
                    if (melee == MeleePhase.Strike)
                    {
                        // the lunge: ahead at once, as far as the floor goes
                        vel.x = FloorAhead(facing) ? facing * lunge / stabTime : 0f;
                        moving = true;
                        if (!stabbed && p != null && !p.IsDead && !p.DashSafe)
                        {
                            // the beak: from its middle to the tip ahead, at the height of its neck and head
                            float x0 = facing > 0 ? pos.x : pos.x - beak, x1 = facing > 0 ? pos.x + beak : pos.x;
                            var r = p.Bounds;
                            if (r.xMax > x0 && r.xMin < x1 && r.yMin < pos.y + size.y && r.yMax > pos.y + 0.3f)
                            {
                                stabbed = true;
                                p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(facing * 4f, 3f), "a shadow heron"));
                            }
                        }
                    }
                    else if (melee == MeleePhase.Windup) vel.x = 0f;
                }
                else
                {
                    stabbed = false;
                    if (melee == MeleePhase.Recover) vel.x = 0f;      // (the lunge ends where it ends: no slide)
                    // back to its place under the heron, stepping
                    float d = home - pos.x;
                    if (melee == MeleePhase.None && Mathf.Abs(d) > 0.05f)
                    {
                        int dir = d > 0f ? 1 : -1;
                        vel.x = FloorAhead(dir) ? dir * Mathf.Min(walkBack, Mathf.Abs(d) / dt) : 0f;
                        if (vel.x == 0f) home = pos.x;      // (nothing to stand on that way: its place is here now)
                        moving = true;
                    }
                }
            }
            if (grounded && !moving) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play("hiss", pos, 0.4f, 0.8f); }
        protected override void OnMeleeStrike() { Sfx.Play("snap", pos, 0.6f, 0.9f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // standing; the neck drawn back while it winds up; the neck thrust out, beak first, in the strike
            if (frames != null && frames.Length >= 3 && sr != null)
                sr.sprite = frames[melee == MeleePhase.Windup ? 1 : melee == MeleePhase.Strike ? 2 : 0];
        }
    }
}

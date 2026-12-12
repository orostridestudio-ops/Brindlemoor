using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Drowned Grotto: the hanging leech, under the roofs of the pockets of air. When the player comes under it, it
    /// shakes (the tell) and drops straight down. On the head: 1 harm, and it hangs on; after 5 s on, 1 more, then it
    /// lets go full and lies still for good. Shaken off before then by diving (1 s with the head under water), by
    /// jumping three times, or by any other blow to the player. Missed, it crawls its floor - and when the player is
    /// ahead of it on that floor it coils (the tell) and springs at them: the same bite. Touching it does nothing.
    /// One blow kills it. In the Wormskin Cloak the player is left alone: it neither drops nor springs at them.
    /// </summary>
    public class Leech : Enemy
    {
        public float dropReach = 0.6f;
        public float shakeTime = 0.4f;
        public float latchTime = 5f;
        public float crawlSpeed = 1.1f;
        public float springReach = 3f;
        public float coilTime = 0.4f;
        public float springSpeed = 7f;
        public float flopTime = 1f;
        public float springRest = 1.5f;
        [Tooltip("Pictures: hanging 0/1; crawling 0/1 and coiled; on the player and full.")] public Sprite[] hangFrames, crawlFrames, ballFrames;

        public enum State { Hang, Shake, Fall, Latched, Full, Crawl, Coil, Spring, Flop }
        public State Now { get; private set; }
        /// <summary>Springs off the floor now, this way (tests).</summary>
        public void SpringNow(Vector2 v) { Now = State.Spring; t = 0.3f; vel = v; grounded = false; }
        public PlayerController Host { get; private set; }
        float t, rest, underFor;
        int jumps, hostHealth;
        /// <summary>Jumps the player has made since it latched on (three shake it off).</summary>
        public int Jumps => jumps;
        bool hostWasGrounded;

        public override bool Attacking => false;           // its harm is the latching bite, dealt here
        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = sp.dir != 0 ? sp.dir : 1; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt; rest -= dt;
            switch (Now)
            {
                case State.Hang:
                    if (p != null && !p.IsDead && !Gut.WormWarded && Mathf.Abs(p.pos.x - pos.x) < dropReach && p.pos.y < pos.y && pos.y - p.pos.y < 10f && World.LineClear(Center, p.Center))
                    {
                        Now = State.Shake; t = shakeTime;
                        Fx.Text(new Vector2(pos.x, pos.y - 0.4f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                    }
                    return;
                case State.Shake:
                    if (t <= 0f) { Now = State.Fall; vel = Vector2.zero; Sfx.Play("spider_drop", pos, 0.5f, 0.8f); }
                    return;
                case State.Fall:
                case State.Spring:
                    {
                        var b = StepPhysics(dt, gravity);
                        if (p != null && !p.IsDead && Overlaps(p))
                        {
                            // (the Warding Scarab: it cannot take hold of the wearer - it drops off, unfed)
                            if (RunSession.Current != null && RunSession.Current.stats.goldWard > 0f)
                            {
                                // (dropping on the wearer or springing at them: it is thrown off all the same)
                                Now = State.Flop; t = flopTime; vel = new Vector2(-Mathf.Sign(p.pos.x - pos.x + 0.01f) * 2f, 3f);
                                CheckSpikes(b);
                                return;
                            }
                            Latch(p); return;
                        }
                        if (grounded && (Now == State.Fall || t <= 0f)) { Now = State.Flop; t = flopTime; vel = Vector2.zero; Fx.Dust(pos, 3); }
                        else if (b.hitLeft || b.hitRight) vel.x = 0f;
                        CheckSpikes(b);
                        return;
                    }
                case State.Latched:
                    HoldOn(p, dt);
                    return;
                case State.Full:
                case State.Flop:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
                    StepPhysics(dt, gravity);
                    if (Now == State.Flop && t <= 0f) Now = State.Crawl;
                    return;
                case State.Coil:
                    vel.x = 0f;
                    StepPhysics(dt, gravity);
                    if (t <= 0f)
                    {
                        Now = State.Spring; t = 0.15f;
                        vel = new Vector2(facing * springSpeed, 4.5f); grounded = false;
                        Sfx.Play("snap", pos, 0.5f, 1.4f);
                    }
                    return;
                default:        // crawling its floor
                    {
                        bool ahead = p != null && !p.IsDead && !Gut.WormWarded && Mathf.Abs(p.pos.y - pos.y) < 0.6f && Mathf.Abs(p.pos.x - pos.x) < springReach && World.LineClear(Center, p.Center);
                        if (ahead && rest <= 0f && grounded)
                        {
                            facing = p.pos.x > pos.x ? 1 : -1;
                            Now = State.Coil; t = coilTime;
                            Fx.Text(new Vector2(pos.x, pos.y + 0.6f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                            return;
                        }
                        vel.x = grounded ? PatrolStep() * crawlSpeed : vel.x;
                        var b = StepPhysics(dt, gravity);
                        CheckSpikes(b);
                        return;
                    }
            }
        }

        void Latch(PlayerController p)
        {
            Host = p; Now = State.Latched; t = latchTime; jumps = 0; underFor = 0f; hostWasGrounded = p.motor.grounded;
            p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, Vector2.zero, "a leech"));
            hostHealth = HostHealth;
            Sfx.Play("snap", pos, 0.6f, 0.9f);
        }

        /// <summary>The player's health (it lives in the run).</summary>
        static int HostHealth => RunSession.Current != null ? RunSession.Current.health : 0;

        void HoldOn(PlayerController p, float dt)
        {
            if (Host == null || Host.IsDead || Host != p) { LetGo(false); return; }
            pos = Host.pos + new Vector2(-Host.facing * 0.18f, Host.size.y * 0.35f);
            vel = Vector2.zero;
            facing = Host.facing;
            // shaken off: a dive, three jumps, or another blow to the player
            underFor = Host.Underwater ? underFor + dt : 0f;
            if (!Host.motor.grounded && hostWasGrounded && Host.motor.vel.y > 1f) jumps++;
            hostWasGrounded = Host.motor.grounded;
            if (underFor >= 1f || jumps >= 3 || HostHealth < hostHealth) { LetGo(false); return; }
            if (t <= 0f)
            {
                Host.TakeDamage(new DamageInfo(1, DamageType.Contact, this, Vector2.zero, "a leech"));
                LetGo(true);
            }
        }

        /// <summary>Drops off the player: full (it lies still for good), or shaken off (it flops, then crawls).</summary>
        void LetGo(bool full)
        {
            Host = null;
            vel = new Vector2(-facing * 1.5f, 2f); grounded = false;
            Now = full ? State.Full : State.Flop;
            t = flopTime; rest = springRest;
        }

        protected override void OnHurt(in DamageInfo d) { base.OnHurt(d); if (Now == State.Latched) LetGo(false); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            Sprite s = null;
            switch (Now)
            {
                case State.Hang: s = Pick(hangFrames, (int)(Time.time * 1.5f) % 2); break;
                case State.Shake: s = Pick(hangFrames, (int)(Time.time * 16f) % 2); break;
                case State.Fall: s = Pick(hangFrames, 0); break;
                case State.Latched: s = Pick(ballFrames, 0); break;
                case State.Full: s = Pick(ballFrames, 1); break;
                case State.Coil: s = Pick(crawlFrames, 2); break;
                case State.Flop: s = Pick(crawlFrames, (int)(Time.time * 10f) % 2); break;
                default: s = Pick(crawlFrames, Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * 4f) % 2 : 0); break;
            }
            if (s != null) sr.sprite = s;
        }

        static Sprite Pick(Sprite[] a, int i) => a != null && a.Length > i ? a[i] : null;
    }
}

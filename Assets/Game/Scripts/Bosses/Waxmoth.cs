using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive's second boss (fought when the hive comes late in a run): the Waxmoth, a wax-moth grub as long as a
    /// cart that has eaten its way through the comb. It fights in two forms.
    /// It has two lives, each with a full health bar. The grub, moves in random order (never the same twice running):
    /// - Burrow (twice as often): it rears (the tell) and eats its way down into the comb. The floor under the player
    ///   cracks and spits wax a moment (the warning), then it bursts up there (2) and lies dazed: the opening.
    ///   Below half of its bar it burrows twice running.
    /// - Silk: it rears and lobs three threads of sticky silk, onto the player and to either side (1, and they slow
    ///   whoever they hit): a step into a gap.
    /// When the grub's bar runs out it spins a cocoon (nothing hurts the cocoon: it is the change) and comes out a
    /// moth with the bar full again; only when the moth's runs out is it dead. The moth:
    /// - Swoop (twice as often): it draws up and shivers (the tell), then swoops down at where the player stood (2)
    ///   and sits on the floor fanning its wings, spent: the opening. Dust puffs off it where it lands.
    /// - Dust: it flies over the hall shedding clouds of wing dust that sink slowly; inside one left and right are
    ///   swapped for a moment (the Spore Mask keeps it off).
    /// - Silk, from the air.
    /// Touching it does nothing; only the burst, the swoop, the silk hurt.
    /// </summary>
    public class Waxmoth : Boss
    {
        public float crawlSpeed = 1.2f;
        public float idleTime = 1.5f;
        [Header("Burrow (grub)")]
        public float burrowTell = 0.6f;
        [Tooltip("Seconds it takes to sink out of sight.")] public float sinkTime = 0.45f;
        [Tooltip("Under the comb it tunnels to under the player at this speed (tiles/s), the floor heaving over it...")] public float tunnelSpeed = 8f;
        [Tooltip("...for no longer than this (seconds).")] public float tunnelTime = 1.1f;
        [Tooltip("Seconds the floor cracks where it will come up: the warning.")] public float crackTime = 0.8f;
        [Tooltip("Seconds of the burst: only now it hurts.")] public float burstTime = 0.35f;
        [Tooltip("Seconds it lies dazed afterwards: the opening.")] public float dazedTime = 1.6f;
        [Header("Silk")]
        public string silkId = "silkshot";
        public int silkShots = 3;
        public float silkSpread = 15f, silkSpeed = 8.5f, silkTell = 0.55f;
        [Tooltip("The grub lobs its silk: how far apart the threads land, and how long they fly.")] public float silkGap = 2.6f, silkFlight = 0.8f;
        [Header("Moth")]
        public float moltTime = 1.4f;
        public float hoverHeight = 4.2f, flySpeed = 4.8f;
        public float swoopTell = 0.6f, swoopSpeed = 14f;
        [Tooltip("Seconds it sits spent on the floor after a swoop: the opening.")] public float restTime = 1.6f;
        public float climbSpeed = 5f;
        public string dustId = "mothdust";
        public int dustClouds = 3;
        [Tooltip("Pictures: 0 / 1 grub crawling, 2 grub rearing, 3 grub dazed, 4 cocoon, 5 / 6 moth flying, 7 moth swooping, 8 moth spent on the floor.")]
        public Sprite[] frames;

        static readonly Color Wax = new Color(0.98f, 0.86f, 0.5f);
        static readonly Color DustC = new Color(0.9f, 0.86f, 0.74f);
        enum State { Crawl, BurrowTell, Sink, Under, Crack, Burst, Dazed, SilkTell, Molt, Hover, SwoopTell, Swoop, Rest, Climb, Dust }
        State state;
        float timer, floorY, flap, crackX, tunnelT;
        int burrowsLeft, dustLeft, sweepDir;
        bool moth;
        Vector2 swoopTo;

        /// <summary>Tests: no move of its own choosing; BurrowNow / SilkNow / SwoopNow / DustNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Moth => moth;
        /// <summary>Down in the comb: only the cracking floor shows, and nothing reaches it.</summary>
        public bool Hidden => state == State.Under || state == State.Crack || (state == State.Sink && timer < sinkTime * 0.4f);
        public bool Dazed => state == State.Dazed;
        public bool Resting => state == State.Rest;
        public bool Cracking => state == State.Crack;
        public bool Molting => state == State.Molt;
        public bool Swooping => state == State.Swoop;
        public bool Idle => state == State.Crawl || state == State.Hover;
        public float CrackX => crackX;
        public float FloorY => floorY;
        public override bool Attacking => state == State.Burst || state == State.Swoop;
        public override int ContactDamage => Attacking ? contactDamage : 0;
        public override bool IsStompable => stompable && !Hidden;
        public override bool CanBeHitByItems => !Dead && !Hidden;

        public void BurrowNow() { if (moth) return; burrowsLeft = HealthFraction < 0.5f ? 2 : 1; StartBurrow(burrowTell); }
        public void SilkNow() { state = State.SilkTell; timer = silkTell; Tell(); Sfx.Play("moth_hiss", pos, 1f); }
        public void SwoopNow() { if (moth) StartSwoop(); }
        public void DustNow() { if (moth) StartDust(Target); }

        // Everything of it below the floor line is hidden while it digs in and bursts out: a mask over the air above
        // the floor, its picture drawn only inside it (as the Dune Queen's)
        SpriteMask mask;
        bool tilted;

        void SetMasked(bool on)
        {
            if (sr == null) return;
            if (on && mask == null && World.config != null && World.config.unitSquareFoot != null)
            {
                var go = new GameObject("WaxmothFloorMask");
                mask = go.AddComponent<SpriteMask>();
                mask.sprite = World.config.unitSquareFoot;
                go.transform.localScale = new Vector3(10f, 10f, 1f);
            }
            if (mask != null)
            {
                mask.enabled = on;
                mask.transform.position = new Vector3(pos.x, floorY, 0f);
            }
            sr.maskInteraction = on && mask != null ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (mask != null) Destroy(mask.gameObject);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            floorY = pos.y;
            state = State.Crawl; timer = 1.6f;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt, !moth)) return;      // busy answering a stomp
            var p = Target;
            timer -= dt;
            flap += dt * 12f;
            if (moth) TickMoth(dt, p); else TickGrub(dt, p);
        }

        // ------------------------------------------------------------------ the grub

        void TickGrub(float dt, PlayerController p)
        {
            switch (state)
            {
                case State.Crawl:
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.6f) facing = p.pos.x > pos.x ? 1 : -1;
                    vel.x = p != null && Mathf.Abs(p.pos.x - pos.x) > 2.5f ? facing * crawlSpeed : 0f;
                    if (timer <= 0f && p != null && !holdMoves)
                    {
                        if (NextMove(0, 0, 1) < 2) BurrowNow();
                        else SilkNow();
                    }
                    break;
                case State.BurrowTell:
                    vel.x = 0f;
                    if (timer <= 0f) { state = State.Sink; timer = sinkTime; Sfx.Play("moth_burrow", pos, 1f); Fx.Debris(new Vector2(pos.x, floorY + 0.2f), Wax, 10); }
                    break;
                case State.Sink:
                    vel = Vector2.zero;
                    // head first into the comb, wax thrown up behind it
                    if (World.Frame % 2 == 0) Fx.Debris(new Vector2(pos.x + facing * size.x * 0.25f, floorY + 0.15f), Wax, 2);
                    if (World.Frame % 3 == 0) Fx.Dust(new Vector2(pos.x + Random.Range(-1f, 1f), floorY + 0.1f), 1);
                    if (timer <= 0f) { state = State.Under; timer = 0.35f; tunnelT = 0f; }
                    break;
                case State.Under:
                {
                    vel = Vector2.zero;
                    // tunnelling to under the player: the floor heaves along its way (a rumble of wax and dust)
                    tunnelT += dt;
                    float to = p != null ? p.pos.x : pos.x;
                    pos.x = Mathf.MoveTowards(pos.x, to, tunnelSpeed * dt);
                    if (World.Frame % 2 == 0)
                    {
                        Fx.Debris(new Vector2(pos.x + Random.Range(-0.4f, 0.4f), floorY + 0.1f), Wax, 2);
                        Fx.Dust(new Vector2(pos.x, floorY + 0.05f), 1);
                    }
                    if (World.Frame % 12 == 0) Sfx.Play("rumble", pos, 0.35f, 1.6f);
                    bool there = Mathf.Abs(to - pos.x) < 0.3f || tunnelT >= tunnelTime;
                    if (timer <= 0f && there)
                    {
                        crackX = Surface(pos.x);
                        pos.x = crackX;
                        state = State.Crack; timer = crackTime;
                        Fx.Text(new Vector2(crackX, floorY + 1.2f), "!", new Color(1f, 0.85f, 0.3f), crackTime);
                        Sfx.Play("rumble", pos, 0.8f, 1.3f);
                    }
                    break;
                }
                case State.Crack:
                    vel = Vector2.zero;
                    if (World.Frame % 3 == 0) Fx.Debris(new Vector2(crackX + Random.Range(-1f, 1f), floorY + 0.1f), Wax, 1);
                    if (timer <= 0f)
                    {
                        state = State.Burst; timer = burstTime;
                        burrowsLeft--;
                        vel = new Vector2(0f, 7f);
                        Fx.Shake(0.75f);
                        Fx.Debris(new Vector2(crackX, floorY + 0.3f), Wax, 26);
                        Fx.Dust(new Vector2(crackX, floorY + 0.1f), 12);
                        Sfx.Play("moth_burst", pos, 1f);
                    }
                    break;
                case State.Burst:
                    vel.x = 0f;
                    if (timer <= 0f)
                    {
                        state = State.Dazed; timer = dazedTime;
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "Dazed", Wax, dazedTime * 0.8f);
                    }
                    break;
                case State.Dazed:
                    vel.x = 0f;
                    if (timer <= 0f)
                    {
                        if (burrowsLeft > 0 && p != null) StartBurrow(0.5f);
                        else { state = State.Crawl; timer = Rest(idleTime); }
                    }
                    break;
                case State.SilkTell:
                    vel.x = 0f;
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.6f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        SpitSilk(p, new Vector2(pos.x + facing * size.x * 0.4f, pos.y + size.y * 0.7f));
                        state = State.Crawl; timer = Rest(idleTime);
                    }
                    break;
                case State.Molt:
                    vel.x = 0f;
                    if (World.Frame % 5 == 0) Fx.Debris(new Vector2(pos.x + Random.Range(-1f, 1f), pos.y + size.y * 0.6f), DustC, 1);
                    if (timer <= 0f)
                    {
                        moth = true;
                        health = maxHealth;      // its second life: the bar full again
                        state = State.Climb;
                        Fx.Debris(Center, DustC, 20);
                        Fx.Shake(0.4f);
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", DustC, 0.9f);
                        Sfx.Play("moth_wings", pos, 1f, 0.8f);
                        if (World.config.prefabs.Get(dustId) != null) World.SpawnById(dustId, Center);
                    }
                    break;
            }
            if (Hidden || state == State.Sink) return;       // down in the comb: no body to move
            var b = StepPhysics(dt, state == State.Burst && timer > burstTime * 0.5f ? 0f : gravity);
            if (state == State.Crawl && (b.hitLeft || b.hitRight)) vel.x = 0f;
        }

        void StartBurrow(float tell)
        {
            state = State.BurrowTell; timer = tell;
            Tell();
            Sfx.Play("moth_hiss", pos, 1f, 0.8f);
        }

        void StartMolt()
        {
            state = State.Molt; timer = moltTime; vel = Vector2.zero;
            burrowsLeft = 0;
            Tell();
            Sfx.Play("moth_hiss", pos, 1f, 0.6f);
        }

        bool Fits(float x)
        {
            float hw = size.x * 0.5f;
            var g = World.Grid;
            int fy = Mathf.FloorToInt(floorY + 0.1f);
            for (int cx = Mathf.FloorToInt(x - hw); cx <= Mathf.FloorToInt(x + hw - 0.01f); cx++)
                if (cx < 1 || cx > g.Width - 2 || !g.IsSolid(cx, fy - 1) || g.IsSolid(cx, fy) || g.IsSolid(cx, fy + 1)) return false;
            return true;
        }

        /// <summary>The nearest spot to x where its whole body can come up out of the floor.</summary>
        float Surface(float x)
        {
            if (Fits(x)) return x;
            for (float d = 0.25f; d < World.Grid.Width; d += 0.25f)
            {
                if (Fits(x + d)) return x + d;
                if (Fits(x - d)) return x - d;
            }
            return pos.x;
        }

        // ------------------------------------------------------------------ the moth

        void TickMoth(float dt, PlayerController p)
        {
            Vector2 want = Vector2.zero;
            switch (state)
            {
                case State.Hover:
                {
                    float px = p != null ? p.pos.x : pos.x;
                    var spot = new Vector2(px + (pos.x >= px ? 2f : -2f), floorY + hoverHeight + Mathf.Sin(flap * 0.3f) * 0.35f);
                    want = (spot - pos) * 2.2f;
                    if (want.magnitude > flySpeed) want = want.normalized * flySpeed;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f && p != null && !holdMoves)
                    {
                        switch (NextMove(0, 0, 1, 2))
                        {
                            case 0: case 1: StartSwoop(); break;
                            case 2: StartDust(p); break;
                            default: SilkNow(); break;
                        }
                    }
                    break;
                }
                case State.SwoopTell:
                    want = new Vector2(Mathf.Sin(flap * 3f) * 2f, 0.8f);
                    if (p != null) { swoopTo = new Vector2(p.pos.x, floorY); facing = swoopTo.x >= pos.x ? 1 : -1; }
                    if (timer <= 0f)
                    {
                        state = State.Swoop; timer = 0f;
                        var d = swoopTo - pos;
                        vel = (d.sqrMagnitude > 0.01f ? d.normalized : Vector2.down) * swoopSpeed;
                        Sfx.Play("moth_wings", pos, 1f, 1.2f);
                    }
                    break;
                case State.Swoop:
                    want = vel;
                    if (timer <= -1.2f) state = State.Climb;
                    break;
                case State.Rest:
                    want = Vector2.zero; vel = Vector2.zero;
                    if (timer <= 0f) state = State.Climb;
                    break;
                case State.Climb:
                    want = new Vector2(0f, climbSpeed);
                    if (pos.y >= floorY + hoverHeight - 0.2f) { state = State.Hover; timer = Rest(idleTime); }
                    break;
                case State.Dust:
                    want = new Vector2(sweepDir * flySpeed * 1.2f, (floorY + hoverHeight + 0.6f - pos.y) * 2f);
                    facing = sweepDir;
                    if (timer <= 0f && dustLeft > 0)
                    {
                        var c = World.SpawnById(dustId, new Vector2(pos.x, pos.y - 0.2f));
                        if (c != null) Fx.Debris(c.pos, DustC, 4);
                        Sfx.Play("moth_wings", pos, 0.7f, 1.4f);
                        dustLeft--; timer = 0.45f;
                    }
                    if (dustLeft <= 0 && timer <= 0f) { state = State.Hover; timer = Rest(idleTime); }
                    break;
                case State.SilkTell:
                    want = new Vector2(0f, Mathf.Sin(flap) * 0.5f);
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        SpitSilk(p, new Vector2(pos.x + facing * 0.6f, pos.y + size.y * 0.4f));
                        state = State.Hover; timer = Rest(idleTime);
                    }
                    break;
                default:
                    state = State.Hover; break;
            }
            if (state != State.Swoop && state != State.Rest) vel = Vector2.MoveTowards(vel, want, 30f * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = b.vel;
            if (state == State.Swoop && (b.landed || b.hitLeft || b.hitRight || pos.y <= floorY + 0.02f))
            {
                // down on the floor, spent: the opening - its wings shed a puff of dust
                state = State.Rest; timer = restTime; vel = Vector2.zero;
                Fx.Shake(0.55f); Fx.Dust(pos, 14);
                Fx.Debris(Center, DustC, 16);
                Sfx.Play("thud", pos, 0.9f, 1.1f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.5f), "Spent", DustC, restTime * 0.8f);
            }
            if (state == State.Dust && (b.hitLeft || b.hitRight)) { dustLeft = 0; timer = 0f; }
        }

        void StartSwoop()
        {
            state = State.SwoopTell; timer = swoopTell;
            Tell();
            Sfx.Play("moth_hiss", pos, 1f, 1.2f);
        }

        void StartDust(PlayerController p)
        {
            state = State.Dust; timer = 0.3f;
            dustLeft = dustClouds;
            sweepDir = p != null && p.pos.x >= pos.x ? 1 : -1;
            // across the hall towards the player and past them; from near a wall, the long way
            var g = World.Grid;
            if (sweepDir > 0 && pos.x > g.Width - 5f) sweepDir = -1;
            if (sweepDir < 0 && pos.x < 5f) sweepDir = 1;
            Tell();
        }

        /// <summary>The moth: a fan of silk at the player. The grub, low on the floor: threads lobbed onto the player
        /// and to either side of them (a step into a gap).</summary>
        void SpitSilk(PlayerController p, Vector2 from)
        {
            if (p != null && moth) FanAt(from, p.Center, silkShots, silkSpread, silkSpeed, silkId);
            else if (p != null)
                for (int i = 0; i < silkShots; i++)
                {
                    float x = p.pos.x + (i - (silkShots - 1) * 0.5f) * silkGap;
                    if (x < 1.5f || x > World.Grid.Width - 1.5f) continue;
                    var s = FireShot(from, Vector2.zero, silkId);
                    if (s == null) continue;
                    s.fall = 24f;
                    s.vel = Lob(from, new Vector2(x, floorY + 0.2f), s.fall, silkFlight);
                }
            Sfx.Play("moth_spit", pos, 1f);
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (Hidden || state == State.Molt) return false;      // (the cocoon: nothing hurts it)
            return base.TakeDamage(d);
        }

        /// <summary>The grub's bar run out: into the cocoon, to come out a moth.</summary>
        protected override bool SecondLife(in DamageInfo d)
        {
            if (moth || state == State.Molt) return false;
            health = 0;
            StartMolt();
            return true;
        }

        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            p.Shove(new Vector2(away * 9f, 10f), 0.35f);
            Fx.Shake(0.4f);
            Fx.Debris(new Vector2(pos.x, pos.y + size.y), moth ? DustC : Wax, 10);
            Sfx.Play("moth_hiss", pos, 1f, 0.9f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            sr.enabled = !(state == State.Under || state == State.Crack);
            float rise = state == State.Burst ? Mathf.Clamp01((burstTime - timer) / (burstTime * 0.6f)) : 1f;
            SetMasked(state == State.Sink || (state == State.Burst && rise < 1f));
            if (frames == null || frames.Length < 9) return;
            int f;
            switch (state)
            {
                case State.BurrowTell: case State.SilkTell when !moth: f = 2; break;
                case State.Sink: case State.Burst: f = 2; break;
                case State.Dazed: f = 3; break;
                case State.Molt: f = 4; break;
                case State.Swoop: f = 7; break;
                case State.Rest: f = 8; break;
                default:
                    if (moth) f = (int)(flap / 2f) % 2 == 0 ? 5 : 6;
                    else f = Mathf.Abs(vel.x) > 0.05f && (int)(flap / 3f) % 2 == 1 ? 1 : 0;
                    break;
            }
            sr.sprite = frames[f];
            // digging in head first / bursting up out of the comb: drawn lower (the floor hides what is under it)
            float drop = 0f, tilt = 0f;
            if (state == State.Sink)
            {
                float k = 1f - Mathf.Clamp01(timer / sinkTime);
                drop = -size.y * 1.3f * k;
                tilt = -facing * 40f * Mathf.Clamp01(k * 2.5f);         // nose down into the floor
            }
            else if (state == State.Burst) drop = -size.y * 1.2f * (1f - rise) - (pos.y - floorY);
            bool shiver = state == State.BurrowTell || state == State.SwoopTell || state == State.Molt;
            sr.transform.localPosition = new Vector3(shiver ? Mathf.Sin(Time.time * 60f) * 0.06f : 0f, drop, 0f);
            // (only while it digs in: otherwise the turn belongs to the counter pose, if any)
            if (tilt != 0f || tilted) { sr.transform.localRotation = Quaternion.Euler(0f, 0f, tilt); tilted = tilt != 0f; }
        }
    }
}

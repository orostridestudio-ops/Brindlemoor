using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy boss: the Silverback, a giant old gorilla, the grey of its back gone silver. It knuckle-walks
    /// after the player and stops a few steps off; touching it hurts only while it leaps down or charges. Its moves,
    /// in random order (never the same twice running):
    /// - Leap slam (twice as often): it crouches and roars (the tell), leaps high and hangs a moment overhead as if
    ///   from a vine - the spot under the player is marked with falling leaves the moment it takes hold - then drops
    ///   straight down on that spot (2). Run off the mark. It sits panting after the landing: the opening. Below half
    ///   health it leaps twice running.
    /// - Fruit: it hurls big fruit that fall on the player and to either side of them (1): step into a gap.
    /// - Knuckle charge: it scrapes the ground (the tell) and charges along the floor, low (2) - jump over it. It runs
    ///   until it meets a wall and stands dizzy a moment: an opening.
    /// - Troop: it pounds its chest and two monkeys drop out of the canopy (never more than three about).
    /// </summary>
    public class Silverback : Boss
    {
        public float walkSpeed = 2.2f;
        [Tooltip("It stops this far from the player.")] public float keepAway = 3f;
        public float idleTime = 1.3f;
        [Header("Leap slam")]
        public float leapTell = 0.6f;
        [Tooltip("How high over the floor it hangs.")] public float leapHeight = 6f;
        [Tooltip("Seconds it hangs overhead before it drops: the warning.")] public float hangTime = 0.5f;
        public float dropSpeed = 18f;
        [Tooltip("Seconds it sits panting after a landing: the opening.")] public float sitTime = 1.5f;
        [Header("Fruit")]
        public string fruitId = "bigfruit";
        public int fruits = 3, fruitsLow = 4;
        public float fruitSpacing = 2.6f;
        public float fruitFlight = 0.85f;
        [Header("Knuckle charge")]
        public float chargeTell = 0.55f;
        public float chargeSpeed = 9f;
        [Tooltip("Body height while it charges (low: a jump clears it).")] public float chargeHeight = 1.15f;
        [Tooltip("Seconds it stands dizzy after hitting a wall: an opening.")] public float dizzyTime = 1.3f;
        [Header("Troop")]
        public string troopId = "monkey";
        public int troopCount = 2, troopMax = 3;
        public float poundTime = 0.9f;
        [Tooltip("Pictures: 0 / 1 walking, 2 crouched roaring (a tell), 3 in the air, 4 sitting panting, 5 throwing, 6 charging low, 7 pounding its chest.")] public Sprite[] frames;

        enum State { Idle, LeapTell, Rise, Hang, Drop, Sit, FruitTell, ChargeTell, Charge, Dizzy, Pound }
        State state;
        float timer, walkT, floorY, slamX, standH;
        int leapsLeft;
        static readonly Color Fur = new Color(0.45f, 0.44f, 0.46f);

        /// <summary>Tests: no move of its own choosing; LeapNow / FruitNow / ChargeNow / TroopNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Busy => state != State.Idle;
        public bool Sitting => state == State.Sit;
        public bool Dizzy => state == State.Dizzy;
        public bool Charging => state == State.Charge;
        public bool Dropping => state == State.Drop;
        public bool Hanging => state == State.Hang;
        public bool Airborne => state == State.Rise || state == State.Hang || state == State.Drop;
        /// <summary>Where the leap will come down (set when it takes hold overhead).</summary>
        public float SlamX => slamX;
        public float FloorY => floorY;
        public void LeapNow() { leapsLeft = HealthFraction < 0.5f ? 2 : 1; StartLeapTell(leapTell); }
        public void FruitNow() { state = State.FruitTell; timer = 0.5f; Tell(); }
        public void ChargeNow() => StartChargeTell();
        public void TroopNow() { state = State.Pound; timer = poundTime; Tell(); Sfx.Play("silverback_pound", pos, 1f); }
        public override bool Attacking => state == State.Drop || state == State.Charge;
        public override int ContactDamage => Attacking ? contactDamage : 0;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            floorY = pos.y;
            standH = size.y;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.6f;
            standH = size.y;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;      // busy answering a stomp
            var p = Target;
            timer -= dt;
            float target = 0f;
            bool physics = true;
            switch (state)
            {
                case State.Idle:
                    if (grounded) floorY = pos.y;
                    if (p != null)
                    {
                        float dx = p.pos.x - pos.x;
                        if (Mathf.Abs(dx) > 0.4f) facing = dx > 0f ? 1 : -1;
                        if (Mathf.Abs(dx) > keepAway) { target = facing * walkSpeed; walkT += dt; }
                    }
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        switch (NextMove(0, 0, 1, 2, 3))
                        {
                            case 0: case 1: leapsLeft = HealthFraction < 0.5f ? 2 : 1; StartLeapTell(leapTell); break;
                            case 2: state = State.FruitTell; timer = 0.5f; Tell(); break;
                            case 3:
                                if (CountAlive<Monkey>() >= troopMax) goto default;
                                TroopNow(); break;
                            default: StartChargeTell(); break;
                        }
                    }
                    break;
                case State.LeapTell:
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        // up, drifting towards the player
                        state = State.Rise;
                        float v = Mathf.Sqrt(2f * gravity * leapHeight);
                        float px = p != null ? p.pos.x : pos.x;
                        vel = new Vector2(Mathf.Clamp((px - pos.x) / (v / gravity), -7f, 7f), v);
                        grounded = false;
                        Fx.Dust(pos, 8);
                        Sfx.Play("thud", pos, 0.7f, 1.3f);
                    }
                    break;
                case State.Rise:
                    if (vel.y <= 0f || pos.y >= floorY + leapHeight - 0.05f)
                    {
                        // takes hold overhead: the spot under the player is where it will come down
                        state = State.Hang; timer = hangTime;
                        vel = Vector2.zero;
                        var g = World.Grid;
                        float px = p != null ? p.pos.x : pos.x;
                        slamX = Mathf.Clamp(px, size.x * 0.5f + 1.05f, g.Width - size.x * 0.5f - 1.05f);
                        Sfx.Play("silverback_roar", pos, 0.8f, 1.15f);
                    }
                    break;
                case State.Hang:
                    physics = false;
                    // swings over the mark; leaves fall on it
                    pos.x = Mathf.MoveTowards(pos.x, slamX, 24f * dt);
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (World.Frame % 3 == 0) Fx.Debris(new Vector2(slamX + Random.Range(-1f, 1f), floorY + Random.Range(0.5f, 4f)), new Color(0.42f, 0.66f, 0.3f), 1);
                    if (World.Frame % 5 == 0) Fx.Dust(new Vector2(slamX, floorY + 0.1f), 1);
                    if (timer <= 0f) { state = State.Drop; pos.x = slamX; vel = new Vector2(0f, -dropSpeed); Sfx.Play("thud", pos, 0.6f, 1.6f); }
                    break;
                case State.Drop:
                    physics = false;
                    {
                        var b = new Body { pos = pos, vel = new Vector2(0f, -dropSpeed), hw = size.x * 0.5f, h = size.y };
                        BodyPhysics.Move(World.Grid, ref b, dt, false);
                        pos = b.pos; vel = b.vel;
                        if (b.landed || b.grounded || timer < -2f)
                        {
                            grounded = true; vel = Vector2.zero; floorY = pos.y;
                            Fx.Shake(0.45f); Fx.Dust(pos, 12);
                            Sfx.Play("silverback_slam", pos, 1f);
                            leapsLeft--;
                            if (leapsLeft > 0 && p != null) StartLeapTell(0.45f);
                            else { state = State.Sit; timer = sitTime; }
                        }
                    }
                    break;
                case State.Sit:
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.FruitTell:
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        int n = HealthFraction < 0.5f ? fruitsLow : fruits;
                        for (int i = 0; i < n; i++) ThrowFruit(p, i);
                        Sfx.Play("throw", pos, 1f, 0.6f);
                        state = State.Idle; timer = Rest(idleTime);
                    }
                    break;
                case State.ChargeTell:
                    if (World.Frame % 4 == 0) Fx.Dust(new Vector2(pos.x - facing * size.x * 0.4f, pos.y), 1);
                    if (timer <= 0f)
                    {
                        state = State.Charge; timer = 3f;
                        size.y = chargeHeight;
                        Sfx.Play("silverback_roar", pos, 0.9f, 1.1f);
                    }
                    break;
                case State.Charge:
                    target = facing * chargeSpeed;
                    vel.x = target;
                    if (World.Frame % 3 == 0) Fx.Dust(pos, 1);
                    break;
                case State.Dizzy:
                    if (World.Frame % 12 == 0) Fx.Text(new Vector2(Center.x + Random.Range(-0.6f, 0.6f), pos.y + size.y + 0.3f), "*", new Color(1f, 0.95f, 0.5f), 0.4f);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.Pound:
                    if (timer <= 0f)
                    {
                        if (p != null) CallTroop(p);
                        state = State.Idle; timer = Rest(idleTime);
                    }
                    break;
            }
            if (!physics) return;
            if (state != State.Rise && state != State.Charge) vel.x = Mathf.MoveTowards(vel.x, target, 20f * dt);
            var body = StepPhysics(dt, gravity);
            if (state == State.Charge && (body.hitLeft || body.hitRight || timer <= 0f))
            {
                // into the wall: dizzy
                state = State.Dizzy; timer = dizzyTime; vel.x = 0f;
                size.y = standH;
                Fx.Shake(0.35f); Fx.Dust(new Vector2(pos.x + facing * size.x * 0.5f, pos.y + 0.6f), 8);
                Sfx.Play("thud", pos, 1f, 0.7f);
            }
            if (state == State.Rise && body.hitCeiling) vel.y = 0f;
        }

        void StartLeapTell(float tell)
        {
            state = State.LeapTell; timer = tell; Tell();
            Sfx.Play("silverback_roar", pos, 1f);
        }

        void StartChargeTell()
        {
            var p = Target;
            if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
            state = State.ChargeTell; timer = chargeTell; Tell();
        }

        float FloorAt(float x)
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(pos.y + 0.5f);
            while (y > 0 && !g.IsSolid(cx, y - 1)) y--;
            return y;
        }

        /// <summary>The n-th fruit: on the player first, then in turn to either side of them.</summary>
        void ThrowFruit(PlayerController p, int n)
        {
            float px = p != null ? p.pos.x : pos.x;
            int ring = (n + 1) / 2, side = n % 2 == 1 ? 1 : -1;
            float x = px + side * ring * fruitSpacing;
            var g = World.Grid;
            if (x < 1.5f || x > g.Width - 1.5f) return;
            var from = new Vector2(pos.x + facing * 0.6f, pos.y + size.y + 0.2f);
            var s = World.SpawnById(fruitId, from) as BossShot;
            if (s == null) return;
            s.owner = this;
            s.vel = Lob(from, new Vector2(x, FloorAt(x) + 0.2f), s.fall > 0f ? s.fall : 30f, fruitFlight);
        }

        void CallTroop(PlayerController p)
        {
            int n = Mathf.Min(troopCount, troopMax - CountAlive<Monkey>());
            var g = World.Grid;
            for (int i = 0; i < n; i++)
            {
                if (!MinionSpot(p, 3, 7, out var spot)) break;
                // out of the canopy: from a few rows over the spot, as high as there is air
                int y = spot.y;
                while (y < spot.y + 5 && g.IsEmpty(spot.x, y + 1) && g.InBounds(spot.x, y + 2)) y++;
                var m = World.SpawnById(troopId, new Vector2(spot.x + 0.5f, y)) as Enemy;
                if (m != null) { m.summoned = true; m.goldDrop = 0; m.heartDropChance = 0f; }
                Fx.Debris(new Vector2(spot.x + 0.5f, y + 0.5f), new Color(0.42f, 0.66f, 0.3f), 5);
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 8) return;
            int f;
            switch (state)
            {
                case State.LeapTell: f = 2; break;
                case State.Rise: case State.Hang: case State.Drop: f = 3; break;
                case State.Sit: case State.Dizzy: f = 4; break;
                case State.FruitTell: f = timer < 0.2f ? 5 : 2; break;
                case State.ChargeTell: f = 6; break;
                case State.Charge: f = 6; break;
                case State.Pound: f = ((int)(Time.time * 8f) % 2 == 0) ? 7 : 2; break;
                default: f = Mathf.Abs(vel.x) > 0.2f ? ((int)(walkT * 3f) % 2) : 0; break;
            }
            sr.sprite = frames[f];
            sr.transform.localPosition = state == State.Hang ? new Vector3(Mathf.Sin(Time.time * 14f) * 0.05f, 0f, 0f) : Vector3.zero;
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy boss: the Monkey King, the canopy's monkey grown big and lordly - a gold circlet, a cape of
    /// leaves. He lopes after the player and stops a few steps off, and he is up in the canopy as much as on the floor;
    /// touching him hurts only while he leaps or drops. His moves, in random order (never the same twice running):
    /// - Dive (twice as often): he crouches (the tell) and springs up into the canopy, hangs there by his tail and
    ///   swings over the player - leaves fall on the spot under him the moment he takes hold - then drops straight
    ///   down on it (2). Run off the mark. He sits dazed after the landing: the opening. Below half health he dives
    ///   twice running.
    /// - Fruit: up into the canopy again, he swings after the player and hurls big fruit down at them one after
    ///   another (1) - keep moving; then he lets go where he is (the leaves show it) and lands.
    /// - Bounds: three great leaps, each one at the spot the player stands on when he springs (2 if he lands on you):
    ///   move once he is in the air.
    /// - Hoot: he throws his arms up and hoots; two monkeys drop out of the canopy (never more than three about).
    /// </summary>
    public class MonkeyKing : Boss
    {
        public float walkSpeed = 2.6f;
        [Tooltip("He stops this far from the player.")] public float keepAway = 3f;
        public float idleTime = 1.2f;
        [Header("Up in the canopy")]
        public float crouchTell = 0.55f;
        [Tooltip("Seconds it takes him to spring up into the canopy.")] public float riseTime = 0.45f;
        [Tooltip("How far under the ceiling he hangs (his tail's length; the picture is 3 tiles tall).")] public float hangDrop = 3f;
        [Tooltip("With no ceiling over him, he hangs this high over the floor.")] public float hangHeightOpen = 6f;
        [Tooltip("The bough laid across the top of his clearing that he hangs from (a picture, 8 tiles a piece).")] public string boughId = "kingbough";
        public float swingSpeed = 12f;
        [Tooltip("How fast he goes hand over hand along the bough to the spot he will come down on (his wait there starts once he is over it).")]
        public float hangSpeed = 7f;
        [Header("Dive")]
        [Tooltip("Seconds he hangs over the mark before he drops: the warning.")] public float hangTime = 0.55f;
        public float dropSpeed = 18f;
        [Tooltip("Seconds he sits dazed after a dive: the opening.")] public float dazedTime = 1.6f;
        [Header("Fruit")]
        public string fruitId = "bigfruit";
        public int fruits = 3, fruitsLow = 4;
        public float fruitGap = 0.5f;
        public float fruitFlight = 0.6f;
        [Tooltip("How fast he swings after the player while throwing (slower than a run).")] public float barrageSwing = 4.5f;
        [Tooltip("Seconds he crouches after landing from the fruit.")] public float landPause = 0.6f;
        [Header("Bounds")]
        public int bounds = 3;
        public float boundFlight = 0.7f;
        public float boundPause = 0.35f;
        [Header("Hoot")]
        public string troopId = "monkey";
        public int troopCount = 2, troopMax = 3;
        public float hootTime = 0.9f;
        [Tooltip("Pictures: 0 crouched, 1 leaping, 2 hanging upside down, 3 dropping / landing, 4 dazed, 5 hooting.")] public Sprite[] frames;

        enum State { Idle, Crouch, Rise, Hang, Barrage, Drop, Dazed, Land, BoundTell, Bound, Hoot }
        enum After { Dive, Barrage }
        State state;
        After after;
        float timer, floorY, hangY, markX, throwT, lastX, stepT;
        int divesLeft, fruitsLeft, boundsLeft;
        bool falling;
        static readonly Color Leaf = new Color(0.42f, 0.66f, 0.3f);

        /// <summary>Tests: no move of his own choosing; DiveNow / FruitNow / BoundsNow / HootNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Busy => state != State.Idle;
        public bool Hanging => state == State.Hang;
        public bool Throwing => state == State.Barrage;
        public bool Dropping => state == State.Drop;
        public bool Dazed => state == State.Dazed;
        public bool Bounding => state == State.Bound;
        public bool UpHigh => state == State.Rise || state == State.Hang || state == State.Barrage;
        /// <summary>Where he will come down (set when he takes hold overhead / springs into a bound).</summary>
        public float MarkX => markX;
        public float FloorY => floorY;
        public void DiveNow() { divesLeft = HealthFraction < 0.5f ? 2 : 1; StartCrouch(After.Dive, crouchTell); }
        public void FruitNow() => StartCrouch(After.Barrage, crouchTell);
        public void BoundsNow() { boundsLeft = bounds; StartBound(); }
        public void HootNow() { state = State.Hoot; timer = hootTime; Tell(); Sfx.Play("monkeyking_hoot", pos, 1f); }
        public override bool Attacking => state == State.Drop || state == State.Bound;
        public override int ContactDamage => Attacking ? contactDamage : 0;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            floorY = pos.y;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;      // (the test bot walks an empty hall)
            state = State.Idle; timer = 1.5f;
            LayBough();
        }

        /// <summary>A bough from wall to wall under the ceiling, where his hands take hold when he hangs (only a
        /// picture: nothing stands on it).</summary>
        void LayBough()
        {
            var g = World.Grid;
            int fy = Mathf.FloorToInt(floorY + 0.5f), cx = Mathf.FloorToInt(pos.x);
            int lx = cx, rx = cx;
            while (lx > 1 && !g.IsSolid(lx - 1, fy)) lx--;
            while (rx < g.Width - 2 && !g.IsSolid(rx + 1, fy)) rx++;
            float top = HangHeight() + hangDrop;
            for (float x = lx + 4f; x < rx + 1f + 4f; x += 8f)
                World.SpawnById(boughId, new Vector2(x, top + 0.875f));    // its wood (14 px under the picture's top) along the line his hands hold
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt, !UpHigh && state != State.Drop)) return;      // busy answering a stomp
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
                        if (Mathf.Abs(dx) > keepAway) target = facing * walkSpeed;
                    }
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        switch (NextMove(0, 0, 1, 2, 3))
                        {
                            case 0: case 1: DiveNow(); break;
                            case 2: FruitNow(); break;
                            case 3:
                                if (CountAlive<Monkey>() >= troopMax) goto default;
                                HootNow(); break;
                            default: BoundsNow(); break;
                        }
                    }
                    break;
                case State.Crouch:
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (World.Frame % 5 == 0) Fx.Dust(pos, 1);
                    if (timer <= 0f)
                    {
                        // up into the canopy: as high as the ceiling lets him hang
                        state = State.Rise; timer = riseTime;
                        hangY = HangHeight();
                        grounded = false;
                        Fx.Dust(pos, 8);
                        Sfx.Play("thud", pos, 0.7f, 1.4f);
                        Sfx.Play("monkeyking_screech", pos, 0.8f, 1.1f);
                    }
                    break;
                case State.Rise:
                    physics = false;
                    {
                        float k = 1f - Mathf.Clamp01(timer / riseTime);
                        float startY = floorY;
                        pos.y = Mathf.Lerp(startY, hangY, 1f - (1f - k) * (1f - k));
                        if (p != null) pos.x = Mathf.MoveTowards(pos.x, ClampX(p.pos.x), swingSpeed * 0.5f * dt);
                        if (timer <= 0f)
                        {
                            pos.y = hangY;
                            if (after == After.Dive)
                            {
                                // takes hold: the spot under the player is where he will come down
                                state = State.Hang; timer = hangTime;
                                markX = ClampX(p != null ? p.pos.x : pos.x);
                            }
                            else { state = State.Barrage; fruitsLeft = HealthFraction < 0.5f ? fruitsLow : fruits; throwT = 0.25f; }
                            Fx.Debris(new Vector2(pos.x, hangY + hangDrop), Leaf, 6);
                        }
                    }
                    break;
                case State.Hang:
                    physics = false;
                    // goes hand over hand to over the mark, then waits there; leaves fall on it
                    pos.x = Mathf.MoveTowards(pos.x, markX, hangSpeed * dt);
                    if (Mathf.Abs(pos.x - markX) > 0.01f) timer = hangTime;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (World.Frame % 3 == 0) Fx.Debris(new Vector2(markX + Random.Range(-0.9f, 0.9f), floorY + Random.Range(0.4f, 3.5f)), Leaf, 1);
                    if (World.Frame % 5 == 0) Fx.Dust(new Vector2(markX, floorY + 0.1f), 1);
                    if (timer <= 0f) StartDrop();
                    break;
                case State.Barrage:
                    physics = false;
                    // follows the player (slower than they run) and hurls fruit down at them
                    if (p != null)
                    {
                        facing = p.pos.x >= pos.x ? 1 : -1;
                        pos.x = Mathf.MoveTowards(pos.x, ClampX(p.pos.x), barrageSwing * dt);
                    }
                    throwT -= dt;
                    if (fruitsLeft > 0 && throwT <= 0f)
                    {
                        ThrowFruit(p);
                        fruitsLeft--; throwT = fruitGap;
                        if (fruitsLeft == 0) timer = 0.35f + hangTime;          // then he lets go where he is
                    }
                    if (fruitsLeft == 0)
                    {
                        markX = pos.x;
                        if (timer < hangTime && World.Frame % 3 == 0) Fx.Debris(new Vector2(markX + Random.Range(-0.9f, 0.9f), floorY + Random.Range(0.4f, 3.5f)), Leaf, 1);
                        if (timer <= 0f) { divesLeft = 0; StartDrop(); }
                    }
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
                            Fx.Shake(0.7f); Fx.Dust(pos, 18);
                            Fx.Debris(new Vector2(pos.x - size.x * 0.4f, pos.y + 0.2f), Leaf, 8);
                            Fx.Debris(new Vector2(pos.x + size.x * 0.4f, pos.y + 0.2f), new Color(0.5f, 0.42f, 0.34f), 8);
                            Sfx.Play("monkeyking_slam", pos, 1f);
                            if (after == After.Barrage) { state = State.Land; timer = landPause; }
                            else if (--divesLeft > 0 && p != null) StartCrouch(After.Dive, 0.4f);
                            else { state = State.Dazed; timer = dazedTime; }
                        }
                    }
                    break;
                case State.Dazed:
                    if (World.Frame % 14 == 0) Fx.Text(new Vector2(pos.x + Random.Range(-0.6f, 0.6f), pos.y + size.y + 0.3f), "*", new Color(1f, 0.95f, 0.5f), 0.4f);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.Land:
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.BoundTell:
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f && grounded)
                    {
                        // springs at where the player stands now
                        state = State.Bound; falling = false;
                        markX = ClampX(p != null ? p.pos.x : pos.x);
                        vel = Lob(pos, new Vector2(markX, floorY), gravity, boundFlight);
                        grounded = false;
                        Fx.Dust(pos, 6);
                        Sfx.Play("thud", pos, 0.6f, 1.5f);
                    }
                    break;
                case State.Bound:
                    if (vel.y < 0f) falling = true;
                    break;
                case State.Hoot:
                    if (timer <= 0f)
                    {
                        if (p != null) CallTroop(p);
                        state = State.Idle; timer = Rest(idleTime);
                    }
                    break;
            }
            if (!physics) return;
            if (state != State.Bound) vel.x = Mathf.MoveTowards(vel.x, target, 20f * dt);
            var body = StepPhysics(dt, gravity);
            if (state == State.Bound && falling && (body.landed || grounded))
            {
                vel.x = 0f; floorY = pos.y;
                Fx.Dust(pos, 10); Fx.Shake(0.3f);
                Sfx.Play("thud", pos, 0.9f, 0.9f);
                if (--boundsLeft > 0) StartBound();
                else { state = State.Land; timer = landPause; }
            }
        }

        protected override void OnLandedDuringCounter()
        {
            if (state == State.Bound) { state = State.Land; timer = landPause; vel.x = 0f; }
        }

        void StartCrouch(After then, float tell)
        {
            after = then;
            state = State.Crouch; timer = tell; Tell();
        }

        void StartBound()
        {
            state = State.BoundTell; timer = boundPause;
            if (boundsLeft == bounds) { Tell(); Sfx.Play("monkeyking_screech", pos, 0.9f, 1.25f); }
        }

        void StartDrop()
        {
            state = State.Drop; timer = 0f;
            pos.x = markX; vel = new Vector2(0f, -dropSpeed);
            Sfx.Play("thud", pos, 0.6f, 1.6f);
        }

        /// <summary>How high he hangs: his tail on the ceiling over him, or a set height under open sky.</summary>
        float HangHeight()
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(pos.x);
            for (int y = Mathf.FloorToInt(floorY + size.y); y < Mathf.FloorToInt(floorY) + 14 && y < g.Height; y++)
                if (g.IsSolid(cx, y)) return Mathf.Max(floorY + size.y, y - hangDrop);
            return floorY + hangHeightOpen;
        }

        /// <summary>Where his middle can be: clear of the walls of the hall.</summary>
        float ClampX(float x)
        {
            var g = World.Grid;
            int fy = Mathf.FloorToInt(floorY + 0.5f), cx = Mathf.Clamp(Mathf.FloorToInt(pos.x), 1, g.Width - 2);
            int lx = cx, rx = cx;
            while (lx > 1 && !g.IsSolid(lx - 1, fy)) lx--;
            while (rx < g.Width - 2 && !g.IsSolid(rx + 1, fy)) rx++;
            return Mathf.Clamp(x, lx + size.x * 0.5f + 0.05f, rx + 1f - size.x * 0.5f - 0.05f);
        }

        float FloorAt(float x)
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(floorY + 0.5f);
            while (y > 0 && !g.IsSolid(cx, y - 1)) y--;
            return y;
        }

        /// <summary>A big fruit hurled down at where the player stands now.</summary>
        void ThrowFruit(PlayerController p)
        {
            float x = p != null ? p.pos.x : pos.x;
            var g = World.Grid;
            x = Mathf.Clamp(x, 1.5f, g.Width - 1.5f);
            var from = new Vector2(pos.x + facing * 0.5f, pos.y + 0.8f);
            var s = World.SpawnById(fruitId, from) as BossShot;
            if (s == null) return;
            s.owner = this;
            s.vel = Lob(from, new Vector2(x, FloorAt(x) + 0.2f), s.fall > 0f ? s.fall : 30f, fruitFlight);
            Sfx.Play("throw", pos, 0.9f, 0.8f);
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
                Fx.Debris(new Vector2(spot.x + 0.5f, y + 0.5f), Leaf, 5);
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 10) return;
            // moving along: walking on all fours (6, 7) or hand over hand along the bough (8, 9)
            bool moving = Mathf.Abs(pos.x - lastX) > 0.002f;
            lastX = pos.x;
            if (moving) stepT += Time.deltaTime;
            bool stepA = Mathf.Repeat(stepT * 7f, 2f) < 1f;
            int f;
            switch (state)
            {
                case State.Crouch: case State.BoundTell: case State.Land: f = 0; break;
                case State.Rise: case State.Bound: f = 1; break;
                case State.Hang: case State.Barrage: f = moving ? (stepA ? 8 : 9) : 2; break;
                case State.Drop: f = 3; break;
                case State.Dazed: f = 4; break;
                case State.Hoot: f = 5; break;
                default: f = moving && grounded ? (stepA ? 6 : 7) : 0; break;
            }
            sr.sprite = frames[f];
            // a sway while he hangs still
            float sway = (state == State.Hang || state == State.Barrage) && !moving ? Mathf.Sin(Time.time * 6f) * 0.06f : 0f;
            if (Countering) return;
            sr.transform.localPosition = new Vector3(sway, 0f, 0f);
        }
    }
}

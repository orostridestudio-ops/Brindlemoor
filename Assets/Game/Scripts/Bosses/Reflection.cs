using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Mirrormere's late boss: the Reflection, a dark copy of the player that stepped out of the lake. It fights
    /// the way the player does, in a bare hall with a floor and nothing else (both sides of the mirror alike).
    /// Every move is told by a "!" over its head, as every boss and creature tells theirs (nothing is drawn on the
    /// floor or in the air to show where a blow will land).
    /// In the world above (its first half):
    ///  - slash: it runs in, "!" as it draws its blade back (0.4 s), then cuts 2.1 cells ahead: 1 harm - step back;
    ///  - bomb: "!", it holds a lit bomb up (0.4 s), then lobs that bomb - the one in its hand - at the player (2 s
    ///    fuse): run from the blast;
    ///  - sling: "!" and it takes aim (0.5 s: it follows the player for most of that, then holds still), then a
    ///    stone flies: 1 harm - jump or step aside; then it aims again ("!", quicker) and shoots a second. It keeps
    ///    its distance for it: whenever the player comes within 4.5 cells it leaps back 5 (over the player when a wall
    ///    is behind it) - as often as they close in - and its aim and shots keep their time meanwhile: a stone can
    ///    fly from the air;
    ///  - leap: "!", then it leaps onto where the player stood: 1 harm to whoever is still there - three leaps
    ///    running, each "!" and aimed at where the player is then.
    /// At half its strength it breaks the mirror: "!", cracks of light run out along the floor both ways (0.8 s), then
    /// the floor shatters - glass flies up in the hall and rains down in the world below - and it and the player fall
    /// through, tumbling over, and land upside down at the same places in the world below (the player is held still
    /// for it, and it can't be hurt while it falls); the cracks close behind them. There it stays and fights with
    /// other moves (the hall's way out is down there too):
    ///  - dash cut: "!", it crouches (0.5 s), then dashes 7 cells along the floor blade first: 1 harm - jump over it;
    ///  - drop: "!", it throws a rope up to the roof, climbs 4 cells up it (no higher: the player must see it) and
    ///    swings along over the player; "!" again as it stops and hangs, and two shadows of it hang beside it, one
    ///    either side; one after the other each shows a "!", marks where the player stands then and dives at that
    ///    spot blade first, cutting either side of it as it lands (1 harm) - dash through it, or be gone from the
    ///    spot; then it cuts the rope and drops last, straight down (1 harm). Where it lands, "!" and two more
    ///    shadows spring out of it, blades levelled, and run along the floor both ways to the walls (1 harm) - jump
    ///    them or dash through;
    ///  - hammer: "!", the hammer of the old signs over its shoulder, it leaps straight up; at the top of the leap
    ///    "!" again - where the player stands then is where it comes down - and it dives at that spot fast, bringing
    ///    the hammer down as it lands: 2 harm either side of it, and a wave of shadow runs out along the floor both
    ///    ways (1 harm) - be off the spot once it marks it (or dash through), then jump the waves;
    ///  - sling volley: four stones, one after another, each aimed ("!") at where the player is - jump each (it leaps
    ///    back from a player in close here too).
    /// In both worlds it dashes away from a blow, as the player can: when the player swings at it or throws something
    /// at it while it stands waiting between moves, it dashes 3 cells, untouchable for the dash, then waits 3 s
    /// (2 s in the world below) before it can again. Never in the rest after one of its moves: that opening holds.
    /// Stomped a third time in a row, it answers with a cut straight up ("!"): 1 harm, and the player is thrown off.
    /// It never hurts by touch.
    /// </summary>
    public class Reflection : Boss
    {
        [Tooltip("Pictures of its body alone: standing, in the air, the slash, the sling, the throw (what it holds is drawn over them on its own: the blade, the sling, the bomb).")] public Sprite[] frames;
        [Tooltip("What it holds, each drawn over the body on its own as the player's things are: the blade and the sling (pictures the size of the slash and the sling pictures, hung the same: laid right over them), and the bomb (the bomb's own picture, the one it throws).")]
        public Sprite bladeSprite, slingSprite, heldBombSprite;
        [Tooltip("Where the held bomb sits from its feet, facing right (cells).")] public Vector2 heldBombAt = new Vector2(0.75f, 0.75f);
        [Tooltip("Its run, as the player's: four pictures.")] public Sprite[] runFrames;
        [Tooltip("Run pictures a second at full speed (the player's run: 12).")] public float runFps = 12f;
        public string stoneId = "reflectionstone";
        public string bombId = "bomb";
        public Material beamMaterial;
        public float runSpeed = 5.2f;
        [Header("Slash")]
        public float slashReach = 2.1f, slashWindup = 0.4f, slashTime = 0.16f, slashRecover = 0.5f;
        [Header("Bomb")]
        public float bombFuse = 2f, bombFlight = 1.1f, bombHold = 0.4f;
        [Header("Sling")]
        public float aimTime = 0.5f, aimLock = 0.15f, stoneSpeed = 15f;
        [Tooltip("Stones in one go (above), in the volley below, and the aim before each after the first.")]
        public int slingShots = 2, slingShotsBelow = 4;
        public float reAimTime = 0.35f;
        [Header("Leap")]
        public float markTime = 0.75f, leapTime = 0.75f, landHalfWidth = 1.1f;
        [Tooltip("Leaps running, and the \"!\" before each after the first.")] public int leaps = 3;
        public float reMarkTime = 0.4f;
        [Header("Turning the hall over")]
        public float flipTime = 0.8f;
        [Tooltip("Seconds the two of them fall through the broken mirror, from standing above to standing below.")] public float fallTime = 0.55f;
        [Tooltip("How far the cracks run out along the floor each way (cells).")] public float crackReach = 10f;
        [Header("Dodge (both worlds)")]
        public float dodgeSpeed = 15f, dodgeTime = 0.2f, dodgeCooldown = 3f, dodgeCooldownBelow = 2f;
        [Header("Dash cut (below)")]
        public float dashWindup = 0.5f, dashSpeed = 16f, dashLength = 7f;
        [Header("Drop (below)")]
        public float ropeTime = 0.3f, climbSpeed = 12f, roofSpeed = 9f, roofChase = 1.2f, hangTime = 0.6f, dropSpeed = 22f;
        [Tooltip("How high it hangs over its floor at most (cells): kept in sight of a player standing there.")] public float hangHeight = 4f;
        [Tooltip("How far either side of it its two shadows hang, and the time between one drop and the next.")]
        public float shadowSpread = 2.6f, shadowEvery = 0.45f;
        [Tooltip("A shadow's \"!\" comes this long before it dives (where the player is when it shows is where it dives), its speed, and the cut either side of where it lands.")]
        public float diveTell = 0.4f, diveSpeed = 17f, diveCut = 1.2f;
        [Tooltip("Landing from its drop: the \"!\" before the two shadows run out both ways, and their speed.")]
        public float thrustTell = 0.4f, thrustSpeed = 13f;
        [Header("Keeping its distance for the sling")]
        [Tooltip("With the sling up, the player closer than this (cells) - at any moment of the volley - and it leaps back ...")] public float keepAway = 4.5f;
        [Tooltip("... this far (over the player with a wall behind it), taking this long in the air. Its aim and its shots keep their time through the leap: a stone can fly from the air.")]
        public float backOff = 5f;
        public float backLeapTime = 0.5f;
        [Header("Hammer (below)")]
        [Tooltip("The hammer of the old signs as it is held (the player's own picture of it).")] public Sprite hammerSprite;
        public float hammerMark = 0.6f;
        [Tooltip("How high it leaps before it marks the player (cells; less under a low roof).")] public float hammerRise = 4f;
        [Tooltip("At the top of the leap it hangs this long (\"!\", the spot set), then dives at it this fast.")] public float hammerHold = 0.2f, hammerDive = 22f;
        [Tooltip("Its blow reaches this far either side of where it lands.")] public float hammerCut = 1.3f;
        [Tooltip("The waves of shadow run out from the blow this fast.")] public float hammerWave = 10f;
        public int hammerDamage = 2;

        enum State { Idle, Run, SlashWindup, Slash, HoldBomb, Throw, Aim, Shoot, Mark, Leap, FlipUp, FlipFall, Recover, Dodge,
            DashWindup, Dash, RopeUp, Climb, RoofRun, Hang, Drop, HammerMark, HammerLeap, HammerTop, HammerDive, HammerSlam }
        State state;
        float t;
        int flipsDone;
        Vector2 aimAt, markAt;
        bool slashHit;
        float chaseFor;
        float dodgeCd;
        int dashDir;
        float dashFrom;
        float roofY, roofTop, ropeX;
        int shotsLeft, leapsLeft;
        /// <summary>In a leap back from the player with the sling up (the aim and the shots go on meanwhile).</summary>
        bool hopping; float hopAge;
        /// <summary>Times it backed off from the player to shoot (tests).</summary>
        [System.NonSerialized] public int backedOff;
        BeamVisual rope;
        SpriteRenderer hammer, held;
        float hammerAngle;
        /// <summary>One of the two shadows of it that hang beside it under the roof and drop before it.</summary>
        /// <summary>A shadow of it: one that dives from under the roof at where the player was (dive), or one that runs out
        /// along the floor to a wall where it landed (thrust, dir: which way).</summary>
        class Shadow { public SpriteRenderer r, blade; public Vector2 pos, target, vel; public float wait, floorY, alpha; public bool falling, landed, hit, warned, thrust; public int dir; }
        readonly List<Shadow> shadows = new List<Shadow>();
        readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
        readonly List<float> ghostLife = new List<float>();
        float ghostT;
        // falling through the broken mirror: its own pose (as the player's, PlayerController.mirrorPosed), the way both
        // tip over, where the cracks start and how far out they have run (0..1)
        bool posed, poseFlip, wasPosed;
        float poseSpin;
        Vector3 poseOffset;
        int tumble = 1;
        float crackX, crackFeet, crackK;
        readonly List<BeamVisual> cracks = new List<BeamVisual>();
        readonly List<Vector2> crackPts = new List<Vector2>();      // per world (above, below) per side: a zigzag of points out from crackX

        /// <summary>Tests: it does nothing of itself, only what MoveNow tells it (it still turns the hall over).</summary>
        [System.NonSerialized] public bool holdMoves;
        /// <summary>Tests: it dodges even while holdMoves keeps it from moving of itself.</summary>
        [System.NonSerialized] public bool testDodge;
        public bool Ready => state == State.Idle && grounded;
        public bool Recovering => state == State.Recover || state == State.Idle;
        /// <summary>In the rest right after one of its moves (it never dodges then).</summary>
        public bool AfterMove => state == State.Recover;
        public bool SlashWarning => state == State.SlashWindup;
        public bool Slashing => state == State.Slash;
        public bool Aiming => state == State.Aim;
        public bool AimLocked => state == State.Aim && t <= aimLock;
        public bool Marking => state == State.Mark;
        public bool Leaping => state == State.Leap;
        public bool Flipping => state == State.FlipUp || state == State.FlipFall;
        /// <summary>Falling through the broken mirror (0 standing above .. 1 standing below), or -1.</summary>
        public float FallProgress => state == State.FlipFall ? FallE : -1f;
        float FallE { get { float u = 1f - Mathf.Clamp01(t / fallTime); return u * u; } }
        public bool HoldingBomb => state == State.HoldBomb;
        public bool Dodging => state == State.Dodge;
        public bool DashWarning => state == State.DashWindup;
        public bool Dashing => state == State.Dash;
        public bool OnRope => state == State.RopeUp || state == State.Climb || state == State.RoofRun;
        public bool Hanging => state == State.Hang;
        public bool Dropping => state == State.Drop;
        public bool HammerWarning => state == State.HammerMark;
        public bool HammerLeaping => state == State.HammerLeap;
        /// <summary>At the top of its hammer leap ("!") or diving: where it comes down is set.</summary>
        public bool HammerLocked => state == State.HammerTop || state == State.HammerDive;
        public bool HammerDiving => state == State.HammerDive;
        public bool HammerDown => state == State.HammerSlam;
        /// <summary>Its shadows under the roof: still hanging, and how many have dropped so far.</summary>
        public int ShadowsHanging { get { int n = 0; foreach (var sh in shadows) if (!sh.thrust && sh.r != null && sh.r.enabled && !sh.falling) n++; return n; } }
        public int ShadowsDropped { get { int n = 0; foreach (var sh in shadows) if (!sh.thrust && sh.falling) n++; return n; } }
        /// <summary>The two shadows that run out along the floor where it landed: how many are out (showing or running).</summary>
        public int ThrustShadows { get { int n = 0; foreach (var sh in shadows) if (sh.thrust && sh.r != null && sh.r.enabled && !sh.landed) n++; return n; } }
        /// <summary>A diving shadow: where it marked the player (its target), or (-1, -1) when it has not yet.</summary>
        public Vector2 ShadowTarget(int i) => i >= 0 && i < shadows.Count && shadows[i].warned ? shadows[i].target : new Vector2(-1f, -1f);
        public Vector2 ShadowPos(int i) => i >= 0 && i < shadows.Count ? shadows[i].pos : new Vector2(-1f, -1f);
        public int ShadowCount => shadows.Count;
        public bool ShadowIsThrust(int i) => i >= 0 && i < shadows.Count && shadows[i].thrust;
        public bool ShadowShown(int i) => i >= 0 && i < shadows.Count && shadows[i].r != null && shadows[i].r.enabled && !shadows[i].landed;
        public bool BackingOff => hopping;
        /// <summary>Where each shadow hangs (x), for the tests.</summary>
        public float ShadowX(int i) => i >= 0 && i < shadows.Count ? shadows[i].pos.x : -1f;
        public bool ShadowFalling(int i) => i >= 0 && i < shadows.Count && shadows[i].falling;
        public Vector2 AimAt => aimAt;
        public Vector2 MarkAt => markAt;
        public int FlipsDone => flipsDone;
        /// <summary>It fights in the world below now (after turning the hall over).</summary>
        public bool Below => flipsDone > 0;
        public override bool Attacking => false;
        protected override bool CanCrossMirror => false;
        static readonly Color GhostColor = new Color(0.55f, 0.45f, 0.9f);
        static readonly Color ShadowWaveC = new Color(0.4f, 0.3f, 0.75f);

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;
            state = State.Idle; t = 1.4f; hopping = false;
            rope = BeamVisual.Create(this, beamMaterial);
            if (hammer == null && hammerSprite != null && sr != null)
            {
                var go = new GameObject("NnarbHammer");
                go.transform.SetParent(transform, false);
                hammer = go.AddComponent<SpriteRenderer>();
                hammer.sprite = hammerSprite;
                hammer.sharedMaterial = sr.sharedMaterial;
                hammer.sortingLayerID = sr.sortingLayerID; hammer.sortingOrder = sr.sortingOrder + 1;
                hammer.color = new Color(0.62f, 0.55f, 0.95f);      // (its own colours, as everything of it is)
            }
            if (hammer != null) hammer.enabled = false;
            if (held == null && sr != null)
            {
                // laid over the body: a child of its picture, so it leans, turns and tumbles with it
                var go = new GameObject("Held");
                go.transform.SetParent(sr.transform, false);
                held = go.AddComponent<SpriteRenderer>();
                held.sharedMaterial = sr.sharedMaterial;
                held.sortingLayerID = sr.sortingLayerID; held.sortingOrder = sr.sortingOrder + 1;
            }
            if (held != null) held.enabled = false;
        }

        Rect SlashRect => facing > 0
            ? new Rect(pos.x, pos.y + 0.05f, slashReach, 1.3f)
            : new Rect(pos.x - slashReach, pos.y + 0.05f, slashReach, 1.3f);

        /// <summary>The body and the blade held out ahead of it as it dashes.</summary>
        Rect DashRect => new Rect(pos.x - size.x * 0.5f + (facing > 0 ? 0f : -0.6f), pos.y + 0.05f, size.x + 0.6f, 0.95f);

        Vector2 Hand => new Vector2(pos.x + facing * 0.45f, pos.y + 1.05f);

        public override bool TakeDamage(in DamageInfo d)
        {
            // dashing it is out of reach, as the player is; falling through the mirror it is not quite in the hall
            if (state == State.Dodge || state == State.FlipFall) return false;
            return base.TakeDamage(d);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt)) return;
            var p = Target;
            t -= dt;
            dodgeCd -= dt;
            // the hall turns over once, at half its strength (not mid-air, not on the roof)
            if (flipsDone == 0 && HealthFraction <= 0.5f && grounded && (state == State.Idle || state == State.Run || state == State.Recover) && p != null)
            {
                flipsDone++;
                state = State.FlipUp; t = flipTime;
                Tell();
                Sfx.Play("beam_charge", pos, 1f, 0.6f);
                StartCracks();
            }
            if (p != null && (state == State.Idle || state == State.Run) && grounded && dodgeCd <= 0f && (!holdMoves || testDodge) && Threatened(p))
                StartDodge(p);
            bool ownPhysics = false;
            switch (state)
            {
                case State.Idle:
                    vel.x = 0f;
                    Face(p);
                    if (t <= 0f && p != null && grounded && !holdMoves) Choose(p);
                    break;
                case State.Run:
                    Face(p);
                    chaseFor -= dt;
                    vel.x = facing * runSpeed;
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) < slashReach - 0.3f && Mathf.Abs(p.pos.y - pos.y) < 1.5f)
                    {
                        state = State.SlashWindup; t = slashWindup; vel.x = 0f;
                        Tell();
                        Sfx.Play("whip", pos, 0.5f, 0.6f);
                    }
                    else if (chaseFor <= 0f) { state = State.Idle; t = Rest(0.6f); }
                    break;
                case State.SlashWindup:
                    vel.x = 0f;
                    if (t <= 0f) { state = State.Slash; t = slashTime; slashHit = false; Sfx.Play("whip", pos, 0.9f, 0.8f); }
                    break;
                case State.Slash:
                    vel.x = 0f;
                    if (!slashHit && p != null && !p.DashSafe && p.Bounds.Overlaps(SlashRect))
                    {
                        slashHit = true;
                        p.TakeDamage(new DamageInfo(1, DamageType.Whip, this, new Vector2(facing * 5f, 4f), "Nnarb's blade"));
                    }
                    if (t <= 0f) { state = State.Recover; t = Rest(slashRecover + 0.6f); }
                    break;
                case State.HoldBomb:
                    vel.x = 0f;
                    Face(p);
                    if (t <= 0f && p != null) ThrowBomb(p);
                    break;
                case State.Throw:
                    vel.x = 0f;
                    if (t <= 0f) { state = State.Recover; t = Rest(1.1f); }
                    break;
                case State.Aim:
                    if (!hopping) vel.x = 0f;
                    KeepAway(p);
                    if (p != null && t > aimLock) { aimAt = p.Center; Face(p); }
                    if (t <= 0f)
                    {
                        Vector2 d = aimAt - Hand;
                        if (d.sqrMagnitude < 0.01f) d = new Vector2(facing, 0f);
                        var s = FireShot(Hand, d.normalized * stoneSpeed, stoneId);
                        if (s != null) s.Last(2.5f);
                        Sfx.Play("throw", pos, 0.8f, 1.3f);
                        state = State.Shoot; t = 0.25f;
                    }
                    break;
                case State.Shoot:
                    if (!hopping) vel.x = 0f;
                    KeepAway(p);
                    if (t <= 0f)
                    {
                        // another stone: aimed afresh at where the player is now ("!" again, a quicker aim)
                        if (--shotsLeft > 0 && p != null) AimNow(p, reAimTime);
                        else { state = State.Recover; t = Rest(1.1f); }
                    }
                    break;
                case State.Mark:
                    vel.x = 0f;
                    if (t <= 0f)
                    {
                        state = State.Leap; t = 3f;
                        vel = Lob(pos, markAt, gravity, leapTime);
                        grounded = false;
                        Sfx.Play("jump", pos, 0.9f, 0.7f);
                    }
                    break;
                case State.Leap:
                    break;
                case State.FlipUp:
                {
                    vel.x = 0f;
                    float k = 1f - Mathf.Clamp01(t / flipTime);
                    crackK = 1f - (1f - k) * (1f - k);
                    if (Random.value < 0.5f) Fx.Sparks(Center + Random.insideUnitCircle, new Color(0.75f, 0.8f, 1f), 1, 1.5f);
                    if (Random.value < 0.4f) Fx.Sparks(new Vector2(crackX + (Random.value < 0.5f ? -1f : 1f) * crackK * crackReach, crackFeet), new Color(0.85f, 0.95f, 1f), 1, 1.5f);
                    if (t <= 0f)
                    {
                        state = State.FlipFall; t = fallTime;
                        tumble = facing;
                        if (p != null) p.HoldStill(fallTime + 0.1f);
                        Shatter();
                    }
                    break;
                }
                case State.FlipFall:
                    vel.x = 0f;
                    Fall(p);
                    if (t <= 0f)
                    {
                        TurnHallOver(p);
                        EndFall(p);
                        LandGlints(pos);
                        state = State.Recover; t = 1.2f;
                    }
                    break;
                case State.Recover:
                    if (!hopping) vel.x = 0f;
                    if (crackK > 0f) crackK = Mathf.Max(0f, crackK - dt / 0.6f);      // the cracks close up behind them
                    if (t <= 0f) { state = State.Idle; t = Rest(0.5f); }
                    break;
                case State.Dodge:
                    vel.x = dashDir * dodgeSpeed;
                    Ghosts(dt);
                    if (t <= 0f) { vel.x = 0f; state = State.Idle; t = Mathf.Max(t, Rest(0.35f)); }
                    break;

                // ---- the world below
                case State.DashWindup:
                    vel.x = 0f;
                    if (t <= 0f)
                    {
                        state = State.Dash; t = dashLength / dashSpeed + 0.05f; slashHit = false; dashFrom = pos.x;
                        Sfx.Play("whip", pos, 1f, 0.6f);
                    }
                    break;
                case State.Dash:
                {
                    vel.x = dashDir * dashSpeed;
                    Ghosts(dt);
                    if (!slashHit && p != null && !p.DashSafe && p.Bounds.Overlaps(DashRect))
                    {
                        slashHit = true;
                        p.TakeDamage(new DamageInfo(1, DamageType.Whip, this, new Vector2(dashDir * 6f, 5f), "Nnarb's dash"));
                    }
                    break;
                }
                case State.RopeUp:
                    vel = Vector2.zero; ownPhysics = true;
                    ShowRope(Mathf.Clamp01(1f - t / ropeTime));
                    if (t <= 0f) { state = State.Climb; Sfx.Play("rope_deploy", pos, 0.8f, 0.8f); }
                    break;
                case State.Climb:
                    vel = Vector2.zero; ownPhysics = true;
                    pos.y = Mathf.MoveTowards(pos.y, roofY, climbSpeed * dt);
                    ShowRope(1f);
                    if (pos.y >= roofY - 0.01f) { state = State.RoofRun; t = roofChase; }
                    break;
                case State.RoofRun:
                {
                    vel = Vector2.zero; ownPhysics = true;
                    float want = p != null ? Mathf.Clamp(p.pos.x, 1.6f, World.Grid.Width - 1.6f) : pos.x;
                    pos.x = Mathf.MoveTowards(pos.x, want, roofSpeed * dt);
                    ropeX = pos.x;
                    ShowRope(1f);
                    if (Mathf.Abs(want - pos.x) > 0.05f) facing = want > pos.x ? 1 : -1;
                    if (t <= 0f || (p != null && Mathf.Abs(want - pos.x) < 0.05f && t < roofChase - 0.3f))
                    {
                        // its two shadows hang beside it and drop first, one after the other; it drops last
                        state = State.Hang; t = hangTime + shadowEvery * 2f;
                        HangShadows();
                        Tell();
                        Sfx.Play("beam_charge", pos, 0.6f, 1.4f);
                    }
                    break;
                }
                case State.Hang:
                    vel = Vector2.zero; ownPhysics = true;
                    ShowRope(1f);
                    if (t <= 0f) { state = State.Drop; vel = new Vector2(0f, -dropSpeed); grounded = false; rope.Hide(); Sfx.Play("whip", pos, 1f, 0.5f); }
                    break;
                case State.Drop:
                    vel.x = 0f;
                    if (vel.y > -dropSpeed) vel.y = -dropSpeed;
                    break;
                case State.HammerMark:
                    vel.x = 0f;
                    hammerAngle = Mathf.MoveTowards(hammerAngle, 1f, dt / 0.25f);      // (up over its shoulder)
                    if (t <= 0f)
                    {
                        // straight up (not into the roof)
                        var g = World.Grid;
                        int cx = Mathf.FloorToInt(pos.x), y = Mathf.FloorToInt(pos.y + 0.5f);
                        while (y < g.Height - 1 && !g.IsSolid(cx, y + 1)) y++;
                        float rise = Mathf.Clamp(y + 1 - size.y - 0.2f - pos.y, 1f, hammerRise);
                        state = State.HammerLeap; t = 3f;
                        vel = new Vector2(0f, Mathf.Sqrt(2f * gravity * rise));
                        grounded = false;
                        Sfx.Play("jump", pos, 0.9f, 0.6f);
                    }
                    break;
                case State.HammerLeap:
                    vel.x = 0f;
                    if (vel.y <= 0f && p != null)
                    {
                        // the top: "!", and where the player stands now is where it comes down
                        state = State.HammerTop; t = hammerHold;
                        vel = Vector2.zero;
                        markAt = FloorUnder(p.pos);
                        Face(p);
                        Tell();
                        Sfx.Play("beam_charge", pos, 0.6f, 1.3f);
                    }
                    break;
                case State.HammerTop:
                    vel = Vector2.zero; ownPhysics = true;
                    if (t <= 0f) { state = State.HammerDive; Sfx.Play("whip", pos, 1f, 0.5f); }
                    break;
                case State.HammerDive:
                {
                    vel = Vector2.zero; ownPhysics = true;
                    Ghosts(dt);
                    Vector2 to = markAt - pos;
                    float step = hammerDive * dt;
                    if (to.magnitude <= step)
                    {
                        pos = markAt; grounded = true;
                        Fx.Dust(pos, 6);
                        Sfx.Play("land", pos, 0.9f, 0.6f);
                        state = State.HammerSlam; t = 0.1f; slashHit = false;
                        Sfx.Play("heavy_swing", pos, 0.9f, 0.6f);
                    }
                    else pos += to.normalized * step;
                    break;
                }
                case State.HammerSlam:
                    vel.x = 0f;
                    hammerAngle = Mathf.Clamp01(t / 0.1f) * 2f - 1f;      // (from up over the shoulder down in front: 1 .. -1)
                    if (t <= 0f)
                    {
                        hammerAngle = -1f;
                        // the blow either side of where it came down, and a wave of shadow out along the floor both ways
                        var reach = new Rect(pos.x - hammerCut, pos.y, hammerCut * 2f, 1.5f);
                        if (p != null && !p.DashSafe && p.Bounds.Overlaps(reach))
                            p.TakeDamage(new DamageInfo(hammerDamage, DamageType.Crush, this, new Vector2(Mathf.Sign(p.pos.x - pos.x + 0.01f) * 6f, 6f), "Nnarb's hammer"));
                        Shockwave(hammerWave, ShadowWaveC);
                        var at = new Vector2(pos.x + facing * 0.6f, pos.y);
                        Fx.Dust(at, 12);
                        Fx.Debris(at + Vector2.up * 0.2f, new Color(0.7f, 0.75f, 0.9f), 6);
                        Fx.Shake(0.5f);
                        Sfx.Play("crack", at, 1f, 0.7f);
                        state = State.Recover; t = Rest(1.3f);
                    }
                    break;
            }
            FadeGhosts(dt);
            TickShadows(dt, p);
            if (ownPhysics) { prevPos = pos; return; }
            var b = StepPhysics(dt, state == State.Drop ? 0f : gravity, state == State.Drop ? dropSpeed + 1f : 18f);
            if (state == State.Leap && (b.landed || (grounded && vel.y <= 0f)))
            {
                vel.x = 0f;
                Fx.Dust(pos, 8);
                Fx.Shake(0.3f);
                Sfx.Play("land", pos, 1f, 0.6f);
                if (p != null && !p.DashSafe && p.grounded && Mathf.Abs(p.pos.x - pos.x) < landHalfWidth && Mathf.Abs(p.pos.y - pos.y) < 1f)
                    p.TakeDamage(new DamageInfo(1, DamageType.Stomp, this, new Vector2(Mathf.Sign(p.pos.x - pos.x + 0.01f) * 5f, 5f), "Nnarb's landing"));
                // leaps running: "!" and off again at where the player is now
                if (--leapsLeft > 0 && p != null) { state = State.Mark; t = reMarkTime; markAt = FloorUnder(p.pos); Face(p); Tell(); }
                else { state = State.Recover; t = Rest(1f); }
            }
            else if (state == State.Drop)
            {
                // blade first onto whoever is under it on the way down
                if (!slashHit && p != null && !p.DashSafe && p.Bounds.Overlaps(new Rect(pos.x - 0.4f, pos.y - 0.3f, 0.8f, size.y + 0.3f)))
                {
                    slashHit = true;
                    p.TakeDamage(new DamageInfo(1, DamageType.Stomp, this, new Vector2(Mathf.Sign(p.pos.x - pos.x + 0.01f) * 5f, 5f), "Nnarb's drop"));
                }
                if (b.landed || grounded)
                {
                    Fx.Dust(pos, 10);
                    Fx.Shake(0.35f);
                    Sfx.Play("land", pos, 1f, 0.5f);
                    SpringThrusts();
                    state = State.Recover; t = Rest(1.1f) + thrustTell;
                }
            }
            else if (state == State.Dash)
            {
                if (b.hitLeft || b.hitRight || Mathf.Abs(pos.x - dashFrom) >= dashLength || t <= 0f)
                {
                    vel.x = 0f;
                    Fx.Dust(pos, 6);
                    state = State.Recover; t = Rest(1.1f);
                }
            }
            else if (state == State.Dodge && (b.hitLeft || b.hitRight)) { vel.x = 0f; state = State.Idle; t = Rest(0.35f); }
            if (hopping)
            {
                hopAge += dt;
                if (b.landed || (grounded && vel.y <= 0f && hopAge > 0.1f) || hopAge > 3f)
                {
                    hopping = false;
                    vel.x = 0f;
                    Fx.Dust(pos, 6);
                    Sfx.Play("land", pos, 0.8f, 0.8f);
                }
            }
        }

        /// <summary>What it holds now (null: empty hands), over the body as it is drawn.</summary>
        void ShowHeld(Sprite item)
        {
            if (held == null || sr == null) return;
            held.sprite = item;
            held.enabled = item != null && sr.enabled;
            if (!held.enabled) return;
            held.flipX = sr.flipX; held.flipY = sr.flipY;
            held.color = sr.color;
            // the blade and the sling are hung as the body is: right over it; the bomb sits at the hand
            Vector2 at = item == heldBombSprite ? heldBombAt : Vector2.zero;
            held.transform.localPosition = new Vector3(sr.flipX ? -at.x : at.x, sr.flipY ? -at.y : at.y, 0f);
        }

        /// <summary>Tests: what it holds as drawn now - "blade", "sling", "bomb" or "" (nothing).</summary>
        public string HeldNow => held == null || !held.enabled || held.sprite == null ? ""
            : held.sprite == bladeSprite ? "blade" : held.sprite == slingSprite ? "sling" : held.sprite == heldBombSprite ? "bomb" : "?";
        /// <summary>Tests: where what it holds is drawn (its picture's pivot, in the world).</summary>
        public Vector2 HeldAt => held != null ? (Vector2)held.transform.position : pos;
        /// <summary>Tests: the body picture drawn now (its index in frames, -1 for a step of its run).</summary>
        public int BodyFrame => sr == null || frames == null ? -1 : System.Array.IndexOf(frames, sr.sprite);

        void Face(PlayerController p)
        {
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
        }

        void Choose(PlayerController p)
        {
            Face(p);
            float dx = Mathf.Abs(p.pos.x - pos.x);
            if (Below) { Begin(4 + NextMove(0, 1, 2, 3), p); return; }
            // close in, it cuts more often; far off, it throws and shoots
            Begin(dx < 5f ? NextMove(0, 0, 1, 2, 3) : NextMove(0, 1, 2, 2, 3), p);
        }

        /// <summary>Tests: a move now - 0 run in and slash, 1 bomb, 2 sling (two stones), 3 leaps (three); below: 4 dash cut,
        /// 5 drop (with its shadows), 6 sling volley (four), 7 hammer.</summary>
        public void MoveNow(int k) { var p = Target; if (p != null) { Face(p); Begin(k, p); } }

        void Begin(int k, PlayerController p)
        {
            switch (k)
            {
                case 0:
                    state = State.Run; chaseFor = 2.2f;
                    break;
                case 1:     // the bomb: held up in its hand first (the picture with the bomb), thrown after
                    state = State.HoldBomb; t = bombHold;
                    Tell();
                    Sfx.Play("fuse", pos, 0.6f, 1f);
                    break;
                case 2:     // the sling: two stones above, a volley of four below - from a distance
                case 6:
                    shotsLeft = k == 6 ? slingShotsBelow : slingShots;
                    AimNow(p, aimTime);
                    KeepAway(p);
                    break;
                case 3:     // three leaps running
                    leapsLeft = leaps;
                    state = State.Mark; t = markTime;
                    markAt = FloorUnder(p.pos);
                    Tell();
                    break;
                case 7:     // the hammer: up, the spot marked at the top, a dive onto it and the blow
                {
                    facing = p.pos.x >= pos.x ? 1 : -1;
                    state = State.HammerMark; t = hammerMark; hammerAngle = 0f;
                    Tell();
                    Sfx.Play("heavy_swing", pos, 0.6f, 0.7f);
                    break;
                }
                case 4:     // dash cut
                    state = State.DashWindup; t = dashWindup;
                    dashDir = p.pos.x >= pos.x ? 1 : -1; facing = dashDir;
                    Tell();
                    Sfx.Play("whip", pos, 0.5f, 0.5f);
                    break;
                case 5:     // the rope, the roof, the drop
                {
                    var g = World.Grid;
                    int x = Mathf.FloorToInt(pos.x), y = Mathf.FloorToInt(pos.y + 0.5f);
                    while (y < g.Height - 1 && !g.IsSolid(x, y + 1)) y++;
                    roofTop = y + 1;
                    roofY = Mathf.Min(roofTop - size.y - 0.05f, pos.y + hangHeight);
                    ropeX = pos.x;
                    vel = Vector2.zero; grounded = false; slashHit = false;
                    state = State.RopeUp; t = ropeTime;
                    Tell();
                    Sfx.Play("throw", pos, 0.8f, 0.7f);
                    break;
                }
            }
        }

        /// <summary>With the sling up: the player in close and it on its feet - it leaps back (its aim runs on meanwhile).</summary>
        void KeepAway(PlayerController p)
        {
            if (p != null && !hopping && grounded && Mathf.Abs(p.pos.x - pos.x) < keepAway) BackOff(p);
        }

        void AimNow(PlayerController p, float aim)
        {
            Face(p);
            state = State.Aim; t = aim; aimAt = p.Center;
            Tell();
            Sfx.Play("beam_charge", pos, 0.5f, 1.6f);
        }

        /// <summary>Away from the player: a leap back; with a wall behind it, a leap over the player to the far side of them.</summary>
        void BackOff(PlayerController p)
        {
            backedOff++;
            int away = pos.x >= p.pos.x ? 1 : -1;
            float lo = 1.6f, hi = World.Grid.Width - 1.6f;
            float to = Room(away, backOff * 0.8f) ? pos.x + away * backOff : p.pos.x - away * backOff;
            var at = FloorUnder(new Vector2(Mathf.Clamp(to, lo, hi), pos.y + 0.5f));
            hopping = true; hopAge = 0f;
            vel = Lob(pos, at, gravity, backLeapTime);
            grounded = false;
            Sfx.Play("jump", pos, 0.9f, 0.9f);
        }

        /// <summary>The bomb it held goes: from where it was in its hand, and the hand is empty after.</summary>
        void ThrowBomb(PlayerController p)
        {
            state = State.Throw; t = 0.3f;
            // from where it is seen in its hand (the held bomb's picture and the thrown one are the same, hung the same)
            var from = held != null && held.enabled && held.sprite == heldBombSprite ? (Vector2)held.transform.position
                : new Vector2(pos.x + facing * heldBombAt.x, pos.y + heldBombAt.y);
            var bomb = World.SpawnById(bombId, from) as Bomb;
            if (bomb != null)
            {
                bomb.fuse = bombFuse;
                bomb.Light(this, 0f);
                // a high lob onto where the player stands, and it stays where it lands (no roll after the
                // player: the blast is where the bomb was seen to fall)
                bomb.vel = Lob(from, new Vector2(p.pos.x, p.pos.y + 0.3f), bomb.gravity, bombFlight);
                bomb.bounce = 0.05f; bomb.groundFriction = 80f;
                bomb.grounded = false;
            }
            Sfx.Play("throw", pos, 0.9f, 0.8f);
        }

        // ------------------------------------------------------------------ the dodge

        /// <summary>A blow coming: the player swinging at it close by, or something the player threw flying at it.</summary>
        bool Threatened(PlayerController p)
        {
            float dx = pos.x - p.pos.x;
            if (p.Swinging && Mathf.Abs(dx) < 2.6f && Mathf.Abs(p.pos.y - pos.y) < 1.5f && (dx > 0) == (p.facing > 0)) return true;
            foreach (var e in World.Entities)
                if (e is Item it && !it.Dead && it.dangerous && it.thrower == p && it.holder == null)
                {
                    float ix = pos.x - it.pos.x;
                    if (Mathf.Abs(ix) < 3f && Mathf.Abs(it.pos.y - Center.y) < 1.5f && (ix > 0) == (it.vel.x > 0) && Mathf.Abs(it.vel.x) > 2f) return true;
                }
            return false;
        }

        void StartDodge(PlayerController p)
        {
            int away = pos.x >= p.pos.x ? 1 : -1;
            // backed against a wall it dashes the other way, through the player, as the player would
            if (!Room(away, dodgeSpeed * dodgeTime)) away = -away;
            dashDir = away;
            state = State.Dodge; t = dodgeTime;
            dodgeCd = Below ? dodgeCooldownBelow : dodgeCooldown;
            ghostT = 0f;
            Sfx.Play("dash", pos, 0.8f, 0.8f);
        }

        bool Room(int side, float dist)
        {
            var g = World.Grid;
            int y = Mathf.FloorToInt(pos.y + 0.4f);
            for (float d = 0.5f; d <= dist; d += 0.5f)
                if (g.IsSolid(Mathf.FloorToInt(pos.x + side * d), y)) return false;
            return true;
        }

        void Ghosts(float dt)
        {
            ghostT -= dt;
            if (ghostT > 0f || sr == null || sr.sprite == null) return;
            ghostT = 0.035f;
            int slot = -1;
            for (int i = 0; i < ghosts.Count; i++) if (ghosts[i] != null && ghostLife[i] <= 0f) { slot = i; break; }
            if (slot < 0)
            {
                if (ghosts.Count >= 8) return;
                var go = new GameObject("ReflectionGhost");
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = sr.sharedMaterial;
                r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1;
                ghosts.Add(r); ghostLife.Add(0f);
                slot = ghosts.Count - 1;
            }
            var gr = ghosts[slot];
            gr.sprite = sr.sprite; gr.flipX = sr.flipX; gr.flipY = sr.flipY;
            gr.transform.position = sr.transform.position;
            gr.transform.rotation = sr.transform.rotation;
            gr.transform.localScale = sr.transform.lossyScale;
            gr.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.6f);
            gr.enabled = true;
            ghostLife[slot] = 0.18f;
        }

        void FadeGhosts(float dt)
        {
            for (int i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i] == null || ghostLife[i] <= 0f) continue;
                ghostLife[i] -= dt;
                if (ghostLife[i] <= 0f) ghosts[i].enabled = false;
                else ghosts[i].color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, 0.6f * ghostLife[i] / 0.18f);
            }
        }

        // ------------------------------------------------------------------ the world below

        /// <summary>The rope from its hand up to the roof ('k': how far it has flown, 0..1).</summary>
        void ShowRope(float k)
        {
            if (rope == null) return;
            float top = roofTop;
            var a = new Vector2(ropeX, pos.y + 0.9f);
            var b = new Vector2(ropeX, Mathf.Lerp(a.y, top, k));
            rope.Show(a, b, 0.08f, new Color(0.62f, 0.5f, 0.35f));
        }

        /// <summary>Its two shadows, one either side of it under the roof (both on the side with room, by a wall), each to
        /// drop in turn before it does.</summary>
        void HangShadows()
        {
            float lo = 1.6f, hi = World.Grid.Width - 1.6f;
            var xs = new List<float> { pos.x - shadowSpread, pos.x + shadowSpread };
            if (xs[0] < lo) xs[0] = pos.x + shadowSpread * 2f;
            if (xs[1] > hi) xs[1] = pos.x - shadowSpread * 2f;
            if (Random.value < 0.5f) xs.Reverse();      // (which goes first)
            for (int i = 0; i < 2; i++)
            {
                if (i >= shadows.Count)
                {
                    var go = new GameObject("NnarbShadow");
                    var r = go.AddComponent<SpriteRenderer>();
                    if (sr != null) { r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1; }
                    shadows.Add(new Shadow { r = r });
                }
                var sh = shadows[i];
                float x = Mathf.Clamp(xs[i], lo, hi);
                sh.pos = new Vector2(x, pos.y);
                sh.floorY = FloorUnder(new Vector2(x, pos.y)).y;
                sh.wait = hangTime + shadowEvery * i;
                sh.falling = sh.landed = sh.hit = sh.warned = sh.thrust = false; sh.alpha = 0f;
                sh.r.enabled = true;
                Fx.Sparks(sh.pos + new Vector2(0f, size.y * 0.5f), GhostColor, 6, 2f);
            }
        }

        /// <summary>Where it lands from its drop: "!" and two shadows spring out of it, blades levelled, to run along the
        /// floor both ways until each meets a wall.</summary>
        void SpringThrusts()
        {
            Tell();
            for (int i = 0; i < 2; i++)
            {
                Shadow sh = null;
                foreach (var s0 in shadows) if (s0.r != null && !s0.r.enabled) { sh = s0; break; }
                if (sh == null)
                {
                    var go = new GameObject("NnarbShadow");
                    var r = go.AddComponent<SpriteRenderer>();
                    if (sr != null) { r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1; }
                    sh = new Shadow { r = r };
                    shadows.Add(sh);
                }
                sh.thrust = true; sh.dir = i == 0 ? -1 : 1;
                sh.pos = pos; sh.floorY = pos.y;
                sh.wait = thrustTell;
                sh.falling = sh.landed = sh.hit = sh.warned = false; sh.alpha = 0f;
                sh.r.enabled = true;
            }
            Sfx.Play("beam_charge", pos, 0.6f, 1.2f);
        }

        /// <summary>
        /// The shadows. Under the roof: they show and hang; "!" over one, and where the player stands then is where it dives,
        /// blade first, cutting either side of it as it lands (1 harm), then it is gone. On the floor: they show where it
        /// landed and run out both ways along the floor, blades levelled (1 harm), until a wall - and are gone.
        /// </summary>
        void TickShadows(float dt, PlayerController p)
        {
            var g = World.Grid;
            foreach (var sh in shadows)
            {
                if (sh.r == null || !sh.r.enabled) continue;
                if (sh.landed)
                {
                    sh.alpha -= dt / 0.25f;
                    if (sh.alpha <= 0f) { sh.r.enabled = false; continue; }
                }
                else if (!sh.falling)
                {
                    sh.alpha = Mathf.Min(0.8f, sh.alpha + dt / 0.2f);
                    sh.wait -= dt;
                    if (!sh.thrust && !sh.warned && sh.wait <= diveTell && p != null)
                    {
                        // "!" over it: where the player stands now is where it will dive
                        sh.warned = true;
                        sh.target = FloorUnder(p.pos);
                        Fx.Text(new Vector2(sh.pos.x, sh.pos.y + size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
                    }
                    if (sh.wait <= 0f)
                    {
                        sh.falling = true;
                        if (sh.thrust) sh.vel = new Vector2(sh.dir * thrustSpeed, 0f);
                        else
                        {
                            if (!sh.warned) sh.target = new Vector2(sh.pos.x, sh.floorY);
                            sh.vel = (sh.target - sh.pos).normalized * diveSpeed;
                            sh.dir = sh.vel.x >= 0f ? 1 : -1;
                        }
                        Sfx.Play("whip", sh.pos, 0.8f, sh.thrust ? 0.7f : 0.6f);
                    }
                }
                else if (sh.thrust)
                {
                    sh.pos.x += sh.vel.x * dt;
                    var blade = new Rect(sh.pos.x - size.x * 0.5f + (sh.dir > 0 ? 0f : -0.6f), sh.pos.y + 0.05f, size.x + 0.6f, 0.95f);
                    if (!sh.hit && p != null && !p.DashSafe && p.Bounds.Overlaps(blade))
                    {
                        sh.hit = true;
                        p.TakeDamage(new DamageInfo(1, DamageType.Whip, this, new Vector2(sh.dir * 6f, 5f), "Nnarb's shadow"));
                    }
                    if (g.IsSolid(Mathf.FloorToInt(sh.pos.x + sh.dir * (size.x * 0.5f + 0.1f)), Mathf.FloorToInt(sh.pos.y + 0.4f)))
                    {
                        sh.landed = true; sh.alpha = Mathf.Min(sh.alpha, 0.6f);
                        Fx.Sparks(new Vector2(sh.pos.x + sh.dir * 0.4f, sh.pos.y + 0.6f), GhostColor, 6, 2.5f);
                        Sfx.Play("hit", sh.pos, 0.6f, 1.3f);
                    }
                }
                else
                {
                    // diving at the marked spot, blade first
                    Vector2 to = sh.target - sh.pos;
                    float step = diveSpeed * dt;
                    bool arrive = to.magnitude <= step;
                    sh.pos = arrive ? sh.target : sh.pos + sh.vel * dt;
                    if (!sh.hit && p != null && !p.DashSafe && p.Bounds.Overlaps(new Rect(sh.pos.x - 0.4f, sh.pos.y - 0.3f, 0.8f, size.y + 0.3f)))
                    {
                        sh.hit = true;
                        p.TakeDamage(new DamageInfo(1, DamageType.Stomp, this, new Vector2(Mathf.Sign(p.pos.x - sh.pos.x + 0.01f) * 5f, 5f), "Nnarb's shadow"));
                    }
                    if (arrive)
                    {
                        // down: its blade cuts either side of where it landed
                        sh.landed = true;
                        if (!sh.hit && p != null && !p.DashSafe && p.Bounds.Overlaps(new Rect(sh.pos.x - diveCut, sh.pos.y + 0.05f, diveCut * 2f, 1.3f)))
                        {
                            sh.hit = true;
                            p.TakeDamage(new DamageInfo(1, DamageType.Whip, this, new Vector2(Mathf.Sign(p.pos.x - sh.pos.x + 0.01f) * 5f, 4f), "Nnarb's shadow"));
                        }
                        Fx.Dust(sh.pos, 6); Fx.Shake(0.15f);
                        Fx.Sparks(new Vector2(sh.pos.x, sh.pos.y + 0.6f), GhostColor, 6, 3f);
                        Sfx.Play("whip", sh.pos, 0.8f, 0.9f);
                    }
                }
            }
        }

        void HideShadows() { foreach (var sh in shadows) { if (sh.r != null) sh.r.enabled = false; if (sh.blade != null) sh.blade.enabled = false; } }

        Vector2 FloorUnder(Vector2 at)
        {
            var g = World.Grid;
            int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(at.y + 0.1f);
            while (y > 1 && !g.IsSolid(x, y - 1)) y--;
            return new Vector2(Mathf.Clamp(at.x, 1.6f, g.Width - 1.6f), y);
        }

        /// <summary>Stomped again and again: it cuts straight up over its head - it hurts and throws the player off.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 11f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Whip, this, throwOff, "Nnarb's blade")))
                p.Shove(throwOff, 0.2f);
            Fx.Sparks(new Vector2(pos.x, pos.y + size.y + 0.3f), new Color(0.75f, 0.8f, 1f), 8, 2.5f);
            Fx.Shake(0.3f);
            Sfx.Play("whip", pos, 1f, 0.7f);
        }

        // ---------------------------------------------------------------- breaking the mirror

        const int CrackSegs = 16;
        const float CrackStep = 0.65f, BodyMid = 0.55f;

        /// <summary>The cracks' zigzags, out from under it both ways, through the floor cell it stands on - in the hall
        /// and in the world below (whose floor cell hangs just under the lake, seen turned over).</summary>
        void StartCracks()
        {
            crackX = pos.x; crackFeet = pos.y; crackK = 0f;
            crackPts.Clear();
            var m = World.Grid.mirror;
            int shift = m != null ? m.aLake - m.bLake : 0;
            for (int w = 0; w < 2; w++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float floor = crackFeet - 1f - w * shift;
                    for (int i = 0; i <= CrackSegs; i++)
                        crackPts.Add(new Vector2(crackX + side * i * CrackStep, floor + (i == 0 ? 0.5f : Random.Range(0.2f, 0.8f))));
                }
            while (cracks.Count < 4 * CrackSegs) { var c = BeamVisual.Create(this, beamMaterial); c.SetOrder(40); cracks.Add(c); }
        }

        void ShowCracks()
        {
            float reach = crackK * crackReach;
            var col = new Color(0.85f, 0.95f, 1f, 0.95f);
            for (int r = 0; r < 4; r++)
                for (int i = 0; i < CrackSegs; i++)
                {
                    var c = cracks.Count > r * CrackSegs + i ? cracks[r * CrackSegs + i] : null;
                    if (c == null) continue;
                    int k = r * (CrackSegs + 1) + i;
                    if (crackPts.Count <= k + 1 || (i + 1) * CrackStep > reach + 0.01f) { c.Hide(); continue; }
                    c.Show(crackPts[k], crackPts[k + 1], 0.07f, col);
                }
        }

        void HideCracks() { foreach (var c in cracks) if (c != null) c.Hide(); }

        /// <summary>The floor gives way where the cracks ran: glass thrown up in the hall, glass raining down in the
        /// world below (there, turned over, down is up in the simulation).</summary>
        void Shatter()
        {
            Fx.Shake(0.45f);
            Sfx.Play("crystal_split", pos, 1f, 0.5f);
            Sfx.Play("crystal_split", pos, 0.8f, 0.8f);
            var m = World.Grid.mirror;
            int shift = m != null ? m.aLake - m.bLake : 0;
            float reach = crackReach;
            for (float x = crackX - reach; x <= crackX + reach; x += 0.8f)
            {
                if (x < 1f || x > World.Grid.Width - 1f) continue;
                Fx.Glass(new Vector2(x, crackFeet), 2, 5f, 16f);
                if (m != null) Fx.Glass(new Vector2(x, crackFeet - shift), 2, 3f, -16f);
            }
        }

        /// <summary>
        /// Both of them through the broken mirror, as seen: the middle of each body goes from where it stood above, down
        /// through the floor line, to where it will stand below - tipping over the while (half a turn, the way it faced).
        /// Above the lake line the body is in the hall and drawn turned; at the line it is put in the world below - seen
        /// turned over from there, its picture turned the other way about, mirrored once (seen side on, mid-fall).
        /// </summary>
        void Fall(PlayerController p)
        {
            var m = World.Grid.mirror;
            if (m == null) return;
            float e = FallE;
            Pose(m, ref pos, ref prevPos, e, out posed, out poseSpin, out poseOffset, out poseFlip, null);
            if (p != null && !p.IsDead)
            {
                Vector2 pp = p.pos, pv = p.pos;
                Pose(m, ref pp, ref pv, e, out p.mirrorPosed, out p.mirrorSpin, out p.mirrorOffset, out p.mirrorFlip, p);
            }
        }

        void Pose(MirrorInfo m, ref Vector2 feet, ref Vector2 prev, float e, out bool on, out float spin, out Vector3 offset, out bool flip, PlayerController who)
        {
            int shift = m.aLake - m.bLake;
            bool below = m.InB(feet.y);
            float aFeet = below ? feet.y + shift : feet.y;
            float c0 = aFeet + BodyMid, c1 = m.Turn - (aFeet - shift) - BodyMid;       // its middle as seen: standing above, standing below
            float cy = Mathf.Lerp(c0, c1, e), turn = tumble * 180f * e;
            if (!below && cy <= m.aLake)
            {
                below = true;
                if (who != null) who.Teleport(new Vector2(feet.x, feet.y - shift));
                else { feet.y -= shift; vel = Vector2.zero; prev = feet; }
            }
            on = true;
            flip = below;
            if (!below)
            {
                spin = turn;
                var q = Quaternion.Euler(0f, 0f, spin);
                offset = new Vector3(0f, cy - aFeet, 0f) - q * new Vector3(0f, BodyMid, 0f);
            }
            else
            {
                spin = 180f - turn;      // seen turned over, this is the same tumble
                var q = Quaternion.Euler(0f, 0f, spin);
                offset = new Vector3(0f, (m.Turn - cy) - (aFeet - shift), 0f) - q * new Vector3(0f, BodyMid, 0f);
            }
        }

        void EndFall(PlayerController p)
        {
            posed = false;
            if (p != null) p.mirrorPosed = false;
        }

        static void LandGlints(Vector2 at) => Fx.Sparks(at + new Vector2(0f, 0.1f), new Color(0.75f, 0.8f, 1f), 6, 2.5f);

        /// <summary>Both of them through the mirror into the world below, at the same places (whoever is down there
        /// already stays: asked twice - killed mid-fold - it does the same).</summary>
        void TurnHallOver(PlayerController p)
        {
            var m = World.Grid.mirror;
            if (m == null) return;
            int shift = m.aLake - m.bLake;
            if (!m.InB(pos.y)) { pos.y -= shift; vel = Vector2.zero; prevPos = pos; Fx.Sparks(Center, new Color(0.75f, 0.8f, 1f), 16, 3f); }
            if (p != null && !p.IsDead && !m.InB(p.pos.y))
            {
                p.Teleport(new Vector2(p.pos.x, p.pos.y - shift));
                Fx.Sparks(p.Center, new Color(0.75f, 0.8f, 1f), 12, 3f);
            }
        }

        protected override void Die(in DamageInfo d)
        {
            // the hall's way out is in the world below: killed before it turned the hall over, it still sends the
            // player there
            var p = Target;
            if (flipsDone == 0 && p != null && World.Grid.mirror != null && !World.Grid.mirror.InB(p.pos.y))
            {
                flipsDone = 1;
                var m = World.Grid.mirror;
                Fx.Sparks(p.Center, new Color(0.75f, 0.8f, 1f), 12, 3f);
                p.Teleport(new Vector2(p.pos.x, p.pos.y - (m.aLake - m.bLake)));
            }
            if (rope != null) rope.Hide();
            HideShadows();
            if (hammer != null) hammer.enabled = false;
            if (held != null) held.enabled = false;
            EndFall(p);
            crackK = 0f; HideCracks();
            base.Die(d);
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (rope != null) Destroy(rope.gameObject);
            foreach (var g in ghosts) if (g != null) Destroy(g.gameObject);
            foreach (var c in cracks) if (c != null) Destroy(c.gameObject);
            cracks.Clear();
            foreach (var sh in shadows) if (sh.r != null) Destroy(sh.r.gameObject);
            shadows.Clear();
            ghosts.Clear(); ghostLife.Clear();
        }

        float runT;

        /// <summary>The run picture now: it steps as fast as it runs, as the player's run does.</summary>
        Sprite RunFrame()
        {
            runT += Time.deltaTime * runFps * Mathf.Clamp(Mathf.Abs(vel.x) / runSpeed, 0.4f, 1.2f);
            return runFrames[(int)runT % runFrames.Length];
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frames != null && frames.Length >= 5)
            {
                bool blade = Countering || state == State.SlashWindup || state == State.Slash || state == State.DashWindup || state == State.Dash || state == State.Drop;
                Sprite f = blade || state == State.HammerSlam ? frames[2]
                    : state == State.HammerMark ? frames[4]
                    : state == State.Aim || state == State.Shoot ? frames[3]
                    : state == State.HoldBomb ? frames[4]
                    : !grounded || state == State.Leap || state == State.HammerLeap || state == State.HammerTop || state == State.HammerDive || state == State.Dodge || state == State.RopeUp || state == State.Climb || state == State.RoofRun || state == State.Hang ? frames[1]
                    : grounded && Mathf.Abs(vel.x) > 0.1f && (state == State.Idle || state == State.Run) && runFrames != null && runFrames.Length > 0 ? RunFrame()
                    : frames[0];
                if (runFrames == null || System.Array.IndexOf(runFrames, f) < 0) runT = 0f;      // (a run starts on its first step)
                sr.sprite = f;
                ShowHeld(blade ? bladeSprite : state == State.Aim || state == State.Shoot ? slingSprite : state == State.HoldBomb ? heldBombSprite : null);
            }
            if (sr != null && posed)
            {
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, poseSpin);
                sr.transform.localPosition = poseOffset;
                if (poseFlip) sr.flipX = !sr.flipX;
            }
            else if (sr != null && wasPosed) { sr.transform.localPosition = Vector3.zero; sr.transform.localRotation = Quaternion.identity; }
            wasPosed = posed;
            if (crackK > 0f) ShowCracks(); else if (cracks.Count > 0) HideCracks();
            // the hammer in its hands: up over its shoulder (angle 1), down in front (-1); shown from the "!" to the blow's rest
            if (hammer != null)
            {
                bool on = state == State.HammerMark || state == State.HammerLeap || state == State.HammerTop || state == State.HammerDive || state == State.HammerSlam
                          || (state == State.Recover && hammerAngle < -0.5f && t > 0.6f);
                hammer.enabled = on && !posed;
                if (!on && state != State.Recover) hammerAngle = 0f;
                if (hammer.enabled)
                {
                    hammer.transform.localPosition = new Vector3(facing * 0.2f, 0.75f, 0f);
                    hammer.transform.localRotation = Quaternion.Euler(0f, 0f, facing * (hammerAngle >= 0f ? hammerAngle * 35f : hammerAngle * 105f));
                    hammer.flipX = facing < 0;
                    if (sr != null) hammer.transform.localScale = sr.transform.localScale;
                }
            }
            // the shadows hanging under the roof: its own picture, in the colour of its dash's trail
            foreach (var sh in shadows)
            {
                if (sh.r == null || !sh.r.enabled) { if (sh.blade != null) sh.blade.enabled = false; continue; }
                sh.r.sprite = frames != null && frames.Length > 2 ? (sh.falling || sh.thrust ? frames[2] : frames[1]) : null;
                sh.r.flipX = sh.falling || sh.thrust ? (artFacesLeft ? sh.dir > 0 : sh.dir < 0) : sr != null && sr.flipX;
                sh.r.flipY = sr != null && sr.flipY;
                sh.r.transform.position = new Vector3(sh.pos.x, sh.pos.y, 0f);
                if (sr != null) sh.r.transform.localScale = sr.transform.lossyScale;
                sh.r.color = new Color(GhostColor.r, GhostColor.g, GhostColor.b, Mathf.Clamp01(sh.alpha));
                // its blade, levelled as it dives or runs out (its own layer, as its maker's)
                if (sh.blade == null && bladeSprite != null)
                {
                    var go = new GameObject("ShadowBlade");
                    go.transform.SetParent(sh.r.transform, false);
                    sh.blade = go.AddComponent<SpriteRenderer>();
                    sh.blade.sharedMaterial = sh.r.sharedMaterial;
                    sh.blade.sortingLayerID = sh.r.sortingLayerID; sh.blade.sortingOrder = sh.r.sortingOrder + 1;
                    sh.blade.sprite = bladeSprite;
                }
                if (sh.blade != null)
                {
                    sh.blade.enabled = sh.falling || sh.thrust;
                    sh.blade.flipX = sh.r.flipX; sh.blade.flipY = sh.r.flipY;
                    sh.blade.color = sh.r.color;
                }
            }
        }
    }
}

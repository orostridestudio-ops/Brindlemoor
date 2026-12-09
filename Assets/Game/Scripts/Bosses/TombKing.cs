using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sandsunk's second boss (fought when the tombs come third or fourth in a run - the Dune Queen rules them
    /// earlier): the Tomb King, a mummified king in a gilded mask with a khopesh. Three upright sarcophagi stand in
    /// his chamber (Sarcophagus; he sets them up himself where the hall has none). He walks the floor slowly. His
    /// moves come in random order (never the same twice running), none shared with the other bosses:
    ///  - Sarcophagi (twice as often): he sinks into the sand and is gone - nothing reaches him. The lids of all
    ///    three rattle; then the eyes of one mask glow (the warning: the one nearest the player) and he bursts out of
    ///    it, sweeping his khopesh round him. Stay away from the coffin whose eyes glow. Out, he stands dazed for a
    ///    moment: the opening.
    ///  - Khopesh: he raises the blade and throws two at once, one each way - before him and behind him. Each flies
    ///    out high - over a player standing on the floor (a jump meets it) - 7 cells or to the wall, drops low and
    ///    comes back along the floor to his hand: jump it. Standing behind him is no shelter. While they are out he
    ///    has nothing in his hands and waits for them - a little over a second.
    ///  - Mummies: he raises his arms, and a sarcophagus opens: a mummy walks out (with enough mummies about he
    ///    throws instead).
    ///  - Wrappings: "!" with his arms raised, then he flings a length of his wrappings along the floor at chest
    ///    height: whoever it catches is dragged in front of him, and "!" again - he sweeps his khopesh round him.
    ///    Jump the wrapping or dash through it; caught, dash out before the sweep.
    /// While he is under the sand the other coffins are not idle: the one farthest from the player (the two farthest
    /// when he rages) shows a "!" over its lid and spits a clod of sand at the player - step or jump aside, and still
    /// keep away from the coffin whose eyes glow. Far from the player he strides to close in.
    /// At half health he rages: shorter rests, he bursts out of a second coffin right after the first, and throws
    /// his blades twice - each time a pair each way: one out high, one out low half a second later (stay down for the
    /// first, jump the second; back, the first comes low and the second high). Only the sweep, the blades and the sand hurt. Stomped too often he
    /// lashes the player off with his wrappings.
    /// </summary>
    public class TombKing : Boss
    {
        [Tooltip("Pictures: 0-1 walking, 2 blade raised (the throw coming), 3 thrown (hands empty), 4 sweeping (burst out), 5 dazed, 6 arms raised (calling).")]
        public Sprite[] frames;
        [Tooltip("The trail of his sweep round him, far half (behind him): swinging out, the whole ring, fading.")] public Sprite[] sweepBack;
        [Tooltip("... and its near half (in front of him).")] public Sprite[] sweepFront;
        [Tooltip("Seconds each picture of the sweep's trail is shown (the middle one turns him round).")] public float sweepFrame = 0.1f;
        [Tooltip("Height of the ring's middle over his feet (tiles): the height of the blade.")] public float sweepHeight = 1f;
        public float restTime = 0.8f;
        public float tellTime = 0.6f;
        public float walkSpeed = 1.8f;
        public float keepDistance = 3.5f;
        [Tooltip("Farther than this from the player (tiles) he strides instead of walking ...")] public float chaseFrom = 7f;
        [Tooltip("... at this speed.")] public float chaseSpeed = 3.4f;
        [Header("Sarcophagi")]
        public string coffinId = "sarcophagus";
        [Tooltip("Seconds he takes to sink into the sand (bodily, under the floor line).")] public float sinkTime = 0.7f;
        [Tooltip("All lids rattle this long before one glows.")] public float rattleTime = 0.9f;
        [Tooltip("The eyes of the one he comes out of glow this long: the warning.")] public float glowTime = 0.7f;
        [Tooltip("How far to each side of the coffin his sweep reaches.")] public float sweepReach = 2.3f;
        [Tooltip("Dazed after bursting out: the opening.")] public float dazedTime = 0.9f;
        [Tooltip("Raging: the second burst comes this soon after the first.")] public float secondBurstGlow = 0.6f;
        [Header("Coffins spitting sand (while he is under it)")]
        public string coffinShotId = "sandshot";
        [Tooltip("The \"!\" over a coffin's lid comes this long before it spits.")] public float coffinShotTell = 0.45f;
        [Tooltip("Raging, the second coffin spits this much later than the first.")] public float coffinShotGap = 0.3f;
        public float coffinShotSpeed = 9f;
        [Header("Khopesh")]
        public string bladeId = "khopesh";
        [Tooltip("Raging: the low blade of a pair follows the high one this much later (time to land from jumping one before the next).")]
        public float pairDelay = 0.5f;
        [Header("Wrappings")]
        public string wrapId = "mummywrap";
        public float wrapSpeed = 13f;
        [Tooltip("How hard his wrapping drags whoever it catches (a mummy's drags 11): all the way in front of him from where it can reach.")] public float wrapPull = 24f;
        [Tooltip("Caught and dragged in: the \"!\" before the sweep (a dash gets out).")] public float wrapSweepTell = 0.45f;
        [Tooltip("After his wrapping is gone, how long he waits for whoever it caught to be dragged in before he looks.")] public float wrapDrag = 0.35f;
        [Header("Mummies")]
        public string mummyId = "mummy";
        public int maxMummies = 2;
        public int maxMummiesRaging = 3;
        [Header("Rage")]
        [Range(0, 1)] public float rageAt = 0.5f;
        public float rageRest = 0.75f;

        static readonly Color GoldC = new Color(1f, 0.82f, 0.35f);
        static readonly Color SandC = new Color(0.85f, 0.72f, 0.5f);
        enum State { Idle, Tell, Sink, Hidden, Glow, Sweep, Dazed, Throwing, Waiting, Call, Flinging, LashTell, Lashing }
        enum Move { Coffins, Blade, Mummies, Wrap }
        State state;
        Move pending;
        float timer, walkClock;
        bool raging, secondBurst;
        int throwsLeft;
        Sarcophagus chosen;
        /// <summary>His blades out (thrown both ways; raging, a low one after each high one).</summary>
        readonly List<Khopesh> blades = new List<Khopesh>();
        float pairTimer;
        MummyWrap wrap;
        bool wrapOut;
        readonly List<Sarcophagus> coffins = new List<Sarcophagus>();
        // the coffins that spit sand while he is under it, and when each does (seconds from now)
        readonly List<Sarcophagus> spitters = new List<Sarcophagus>();
        readonly List<float> spitAt = new List<float>();

        [System.NonSerialized] public bool holdMoves;
        /// <summary>Times his sweep caught the player (tests).</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        /// <summary>Clods of sand the coffins have spat (tests).</summary>
        [System.NonSerialized] public int coffinShots;
        /// <summary>The "!" over the coffins about to spit (tests).</summary>
        public int CoffinWarnings => spitters.Count;
        public bool Flinging => state == State.Flinging;
        public bool LashWarning => state == State.LashTell;
        public bool Telling => state == State.Tell;
        public bool Hidden => state == State.Sink || state == State.Hidden || state == State.Glow;
        public bool Dazed => state == State.Dazed;
        public bool Raging => raging;
        public bool Busy => state != State.Idle;
        public float TimeLeft => timer;
        public string StateName => state.ToString();
        /// <summary>The coffin whose eyes glow (null when none does).</summary>
        public Sarcophagus Chosen => state == State.Glow ? chosen : null;
        public IReadOnlyList<Sarcophagus> Coffins => coffins;
        public Rect SweepRect => new Rect(pos.x - sweepReach, pos.y, sweepReach * 2f, size.y + 0.3f);

        // Going down into the sand he sinks bodily: his picture slides down below the floor line and only the part
        // above it is drawn (a mask over the air above the floor), as the Dune Queen does.
        SpriteMask mask;
        float sinkK;            // 0 standing .. 1 all the way under
        float popT;             // bursting out of a coffin: he swells out of it for a moment
        bool popping;
        // the trail of the sweep: its two halves, and how far into it (seconds, -1 none)
        SpriteRenderer trailBack, trailFront;
        float trailT = -1f;
        /// <summary>The picture of the sweep's trail shown now (0..2), or -1 (tests).</summary>
        public int SweepTrailFrame => trailT < 0f ? -1 : Mathf.Min(2, (int)(trailT / Mathf.Max(0.01f, sweepFrame)));
        /// <summary>How far under the sand he is (0 standing, 1 gone) - tests.</summary>
        public float SinkAmount => sinkK;

        void SetMasked(bool on)
        {
            if (sr == null) return;
            if (on && mask == null && World.config != null && World.config.unitSquareFoot != null)
            {
                var go = new GameObject("TombKingFloorMask");
                mask = go.AddComponent<SpriteMask>();
                mask.sprite = World.config.unitSquareFoot;
                go.transform.localScale = new Vector3(6f, 6f, 1f);
            }
            if (mask != null)
            {
                mask.enabled = on;
                mask.transform.position = new Vector3(pos.x, pos.y, 0f);
            }
            sr.maskInteraction = on ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (mask != null) Destroy(mask.gameObject);
            mask = null;
        }

        public override bool Attacking => false;
        public override bool IsStompable => !Hidden && base.IsStompable;
        public override bool CanBeHitByItems => !Hidden && base.CanBeHitByItems;

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.6f; raging = false; coffins.Clear(); chosen = null; blades.Clear(); wrap = null;
            spitters.Clear(); spitAt.Clear();
            sinkK = 0f; popT = 0f; popping = false;
            if (sr != null) { sr.enabled = true; sr.transform.localPosition = Vector3.zero; }
            SetMasked(false);
        }

        public void CoffinsNow() => Begin(Move.Coffins);
        public void BladeNow() => Begin(Move.Blade);
        public void MummiesNow() => Begin(Move.Mummies);
        public void WrapNow() => Begin(Move.Wrap);

        public override bool TakeDamage(in DamageInfo d) => !Hidden && base.TakeDamage(d);

        /// <summary>The chamber's sarcophagi; he sets up three on the floor (a quarter, a half and three quarters
        /// across) if the hall has none.</summary>
        void FindCoffins()
        {
            coffins.Clear();
            foreach (var e in World.Entities) if (e is Sarcophagus s && !s.Dead) coffins.Add(s);
            if (coffins.Count > 0) return;
            var g = World.Grid;
            int fy = Mathf.RoundToInt(pos.y);
            foreach (float k in new[] { 0.25f, 0.5f, 0.75f })
            {
                int x = Mathf.RoundToInt(g.Width * k);
                for (int d = 0; d < 6; d++)
                {
                    foreach (int cx in new[] { x + d, x - d })
                    {
                        if (!g.IsEmpty(cx, fy) || !g.IsEmpty(cx, fy + 1) || !g.IsEmpty(cx, fy + 2) || !g.IsSolid(cx, fy - 1)) continue;
                        if (World.SpawnById(coffinId, new Vector2(cx + 0.5f, fy)) is Sarcophagus s) coffins.Add(s);
                        d = 99; break;
                    }
                }
            }
        }

        void Begin(Move m)
        {
            var p = Target;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            if (coffins.Count == 0) FindCoffins();
            if (m == Move.Mummies && (CountAlive<Mummy>() >= (raging ? maxMummiesRaging : maxMummies) || coffins.Count == 0)) m = Move.Blade;
            if (m == Move.Coffins && coffins.Count == 0) m = Move.Blade;
            pending = m;
            state = State.Tell; timer = tellTime;
            Tell();
            Sfx.Play("tomb_moan", pos, 0.8f, m == Move.Coffins ? 0.6f : 0.9f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (coffins.Count == 0 && World.Frame % 10 == 0) FindCoffins();
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            if (!raging && HealthFraction <= rageAt && (state == State.Idle || state == State.Dazed || state == State.Waiting))
            {
                raging = true;
                restScale *= rageRest;
                Fx.Shake(0.35f);
                Fx.Sparks(new Vector2(pos.x, pos.y + size.y), GoldC, 16, 5f);
                Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.6f), "!!", GoldC, 0.8f);
                Sfx.Play("tomb_moan", pos, 1f, 0.5f);
            }
            switch (state)
            {
                case State.Idle:
                {
                    float want = 0f;
                    if (p != null)
                    {
                        float dx = p.pos.x - pos.x;
                        if (Mathf.Abs(dx) > 0.4f) facing = dx > 0f ? 1 : -1;
                        if (Mathf.Abs(dx) > keepDistance && !WallAhead(facing, 0.1f)) want = facing * (Mathf.Abs(dx) > chaseFrom ? chaseSpeed : walkSpeed);
                    }
                    vel.x = Mathf.MoveTowards(vel.x, want, 20f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f && p != null && grounded && !holdMoves)
                    {
                        // the sarcophagi (twice as often), the khopesh, mummies, the wrappings
                        int k = NextMove(0, 0, 1, 2, 3);
                        Begin(k <= 1 ? Move.Coffins : k == 2 ? Move.Blade : k == 3 ? Move.Mummies : Move.Wrap);
                    }
                    break;
                }
                case State.Tell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) Act(p);
                    break;
                case State.Sink:
                    vel.x = 0f;
                    // he sinks bodily into the sand, slowly at first; dust and grit boil up round him
                    {
                        float k = 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, sinkDur));
                        sinkK = k * k * (3f - 2f * k);
                    }
                    if (World.Frame % 2 == 0) Fx.Dust(new Vector2(pos.x + Random.Range(-0.7f, 0.7f), pos.y), 2);
                    if (World.Frame % 6 == 0) Fx.Debris(new Vector2(pos.x, pos.y + 0.1f), SandC, 2);
                    if (timer <= 0f)
                    {
                        sinkK = 1f;
                        if (sr != null) sr.enabled = false;
                        SetMasked(false);
                        state = State.Hidden; timer = rattleTime;
                        foreach (var c in coffins) if (c != null && !c.Dead) c.Rattle(rattleTime);
                        Sfx.Play("thud", pos, 0.5f, 1.4f);
                        PlanSpit(p);
                    }
                    break;
                case State.Hidden:
                    Spit(p, dt);
                    if (timer <= 0f) ChooseCoffin(p, glowTime);
                    break;
                case State.Glow:
                    Spit(p, dt);
                    if (timer <= 0f) BurstOut(p);
                    break;
                case State.Sweep:
                    StepPhysics(dt, gravity);
                    if (timer <= 0f)
                    {
                        if (secondBurst) { secondBurst = false; SinkAgain(); break; }
                        state = State.Dazed; timer = dazedTime;
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.4f), "Dazed", GoldC, dazedTime * 0.8f);
                    }
                    break;
                case State.Dazed:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Throwing:
                    StepPhysics(dt, gravity);
                    // raging: the low blade of the pair follows the high one
                    if (pairTimer > 0f) { pairTimer -= dt; if (pairTimer <= 0f) ThrowBoth(true); }
                    if (timer <= 0f && pairTimer <= 0f) { state = State.Waiting; timer = 6f; }
                    break;
                case State.Waiting:
                    // hands empty, he waits for his blades (both ways, and the low ones of the pairs) to come back
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    blades.RemoveAll(k => k == null || k.Dead);
                    if (blades.Count == 0 || timer <= 0f)
                    {
                        blades.Clear();
                        if (--throwsLeft > 0 && p != null) { facing = p.pos.x > pos.x ? 1 : -1; state = State.Tell; pending = Move.Blade; timer = tellTime * 0.7f; Tell(); }
                        else { state = State.Idle; timer = Rest(restTime); }
                    }
                    break;
                case State.Call:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Idle; timer = Rest(restTime); }
                    break;
                case State.Flinging:
                    // the wrapping is out: whoever it caught is dragged in front of him - then he sweeps
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    // (a wrapping that is gone - burst, or taken out of the world - leaves the drag a moment to end)
                    if (wrapOut && (wrap == null || wrap.Dead)) { wrapOut = false; wrap = null; timer = Mathf.Max(timer, wrapDrag); }
                    if (!wrapOut && timer <= 0f)
                    {
                        if (p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < sweepReach + 0.4f && Mathf.Abs(p.pos.y - pos.y) < size.y)
                        {
                            facing = p.pos.x > pos.x ? 1 : -1;
                            state = State.LashTell; timer = wrapSweepTell;
                            Tell();
                        }
                        else { state = State.Idle; timer = Rest(restTime); }
                    }
                    break;
                case State.LashTell:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f)
                    {
                        Swing(p);
                        state = State.Lashing; timer = 0.3f;
                    }
                    break;
                case State.Lashing:
                    // the sweep itself (as when he bursts out), then a short rest - no daze: he never left the floor
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 40f * dt);
                    StepPhysics(dt, gravity);
                    if (timer <= 0f) { state = State.Call; timer = 0.2f; }
                    break;
            }
        }

        /// <summary>Under the sand: the coffin farthest from the player (the two farthest, raging) shows a "!" and
        /// will spit sand at them - never the nearest, the one he is likely to come out of.</summary>
        void PlanSpit(PlayerController p)
        {
            spitters.Clear(); spitAt.Clear();
            if (p == null) return;
            var order = new List<Sarcophagus>();
            foreach (var c in coffins) if (c != null && !c.Dead) order.Add(c);
            if (order.Count < 2) return;
            order.Sort((a, b) => Mathf.Abs(b.pos.x - p.pos.x).CompareTo(Mathf.Abs(a.pos.x - p.pos.x)));
            int n = Mathf.Min(raging ? 2 : 1, order.Count - 1);
            for (int i = 0; i < n; i++)
            {
                var c = order[i];
                spitters.Add(c); spitAt.Add(coffinShotTell + i * coffinShotGap);
                Fx.Text(new Vector2(c.pos.x, c.pos.y + c.size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
            }
        }

        void Spit(PlayerController p, float dt)
        {
            for (int i = spitters.Count - 1; i >= 0; i--)
            {
                spitAt[i] -= dt;
                if (spitAt[i] > 0f) continue;
                var c = spitters[i];
                spitters.RemoveAt(i); spitAt.RemoveAt(i);
                if (c == null || c.Dead || p == null || p.IsDead) continue;
                var from = new Vector2(c.pos.x, c.pos.y + 1.4f);
                var aim = (p.Center - from).normalized;
                if (FireShot(from, aim * coffinShotSpeed, coffinShotId) != null) coffinShots++;
                c.Rattle(0.25f);
                Fx.Debris(from, SandC, 6);
                Sfx.Play("stone_lid_grind", c.pos, 0.6f, 1.6f);
            }
        }

        void Act(PlayerController p)
        {
            switch (pending)
            {
                case Move.Coffins:
                    StartSink(sinkTime);
                    secondBurst = raging;
                    Sfx.Play("thud", pos, 0.7f, 0.7f);
                    break;
                case Move.Blade:
                    if (throwsLeft <= 0) throwsLeft = raging ? 2 : 1;
                    ThrowBoth(false);
                    pairTimer = raging ? pairDelay : 0f;            // (raging: a low one follows)
                    state = State.Throwing; timer = 0.25f;
                    break;
                case Move.Wrap:
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
                    wrap = World.SpawnById(wrapId, new Vector2(pos.x + facing * 0.8f, pos.y + 0.45f)) as MummyWrap;
                    if (wrap != null) { wrap.vel = new Vector2(facing * wrapSpeed, 0f); wrap.owner = this; wrap.pull = wrapPull; }
                    wrapOut = wrap != null;
                    Sfx.Play("cloth_whip", pos, 1f, 0.6f);
                    state = State.Flinging; timer = 0.25f;
                    break;
                case Move.Mummies:
                    CallMummy(p);
                    state = State.Call; timer = 0.7f;
                    break;
            }
        }

        void SinkAgain() => StartSink(sinkTime * 0.7f);

        float sinkDur;

        void StartSink(float seconds)
        {
            state = State.Sink; timer = sinkDur = seconds;
            sinkK = 0f; popT = 0f;
            SetMasked(true);
            Fx.Dust(pos, 8);
            Fx.Debris(new Vector2(pos.x, pos.y + 0.2f), SandC, 6);
            Sfx.Play("thud", pos, 0.5f, 1.3f);
        }

        /// <summary>The coffin nearest the player glows: he will come out of it.</summary>
        void ChooseCoffin(PlayerController p, float glow)
        {
            chosen = null; float best = float.MaxValue;
            float px = p != null ? p.pos.x : pos.x;
            foreach (var c in coffins)
            {
                if (c == null || c.Dead) continue;
                float d = Mathf.Abs(c.pos.x - px);
                if (d < best) { best = d; chosen = c; }
            }
            if (chosen == null) { if (sr != null) sr.enabled = true; state = State.Idle; timer = Rest(restTime); return; }
            chosen.Glow(true);
            // (raging, the second burst of a pair comes on a shorter warning)
            state = State.Glow; timer = raging && !secondBurst ? secondBurstGlow : glow;
            Sfx.Play("zap", chosen.pos, 0.5f, 0.5f);
        }

        void BurstOut(PlayerController p)
        {
            var c = chosen;
            chosen = null;
            if (c != null)
            {
                c.Glow(false); c.Open(1.2f); pos = new Vector2(c.pos.x, c.pos.y); prevPos = pos;
                // the lid bursts: gilded splinters fly
                Fx.Debris(new Vector2(c.pos.x, c.pos.y + 1.4f), GoldC, 10);
                Fx.Debris(new Vector2(c.pos.x, c.pos.y + 0.8f), new Color(0.25f, 0.32f, 0.6f), 6);
            }
            sinkK = 0f; popT = 0.18f; popping = true;
            SetMasked(false);
            if (sr != null) { sr.enabled = true; sr.transform.localPosition = Vector3.zero; }
            vel = Vector2.zero;
            if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.3f) facing = p.pos.x > pos.x ? 1 : -1;
            state = State.Sweep; timer = 0.3f;
            Fx.Shake(0.4f);
            Fx.Debris(new Vector2(pos.x, pos.y + 1f), SandC, 10);
            Fx.Sparks(new Vector2(pos.x + facing * 1.2f, pos.y + 1.2f), GoldC, 8, 5f);
            Swing(p);
        }

        /// <summary>The khopesh swept round him: whoever is within its reach either side is struck.</summary>
        void Swing(PlayerController p)
        {
            trailT = 0f;
            Sfx.Play("heavy_swing", pos, 1f, 0.7f);
            Fx.Sparks(new Vector2(pos.x + facing * 1.2f, pos.y + 1.2f), GoldC, 6, 5f);
            if (p != null && !p.IsDead && SweepRect.Overlaps(p.Bounds))
            {
                hitsOnPlayer++;
                int away = p.pos.x >= pos.x ? 1 : -1;
                p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(away * 7f, 7f), displayName + "'s khopesh"));
            }
        }

        /// <summary>A khopesh each way: before him and behind him.</summary>
        void ThrowBoth(bool low)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int dir = facing * side;
                var k = World.SpawnById(bladeId, new Vector2(pos.x + dir * 0.8f, pos.y)) as Khopesh;
                if (k == null) continue;
                k.Throw(dir, pos.y, this, low);
                blades.Add(k);
            }
            Sfx.Play("throw", pos, 1f, low ? 0.75f : 0.6f);
        }

        void CallMummy(PlayerController p)
        {
            // the coffin farthest from the player opens: a mummy walks out
            Sarcophagus best = null; float far = -1f;
            float px = p != null ? p.pos.x : pos.x;
            foreach (var c in coffins)
            {
                if (c == null || c.Dead) continue;
                float d = Mathf.Abs(c.pos.x - px);
                if (d > far) { far = d; best = c; }
            }
            if (best == null) return;
            best.Open(1.5f);
            var e = World.SpawnById(mummyId, new Vector2(best.pos.x, best.pos.y));
            if (e is Enemy en) { en.summoned = true; en.facing = px > best.pos.x ? 1 : -1; }
            Fx.Debris(new Vector2(best.pos.x, best.pos.y + 1f), SandC, 8);
            Sfx.Play("stone_lid_grind", pos, 0.7f, 1.3f);
        }

        /// <summary>Stomped again and again: he lashes the player off with his wrappings - it stings.</summary>
        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            var throwOff = new Vector2(away * 7f, 10f);
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, displayName + "'s wrappings")))
                p.Shove(throwOff, 0.2f);
            Fx.Debris(new Vector2(pos.x, pos.y + size.y), SandC, 8);
            Fx.Shake(0.3f);
            Sfx.Play("heavy_swing", pos, 1f, 0.9f);
        }

        protected override void Die(in DamageInfo d)
        {
            sinkK = 0f;
            SetMasked(false);
            if (sr != null) { sr.enabled = true; sr.transform.localPosition = Vector3.zero; }
            base.Die(d);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 7) return;
            int f;
            switch (state)
            {
                case State.Tell: f = pending == Move.Blade ? 2 : 6; break;
                case State.Flinging: f = 3; break;
                case State.LashTell: f = 2; break;
                case State.Sink: f = 5; break;
                case State.Sweep: case State.Lashing: f = 4; break;
                case State.Dazed: f = 5; break;
                case State.Throwing: case State.Waiting: f = 3; break;
                case State.Call: f = 6; break;
                default:
                    if (Mathf.Abs(vel.x) > 0.3f) { walkClock += Time.deltaTime * Mathf.Abs(vel.x) * 1.6f; f = (int)walkClock % 2; }
                    else f = 0;
                    break;
            }
            if (Countering) f = 4;
            sr.sprite = frames[f];
            if (raging && sr.color.g > 0.5f) sr.color = new Color(1f, 0.9f, 0.75f, sr.color.a);
            // sinking: the picture slides down under the floor line (the mask hides what is below it)
            sr.transform.localPosition = new Vector3(0f, -size.y * sinkK, 0f);
            if (mask != null && mask.enabled) mask.transform.position = new Vector3(pos.x, pos.y, 0f);
            // bursting out of a coffin: he swells out of it and settles
            if (popT > 0f)
            {
                popT -= Time.deltaTime;
                float k = 1f - Mathf.Clamp01(popT / 0.18f);
                float s = Mathf.Lerp(0.7f, 1f, k) + Mathf.Sin(k * Mathf.PI) * 0.15f;
                sr.transform.localScale = new Vector3(s, s, 1f);
            }
            else if (popping) { popping = false; if (!Countering) sr.transform.localScale = Vector3.one; }
            UpdateTrail();
        }

        /// <summary>The sweep's trail: swinging out, the whole ring (he is turned round, the blade out the other side),
        /// fading - its far half behind him, its near half in front. Drawn for one facing right.</summary>
        void UpdateTrail()
        {
            int k = SweepTrailFrame;
            bool show = k >= 0 && sweepBack != null && sweepFront != null && sweepBack.Length >= 3 && sweepFront.Length >= 3 && !Dead;
            if (trailT >= 0f) { trailT += Time.deltaTime; if (trailT >= sweepFrame * 3f) trailT = -1f; }
            if (!show) { if (trailBack != null) trailBack.enabled = trailFront.enabled = false; return; }
            if (trailBack == null)
            {
                trailBack = NewTrail("SweepBack", -1); trailFront = NewTrail("SweepFront", 1);
            }
            bool turned = k == 1;
            bool flip = (facing < 0) != turned;
            trailBack.enabled = trailFront.enabled = true;
            trailBack.sprite = sweepBack[k]; trailFront.sprite = sweepFront[k];
            trailBack.flipX = trailFront.flipX = flip;
            float half = sweepBack[k].rect.height / sweepBack[k].pixelsPerUnit * 0.5f;
            trailBack.transform.localPosition = new Vector3(0f, sweepHeight + half, 0f);
            trailFront.transform.localPosition = new Vector3(0f, sweepHeight - half, 0f);
            if (turned) sr.flipX = !sr.flipX;          // (the middle of the turn: the blade out the other side)
        }

        SpriteRenderer NewTrail(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + order;
            return r;
        }
    }
}

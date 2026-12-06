using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera's second boss (fought when the caldera comes late in a run): Ashwing, a phoenix of living
    /// fire, circling high over its hall. Its moves, in random order (never the same twice running):
    /// - Dive (twice as often): it throws its wings up and shivers (the tell), then stoops at where the player stood
    ///   (2), skims a few cells along the floor leaving a trail of fire that burns a moment (1), and settles there,
    ///   wings down, to catch its breath: the opening.
    /// - Meteor: it climbs high, white-hot, and follows the player along the hall (the tell); then it stops, a mark
    ///   glows on the floor under it, and it plunges straight down (2) - a wave of flame runs off along the floor both
    ///   ways (jump it). It sits on the floor after, as after a dive: an opening.
    /// - Ember fan: it draws its wings back (the tell) and throws them forward: a fan of embers at the player (1).
    /// It has two lives, each with a full health bar. When the first runs out it falls into a heap of ash on the floor
    /// (nothing hurts the heap: it is the change, not a fight), lies there 3 s, and is reborn out of it burning white
    /// and blue with its bar full again. Reborn it has a set of moves all its own (none of the first life's):
    /// - Starfall: it climbs over the player, glowing marks show on the floor every other cell around them, and blue
    ///   stars fall straight down onto them (2); then a second fall onto the cells between. Stand in a gap, then step
    ///   one cell. Spent, it comes down onto the floor after: the opening.
    /// - Lance: it flies to one end of the hall and a line of sparks shows the height it will come at - low along the
    ///   floor (jump it) or at head height (stay on the floor) - then it shoots the length of the hall (2). Twice,
    ///   once from each end; it lands at the far end after, spent: the opening.
    /// - Shades: three shades of blue fire split off it and hang about the player - one off to the far side, one high
    ///   overhead, one near - then one by one they stoop head first at where the player is (2 each), and last the
    ///   bird itself. The shades burst on the floor; the bird sits where it
    ///   came down: the opening.
    /// Only when the second bar runs out is it dead. Touching it does nothing; lava does not burn it.
    /// </summary>
    public class Ashwing : Boss
    {
        [Tooltip("How high over the floor it circles.")] public float hoverHeight = 5f;
        public float hoverSpeed = 5f;
        public float idleTime = 1.4f;
        [Header("Dive")]
        public float diveTell = 0.6f;
        public float diveSpeed = 14f;
        [Tooltip("Cells it skims along the floor after the stoop, leaving fire.")] public float skim = 3f;
        public float skimSpeed = 7f;
        [Tooltip("Seconds it sits on the floor after a dive: the opening.")] public float restTime = 1.4f;
        public string fireId = "firepatch";
        [Tooltip("The mark that shows where the meteor will come down.")] public string markId = "lavamark";
        public float fireTime = 1.4f;
        public float climbSpeed = 6f;
        [Header("Ember fan")]
        public float fanTell = 0.5f;
        public string emberId = "ashember";
        public int embers = 5, embersLow = 7;
        public float emberSpeed = 8.5f;
        [Header("Meteor")]
        [Tooltip("Cells over its hover height it climbs for the meteor.")] public float meteorClimb = 1.8f;
        [Tooltip("Seconds it follows the player from up there (the tell).")] public float meteorTrack = 1f;
        [Tooltip("Seconds it hangs still over the mark before it falls.")] public float meteorLock = 0.45f;
        public float meteorSpeed = 22f;
        public float meteorWave = 7f;
        [Header("Reborn: starfall")]
        [Tooltip("Seconds the marks of a fall glow before the stars land.")] public float starWarn = 0.85f;
        [Tooltip("Cells either side of the player the starfall covers.")] public int starReach = 6;
        public float starSpeed = 20f;
        public string starId = "starbolt";
        [Header("Reborn: lance")]
        [Tooltip("Seconds the line of sparks shows its height before it shoots.")] public float lanceTell = 0.75f;
        public float lanceSpeed = 19f;
        public int lanceDamage = 2;
        [Tooltip("Seconds it lies at the far end after the lance: longer than its other rests, the player has the hall to cross.")] public float lanceRest = 2.6f;
        [Tooltip("The part of it that hurts in the lance: its body, flat out (the wings stream behind).")] public Vector2 lanceBox = new Vector2(2.4f, 0.8f);
        [Tooltip("The bottom of the lance over the floor: low (jump it) and high (over a player standing on the floor).")] public float lanceLow = 0.05f, lanceHigh = 1.0f;
        [Header("Reborn: shades")]
        public string shadeId = "ashshade";
        public float twinTell = 0.7f;
        [Tooltip("Seconds between one stoop and the next (shade, shade, shade, then the bird).")] public float twinGap = 0.55f;
        [Tooltip("Where the three shades hang, from the player (x away from the bird's side, y over its hover height).")]
        public Vector2[] shadeSpots = { new Vector2(5f, 0.4f), new Vector2(0f, 1.6f), new Vector2(-2.2f, 1f) };

        [Header("Ash")]
        [Tooltip("Seconds the heap lies before it is reborn.")] public float heapTime = 3f;
        [Tooltip("Pictures: wings up, wings down, diving, the fan, the ash heap, the heap catching fire.")] public Sprite[] frames;
        [Tooltip("The same pictures reborn: burning white and blue (its second life).")] public Sprite[] rebornFrames;

        public enum State { Hover, DiveTell, Dive, Skim, Rest, Climb, FanTell, Fan, Ash, Rise, MeteorRise, MeteorTrack, MeteorLock, Meteor,
            StarRise, StarFall, StarLand, LanceGo, LanceTell, Lance, TwinRise, TwinTell, TwinWait }
        public State Now { get; private set; }
        float timer, floorY, flap, skimLeft, lastFireX = float.NaN;
        int divesLeft, starWave, lancesLeft;
        float lanceY, hallL, hallR;
        bool lanceHit;
        float landRest, markIn;
        readonly List<AshShade> shades = new List<AshShade>();
        int stoopsDone;
        bool ashed;
        Vector2 diveTo;

        /// <summary>Tests: no move of its own choosing; DiveNow / FanNow start one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Ashen => Now == State.Ash;
        public bool Resting => Now == State.Rest;
        public bool Diving => Now == State.Dive;
        /// <summary>Up high following the player, or hanging over its mark: the meteor is coming.</summary>
        public bool MeteorTelling => Now == State.MeteorRise || Now == State.MeteorTrack;
        public bool MeteorLocked => Now == State.MeteorLock;
        public bool Falling => Now == State.Meteor;
        /// <summary>Has fallen to ash once: its second life (the second half of the fight).</summary>
        public bool Burned => ashed;
        /// <summary>Out of the ash and fighting again: the second life has begun.</summary>
        public bool Reborn => ashed && Now != State.Ash && Now != State.Rise;
        public float FloorY => floorY;
        /// <summary>Starfall: the marks are showing / the stars are falling (wave 1 or 2).</summary>
        public bool Starfalling => Now == State.StarRise || Now == State.StarFall;
        public int StarWave => starWave;
        /// <summary>The cell the starfall is laid about (the first fall takes it and every other one out from it).</summary>
        public int StarCell => starX0;
        public bool LanceTelling => Now == State.LanceTell || Now == State.LanceGo;
        public bool Lancing => Now == State.Lance;
        /// <summary>The lance coming (or under way) runs low along the floor: jump it. Otherwise stay on the floor.</summary>
        public bool LanceIsLow => lanceY < floorY + 0.5f;
        public Rect LanceRect => new Rect(pos.x - lanceBox.x * 0.5f, lanceY, lanceBox.x, lanceBox.y);
        public bool TwinTelling => Now == State.TwinRise || Now == State.TwinTell;
        public bool TwinStooping => Now == State.TwinWait;
        public IReadOnlyList<AshShade> Shades => shades;
        /// <summary>How many have stooped so far this move (the shades, then the bird: 4 in all).</summary>
        public int Stoops => stoopsDone;
        public override bool LavaProof => true;
        public override bool Attacking => Now == State.Dive || Now == State.Skim || Now == State.Meteor;      // (the lance hurts with its own box)
        public override int ContactDamage => Attacking ? contactDamage : 0;

        public void DiveNow() { divesLeft = ashed ? 2 : 1; StartDiveTell(diveTell); }
        public void MeteorNow() { Now = State.MeteorRise; timer = 2f; Tell(); Sfx.Play("lava_burst", pos, 0.7f, 1.5f); }
        public void StarfallNow() { landRest = restTime; Now = State.StarRise; timer = 1.6f; starWave = 0; Tell(); Sfx.Play("lava_hiss", pos, 0.9f, 1.7f); }
        public void LanceNow() { landRest = lanceRest; lancesLeft = 2; StartLance(); }
        public void TwinNow() { Now = State.TwinRise; timer = 1.2f; Tell(); Sfx.Play("lava_hiss", pos, 0.9f, 0.9f); }
        public void FanNow() { Now = State.FanTell; timer = fanTell; Tell(); Sfx.Play("lava_hiss", pos, 0.8f, 1.4f); }

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            floorY = pos.y;
            pos.y += hoverHeight;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            Now = State.Hover; timer = 1.8f;
            ashed = false;
            var gl = GetComponent<GlowLight>();
            if (gl != null) { if (fireGlow.a == 0f) fireGlow = gl.color; gl.SetColor(fireGlow); }
        }

        /// <summary>A heap of ash does not answer back.</summary>
        public override bool CounterStomp(PlayerController p) => Now != State.Ash && Now != State.Rise && base.CounterStomp(p);

        public override bool TakeDamage(in DamageInfo d)
        {
            if (Dead || Now == State.Ash || Now == State.Rise) return false;      // (the change: nothing hurts it)
            return base.TakeDamage(d);
        }

        /// <summary>Its first bar run out: down into the ash, to be reborn.</summary>
        protected override bool SecondLife(in DamageInfo d)
        {
            if (ashed) return false;
            health = 0;
            FallToAsh();
            return true;
        }

        void FallToAsh()
        {
            ashed = true;
            Now = State.Ash; timer = heapTime;
            vel = Vector2.zero;
            pos.y = floorY;
            Fx.Smoke(Center, 8);
            Fx.Debris(Center, new Color(0.55f, 0.52f, 0.5f), 16);
            Fx.Shake(0.5f);
            Sfx.Play("boss_hurt", pos, 1f, 0.6f);
            Sfx.Play("lava_hiss", pos, 1f, 0.5f);
        }

        Color fireGlow;
        static readonly Color RebornC = new Color(0.55f, 0.8f, 1f);

        /// <summary>Reborn out of the ash, white and blue, its health bar full again.</summary>
        void Rise()
        {
            health = maxHealth;
            Now = State.Rise; timer = 0.7f;
            var gl = GetComponent<GlowLight>();
            if (gl != null) gl.SetColor(new Color(0.35f, 0.6f, 1f));      // (its own light goes blue too: orange on blue fire washed it out white)
            Fx.Sparks(Center, RebornC, 28, 6f);
            Fx.Shake(0.5f);
            LevelLighting.Flash(Center, RebornC, 7f, 1.4f, 0.6f);
            Sfx.Play("lava_burst", pos, 1f, 0.8f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt, false)) return;
            var p = Target;
            timer -= dt;
            flap += dt * 10f;
            Vector2 want = Vector2.zero;
            bool physics = true;
            switch (Now)
            {
                case State.Hover:
                {
                    float px = p != null ? p.pos.x : pos.x;
                    var spot = new Vector2(px + Mathf.Sin(flap * 0.12f) * 3f, floorY + hoverHeight + Mathf.Sin(flap * 0.3f) * 0.3f);
                    want = (spot - pos) * 2f;
                    if (want.magnitude > hoverSpeed) want = want.normalized * hoverSpeed;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f && p != null && !holdMoves)
                    {
                        if (ashed)
                        {
                            // reborn: its own moves, none of the first life's
                            int r = NextMove(10, 11, 12);
                            if (r == 0) StarfallNow(); else if (r == 1) LanceNow(); else TwinNow();
                        }
                        else
                        {
                            int m = NextMove(0, 0, 1, 2);
                            if (m < 2) DiveNow(); else if (m == 2) FanNow(); else MeteorNow();
                        }
                    }
                    break;
                }
                case State.DiveTell:
                    want = new Vector2(Mathf.Sin(flap * 4f) * 2f, 0.6f);
                    if (p != null) { diveTo = new Vector2(p.pos.x, floorY + 0.1f); facing = diveTo.x >= pos.x ? 1 : -1; }
                    if (timer <= 0f)
                    {
                        Now = State.Dive;
                        var d = diveTo - pos;
                        vel = (d.sqrMagnitude > 0.01f ? d.normalized : Vector2.down) * diveSpeed;
                        Sfx.Play("queen_dive", pos, 1f, 0.6f);
                    }
                    break;
                case State.Dive:
                    want = vel;
                    if (timer <= -1.5f) { Now = State.Climb; }
                    break;
                case State.Skim:
                    want = new Vector2(facing * skimSpeed, 0f);
                    skimLeft -= Mathf.Abs(vel.x) * dt;
                    LeaveFire();
                    if (skimLeft <= 0f || WallAhead(facing)) { Now = State.Rest; timer = ashed ? restTime * 0.8f : restTime; vel = Vector2.zero; }
                    break;
                case State.Rest:
                    want = Vector2.zero;
                    if (timer <= 0f) { divesLeft--; Now = State.Climb; }      // (another dive, if one is left, starts from up there)
                    break;
                case State.Climb:
                    want = new Vector2(0f, climbSpeed);
                    if (pos.y >= floorY + hoverHeight - 0.2f)
                    {
                        if (divesLeft > 0 && p != null) StartDiveTell(diveTell * 0.8f);
                        else { Now = State.Hover; timer = ashed ? Rest(idleTime) * 0.75f : Rest(idleTime); }
                    }
                    break;
                case State.FanTell:
                    want = Vector2.zero;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        if (p != null) FanAt(new Vector2(pos.x + facing * 0.8f, pos.y + size.y * 0.5f), p.Center, ashed ? embersLow : embers, 13f, emberSpeed, emberId);
                        Sfx.Play("lava_burst", pos, 0.8f, 1.3f);
                        Now = State.Fan; timer = 0.35f;
                    }
                    break;
                case State.Fan:
                    want = Vector2.zero;
                    if (timer <= 0f) { Now = State.Hover; timer = ashed ? Rest(idleTime) * 0.75f : Rest(idleTime); }
                    break;
                case State.MeteorRise:
                    want = new Vector2(0f, climbSpeed * 1.4f);
                    if (World.Frame % 3 == 0) Fx.Embers(Center, 1);
                    if (pos.y >= floorY + hoverHeight + meteorClimb - 0.1f || timer <= 0f) { Now = State.MeteorTrack; timer = meteorTrack; }
                    break;
                case State.MeteorTrack:
                {
                    // white-hot, it follows the player along the hall from up high
                    if (World.Frame % 2 == 0) Fx.Embers(Center, 1);
                    float px = p != null ? p.pos.x : pos.x;
                    want = new Vector2(Mathf.Clamp((px - pos.x) * 4f, -8f, 8f), (floorY + hoverHeight + meteorClimb - pos.y) * 3f);
                    if (timer <= 0f)
                    {
                        Now = State.MeteorLock; timer = meteorLock; vel = Vector2.zero;
                        MarkLanding();
                        Sfx.Play("lava_hiss", pos, 1f, 1.6f);
                    }
                    break;
                }
                case State.MeteorLock:
                    want = Vector2.zero;
                    if (World.Frame % 2 == 0) Fx.Embers(Center, 2);
                    if (timer <= 0f) { Now = State.Meteor; vel = new Vector2(0f, -meteorSpeed); Sfx.Play("queen_dive", pos, 1f, 0.5f); }
                    break;
                case State.Meteor:
                    want = vel;
                    break;
                case State.StarRise:
                {
                    // up over the player
                    float px = p != null ? p.pos.x : pos.x;
                    want = new Vector2(Mathf.Clamp((px - pos.x) * 4f, -9f, 9f), (floorY + hoverHeight + 1.2f - pos.y) * 4f);
                    if (World.Frame % 2 == 0) Fx.Sparks(Center, RebornC, 1, 2f);
                    if (timer <= 0f || (pos.y > floorY + hoverHeight + 0.9f && Mathf.Abs(px - pos.x) < 0.6f)) { starWave = 1; MarkStars(p, 0); Now = State.StarFall; timer = starWarn; vel = Vector2.zero; }
                    break;
                }
                case State.StarFall:
                    want = Vector2.zero;
                    if (World.Frame % 2 == 0) Fx.Sparks(Center, RebornC, 1, 3f);
                    // the second fall's marks show only once the first fall is down (else they would call the player back
                    // under stars still falling)
                    if (markIn > 0f && (markIn -= dt) <= 0f) { starWave = 2; MarkStars(null, 1); }
                    if (timer <= 0f)
                    {
                        DropStars();
                        if (starWave == 1 && markIn <= 0f) { float fall = 6f / starSpeed + 0.05f; markIn = fall; timer = fall + starWarn * 0.9f; }
                        else { Now = State.StarLand; timer = 0.7f; markIn = 0f; }
                    }
                    break;
                case State.StarLand:
                    // spent, it sinks to the floor
                    want = new Vector2(0f, -climbSpeed * 1.5f);
                    if (pos.y <= floorY + 0.05f || timer <= 0f) { pos.y = floorY; Now = State.Rest; timer = landRest; vel = Vector2.zero; Fx.Dust(pos, 10); Sfx.Play("thud", pos, 0.8f, 0.9f); }
                    break;
                case State.LanceGo:
                {
                    // to the end of the hall, at the height it will come
                    physics = false;
                    var to = new Vector2(facing > 0 ? hallL : hallR, lanceY);
                    pos = Vector2.MoveTowards(pos, to, 16f * dt);
                    if ((pos - to).sqrMagnitude < 0.01f) { Now = State.LanceTell; timer = lanceTell; Tell(); Sfx.Play("lava_hiss", pos, 1f, 1.5f); }
                    break;
                }
                case State.LanceTell:
                    physics = false; vel = Vector2.zero;
                    // the line of sparks along the height it comes at
                    if (World.Frame % 2 == 0)
                        Fx.Sparks(new Vector2(Random.Range(hallL, hallR), lanceY + lanceBox.y * 0.5f), RebornC, 1, 0.6f);
                    if (timer <= 0f) { Now = State.Lance; lanceHit = false; Sfx.Play("queen_dive", pos, 1f, 0.7f); Fx.Shake(0.3f); }
                    break;
                case State.Lance:
                {
                    physics = false;
                    pos.x += facing * lanceSpeed * dt;
                    if (World.Frame % 2 == 0) Fx.Sparks(new Vector2(pos.x - facing * 1.2f, lanceY + lanceBox.y * 0.5f), RebornC, 2, 2f);
                    if (p != null && !lanceHit && !p.IsDead && LanceRect.Overlaps(p.Bounds))
                    {
                        lanceHit = true;
                        p.TakeDamage(new DamageInfo(lanceDamage, DamageType.Contact, this, new Vector2(facing * 8f, 5f), "a lance of blue fire"));
                    }
                    if (facing > 0 ? pos.x >= hallR : pos.x <= hallL)
                    {
                        pos.x = facing > 0 ? hallR : hallL;
                        lancesLeft--;
                        if (lancesLeft > 0 && p != null) { facing = -facing; lanceY = floorY + (Random.value < 0.5f ? lanceLow : lanceHigh); Now = State.LanceTell; timer = lanceTell * 0.85f; Tell(); Sfx.Play("lava_hiss", pos, 1f, 1.5f); }
                        else { Now = State.StarLand; timer = 0.8f; }      // (down to the floor at the far end, spent)
                    }
                    break;
                }
                case State.TwinRise:
                {
                    // up beside the player, and the shades split off about them
                    float px = p != null ? p.pos.x : pos.x;
                    int side = pos.x <= px ? -1 : 1;
                    var to = new Vector2(Mathf.Clamp(px + side * 5f, hallL, hallR), floorY + hoverHeight);
                    want = (to - pos) * 4f;
                    if (want.magnitude > 12f) want = want.normalized * 12f;
                    if (timer <= 0f || (to - pos).sqrMagnitude < 0.09f)
                    {
                        shades.Clear(); stoopsDone = 0;
                        foreach (var o in shadeSpots)
                        {
                            var at = new Vector2(Mathf.Clamp(px - side * o.x, hallL, hallR), floorY + hoverHeight + o.y);
                            if (World.SpawnById(shadeId, at) is AshShade sh) { sh.owner = this; shades.Add(sh); Fx.Sparks(at, RebornC, 16, 4f); }
                        }
                        Fx.Sparks(Center, RebornC, 12, 4f);
                        Sfx.Play("lava_burst", pos, 0.8f, 1.4f);
                        Now = State.TwinTell; timer = twinTell; vel = Vector2.zero;
                    }
                    break;
                }
                case State.TwinTell:
                    want = Vector2.zero;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f) { Now = State.TwinWait; timer = 0f; }
                    break;
                case State.TwinWait:
                    want = new Vector2(Mathf.Sin(flap * 4f) * 2f, 0.4f);
                    if (timer <= 0f && stoopsDone < shades.Count)
                    {
                        // one shade after another stoops at where the player is
                        var sh = shades[stoopsDone++];
                        if (sh is object && !sh.Dead && p != null) { sh.Stoop(new Vector2(p.pos.x, floorY + 0.1f), diveSpeed); Sfx.Play("queen_dive", sh.pos, 0.9f, 0.9f); }
                        timer = twinGap;
                    }
                    else if (timer <= 0f)
                    {
                        // last, the bird itself, at where the player is now
                        stoopsDone++;
                        divesLeft = 1;
                        if (p != null) diveTo = new Vector2(p.pos.x, floorY + 0.1f);
                        var d = diveTo - pos;
                        Now = State.Dive;
                        vel = (d.sqrMagnitude > 0.01f ? d.normalized : Vector2.down) * diveSpeed;
                        Sfx.Play("queen_dive", pos, 1f, 0.6f);
                    }
                    break;
                case State.Ash:
                    physics = false; vel = Vector2.zero;
                    if (World.Frame % 7 == 0) Fx.Embers(new Vector2(pos.x + Random.Range(-0.8f, 0.8f), pos.y + 0.3f), 1);
                    if (timer <= 0f) Rise();
                    break;
                case State.Rise:
                    physics = false; vel = Vector2.zero;
                    if (timer <= 0f) { Now = State.Climb; divesLeft = 0; }
                    break;
            }
            if (!physics) return;
            if (Now != State.Dive && Now != State.Meteor) vel = Vector2.MoveTowards(vel, want, 30f * dt);
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos; vel = b.vel;
            if (Now == State.Meteor && (b.landed || b.grounded || pos.y <= floorY + 0.05f))
            {
                // the crash: a wave of flame both ways, then it sits where it fell
                pos.y = Mathf.Max(pos.y, floorY); vel = Vector2.zero;
                Shockwave(meteorWave, new Color(1f, 0.55f, 0.2f));
                Fx.Shake(0.9f); Fx.Dust(pos, 16); Fx.Embers(Center, 16);
                Fx.Debris(new Vector2(pos.x, floorY + 0.2f), new Color(0.3f, 0.24f, 0.22f), 14);
                LevelLighting.Flash(new Vector2(pos.x, floorY + 0.6f), new Color(1f, 0.7f, 0.35f), 8f, 1.6f, 0.4f);
                Sfx.Play("thud", pos, 1f, 0.6f); Sfx.Play("lava_burst", pos, 1f, 0.9f);
                Now = State.Rest; timer = ashed ? restTime * 0.8f : restTime; divesLeft = 1;
                return;
            }
            if (Now == State.Dive && (b.landed || b.grounded || pos.y <= floorY + 0.05f || b.hitLeft || b.hitRight))
            {
                if (ashed)
                {
                    // reborn (the twin's stoop): it comes down and sits where it landed
                    pos.y = Mathf.Max(pos.y, floorY); vel = Vector2.zero;
                    Fx.Shake(0.5f); Fx.Dust(pos, 10); Fx.Sparks(Center, RebornC, 12, 4f);
                    Sfx.Play("thud", pos, 0.9f, 0.8f);
                    Now = State.Rest; timer = restTime; divesLeft = 0;
                    return;
                }
                // pulls out of the stoop just over the floor and skims on, setting it alight
                Now = State.Skim; skimLeft = skim; lastFireX = float.NaN;
                pos.y = Mathf.Max(pos.y, floorY);
                vel = new Vector2(facing * skimSpeed, 0f);
                Fx.Shake(0.4f); Fx.Dust(pos, 8);
                Sfx.Play("thud", pos, 0.8f, 0.8f);
                LeaveFire();
            }
        }

        void StartDiveTell(float tell)
        {
            Now = State.DiveTell; timer = tell;
            Tell();
            Sfx.Play("lava_hiss", pos, 0.9f, 1.2f);
        }

        /// <summary>The ends of the hall at the floor's height, either side of x (where the walls are).</summary>
        void FindHall(float x)
        {
            var g = World.Grid;
            int cy = Mathf.RoundToInt(floorY) + 1, cx = Mathf.FloorToInt(x);
            int l = cx, r = cx;
            while (l > cx - 40 && !g.IsSolid(l - 1, cy)) l--;
            while (r < cx + 40 && !g.IsSolid(r + 1, cy)) r++;
            float half = lanceBox.x * 0.5f + 0.2f;
            hallL = l + half; hallR = r + 1 - half;
            if (hallR < hallL) hallL = hallR = (l + r + 1) * 0.5f;
        }

        void StartLance()
        {
            var p = Target;
            FindHall(p != null ? p.pos.x : pos.x);
            // from the end farther from the player
            facing = p != null && p.pos.x - hallL > hallR - p.pos.x ? 1 : -1;
            lanceY = floorY + (Random.value < 0.5f ? lanceLow : lanceHigh);
            Now = State.LanceGo; vel = Vector2.zero;
        }

        /// <summary>Tests: the height of the next lance (low: jump it).</summary>
        public void SetLanceLow(bool low) { lanceY = floorY + (low ? lanceLow : lanceHigh); }

        int starX0;
        readonly List<int> starCells = new List<int>();

        /// <summary>Marks on every other cell about the player (wave 0), then on the cells between (wave 1).</summary>
        void MarkStars(PlayerController p, int wave)
        {
            var g = World.Grid;
            int cy = Mathf.RoundToInt(floorY);
            if (wave == 0) starX0 = Mathf.FloorToInt(p != null ? p.pos.x : pos.x);
            starCells.Clear();
            for (int dx = -starReach; dx <= starReach; dx++)
            {
                if (Mathf.Abs(dx) % 2 != wave) continue;      // wave 0: the player's own cell and every other one out from it
                int x = starX0 + dx;
                if (!g.IsEmpty(x, cy) || !g.IsSolid(x, cy - 1)) continue;
                starCells.Add(x);
                var m = World.SpawnById(markId, new Vector2(x + 0.5f, cy)) as FirePatch;
                if (m != null) m.Arm(starWarn + 0.3f, 0f);
            }
            Sfx.Play("lava_hiss", pos, 0.8f, 1.8f);
        }

        /// <summary>A star down onto each mark: straight down from high over it.</summary>
        void DropStars()
        {
            float y = floorY + hoverHeight + 1.5f;
            foreach (int x in starCells)
            {
                float from = Mathf.Min(y, floorY + 6f);
                var s = FireShot(new Vector2(x + 0.5f, from), new Vector2(0f, -starSpeed), starId);
                if (s is object) s.harmless = 0f;
            }
            Fx.Sparks(Center, RebornC, 10, 4f);
            Sfx.Play("lava_burst", pos, 0.8f, 1.6f);
        }

        /// <summary>The marks on the floor where the meteor will come down: as wide as the bird.</summary>
        void MarkLanding()
        {
            var g = World.Grid;
            int cy = Mathf.RoundToInt(floorY);
            int x0 = Mathf.FloorToInt(pos.x - size.x * 0.5f), x1 = Mathf.FloorToInt(pos.x + size.x * 0.5f);
            for (int x = x0; x <= x1; x++)
            {
                if (!g.IsEmpty(x, cy) || !g.IsSolid(x, cy - 1)) continue;
                var m = World.SpawnById(markId, new Vector2(x + 0.5f, cy)) as FirePatch;
                if (m != null) m.Arm(meteorLock + 0.25f, 0f);
            }
        }

        /// <summary>A flame on the floor under it, one to a cell.</summary>
        void LeaveFire()
        {
            float x = Mathf.Floor(pos.x) + 0.5f;
            if (!float.IsNaN(lastFireX) && Mathf.Abs(x - lastFireX) < 0.9f) return;
            var g = World.Grid;
            int cx = Mathf.FloorToInt(x), cy = Mathf.RoundToInt(floorY);
            if (!g.IsEmpty(cx, cy) || !g.IsSolid(cx, cy - 1)) return;
            lastFireX = x;
            var f = World.SpawnById(fireId, new Vector2(x, cy)) as FirePatch;
            if (f != null) f.Arm(0f, fireTime);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 6) return;
            // reborn (out of the heap on) it burns white and blue
            var pics = ashed && Now != State.Ash && rebornFrames != null && rebornFrames.Length >= 6 ? rebornFrames : frames;
            int f;
            switch (Now)
            {
                case State.DiveTell: f = 0; break;
                case State.Dive: case State.Skim: f = 2; break;
                case State.Meteor: f = 2; break;
                case State.MeteorLock: f = 0; break;
                case State.Fan: f = 3; break;
                case State.FanTell: f = 0; break;
                case State.Rest: f = 1; break;
                case State.Lance: case State.LanceTell: f = 2; break;
                case State.StarFall: case State.TwinTell: f = 0; break;
                case State.Ash: f = 4; break;
                case State.Rise: f = 5; break;
                default: f = (int)(flap / 3f) % 2; break;
            }
            sr.sprite = pics[f];
            // (the picture hangs from a point a little below the bird's middle; the heap lies at its foot, so it is lifted to the floor)
            float lift = f >= 4 ? 0.4f * sr.sprite.rect.height / sr.sprite.pixelsPerUnit : 0f;
            bool shiver = Now == State.DiveTell || Now == State.FanTell || Now == State.MeteorLock || Now == State.LanceTell || Now == State.TwinTell || Now == State.StarFall;
            // (in the lance its body lies along its box: the picture is lifted to the box's middle)
            float lanceLift = Now == State.Lance || Now == State.LanceTell ? lanceY + lanceBox.y * 0.5f - pos.y - 0.3f : 0f;
            sr.transform.localPosition = new Vector3(shiver ? Mathf.Sin(Time.time * 60f) * 0.06f : 0f, lift + lanceLift, 0f);
            // the meteor: white-hot while it hunts and hangs, pointing straight down as it falls
            bool hot = Now == State.MeteorTrack || Now == State.MeteorLock || Now == State.Meteor;
            if (hot && World.Frame % 12 == 0) LevelLighting.Flash(Center, ashed ? new Color(0.8f, 0.92f, 1f) : new Color(1f, 0.8f, 0.5f), 4f, 1f, 0.25f);
            // the lance: the diving picture turned flat, beak first
            float turn = Now == State.Meteor ? -52f : Now == State.Lance || Now == State.LanceTell ? 38f : 0f;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, turn * (sr.flipX ? -1f : 1f));
        }
    }
}

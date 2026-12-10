using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours' late boss (fought when the area comes third or fourth): Aeon, the serpent of time, a ring with
    /// its tail in its mouth that never lets go - it hangs in the middle of its hall, turning, and works light, stars and
    /// time. Every move shows a "!" over it first; touching it does nothing.
    ///  - The star well: the hole in its ring goes dark and turns into a well that draws the player in (run against it at
    ///    about half speed). Eight stars go out from its rim and wind back in on a spiral, sweeping the floor on their
    ///    way (1). Then the well bursts: stars shoot straight out all round (eight; twelve in the eclipse) (1) - those going
    ///    down land within a few tiles of it: be far enough out, or between two of them, or jump the low one.
    ///  - The orbits: the well opens in its middle and it spins up; one after another three great stars - gold, blue,
    ///    rose - are born in the well and flung out, and go round it, each on an orbit of its own (blue the other way
    ///    round), flattened so their low pass runs along the floor, widening for five seconds until the rose one reaches
    ///    the walls, while it drifts after the player (1 each): jump one as it comes along the floor. Then ("!") they blink
    ///    as they go round, and burst where they are (1 to whoever is close): be away from them when they do.
    ///  - The jets: the well opens and the two poles of its ring light up across it; then two beams of light burst out of
    ///    the well both ways, level, and turn slowly round it half a turn - the one on the player's side going down -
    ///    so their ends sweep the floor across the hall (1). Where a beam meets rock it is cut off by it, its light lying
    ///    on the face it meets. Run ahead of the sweep, or dash through the beam as it comes. Spent, its power gone, it
    ///    falls - faster and faster - and lands hard on the floor, and lies dazed a moment: any blow lands then (1).
    ///  - The white hole: its well turns white and eight motes of light come out of it and drift slowly round it in a
    ///    ring; then ("!") they flash white-hot - each set on where the player stands then - and all rush there, very
    ///    fast (1): be off that spot.
    ///  - Bending light: ("!") it lets go two small black holes, one either side; then it shoots stars at them, one after
    ///    another, and each is slung round its small hole, bent up over where the player stood when it was shot and
    ///    straight down on that spot (1): keep moving.
    /// It never rests: a moment between moves and it is at the next. It bobs on a beat, its core from five tiles over the
    /// floor down to two and up again every seven seconds (but in the jets, high and still). Its body takes no blows;
    /// only its core does, while it is open in a move: a blow of the blade reaching it at the low of its bob (1), a star
    /// struck back with the blade (2; not the orbits' great stars), a bomb or a thrown thing (1). Under half its health
    /// the eclipse comes: it leaves what it was doing, rises to the middle and roars (nothing hurts it, it hurts no one);
    /// every star of it is drawn back into its well, the well becomes an eclipse - a black disc with a thin rim of light
    /// - and a ripple of light runs out over the hall (harmless). From then on the eclipse stays in its hole and
    /// everything it throws goes faster.
    /// </summary>
    public class Aeon : Boss, IReflectTarget
    {
        public Sprite ringSprite, starSprite;
        public string starId = "aeonstar";
        public float tellTime = 0.75f;
        [Tooltip("From the middle of the ring to the middle of its rim (tiles).")] public float ringRadius = 1.875f;
        public float rimHalf = 0.45f;
        [Tooltip("Its middle above the floor where it hangs (tiles).")] public float hangHeight = 5f;
        [Header("Star well")]
        [Tooltip("The well in the ring's hole, turning (frames).")] public Sprite[] wellSprites;
        [Tooltip("How long it draws in.")] public float wellTime = 3f;
        [Tooltip("How fast it draws the player toward it (tiles/s; the player runs 6.4).")] public float pullSpeed = 3.2f;
        [Tooltip("How far out the stars go before they wind back in (tiles; flattened to just over half that up and down, so the lowest pass sweeps the floor).")] public float wellOut = 8f;
        public float wellOutTime = 0.6f;
        [Tooltip("How far round the stars wind on their way in (radians).")] public float wellTurn = 1.8f;
        public int wellStars = 8, burstStars = 8, burstStarsEclipse = 12;
        public float burstSpeed = 10f;
        [Header("Orbits")]
        public string orbId = "aeonorb";
        [Tooltip("The great stars' pictures, three each (two twinkling, the third white-hot, about to burst): gold, blue, rose.")] public Sprite[] orbSprites;
        [Tooltip("Each great star's burst, four frames each: gold, blue, rose.")] public Sprite[] orbBurst;
        public float orbitTime = 5f;
        [Tooltip("Turns a second of each great star (minus: the other way round): gold, blue, rose.")] public float[] orbitTurns = { 0.32f, -0.26f, 0.24f };
        [Tooltip("How far out each orbit ends (tiles from its middle; it starts at its rim).")] public float[] orbitOut = { 9f, 12f, 15.5f };
        [Tooltip("Up and down, an orbit is this much of its width (the rest is cut off by floor and ceiling).")] public float orbitFlat = 0.62f;
        [Tooltip("How fast it drifts after the player while its stars go round (tiles/s): the walls are no hiding place.")] public float orbitDrift = 1.2f;
        [Tooltip("The well open and the ring spinning up before the first star is born; then one every 'Orbit Born Every'.")] public float orbitOpen = 0.5f;
        public float orbitBornEvery = 0.2f;
        [Tooltip("How long a star takes from the well out to the rim, flung.")] public float orbitThrow = 0.25f;
        [Tooltip("At the end the stars stop and blink this long, then burst.")] public float orbitBlink = 0.8f;
        [Tooltip("How far a star's burst reaches (tiles from its middle).")] public float orbitBlast = 1.6f;
        [Header("Jets")]
        [Tooltip("A stretch of the beam, tiled out from the well (frames, running out).")] public Sprite[] jetSprites;
        [Tooltip("Where the beams leave the well (frames).")] public Sprite[] jetFlare;
        [Tooltip("Light lying on the face a beam meets: short, mid, long.")] public Sprite[] jetLight;
        [Tooltip("Unlit: the beams and their light are not darkened by the hall's.")] public Material glowMaterial;
        [Tooltip("The poles lighting up before the beams burst out.")] public float jetCharge = 0.7f;
        [Tooltip("Half a turn in this long.")] public float jetTime = 3.2f;
        [Tooltip("How far either side of a beam's middle line it hurts (tiles).")] public float jetHalf = 0.5f;
        [Tooltip("After the jets it drops to the floor and lies dazed this long: any blow lands.")] public float dazedTime = 1.5f;
        [Header("White hole")]
        [Tooltip("Its well turned white (frames).")] public Sprite[] whiteWellSprites;
        [Tooltip("A mote of light: drifting, white-hot.")] public Sprite[] moteSprites;
        public string moteId = "aeonmote";
        public int motes = 8;
        [Tooltip("How far round it the motes drift (tiles).")] public float moteRing = 3f;
        [Tooltip("Turns a second as they drift.")] public float moteTurns = 0.12f;
        [Tooltip("Drifting this long (out of the well, then round), before they flash.")] public float moteDrift = 1.8f;
        [Tooltip("White-hot, set on the spot, this long before they rush.")] public float moteFlash = 0.4f;
        public float moteSpeed = 22f;
        [Header("Bending light")]
        [Tooltip("A small black hole (frames).")] public Sprite[] smallHoleSprites;
        [Tooltip("How far out either side the small holes go (tiles).")] public float holeOut = 6f;
        public float holeTime = 0.5f;
        [Tooltip("Stars shot (half at each small hole), one every 'Bend Every'.")] public int bendStars = 6;
        public float bendEvery = 0.25f;
        [Tooltip("How fast a bent star goes (tiles/s).")] public float bendSpeed = 11f;
        [Header("Pace")]
        [Tooltip("Between one move and the next (in the eclipse, the second figure).")] public float pauseTime = 0.4f, pauseEclipse = 0.25f;
        [Tooltip("What a star struck back into its core takes.")] public int reflectDamage = 2;
        [Header("Bob")]
        [Tooltip("Its core over the floor at the top and the bottom of its bob (tiles), and one bob in this long.")] public float bobHigh = 5f, bobLow = 2f, bobPeriod = 7f;
        [Tooltip("How near its core a blow of the blade must come to count (tiles from its middle).")] public float coreReach = 2.3f;
        [Tooltip("Its core over the floor when its ring rests on the floor (the ring's body reaches this far below its middle): the bob goes no lower, and it lands at this when it falls.")] public float restHeight = 2.3f;
        [Header("Eclipse")]
        [Tooltip("In the eclipse, everything it throws goes this much faster.")] public float eclipseSpeed = 1.3f;
        [Tooltip("The eclipse in its hole (frames), from half its health on.")] public Sprite[] eclipseSprites;
        [Tooltip("The turn: risen and roaring, its stars drawn back, the eclipse forming, the ripple - this long in all.")] public float turnTime = 2.2f;
        [Tooltip("When in the turn the eclipse forms (and the ripple goes out).")] public float turnForms = 1.1f;

        public enum State { Hang, Tell, Well, Orbits, Jets, Dazed, White, Bend, Turn }
        public enum Move { Well, Orbits, Jets, WhiteHole, Bend }
        State state;
        Move move;
        float timer, spin, scale = 1f;
        float bobT, turnAge;
        bool turned, landed;
        float fallSpeed;
        readonly List<BossShot> drawnBack = new List<BossShot>();
        bool eclipse;
        // the white hole's motes
        struct Mote { public BossShot shot; public float a0; public Vector2 at; }
        readonly List<Mote> moteList = new List<Mote>();
        float whiteAge; bool motesHot, motesGone;
        // bending light: the small holes and the stars slung round them
        struct Bent { public BossShot shot; public Vector2 p0, p1, p2, p3; public float t, dur; public bool free; }
        readonly List<Bent> bent = new List<Bent>();
        readonly SpriteRenderer[] holeR = new SpriteRenderer[2];
        readonly Vector2[] holeAt = new Vector2[2];
        float bendAge; int bendShot;
        Vector2 home;
        float floorY;
        struct Orbiter { public BossShot shot; public SpriteRenderer pic; public float a0, turns, rOut, born; public Color color; public bool hot; }
        struct Blast { public SpriteRenderer r; public float t; public int kind; }
        readonly List<Blast> blasts = new List<Blast>();
        readonly List<Orbiter> orbiting = new List<Orbiter>();
        float orbitAge, ceilY;
        bool orbitsStopped;
        float OrbitsEnd => orbitOpen + orbitBornEvery * 2f + orbitTime;
        float jetAge, jetAngle, jetTurn;
        readonly SpriteRenderer[] jetR = new SpriteRenderer[2], jetLit = new SpriteRenderer[2];
        SpriteRenderer jetFlareR;
        readonly float[] jetLen = new float[2];
        readonly Vector2[] jetHit = new Vector2[2], jetNormal = new Vector2[2];
        readonly bool[] jetMeets = new bool[2];
        struct Winding { public BossShot shot; public float a0; }
        readonly List<Winding> winding = new List<Winding>();
        float wellAge;
        SpriteRenderer wellR;

        public State Now => state;
        public Move Doing => move;
        public bool Raging => HealthFraction < 0.5f;
        public bool Eclipse => eclipse;
        public float Left => timer;
        /// <summary>Its core is open to blows (in the well, the orbits, the jets), or it reels.</summary>
        public bool CoreOpen => state == State.Well || state == State.Orbits || state == State.Jets || state == State.White || state == State.Bend;
        /// <summary>Tests: its core over the floor now.</summary>
        public float CoreHeight => Middle.y - floorY;
        /// <summary>Tests: in the turn to the eclipse; the eclipse shown in its hole.</summary>
        public bool Turning => state == State.Turn;
        public bool Dazed => state == State.Dazed;
        public bool EclipseShown => wellR != null && wellR.enabled && eclipse && eclipseSprites != null && System.Array.IndexOf(eclipseSprites, wellR.sprite) >= 0;
        public Vector2 ReflectAt => Middle;
        [System.NonSerialized] public bool holdMoves;
        /// <summary>Tests: its own blows (the jets, the bursts) that reached the player.</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        public float Radius => ringRadius * scale;
        public Vector2 Middle => new Vector2(pos.x, pos.y + size.y * 0.5f);
        public Vector2 Home => home;
        public override bool Attacking => state == State.Well || state == State.White || state == State.Bend;
        /// <summary>Tests: the motes are white-hot (set on a spot); the small holes are out; stars bent so far.</summary>
        public bool MotesHot => state == State.White && motesHot;
        public int MoteCount { get { int n = 0; foreach (var m in moteList) if (m.shot != null && !m.shot.Dead) n++; return n; } }
        public bool HolesOut => state == State.Bend && bendAge >= holeTime;
        public int BentShot => bendShot;
        /// <summary>Tests: the stars winding in now, and the well shown.</summary>
        public int WindingCount => winding.Count;
        public bool WellShown => wellR != null && wellR.enabled;
        /// <summary>Tests: the great stars going round now.</summary>
        public IEnumerable<BossShot> Orbiting { get { foreach (var o in orbiting) if (o.shot != null && !o.shot.Dead) yield return o.shot; } }
        /// <summary>Tests: the great stars blink (about to burst).</summary>
        public bool OrbitsBlinking => state == State.Orbits && orbitsStopped;
        /// <summary>Tests: seconds until the great stars burst.</summary>
        public float BurstIn => OrbitsEnd + orbitBlink - orbitAge;
        /// <summary>Tests: where beam b (0 or 1) meets the floor now, or NaN.</summary>
        public float JetFloorX(int b) => state == State.Jets && jetAge >= jetCharge && jetMeets[b] && jetNormal[b].y > 0.5f ? jetHit[b].x : float.NaN;
        public bool JetsOn => state == State.Jets && jetAge >= jetCharge;
        public override int ContactDamage => 0;

        public void MoveNow(Move m) { Begin(m); }

        public override void OnSpawn()
        {
            base.OnSpawn();
            gravity = 0f;
            floorY = pos.y;
            var g = World.Grid;
            home = new Vector2(g.Width * 0.5f, floorY + hangHeight - size.y * 0.5f);
            pos = home; prevPos = pos;
            state = State.Hang; timer = 1.6f; eclipse = false; turned = false; scale = 1f; bobT = 0f; drawnBack.Clear();
            if (sr != null)
            {
                sr.sprite = ringSprite;
                if (wellR == null && wellSprites != null && wellSprites.Length > 0)
                {
                    var go = new GameObject("well"); go.transform.SetParent(transform, false);
                    wellR = go.AddComponent<SpriteRenderer>();
                    wellR.sprite = wellSprites[0]; wellR.sharedMaterial = sr.sharedMaterial; wellR.sortingLayerID = sr.sortingLayerID; wellR.sortingOrder = sr.sortingOrder - 1; wellR.enabled = false;
                }
            }
            winding.Clear(); orbiting.Clear();
            ceilY = floorY + 1f;
            while (ceilY < g.Height - 1 && !g.IsSolid(Mathf.FloorToInt(home.x), Mathf.FloorToInt(ceilY))) ceilY += 1f;
        }

        void OnDestroy()
        {
            JetsOff(); HolesOff();
            foreach (var b in blasts) if (b.r != null) Destroy(b.r.gameObject);
            blasts.Clear();
        }

        // its body takes nothing: only its core, open in a move - a blade that reaches it, a bomb, a thrown thing
        public override bool TakeDamage(in DamageInfo d)
        {
            if (state == State.Turn) return false;          // (the turn: nothing hurts it)
            if (state == State.Dazed)
            {
                // dazed on the floor after the jets: any blow lands
                Fx.Sparks(Middle, new Color(1f, 0.9f, 0.6f), 6, 3f);
                return base.TakeDamage(d);
            }
            bool reached = d.type == DamageType.Whip && d.source != null && (d.source.Center - Middle).magnitude < coreReach;
            bool counts = CoreOpen && (reached || d.type == DamageType.Thrown || d.type == DamageType.Explosion);
            if (counts && reached) Fx.Sparks(Middle, new Color(1f, 0.9f, 0.6f), 8, 4f);
            if (!counts)
            {
                Fx.Sparks(Middle, new Color(0.7f, 0.8f, 1f), 3, 2f); Sfx.Play("hit", pos, 0.5f, 1.8f);
                return false;
            }
            return base.TakeDamage(d);
        }

        /// <summary>A star struck back has flown into its core.</summary>
        public void CatchReflected(BossShot s)
        {
            if (Dead) return;
            Fx.Sparks(Middle, new Color(1f, 0.95f, 0.8f), 14, 6f); Fx.Shake(0.25f);
            TakeHit(new DamageInfo(1, DamageType.Thrown, World.Player, Vector2.zero, "a star struck back"), reflectDamage);
        }


        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            p.Shove(new Vector2(away * 11f, 9f), 0.4f);
            Fx.Shake(0.3f);
            Sfx.Play("boss_roar_big", pos, 1f, 0.8f);
        }

        void Begin(Move m)
        {
            move = m; state = State.Tell; timer = tellTime; vel = Vector2.zero;
            Tell(); Sfx.Play("boss_roar_big", pos, 0.8f, 0.6f);
        }

        void Done()
        {
            // no rest: a moment, and the next move (from where it hangs)
            state = State.Hang; timer = eclipse ? pauseEclipse : pauseTime;
        }

        bool Hurt(PlayerController p, int dmg, string cause)
        {
            if (p == null || p.IsDead || p.DashSafe) return false;
            if (!p.TakeDamage(new DamageInfo(dmg, DamageType.Contact, this, new Vector2(p.pos.x >= Middle.x ? 7f : -7f, 6f), cause))) return false;
            hitsOnPlayer++;
            return true;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (HoldCounterPose(dt, false)) return;
            var p = Target;
            timer -= dt;
            // the eclipse: under half its health, once
            // the turn to the eclipse: under half its health, once
            if (Raging && !turned) BeginTurn();
            scale = 1f;
            if (state != State.Jets && state != State.Turn && state != State.Dazed) bobT += dt;
            // spinning up as the great stars are born, and fast all the while they go round (it drives them)
            float spinRate = state == State.Dazed && landed ? 0f : 30f;
            if (state == State.Orbits)
            {
                float bornAll = orbitOpen + orbitBornEvery * 2f + 0.3f;
                spinRate = orbitAge < bornAll ? Mathf.Lerp(60f, 720f, Mathf.Clamp01(orbitAge / Mathf.Max(0.05f, orbitOpen))) : 300f;
            }
            spin -= spinRate * dt;
            switch (state)
            {
                case State.Hang:
                    MoveTo(new Vector2(home.x, pos.y), 12f, dt);
                    if (timer <= 0f && p != null && !holdMoves && Mathf.Abs(pos.x - home.x) < 0.2f) Begin((Move)NextMove(0, 1, 2, 3, 4));
                    break;
                case State.Tell:
                    vel = Vector2.zero;
                    if (timer <= 0f) BeginMove(p);
                    break;
                case State.Well:
                {
                    vel = Vector2.zero;
                    wellAge += dt;
                    // it draws the player in: running against it is about half speed
                    if (p != null && !p.IsDead)
                    {
                        float dx = Middle.x - p.Center.x;
                        if (Mathf.Abs(dx) > 0.15f) p.Push(Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx) - 0.1f, pullSpeed * (eclipse ? eclipseSpeed : 1f) * dt));
                    }
                    if (World.Frame % 5 == 0) Fx.Sparks(Middle + Random.insideUnitCircle.normalized * (Radius + 2.5f), new Color(0.75f, 0.88f, 1f), 1, -3f);
                    Wind(dt);
                    if (timer <= 0f) BurstWell();
                    break;
                }
                case State.Orbits:
                {
                    vel = Vector2.zero;
                    orbitAge += dt;
                    if (p != null)
                    {
                        var g = World.Grid;
                        MoveTo(new Vector2(Mathf.Clamp(p.pos.x, Radius + 2f, g.Width - Radius - 2f), pos.y), orbitDrift, dt);
                    }
                    Orbit(dt);
                    if (!orbitsStopped && orbitAge >= OrbitsEnd) { orbitsStopped = true; Tell(); Sfx.Play("tick", pos, 1f, 0.5f); }
                    if (orbitAge >= OrbitsEnd + orbitBlink) { BurstOrbits(p); Done(); }
                    break;
                }
                case State.Jets:
                {
                    vel = Vector2.zero;
                    jetAge += dt;
                    float fire = jetAge - jetCharge, span = jetTime / (eclipse ? eclipseSpeed : 1f);
                    if (fire < 0f)
                    {
                        // up to the top of its bob, and still there while the beams go round
                        MoveTo(new Vector2(pos.x, floorY + bobHigh - size.y * 0.5f), 12f, dt); bobT = 0f;
                        // the poles lighting up, across the well
                        if (World.Frame % 2 == 0) for (int s = -1; s <= 1; s += 2) Fx.Sparks(Middle + new Vector2(s * 0.75f, 0f), new Color(0.75f, 0.88f, 1f), 1, 1.5f);
                        break;
                    }
                    if (fire - dt < 0f) { Fx.Shake(0.5f); Sfx.Play("boss_roar_big", pos, 1f, 1.4f); }
                    jetAngle = jetTurn * Mathf.PI * Mathf.Clamp01(fire / span);
                    Jets(p);
                    if (fire >= span) { JetsOff(); state = State.Dazed; timer = dazedTime; landed = false; fallSpeed = 0f; Sfx.Play("tick", pos, 0.8f, 0.3f); }
                    break;
                }
                case State.Dazed:
                {
                    // spent: its power gone, it falls like the weight it is - faster and faster - and lands hard
                    vel = Vector2.zero;
                    if (!landed)
                    {
                        float rest = floorY + restHeight - size.y * 0.5f;          // (its ring's body on the floor)
                        fallSpeed += 46f * dt;
                        pos.y = Mathf.Max(rest, pos.y - fallSpeed * dt);
                        if (pos.y <= rest + 0.001f)
                        {
                            landed = true; timer = dazedTime;
                            Fx.Shake(1f); Sfx.Play("thud", pos, 1f, 0.35f); Sfx.Play("boss_roar_big", pos, 0.5f, 0.4f);
                            for (int k = -1; k <= 1; k += 2) { Fx.Dust(new Vector2(pos.x + k * 1.6f, floorY), 8); Fx.Debris(new Vector2(pos.x + k * 1.2f, floorY + 0.1f), new Color(0.6f, 0.5f, 0.4f), 5); }
                        }
                    }
                    else
                    {
                        if (World.Frame % 10 == 0) Fx.Sparks(Middle + new Vector2(Random.Range(-1.6f, 1.6f), Radius + 0.4f), new Color(1f, 0.92f, 0.6f), 1, 1f);
                        if (timer <= 0f) { bobT = bobPeriod * 0.5f; Done(); }        // (up again from the low of its bob - where it lies)
                    }
                    break;
                }
                case State.White:
                {
                    vel = Vector2.zero;
                    whiteAge += dt;
                    WhiteHole(p, dt);
                    if (motesGone || whiteAge > moteDrift + moteFlash + 3f) { moteList.Clear(); Done(); }
                    break;
                }
                case State.Bend:
                {
                    vel = Vector2.zero;
                    bendAge += dt;
                    Bend(p, dt);
                    break;
                }
                case State.Turn:
                {
                    turnAge += dt;
                    MoveTo(new Vector2(home.x, floorY + bobHigh - size.y * 0.5f), 10f, dt);
                    DrawBack(dt);
                    if (!eclipse && turnAge >= turnForms)
                    {
                        eclipse = true;
                        Sfx.Play("tick", pos, 1f, 0.35f); Fx.Shake(0.35f); Fx.Sparks(Middle, new Color(1f, 0.95f, 0.8f), 16, 5f);
                    }
                    if (eclipse) Ripple(turnAge - turnForms);
                    if (turnAge >= turnTime) { drawnBack.Clear(); bobT = 0f; Done(); }
                    break;
                }
            }
            // bobbing on its beat (not in the jets, nor the turn: high and still; nor dazed on the floor)
            if (state != State.Jets && state != State.Turn && state != State.Dazed)
            {
                // (no lower than its ring resting on the floor)
                float lo = Mathf.Max(bobLow, restHeight);
                pos.y = floorY + (bobHigh + lo) * 0.5f + (bobHigh - lo) * 0.5f * Mathf.Cos(bobT * Mathf.PI * 2f / Mathf.Max(0.5f, bobPeriod)) - size.y * 0.5f;
            }
        }


        void MoveTo(Vector2 to, float speed, float dt)
        {
            pos = Vector2.MoveTowards(pos, to, speed * dt);
            vel = Vector2.zero;
        }

        /// <summary>The two beams: each from the well out along its way until rock stops it (it goes on a tile into the rock,
        /// drawn under it, so the rock cuts it off flat along its face); the light it lays on that face; the player hurt
        /// if within reach of either beam's line.</summary>
        void Jets(PlayerController p)
        {
            var g = World.Grid;
            var c = Middle;
            for (int b = 0; b < 2; b++)
            {
                float a = jetAngle + b * Mathf.PI;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // out along it until rock
                float L = Radius * 0.5f; Vector2 last = c; bool meets = false; Vector2 n = Vector2.zero;
                int lx = Mathf.FloorToInt(c.x), ly = Mathf.FloorToInt(c.y);
                while (L < 60f)
                {
                    var at = c + dir * L;
                    int cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
                    if (cx < 0 || cy < 0 || cx >= g.Width || cy >= g.Height) break;
                    if (g.IsSolid(cx, cy))
                    {
                        meets = true;
                        if (cy != ly) n = new Vector2(0f, cy < ly ? 1f : -1f); else n = new Vector2(cx < lx ? 1f : -1f, 0f);
                        // back to the face exactly
                        float face = n.y != 0f ? (n.y > 0f ? cy + 1f : cy) : (n.x > 0f ? cx + 1f : cx);
                        float along = n.y != 0f ? (face - c.y) / dir.y : (face - c.x) / dir.x;
                        L = along; last = c + dir * L;
                        break;
                    }
                    lx = cx; ly = cy; L += 0.05f;
                }
                jetLen[b] = L; jetMeets[b] = meets; jetHit[b] = last; jetNormal[b] = n;
                if (meets && World.Frame % 3 == b) Fx.Sparks(last + n * 0.1f, new Color(0.85f, 0.93f, 1f), 1, 3f);
                // the player within its reach
                if (p != null && !p.IsDead)
                {
                    var r = p.Bounds; bool touch = false;
                    for (float x = r.xMin; x <= r.xMax + 0.001f && !touch; x += r.width / 2f)
                        for (float y = r.yMin; y <= r.yMax + 0.001f && !touch; y += r.height / 3f)
                        {
                            var d = new Vector2(x, y) - c;
                            float t = Vector2.Dot(d, dir);
                            if (t > 0f && t < L && Mathf.Abs(d.x * dir.y - d.y * dir.x) < jetHalf) touch = true;
                        }
                    if (touch) Hurt(p, 1, "a jet of Aeon");
                }
            }
        }

        void JetsOff()
        {
            for (int b = 0; b < 2; b++) { if (jetR[b] != null) jetR[b].enabled = false; if (jetLit[b] != null) jetLit[b].enabled = false; }
            if (jetFlareR != null) jetFlareR.enabled = false;
        }

        SpriteRenderer GlowRenderer(string name, int order)
        {
            var go = new GameObject(name);
            var r = go.AddComponent<SpriteRenderer>();
            r.sharedMaterial = glowMaterial != null ? glowMaterial : sr.sharedMaterial;
            r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = order; r.enabled = false;
            go.transform.SetParent(transform, false);
            return r;
        }

        /// <summary>Draws the beams, where they leave the well, and the light lying where they meet rock.</summary>
        void DrawJets()
        {
            bool on = state == State.Jets && jetAge >= jetCharge;
            if (!on) { JetsOff(); return; }
            if (jetSprites == null || jetSprites.Length == 0 || sr == null) return;
            for (int b = 0; b < 2; b++)
            {
                if (jetR[b] == null) { jetR[b] = GlowRenderer("jet" + b, -5); jetR[b].drawMode = SpriteDrawMode.Tiled; }       // (under the rock: it cuts the beam off along its face)
                if (jetLit[b] == null) jetLit[b] = GlowRenderer("jetlight" + b, 2);
                var r = jetR[b];
                r.sprite = jetSprites[(int)(Time.time * 14f) % jetSprites.Length];
                r.size = new Vector2(jetLen[b] + 1.2f, 1.25f);
                float a = (jetAngle + b * Mathf.PI) * Mathf.Rad2Deg;
                r.transform.position = new Vector3(Middle.x, Middle.y, 0f);
                r.transform.rotation = Quaternion.Euler(0f, 0f, a);
                r.enabled = true;
                var lit = jetLit[b];
                if (jetMeets[b] && jetLight != null && jetLight.Length >= 3)
                {
                    var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                    float foot = 1.25f / Mathf.Max(0.2f, Mathf.Abs(Vector2.Dot(dir, jetNormal[b])));
                    lit.sprite = foot < 1.9f ? jetLight[0] : foot < 3.1f ? jetLight[1] : jetLight[2];
                    lit.transform.position = new Vector3(jetHit[b].x, jetHit[b].y, 0f);
                    lit.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(jetNormal[b].y, jetNormal[b].x) * Mathf.Rad2Deg - 90f);
                    lit.enabled = true;
                }
                else lit.enabled = false;
            }
            if (jetFlareR == null) jetFlareR = GlowRenderer("jetflare", sr.sortingOrder + 1);
            if (jetFlare != null && jetFlare.Length > 0)
            {
                jetFlareR.sprite = jetFlare[(int)(Time.time * 10f) % jetFlare.Length];
                jetFlareR.transform.position = new Vector3(Middle.x, Middle.y, 0f);
                jetFlareR.enabled = true;
            }
        }

        /// <summary>The turn: what it was doing is left; every star of it still flying is drawn back to its well (harmless now).</summary>
        void BeginTurn()
        {
            turned = true;
            JetsOff(); HolesOff();
            drawnBack.Clear();
            foreach (var e in World.Entities)
                if (e is BossShot sh && !sh.Dead && sh.owner == this && !sh.reflected) { sh.harmless = 99f; sh.Last(4f); drawnBack.Add(sh); }
            winding.Clear(); orbiting.Clear(); orbitsStopped = false; moteList.Clear(); bent.Clear();
            state = State.Turn; turnAge = 0f;
            Tell(); Sfx.Play("boss_roar_big", pos, 1f, 0.45f); Fx.Shake(0.6f);
        }

        void DrawBack(float dt)
        {
            for (int i = drawnBack.Count - 1; i >= 0; i--)
            {
                var sh = drawnBack[i];
                if (sh == null || sh.Dead) { drawnBack.RemoveAt(i); continue; }
                var to = Middle - sh.Center;
                if (to.magnitude < 0.5f) { Fx.Sparks(Middle, new Color(0.8f, 0.9f, 1f), 3, 2f); sh.Despawn(); drawnBack.RemoveAt(i); continue; }
                sh.vel = to.normalized * Mathf.Min(16f, to.magnitude / Mathf.Max(dt, 0.001f));
                sh.harmless = 99f; sh.Last(2f);
            }
        }

        /// <summary>The ripple of light running out over the hall as the eclipse forms: a ring of sparks, growing (harmless).</summary>
        void Ripple(float t)
        {
            if (t < 0f || t > 0.9f) return;
            float r = 2f + t * 24f;
            int n = 10;
            for (int i = 0; i < n; i++)
            {
                float a = (i + (World.Frame % 7) / 7f) / n * Mathf.PI * 2f;
                var at = Middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (at.y > floorY + 0.2f && at.y < ceilY - 0.2f && at.x > 1f && at.x < World.Grid.Width - 1f) Fx.Sparks(at, new Color(0.9f, 0.95f, 1f), 1, 0.6f);
            }
        }

        /// <summary>The white hole: the motes drift out to a ring round it and turn slowly; then they flash white-hot, each set
        /// on where the player stands, and rush there; past it they fly on until rock stops them.</summary>
        void WhiteHole(PlayerController p, float dt)
        {
            float k = eclipse ? eclipseSpeed : 1f;
            if (!motesHot && whiteAge >= moteDrift)
            {
                motesHot = true; Tell(); Sfx.Play("tick", pos, 1f, 1.6f);
                for (int i = 0; i < moteList.Count; i++)
                {
                    var m = moteList[i];
                    if (m.shot == null || m.shot.Dead || m.shot.reflected) continue;
                    if (moteSprites != null && moteSprites.Length > 1) m.shot.frames = new[] { moteSprites[1] };
                    m.at = p != null ? p.Center : m.shot.Center + Vector2.down;
                    moteList[i] = m;
                }
            }
            bool any = false;
            for (int i = 0; i < moteList.Count; i++)
            {
                var m = moteList[i];
                if (m.shot == null || m.shot.Dead || m.shot.reflected) continue;
                any = true;
                if (whiteAge < moteDrift + moteFlash)
                {
                    // out of the well and round it, slowly (still while white-hot)
                    float u = Mathf.Clamp01(whiteAge / 0.45f);
                    float a = m.a0 + moteTurns * Mathf.PI * 2f * Mathf.Min(whiteAge, moteDrift);
                    var c = Middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.85f) * Mathf.Lerp(0.3f, moteRing, u * u * (3f - 2f * u));
                    c.y = Mathf.Clamp(c.y, floorY + 0.6f, ceilY - 0.6f);
                    m.shot.vel = (c - new Vector2(0f, m.shot.size.y * 0.5f) - m.shot.pos) / Mathf.Max(dt, 0.001f);
                    m.shot.Last(3f);
                }
                else if (m.shot.vel.sqrMagnitude < moteSpeed * moteSpeed * 0.5f || m.shot.Center == m.at)
                {
                    // rush: straight at the spot it was set on, and on past it
                    var dir = (m.at - m.shot.Center); if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
                    m.shot.vel = dir.normalized * moteSpeed * k;
                    m.shot.Last(2.5f);
                }
            }
            if (whiteAge >= moteDrift + moteFlash && !any) motesGone = true;
            if (whiteAge >= moteDrift + moteFlash && World.Frame % 30 == 0) { bool live = false; foreach (var m in moteList) if (m.shot != null && !m.shot.Dead && !m.shot.reflected) live = true; motesGone = !live; }
        }

        /// <summary>Bending light: the small holes go out either side; then the stars, one after another, each slung round
        /// a small hole (over it or under it) and bent back at where the player stood when it was shot; let go at the end
        /// of the bend, flying on straight.</summary>
        void Bend(PlayerController p, float dt)
        {
            float k = eclipse ? eclipseSpeed : 1f;
            var g = World.Grid;
            for (int h = 0; h < 2; h++)
            {
                int side = h == 0 ? -1 : 1;
                var to = new Vector2(Mathf.Clamp(Middle.x + side * holeOut, 2.5f, g.Width - 2.5f), Middle.y);
                holeAt[h] = Vector2.Lerp(Middle, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bendAge / holeTime)));
                holeAt[h].y = Mathf.Clamp(holeAt[h].y, floorY + 2.4f, ceilY - 2.6f);
            }
            int total = bendStars;
            float fireFrom = holeTime + 0.15f;
            while (bendShot < total && bendAge >= fireFrom + bendShot * bendEvery / k)
            {
                int side = bendShot % 2 == 0 ? -1 : 1, h = side < 0 ? 0 : 1;
                float over = (bendShot / 2) % 2 == 0 ? 1f : -1f;
                var target = p != null ? p.Center : Middle + Vector2.down * 4f;
                var p0 = Middle + new Vector2(side * (Radius + 0.4f), over * 0.5f);
                var p1 = holeAt[h] + new Vector2(-side * 0.25f, over > 0 ? 2.4f : -2.1f);
                // round the hole, then up over where the player stood, and straight down on it
                var p2 = new Vector2(target.x, Mathf.Max(holeAt[h].y + 1.5f, floorY + 5.5f));
                var s = FireShot(p0, Vector2.zero, starId);
                if (s != null)
                {
                    StarTrail(s, new Color(0.6f, 0.78f, 1f), true);
                    // (the bend stays up in the air: a star always comes down on the spot from above, never along the floor)
                    p1.y = Mathf.Clamp(p1.y, floorY + 2.2f, ceilY - 0.6f); p2.y = Mathf.Clamp(p2.y, floorY + 2.2f, ceilY - 0.8f);
                    float len = (p1 - p0).magnitude + (p2 - p1).magnitude + (target - p2).magnitude;
                    bent.Add(new Bent { shot = s, p0 = p0, p1 = p1, p2 = p2, p3 = target, t = 0f, dur = len / (bendSpeed * k) });
                }
                bendShot++;
                Sfx.Play("whip", pos, 0.6f, 1.7f);
            }
            bool any = false;
            for (int i = 0; i < bent.Count; i++)
            {
                var b = bent[i];
                if (b.shot == null || b.shot.Dead || b.shot.reflected || b.free) continue;
                any = true;
                b.t += dt / Mathf.Max(0.1f, b.dur);
                if (b.t >= 1f)
                {
                    // let go: straight on along the way it was going
                    var tan = (b.p3 - Bez(b, 0.97f)).normalized;
                    b.shot.vel = tan * bendSpeed * k; b.shot.Last(2f); b.free = true;
                }
                else
                {
                    var c = Bez(b, b.t);
                    b.shot.vel = (c - new Vector2(0f, b.shot.size.y * 0.5f) - b.shot.pos) / Mathf.Max(dt, 0.001f);
                    b.shot.Last(2f);
                }
                bent[i] = b;
            }
            if (bendShot >= total && !any && bendAge > fireFrom + total * bendEvery / k + 0.3f) { bent.Clear(); HolesOff(); Done(); }
            else if (bendAge > 12f) { bent.Clear(); HolesOff(); Done(); }
        }

        static Vector2 Bez(in Bent b, float t)
        {
            float u = 1f - t;
            return u * u * u * b.p0 + 3f * u * u * t * b.p1 + 3f * u * t * t * b.p2 + t * t * t * b.p3;
        }

        void HolesOff() { for (int h = 0; h < 2; h++) if (holeR[h] != null) holeR[h].enabled = false; }

        void DrawHoles()
        {
            if (state != State.Bend || smallHoleSprites == null || smallHoleSprites.Length == 0 || sr == null) { HolesOff(); return; }
            for (int h = 0; h < 2; h++)
            {
                if (holeR[h] == null) holeR[h] = GlowRenderer("smallhole" + h, sr.sortingOrder - 1);
                holeR[h].sprite = smallHoleSprites[(int)(Time.time * 8f + h * 2) % smallHoleSprites.Length];
                holeR[h].transform.position = new Vector3(holeAt[h].x, holeAt[h].y, 0f);
                holeR[h].enabled = true;
            }
        }

        /// <summary>The great stars: each born in the well and flung out to the rim, then round on its own flattened orbit,
        /// widening to its end (cut off by floor and ceiling, so its low pass runs along the floor); at the end they blink
        /// as they go round, then burst.</summary>
        void Orbit(float dt)
        {
            float r0 = Radius + 0.3f, k = eclipse ? eclipseSpeed : 1f, end = OrbitsEnd;
            float lo = floorY + 0.55f, hi = ceilY - 0.6f;
            for (int i = 0; i < orbiting.Count; i++)
            {
                var o = orbiting[i];
                if (o.shot == null)
                {
                    if (orbitAge < o.born) continue;
                    // born in the well, at its middle
                    var s = FireShot(Middle - new Vector2(0f, 0.4f), Vector2.zero, orbId);
                    if (s == null) { o.born = float.MaxValue; orbiting[i] = o; continue; }
                    if (orbSprites != null && orbSprites.Length >= i * 3 + 3) s.frames = new[] { orbSprites[i * 3], orbSprites[i * 3 + 1] };
                    s.framesPerSecond = 6f;
                    s.noStrikeBack = true;          // (the great stars cannot be struck back)
                    StarTrail(s, o.color, true);
                    o.shot = s; o.pic = s.GetComponentInChildren<SpriteRenderer>();
                    if (o.pic != null) o.pic.enabled = true;
                    Fx.Sparks(Middle, o.color, 8, 4f); Sfx.Play("whip", pos, 0.8f, 1.5f + i * 0.2f);
                    orbiting[i] = o;
                }
                if (o.shot.Dead) continue;
                if (o.shot.reflected) { o.born = float.MaxValue; o.shot = null; o.pic = null; orbiting[i] = o; continue; }      // (struck back: no longer its)
                o.shot.Last(2f);
                // at the end it blinks white-hot, going round still, until it bursts
                if (orbitsStopped && !o.hot && orbSprites != null && orbSprites.Length >= i * 3 + 3)
                {
                    o.hot = true; orbiting[i] = o;
                    o.shot.frames = new[] { orbSprites[i * 3], orbSprites[i * 3 + 2] };
                    o.shot.framesPerSecond = 12f;
                }
                float age = orbitAge - o.born, span = Mathf.Max(0.1f, end - o.born);
                float u = Mathf.Clamp01(age / span);
                float r = r0 * Mathf.Clamp01(age / Mathf.Max(0.05f, orbitThrow)) + (o.rOut - r0) * u;
                float a = o.a0 + o.turns * k * Mathf.PI * 2f * age;
                float flat = Mathf.Lerp(1f, orbitFlat, Mathf.Clamp01(u * 3f));
                var c = Middle + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * flat);
                c.y = Mathf.Clamp(c.y, lo, hi);
                c.x = Mathf.Clamp(c.x, 1.6f, World.Grid.Width - 1.6f);
                var at = c - new Vector2(0f, o.shot.size.y * 0.5f);
                o.shot.vel = (at - o.shot.pos) / Mathf.Max(dt, 0.001f);
            }
        }

        /// <summary>The great stars burst where they stopped (1 to whoever is close).</summary>
        void BurstOrbits(PlayerController p)
        {
            bool hurt = false;
            for (int i = 0; i < orbiting.Count; i++)
            {
                var o = orbiting[i];
                if (o.shot == null || o.shot.Dead || o.shot.reflected) continue;
                var c = o.shot.Center;
                Blow(c, i);
                Fx.Sparks(c, o.color, 10, 6f);
                if (!hurt && p != null && (p.Center - c).magnitude < orbitBlast + 0.4f) hurt = Hurt(p, 1, "a great star bursting");
                o.shot.Despawn();
            }
            orbiting.Clear(); orbitsStopped = false;
            Fx.Shake(0.45f); Sfx.Play("boss_roar_big", pos, 1f, 1.1f);
        }

        /// <summary>A great star's burst, drawn where it was (its four frames, as wide as its reach).</summary>
        void Blow(Vector2 at, int kind)
        {
            if (orbBurst == null || orbBurst.Length < kind * 4 + 4 || sr == null) return;
            var go = new GameObject("starburst");
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = orbBurst[kind * 4]; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + 3;
            blasts.Add(new Blast { r = r, t = 0f, kind = kind });
        }

        void Update()
        {
            // the bursts play out on their own (the boss may be weary or gone by then)
            for (int i = blasts.Count - 1; i >= 0; i--)
            {
                var b = blasts[i];
                if (b.r == null) { blasts.RemoveAt(i); continue; }
                b.t += Time.deltaTime;
                int f = (int)(b.t / 0.07f);
                if (f >= 4) { Destroy(b.r.gameObject); blasts.RemoveAt(i); continue; }
                b.r.sprite = orbBurst[b.kind * 4 + f];
                blasts[i] = b;
            }
        }

        /// <summary>The stars of the well: out from its rim, then wound back in on a spiral (flattened, so the lowest pass
        /// runs along the floor), each with its trail behind it.</summary>
        void Wind(float dt)
        {
            float r0 = Radius + 0.6f, outT = wellOutTime, inT = Mathf.Max(0.1f, wellTime - wellOutTime);
            for (int i = winding.Count - 1; i >= 0; i--)
            {
                var w = winding[i];
                if (w.shot == null || w.shot.Dead || w.shot.reflected) { winding.RemoveAt(i); continue; }
                float r, a = w.a0;
                if (wellAge < outT) r = Mathf.Lerp(r0, wellOut, Mathf.SmoothStep(0f, 1f, wellAge / outT));
                else
                {
                    float u = Mathf.Clamp01((wellAge - outT) / inT);
                    r = Mathf.Lerp(wellOut, r0, u * u * (3f - 2f * u));
                    a += wellTurn * u;
                }
                float flat = Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(r0, wellOut, r));
                var c = Middle + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * flat);
                c.y = Mathf.Clamp(c.y, floorY + 0.55f, ceilY - 0.6f);
                var at = c - new Vector2(0f, w.shot.size.y * 0.5f);
                w.shot.vel = (at - w.shot.pos) / Mathf.Max(dt, 0.001f);
                w.shot.Last(2f);
            }
        }

        /// <summary>The well bursts: the stars still winding are swallowed, and stars shoot straight out all round.</summary>
        void BurstWell()
        {
            foreach (var w in winding) if (w.shot != null && !w.shot.Dead && !w.shot.reflected) { Fx.Sparks(w.shot.Center, new Color(0.8f, 0.9f, 1f), 3, 2f); w.shot.Despawn(); }
            winding.Clear();
            int n = eclipse ? burstStarsEclipse : burstStars;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n - Mathf.PI * 0.5f;          // (one straight down, the rest even round)
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var s = FireShot(Middle + dir * (Radius + 0.4f), dir * burstSpeed * (eclipse ? eclipseSpeed : 1f), starId);
                if (s != null) { s.Last(3f); StarTrail(s, new Color(0.85f, 0.93f, 1f), true); }
            }
            Fx.Shake(0.45f); Fx.Sparks(Middle, new Color(0.8f, 0.9f, 1f), 14, 6f);
            Sfx.Play("boss_roar_big", pos, 1f, 0.7f);
            Done();
        }

        /// <summary>A star's trail of light (the well's stars); off for the others (the same star, made again from its pool).</summary>
        static void StarTrail(BossShot s, Color c, bool on)
        {
            var t = s.GetComponent<TrailRenderer>();
            if (t == null)
            {
                if (!on) return;
                t = s.gameObject.AddComponent<TrailRenderer>();
                var r = s.GetComponentInChildren<SpriteRenderer>();
                if (r != null) { t.sharedMaterial = r.sharedMaterial; t.sortingLayerID = r.sortingLayerID; t.sortingOrder = r.sortingOrder - 1; }
                t.minVertexDistance = 0.08f; t.numCapVertices = 0;
            }
            t.Clear();
            t.emitting = on; t.enabled = on;
            if (on)
            {
                // a tapered streak: thick and white at the star, its own colour, then violet, thinning and fading out
                t.time = 0.35f;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.34f), new Keyframe(0.35f, 0.2f), new Keyframe(1f, 0.03f));
                var violet = new Color(0.43f, 0.27f, 0.82f);
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c, 0.3f), new GradientColorKey(Color.Lerp(c, violet, 0.6f), 0.75f), new GradientColorKey(violet, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.3f), new GradientAlphaKey(0.45f, 0.75f), new GradientAlphaKey(0f, 1f) });
                t.colorGradient = g;
            }
        }

        void BeginMove(PlayerController p)      // (not "Start": Unity takes that name for its own call at launch)
        {
            switch (move)
            {
                case Move.Well:
                {
                    state = State.Well; timer = wellTime; wellAge = 0f; winding.Clear();
                    for (int i = 0; i < wellStars; i++)
                    {
                        float a = i * Mathf.PI * 2f / wellStars + 0.3f;
                        var at = Middle + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Radius + 0.6f);
                        var s = FireShot(at, Vector2.zero, starId);
                        if (s == null) continue;
                        s.Last(2f);
                        StarTrail(s, i % 2 == 0 ? new Color(1f, 0.8f, 0.4f) : new Color(0.55f, 0.75f, 1f), true);
                        winding.Add(new Winding { shot = s, a0 = a });
                    }
                    Sfx.Play("tick", pos, 1f, 0.4f);
                    break;
                }
                case Move.Orbits:
                {
                    // the well opens in its middle and it spins up; the stars are born in it one after another
                    state = State.Orbits; orbitAge = 0f; orbiting.Clear(); orbitsStopped = false;
                    Color[] trail = { new Color(1f, 0.78f, 0.36f), new Color(0.35f, 0.67f, 0.96f), new Color(0.94f, 0.4f, 0.63f) };
                    for (int i = 0; i < 3; i++)
                        orbiting.Add(new Orbiter { a0 = i * Mathf.PI * 2f / 3f - Mathf.PI * 0.5f, turns = orbitTurns[i % orbitTurns.Length], rOut = orbitOut[i % orbitOut.Length],
                            born = orbitOpen + i * orbitBornEvery, color = trail[i] });
                    Sfx.Play("tick", pos, 1f, 0.6f);
                    break;
                }
                case Move.Jets:
                    // level both ways at first; the one on the player's side turns down
                    state = State.Jets; jetAge = 0f; jetAngle = 0f;
                    jetTurn = p != null && p.Center.x >= Middle.x ? -1f : 1f;
                    Sfx.Play("tick", pos, 1f, 0.4f);
                    break;
                case Move.WhiteHole:
                {
                    // the motes come out of the white well, all together, and drift out to their ring
                    state = State.White; whiteAge = 0f; motesHot = false; motesGone = false; moteList.Clear();
                    for (int i = 0; i < motes; i++)
                    {
                        var s = FireShot(Middle - new Vector2(0f, 0.3f), Vector2.zero, moteId);
                        if (s == null) continue;
                        if (moteSprites != null && moteSprites.Length > 0) { s.frames = new[] { moteSprites[0] }; }
                        s.Last(3f);
                        StarTrail(s, new Color(1f, 0.92f, 0.7f), true);
                        moteList.Add(new Mote { shot = s, a0 = i * Mathf.PI * 2f / motes });
                    }
                    Sfx.Play("tick", pos, 1f, 1.2f);
                    break;
                }
                case Move.Bend:
                    state = State.Bend; bendAge = 0f; bendShot = 0; bent.Clear();
                    for (int k = 0; k < 2; k++) holeAt[k] = Middle;
                    Sfx.Play("whip", pos, 0.9f, 0.6f);
                    break;
            }
        }


        public static bool RimTouches(Rect r, Vector2 c, float radius, float half)
        {
            for (float x = r.xMin; x <= r.xMax + 0.001f; x += r.width / 3f)
                for (float y = r.yMin; y <= r.yMax + 0.001f; y += r.height / 3f)
                    if (Mathf.Abs(Vector2.Distance(new Vector2(x, y), c) - radius) < half) return true;
            return false;
        }


        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var tr = sr.transform;
            tr.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            bool gone = false;
            sr.enabled = !gone;
            DrawJets();
            DrawHoles();
            float s = scale;
            // weary: turned so its head (on its tail still) is at the bottom
            float turn = spin;
            tr.localRotation = Quaternion.Euler(0f, 0f, turn);
            tr.localScale = Vector3.one * s;
            sr.color = Color.white;
            if (wellR != null)
            {
                bool telling = state == State.Tell && move == Move.Well;
                // (the orbits: open while the great stars are born in it, then closing)
                float orbitsOpen = state == State.Orbits ? Mathf.Min(Mathf.Clamp01(orbitAge / 0.3f), Mathf.Clamp01((orbitOpen + orbitBornEvery * 2f + 0.4f - orbitAge) / 0.3f)) : 0f;
                bool jetsOpen = state == State.Jets || (state == State.Tell && move == Move.Jets);
                bool white = state == State.White || (state == State.Tell && move == Move.WhiteHole);
                bool showEclipse = eclipse && eclipseSprites != null && eclipseSprites.Length > 0 && !white;
                wellR.enabled = (telling || state == State.Well || orbitsOpen > 0f || jetsOpen || white || showEclipse) && !gone;
                if (wellR.enabled)
                {
                    // (from the turn on, the eclipse stays in its hole; the white hole still shows white)
                    var frames = white && whiteWellSprites != null && whiteWellSprites.Length > 0 ? whiteWellSprites : showEclipse ? eclipseSprites : wellSprites;
                    wellR.sprite = frames[(int)(Time.time * 8f) % frames.Length];
                    wellR.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
                    wellR.transform.localScale = Vector3.one * scale;
                    bool fading = telling || (state == State.Tell && (move == Move.Jets || move == Move.WhiteHole));
                    wellR.color = new Color(1f, 1f, 1f, showEclipse ? (state == State.Turn ? Mathf.Clamp01((turnAge - turnForms) / 0.25f) : 1f) : fading ? Mathf.Clamp01(1f - timer / tellTime) : state == State.Orbits ? orbitsOpen : 1f);
                }
            }
        }
    }
}

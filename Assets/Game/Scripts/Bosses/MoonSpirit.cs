using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Mirrormere's boss: Mirth and Mourn - two spirits of the lake, the laughing white one (this: it holds the
    /// health bar and runs the fight) in the world above, the sorrowful dark one (NightSpirit) in the world below.
    /// No faces: two eyes of light in the hollow of a great cowl, crescent-moon horns, a mantle of feathers.
    ///
    /// Phase 1 (20, one bar for both):
    ///  - the first 10 are the white one's, fought in the world above. Its moves are light: a rain of light (orbs
    ///    shiver under the ceiling, then fall straight: stand between), a fan of light from its eyes (slip through),
    ///    and a smite (it fades out and comes back over the player, "!", then a pillar of light falls under it: step
    ///    out). The dark one helps from under the lake: it sinks orbs of darkness into its lake and they leap out of
    ///    this one, arcing down where the player is.
    ///  - when those 10 are gone, hands of shadow come up out of the floor, take hold and pull the player down
    ///    through the lake into the world below. The other 10 are the dark one's. Its moves are night: three blades of
    ///    night thrown at the player one after another (keep moving), hands that come up where the player
    ///    stood (move on), and nightfall (three orbs of darkness tossed up, coming down about the player - step off
    ///    where they fall). The white one helps from above: it sings, and the moon lamps of the world
    ///    below give out their waves one after another, in time (between two lamps is clear).
    /// Phase 2 (24): light pulls the player back up into the world above; the dark one comes up out of the face
    /// there, the two float either side of the hall, raise their wings and glide into one: the laughing half and the
    /// sorrowful half (each with its eye) joined down the middle. It keeps the blades of night (five now, faster); in
    /// place of the smite it rises under the ceiling and sweeps the hall, letting fall orbs of light one after another
    /// as it goes, wall to wall and back, the way back between the first ones (stand between, then step over); and above
    /// all (twice as often) the broken moon (its horns fly out across the hall and back like boomerangs, one low - jump
    /// it - and one high - stay down) and the row of hands (they claw up one after another from under it towards the
    /// player and on to the wall, fingertips first - stand in a gap, or jump; below half a second row runs in from the far
    /// wall). After each move it glides off to a spot a few steps from the player before it rests: never struck from
    /// where one stood waiting.
    /// Their hall is all lake, its face sealed (MirrorInfo.sealedFace, set by the hall): the floor of both worlds, so
    /// the player goes to the other world only when they are taken there. Every move is told by the "!" over the one that makes it;
    /// touching them never hurts.
    /// </summary>
    public class MoonSpirit : Boss
    {
        [Header("Pictures")]
        [Tooltip("Floating, floating (wings a little up), casting.")] public Sprite[] frames;
        [Tooltip("The merged one: the same three.")] public Sprite[] mergedFrames;
        public Sprite pillarSprite;
        [Header("Ids")]
        public string nightId = "nightspirit";
        public string lightOrbId = "lightorb", darkOrbId = "darkorb", bladeId = "nightblade", handId = "shadowhand", moonHornId = "moonhorn", nightHornId = "nighthorn";
        [Header("Health")]
        public int phaseOneHealth = 20;
        [Tooltip("Lost of phase 1's bar in the world above before the dark one pulls the player down.")] public int whiteShare = 10;
        public int mergedHealth = 24;
        [Header("Moves")]
        [Tooltip("How high it floats over the floor while it acts (tiles): the whole of it in view with the player.")] public float hover = 1.2f;
        [Tooltip("... and resting, low enough for a blade from the floor.")] public float restLow = 0.15f;
        public float driftSpeed = 2.4f;
        public float castTime = 0.6f;
        public float smiteWarn = 0.75f, pillarTime = 0.45f;
        [Tooltip("The merged one's sweep of light: how fast it crosses the hall, the room between the orbs it lets fall, and the wait at the far wall before it sweeps back.")]
        public float sweepSpeed = 9f, sweepGap = 2f, sweepTurn = 1f;
        public float handWarn = 0.8f;
        public float supportEvery = 5f;
        [Tooltip("Seconds between one moon lamp and the next in the white one's song.")] public float songBeat = 0.5f;
        [Tooltip("Blades of night the dark one calls up at once, and how fast each flies at the player.")] public int nightBladeCount = 3;
        public float nightBladeSpeed = 9.5f;
        [Tooltip("Blades of night the merged one calls up at once, and how fast each flies.")] public int bladeCount = 5;
        public float bladeSpeed = 13f;
        [Tooltip("Seconds it rests low and still after each move, in reach of a blade (shortened by Rest as it weakens).")] public float restTime = 1.8f;

        public enum Phase { White, PullDown, Night, PullUp, Merge, Eclipse }
        enum Act { Idle, Cast, Recover, Rest, Relocate, SmiteOut, SmiteIn, SmiteWarn, SmitePillar, Hands, SweepRise, SweepHold, SweepGo }

        Phase phase;
        Act act;
        float t, supportT, smiteX, phaseT;
        int move, handsLeft;
        // the sweep of light: which way it goes, which pass, where it lets the next orb fall
        int sweepDir, sweepPass, sweepNext;
        float[] sweepDrops;
        float relocateX;
        float lx0, lx1;              // the lake's gap
        float fade = 1f;             // how much of the one that acts is seen (a smite)
        NightSpirit night;
        SpriteRenderer pillar;
        float pillarShow;

        /// <summary>Tests: it does nothing of itself, only what MoveNow tells it (and its helper is quiet).</summary>
        [System.NonSerialized] public bool holdMoves;
        public Phase Now => phase;
        public NightSpirit Night => night;
        public bool Resting => act == Act.Rest || act == Act.Idle;
        /// <summary>The merged one gliding off after a move, to rest a few steps from the player.</summary>
        public bool Relocating => act == Act.Relocate;
        public bool Casting => act == Act.Cast || act == Act.SmiteWarn;
        public bool Sweeping => act == Act.SweepRise || act == Act.SweepHold || act == Act.SweepGo;
        public bool PillarDown => act == Act.SmitePillar;
        public float SmiteX => smiteX;
        public bool InTransition => phase == Phase.PullDown || phase == Phase.PullUp || phase == Phase.Merge;
        /// <summary>The one the player fights now: this one (white, or merged) or the dark one.</summary>
        public Entity Fighting => phase == Phase.Night ? (Entity)night : this;
        public float Seen => fade;
        public override bool Attacking => false;
        public override bool IsStompable => false;
        public override bool CanBeHitByItems => !Dead && (phase == Phase.White || phase == Phase.Eclipse) && fade > 0.5f;
        protected override bool CanCrossMirror => false;

        MirrorInfo M => World.Grid.mirror;
        /// <summary>The floor of a world: its lake's face (the hall is all mirror, sealed), or the shore beside an open lake.</summary>
        float FloorOf(bool inB) => M == null ? pos.y : (inB ? M.bLake : M.aLake) + (M.sealedFace ? 0f : 1f);
        float CeilOf(bool inB) => M == null ? pos.y + 8f : (inB ? M.bTop : M.aTop) - 1f;
        bool PlayerInB => Target != null && M != null && M.InB(Target.pos.y);
        /// <summary>Which world the one that acts is in.</summary>
        bool ActorInB => phase == Phase.Night;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;
            var g = World.Grid;
            int row = M != null ? M.aLake : Mathf.FloorToInt(pos.y) - 1;
            int cx = Mathf.FloorToInt(pos.x), l = cx, r = cx;
            while (l > 1 && !g.IsSolid(l - 1, row)) l--;
            while (r < g.Width - 2 && !g.IsSolid(r + 1, row)) r++;
            lx0 = l; lx1 = r + 1;
            maxHealth = health = phaseOneHealth;
            phase = Phase.White; act = Act.Idle; t = 1.6f; supportT = 4f;
            pos = new Vector2(pos.x, FloorOf(false) + hover);
            var n = World.SpawnById(nightId, new Vector2(pos.x, FloorOf(true) + hover)) as NightSpirit;
            if (n != null) { night = n; n.owner = this; }
            var go = new GameObject("LightPillar");
            go.transform.SetParent(transform, false);
            pillar = go.AddComponent<SpriteRenderer>();
            pillar.sprite = pillarSprite;
            if (sr != null) { pillar.sharedMaterial = sr.sharedMaterial; pillar.sortingOrder = sr.sortingOrder + 2; }
            pillar.enabled = false;
        }

        // ------------------------------------------------------------------ blows

        public override bool TakeDamage(in DamageInfo d)
        {
            if (phase == Phase.White || phase == Phase.Eclipse)
            {
                if (fade < 0.5f) return false;
                bool hurt = TakeHit(d, 1);
                if (hurt && phase == Phase.White && health <= phaseOneHealth - whiteShare) { health = phaseOneHealth - whiteShare; BeginPullDown(); }
                return hurt;
            }
            Glance();
            return false;
        }

        /// <summary>A blow on the dark one: it counts in the world below, while the dark one is the one fought.</summary>
        public bool HitNight(in DamageInfo d)
        {
            if (phase != Phase.Night) { Glance(night != null ? night.Center : Center); return false; }
            return TakeHit(d, 1);
        }

        void Glance() => Glance(Center);
        void Glance(Vector2 at)
        {
            Fx.Sparks(at, new Color(0.9f, 0.95f, 1f), 5, 1.2f);
            Sfx.Play("clang", at, 0.4f, 1.7f);
        }

        /// <summary>Phase 1's bar run out (the dark one beaten): up into the world above, and the two become one.</summary>
        protected override bool SecondLife(in DamageInfo d)
        {
            if (phase == Phase.Eclipse || phase == Phase.Merge || phase == Phase.PullUp) return false;
            health = 0;
            BeginPullUp();
            return true;
        }

        // ------------------------------------------------------------------ the fight

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Target;
            t -= dt;
            HoldLamps();
            TickSong(dt);
            switch (phase)
            {
                case Phase.PullDown: TickPullDown(dt, p); break;
                case Phase.PullUp: TickPullUp(dt, p); break;
                case Phase.Merge: TickMerge(dt); break;
                default:
                    TickActor(dt, p);
                    if (phase == Phase.Night && p != null)
                        pos = new Vector2(Mathf.MoveTowards(pos.x, Mathf.Clamp(p.pos.x, 3f, World.Grid.Width - 3f), 1.6f * dt), Mathf.MoveTowards(pos.y, FloorOf(false) + hover, 2f * dt));
                    // (the helper across the lake acts while the one fought acts - never while it rests: that time is the player's)
                    if (phase != Phase.Eclipse && !holdMoves && p != null && act != Act.Rest && (supportT -= dt) <= 0f) { supportT = RestFlat(supportEvery); Support(p); }
                    break;
            }
            vel = Vector2.zero;
            DriveNight(dt);
        }

        /// <summary>Where the one that acts floats, and where it goes between moves.</summary>
        void TickActor(float dt, PlayerController p)
        {
            bool inB = ActorInB;
            Vector2 at = ActorPos;
            switch (act)
            {
                case Act.Idle:
                case Act.Rest:
                {
                    // floating, it drifts over to the player; resting after a move it sinks low and keeps still - the
                    // time to strike it (and the other one, across the lake, holds off meanwhile)
                    float wantX = p != null ? Mathf.Clamp(p.pos.x + (p.pos.x < at.x ? 2.2f : -2.2f), 3f, World.Grid.Width - 3f) : at.x;
                    float wantY = FloorOf(inB) + (act == Act.Rest ? restLow : hover);
                    if (act == Act.Idle) at.x = Mathf.MoveTowards(at.x, wantX, driftSpeed * dt);
                    at.y = Mathf.MoveTowards(at.y, wantY, (act == Act.Rest ? 6f : 2.5f) * dt);
                    if (p != null) facing = p.pos.x >= at.x ? 1 : -1;
                    if (t <= 0f && !holdMoves && p != null) Choose(p);
                    break;
                }
                case Act.Cast:
                    at.y = Mathf.MoveTowards(at.y, FloorOf(inB) + hover, 3f * dt);
                    if (t <= 0f) Release(p);
                    break;
                case Act.Recover:
                    if (t > 0f) break;
                    if (phase == Phase.Eclipse && p != null)
                    {
                        // the merged one never rests where the player waited for it: it glides off to a spot a few steps
                        // from them (the side with more room), and rests there
                        float W = World.Grid.Width, side = p.pos.x < W * 0.5f ? 1f : -1f;
                        relocateX = Mathf.Clamp(p.pos.x + side * Random.Range(5f, 7f), 3f, W - 3f);
                        act = Act.Relocate;
                    }
                    else { act = Act.Rest; t = Rest(restTime); }
                    break;
                case Act.Relocate:
                    at.x = Mathf.MoveTowards(at.x, relocateX, 9f * dt);
                    at.y = Mathf.MoveTowards(at.y, FloorOf(inB) + hover, 3f * dt);
                    if (Mathf.Abs(at.x - relocateX) < 0.05f) { act = Act.Rest; t = Rest(restTime); }
                    break;
                case Act.SmiteOut:
                    fade = Mathf.Clamp01(t / 0.3f);
                    if (t <= 0f) { at = new Vector2(smiteX, FloorOf(inB) + hover + 0.8f); act = Act.SmiteIn; t = 0.3f; }
                    break;
                case Act.SmiteIn:
                    fade = 1f - Mathf.Clamp01(t / 0.3f);
                    if (t <= 0f) { fade = 1f; act = Act.SmiteWarn; t = smiteWarn; Tell(); Sfx.Play("beam_charge", at, 0.7f, 1.2f); }
                    break;
                case Act.SmiteWarn:
                    if (t <= 0f) { act = Act.SmitePillar; t = pillarTime; Sfx.Play("eclipse_tell", at, 0.7f, 1.4f); Fx.Shake(0.2f); LevelLighting.Flash(new Vector2(smiteX, FloorOf(inB)), new Color(1f, 0.9f, 0.6f), 5f, 1.2f, 0.4f); }
                    break;
                case Act.SmitePillar:
                    // (it hurts once it has opened out: the first moment it is a thread of light widening)
                    if (t < pillarTime * 0.85f && p != null && !p.DashSafe && !p.IsDead && Mathf.Abs(p.pos.x - smiteX) < 0.75f && M != null && M.InB(p.pos.y) == inB)
                        p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, new Vector2(Mathf.Sign(p.pos.x - smiteX + 0.01f) * 5f, 5f), displayName));
                    if (t <= 0f) { act = Act.Recover; t = 0.5f; }
                    break;
                case Act.SweepRise:
                {
                    // up under the ceiling at the end of the hall it starts from
                    var to = new Vector2(SweepEnd(-sweepDir), SweepHeight);
                    at = Vector2.MoveTowards(at, to, 14f * dt);
                    if (Vector2.Distance(at, to) < 0.05f) { act = Act.SweepHold; t = 0.55f; TellActor(); Sfx.Play("beam_charge", at, 0.7f, 1.1f); }
                    break;
                }
                case Act.SweepHold:
                    if (t <= 0f) { act = Act.SweepGo; StartPass(); }
                    break;
                case Act.SweepGo:
                    at.x = Mathf.MoveTowards(at.x, SweepEnd(sweepDir), sweepSpeed * dt);
                    // each orb lets fall as it passes over its place
                    while (sweepNext < sweepDrops.Length && sweepDir * (at.x - sweepDrops[sweepNext]) >= 0f) DropLight(sweepDrops[sweepNext++], at.y);
                    if (Mathf.Abs(at.x - SweepEnd(sweepDir)) < 0.05f)
                    {
                        while (sweepNext < sweepDrops.Length) DropLight(sweepDrops[sweepNext++], at.y);
                        // wall to wall: it turns over the far end and, once the first orbs are down, sweeps back between them
                        if (sweepPass == 0) { sweepPass = 1; sweepDir = -sweepDir; act = Act.SweepHold; t = sweepTurn; TellActor(); Sfx.Play("beam_charge", at, 0.7f, 1.3f); }
                        else { act = Act.Recover; t = 0.4f; }
                    }
                    break;
                case Act.Hands:
                    // (a hand is coming up now: the next one's fingertips show where the player is now)
                    if (t <= 0f)
                    {
                        if (--handsLeft > 0 && p != null) { t = handWarn * 0.8f; RaiseHandLater(p.pos.x, inB, t); TellActor(); }
                        else { act = Act.Recover; t = 0.6f; }
                    }
                    break;
            }
            ActorPos = at;
        }

        /// <summary>The position of the one that acts (the dark one's while it is fought).</summary>
        Vector2 ActorPos
        {
            get => phase == Phase.Night && night != null ? nightAt : pos;
            set { if (phase == Phase.Night && night != null) nightAt = value; else pos = value; }
        }
        Vector2 nightAt;
        Vector2 ActorCenter => ActorPos + new Vector2(0f, size.y * 0.6f);
        /// <summary>The eyes, where its light (or its darkness) comes from.</summary>
        Vector2 ActorEyes => ActorPos + new Vector2(0f, size.y * 0.82f);

        void Choose(PlayerController p)
        {
            if (phase == Phase.White) Begin(Pick(0, 1, 2), p);
            else if (phase == Phase.Night) Begin(Pick(3, 4, 5), p);
            else Begin(Pick(11, 3, 8, 10, 8, 10), p);      // (the merged one: the sweep of light, the blades, and twice as often the horns and the row of hands)
        }

        int Pick(params int[] kinds) => kinds[NextMove(kinds)];

        /// <summary>Tests: a move now - 0 light rain, 1 light fan, 2 smite, 3 night blades, 4 shadow hands, 5 nightfall,
        /// 8 broken moon, 10 the row of hands, 11 the sweep of light; 9 the helper's move (the song or the orbs out of the lake).</summary>
        public void MoveNow(int k)
        {
            var p = Target;
            if (p == null) return;
            if (k == 9) { Support(p); return; }
            Begin(k, p);
        }

        void Begin(int k, PlayerController p)
        {
            move = k;
            bool inB = ActorInB;
            switch (k)
            {
                case 2:     // smite: out, over the player, a pillar of light under it
                    smiteX = Mathf.Clamp(p.pos.x, 1.5f, World.Grid.Width - 1.5f);
                    act = Act.SmiteOut; t = 0.3f;
                    Sfx.Play("crystal_hum", ActorPos, 0.5f, 1.6f);
                    return;
                case 11:    // the sweep of light: up under the ceiling at the end it is nearer, then across and back
                    sweepDir = ActorPos.x < World.Grid.Width * 0.5f ? 1 : -1; sweepPass = 0;
                    act = Act.SweepRise;
                    Sfx.Play("crystal_hum", ActorPos, 0.5f, 1.4f);
                    return;
                case 4:     // shadow hands: where the player stands now, and again where they went
                    handsLeft = phase == Phase.Eclipse ? 3 : 2;
                    act = Act.Hands; t = handWarn;
                    RaiseHandLater(p.pos.x, inB, handWarn);
                    TellActor();
                    Sfx.Play("eclipse_tell", ActorPos, 0.5f, 0.8f);
                    return;
                default:
                    act = Act.Cast; t = castTime;
                    TellActor();
                    Sfx.Play(k == 3 || k == 5 ? "eclipse_tell" : "beam_charge", ActorPos, 0.6f, k == 3 || k == 5 ? 0.8f : 1.3f);
                    return;
            }
        }

        void TellActor()
        {
            var at = ActorPos;
            Fx.Text(new Vector2(at.x, at.y + size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
        }

        /// <summary>The cast is over: the move itself.</summary>
        void Release(PlayerController p)
        {
            act = Act.Recover; t = 0.4f;
            if (p == null) return;
            bool inB = ActorInB;
            switch (move)
            {
                case 0: LightRain(p.pos.x, inB, -99f, 99f); break;
                case 1:
                    FanAt(ActorEyes, p.Center, 5, 13f, 6.5f, lightOrbId);
                    Sfx.Play("beam_charge", ActorPos, 0.8f, 1.6f);
                    break;
                case 3: NightBlades(p, inB); break;
                case 5: Nightfall(p); break;
                case 8: BrokenMoon(inB); t = 2.2f; break;
                case 10: HandRow(p); t = 1.6f; break;
            }
        }

        // ------------------------------------------------------------------ the moves

        float SweepHeight => CeilOf(false) - size.y * 0.9f;
        float SweepEnd(int dir) => dir > 0 ? World.Grid.Width - 2.2f : 2.2f;

        /// <summary>A pass of the sweep: the places it lets orbs fall, in the order it reaches them - the way back halfway
        /// between the first ones.</summary>
        void StartPass()
        {
            var xs = new System.Collections.Generic.List<float>();
            float lo = 1.8f, hi = World.Grid.Width - 1.8f, start = lo + 0.6f + (sweepPass == 0 ? 0f : sweepGap * 0.5f);
            for (float x = start; x <= hi; x += sweepGap) xs.Add(x);
            if (sweepDir < 0) xs.Reverse();
            sweepDrops = xs.ToArray(); sweepNext = 0;
        }

        /// <summary>One orb of the sweep: it shivers a moment under the spirit (0.4 s), then falls straight and fast.</summary>
        void DropLight(float x, float y)
        {
            var s = FireShot(new Vector2(x, y - 0.4f), new Vector2(0f, -13f), lightOrbId);
            if (s != null) { s.hang = 0.4f; s.Last(4f); }
            Sfx.Play("crystal_hum", new Vector2(x, y), 0.35f, 1.9f);
        }

        /// <summary>Orbs of light under the ceiling, 2.6 apart about x (inside [lo, hi]): they shiver, then fall straight.</summary>
        void LightRain(float x, bool inB, float lo, float hi)
        {
            float top = CeilOf(inB) - 0.8f, off = Random.Range(-0.6f, 0.6f);
            int n = 0;
            for (int i = -3; i <= 3 && n < 5; i++)
            {
                float ox = x + off + i * 2.6f;
                if (ox < Mathf.Max(1.6f, lo) || ox > Mathf.Min(World.Grid.Width - 1.6f, hi)) continue;
                var s = FireShot(new Vector2(ox, top), new Vector2(0f, -7f), lightOrbId);
                if (s != null) { s.hang = 0.55f; s.Last(4f); n++; }
            }
            Sfx.Play("crystal_hum", new Vector2(x, top), 0.6f, 1.8f);
        }

        /// <summary>Blades of night called up in a fan over the body, let go one after the other: each shivers there turning
        /// after the player, then flies straight at where they are (keep moving). The dark one calls three; the merged one five, faster.</summary>
        void NightBlades(PlayerController p, bool inB)
        {
            bool merged = phase == Phase.Eclipse;
            int count = merged ? bladeCount : nightBladeCount;
            for (int i = 0; i < count; i++)
            {
                // (in a fan over its body, let go one after another)
                float a = (i - (count - 1) * 0.5f) * 0.55f;
                var s = FireShot(ActorCenter + new Vector2(Mathf.Sin(a) * 1.3f, Mathf.Cos(a) * 0.9f), Vector2.zero, bladeId) as SpiritShot;
                if (s == null) continue;
                s.hang = 0.6f + i * (merged ? 0.45f : 0.6f); s.Last(4f);
                s.AimOnRelease(merged ? bladeSpeed : nightBladeSpeed);
            }
            Sfx.Play("gust", ActorPos, 0.7f, 0.7f);
        }

        /// <summary>Nightfall: three orbs of darkness tossed high up out of its body, one after another, coming down about the
        /// player (where they will land: step off it).</summary>
        void Nightfall(PlayerController p)
        {
            float floor = FloorOf(ActorInB);
            for (int i = 0; i < 3; i++)
            {
                var from = ActorCenter;
                var to = new Vector2(Mathf.Clamp(p.pos.x + (i - 1) * 2.4f, 1.5f, World.Grid.Width - 1.5f), floor);
                var s = FireShot(from, Lob(from, to, 14f, 1.35f), darkOrbId);
                if (s == null) continue;
                s.fall = 14f; s.hang = 0.25f + i * 0.3f; s.Last(5f);
            }
            Sfx.Play("eclipse_roar", ActorPos, 0.6f, 0.8f);
        }

        /// <summary>The helper across the lake: the white one sings the lamps of the world below; the dark one sends
        /// orbs of darkness through the lake into the world above.</summary>
        void Support(PlayerController p)
        {
            if (PlayerInB) SingLamps();
            else OrbsOutOfLake(p, true);
        }

        /// <summary>The white one's song: the moon lamps of the hall go one after another, in time, from the end of the hall
        /// farther from the player towards the nearer (each with its own warning ring). Between two lamps is clear.</summary>
        void SingLamps()
        {
            Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
            Sfx.Play("crystal_hum", pos, 0.8f, 1.2f);
            var beams = new System.Collections.Generic.List<MoonBeam>();
            foreach (var e in World.Entities) if (e is MoonBeam b && !b.Dead && !b.IsOut) beams.Add(b);
            var p = Target;
            bool fromLeft = p == null || p.pos.x >= World.Grid.Width * 0.5f;
            beams.Sort((x, y) => fromLeft ? x.pos.x.CompareTo(y.pos.x) : y.pos.x.CompareTo(x.pos.x));
            songQueue.Clear();
            for (int i = 0; i < beams.Count; i++) songQueue.Add((beams[i], i * songBeat));
        }
        readonly System.Collections.Generic.List<(MoonBeam beam, float at)> songQueue = new System.Collections.Generic.List<(MoonBeam, float)>();

        void TickSong(float dt)
        {
            for (int i = songQueue.Count - 1; i >= 0; i--)
            {
                var (b, at) = songQueue[i];
                at -= dt;
                if (at <= 0f) { if (b != null && !b.Dead) b.Sing(); songQueue.RemoveAt(i); }
                else songQueue[i] = (b, at);
            }
        }

        bool lampsHeld;
        /// <summary>The hall's lamps keep still until they are sung (they do not go of themselves when the player is near).</summary>
        void HoldLamps()
        {
            if (lampsHeld) return;
            lampsHeld = true;
            foreach (var e in World.Entities) if (e is MoonBeam b) b.waitsForSong = true;
        }

        /// <summary>Three orbs of darkness: sunk into the lake below (a ripple there), out of the lake above, arcing down by
        /// the player.</summary>
        void OrbsOutOfLake(PlayerController p, bool fromNight)
        {
            if (M == null) return;
            float floor = FloorOf(false);
            bool through = fromNight && night != null;
            Vector2 at = through ? nightAt : pos;
            Fx.Text(new Vector2(at.x, at.y + size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
            for (int i = 0; i < 3; i++)
            {
                // the dark one's: out of its body, down to its lake's face, through it and up out of the face above, arcing
                // in around the player (the merged one's go straight from its body)
                var to = new Vector2(Mathf.Clamp(p.pos.x + (i - 1) * 2.4f, 1.5f, World.Grid.Width - 1.5f), floor);
                var s = FireShot(at + new Vector2(0f, size.y * 0.55f), Vector2.zero, darkOrbId) as SpiritShot;
                if (s == null) continue;
                s.hang = 0.35f + i * 0.2f; s.Last(5f);
                if (through)
                {
                    // (they come up through the face well off the player - out past where each lands, never under them)
                    float side = i == 1 ? (p.pos.x < World.Grid.Width * 0.5f ? 1f : -1f) : i - 1;
                    float fx = Mathf.Clamp(to.x + side * 3f, 1.5f, World.Grid.Width - 1.5f);
                    if (Mathf.Abs(fx - p.pos.x) < 2.2f) fx = Mathf.Clamp(p.pos.x - side * 3.5f, 1.5f, World.Grid.Width - 1.5f);
                    var up = new Vector2(fx, M.aLake + 0.05f);
                    s.Leg(new Vector2(fx, M.bLake - 0.1f), Lob(up, to, 14f, 0.95f + i * 0.12f), 14f, true);
                }
                else s.Leg(s.pos, Lob(s.pos, to, 14f, 0.95f + i * 0.12f), 14f);
            }
            Sfx.Play("eclipse_tell", at, 0.6f, 1.2f);
        }

        /// <summary>A hand of shadow coming up at x after 'wait': meanwhile its fingertips show through the face there, shivering
        /// (harmless) - then the whole hand claws up.</summary>
        void RaiseHandLater(float x, bool inB, float wait, float life = 0.7f)
        {
            var h = World.SpawnById(handId, new Vector2(x, FloorOf(inB))) as BossShot;
            if (h == null) return;
            h.owner = this; h.vel = Vector2.zero; h.Last(life);
            h.hang = wait;
            Fx.Dust(new Vector2(x, FloorOf(inB)), 3);
            pendingHands.Add(h);
        }
        readonly System.Collections.Generic.List<BossShot> pendingHands = new System.Collections.Generic.List<BossShot>();

        /// <summary>The row of hands (the merged one): one after another they claw up out of the face, from under it towards the
        /// player and on past them to the wall - each one's fingertips showing first, so the row is seen coming: stand in a
        /// gap of it, or jump. Below half its strength a second row runs in from the far wall as well.</summary>
        void HandRow(PlayerController p)
        {
            float W = World.Grid.Width;
            int dir = p.pos.x >= pos.x ? 1 : -1;
            int n = 0;
            for (float x = pos.x; x > 1.2f && x < W - 1.2f && n < 24; x += dir * 2f, n++) RaiseHandLater(x, false, 0.55f + n * 0.22f, 0.25f);
            if (HealthFraction <= 0.5f)
            {
                n = 0;
                for (float x = dir > 0 ? W - 1.6f : 1.6f; (x - pos.x) * dir > 0.7f && n < 24; x -= dir * 2f, n++) RaiseHandLater(x, false, 0.55f + n * 0.22f, 0.25f);
            }
            Sfx.Play("eclipse_tell", pos, 0.8f, 0.9f);
        }

        /// <summary>Its horns break off and fly out across the hall and back home to it, off the walls: one low (jump it),
        /// one high (stay down).</summary>
        void BrokenMoon(bool inB)
        {
            float floor = FloorOf(inB), x = ActorPos.x;
            int dir = Target != null && Target.pos.x >= x ? 1 : -1;
            var low = FireShot(new Vector2(x, floor + 0.1f), new Vector2(dir * 13f, 0f), moonHornId) as MoonHorn;
            var high = FireShot(new Vector2(x, floor + 1.25f), new Vector2(-dir * 13f, 0f), nightHornId) as MoonHorn;
            // (thrown together, opposite ways: the low one out at the player and back; the high one away first, so it comes back
            // past the player a good while after the low one - never both at once)
            foreach (var h in new[] { low, high }) if (h != null) { h.hang = 0.4f; h.Last(7f); h.Throw(); }
            Fx.Shake(0.4f);
            Sfx.Play("shatter", ActorPos, 0.9f, 0.7f);
        }

        // ------------------------------------------------------------------ between the phases

        void BeginPullDown()
        {
            phase = Phase.PullDown; phaseT = 0f; act = Act.Idle; fade = 1f;
            ClearShots();
            if (night != null) Fx.Text(new Vector2(nightAt.x, nightAt.y + size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
            Sfx.Play("eclipse_roar", pos, 0.9f, 0.7f);
            Fx.Shake(0.4f);
        }

        void TickPullDown(float dt, PlayerController p)
        {
            phaseT += dt;
            if (p != null && phaseT < 1f) p.Shove(Vector2.zero, 0.2f);       // (held fast)
            if (phaseT >= 0.15f && phaseT - dt < 0.15f && p != null)
            {
                // hands come up out of the floor at the player's feet and take hold
                for (int i = -1; i <= 1; i += 2)
                {
                    var h = World.SpawnById(handId, new Vector2(p.pos.x + i * 0.35f, FloorOf(false))) as BossShot;
                    if (h != null) { h.owner = this; h.vel = Vector2.zero; h.Last(0.9f); h.harmless = 5f; }
                }
            }
            if (phaseT >= 1f && phaseT - dt < 1f && p != null && M != null)
            {
                Vector2 to = new Vector2(Mathf.Clamp(p.pos.x, 2f, World.Grid.Width - 2f), FloorOf(true));
                p.WarpTo(to);
                Fx.Splash(new Vector2(p.pos.x, M.bLake + 1f), 16);
                LevelLighting.Flash(to, new Color(0.45f, 0.95f, 0.9f), 6f, 1.3f, 0.5f);
                Fx.Shake(0.5f);
                Sfx.Play("splash", to, 1f, 0.7f);
            }
            if (phaseT >= 1.7f) { phase = Phase.Night; act = Act.Rest; t = 1.2f; supportT = 3.5f; }
        }

        void BeginPullUp()
        {
            phase = Phase.PullUp; phaseT = 0f; act = Act.Idle;
            ClearShots();
            Sfx.Play("boss_roar_big", nightAt, 0.9f, 0.9f);
            Fx.Shake(0.5f);
        }

        void TickPullUp(float dt, PlayerController p)
        {
            phaseT += dt;
            if (p != null && phaseT < 1f) p.Shove(Vector2.zero, 0.2f);
            if (phaseT >= 0.9f && phaseT - dt < 0.9f && p != null && M != null)
            {
                // the light lifts the player back up into the world above
                Vector2 to = new Vector2(Mathf.Clamp(p.pos.x, 2f, World.Grid.Width - 2f), FloorOf(false));
                p.WarpTo(to);
                LevelLighting.Flash(to, new Color(1f, 0.92f, 0.7f), 7f, 1.4f, 0.6f);
                Sfx.Play("crystal_hum", to, 1f, 1.3f);
            }
            if (phaseT >= 1.4f) { phase = Phase.Merge; phaseT = 0f; }
        }

        const float MergeRise = 0.7f, MergeHold = 1.6f, MergeJoin = 2.4f, MergeSettle = 3f;
        /// <summary>The merging: the dark one comes up out of the face into the world above; the two float either side of the
        /// hall facing each other, raise their wings, glide together - and are one (a flash).</summary>
        void TickMerge(float dt)
        {
            phaseT += dt;
            float cx = (lx0 + lx1) * 0.5f, y = FloorOf(false) + hover;
            if (phaseT - dt <= 0f)
            {
                nightAt = new Vector2(cx + 4.5f, FloorOf(false) - 2f);
                Fx.Splash(new Vector2(cx + 4.5f, FloorOf(false)), 16);
                Sfx.Play("splash", nightAt, 1f, 0.8f);
            }
            if (phaseT < MergeRise)
            {
                pos = Vector2.MoveTowards(pos, new Vector2(cx - 4.5f, y), 9f * dt);
                nightAt = Vector2.MoveTowards(nightAt, new Vector2(cx + 4.5f, y), 7f * dt);
            }
            else if (phaseT < MergeHold) { pos = new Vector2(cx - 4.5f, y); nightAt = new Vector2(cx + 4.5f, y); }
            else if (phaseT < MergeJoin)
            {
                float k = Mathf.SmoothStep(0f, 1f, (phaseT - MergeHold) / (MergeJoin - MergeHold));
                pos = new Vector2(Mathf.Lerp(cx - 4.5f, cx, k), y);
                nightAt = new Vector2(Mathf.Lerp(cx + 4.5f, cx, k), y);
            }
            else if (phaseT - dt < MergeJoin)
            {
                if (night != null) { night.Fade(); night = null; }
                maxHealth = health = mergedHealth;
                size = new Vector2(size.x * 1.2f, size.y * 1.2f);
                pos = new Vector2(cx, y);
                Fx.Sparks(new Vector2(cx, y + 2.5f), new Color(0.6f, 1f, 0.95f), 30, 7f);
                Fx.Sparks(new Vector2(cx, y + 2.5f), new Color(1f, 0.92f, 0.6f), 30, 7f);
                LevelLighting.Flash(new Vector2(cx, y + 2.5f), Color.white, 10f, 1.8f, 0.8f);
                Fx.Shake(0.6f);
                Sfx.Play("eclipse_roar", pos, 1f, 0.9f);
            }
            else if (phaseT >= MergeSettle) { fade = 1f; phase = Phase.Eclipse; act = Act.Rest; t = 1f; }
        }

        /// <summary>The merging: the two are joined (the merged one's pictures from here).</summary>
        bool Joined => phase == Phase.Eclipse || (phase == Phase.Merge && phaseT >= MergeJoin);
        /// <summary>The merging: wings raised before they glide together.</summary>
        bool MergeRaise => phase == Phase.Merge && phaseT >= MergeRise && phaseT < MergeJoin;

        void ClearShots()
        {
            foreach (var e in World.Entities) if (e is BossShot s && !s.Dead && s.owner == (Entity)this) s.Despawn();
            pendingHands.Clear();
            songQueue.Clear();
            if (act == Act.SmitePillar || act == Act.SmiteWarn || act == Act.SmiteIn || act == Act.SmiteOut) fade = 1f;
        }

        // ------------------------------------------------------------------ the dark one, and the pictures

        void DriveNight(float dt)
        {
            if (night == null || night.Dead) return;
            if (phase == Phase.White || phase == Phase.PullDown)
            {
                // under the lake, it keeps to the player's side, floating
                var p = Target;
                float wantX = p != null ? Mathf.Clamp(p.pos.x, 3f, World.Grid.Width - 3f) : nightAt.x;
                if (nightAt == Vector2.zero) nightAt = night.pos;
                nightAt = new Vector2(Mathf.MoveTowards(nightAt.x, wantX, 1.6f * dt), Mathf.MoveTowards(nightAt.y, FloorOf(true) + hover, 2f * dt));
            }
            bool casting = (phase == Phase.Night && (act == Act.Cast || act == Act.Hands)) || MergeRaise;
            float seen = phase == Phase.Night ? fade : phase == Phase.Merge ? Mathf.Clamp01(phaseT / MergeRise) : 1f;
            night.Follow(nightAt, facing, seen, casting);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // the hands waiting to come up: their fingertips held through the face, then the hand claws up
            for (int i = pendingHands.Count - 1; i >= 0; i--)
            {
                var h = pendingHands[i];
                if (h == null || h.Dead) { pendingHands.RemoveAt(i); continue; }
                var an = h.GetComponentInChildren<SpriteAnimator>();
                var clip = an != null ? an.Current ?? an.initial : null;
                if (h.hang > 0f) { if (clip != null) an.SetFrame(clip, 0); continue; }
                {
                    if (clip != null) an.Play(clip, true);
                    Sfx.Play("snap", h.pos, 0.5f, 0.6f);
                    pendingHands.RemoveAt(i);
                }
            }
            if (sr == null) return;
            bool merged = Joined;
            var set = merged && mergedFrames != null && mergedFrames.Length >= 3 ? mergedFrames : frames;
            bool castingHere = (phase != Phase.Night && (act == Act.Cast || act == Act.SmiteWarn || act == Act.SmitePillar || act == Act.SweepHold || act == Act.SweepGo)) || MergeRaise;
            if (set != null && set.Length >= 3) sr.sprite = castingHere ? set[2] : set[(int)(Time.time * 2.5f) % 2];
            var c = sr.color; c.a = fade; sr.color = c;
            sr.flipX = false;
            sr.transform.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 1.8f) * 0.08f, 0f);
            if (pillar != null)
            {
                // the pillar opens out from a thread of light, holds, then thins and fades away (never cut on or off)
                bool on = act == Act.SmitePillar && phase != Phase.Night;
                pillarShow = Mathf.MoveTowards(pillarShow, on ? 1f : 0f, Time.deltaTime / (on ? 0.07f : 0.28f));
                pillar.enabled = pillarShow > 0.01f;
                if (pillar.enabled)
                {
                    float floor = FloorOf(false), top = pos.y + 0.6f;
                    pillar.transform.position = new Vector3(smiteX, (floor + top) * 0.5f, 0f);
                    float h = Mathf.Max(1f, top - floor);
                    float w = (0.2f + 0.8f * Mathf.SmoothStep(0f, 1f, pillarShow)) * (1f + 0.06f * Mathf.Sin(Time.time * 38f));
                    pillar.transform.localScale = new Vector3(w, h, 1f);
                    pillar.color = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, pillarShow));
                }
            }
        }

        protected override void Die(in DamageInfo d)
        {
            // (phase 1's bar run out is not a death - SecondLife takes the blow and the dark one is needed for the merging)
            if (phase == Phase.Eclipse && night != null && !night.Dead) night.Fade();
            base.Die(d);
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
        }
    }
}

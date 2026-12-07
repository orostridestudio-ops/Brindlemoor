using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Mirrormere's boss: the Twin Swan. A white swan swims on the lake in the middle of its hall, and in the world
    /// under the lake its shadow swims the same way (TwinSwanShadow). Blows on the swan glance off: only its shadow
    /// can be hurt - so the fight is fought from the other side of the lake. Now and then it dives and they change
    /// places: the swan below, the shadow above.
    /// Its moves (each with its warning):
    ///  - wing gust: it rears and spreads its wings ("!"), then beats them - a wind along the floors of its own world
    ///    drives whoever is there away from the lake (no harm);
    ///  - peck through the mirror: "!", then a beak of light stabs up out of the floor where the player stood (either
    ///    world): 1 harm - move on;
    ///  - feathers: it shakes, and feathers drift down slantwise over the player's world: 1 harm each - weave through;
    ///  - song: it sings ("!"), and every moon lamp's reflection in the hall gives out its wave at once (MoonBeam: a ring
    ///    warns how far it goes): step out of the rings.
    /// After each move it rests, drifting to the side of the lake where the player is: the shadow comes in reach then.
    /// Stomped on its shadow a third time in a row, the shadow beats its wings and throws the player off (1 harm).
    /// The hall has floors either side of the lake, no ledges: every move is dodged on the open floor.
    /// </summary>
    public class TwinSwan : Boss
    {
        public Sprite frame;
        public string shadowId = "twinswanshadow";
        public string featherId = "swanfeather";
        public Material beamMaterial;
        public float swimSpeed = 1.6f;
        [Tooltip("How far it sits in the lake (tiles): the part under the line is the lake's.")] public float dip = 0.45f;
        [Header("Moves")]
        public float gustWindup = 0.7f, gustTime = 1.4f, gustPush = 6f;
        public float peckWarn = 0.85f, peckTime = 0.25f, peckHeight = 2.6f;
        public int feathers = 5;
        public float featherSpeed = 3.4f;
        public float songWarn = 0.5f;
        public float diveTime = 0.55f;

        enum State { Swim, GustUp, Gust, PeckMark, Peck, Feathers, Song, DiveDown, DiveUp, Rest }
        State state;
        float t, lx0, lx1;
        int dir = 1, movesSinceDive;
        bool above = true;              // the swan's own body is in the world above (its shadow below)
        float nextDiveAt;
        TwinSwanShadow shadow;
        BeamVisual peckLine;
        Vector2 peckFoot;
        bool peckHit;
        float sink;                      // how far down it has sunk in a dive (0..3.2: under the line, out of sight)

        /// <summary>Tests: it does nothing of itself, only what MoveNow tells it.</summary>
        [System.NonSerialized] public bool holdMoves;
        public bool Above => above;
        public bool Resting => state == State.Rest || state == State.Swim;
        public bool Feathering => state == State.Feathers;
        public bool Singing => state == State.Song;
        public TwinSwanShadow Shadow => shadow;
        public bool Gusting => state == State.Gust;
        public bool PeckWarning => state == State.PeckMark;
        public bool Pecking => state == State.Peck;
        public bool Diving => state == State.DiveDown || state == State.DiveUp;
        public Vector2 PeckFoot => peckFoot;
        public override bool Attacking => false;
        public override bool IsStompable => false;
        public override bool CanBeHitByItems => false;
        protected override bool CanCrossMirror => false;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;
            var g = World.Grid;
            var m = g.mirror;
            // the lake it swims: the open cells of the shore's row either side of where it starts
            int row = m != null ? m.aLake : Mathf.FloorToInt(pos.y);
            int cx = Mathf.FloorToInt(pos.x), l = cx, r = cx;
            while (l > 1 && !g.IsSolid(l - 1, row)) l--;
            while (r < g.Width - 2 && !g.IsSolid(r + 1, row)) r++;
            lx0 = l; lx1 = r + 1;
            above = true;
            pos = new Vector2(Mathf.Clamp(pos.x, lx0 + 1.6f, lx1 - 1.6f), LakeY(true));
            state = State.Swim; t = 1.6f;
            nextDiveAt = 0.75f;
            var s = World.SpawnById(shadowId, ShadowAt()) as TwinSwanShadow;
            if (s != null) { shadow = s; s.owner = this; }
            peckLine = BeamVisual.Create(this, beamMaterial);
        }

        float LakeY(bool inA)
        {
            var m = World.Grid.mirror;
            float lake = m == null ? pos.y : inA ? m.aLake : m.bLake;
            return lake - dip - sink;
        }

        Vector2 ShadowAt() => new Vector2(pos.x, LakeY(!above));

        /// <summary>A blow on the shadow: it is the one that can be hurt.</summary>
        public bool HitShadow(in DamageInfo d) => !Diving && TakeHit(d, 1);

        public override bool TakeDamage(in DamageInfo d)
        {
            // the white swan turns every blow: a ping of light, nothing more
            if (d.type == DamageType.Whip || d.type == DamageType.Thrown || d.type == DamageType.Stomp)
            {
                Fx.Sparks(Center, new Color(0.9f, 0.95f, 1f), 5, 1.2f);
                Sfx.Play("clang", pos, 0.4f, 1.6f);
            }
            return false;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var m = World.Grid.mirror;
            var p = Target;
            t -= dt;
            switch (state)
            {
                case State.Swim:
                case State.Rest:
                {
                    // swims to and fro; resting, it drifts to the player's side of the lake (the shadow comes in reach)
                    float want = state == State.Rest && p != null ? Mathf.Clamp(p.pos.x, lx0 + 1.6f, lx1 - 1.6f) : (dir > 0 ? lx1 - 1.6f : lx0 + 1.6f);
                    if (state == State.Swim && Mathf.Abs(pos.x - want) < 0.1f) dir = -dir;
                    pos.x = Mathf.MoveTowards(pos.x, want, swimSpeed * (state == State.Rest ? 1.3f : 1f) * dt);
                    if (Mathf.Abs(want - pos.x) > 0.05f) facing = want > pos.x ? 1 : -1;
                    if (t <= 0f && !holdMoves) Choose(p);
                    break;
                }
                case State.GustUp:
                    if (t <= 0f) { state = State.Gust; t = gustTime; Sfx.Play("gust", pos, 0.8f, 0.8f); }
                    break;
                case State.Gust:
                    if (p != null && m != null && m.InB(p.pos.y) != above)
                    {
                        int away = p.pos.x >= pos.x ? 1 : -1;
                        float near = 1f - Mathf.Clamp01(Mathf.Abs(p.pos.x - pos.x) / 14f);
                        p.Push(away * gustPush * (0.4f + 0.6f * near) * dt);
                    }
                    if (Random.value < 0.4f) Fx.Dust(new Vector2(pos.x + Random.Range(-6f, 6f), LakeY(above) + dip + 1.2f), 1);
                    if (t <= 0f) EndMove();
                    break;
                case State.PeckMark:
                    if (t <= 0f) { state = State.Peck; t = peckTime; peckHit = false; Sfx.Play("snap", peckFoot, 0.8f, 0.7f); }
                    break;
                case State.Peck:
                    if (!peckHit && p != null && !p.DashSafe)
                    {
                        var r = p.Bounds;
                        if (r.xMax > peckFoot.x - 0.45f && r.xMin < peckFoot.x + 0.45f && r.yMin < peckFoot.y + peckHeight && r.yMax > peckFoot.y)
                        {
                            peckHit = true;
                            p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, new Vector2(Mathf.Sign(p.pos.x - peckFoot.x + 0.01f) * 4f, 6f), "the Twin Swan's beak"));
                        }
                    }
                    if (t <= 0f) EndMove();
                    break;
                case State.Feathers:
                case State.Song:
                    if (t <= 0f) EndMove();
                    break;
                case State.DiveDown:
                    sink = Mathf.Min(3.2f, sink + dt * 3.2f / diveTime);
                    if (t <= 0f)
                    {
                        above = !above;
                        state = State.DiveUp; t = diveTime;
                        Fx.Splash(new Vector2(pos.x, m != null ? m.aLake : pos.y), 12);
                        Sfx.Play("splash", pos, 0.9f, 0.8f);
                    }
                    break;
                case State.DiveUp:
                    sink = Mathf.Max(0f, sink - dt * 3.2f / diveTime);
                    if (t <= 0f) { sink = 0f; state = State.Rest; t = Rest(1.4f); }
                    break;
            }
            pos.y = LakeY(above);
            vel = Vector2.zero;
            if (shadow != null && !shadow.Dead) shadow.Follow(ShadowAt(), facing, Diving);
        }

        void Choose(PlayerController p)
        {
            if (p == null) { state = State.Swim; t = 1f; return; }
            // a dive when its strength falls past a quarter, or after a few moves
            if (HealthFraction <= nextDiveAt || movesSinceDive >= 4)
            {
                if (HealthFraction <= nextDiveAt) nextDiveAt -= 0.25f;
                movesSinceDive = 0;
                state = State.DiveDown; t = diveTime;
                Tell();
                Sfx.Play("splash", pos, 0.6f, 1.2f);
                return;
            }
            movesSinceDive++;
            bool lamps = false;
            foreach (var e in World.Entities) if (e is MoonBeam b && !b.Dead && !b.IsOut) { lamps = true; break; }
            Begin(lamps ? NextMove(0, 1, 2, 3) : NextMove(0, 1, 2), p);
        }

        /// <summary>Tests: a move now - 0 gust, 1 peck, 2 feathers, 3 song, 4 a dive.</summary>
        public void MoveNow(int k)
        {
            var p = Target;
            if (p == null) return;
            if (k == 4) { movesSinceDive = 0; state = State.DiveDown; t = diveTime; Tell(); return; }
            Begin(k, p);
        }

        void Begin(int k, PlayerController p)
        {
            var m = World.Grid.mirror;
            switch (k)
            {
                case 0:     // wing gust
                    state = State.GustUp; t = gustWindup;
                    Tell();
                    Sfx.Play("gust", pos, 0.6f, 1.3f);
                    break;
                case 1:     // peck through the mirror, under the player
                {
                    state = State.PeckMark; t = peckWarn;
                    peckFoot = FloorUnder(p);
                    Tell();
                    Sfx.Play("beam_charge", pos, 0.5f, 1.3f);
                    break;
                }
                case 2:     // feathers drift down over the player's world
                {
                    state = State.Feathers; t = 1.2f;
                    Tell();
                    bool inB = m != null && m.InB(p.pos.y);
                    float top = m == null ? p.pos.y + 7f : (inB ? m.bTop : m.aTop) - 1.5f;
                    int side = Random.value < 0.5f ? -1 : 1;
                    // the row of feathers starts upwind of the player (they drift over); kept inside the hall's walls
                    float span = (feathers - 1) * 2.6f, first = p.pos.x - span * 0.5f - side * 2.5f;
                    first = Mathf.Clamp(first, 1.6f, World.Grid.Width - 1.6f - span);
                    for (int i = 0; i < feathers; i++)
                    {
                        float x = first + i * 2.6f;
                        var f = FireShot(new Vector2(x, top - (i % 2) * 0.8f), new Vector2(side * featherSpeed * 0.65f, -featherSpeed), featherId);
                        if (f != null) f.lifetime = 6f;
                    }
                    Sfx.Play("gust", pos, 0.4f, 1.6f);
                    break;
                }
                default:    // song: every moon lamp below at once
                    state = State.Song; t = songWarn + 1.2f;
                    Tell();
                    Sfx.Play("beam_charge", pos, 0.9f, 0.8f);
                    foreach (var e in World.Entities) if (e is MoonBeam b && !b.Dead) b.Sing();
                    break;
            }
        }

        /// <summary>The floor under the player (or the lake's line, over the lake).</summary>
        Vector2 FloorUnder(PlayerController p)
        {
            var g = World.Grid;
            var m = g.mirror;
            int x = Mathf.FloorToInt(p.pos.x), y = Mathf.FloorToInt(p.pos.y + 0.1f);
            int lake = m == null ? 0 : m.InB(p.pos.y) ? m.bLake : m.aLake;
            while (y > lake && !g.IsSolid(x, y - 1)) y--;
            return new Vector2(p.pos.x, y);
        }

        void EndMove() { state = State.Rest; t = Rest(1.5f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frame != null) sr.sprite = frame;
            // wings up: it rears; a beat: it heaves; resting it bobs on the water
            if (sr != null && !Countering)
            {
                float bob = Mathf.Sin(Time.time * 2.2f) * 0.04f;
                var tr = sr.transform;
                if (state == State.GustUp) tr.localScale = new Vector3(1f + 0.08f * (1f - t / gustWindup), 1f + 0.14f * (1f - t / gustWindup), 1f);
                else if (state == State.Gust) tr.localScale = new Vector3(1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.time * 14f)), 1f, 1f);
                else tr.localScale = Vector3.one;
                tr.localPosition = new Vector3(0f, bob, 0f);
            }
            if (peckLine == null) return;
            // (the beak itself as it stabs: nothing shows where before - the "!" is the warning)
            if (state == State.Peck)
                peckLine.Show(peckFoot, peckFoot + new Vector2(0f, peckHeight), 0.5f, new Color(0.9f, 1f, 1f, 0.95f));
            else peckLine.Hide();
        }

        protected override void Die(in DamageInfo d)
        {
            if (shadow != null && !shadow.Dead) shadow.Fade();
            base.Die(d);
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (peckLine != null) Destroy(peckLine.gameObject);
        }
    }
}

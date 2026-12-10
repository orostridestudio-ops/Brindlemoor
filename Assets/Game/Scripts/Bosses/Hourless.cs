using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours' boss (fought when the area comes first or second): the Hourless - a tall figure of sand under a
    /// hood of night, the halo of the twelve hours behind its head, and after it, faint, itself a moment ago. Every move
    /// shows a "!" over its head first; touching it does nothing. Its moves (more to come, one at a time):
    ///  - The wall of sand: it leaps and comes down, and a wave of sand runs out along the floor both ways (1): dash
    ///    through it. Come down, it stands a moment ('spentTime') - the time to strike it.
    ///  - Time bombs: it throws one (raging, three) ball of night glass that turns as it flies - where the player is
    ///    (raging, also ahead of and behind where the player is going). Each shows the reach of its blast on the floor, then bursts into a ring
    ///    where time stands still (frozen a moment) and cold knives go at its middle (TimeBomb).
    ///  - The clock: a faint clock face shows behind it, its two hands pinned at its chest - the long one (gold) sweeps
    ///    round slow, the short one (night) quick the other way (1). Keep out of their reach, or dash through. A pebble
    ///    that meets a hand is knocked away. Then straight on to its next move: no rest after it.
    ///  - The rain of hourglasses: arms up, it brings little hourglasses down from the ceiling one after another round the
    ///    player, a star of light on the floor where each will land (1 to whoever it falls on). Then it is spent
    ///    ('rainSpent') - the time to strike it.
    /// </summary>
    public class Hourless : Boss
    {
        [Tooltip("Standing, throwing, arms up, drawn back, the blow down.")] public Sprite[] frames;
        public float tellTime = 0.7f;
        public float spentTime = 0.8f;
        public float idleTime = 0.6f;
        public float driftSpeed = 2.2f;
        [Header("The wall of sand")]
        public float leapSpeed = 13f;
        public float waveSpeed = 9f;
        [Header("Time bombs")]
        public string bombId = "timebomb";
        public int bombs = 1, bombsRaging = 3;
        public float bombFlight = 0.9f;
        [Tooltip("How far apart the bombs land (tiles).")] public float bombSpacing = 3f;
        public float throwPose = 0.5f;
        [Header("The clock")]
        public Sprite dialSprite, longHandSprite, shortHandSprite;
        public float longHand = 6.5f, shortHand = 3.5f;
        [Tooltip("Seconds for one turn of each hand (the short one turns the other way).")] public float longTurn = 2.4f, shortTurn = 1.2f;
        public float clockTime = 3f, clockTimeRaging = 4f, ragingQuicker = 1.3f;
        [Tooltip("From its feet to the pin of the hands (its chest), tiles.")] public float pinHeight = 3.2f;
        public float afterClock = 0.4f;
        [Header("The rain of hourglasses")]
        public string glassId = "hourglassdrop";
        public int glasses = 20, glassesRaging = 25;
        public float glassEvery = 0.25f, glassEveryRaging = 0.2f;
        [Tooltip("How far to each side of the player they may come down (tiles).")] public float glassSpread = 2.5f;
        public float rainSpent = 1.2f;

        public enum State { Idle, Tell, Leap, Waves, Throw, Spent, Clock, Rain }
        public enum Move { Wave, Bombs, Clock, Rain }
        State state;
        Move move;
        float timer, angL, angS, dialShow;
        int rainLeft;
        SpriteRenderer dial, handL, handS;
        readonly SpriteRenderer[] trail = new SpriteRenderer[2];
        struct Past { public Vector3 at; public Sprite pic; public bool flip; public float time; }
        readonly List<Past> past = new List<Past>();
        float clock;

        public State Now => state;
        public Move Doing => move;
        public bool Raging => HealthFraction < 0.5f;
        public float Left => timer;
        /// <summary>Tests: it picks no move of its own (MoveNow starts one).</summary>
        [System.NonSerialized] public bool holdMoves;
        /// <summary>Tests: blows of its own (the hands of its clock) that reached the player, and pebbles they knocked away.</summary>
        [System.NonSerialized] public int hitsOnPlayer, pebblesKnocked;
        public Vector2 Pin => new Vector2(pos.x, pos.y + pinHeight);
        public float LongReach => longHand;
        public float LongAngle => angL;
        public override bool Attacking => state == State.Clock;
        public override int ContactDamage => 0;

        public void MoveNow(Move m) { Begin(m); }

        public override void OnSpawn()
        {
            base.OnSpawn();
            state = State.Idle; timer = 1.5f;
            past.Clear(); clock = 0f;
            if (sr == null) return;
            if (dial == null)
            {
                dial = Child("dial", dialSprite, sr.sortingOrder - 3, transform);
                handL = Child("long", longHandSprite, sr.sortingOrder + 2, transform);
                handS = Child("short", shortHandSprite, sr.sortingOrder + 1, transform);
            }
            for (int i = 0; i < trail.Length; i++)
                if (trail[i] == null)
                {
                    var go = new GameObject("past" + i); go.transform.SetParent(transform.parent, false);
                    trail[i] = go.AddComponent<SpriteRenderer>();
                    trail[i].sharedMaterial = sr.sharedMaterial; trail[i].sortingLayerID = sr.sortingLayerID; trail[i].sortingOrder = sr.sortingOrder - 1 - i;
                }
        }

        SpriteRenderer Child(string name, Sprite s, int order, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = order; r.enabled = false;
            return r;
        }

        void OnDestroy()
        {
            foreach (var t in trail) if (t != null) Destroy(t.gameObject);
        }

        protected override void OnGreedyStomp(PlayerController p, int away)
        {
            p.Shove(new Vector2(away * 10f, 9f), 0.4f);
            Fx.Dust(pos + Vector2.up * 4f, 10);
            Sfx.Play("sand_sink", pos, 1f, 0.7f);
        }

        void Begin(Move m)
        {
            move = m; state = State.Tell; timer = tellTime; vel.x = 0f;
            Tell(); Sfx.Play("boss_roar", pos, 0.7f, 0.8f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            clock += dt;
            if (HoldCounterPose(dt)) return;
            var p = Target;
            timer -= dt;
            switch (state)
            {
                case State.Idle:
                {
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    float dx = p != null ? p.pos.x - pos.x : 0f;
                    float want = Mathf.Abs(dx) > 7f ? Mathf.Sign(dx) : Mathf.Abs(dx) < 4f ? -Mathf.Sign(dx) : 0f;
                    vel.x = Mathf.MoveTowards(vel.x, want * driftSpeed, 8f * dt);
                    if (timer <= 0f && p != null && grounded && !holdMoves) Begin((Move)NextMove(0, 1, 2, 3));
                    break;
                }
                case State.Tell:
                    vel.x = 0f;
                    if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
                    if (timer <= 0f)
                    {
                        if (move == Move.Wave) { state = State.Leap; timer = 1.2f; vel = new Vector2(0f, leapSpeed); grounded = false; Sfx.Play("whip", pos, 0.9f, 0.6f); }
                        else if (move == Move.Rain) { state = State.Rain; timer = 0.1f; rainLeft = Raging ? glassesRaging : glasses; Sfx.Play("tick", pos, 1f, 0.45f); }
                        else if (move == Move.Clock) { state = State.Clock; timer = Raging ? clockTimeRaging : clockTime; angL = 90f; angS = 90f; dialShow = 0f; Sfx.Play("tick", pos, 1f, 0.5f); }
                        else Throw(p);
                    }
                    break;
                case State.Leap:
                    if (grounded && vel.y <= 0f && timer < 0.4f)
                    {
                        // down: the wall of sand runs out both ways
                        Fx.Shake(0.6f); Sfx.Play("thud", pos, 1f, 0.6f);
                        Shockwave(waveSpeed, new Color(1f, 0.8f, 0.4f));
                        state = State.Waves; timer = 0.3f;          // (one wave, raging or not)
                    }
                    break;
                case State.Waves:
                    vel.x = 0f;
                    if (timer <= 0f) { state = State.Spent; timer = spentTime; }
                    break;
                case State.Throw:
                    vel.x = 0f;
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.Spent:
                    vel.x = 0f;
                    if (timer <= 0f) { state = State.Idle; timer = Rest(idleTime); }
                    break;
                case State.Rain:
                    vel.x = 0f;
                    if (timer <= 0f)
                    {
                        if (rainLeft > 0) { rainLeft--; DropGlass(p); timer = Raging ? glassEveryRaging : glassEvery; }
                        else if (!AnyGlassFalling()) { state = State.Spent; timer = rainSpent; }
                    }
                    break;
                case State.Clock:
                {
                    vel.x = 0f;
                    float k = Raging ? ragingQuicker : 1f;
                    angL -= 360f / longTurn * k * dt; angS += 360f / shortTurn * k * dt;
                    dialShow = Mathf.MoveTowards(dialShow, timer > 0.25f ? 1f : 0f, dt * 4f);
                    if (p != null && !p.IsDead && !p.DashSafe && (HandTouches(p.Bounds, angL, longHand, 0.4f) || HandTouches(p.Bounds, angS, shortHand, 0.35f)))
                        if (p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, new Vector2(p.pos.x >= pos.x ? 6f : -6f, 6f), "the hands of the Hourless"))) hitsOnPlayer++;
                    // a pebble that meets a hand is knocked away
                    foreach (var e in World.Entities)
                        if (e is PebbleShot ps && !ps.Dead && (HandTouches(ps.Bounds, angL, longHand, 0.35f) || HandTouches(ps.Bounds, angS, shortHand, 0.35f)))
                        {
                            Fx.Sparks(ps.Center, new Color(1f, 0.85f, 0.5f), 5, 3f); Sfx.Play("metal_clank", ps.pos, 0.5f, 1.6f);
                            ps.Despawn(); pebblesKnocked++;
                        }
                    if (timer <= 0f) { dialShow = 0f; state = State.Idle; timer = afterClock; }
                    break;
                }
            }
            StepPhysics(dt, gravity);
        }

        /// <summary>Its time bomb: one where the player is (raging, three: one where the player is, one ahead of where
        /// the player is going, one behind).</summary>
        void Throw(PlayerController p)
        {
            state = State.Throw; timer = throwPose;
            if (p == null) return;
            int dir = Mathf.Abs(p.vel.x) > 0.5f ? (p.vel.x > 0f ? 1 : -1) : p.facing;
            var offsets = Raging ? new[] { 0f, 1f, -1f } : new[] { 0f };
            int n = Mathf.Min(offsets.Length, Raging ? bombsRaging : bombs);
            var g = World.Grid;
            Vector2 hand = new Vector2(pos.x + facing * 1.6f, pos.y + 4.6f);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Clamp(p.pos.x + offsets[i] * dir * bombSpacing, 2.5f, g.Width - 2.5f);
                float y = FloorUnder(x, p.pos.y + 0.5f);
                if (World.SpawnById(bombId, hand) is TimeBomb b) b.Throw(hand, new Vector2(x, y), bombFlight + i * 0.12f, this);
            }
            Sfx.Play("whip", pos, 0.8f, 1.2f);
        }

        /// <summary>One of the rain: from the ceiling over a spot near the player.</summary>
        void DropGlass(PlayerController p)
        {
            if (p == null) return;
            var g = World.Grid;
            float x = Mathf.Clamp(p.pos.x + Random.Range(-glassSpread, glassSpread), 1.6f, g.Width - 1.6f);
            int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(p.pos.y) + 1;
            while (y < g.Height - 1 && !g.IsSolid(cx, y + 1)) y++;
            if (World.SpawnById(glassId, new Vector2(x, y - 1.2f)) is HourglassDrop d) d.owner = this;
        }

        bool AnyGlassFalling()
        {
            foreach (var e in World.Entities) if (e is HourglassDrop d && !d.Dead && !d.Broken) return true;
            return false;
        }

        /// <summary>A hand of the clock (from the pin, at 'deg', 'len' long, 'half' thick) touches the rect.</summary>
        public bool HandTouches(Rect r, float deg, float len, float half)
        {
            Vector2 a = Pin, b = a + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * len;
            for (float x = r.xMin; x <= r.xMax + 0.001f; x += r.width / 3f)
                for (float y = r.yMin; y <= r.yMax + 0.001f; y += r.height / 3f)
                {
                    var q = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(q - a, b - a) / (b - a).sqrMagnitude);
                    if ((a + (b - a) * t - q).sqrMagnitude < half * half) return true;
                }
            return false;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (dial != null)
            {
                bool show = state == State.Clock;
                dial.enabled = handL.enabled = handS.enabled = show;
                if (show)
                {
                    var pin = new Vector3(0f, pinHeight, 0f);
                    dial.transform.localPosition = pin;
                    dial.transform.localScale = Vector3.one * (longHand * 2f + 0.6f) / Mathf.Max(0.01f, dialSprite != null ? dialSprite.bounds.size.x : 1f);
                    dial.color = new Color(1f, 1f, 1f, 0.5f * dialShow);
                    handL.transform.localPosition = pin; handL.transform.localRotation = Quaternion.Euler(0f, 0f, angL);
                    handL.transform.localScale = Vector3.one * longHand / Mathf.Max(0.01f, longHandSprite != null ? longHandSprite.bounds.size.x : 1f);
                    handS.transform.localPosition = pin; handS.transform.localRotation = Quaternion.Euler(0f, 0f, angS);
                    handS.transform.localScale = Vector3.one * shortHand / Mathf.Max(0.01f, shortHandSprite != null ? shortHandSprite.bounds.size.x : 1f);
                    handL.color = handS.color = new Color(1f, 1f, 1f, Mathf.Clamp01(dialShow * 1.5f));
                }
            }
            if (frames != null && frames.Length >= 5)
                sr.sprite = state == State.Tell ? (move == Move.Wave ? frames[3] : frames[2])
                          : state == State.Leap ? frames[2]
                          : state == State.Waves ? frames[4]
                          : state == State.Throw ? frames[1]
                          : state == State.Clock || state == State.Rain ? frames[2]
                          : frames[0];
            // spent: its halo dims, its sand greys
            sr.color = state == State.Spent ? new Color(0.62f, 0.6f, 0.65f) : Color.white;
            // after it, faint: itself a moment ago and a moment before that
            past.Add(new Past { at = transform.position, pic = sr.sprite, flip = sr.flipX, time = clock });
            while (past.Count > 2 && past[0].time < clock - 0.5f) past.RemoveAt(0);
            for (int i = 0; i < trail.Length; i++)
            {
                if (trail[i] == null) continue;
                float ago = 0.14f * (i + 1);
                Past m = past[0];
                for (int k = past.Count - 1; k >= 0; k--) if (past[k].time <= clock - ago) { m = past[k]; break; }
                bool show = (m.at - transform.position).sqrMagnitude > 0.01f;
                trail[i].enabled = show;
                if (!show) continue;
                trail[i].transform.position = m.at; trail[i].sprite = m.pic; trail[i].flipX = m.flip;
                trail[i].color = new Color(0.62f, 0.72f, 1f, i == 0 ? 0.32f : 0.18f);
            }
        }
    }
}

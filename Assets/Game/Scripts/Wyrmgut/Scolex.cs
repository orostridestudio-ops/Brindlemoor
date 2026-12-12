using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut's boss: the Scolex, a great tapeworm queen living under the floor of her hall. Three holes lie along the
    /// floor (one under where she is placed, the others 'holeSpacing' cells either side); only her holes show while she
    /// moves under the floor. Touching her does nothing. Her round, over and over:
    /// - Rise: a "!" over one of her holes (the one nearest the player that her lash reaches them from) and it quivers;
    ///   then her head bursts up out of it (2 to whoever stands over the hole: step off it).
    /// - Lash: she rears back, a "!" over her head (the tell), and lashes out low along the floor towards the player,
    ///   'lashReach' cells (2): jump it, or be out of its reach.
    /// - Spent: she lies out along the floor after the lash, hooks slack - the time to strike her (the player's blows only
    ///   count then; a bomb hurts her whenever she is out of her holes). Every blow sheds a segment of her: it crawls about,
    ///   harmless, and two blows break it.
    /// - Double lash (below half health, now and then): her tail comes up out of another hole first, with its own "!",
    ///   rears and lashes (1) - then her head does, a beat later. Each dodged in turn.
    /// </summary>
    public class Scolex : Boss
    {
        [Header("Holes")]
        [Tooltip("Cells between her holes (one under where she is placed, one either side).")] public float holeSpacing = 9f;
        public Sprite holeSprite;
        [Header("Rise")]
        [Tooltip("The \"!\" over the hole and its quiver before she bursts up.")] public float warnTime = 0.6f;
        public float riseTime = 0.25f;
        [Tooltip("How high over the hole her rise reaches.")] public float riseHeight = 3f;
        public int riseDamage = 2;
        [Header("Lash")]
        [Tooltip("Reared back, the \"!\" over her head.")] public float tellTime = 0.55f;
        public float lashTime = 0.2f;
        [Tooltip("Cells from her hole her lash reaches along the floor.")] public float lashReach = 5f;
        [Tooltip("How high above the floor the lash reaches (a jump clears it).")] public float lashHeight = 1f;
        public int lashDamage = 2;
        [Header("Openings")]
        [Tooltip("Lying out after the lash: the opening.")] public float spentTime = 0.8f;
        public float sinkTime = 0.3f;
        [Tooltip("Under the floor between two rounds (shortened as the fight goes on).")] public float underTime = 1f;
        [Header("Double lash")]
        [Tooltip("Seconds after her tail starts coming up that her head's \"!\" shows.")] public float doubleGap = 1.1f;
        public string tailId = "scolextail";
        [Header("Shed segments")]
        public string segmentId = "proglottid";
        [Tooltip("Most segments of her on the floor at once.")] public int maxSegments = 8;
        [Tooltip("How hard a shed segment is flung up out of her (it lands clear of her body, where it can be seen).")] public Vector2 shedFling = new Vector2(4.5f, 15f);
        [Tooltip("Pictures: in her hole, rising, reared (the tell), lashing, spent.")] public Sprite[] frames;

        public enum State { Under, Warn, Rise, Tell, Lash, Spent, Sink }
        public State Now { get; private set; }
        float timer, floorY;
        int hole;                               // the hole she is in (index into holes)
        readonly List<float> holes = new List<float>();
        SpriteRenderer[] holeRenderers;
        bool struck, doubled;
        float lashOut;                          // how far the lash has reached (0..1)
        ScolexTail tail;

        /// <summary>Tests: no round of her own choosing; RiseAt starts one.</summary>
        [System.NonSerialized] public bool holdMoves;
        public IReadOnlyList<float> Holes => holes;
        public int Hole => hole;
        public float FloorY => floorY;
        public bool Warning => Now == State.Warn;
        public bool Rising => Now == State.Rise;
        public bool Telling => Now == State.Tell;
        public bool Lashing => Now == State.Lash;
        public bool Spent => Now == State.Spent;
        public bool OutOfHole => Now == State.Rise || Now == State.Tell || Now == State.Lash || Now == State.Spent;
        public ScolexTail Tail => tail != null && !tail.Dead ? tail : null;
        public int ShedCount { get; private set; }
        public override bool Attacking => false;              // the rise and the lash do the harm, never a touch
        public override int ContactDamage => 0;
        public override bool IsStompable => Now == State.Spent;
        public override bool CanBeHitByItems => OutOfHole && !Dead;
        float HoleX => holes.Count > 0 ? holes[hole] : pos.x;
        /// <summary>Where her rise hurts: over her hole.</summary>
        public Rect RiseRect => new Rect(HoleX - 1.1f, floorY, 2.2f, riseHeight);
        /// <summary>Where her lash hurts: the part of it that is out, low along the floor from her hole.</summary>
        public Rect LashRect
        {
            get
            {
                float reach = lashReach * lashOut;
                return new Rect(facing > 0 ? HoleX + 0.2f : HoleX - 0.2f - reach, floorY, reach, lashHeight);
            }
        }

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            floorY = pos.y;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (Dead) return;
            floorY = pos.y;
            FindHoles();
            hole = holes.Count / 2;
            Now = State.Under; timer = 1.5f;
            Place();
        }

        /// <summary>Her three holes: under where she was placed and 'holeSpacing' either side, wherever there is floor.</summary>
        void FindHoles()
        {
            holes.Clear();
            var g = World.Grid;
            int fy = Mathf.RoundToInt(floorY);
            foreach (float dx in new[] { -holeSpacing, 0f, holeSpacing })
            {
                int x = Mathf.FloorToInt(pos.x + dx);
                if (x < 1 || x > g.Width - 2) continue;
                if (g.IsSolid(x, fy - 1) && g.IsEmpty(x, fy)) holes.Add(x + 0.5f);
            }
            if (holes.Count == 0) holes.Add(pos.x);
            if (holeRenderers != null) foreach (var r in holeRenderers) if (r != null) Destroy(r.gameObject);
            holeRenderers = new SpriteRenderer[holes.Count];
            for (int i = 0; i < holes.Count; i++)
            {
                var go = new GameObject("Hole" + i);
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = holeSprite;
                if (sr != null) { r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1; r.sharedMaterial = sr.sharedMaterial; }
                holeRenderers[i] = r;
            }
        }

        /// <summary>Her hitbox where she is: over her hole while she stands up out of it, along the floor while she lies out.</summary>
        void Place()
        {
            float hx = HoleX;
            Vector2 at; Vector2 sz;
            if (Now == State.Lash || Now == State.Spent || Now == State.Sink)
            {
                float reach = Now == State.Lash ? Mathf.Max(0.6f, lashReach * lashOut) : lashReach;
                at = new Vector2(hx + facing * reach * 0.5f, floorY); sz = new Vector2(reach + 0.6f, 1.2f);
            }
            else if (Now == State.Rise || Now == State.Tell) { at = new Vector2(hx, floorY); sz = new Vector2(1.6f, 3.4f); }
            else { at = new Vector2(hx, floorY); sz = new Vector2(1f, 0.3f); }
            bool jump = (at - pos).sqrMagnitude > 0.0001f;
            pos = at; size = sz;
            if (jump) prevPos = pos;
            vel = Vector2.zero;
        }

        /// <summary>Starts a round at a hole now (tests; and her own choosing). 'withTail': her tail comes up first at another hole.</summary>
        public void RiseAt(int h, bool withTail = false)
        {
            hole = Mathf.Clamp(h, 0, holes.Count - 1);
            doubled = false;
            if (withTail && holes.Count > 1) StartTail();
            Now = State.Warn; timer = warnTime + (doubled ? doubleGap : 0f);
            if (!doubled) WarnAtHole();
            Place();
        }

        void WarnAtHole()
        {
            Fx.Text(new Vector2(HoleX, floorY + 1.1f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
            Sfx.Play("crawl", new Vector2(HoleX, floorY), 0.8f, 0.6f);
        }

        /// <summary>The hole her lash reaches the player from: the nearest one with the player in reach and room to lash
        /// that way; standing over a hole, now and then that one (her rise is for whoever stands there).</summary>
        int PickHole(PlayerController p)
        {
            int best = 0; float bestD = float.MaxValue;
            for (int i = 0; i < holes.Count; i++)
            {
                float d = Mathf.Abs(p.pos.x - holes[i]);
                if (d < 1.1f && Random.value < 0.5f) return i;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        void StartTail()
        {
            var p = Target;
            float px = p != null ? p.pos.x : pos.x;
            // the tail's hole: another one than the head's, nearest the player
            int th = -1; float bd = float.MaxValue;
            for (int i = 0; i < holes.Count; i++)
            {
                if (i == hole) continue;
                float d = Mathf.Abs(px - holes[i]);
                if (d < bd) { bd = d; th = i; }
            }
            if (th < 0) return;
            var t = World.SpawnById(tailId, new Vector2(holes[th], floorY)) as ScolexTail;
            if (t == null) return;
            tail = t;
            t.Arm(this, th, holes[th], floorY, px >= holes[th] ? 1 : -1);
            doubled = true;
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            if (HoldCounterPose(dt, false)) return;
            var p = Target;
            timer -= dt;
            switch (Now)
            {
                case State.Under:
                    if (timer > 0f || p == null || holdMoves) break;
                    {
                        bool low = HealthFraction < 0.5f;
                        int pick = low ? NextMove(0, 0, 1) : 0;
                        RiseAt(PickHole(p), low && pick == 2);
                    }
                    break;
                case State.Warn:
                    if (doubled && timer <= warnTime && timer + dt > warnTime) WarnAtHole();     // her head's "!" a beat after her tail's
                    if (timer <= warnTime && World.Frame % 4 == 0) Fx.Dust(new Vector2(HoleX + Random.Range(-0.6f, 0.6f), floorY), 1);
                    if (timer <= 0f)
                    {
                        Now = State.Rise; timer = riseTime; struck = false;
                        if (p != null) facing = p.pos.x >= HoleX ? 1 : -1;
                        Fx.Dust(new Vector2(HoleX, floorY), 8); Fx.Shake(0.2f);
                        Sfx.Play("crawl", pos, 1f, 0.8f);
                        Place();
                    }
                    break;
                case State.Rise:
                    if (!struck && p != null && !p.IsDead && RiseRect.Overlaps(p.Bounds))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(riseDamage, DamageType.Contact, this, new Vector2((p.pos.x >= HoleX ? 1 : -1) * 6f, 8f), displayName));
                    }
                    if (timer <= 0f)
                    {
                        Now = State.Tell; timer = tellTime;
                        if (p != null) facing = p.pos.x >= HoleX ? 1 : -1;
                        if (!RoomToLash(facing) && RoomToLash(-facing)) facing = -facing;
                        Tell();
                        Sfx.Play("hiss", pos, 0.9f, 0.6f);
                        Place();
                    }
                    break;
                case State.Tell:
                    if (timer <= 0f) { Now = State.Lash; timer = lashTime; lashOut = 0f; struck = false; Sfx.Play("whip", pos, 1f, 0.5f); }
                    break;
                case State.Lash:
                    lashOut = 1f - Mathf.Clamp01(timer / lashTime);
                    Place();
                    if (!struck && p != null && !p.IsDead && LashRect.Overlaps(p.Bounds))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(lashDamage, DamageType.Contact, this, new Vector2(facing * 7f, 5f), displayName));
                    }
                    if (timer <= 0f)
                    {
                        lashOut = 1f;
                        Now = State.Spent; timer = spentTime;
                        Fx.Dust(new Vector2(HoleX + facing * lashReach, floorY), 8); Fx.Shake(0.3f);
                        Sfx.Play("thud", pos, 0.9f, 0.7f);
                        Place();
                    }
                    break;
                case State.Spent:
                    if (timer <= 0f) { Now = State.Sink; timer = sinkTime; Sfx.Play("crawl", pos, 0.7f, 0.9f); }
                    break;
                case State.Sink:
                    if (timer <= 0f) { Now = State.Under; timer = Rest(underTime); Place(); }
                    break;
            }
        }

        /// <summary>Open floor all along her lash that way.</summary>
        public bool RoomToLash(int dir)
        {
            var g = World.Grid;
            int y = Mathf.FloorToInt(floorY + 0.05f);
            for (float k = 1f; k <= lashReach; k += 1f)
            {
                int x = Mathf.FloorToInt(HoleX + dir * k);
                if (g.IsSolid(x, y)) return false;
            }
            return true;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            bool fromPlayer = d.type == DamageType.Whip || d.type == DamageType.Stomp || d.type == DamageType.Thrown;
            if (fromPlayer && Now != State.Spent) return false;            // only lying out after a lash do her blows count
            if (!fromPlayer && !OutOfHole) return false;                    // down her holes nothing reaches her
            return base.TakeDamage(d);
        }

        /// <summary>A blow on her tail lying out is a blow on her.</summary>
        public bool TakeTailHit(in DamageInfo d) => !Dead && base.TakeDamage(d);

        protected override void OnHurt(in DamageInfo d)
        {
            base.OnHurt(d);
            Shed(d.source != null ? d.source.pos.x : pos.x);
        }

        /// <summary>A segment of her comes away where she was struck and is flung up into the air, to land clear of her
        /// body (lying on the floor she would hide it) and crawl off (maxSegments at most).</summary>
        void Shed(float x)
        {
            int alive = 0;
            foreach (var e in World.Entities) if (e is Proglottid pg && !pg.Dead) alive++;
            if (alive >= maxSegments) return;
            float sx = Mathf.Clamp(x, pos.x - size.x * 0.5f + 0.3f, pos.x + size.x * 0.5f - 0.3f);
            var s = World.SpawnById(segmentId, new Vector2(sx, floorY + 0.9f)) as Enemy;
            if (s == null) return;
            s.summoned = true;
            // thrown out past whichever end of her body is nearer, so it comes down on open floor
            float mid = pos.x;
            int side = sx >= mid ? 1 : -1;
            if (Random.value < 0.3f) side = -side;
            s.vel = new Vector2(side * shedFling.x * Random.Range(0.8f, 1.2f), shedFling.y * Random.Range(0.9f, 1.1f));
            s.grounded = false;
            Fx.Blood(new Vector2(sx, floorY + 0.8f), bloodColor, 4);
            ShedCount++;
        }

        protected override void Die(in DamageInfo d)
        {
            if (tail != null && !tail.Dead) tail.Despawn();
            foreach (var e in World.Entities) if (e is Proglottid pg && !pg.Dead) pg.Despawn();
            Place();
            base.Die(d);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 5) return;
            int f;
            switch (Now)
            {
                case State.Rise: f = 1; break;
                case State.Tell: f = 2; break;
                case State.Lash: f = 3; break;
                case State.Spent: f = 4; break;
                case State.Sink: f = 1; break;
                default: f = 0; break;
            }
            sr.sprite = frames[f];
            sr.enabled = Now != State.Under;
            // her picture stands on her hole wherever her hitbox is (it lies along the floor while she is out)
            float shake = Now == State.Warn && timer <= warnTime ? Mathf.Sin(Time.time * 60f) * 0.04f : Now == State.Tell ? (World.Frame % 4 < 2 ? 0.03f : -0.03f) : 0f;
            var tr = sr.transform;
            tr.position = new Vector3(HoleX + shake, transform.position.y, tr.position.z);
            if (holeRenderers != null)
                for (int i = 0; i < holeRenderers.Length; i++)
                {
                    var r = holeRenderers[i];
                    if (r == null) continue;
                    r.transform.position = new Vector3(holes[i], floorY, transform.position.z);
                    bool mine = i == hole && Now != State.Under;
                    bool tails = tail != null && !tail.Dead && tail.HoleIndex == i;
                    r.enabled = !mine && !tails && !Dead;
                }
        }
    }
}

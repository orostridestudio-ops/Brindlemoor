using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut's late boss: the Wyrmheart, the great heart of the sleeping worm, hung from the roof of its hall by its vessels
    /// over the middle of the floor; on each side wall a vein grows, the two level with each other. Its body takes no harm. After
    /// every three moves it is spent (pale, sagging) and one of its four valves opens: a thick flap lolls down to within a
    /// blade's reach of the floor - blows on it are blows on the heart, and 'valveHits' points break the valve. Four broken
    /// valves and it is dead. A bomb or something thrown at an open flap counts too. Touching it does nothing. Its moves, in
    /// random order, each with a "!" over it:
    /// - Beat: it draws in, then beats - a flesh wave runs along the floor both ways (2): jump it. Wounded (below half), now
    ///   and then it beats twice (arrhythmia).
    /// - Spurt: one of the two veins (either side, at random) swells and shakes with a "!" over it (pinned to the edge of
    ///   the screen when the vein is off it, at the height of its stream) - then it shoots a stream of blood that flies
    ///   across the hall like a shot (1): seen coming, crouch under it or jump it. Wounded, the other vein shoots too, a
    ///   moment later, with its own "!".
    /// - Pump: it lets two white blood cells loose (three at most).
    /// - Clots: it flings three clots in arcs onto where the player stands and three cells either side (1): step into a gap.
    /// - Draw: it draws blood back into itself for a while, pulling the player towards it (running against it is half speed)
    ///   - then beats at once.
    /// - Flatline (below a third, twice at most): it stops - the hall goes dark and still - then beats three times running, each
    ///   wave faster: three jumps. Then it lies spent longer, with two valves open.
    /// </summary>
    public class Wyrmheart : Boss
    {
        [Header("Valves")]
        [Tooltip("Points of harm that break a valve (four valves: its health is four times this).")] public int valveHits = 5;
        public string valveId = "heartvalve";
        [Tooltip("Moves between two spells of being spent.")] public int movesPerSpent = 3;
        [Tooltip("Spent, a valve open: the opening.")] public float spentTime = 2f;
        public float flatSpentTime = 3f;
        [Header("Tempo")]
        public float tellTime = 0.6f;
        public float idleTime = 1f;
        [Header("Beat")]
        public float waveSpeed = 8f;
        [Tooltip("Wounded: the chance a beat comes twice, this far apart.")] public float doubleChance = 0.4f;
        public float doubleGap = 0.8f;
        [Header("Spurt")]
        [Tooltip("How fast a stream of blood flies across the hall (cells/s).")] public float jetSpeed = 12f;
        [Tooltip("How long a stream is (cells): it passes a spot in about length / speed seconds.")] public float jetLength = 3.5f;
        [Tooltip("Wounded: the second vein's tell, after the first shoots.")] public float spurtGap = 0.7f;
        public int spurtDamage = 1;
        [Tooltip("Height of a stream's middle over the floor: the spurting vein's own (crouch under it, or jump it).")] public float jetHeight = 0.81f;
        [Tooltip("The veins (beating, beating, swollen, shooting) - one on each side wall, level with each other; a stream's length.")] public Sprite[] veinFrames, jetFrames;
        [Header("Pump")]
        public string cellId = Gut.CellId;
        public int maxCells = 3;
        [Header("Clots")]
        public string clotId = "clot";
        public float clotFlight = 1f;
        public float clotSpacing = 3f;
        [Header("Draw")]
        public float drawTime = 2f;
        [Tooltip("How fast it draws the player in (cells/s; the player runs 6.4).")] public float pullSpeed = 3.2f;
        [Header("Flatline")]
        public float flatTime = 1.5f;
        public float flatGap = 0.9f;
        public int flatlines = 2;
        [Tooltip("Pictures: at rest, drawn in (the tell), beating, spent.")] public Sprite[] frames;

        public enum State { Idle, Tell, Beat, Spurt, Pump, Clots, Draw, Flat, Spent }
        public State Now { get; private set; }
        public enum Move { Beat, Spurt, Pump, Clots, Draw, Flatline }
        public Move Doing { get; private set; }
        float timer, floorY, roofY, beatShow, step2;
        int movesDone, flatsUsed, beatsLeft, waveNo;
        bool secondJet, jetRight;
        /// <summary>A stream of blood in flight: its front, the vein it came from, whether it has hit.</summary>
        class Stream { public bool right; public float front; public bool struck; }
        readonly List<Stream> streams = new List<Stream>();
        readonly List<HeartValve> valves = new List<HeartValve>();
        SpriteRenderer[] veins;
        SpriteRenderer[,] jet;
        float wallL, wallR;                                 // the faces of the side walls
        int jetCells;

        /// <summary>Tests: no move of its own choosing; Do starts one.</summary>
        [System.NonSerialized] public bool holdMoves;
        /// <summary>Tests: which vein a spurt shoots from (0 the left, 1 the right; -1 at random).</summary>
        [System.NonSerialized] public int jetPick = -1;
        public IReadOnlyList<HeartValve> Valves => valves;
        public float FloorY => floorY;
        public bool Telling => Now == State.Tell;
        public bool Spent => Now == State.Spent;
        public bool Drawing => Now == State.Draw;
        public bool Flatlining => Now == State.Flat;
        public bool JetOut => streams.Count > 0;
        /// <summary>Tests: a stream coming at x (still on its way, its front within 'range').</summary>
        public bool StreamComing(float x, float range, out bool right)
        {
            right = false;
            foreach (var s in streams)
            {
                int dir = VeinDir(s.right);
                float ahead = (x - s.front) * dir;
                if (ahead > -0.3f && ahead < range) { right = s.right; return true; }
            }
            return false;
        }
        public int MovesDone => movesDone;
        public override bool Attacking => false;
        public override int ContactDamage => 0;
        public override bool IsStompable => false;
        public override bool CanBeHitByItems => false;
        /// <summary>Where its "!" shows: just under its body.</summary>
        Vector2 TellAt => new Vector2(pos.x, roofY - 8.9f);

        // where each valve sits on the heart at rest (pixels of its 112 x 146 picture), and how each pose moves it
        static readonly Vector2[] ValvePx = { new Vector2(30, 102), new Vector2(40, 116), new Vector2(56, 122), new Vector2(72, 116) };
        static readonly Vector3[] Pose = { new Vector3(1f, 1f, 0f), new Vector3(0.9f, 0.93f, 0f), new Vector3(1.07f, 1.05f, 0f), new Vector3(1.02f, 0.96f, 6f) };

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
            var g = World.Grid;
            int cx = Mathf.FloorToInt(pos.x);
            int y = Mathf.FloorToInt(floorY);
            while (y < g.Height - 1 && !g.IsSolid(cx, y)) y++;
            roofY = y;
            int ry = Mathf.FloorToInt(floorY);
            int xl = cx; while (xl > 0 && !g.IsSolid(xl - 1, ry)) xl--;
            int xr = cx; while (xr < g.Width - 1 && !g.IsSolid(xr + 1, ry)) xr++;
            wallL = xl; wallR = xr + 1;
            jetCells = Mathf.Max(1, Mathf.CeilToInt(wallR - wallL));
            pos = prevPos = new Vector2(pos.x, floorY); size = new Vector2(4f, 1f);
            valves.Clear();
            for (int i = 0; i < ValvePx.Length; i++)
            {
                var v = World.SpawnById(valveId, ValveSpot(i, 0)) as HeartValve;
                if (v == null) continue;
                v.Arm(this, i, valveHits, floorY);
                v.Follow(ValveSpot(i, 0));
                valves.Add(v);
            }
            maxHealth = health = valves.Count * valveHits;
            MakeVeins();
            Now = State.Idle; timer = 2f;
        }

        /// <summary>A valve's place in the world in a pose (0 rest, 1 drawn in, 2 beating, 3 spent).</summary>
        Vector2 ValveSpot(int i, int pose)
        {
            var s = Pose[pose];
            float px = 58f + (ValvePx[i].x - 58f) * s.x, py = 92f + (ValvePx[i].y - 92f) * s.y + s.z * 0.5f;
            return new Vector2(pos.x + (px - 56f) / 16f, roofY - py / 16f);
        }

        // its veins: one on the left wall, one on the right (index 0, 1), level with each other
        float VeinFace(bool right) => right ? wallR : wallL;
        int VeinDir(bool right) => right ? -1 : 1;
        /// <summary>Where a vein's "!" shows: over it.</summary>
        Vector2 VeinTop(bool right) => new Vector2(VeinFace(right) + VeinDir(right) * 0.6f, floorY + jetHeight + 1.4f);

        void MakeVeins()
        {
            if (sr == null) return;
            veins = new SpriteRenderer[2];
            jet = new SpriteRenderer[2, jetCells];
            for (int k = 0; k < 2; k++)
            {
                var go = new GameObject("Vein" + k);
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID;
                r.sortingOrder = sr.sortingOrder + 1;
                r.flipX = k == 1;
                veins[k] = r;
                for (int c = 0; c < jetCells; c++)
                {
                    var jg = new GameObject("Jet");
                    jg.transform.SetParent(transform, false);
                    var j = jg.AddComponent<SpriteRenderer>();
                    j.sharedMaterial = sr.sharedMaterial; j.sortingLayerID = sr.sortingLayerID; j.sortingOrder = sr.sortingOrder + 1;
                    j.enabled = false;
                    jet[k, c] = j;
                }
            }
        }

        /// <summary>The tell of a spurt at the vein that will jet: a "!" over it, a throb.</summary>
        void VeinTell()
        {
            Vector2 at = VeinTop(jetRight);
            // a vein off the screen: its "!" is pinned to the edge of the screen on its side, at the height of its jet
            var cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float half = cam.orthographicSize * cam.aspect, cx = cam.transform.position.x;
                if (at.x < cx - half + 0.6f || at.x > cx + half - 0.6f)
                    at = new Vector2(Mathf.Clamp(at.x, cx - half + 0.7f, cx + half - 0.7f), floorY + jetHeight + 0.7f);
            }
            Fx.Text(at, "!", new Color(1f, 0.85f, 0.3f), 0.6f);
            Sfx.Play("heart_throb", new Vector2(VeinFace(jetRight), floorY), 1f, 1.5f);
        }

        /// <summary>A spurt is being told now (the vein that will shoot swelling).</summary>
        public bool SpurtTelling => (Now == State.Tell && Doing == Move.Spurt) || (Now == State.Spurt && secondJet);

        // ---- its moves

        public void Do(Move m)
        {
            Doing = m;
            Now = State.Tell; timer = tellTime; beatsLeft = 0; waveNo = 0;
            // (which veins will jet is chosen now: only they swell during the tell, so it can be read)
            if (m == Move.Spurt) { jetRight = jetPick >= 0 ? jetPick == 1 : Random.value < 0.5f; VeinTell(); }
            if (m == Move.Flatline) { Now = State.Flat; timer = flatTime; flatsUsed++; LevelLighting.SetAmbientScale(0.35f); }
            Fx.Text(TellAt, "!", new Color(1f, 0.85f, 0.3f), m == Move.Flatline ? 1f : 0.55f);
            if (m != Move.Flatline) Sfx.Play("heart_throb", pos, 1f, 0.6f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Target;
            timer -= dt;
            beatShow -= dt;
            vel = Vector2.zero;
            switch (Now)
            {
                case State.Idle:
                    if (timer > 0f || p == null || holdMoves) break;
                    if (movesDone >= movesPerSpent) { GoSpent(1); break; }
                    Do(PickMove());
                    break;
                case State.Tell:
                    if (timer > 0f) break;
                    switch (Doing)
                    {
                        case Move.Beat: beatsLeft = HealthFraction < 0.5f && Random.value < doubleChance ? 2 : 1; waveNo = 0; Now = State.Beat; timer = 0f; break;
                        case Move.Spurt:
                            Now = State.Spurt; Shoot(jetRight);
                            // wounded: the other vein swells and shoots a moment later
                            secondJet = HealthFraction < 0.5f;
                            if (secondJet) { jetRight = !jetRight; timer = spurtGap; VeinTell(); }
                            break;
                        case Move.Pump: Pump(); Done(); break;
                        case Move.Clots: Clots(); Now = State.Clots; timer = clotFlight + 0.3f; break;
                        case Move.Draw: Now = State.Draw; timer = drawTime; break;
                        default: Done(); break;
                    }
                    break;
                case State.Beat:
                    if (timer > 0f) break;
                    if (beatsLeft <= 0) { Done(); break; }
                    BeatNow(waveSpeed);
                    beatsLeft--; timer = beatsLeft > 0 ? doubleGap : 0.45f;
                    break;
                case State.Spurt:
                    if (secondJet && timer <= 0f) { secondJet = false; Shoot(jetRight); }
                    if (!secondJet && streams.Count == 0) Done();
                    break;
                case State.Clots:
                    if (timer <= 0f) Done();
                    break;
                case State.Draw:
                    if (p != null && !p.IsDead)
                    {
                        float dx = pos.x - p.Center.x;
                        if (Mathf.Abs(dx) > 0.15f) p.Push(Mathf.Sign(dx) * Mathf.Min(Mathf.Abs(dx) - 0.1f, pullSpeed * dt));
                        if (World.Frame % 3 == 0)
                        {
                            float side = Random.value < 0.5f ? -1f : 1f;
                            Fx.Dust(new Vector2(pos.x + side * Random.Range(2f, 12f), floorY), 1);
                            Fx.Blood(new Vector2(pos.x + side * Random.Range(1.5f, 6f), floorY + Random.Range(0.3f, 3f)), new Color(0.6f, 0.05f, 0.1f), 1);
                        }
                    }
                    if (timer <= 0f) { Doing = Move.Beat; beatsLeft = 1; waveNo = 0; Now = State.Beat; timer = 0f; }
                    break;
                case State.Flat:
                    if (timer > 0f) break;
                    LevelLighting.SetAmbientScale(1f);
                    if (beatsLeft == 0 && waveNo == 0) { beatsLeft = 3; }
                    if (beatsLeft > 0)
                    {
                        BeatNow(waveSpeed * (1f + 0.15f * waveNo));
                        waveNo++; beatsLeft--;
                        timer = flatGap;
                        if (beatsLeft == 0) timer = flatGap + 0.3f;
                    }
                    else { waveNo = 0; movesDone = 0; GoSpent(2); }
                    break;
                case State.Spent:
                    if (timer > 0f) break;
                    foreach (var v in valves) v.SetOpen(false);
                    Now = State.Idle; timer = Rest(idleTime); movesDone = 0;
                    break;
            }
            FlyStreams(dt, p);
            // the valves go with the heart's beating
            int pose = PoseNow;
            for (int i = 0; i < valves.Count; i++) if (valves[i] != null) valves[i].Follow(ValveSpot(valves[i].Index, pose));
        }

        Move PickMove()
        {
            bool low = HealthFraction < 1f / 3f && flatsUsed < flatlines;
            var m = (Move)(low ? NextMove(0, 1, 2, 3, 4, 5) : NextMove(0, 1, 2, 3, 4));
            if (m == Move.Pump && CountCells() >= maxCells) m = Move.Beat;
            return m;
        }

        void Done()
        {
            movesDone++;
            Now = State.Idle; timer = Rest(idleTime);
        }

        /// <summary>Spent: pale and sagging, 'open' of its valves opened (the ones still whole, picked at random).</summary>
        void GoSpent(int open)
        {
            Now = State.Spent; timer = open > 1 ? flatSpentTime : spentTime;
            var whole = new List<HeartValve>();
            foreach (var v in valves) if (v != null && !v.Broken) whole.Add(v);
            for (int k = 0; k < open && whole.Count > 0; k++)
            {
                int i = Random.Range(0, whole.Count);
                whole[i].SetOpen(true);
                whole.RemoveAt(i);
            }
            Sfx.Play("heart_throb", pos, 0.7f, 0.4f);
        }

        /// <summary>Tests: spent now, 'open' valves opened.</summary>
        public void SpendNow(int open = 1) { movesDone = 0; GoSpent(open); }

        void BeatNow(float speed)
        {
            Shockwave(speed, new Color(0.85f, 0.3f, 0.35f));
            beatShow = 0.2f;
            Fx.Shake(0.4f);
            Sfx.Play("heart_throb", pos, 1f, 0.5f);
        }

        // ---- the streams of blood: shot from a vein, flying across the hall like a shot
        float JetY => floorY + jetHeight;

        void Shoot(bool right)
        {
            streams.Add(new Stream { right = right, front = VeinFace(right) + VeinDir(right) * 0.6f });
            Sfx.Play("splash", new Vector2(VeinFace(right), floorY), 1f, 1.3f);
        }

        /// <summary>The part of a stream that is out: from its tail (never behind its vein) to its front.</summary>
        Rect StreamRect(Stream s)
        {
            int dir = VeinDir(s.right);
            float start = VeinFace(s.right) + dir * 0.6f;
            float tail = s.front - dir * jetLength;
            if ((tail - start) * dir < 0f) tail = start;
            float x0 = Mathf.Min(tail, s.front), x1 = Mathf.Max(tail, s.front);
            return new Rect(x0, JetY - 0.2f, Mathf.Max(0f, x1 - x0), 0.4f);
        }

        void FlyStreams(float dt, PlayerController p)
        {
            for (int i = streams.Count - 1; i >= 0; i--)
            {
                var s = streams[i];
                int dir = VeinDir(s.right);
                s.front += dir * jetSpeed * dt;
                float far = s.right ? wallL : wallR;
                // (its front stops at the far wall, where it splashes; its tail runs on in after it)
                if ((s.front - far) * dir > 0f) { if ((s.front - dir * jetSpeed * dt - far) * dir <= 0f) Fx.Blood(new Vector2(far, JetY), new Color(0.6f, 0.05f, 0.1f), 6); }
                var r = StreamRect(s);
                if (r.xMax > wallR) r.xMax = wallR;
                if (r.xMin < wallL) r.xMin = wallL;
                if (!s.struck && p != null && !p.IsDead && r.width > 0f && r.Overlaps(p.StandingBounds))
                {
                    s.struck = true;
                    p.TakeDamage(new DamageInfo(spurtDamage, DamageType.Contact, this, new Vector2(dir * 5f, 4f), displayName));
                }
                if ((s.front - dir * jetLength - far) * dir >= 0f) streams.RemoveAt(i);
            }
        }

        void Pump()
        {
            for (int k = 0; k < 2 && CountCells() < maxCells; k++)
            {
                var c = World.SpawnById(cellId, new Vector2(pos.x + (k == 0 ? -2f : 2f), roofY - 8.5f)) as Enemy;
                if (c != null) c.summoned = true;
            }
            Fx.Blood(new Vector2(pos.x, roofY - 8.5f), new Color(0.6f, 0.05f, 0.1f), 10);
            Sfx.Play("splash", pos, 0.8f, 0.8f);
        }

        int CountCells()
        {
            int n = 0;
            foreach (var e in World.Entities) if (e is BloodCell bc && !bc.Dead) n++;
            return n;
        }

        void Clots()
        {
            var p = Target;
            float px = p != null ? p.pos.x : pos.x;
            var from = new Vector2(pos.x, roofY - 6f);
            foreach (float dx in new[] { 0f, -clotSpacing, clotSpacing })
            {
                float x = Mathf.Clamp(px + dx, wallL + 0.5f, wallR - 0.5f);
                var s = World.SpawnById(clotId, from) as BossShot;
                if (s == null) continue;
                s.owner = this;
                s.vel = Lob(from, new Vector2(x, floorY + 0.2f), s.fall > 0f ? s.fall : 30f, clotFlight);
            }
            Sfx.Play("splash", pos, 0.9f, 0.6f);
        }

        // ---- blows: only through an open valve

        public override bool TakeDamage(in DamageInfo d) => false;

        /// <summary>A blow on an open valve's flap: a blow on the heart, and the valve breaks when it has taken enough.</summary>
        public bool ValveHit(HeartValve v, in DamageInfo d)
        {
            if (Dead || v == null || !v.Open) return false;
            int before = health;
            if (!base.TakeDamage(d)) return false;
            v.Left -= Mathf.Max(0, before - health);
            if (v.Left <= 0 && !Dead) v.Break();
            return true;
        }

        protected override void Die(in DamageInfo d)
        {
            LevelLighting.SetAmbientScale(1f);
            streams.Clear();
            foreach (var v in valves) if (v != null && !v.Dead) v.Despawn();
            pos = new Vector2(pos.x, floorY + 1f);
            base.Die(d);
        }

        int PoseNow => Now == State.Spent ? 3 : beatShow > 0f ? 2 : (Now == State.Tell || (Now == State.Flat && timer > 0f && beatsLeft == 0 && waveNo == 0)) ? 1
            : (World.Frame / 40) % 3 == 0 && (World.Frame / 5) % 8 == 0 ? 2 : 0;

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            sr.sprite = frames[PoseNow];
            float shake = Now == State.Tell || Now == State.Flat ? (World.Frame % 4 < 2 ? 0.03f : -0.03f) : 0f;
            sr.transform.position = new Vector3(pos.x + shake, roofY, sr.transform.position.z);
            if (veins == null || veinFrames == null || veinFrames.Length < 4) return;
            bool telling = SpurtTelling;
            // (a stream is drawn where it is this very moment: moved on from its last step by the time since it, so it
            // flies smoothly rather than a step at a time; its lengths hang back from its front, not set on the grid)
            float alpha = Time.fixedDeltaTime > 0f ? Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime) : 0f;
            for (int k = 0; k < 2; k++)
            {
                bool right = k == 1;
                float face = VeinFace(right);
                int dir = VeinDir(right);
                Stream mine = null;
                foreach (var st in streams) if (st.right == right) mine = st;
                bool shooting = mine != null && (mine.front - face) * dir < jetLength + 1f;
                bool swelling = telling && right == jetRight;
                float sh = swelling ? (World.Frame % 4 < 2 ? 0.05f : -0.05f) : 0f;
                var r = veins[k];
                r.flipX = right;
                r.transform.position = new Vector3(face + dir * 0.375f + sh, floorY, r.transform.position.z);
                r.sprite = veinFrames[swelling ? 2 : shooting ? 3 : (World.Frame / 20) % 2];
                float front = mine != null ? mine.front + dir * jetSpeed * Time.fixedDeltaTime * alpha : 0f;
                float start = face + dir * 0.6f;
                for (int c = 0; c < jetCells; c++)
                {
                    var j = jet[k, c];
                    float cx = front - dir * (c + 0.5f);
                    j.enabled = mine != null && jetFrames != null && jetFrames.Length >= 2 && c + 0.5f <= jetLength + 0.5f
                        && (cx - start) * dir >= -0.4f && cx > wallL + 0.4f && cx < wallR - 0.4f;
                    if (!j.enabled) continue;
                    j.sprite = jetFrames[(World.Frame / 4 + c) % 2];
                    j.flipX = right;
                    j.transform.position = new Vector3(cx, JetY, j.transform.position.z);
                }
            }
        }
    }
}

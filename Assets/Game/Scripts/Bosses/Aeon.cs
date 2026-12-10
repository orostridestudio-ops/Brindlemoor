using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours' late boss (fought when the area comes third or fourth): Aeon, the serpent of time, a ring with
    /// its tail in its mouth that never lets go - it hangs in the middle of its hall, turning, and works light, stars and
    /// time. Every move shows a "!" over it first; touching it does nothing.
    ///  - The collapse: it rises to the ceiling over the player, hangs a moment, and comes down (2); where it lands a wave
    ///    of time runs out along the floor both ways (1). Out from under it, then jump the wave.
    ///  - The star storm: two dozen stars gather in orbit round it, then go at the player in three volleys, each a spread
    ///    of seven with gaps between: step into a gap. Then ("!") it turns time back: every star it threw comes back
    ///    along its own way to it from where it fell (the rewind) - get away from where they lie before they rise.
    ///  - The rift: three columns of light, floor to ceiling, sweep the hall from its walls at different speeds (1):
    ///    stand between them, or dash through one.
    ///  - The noose: it is gone for a moment and is there again grown round the whole hall, then draws in (1 to whoever
    ///    its ring passes): only under it, in the middle, is the ring never crossed.
    /// After a move it is weary: it comes down to the floor, turned so its head is at the bottom, and lies still a moment -
    /// a blow then counts twice. Under half its health the eclipse comes: the hall goes dark, it grows, and it makes two
    /// moves before it is weary.
    /// </summary>
    public class Aeon : Boss
    {
        public Sprite ringSprite, starSprite;
        public string starId = "aeonstar", riftId = "aeonrift";
        public float tellTime = 0.75f;
        public float wearyTime = 1.5f;
        public float idleTime = 0.8f;
        [Tooltip("From the middle of the ring to the middle of its rim (tiles).")] public float ringRadius = 1.875f;
        public float rimHalf = 0.45f;
        [Tooltip("Its middle above the floor where it hangs (tiles).")] public float hangHeight = 5f;
        [Header("Collapse")]
        public float riseSpeed = 14f, dropSpeed = 26f, hangAbove = 0.6f, waveSpeed = 10f;
        [Header("Star storm")]
        public int volleys = 3, perVolley = 7;
        public float volleySpread = 13f, starSpeed = 9f, volleyEvery = 0.55f, gatherTime = 0.9f, rewindAfter = 0.9f;
        [Header("Rift")]
        public float[] riftSpeeds = { 4f, 6.5f, 5f };
        [Header("Noose")]
        public float nooseFrom = 16f, nooseTo = 6.5f, nooseTime = 3f;
        [Header("Eclipse")]
        [Range(0, 1)] public float eclipseLight = 0.35f;
        public float eclipseScale = 1.3f;

        public enum State { Hang, Tell, Rise, Above, Drop, Gather, Volleys, Rewind, Rift, NooseOut, Noose, Weary, Return }
        public enum Move { Collapse, Storm, Rift, Noose }
        State state;
        Move move;
        float timer, spin, nooseR, scale = 1f, light = 1f;
        int volleysLeft, nooseLeft;
        bool chained, eclipse, lightTouched, told, turned;
        Vector2 home;
        float floorY;
        struct Thrown { public BossShot shot; public Vector2 from, last; }
        readonly List<Thrown> thrown = new List<Thrown>();
        readonly List<Entity> rifts = new List<Entity>();
        readonly List<SpriteRenderer> halo = new List<SpriteRenderer>();
        int haloShown;
        const int HaloStars = 24;

        public State Now => state;
        public Move Doing => move;
        public bool Raging => HealthFraction < 0.5f;
        public bool Eclipse => eclipse;
        public float Left => timer;
        public float NooseRadius => nooseR;
        [System.NonSerialized] public bool holdMoves;
        /// <summary>Tests: its own blows (the drop, the noose) that reached the player.</summary>
        [System.NonSerialized] public int hitsOnPlayer;
        public float Radius => ringRadius * scale;
        public Vector2 Middle => new Vector2(pos.x, pos.y + size.y * 0.5f);
        public Vector2 Home => home;
        public override bool Attacking => state == State.Drop || state == State.Noose;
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
            state = State.Hang; timer = 1.6f; chained = false; eclipse = false; scale = 1f;
            if (sr != null)
            {
                sr.sprite = ringSprite;
                if (halo.Count == 0)
                    for (int i = 0; i < HaloStars; i++)
                    {
                        var go = new GameObject("star" + i); go.transform.SetParent(transform, false);
                        var r = go.AddComponent<SpriteRenderer>();
                        r.sprite = starSprite; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + 1; r.enabled = false;
                        halo.Add(r);
                    }
            }
        }

        void OnDestroy()
        {
            if (lightTouched) LevelLighting.SetAmbientScale(1f);
        }

        // weary, a blow counts twice
        public override bool TakeDamage(in DamageInfo d)
        {
            if (state == State.NooseOut || state == State.Noose) return false;      // (round the whole hall: not here to strike)
            if (state == State.Weary && (d.type == DamageType.Whip || d.type == DamageType.Stomp || d.type == DamageType.Thrown))
            {
                Fx.Sparks(Middle, new Color(1f, 0.85f, 0.5f), 8, 4f);
                return TakeHit(d, 2);
            }
            return base.TakeDamage(d);
        }
        public override bool CanBeHitByItems => state != State.NooseOut && state != State.Noose && base.CanBeHitByItems;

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
            if (eclipse && !chained) { chained = true; state = State.Hang; timer = 0.35f; return; }
            chained = false;
            // weary: down to the floor, its head turned to the bottom
            state = State.Weary; timer = wearyTime;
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
            if (Raging && !eclipse && state != State.NooseOut && state != State.Noose)
            {
                eclipse = true;
                Sfx.Play("boss_roar_big", pos, 1f, 0.45f); Fx.Shake(0.5f);
            }
            float wantScale = eclipse ? eclipseScale : 1f;
            if (state != State.NooseOut && state != State.Noose) scale = Mathf.MoveTowards(scale, wantScale, dt * 0.5f);
            spin -= (state == State.Gather || state == State.Volleys ? 420f : 30f) * dt;
            switch (state)
            {
                case State.Hang:
                    MoveTo(home, 6f, dt);
                    if (timer <= 0f && p != null && (!holdMoves || chained)) Begin((Move)NextMove(0, 1, 2, 3));
                    break;
                case State.Tell:
                    vel = Vector2.zero;
                    if (timer <= 0f) Start(p);
                    break;
                case State.Rise:
                {
                    // up to the ceiling, over the player
                    var g = World.Grid;
                    float x = Mathf.Clamp(p != null ? p.pos.x : pos.x, Radius + 1.5f, g.Width - Radius - 1.5f);
                    float top = CeilingAbove(pos.x) - size.y - 0.3f;
                    MoveTo(new Vector2(x, top), riseSpeed, dt);
                    if ((pos - new Vector2(x, top)).sqrMagnitude < 0.05f) { state = State.Above; timer = hangAbove; }
                    break;
                }
                case State.Above:
                    vel = Vector2.zero;
                    if (timer <= 0f) { state = State.Drop; Sfx.Play("whip", pos, 1f, 0.4f); }
                    break;
                case State.Drop:
                {
                    pos.y -= dropSpeed * dt;
                    if (p != null && p.Bounds.Overlaps(new Rect(pos.x - Radius - rimHalf, pos.y, (Radius + rimHalf) * 2f, size.y))) Hurt(p, 2, "the fall of Aeon");
                    if (pos.y <= floorY)
                    {
                        pos.y = floorY;
                        Fx.Shake(0.8f); Sfx.Play("thud", pos, 1f, 0.5f);
                        Shockwave(waveSpeed, new Color(0.7f, 0.9f, 1f));
                        Done();
                        // (it lies where it fell: weary already on the floor)
                    }
                    break;
                }
                case State.Gather:
                    vel = Vector2.zero;
                    haloShown = Mathf.Clamp(Mathf.CeilToInt((1f - timer / gatherTime) * HaloStars), 0, HaloStars);
                    if (timer <= 0f) { haloShown = HaloStars; state = State.Volleys; timer = 0f; volleysLeft = volleys; thrown.Clear(); }
                    break;
                case State.Volleys:
                    vel = Vector2.zero;
                    Track();
                    if (timer <= 0f)
                    {
                        if (volleysLeft > 0) { volleysLeft--; Volley(p); timer = volleyEvery; }
                        else { state = State.Rewind; timer = 0f; told = false; turned = false; }
                    }
                    break;
                case State.Rewind:
                {
                    vel = Vector2.zero;
                    Track();
                    bool any = false;
                    foreach (var t in thrown) if (t.shot != null && !t.shot.Dead) any = true;
                    if (!told)
                    {
                        // every star it threw down first; then "!" - and a moment later they rise again
                        if (!any || timer < -3f) { told = true; timer = rewindAfter; Tell(); Sfx.Play("tick", pos, 1f, 0.5f); }
                    }
                    else if (!turned) { if (timer <= 0f) { turned = true; TurnBack(); timer = 0f; } }
                    else if (!any || timer < -4f) { thrown.Clear(); Done(); }
                    break;
                }
                case State.Rift:
                {
                    vel = Vector2.zero;
                    bool any = false;
                    foreach (var r in rifts) if (r != null && !r.Dead) any = true;
                    if (!any || timer < -10f) { rifts.Clear(); Done(); }
                    break;
                }
                case State.NooseOut:
                    vel = Vector2.zero;
                    if (timer <= 0f) { state = State.Noose; timer = nooseTime; nooseR = nooseFrom; Sfx.Play("boss_roar_big", pos, 1f, 0.5f); }
                    break;
                case State.Noose:
                {
                    // it draws in round the whole hall; whoever its ring passes over is hurt
                    nooseR = Mathf.Lerp(nooseTo, nooseFrom, Mathf.Clamp01(timer / nooseTime));
                    if (p != null && RimTouches(p.Bounds, Middle, nooseR, rimHalf * 1.4f)) Hurt(p, 1, "the coils of Aeon");
                    if (timer <= 0f)
                    {
                        if (nooseLeft > 0) { nooseLeft--; state = State.NooseOut; timer = 0.5f; }
                        else { nooseR = 0f; Done(); }
                    }
                    break;
                }
                case State.Weary:
                {
                    // down to the floor where it is
                    MoveTo(new Vector2(pos.x, floorY), 10f, dt);
                    if (timer <= 0f) { state = State.Return; }
                    break;
                }
                case State.Return:
                    MoveTo(home, 7f, dt);
                    if ((pos - home).sqrMagnitude < 0.05f) { state = State.Hang; timer = Rest(idleTime); }
                    break;
            }
            if (state != State.Gather && state != State.Volleys) haloShown = state == State.Rewind ? 0 : Mathf.Max(0, haloShown - 1);
            if (lightTouched || eclipse) Dim(dt);
        }

        void MoveTo(Vector2 to, float speed, float dt)
        {
            pos = Vector2.MoveTowards(pos, to, speed * dt);
            vel = Vector2.zero;
        }

        float CeilingAbove(float x)
        {
            var g = World.Grid;
            int cx = Mathf.FloorToInt(x), y = Mathf.FloorToInt(pos.y + size.y);
            while (y < g.Height - 1 && !g.IsSolid(cx, y)) y++;
            return y;
        }

        void Start(PlayerController p)
        {
            switch (move)
            {
                case Move.Collapse: state = State.Rise; break;
                case Move.Storm: state = State.Gather; timer = gatherTime; haloShown = 0; Sfx.Play("tick", pos, 1f, 0.6f); break;
                case Move.Rift:
                {
                    state = State.Rift; timer = 0f; rifts.Clear();
                    var g = World.Grid;
                    float k = eclipse ? 1.3f : 1f;
                    for (int i = 0; i < riftSpeeds.Length; i++)
                    {
                        int side = i == riftSpeeds.Length - 1 ? 1 : -1;       // (two from the left wall, one from the right)
                        float x = side < 0 ? 1.6f : g.Width - 1.6f;
                        if (World.SpawnById(riftId, new Vector2(x, floorY)) is AeonRift r) { r.Run(-side, riftSpeeds[i] * k, this); rifts.Add(r); }
                    }
                    Sfx.Play("boss_roar_big", pos, 0.9f, 1.3f);
                    break;
                }
                case Move.Noose:
                    // it is gone a moment, and is there again round the whole hall
                    state = State.NooseOut; timer = 0.5f; nooseLeft = eclipse ? 1 : 0;
                    pos = home; Fx.Sparks(Middle, new Color(0.7f, 0.9f, 1f), 12, 5f);
                    break;
            }
        }

        void Volley(PlayerController p)
        {
            Vector2 from = Middle;
            Vector2 at = p != null ? p.Center : from + Vector2.down;
            float baseA = Mathf.Atan2(at.y - from.y, at.x - from.x) * Mathf.Rad2Deg;
            float speed = starSpeed * (eclipse ? 1.2f : 1f);
            for (int i = 0; i < perVolley; i++)
            {
                float a = (baseA + (i - (perVolley - 1) * 0.5f) * volleySpread) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var start = from + dir * (Radius + 0.6f);
                var s = FireShot(start, dir * speed, starId);
                if (s != null) { s.lifetime = 5f; thrown.Add(new Thrown { shot = s, from = start, last = start }); }
            }
            haloShown = Mathf.Max(0, haloShown - HaloStars / volleys);
            Sfx.Play("whip", pos, 0.8f, 1.6f);
        }

        /// <summary>Keeps where each star it threw last was (where it burst, if it did).</summary>
        void Track()
        {
            for (int i = 0; i < thrown.Count; i++)
            {
                var t = thrown[i];
                if (t.shot != null && !t.shot.Dead) { t.last = t.shot.pos; thrown[i] = t; }
            }
        }

        /// <summary>The rewind: every star it threw comes back from where it is (or where it burst) along its own way.</summary>
        void TurnBack()
        {
            Sfx.Play("tick", pos, 1f, 0.35f);
            float speed = starSpeed * (eclipse ? 1.2f : 1f);
            for (int i = 0; i < thrown.Count; i++)
            {
                var t = thrown[i];
                Vector2 back = t.from - t.last;
                if (back.sqrMagnitude < 0.25f) continue;
                if (t.shot != null && !t.shot.Dead) t.shot.Despawn();
                var s = FireShot(t.last, back.normalized * speed, starId);
                if (s != null) { s.lifetime = back.magnitude / speed; Fx.Sparks(t.last, new Color(0.8f, 0.9f, 1f), 2, 1.5f); }
                t.shot = s; thrown[i] = t;
            }
        }

        public static bool RimTouches(Rect r, Vector2 c, float radius, float half)
        {
            for (float x = r.xMin; x <= r.xMax + 0.001f; x += r.width / 3f)
                for (float y = r.yMin; y <= r.yMax + 0.001f; y += r.height / 3f)
                    if (Mathf.Abs(Vector2.Distance(new Vector2(x, y), c) - radius) < half) return true;
            return false;
        }

        void Dim(float dt)
        {
            float want = eclipse && !Dead ? eclipseLight : 1f;
            if (Mathf.Approximately(light, want)) return;
            light = Mathf.MoveTowards(light, want, dt * 0.6f);
            lightTouched = true;
            LevelLighting.SetAmbientScale(light);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var tr = sr.transform;
            tr.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            bool gone = state == State.NooseOut;
            sr.enabled = !gone;
            float s = state == State.Noose ? nooseR / ringRadius : scale;
            // weary: turned so its head (on its tail still) is at the bottom
            float turn = state == State.Weary ? 180f : spin;
            tr.localRotation = Quaternion.Euler(0f, 0f, turn);
            tr.localScale = Vector3.one * s;
            sr.color = eclipse ? new Color(0.85f, 0.85f, 1f) : Color.white;
            for (int i = 0; i < halo.Count; i++)
            {
                var r = halo[i];
                bool show = i < haloShown && !gone;
                r.enabled = show;
                if (!show) continue;
                float a = (i / (float)halo.Count) * 360f + Time.time * 90f;
                float rr = Radius + 1.1f + (i % 2) * 0.5f;
                r.transform.localPosition = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * rr, size.y * 0.5f + Mathf.Sin(a * Mathf.Deg2Rad) * rr, 0f);
                r.transform.localScale = Vector3.one * 0.7f;
            }
        }
    }
}

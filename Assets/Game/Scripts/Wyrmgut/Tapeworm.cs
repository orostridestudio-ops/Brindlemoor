using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: the tapeworm, in place of a snake. It lies in a hole in the floor - only the pucker of the hole shows.
    /// The player near on its floor: it peeks out, turns to them, rears back in a hook with a "!" over it (the tell),
    /// then lashes out flat along the floor two cells their way (1). It lies out a moment after the lash - the time to
    /// strike it, one blow - and slips back down; in its hole only a blast reaches it. Touching it does nothing.
    /// It only comes out the way it has room to lash: with rock in the way of its lash (the player by a wall), it stays down.
    /// In the Wormskin Cloak the player is left alone: it stays down.
    /// </summary>
    public class Tapeworm : Enemy
    {
        [Tooltip("How far along its floor it notices the player (cells).")] public float noticeRange = 3.5f;
        public float peekTime = 0.25f;
        [Tooltip("Reared back, the \"!\" over it: the tell.")] public float tellTime = 0.5f;
        public float lashTime = 0.25f;
        [Tooltip("How far the lash reaches along the floor (cells from the hole).")] public float lashReach = 2.4f;
        [Tooltip("Lying out after the lash: the time to strike it.")] public float outTime = 0.8f;
        [Tooltip("Down in its hole before it can come out again.")] public float restTime = 1.5f;
        [Tooltip("Pictures: the hole only, peeking, reared (the tell), lashing.")] public Sprite[] frames;

        public enum State { Hidden, Peek, Tell, Lash, Out }
        public State Now { get; private set; }
        public bool InHole => Now == State.Hidden;
        float t;
        bool struck;

        public override bool Attacking => false;            // the lash is dealt here, not by touch
        public override bool IsStompable => !InHole;

        public override void Configure(SpawnPoint sp)
        {
            facing = sp.dir != 0 ? sp.dir : 1;
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
        }

        public override void OnSpawn() { base.OnSpawn(); t = Random.Range(0.2f, 1f); }

        Rect LashRect => facing > 0 ? new Rect(pos.x + 0.2f, pos.y, lashReach, 0.9f) : new Rect(pos.x - 0.2f - lashReach, pos.y, lashReach, 0.9f);

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            vel = Vector2.zero;
            // its floor blown away under it: nothing left to live in
            var g = World.Grid;
            if (g != null && !g.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y) - 1)) { Die(new DamageInfo(1, DamageType.Explosion, null, Vector2.zero, "")); return; }
            var p = Player;
            t -= dt;
            switch (Now)
            {
                case State.Hidden:
                    if (t > 0f || stunTimer > 0f || p == null || p.IsDead) break;
                    int toward = p.pos.x >= pos.x ? 1 : -1;
                    if (!Gut.WormWarded && Mathf.Abs(p.pos.x - pos.x) < noticeRange && Mathf.Abs(p.pos.y - pos.y) < 0.9f && World.LineClear(Center + Vector2.up * 0.3f, p.Center)
                        && RoomToLash(toward))
                    {
                        Now = State.Peek; t = peekTime;
                        facing = toward;
                        Sfx.Play("crawl", pos, 0.5f, 1.3f);
                    }
                    break;
                case State.Peek:
                    if (t > 0f) break;
                    if (p != null && !p.IsDead) { int d = p.pos.x >= pos.x ? 1 : -1; if (RoomToLash(d)) facing = d; }
                    Now = State.Tell; t = tellTime;
                    Fx.Text(new Vector2(pos.x, pos.y + 1.45f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                    Sfx.Play("hiss", pos, 0.5f, 1.5f);
                    break;
                case State.Tell:
                    if (t > 0f) break;
                    Now = State.Lash; t = lashTime; struck = false;
                    Sfx.Play("whip", pos, 0.6f, 0.8f);
                    break;
                case State.Lash:
                    if (!struck && p != null && !p.IsDead && LashRect.Overlaps(p.Bounds))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(facing * 4f, 5f), "a tapeworm"));
                    }
                    if (t <= 0f) { Now = State.Out; t = outTime; }
                    break;
                case State.Out:
                    if (t <= 0f) { Now = State.Hidden; t = restTime; Sfx.Play("crawl", pos, 0.4f, 0.9f); }
                    break;
            }
        }

        /// <summary>Open air all along its lash that way (its body is drawn out flat over the floor there), and the floor under it.</summary>
        public bool RoomToLash(int dir)
        {
            var g = World.Grid;
            if (g == null) return false;
            int y = Mathf.FloorToInt(pos.y + 0.05f);
            for (int k = 1; k <= Mathf.CeilToInt(lashReach); k++)
            {
                int x = Mathf.FloorToInt(pos.x + dir * Mathf.Min(k, lashReach));
                if (g.IsSolid(x, y) || g.IsSolid(x, y + 1)) return false;
            }
            return true;
        }

        public override bool CanBeHitByItems => !InHole && base.CanBeHitByItems;

        public override bool TakeDamage(in DamageInfo d)
        {
            if (InHole && d.type != DamageType.Explosion) return false;       // down its hole only a blast reaches it
            return base.TakeDamage(new DamageInfo(d.amount, d.type, d.source, Vector2.zero, d.cause));
        }

        /// <summary>Struck while out (and alive), it drops back into its hole at once.</summary>
        protected override void OnHurt(in DamageInfo d) { Now = State.Hidden; t = restTime; }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            sr.sprite = frames[Now == State.Peek ? 1 : Now == State.Tell ? 2 : Now == State.Lash || Now == State.Out ? 3 : 0];
            sr.transform.localPosition = Now == State.Tell ? new Vector3(World.Frame % 4 < 2 ? 0.02f : -0.02f, 0f, 0f) : Vector3.zero;
        }
    }
}

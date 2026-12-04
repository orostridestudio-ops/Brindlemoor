using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: the mine kobold, hanging upside down under the roof with its lamp and its sack of ore. It moves along
    /// the roof to keep 3-6 cells off the player. It raises a lump of ore (the tell) and lobs it at where the player
    /// stood: 1 harm. A lump that misses breaks up on the floor - nothing is left. Three lumps to a sack;
    /// then it stops to dig more out of the roof (it stands still a while). Touching it does nothing; one blow kills
    /// it.
    /// </summary>
    public class Kobold : Enemy
    {
        public float speed = 2.2f;
        public float sight = 11f, nearest = 3f, farthest = 6f;
        public float windup = 0.5f, rest = 1.5f, digTime = 2f;
        public int sackSize = 3;
        public float lobGravity = 30f;
        public string oreShotId = "oreshot";
        [Tooltip("Pictures: holding on 0/1, the lump raised, throwing, digging.")] public Sprite[] frames;

        public enum State { Hang, Raise, Thrown, Dig }
        public State Now { get; private set; }
        public int Ore { get; private set; }
        public int Throws { get; private set; }
        float t;
        Vector2 target;

        public override bool Attacking => false;           // its harm is in the ore it throws

        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = sp.dir != 0 ? sp.dir : 1; }

        public override void OnSpawn() { base.OnSpawn(); Ore = sackSize; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var g = World.Grid;
            int roofY = Mathf.FloorToInt(pos.y + size.y + 0.05f);
            if (!g.IsSolid(Mathf.FloorToInt(pos.x), roofY)) { Die(new DamageInfo(1, DamageType.Fall, null, Vector2.zero, "a fall")); return; }   // the roof it held is gone
            var p = Player;
            bool sees = p != null && !p.IsDead && p.pos.y < pos.y + 0.5f && (p.Center - Center).sqrMagnitude < sight * sight && World.LineClear(Center, p.Center);
            t -= dt;
            vel = Vector2.zero;
            switch (Now)
            {
                case State.Raise:
                    if (t <= 0f) { Lob(); Now = State.Thrown; t = rest; }
                    return;
                case State.Thrown:
                    if (t <= 0f) { if (Ore <= 0) { Now = State.Dig; t = digTime; } else Now = State.Hang; }
                    return;
                case State.Dig:
                    if (World.Frame % 20 == 0) { Sfx.Play("crack", pos, 0.35f, 1.6f); Fx.Dust(new Vector2(pos.x, pos.y + size.y), 1); }
                    if (t <= 0f) { Ore = sackSize; Now = State.Hang; }
                    return;
                default:
                    {
                        if (!sees) return;
                        facing = p.pos.x > pos.x ? 1 : -1;
                        float across = Mathf.Abs(p.pos.x - pos.x);
                        int dir = across < nearest ? -facing : across > farthest ? facing : 0;
                        if (dir != 0) Crawl(dir, dt, roofY);
                        if (Ore > 0 && t <= 0f)
                        {
                            Now = State.Raise; t = windup;
                            target = p.Center;
                            Fx.Text(new Vector2(pos.x, pos.y - 0.4f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                            Sfx.Play("chirp", pos, 0.4f, 0.8f);
                        }
                        return;
                    }
            }
        }

        /// <summary>Along the roof, only where there is roof to hold and room to hang.</summary>
        void Crawl(int dir, float dt, int roofY)
        {
            var g = World.Grid;
            float nx = pos.x + dir * speed * dt;
            int edge = Mathf.FloorToInt(nx + dir * size.x * 0.5f), row = Mathf.FloorToInt(pos.y + 0.1f);
            if (!g.IsSolid(edge, roofY) || g.IsSolid(edge, row) || g.IsSolid(edge, roofY - 1)) return;
            pos.x = nx;
        }

        void Lob()
        {
            Ore--; Throws++;
            var from = new Vector2(pos.x + facing * 0.2f, pos.y + 0.1f);
            Vector2 d = target - from;
            // down and out from under the roof: never a lob that rises into the rock it hangs from
            float time = Mathf.Clamp(d.magnitude / 7f, 0.35f, 1.1f);
            if (d.y < 0f) time = Mathf.Min(time, Mathf.Sqrt(-2f * d.y / lobGravity) * 0.85f);
            time = Mathf.Max(time, 0.2f);
            var s = World.SpawnById(oreShotId, from) as BossShot;
            if (s != null)
            {
                s.fall = lobGravity;
                s.vel = new Vector2(d.x / time, (d.y + 0.5f * lobGravity * time * time) / time);
                s.owner = this;
            }
            Sfx.Play("throw", pos, 0.5f, 1.2f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 5) return;
            int f = Now == State.Raise ? 2 : Now == State.Thrown && t > rest - 0.25f ? 3 : Now == State.Dig ? ((int)(Time.time * 8f) % 2 == 0 ? 4 : 0) : (int)(Time.time * 2f) % 2;
            sr.sprite = frames[f];
        }
    }
}

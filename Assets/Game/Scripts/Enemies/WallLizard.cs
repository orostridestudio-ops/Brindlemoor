using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sunfall: a wall lizard. It clings to a rock face beside the climb (or under an overhang when no wall is near) and
    /// creeps up and down it. When the player comes past in reach it fans out its red throat frill (the tell, 0.5 s), then
    /// springs off the rock at where the player was: only the spring bites, 1 harm. Missed, it lands on its back and
    /// wriggles a moment (harmless), then runs about the ground and springs again from there (the same tell).
    /// One blow. Touching it does nothing.
    /// </summary>
    public class WallLizard : Enemy
    {
        [Tooltip("How far (cells) it springs from the rock.")] public float reach = 5.5f;
        public float tellTime = 0.5f, downTime = 1f, crawlSpeed = 0.9f, runSpeed = 1.8f;
        [Tooltip("How near (cells, on its level) before it springs from the ground.")] public float groundReach = 3.2f;
        public float restTime = 1.4f;
        [Tooltip("Pictures: crawling a / b, frill out (the tell), springing.")] public Sprite[] frames;

        public enum Surface { Wall, Ceiling, Ground }
        public enum State { Cling, Tell, Spring, Down, Run }
        public Surface On { get; private set; }
        public State Now { get; private set; }
        public int Springs { get; private set; }
        int wallDir;                      // the wall is on this side (+1 right)
        float t, rest, home, crawlDir = 1f;
        Vector2 aim;

        public override bool Attacking => Now == State.Spring;

        public override void Configure(SpawnPoint sp)
        {
            // from its ceiling spot: the nearest rock face within three cells on the row under the roof, else the roof
            HangFromCeiling(sp);
            On = Surface.Ceiling;
            var g = World != null ? World.Grid : null;
            if (g == null) return;
            int y = sp.cell.y;
            for (int d = 1; d <= 3; d++)
                foreach (int dir in new[] { 1, -1 })
                {
                    int x = sp.cell.x + dir * d;
                    if (!g.IsSolid(x, y) || !g.IsSolid(x, y - 1)) continue;
                    bool clear = true;
                    for (int k = 1; k < d; k++) if (!g.IsEmpty(sp.cell.x + dir * k, y)) clear = false;
                    if (!clear) continue;
                    wallDir = dir;
                    On = Surface.Wall;
                    float face = dir > 0 ? x : x + 1;
                    pos = new Vector2(face - dir * size.x * 0.5f, y - 0.4f);
                    return;
                }
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            home = On == Surface.Wall ? pos.y : pos.x;
            rest = Random.Range(0.5f, 1.2f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt; rest -= dt;
            var g = World.Grid;
            if (On != Surface.Ground && !Holds(g)) Drop();            // its rock is gone
            switch (Now)
            {
                case State.Cling:
                {
                    // creep to and fro over a cell or so
                    float span = 0.9f;
                    if (On == Surface.Wall)
                    {
                        float ny = pos.y + crawlDir * crawlSpeed * dt;
                        if (Mathf.Abs(ny - home) > span || !WallAt(g, ny)) crawlDir = -crawlDir; else pos.y = ny;
                    }
                    else
                    {
                        float nx = pos.x + crawlDir * crawlSpeed * dt;
                        if (Mathf.Abs(nx - home) > span || !RoofAt(g, nx)) crawlDir = -crawlDir; else pos.x = nx;
                        facing = crawlDir > 0 ? 1 : -1;
                    }
                    if (rest <= 0f && stunTimer <= 0f && SeesPlayer(reach)) StartTell(p);
                    vel = Vector2.zero;
                    break;
                }
                case State.Tell:
                    if (On == Surface.Ground && grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 25f * dt);
                    if (On != Surface.Ground) vel = Vector2.zero;
                    if (t <= 0f) Spring();
                    break;
                case State.Spring:
                    if (grounded && vel.y <= 0f) { Now = State.Down; t = downTime; vel.x = 0f; }
                    break;
                case State.Down:
                    if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 25f * dt);
                    if (t <= 0f) { Now = State.Run; rest = restTime; }
                    break;
                default:    // running about the ground
                    if (grounded)
                    {
                        vel.x = PatrolStep() * runSpeed;
                        if (rest <= 0f && stunTimer <= 0f && p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 1f &&
                            Mathf.Abs(p.pos.x - pos.x) < groundReach && World.LineClear(Center, p.Center))
                            StartTell(p);
                    }
                    break;
            }
            if (On == Surface.Ground)
            {
                var b = StepPhysics(dt, gravity);
                if (Now == State.Spring && (b.hitLeft || b.hitRight)) vel.x = 0f;
                CheckSpikes(b);
            }
        }

        void StartTell(PlayerController p)
        {
            Now = State.Tell; t = tellTime;
            aim = p.Center;
            if (Mathf.Abs(aim.x - pos.x) > 0.2f) facing = aim.x > pos.x ? 1 : -1;
            Sfx.Play("hiss", pos, 0.6f, 1.6f);
            Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.5f, 0.3f), 0.45f);
        }

        /// <summary>Off the rock (or the ground) in an arc that comes down where the player was.</summary>
        void Spring()
        {
            Springs++;
            Now = State.Spring;
            if (On != Surface.Ground) pos = Center - new Vector2(0f, size.y * 0.5f);
            On = Surface.Ground;
            Vector2 d = aim - Center;
            float air = Mathf.Clamp(d.magnitude / 8f, 0.3f, 0.7f);
            vel = new Vector2(d.x / air, (d.y + 0.5f * gravity * air * air) / air);
            vel.y = Mathf.Clamp(vel.y, -4f, 14f);
            grounded = false;
            facing = vel.x >= 0f ? 1 : -1;
            Sfx.Play("snap", pos, 0.6f, 1.3f);
        }

        void Drop()
        {
            On = Surface.Ground; Now = State.Down; t = downTime; vel = Vector2.zero; grounded = false;
        }

        bool Holds(TileGrid g) => On == Surface.Wall ? WallAt(g, pos.y) : RoofAt(g, pos.x);

        bool WallAt(TileGrid g, float y)
        {
            float face = pos.x + wallDir * (size.x * 0.5f + 0.05f);
            int x = Mathf.FloorToInt(face);
            return g.IsSolid(x, Mathf.FloorToInt(y + 0.05f)) && g.IsSolid(x, Mathf.FloorToInt(y + size.y - 0.05f)) &&
                   !g.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(y + 0.05f));
        }

        bool RoofAt(TileGrid g, float x)
        {
            int roof = Mathf.FloorToInt(pos.y + size.y + 0.05f);
            return g.IsSolid(Mathf.FloorToInt(x - size.x * 0.45f), roof) && g.IsSolid(Mathf.FloorToInt(x + size.x * 0.45f), roof);
        }

        protected override void OnHurt(in DamageInfo d)
        {
            base.OnHurt(d);
            if (On != Surface.Ground) Drop();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var tr = sr.transform;
            bool flip = facing < 0;
            float ang = 0f;
            Vector3 at = Vector3.zero;
            if (On == Surface.Wall && Now != State.Spring)
            {
                // belly to the rock, head up the wall (or down it, creeping down)
                ang = wallDir > 0 ? 90f : -90f;
                at = new Vector3(wallDir * size.x * 0.5f, size.y * 0.5f, 0f);
                bool headUp = Now == State.Tell ? aim.y >= Center.y : crawlDir > 0f;
                flip = wallDir > 0 ? !headUp : headUp;
            }
            else if (On == Surface.Ceiling && Now != State.Spring)
            {
                ang = 180f;
                at = new Vector3(0f, size.y, 0f);
                flip = facing > 0;
            }
            else if (Now == State.Down)
            {
                ang = 180f;                                     // on its back
                at = new Vector3(0f, size.y * 0.9f, 0f);
                flip = facing > 0;
            }
            tr.localRotation = Quaternion.Euler(0f, 0f, ang);
            tr.localPosition = at;
            sr.flipX = flip;
            if (frames == null || frames.Length < 4) return;
            int f = Now == State.Tell ? 2 : Now == State.Spring ? 3 : Now == State.Down ? (int)(Time.time * 10f) % 2 : (int)(Time.time * 4f + pos.x) % 2;
            sr.sprite = frames[f];
        }
    }
}

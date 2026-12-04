using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a Miner, gone strange down here with the rest of the mine - a stocky digger in a brass helmet with a lamp
    /// on its brow (a light of its own) and a pick. It walks its floor; once it has seen the player it comes on, and
    /// where earth stands between them on its own level it digs through it ('digTime' a cell; never bedrock, rubble or
    /// anything a machine is part of). Up close it raises the pick (the tell) and brings it down - only the blow hurts.
    /// Its helmet turns a stomp (the player bounces off); the blade, a thrown thing or a blast it feels. 'maxHealth' 3.
    /// </summary>
    public class Miner : Enemy
    {
        public float speed = 1.4f;
        [Tooltip("How far it sees the player (cells).")] public float sight = 7f;
        [Tooltip("Seconds of digging a cell of earth.")] public float digTime = 0.5f;
        [Header("Pick")]
        public float swingRange = 1.2f;
        public float swingWindup = 0.4f;
        public float swingTime = 0.15f;
        public float swingRecover = 0.9f;
        [Tooltip("Pictures: walk, walk, pick raised, pick down, digging.")] public Sprite[] frames;

        bool hunting;
        float dig = -1f, lose;
        Vector2Int digCell;

        public bool Hunting => hunting;
        public bool Digging => dig >= 0f;
        public int Bounced { get; private set; }

        public override bool CounterStomp(PlayerController p)
        {
            // the helmet turns it
            Bounced++;
            p.Bounce(9f);
            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.3f), "CLONK", new Color(1f, 0.85f, 0.45f), 0.6f);
            Sfx.Play("metal_clank", pos, 0.7f, 1.3f);
            return true;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            // the lamp on its helmet
            lamp = LevelLighting.MakeLight(transform, "Lamp", UnityEngine.Rendering.Universal.Light2D.LightType.Point, new Color(1f, 0.92f, 0.7f), 0.7f, 0.3f, 3.2f);
            lamp.transform.localPosition = new Vector3(0.2f, 0.95f, 0f);
        }

        UnityEngine.Rendering.Universal.Light2D lamp;

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            if (stunTimer <= 0f && grounded)
            {
                bool alive = p != null && !p.IsDead;
                if (alive && SeesPlayer(sight)) { hunting = true; lose = 4f; }
                else if (hunting) { lose -= dt; if (lose <= 0f) hunting = false; }
                bool close = alive && Mathf.Abs(p.pos.x - pos.x) < swingRange && Mathf.Abs(p.pos.y - pos.y) < 0.9f && World.LineClear(Center, p.Center);
                if (melee == MeleePhase.None && close && Mathf.Abs(p.pos.x - pos.x) > 0.1f) { facing = p.pos.x > pos.x ? 1 : -1; dig = -1f; }
                if (Melee(dt, close, swingWindup, swingTime, swingRecover)) vel.x = 0f;
                else Walk(dt, p);
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        void Walk(float dt, PlayerController p)
        {
            if (!hunting || p == null) { dig = -1f; vel.x = PatrolStep() * speed; return; }
            int dir = p.pos.x > pos.x ? 1 : -1;
            facing = dir;
            // earth in the way on its own level, and the player on (about) that level beyond: dig
            if (WallAhead(dir) && Mathf.Abs(p.pos.y - pos.y) < 1.5f)
            {
                var c = new Vector2Int(Mathf.FloorToInt(pos.x + dir * (size.x * 0.5f + 0.1f)), Mathf.FloorToInt(pos.y + 0.2f));
                if (Diggable(c.x, c.y))
                {
                    vel.x = 0f;
                    if (dig < 0f || digCell != c) { dig = digTime; digCell = c; }
                    dig -= dt;
                    if (World.Frame % 6 == 0) { Fx.Debris(new Vector2(c.x + 0.5f - dir * 0.4f, c.y + 0.5f), new Color(0.55f, 0.32f, 0.26f), 2); Sfx.Play("crack", pos, 0.3f, 1.6f); }
                    if (dig <= 0f)
                    {
                        dig = -1f;
                        World.DestroyTile(c.x, c.y);
                        if (Diggable(c.x, c.y + 1)) World.DestroyTile(c.x, c.y + 1);         // room for its head
                    }
                    return;
                }
            }
            dig = -1f;
            vel.x = EdgeAhead(dir) || SpikesAhead(dir) || WallAhead(dir) ? 0f : dir * speed;
        }

        bool Diggable(int x, int y)
        {
            var t = World.Grid.Get(x, y);
            return t == TileType.Dirt || t == TileType.GoldVein || t == TileType.GemVein;
        }

        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play("heavy_swing", pos, 0.4f, 1.3f); }
        protected override void OnMeleeStrike() { Sfx.Play("clang", pos, 0.6f, 0.9f); }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (lamp != null) lamp.transform.localPosition = new Vector3(0.2f * facing, 0.95f, 0f);
            if (sr == null || frames == null || frames.Length < 5) return;
            int f;
            if (melee == MeleePhase.Windup) f = 2;
            else if (melee == MeleePhase.Strike || melee == MeleePhase.Recover) f = 3;
            else if (dig >= 0f) f = (int)(Time.time * 6f) % 2 == 0 ? 4 : 2;
            else f = grounded && Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * (hunting ? 8f : 5f)) % 2 : 0;
            sr.sprite = frames[f];
        }
    }
}

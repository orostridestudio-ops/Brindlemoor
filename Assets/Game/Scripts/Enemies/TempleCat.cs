using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sandsunk: the temple cat. A basalt cat statue with a gold collar. While the player faces it, it is stone and does
    /// not move. Turn your back on it (near, in its sight) and it comes alive: it prowls after you, and once close it
    /// meows - back arched, eyes blazing (the tell) - then pounces: 1 harm. Turning to face it during the meow freezes it
    /// to stone again, which is the dodge. A missed pounce leaves it standing a moment. It can be struck at any time;
    /// two blows break it. Touching it does nothing.
    /// </summary>
    public class TempleCat : Enemy
    {
        [Tooltip("How far (cells) it notices the player at all.")] public float sight = 9f;
        public float prowlSpeed = 2.4f;
        [Tooltip("How near (cells, on its level) before it meows and pounces.")] public float pounceReach = 3.5f;
        [Tooltip("Seconds of the meow before it pounces (the tell).")] public float tellTime = 0.5f;
        [Tooltip("Fastest leap, and the lift of every leap: it aims to land where the player stands.")] public float pounceSpeed = 12f, pounceLift = 6f;
        [Tooltip("Seconds it stands after landing a pounce.")] public float landTime = 0.8f;
        [Tooltip("Pictures: seated stone, prowling a / b, meowing, pouncing.")] public Sprite[] frames;

        public enum State { Stone, Prowl, Meow, Pounce, Land }
        public State Now { get; private set; }
        public int Pounces { get; private set; }
        float t;

        public override bool Attacking => Now == State.Pounce;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            Now = State.Stone;
        }

        /// <summary>The player is near, sees it clearly, and faces it.</summary>
        public bool Watched
        {
            get
            {
                var p = Player;
                if (p == null || p.IsDead || !SeesPlayer(sight)) return false;
                float dx = pos.x - p.pos.x;
                return Mathf.Abs(dx) < 0.3f || p.facing == (dx > 0f ? 1 : -1);
            }
        }

        /// <summary>The player is near and in its sight but has turned away.</summary>
        bool Hunting
        {
            get
            {
                var p = Player;
                return p != null && !p.IsDead && SeesPlayer(sight) && !Watched;
            }
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt;
            float want = 0f;
            if (stunTimer > 0f) { if (Now != State.Pounce) Now = State.Stone; }
            else switch (Now)
            {
                case State.Stone:
                    if (grounded && Hunting) { Now = State.Prowl; Sfx.Play("stone_grind", pos, 0.35f, 1.4f); }
                    break;
                case State.Prowl:
                    if (!Hunting) { Freeze(); break; }
                    float dx = p.pos.x - pos.x;
                    if (Mathf.Abs(dx) > 0.3f) facing = dx > 0f ? 1 : -1;
                    if (grounded && Mathf.Abs(dx) < pounceReach && Mathf.Abs(p.pos.y - pos.y) < 1.5f && World.LineClear(Center, p.Center))
                    {
                        Now = State.Meow; t = tellTime;
                        Sfx.Play("cat_meow", pos, 0.8f, 1f);
                        Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(0.6f, 1f, 0.5f), 0.45f);
                    }
                    else if (!BlockedAhead(facing)) want = facing * prowlSpeed;
                    break;
                case State.Meow:
                    if (Watched) { Freeze(); break; }            // turned to face it in time: stone again
                    if (t <= 0f && grounded)
                    {
                        Now = State.Pounce; Pounces++;
                        // a leap that lands where the player stands now (moving off is a dodge too)
                        float air = 2f * pounceLift / gravity;
                        float reach = p != null ? Mathf.Abs(p.pos.x - pos.x) : pounceReach;
                        vel = new Vector2(facing * Mathf.Clamp(reach / air, 3f, pounceSpeed), pounceLift); grounded = false;
                        Sfx.Play("cat_meow", pos, 1f, 1.5f);
                    }
                    break;
                case State.Pounce:
                    if (grounded && vel.y <= 0f) { Now = State.Land; t = landTime; }
                    break;
                case State.Land:
                    if (t <= 0f) Now = State.Stone;
                    break;
            }
            if (grounded && Now != State.Pounce) vel.x = Mathf.MoveTowards(vel.x, want, 20f * dt);
            var b = StepPhysics(dt, gravity);
            if (Now == State.Pounce && (b.hitLeft || b.hitRight)) vel.x = 0f;
            CheckSpikes(b);
        }

        void Freeze()
        {
            Now = State.Stone;
            vel.x = 0f;
            Sfx.Play("stone_grind", pos, 0.3f, 0.9f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 5) return;
            int f = Now switch
            {
                State.Prowl => Mathf.Abs(vel.x) > 0.2f ? 1 + (int)(Time.time * 6f) % 2 : 1,
                State.Meow => 3,
                State.Pounce => 4,
                State.Land => 1,
                _ => 0,
            };
            sr.sprite = frames[f];
        }
    }
}

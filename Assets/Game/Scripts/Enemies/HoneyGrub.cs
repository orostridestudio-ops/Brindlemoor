using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: a honey grub, a fat pale larva gorged on honey. It crawls slowly back and forth; when it sees the player
    /// on its own floor (not too far, nothing between) it curls up into a ball - the tell - then rolls straight at
    /// them, fast, until it hits a wall or has rolled a good way (only the roll hurts: 1). It lies dizzy a moment after.
    /// Two strokes; it bursts into a puddle of honey where it dies.
    /// </summary>
    public class HoneyGrub : Enemy
    {
        public float speed = 1.1f;
        public float sight = 7f;
        [Tooltip("Seconds it curls up before it rolls: the tell.")] public float curlTime = 0.5f;
        public float rollSpeed = 7.5f;
        [Tooltip("Longest a roll goes on (seconds).")] public float rollTime = 1.6f;
        [Tooltip("Seconds it lies dizzy after a roll.")] public float dizzyTime = 1f;
        public string puddleId = "honeypuddle_sown";
        public SpriteAnim animCrawl, animRoll;

        enum State { Crawl, Curl, Roll, Dizzy }
        State state;
        float timer;

        public bool Curling => state == State.Curl;
        public bool Rolling => state == State.Roll;
        public override bool Attacking => state == State.Roll;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            state = State.Crawl;
            anim?.Play(animCrawl);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            timer -= dt;
            if (stunTimer > 0f && state != State.Roll) { state = State.Crawl; anim?.Play(animCrawl); }
            var p = Player;
            switch (state)
            {
                case State.Crawl:
                    if (grounded && stunTimer <= 0f)
                    {
                        bool sees = p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 0.9f && Mathf.Abs(p.pos.x - pos.x) < sight
                                    && Mathf.Abs(p.pos.x - pos.x) > 0.6f && World.LineClear(Center, p.Center);
                        if (sees)
                        {
                            facing = p.pos.x > pos.x ? 1 : -1;
                            state = State.Curl; timer = curlTime; vel.x = 0f;
                            OnMeleeWindup();
                            Sfx.Play("grub_curl", pos, 0.6f);
                            anim?.Play(animRoll);
                        }
                        else vel.x = PatrolStep() * speed;
                    }
                    break;
                case State.Curl:
                    vel.x = 0f;
                    if (timer <= 0f) { state = State.Roll; timer = rollTime; Sfx.Play("grub_roll", pos, 0.6f); }
                    break;
                case State.Roll:
                    vel.x = facing * rollSpeed;
                    if (timer <= 0f) { state = State.Dizzy; timer = dizzyTime; vel.x = 0f; }
                    break;
                case State.Dizzy:
                    vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
                    if (timer <= 0f) { state = State.Crawl; anim?.Play(animCrawl); }
                    break;
            }
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
            if (state == State.Roll && (b.hitLeft || b.hitRight))
            {
                state = State.Dizzy; timer = dizzyTime; vel.x = -facing * 1.5f;
                Fx.Dust(pos, 4);
                Sfx.Play("thud", pos, 0.5f, 1.5f);
            }
            if (anim != null) anim.speed = state == State.Crawl && Mathf.Abs(vel.x) < 0.01f ? 0f : state == State.Roll ? 2f : 1f;
            if (sr != null)
            {
                // rolling, the ball turns about its own middle (the picture's pivot is at its foot: turned about that,
                // it would sweep down through the floor)
                var q = state == State.Roll ? Quaternion.Euler(0f, 0f, -facing * (Time.time * 900f % 360f)) : Quaternion.identity;
                Vector3 c = sr.sprite != null ? sr.sprite.bounds.center : Vector3.zero;
                sr.transform.localRotation = q;
                sr.transform.localPosition = c - q * c;
            }
        }

        protected override void Die(in DamageInfo d)
        {
            var w = World;
            Vector2 at = new Vector2(pos.x, Mathf.Round(pos.y));
            bool onFloor = w != null && w.Grid.IsSolid(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.y) - 1);
            Sfx.Play("honey_burst", pos, 0.7f);
            base.Die(d);
            if (onFloor) w.SpawnById(puddleId, at);
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sunfall: a mountain goat. It ambles about its ledge. Seeing the player on its level it lowers its horns and paws
    /// the rock (the tell, 0.6 s), then charges: 1 harm and a hard throw (knockbackScale) - off a ledge, if you stood near
    /// one. It is sure-footed: it pulls up dead at the edge of a drop. Charging into a wall it is dazed a while - the time
    /// to strike. Two blows. Touching it when it is not charging does nothing.
    /// </summary>
    public class MountainGoat : Enemy
    {
        public float walkSpeed = 0.8f;
        [Tooltip("How far along its level (cells) it sees the player.")] public float sight = 7f;
        public float pawTime = 0.6f;
        public float chargeSpeed = 9f;
        [Tooltip("How far (cells) a charge runs at most.")] public float chargeReach = 9f;
        public float restTime = 1f, dazeTime = 1.2f;
        [Tooltip("Pictures: walking a / b, pawing (horns down: the tell), charging.")] public Sprite[] frames;

        public enum State { Amble, Paw, Charge, Rest }
        public State Now { get; private set; }
        public int Charges { get; private set; }
        float t, ran, pause;

        public override bool Attacking => Now == State.Charge;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            pause = Random.Range(0.5f, 2f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt;
            float want = 0f;
            if (stunTimer > 0f) Now = State.Rest;
            else switch (Now)
            {
                case State.Amble:
                    if (grounded && p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 1f && Mathf.Abs(p.pos.x - pos.x) < sight &&
                        Mathf.Abs(p.pos.x - pos.x) > 0.5f && World.LineClear(Center, p.Center))
                    {
                        facing = p.pos.x > pos.x ? 1 : -1;
                        Now = State.Paw; t = pawTime;
                        Sfx.Play("goat_bleat", pos, 0.7f, 1f);
                        Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                        break;
                    }
                    // amble a few steps, stop, amble again
                    pause -= dt;
                    if (pause < 0f) { if (pause < -1.5f) pause = Random.Range(1f, 2.5f); else want = PatrolStep() * walkSpeed; }
                    break;
                case State.Paw:
                    if (World.Frame % 8 == 0) Fx.Dust(new Vector2(pos.x + facing * 0.3f, pos.y), 1);
                    if (t <= 0f) { Now = State.Charge; ran = 0f; Charges++; Sfx.Play("thud", pos, 0.5f, 1.4f); }
                    break;
                case State.Charge:
                    if (EdgeAhead(facing, 0.05f) || SpikesAhead(facing)) { vel.x = 0f; Now = State.Rest; t = restTime; Fx.Dust(pos, 4); break; }   // sure-footed: it pulls up at the edge
                    vel.x = facing * chargeSpeed;
                    ran += chargeSpeed * dt;
                    if (World.Frame % 4 == 0) Fx.Dust(pos, 1);
                    if (ran > chargeReach) { Now = State.Rest; t = restTime; }
                    break;
                default:
                    if (t <= 0f && stunTimer <= 0f) { Now = State.Amble; pause = 0.5f; }
                    break;
            }
            if (grounded && Now != State.Charge) vel.x = Mathf.MoveTowards(vel.x, want, 25f * dt);
            var b = StepPhysics(dt, gravity);
            if (Now == State.Charge && (b.hitLeft || b.hitRight))
            {
                // horns into the rock: dazed
                vel.x = -facing * 1.5f;
                stunTimer = dazeTime;
                Now = State.Rest; t = dazeTime;
                Fx.Debris(new Vector2(pos.x + facing * 0.45f, pos.y + 0.5f), new Color(0.75f, 0.68f, 0.55f), 6);
                Sfx.Play("thud", pos, 0.9f, 0.8f);
                Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "*", Color.white, 0.6f);
            }
            CheckSpikes(b);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Paw ? 2 : Now == State.Charge ? 3 : Mathf.Abs(vel.x) > 0.1f ? (int)(Time.time * 5f) % 2 : 0;
            sr.sprite = frames[f];
        }
    }
}

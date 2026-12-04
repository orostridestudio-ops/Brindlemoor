using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: the hedgehog. It waddles its floor. When the player is near on its level it stops and bristles
    /// (the tell: the spines shiver) - and while bristling a blow from in front glances off - then fires three spines in
    /// a fan at the player (one level, two rising), 1 harm each, about five cells far. Duck the low one; jump or step
    /// back from them all. Then it sags, out of breath, and can be struck. Two blows; only a blade or a shot kills it:
    /// landing on its back hurts the player (1), with no bounce. Touching it otherwise does nothing.
    /// </summary>
    public class Hedgehog : Enemy
    {
        public float speed = 1f;
        public float sight = 3.2f;
        public float bristleTime = 0.5f;
        public float spineSpeed = 9f, spineRange = 5f;
        public float breathTime = 1f, restTime = 2f;
        public string spineId = "quill";
        [Tooltip("Pictures: walking 0/1, bristling, just fired.")] public Sprite[] frames;

        public enum State { Walk, Bristle, Spent }
        public State Now { get; private set; }
        public int Volleys { get; private set; }
        float t, rest;

        public override bool Attacking => false;           // its harm is in its spines

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt; rest -= dt;
            switch (Now)
            {
                case State.Bristle:
                    vel.x = 0f;
                    if (t <= 0f) { Fire(p); Now = State.Spent; t = breathTime; }
                    break;
                case State.Spent:
                    vel.x = 0f;
                    if (t <= 0f) { Now = State.Walk; rest = restTime; }
                    break;
                default:
                    {
                        bool sees = p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 1.2f && Mathf.Abs(p.pos.x - pos.x) < sight && World.LineClear(Center, p.Center);
                        if (sees && rest <= 0f && grounded && stunTimer <= 0f)
                        {
                            facing = p.pos.x > pos.x ? 1 : -1;
                            Now = State.Bristle; t = bristleTime;
                            Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                            Sfx.Play("hiss", pos, 0.5f, 1.6f);
                        }
                        else vel.x = grounded && stunTimer <= 0f ? PatrolStep() * speed : Mathf.MoveTowards(vel.x, 0f, 20f * dt);
                        break;
                    }
            }
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        void Fire(PlayerController p)
        {
            Volleys++;
            Sfx.Play("spit", pos, 0.6f, 1.5f);
            var from = new Vector2(pos.x + facing * 0.3f, pos.y + 0.3f);
            foreach (float deg in new[] { 0f, 18f, 36f })
            {
                float a = deg * Mathf.Deg2Rad;
                var s = World.SpawnById(spineId, from) as BossShot;
                if (s == null) continue;
                s.vel = new Vector2(facing * Mathf.Cos(a), Mathf.Sin(a)) * spineSpeed;
                s.lifetime = spineRange / spineSpeed;
                s.owner = this;
            }
        }

        public bool Bristling => Now == State.Bristle;

        public override bool TakeDamage(in DamageInfo d)
        {
            // bristling, a blow from in front glances off the spines
            if (Now == State.Bristle && d.type != DamageType.Explosion && d.source != null && (d.source.pos.x - pos.x) * facing > 0f)
            {
                Fx.Sparks(Center, new Color(0.95f, 0.9f, 0.75f), 4, 3f);
                Sfx.Play("clang", pos, 0.4f, 1.6f);
                return false;
            }
            return base.TakeDamage(d);
        }

        /// <summary>Landing on its back: the spines hurt the player (1) and there is no bounce; the hedgehog is unhurt.</summary>
        public override bool CounterStomp(PlayerController p)
        {
            if (p != null && p.InvulnTime <= 0f) p.TakeDamage(new DamageInfo(1, DamageType.Spikes, this, Vector2.zero, "a hedgehog's spines"));
            return true;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Bristle ? 2 : Now == State.Spent ? 3 : grounded && Mathf.Abs(vel.x) > 0.05f ? (int)(Time.time * 6f) % 2 : 0;
            sr.sprite = frames[f];
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: the hive beetle, dug into the wax floor - only its feelers show. Step onto it and it heaves up with its
    /// claws raised (the tell), then bites whoever is still on it: 1 harm. It does not turn. After the bite it stays out
    /// a while for breath - one blow kills it then - and digs back in. In its hole only a blast reaches it. Standing
    /// beside it does nothing.
    /// </summary>
    public class HiveBeetle : Enemy
    {
        public float windup = 0.5f, biteTime = 0.2f, restTime = 1.5f;
        [Tooltip("Pictures: hidden 0/1 (the feelers), out with claws raised, biting.")] public Sprite[] frames;

        public enum State { Hidden, Raise, Bite, Rest }
        public State Now { get; private set; }
        public bool Out => Now != State.Hidden;
        float t;
        bool struck;

        public override bool Attacking => false;           // the bite is dealt here
        public override bool IsStompable => false;

        public override void Configure(SpawnPoint sp)
        {
            facing = sp.dir != 0 ? sp.dir : 1;
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt;
            vel = Vector2.zero;
            switch (Now)
            {
                case State.Hidden:
                    if (p != null && !p.IsDead && OnIt(p))
                    {
                        Now = State.Raise; t = windup;
                        Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                        Sfx.Play("beetle_click", pos, 0.5f, 1f);
                        Fx.Dust(pos, 2);
                    }
                    break;
                case State.Raise:
                    if (t <= 0f) { Now = State.Bite; t = biteTime; struck = false; Sfx.Play("snap", pos, 0.6f, 1.1f); }
                    break;
                case State.Bite:
                    if (!struck && p != null && !p.IsDead && OnIt(p))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, new Vector2(Mathf.Sign(p.Center.x - Center.x) * 3f, 5f), "a hive beetle"));
                    }
                    if (t <= 0f) { Now = State.Rest; t = restTime; }
                    break;
                default:
                    if (t <= 0f) { Now = State.Hidden; Fx.Dust(pos, 2); }
                    break;
            }
        }

        /// <summary>The player's feet on it: over its cell, on its floor.</summary>
        bool OnIt(PlayerController p) =>
            Mathf.Abs(p.pos.x - pos.x) < size.x * 0.5f + p.size.x * 0.5f - 0.05f && p.pos.y > pos.y - 0.2f && p.pos.y < pos.y + 0.9f;

        public override bool TakeDamage(in DamageInfo d)
        {
            if (!Out && d.type != DamageType.Explosion) return false;       // in its hole only a blast reaches it
            return base.TakeDamage(new DamageInfo(d.amount, d.type, d.source, Vector2.zero, d.cause));
        }

        protected override void OnHurt(in DamageInfo d) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Raise ? 2 : Now == State.Bite || Now == State.Rest ? 3 : (int)(Time.time * 3f + pos.x) % 2;
            sr.sprite = frames[f];
        }
    }
}

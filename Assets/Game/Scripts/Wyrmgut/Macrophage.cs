using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: the macrophage, a pale heap of a cell that crawls the floors. It eats what is thrown at it: a rock (or
    /// anything else thrown that does not break on it) goes into its body - it swells round it - and a moment later it
    /// spits it straight back at the player. A bomb it swallows goes off inside it: that is the end of it. Close by on its
    /// floor it draws itself up with a "!" (the tell) and flings an arm of itself out along the floor (1). Three blows.
    /// Touching it at any other time does nothing.
    /// </summary>
    public class Macrophage : Enemy
    {
        public float speed = 0.7f;
        [Tooltip("How far along its floor it notices the player (cells).")] public float noticeRange = 6f;
        [Tooltip("How near it comes before it lashes (cells, ahead of it).")] public float lashRange = 2f;
        public float tellTime = 0.6f;
        public float lashTime = 0.3f;
        [Tooltip("How far its arm reaches along the floor (cells from its middle).")] public float lashReach = 2.2f;
        public float recoverTime = 0.9f;
        [Tooltip("Seconds it holds what it swallowed before it spits it back.")] public float holdTime = 0.8f;
        public float spitTime = 0.3f;
        [Tooltip("How hard it spits (cells/s, along and up).")] public Vector2 spitSpeed = new Vector2(9f, 3.5f);
        [Tooltip("Crawling, crawling, drawn up (the tell), lashing, swollen round what it ate, spitting.")] public Sprite[] frames;

        public enum S { Crawl, Tell, Lash, Recover, Full, Spit }
        public S Now { get; private set; }
        float t;
        bool struck;
        Item swallowed;
        bool swallowedCouldPick;
        Vector3 swallowedScale;

        public override bool Attacking => false;          // the lash is dealt here, not by touch
        /// <summary>What it holds in its body now (tests).</summary>
        public Item Swallowed => swallowed;

        Rect LashRect => facing > 0 ? new Rect(pos.x + 0.3f, pos.y, lashReach, 0.7f) : new Rect(pos.x - 0.3f - lashReach, pos.y, lashReach, 0.7f);

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt;
            bool sameFloor = p != null && !p.IsDead && !Gut.CellWarded && Mathf.Abs(p.pos.y - pos.y) < 0.9f && Mathf.Abs(p.pos.x - pos.x) < noticeRange;
            switch (Now)
            {
                case S.Crawl:
                    if (stunTimer > 0f || !grounded) { vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt); break; }
                    if (sameFloor && Mathf.Abs(p.pos.x - pos.x) > 0.1f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (sameFloor && Mathf.Abs(p.pos.x - pos.x) < lashRange && World.LineClear(Center, p.Center))
                    {
                        Now = S.Tell; t = tellTime; vel.x = 0f;
                        Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.55f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                        Sfx.Play("shroom_swell", pos, 0.5f, 0.9f);
                        break;
                    }
                    vel.x = sameFloor && !BlockedAhead(facing) ? facing * speed : PatrolStep() * speed * 0.6f;
                    break;
                case S.Tell:
                    vel.x = 0f;
                    if (t <= 0f) { Now = S.Lash; t = lashTime; struck = false; Sfx.Play("whip", pos, 0.6f, 0.7f); }
                    break;
                case S.Lash:
                    vel.x = 0f;
                    if (!struck && p != null && !p.IsDead && LashRect.Overlaps(p.Bounds))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(facing * 5f, 4f), "a macrophage"));
                    }
                    if (t <= 0f) { Now = S.Recover; t = recoverTime; }
                    break;
                case S.Recover:
                    vel.x = 0f;
                    if (t <= 0f) Now = S.Crawl;
                    break;
                case S.Full:
                    vel.x = 0f;
                    if (p != null && Mathf.Abs(p.pos.x - pos.x) > 0.1f) facing = p.pos.x > pos.x ? 1 : -1;
                    if (swallowed == null || swallowed.Dead) { swallowed = null; Now = S.Crawl; break; }
                    if (t <= 0f && !(swallowed is Bomb)) Spit();          // (a bomb it keeps: it goes off inside it)
                    break;
                case S.Spit:
                    vel.x = 0f;
                    if (t <= 0f) Now = S.Crawl;
                    break;
            }
            HoldInside();
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        /// <summary>What it ate stays in the middle of its body (a bomb burning there, a rock hidden in it).</summary>
        void HoldInside()
        {
            if (swallowed == null) return;
            if (swallowed.Dead) { swallowed = null; return; }
            swallowed.pos = swallowed.prevPos = new Vector2(pos.x, pos.y + 0.1f);
            swallowed.vel = Vector2.zero;
        }

        void Swallow(Item it)
        {
            swallowed = it;
            swallowedCouldPick = it.canPickUp;
            swallowedScale = it.transform.localScale;
            it.canPickUp = false;
            it.Place(Vector2.zero);
            if (!(it is Bomb)) it.transform.localScale = Vector3.zero;          // (a bomb is seen burning inside it)
            Now = S.Full; t = holdTime;
            Sfx.Play("gulp", pos, 0.8f, 1.1f);
            HoldInside();
        }

        void Spit()
        {
            var it = swallowed;
            Release();
            Now = S.Spit; t = spitTime;
            if (it == null || it.Dead) return;
            var p = Player;
            int dir = p != null ? (p.pos.x >= pos.x ? 1 : -1) : facing;
            if (Gut.CellWarded) dir = -dir;                     // (the Host Charm: it takes the player for its own and spits away from them)
            facing = dir;
            it.pos = it.prevPos = new Vector2(pos.x + dir * 0.7f, pos.y + 0.4f);
            it.Throw(this, new Vector2(dir * spitSpeed.x, spitSpeed.y));
            Sfx.Play("spit", pos, 0.8f, 0.9f);
        }

        /// <summary>Lets go of what it holds, as it was (it can be picked up and seen again).</summary>
        void Release()
        {
            if (swallowed == null) return;
            if (!swallowed.Dead)
            {
                swallowed.canPickUp = swallowedCouldPick;
                swallowed.transform.localScale = swallowedScale;
            }
            swallowed = null;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            // something thrown at it (that is loose, not held) is eaten, not felt - a bomb too
            if (!Dead && swallowed == null && d.source is Item it && it.holder == null && !it.Dead
                && (d.type == DamageType.Thrown || d.type == DamageType.Falling))
            {
                Swallow(it);
                return false;
            }
            return base.TakeDamage(d);
        }

        /// <summary>A bomb going off inside it is the end of it, whatever its health.</summary>
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            if (!Dead && swallowed is Bomb && (center - Center).sqrMagnitude < 1f)
            {
                swallowed = null;
                health = 1;
                base.OnExplosion(center, radius, source, generation, Mathf.Max(damage, maxHealth));
                return;
            }
            base.OnExplosion(center, radius, source, generation, damage);
        }

        protected override void Die(in DamageInfo d)
        {
            Release();
            base.Die(d);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 6) return;
            sr.sprite = frames[Now switch
            {
                S.Tell => 2,
                S.Lash => 3,
                S.Full => 4,
                S.Spit => 5,
                _ => Mathf.Abs(vel.x) > 0.05f ? (World.Frame / 14) % 2 : 0,
            }];
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy's trap: a great flower lying open on the floor, its petals lined with teeth. Step on it and
    /// it trembles (the warning) and then snaps shut on whatever is still on it (2 - the Briar Gloves make it 1),
    /// throwing them up and off; it chews for a while, shut and harmless, then opens again. Jump it, or step on and
    /// straight off again, or strike it while it lies open - it snaps at nothing and you walk over it shut. Creatures
    /// and thrown things set it off too. Placed by the level generator (AreaConfig.snapjawChance) on plain floor with
    /// room over it to jump; the Thornwarden throws seeds that open into ones that wither by themselves (Sow).
    /// </summary>
    public class Snapjaw : Entity
    {
        public int damage = 2;
        [Tooltip("Seconds it trembles between being stepped on and snapping: the warning.")] public float warnTime = 0.38f;
        [Tooltip("Seconds it stays shut, chewing, before it opens again.")] public float shutTime = 2.2f;
        [Tooltip("How high over it the snap reaches (a jump clears it).")] public float biteHeight = 1.05f;
        [Tooltip("Pictures: open, trembling, shut.")] public Sprite[] frames;
        [Tooltip("Above 0: one sown by the Thornwarden's seed - it buds (shut) this long first ...")] public float sownBud;
        [Tooltip("... then lies open this long and withers.")] public float sownLife;

        enum State { Open, Trembling, Shut }
        State state;
        float timer, life = -1f, budding;
        int shown = -1;

        public override bool IsHazard => true;
        public bool Open => state == State.Open && budding <= 0f;
        public bool Trembling => state == State.Trembling;
        public bool Shut => state == State.Shut;
        /// <summary>How many times it has bitten the player (tests).</summary>
        public int Bites { get; private set; }

        Rect BiteRect => new Rect(pos.x - size.x * 0.5f, pos.y, size.x, biteHeight);
        Rect StepRect => new Rect(pos.x - size.x * 0.45f, pos.y, size.x * 0.9f, 0.4f);

        /// <summary>One thrown by the Thornwarden: it buds (shut, harmless) for a moment, lies open so long, then withers.</summary>
        public void Sow(float bud, float lasts)
        {
            budding = bud; life = bud + lasts;
            state = State.Shut; timer = bud;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sownLife > 0f) Sow(sownBud, sownLife);
        }

        public override void Tick(float dt)
        {
            if (life > 0f) { life -= dt; if (life <= 0f && state != State.Trembling) { Fx.Debris(Center, new Color(0.5f, 0.35f, 0.3f), 6); Despawn(); return; } }
            if (budding > 0f) budding -= dt;
            timer -= dt;
            switch (state)
            {
                case State.Open:
                    if (AutoTest.Active) return;            // the test bot replays a plan made without them
                    if (SomethingOn()) { state = State.Trembling; timer = warnTime; Sfx.Play("snapjaw_tremble", pos, 0.6f); }
                    break;
                case State.Trembling:
                    if (timer <= 0f) Snap();
                    break;
                case State.Shut:
                    if (timer <= 0f) { state = State.Open; Sfx.Play("snapjaw_open", pos, 0.4f); }
                    break;
            }
        }

        bool SomethingOn()
        {
            var p = World.Player;
            if (p != null && !p.IsDead && StepRect.Overlaps(p.Bounds)) return true;
            foreach (var e in World.Entities)
                if (e != this && !e.Dead && (e is Enemy && !(e is Boss) || e.IsItem) && StepRect.Overlaps(e.Bounds)) return true;
            return false;
        }

        void Snap()
        {
            state = State.Shut; timer = shutTime;
            Sfx.Play("snapjaw_snap", pos, 0.9f);
            Fx.Debris(Center, new Color(0.75f, 0.3f, 0.35f), 4);
            var p = World.Player;
            if (p != null && !p.IsDead && BiteRect.Overlaps(p.Bounds))
            {
                int dmg = Mathf.Max(1, damage - (Bramble.ThornProof(p) ? 1 : 0));
                int away = p.pos.x >= pos.x ? 1 : -1;
                if (p.TakeDamage(new DamageInfo(dmg, DamageType.Contact, this, new Vector2(away * 4f, 11f), "a snapjaw"))) Bites++;
            }
            foreach (var e in World.Entities)
                if (e is Enemy en && !en.Dead && !(en is Boss) && BiteRect.Overlaps(en.Bounds))
                    en.TakeDamage(new DamageInfo(damage, DamageType.Crush, this, new Vector2(0f, 8f), "a snapjaw"));
        }

        /// <summary>A stroke on it while it lies open: it snaps at nothing.</summary>
        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            if (state != State.Open || budding > 0f) return;
            state = State.Trembling; timer = 0.05f;
        }
        public override bool CanBeHitByItems => Open;
        public override bool TakeDamage(in DamageInfo d)
        {
            if (state != State.Open || budding > 0f) return false;
            state = State.Trembling; timer = 0.05f;
            return true;
        }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            Fx.Debris(Center, new Color(0.75f, 0.3f, 0.35f), 8);
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            int f = state == State.Open ? 0 : state == State.Trembling ? 1 : 2;
            if (sr == null || frames == null || frames.Length < 3) return;
            if (state == State.Trembling) sr.transform.localPosition = new Vector3(Mathf.Sin(Time.time * 70f) * 0.04f, 0f, 0f);
            else sr.transform.localPosition = Vector3.zero;
            if (f == shown) return;
            shown = f;
            sr.sprite = frames[f];
        }
    }
}

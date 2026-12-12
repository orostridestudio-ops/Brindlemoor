using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut's trap: a carpet of villi, three to five cells of soft hairs on a plain floor. Step on it and the hairs
    /// stand up stiff, a "!" over them ('warnTime': the warning - jump or walk off now and nothing happens); stay and they
    /// wrap the feet, holding the player 'holdTime', then squeeze ('damage'). Then they let go and lie limp 'restTime'
    /// before they can take hold again. A stroke of the blade cuts them down for 'regrowTime'; a blast tears the carpet
    /// out for good. Creatures walk over it unharmed. Placed by the level generator (AreaConfig.villiChance, Gut.Fill)
    /// on plain floor; the route check leaves it out (it is dodged).
    /// </summary>
    public class Villi : Entity
    {
        public int damage = 1;
        [Tooltip("Seconds the hairs stand stiff before they wrap the feet: the warning.")] public float warnTime = 0.6f;
        [Tooltip("Seconds they hold the player before the squeeze.")] public float holdTime = 1.2f;
        [Tooltip("Seconds they lie limp after letting go, before they can take hold again.")] public float restTime = 1.5f;
        [Tooltip("Seconds a cut carpet takes to grow back.")] public float regrowTime = 9f;
        [Tooltip("Pictures (one cell): swaying, swaying the other way, stiff (the warning), wrapped tight.")] public Sprite[] frames;

        enum State { Idle, Stiff, Grip, Rest, Cut }
        State state;
        float timer;
        int width = 3;
        SpriteRenderer[] cells;
        int shown = -1;

        public override bool IsHazard => true;
        public bool Stiff => state == State.Stiff;
        public bool Gripping => state == State.Grip;
        public bool IsCut => state == State.Cut;
        public int Width => width;
        /// <summary>How many times it has squeezed the player (tests).</summary>
        public int Squeezes { get; private set; }

        Rect StepRect => new Rect(pos.x - width * 0.5f, pos.y, width, 0.45f);

        public override void Configure(SpawnPoint sp)
        {
            width = Mathf.Max(1, sp.param);
            pos = new Vector2(sp.cell.x + width * 0.5f, sp.cell.y);
            size = new Vector2(width, 0.8f);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sr == null) return;
            // one picture per cell: the prefab's own renderer is the first, copies of it the rest
            cells = new SpriteRenderer[width];
            cells[0] = sr;
            for (int k = 1; k < width; k++)
            {
                var go = Instantiate(sr.gameObject, sr.transform.parent);
                cells[k] = go.GetComponent<SpriteRenderer>();
            }
            for (int k = 0; k < width; k++) cells[k].transform.localPosition = new Vector3(k + 0.5f - width * 0.5f, 0f, 0f);
        }

        public override void Tick(float dt)
        {
            timer -= dt;
            var p = World.Player;
            bool on = p != null && !p.IsDead && p.grounded && StepRect.Overlaps(p.Bounds);
            switch (state)
            {
                case State.Idle:
                    if (AutoTest.Active) return;            // the test bot replays a plan made without them
                    if (!on) return;
                    state = State.Stiff; timer = warnTime;
                    Fx.Text(new Vector2(Mathf.Clamp(p.pos.x, pos.x - width * 0.5f + 0.3f, pos.x + width * 0.5f - 0.3f), pos.y + 1.15f), "!", new Color(1f, 0.85f, 0.3f), warnTime);
                    Sfx.Play("rustle", pos, 0.6f, 1.4f);
                    break;
                case State.Stiff:
                    if (!on) { state = State.Idle; return; }        // stepped off (or jumped) in time
                    if (timer > 0f) return;
                    state = State.Grip; timer = holdTime;
                    p.HoldStill(holdTime);
                    Sfx.Play("cloth_wrap", p.pos, 0.8f, 0.8f);
                    break;
                case State.Grip:
                    if (timer > 0f) return;
                    state = State.Rest; timer = restTime;
                    Sfx.Play("sticky", pos, 0.8f, 0.7f);
                    if (p != null && !p.IsDead && new Rect(StepRect.x, pos.y, width, 1.2f).Overlaps(p.Bounds))
                        if (p.TakeDamage(new DamageInfo(damage, DamageType.Contact, this, new Vector2(0f, 6f), "villi"))) Squeezes++;
                    break;
                case State.Rest:
                    if (timer <= 0f) state = State.Idle;
                    break;
                case State.Cut:
                    if (timer <= 0f) { state = State.Idle; Sfx.Play("bramble_grow", pos, 0.4f, 1.3f); }
                    break;
            }
        }

        /// <summary>A stroke cuts the hairs down (not while they hold someone: the blade is not free then).</summary>
        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            if (state == State.Grip || state == State.Cut) return;
            Cut();
        }
        public override bool CanBeHitByItems => state == State.Idle || state == State.Stiff;
        public override bool TakeDamage(in DamageInfo d)
        {
            if (!CanBeHitByItems) return false;
            Cut();
            return true;
        }
        void Cut()
        {
            state = State.Cut; timer = regrowTime;
            Fx.Debris(Center, new Color(0.85f, 0.4f, 0.45f), 4);
            Sfx.Play("bramble_cut", pos, 0.7f, 1.2f);
        }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            Fx.Debris(Center, new Color(0.85f, 0.4f, 0.45f), 8);
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (cells == null || frames == null || frames.Length < 4) return;
            bool cut = state == State.Cut;
            int f = state == State.Stiff ? 2 : state == State.Grip ? 3 : (World.Frame / 30) % 2;
            for (int k = 0; k < cells.Length; k++)
            {
                if (cells[k] == null) continue;
                cells[k].enabled = !cut;
                float x = k + 0.5f - width * 0.5f;
                float quiver = state == State.Stiff ? (World.Frame % 4 < 2 ? 0.02f : -0.02f) : 0f;
                cells[k].transform.localPosition = new Vector3(x + quiver, 0f, 0f);
                // (the swaying frames alternate cell by cell, so the carpet waves instead of blinking all at once)
                int ff = f < 2 ? (f + k) % 2 : f;
                if (shown != f || cells[k].sprite != frames[ff]) cells[k].sprite = frames[ff];
            }
            shown = f;
        }
    }
}

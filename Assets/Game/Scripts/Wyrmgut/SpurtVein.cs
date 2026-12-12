using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: a spurting vein, a living vessel grown out of a wall just over the floor, beating. With the player on its
    /// floor in front of it, it swells with a "!" over it (the tell) and spurts a jet of blood straight out along the floor,
    /// as far as the first rock (1, and a shove away from the wall): crouch under it or jump it. Then it rests a while. One stroke cuts it
    /// open - it hangs slack a moment and is gone. Touching it does nothing. Placed by the level generator on the walls
    /// beside plain floors (AreaConfig.veinChance, Gut.Fill); spawn dir is the way it faces (out of its wall).
    /// </summary>
    public class SpurtVein : Enemy
    {
        [Tooltip("How far out along its floor it notices the player and its jet can reach (cells).")] public int reach = 8;
        public float tellTime = 0.6f;
        [Tooltip("How long the jet is out: a burst, short enough to be jumped.")] public float spurtTime = 0.25f;
        public float restTime = 1.8f;
        [Tooltip("Height of the jet over the floor (cells): its middle.")] public float jetHeight = 0.81f;
        [Tooltip("Beating, beating, swollen (the tell), spurting, cut open.")] public Sprite[] frames;
        [Tooltip("A length of the jet (16 px, two frames to ripple) and the splash where it meets rock.")] public Sprite[] jetFrames;
        public Sprite splashSprite;

        public enum S { Beat, Tell, Spurt, Rest, Cut }
        public S Now { get; private set; }
        float t;
        bool struck;
        int jetCells;
        bool jetHitsRock;
        DamageInfo death;
        SpriteRenderer[] jet;
        SpriteRenderer splash;
        const int MaxCells = 10;

        public override bool Attacking => false;          // the jet is dealt here
        public override bool IsStompable => false;
        /// <summary>The jet is out now (tests).</summary>
        public bool Spurting => Now == S.Spurt;
        /// <summary>How many cells the jet runs out (tests).</summary>
        public int JetCells => jetCells;
        /// <summary>The face of its wall (x).</summary>
        float Face => pos.x - facing * 0.375f;

        public override void Configure(SpawnPoint sp)
        {
            facing = sp.dir < 0 ? -1 : 1;
            float face = facing > 0 ? sp.cell.x : sp.cell.x + 1;
            pos = new Vector2(face + facing * 0.375f, sp.cell.y);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            t = Random.Range(0.3f, 1f);
            if (sr == null) return;
            jet = new SpriteRenderer[MaxCells];
            for (int k = 0; k < MaxCells; k++)
            {
                var go = new GameObject("Jet");
                go.transform.SetParent(transform, false);
                jet[k] = go.AddComponent<SpriteRenderer>();
                jet[k].sharedMaterial = sr.sharedMaterial;
                jet[k].sortingLayerID = sr.sortingLayerID;
                jet[k].sortingOrder = sr.sortingOrder - 1;          // (out from behind its valve)
                jet[k].enabled = false;
            }
            var sgo = new GameObject("Splash");
            sgo.transform.SetParent(transform, false);
            splash = sgo.AddComponent<SpriteRenderer>();
            splash.sharedMaterial = sr.sharedMaterial;
            splash.sortingLayerID = sr.sortingLayerID;
            splash.sortingOrder = sr.sortingOrder + 2;
            splash.sprite = splashSprite;
            splash.enabled = false;
        }

        /// <summary>How far the jet would run out now: open air from its valve to the first rock (at most 'reach').</summary>
        void MeasureJet()
        {
            var g = World.Grid;
            int y = Mathf.FloorToInt(pos.y + jetHeight);
            int x0 = facing > 0 ? Mathf.RoundToInt(Face) : Mathf.RoundToInt(Face) - 1;
            jetCells = 0; jetHitsRock = false;
            for (int k = 0; k < Mathf.Min(reach, MaxCells); k++)
            {
                int x = x0 + facing * k;
                if (g.IsSolid(x, y)) { jetHitsRock = true; break; }
                jetCells++;
            }
        }

        Rect JetRect
        {
            get
            {
                float start = Face + facing * 0.55f, len = Mathf.Max(0f, jetCells - 0.55f);          // (from its valve to the rock)
                float y0 = pos.y + jetHeight - 0.2f;
                return facing > 0 ? new Rect(start, y0, len, 0.4f) : new Rect(start - len, y0, len, 0.4f);
            }
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            vel = Vector2.zero;
            var p = Player;
            t -= dt;
            switch (Now)
            {
                case S.Beat:
                    if (t > 0f || p == null || p.IsDead || stunTimer > 0f) break;
                    MeasureJet();
                    float ahead = (p.pos.x - Face) * facing;
                    if (Mathf.Abs(p.pos.y - pos.y) < 0.6f && ahead > 0f && ahead < jetCells + 0.3f && World.LineClear(new Vector2(Face + facing * 0.6f, pos.y + jetHeight), p.Center))
                    {
                        Now = S.Tell; t = tellTime;
                        Fx.Text(new Vector2(pos.x, pos.y + 1.95f), "!", new Color(1f, 0.85f, 0.3f), 0.5f);
                        Sfx.Play("heart_throb", pos, 0.6f, 1.6f);
                    }
                    break;
                case S.Tell:
                    if (t > 0f) break;
                    MeasureJet();
                    Now = S.Spurt; t = spurtTime; struck = false;
                    Sfx.Play("splash", pos, 0.7f, 1.4f);
                    break;
                case S.Spurt:
                    if (!struck && p != null && !p.IsDead && JetRect.Overlaps(p.StandingBounds))          // (crouched, it passes over)
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(facing * 6f, 4f), "a spurting vein"));
                    }
                    if (t <= 0f) { Now = S.Rest; t = restTime; }
                    break;
                case S.Rest:
                    if (t <= 0f) { Now = S.Beat; t = 0.2f; }
                    break;
                case S.Cut:
                    if (t <= 0f) base.Die(death);
                    break;
            }
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (Now == S.Cut) return false;
            return base.TakeDamage(new DamageInfo(d.amount, d.type, d.source, Vector2.zero, d.cause));
        }

        /// <summary>Cut open: it hangs slack a moment (its last drip) before it is gone.</summary>
        protected override void Die(in DamageInfo d)
        {
            if (Now == S.Cut) return;
            death = d;
            Now = S.Cut; t = 1.2f;
            Fx.Blood(Center, bloodColor, 10);
            Sfx.Play("splash", pos, 0.6f, 0.8f);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 5) return;
            sr.sprite = frames[Now switch
            {
                S.Tell => 2,
                S.Spurt => 3,
                S.Cut => 4,
                _ => (World.Frame / (Now == S.Rest ? 30 : 20)) % 2,
            }];
            sr.transform.localPosition = Now == S.Tell ? new Vector3(World.Frame % 4 < 2 ? 0.02f : -0.02f, 0f, 0f) : Vector3.zero;
            if (jet == null || jetFrames == null || jetFrames.Length < 2) return;
            bool on = Now == S.Spurt;
            for (int k = 0; k < MaxCells; k++)
            {
                bool show = on && k < jetCells;
                jet[k].enabled = show;
                if (!show) continue;
                jet[k].sprite = jetFrames[(World.Frame / 4 + k) % 2];
                jet[k].flipX = facing < 0;
                // (the entity's own picture is flipped by facing; the jet's lengths are laid out from the valve outwards)
                float x = (Face + facing * (k + 0.5f)) - pos.x;
                jet[k].transform.localPosition = new Vector3(x, jetHeight, 0f);
            }
            if (splash != null)
            {
                splash.enabled = on && jetHitsRock && jetCells > 0;
                if (splash.enabled) splash.transform.localPosition = new Vector3(Face + facing * jetCells - pos.x, jetHeight, 0f);
            }
        }
    }
}

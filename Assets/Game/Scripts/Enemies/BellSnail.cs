using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Shardlight Geode: the bell snail, upside down under the roof, its shell a bell of crystal. It creeps along the
    /// roof after the player. With the player below it and near, it stops and rings: the shell glows and shakes and
    /// a faint circle shows how far the note will reach (the tell), then the note goes out - whoever is still inside
    /// the circle loses 1, and every resonant crystal inside it starts ringing (and bursts, its shards cutting player
    /// and creatures alike). Then it rests a while, silent. Touching it does nothing; one blow or one thrown thing
    /// kills it.
    /// </summary>
    public class BellSnail : Enemy
    {
        public float speed = 1f;
        public float sight = 4.5f, reach = 3f;
        public float humTime = 0.8f, restTime = 2.5f;
        public Material ringMaterial;
        [Tooltip("The warning: a dashed ring at the edge of its reach (drawn 6 cells across, scaled to the reach).")] public Sprite warnSprite;
        [Tooltip("The note: a ring of sound, drawn three times growing out from the snail.")] public Sprite waveSprite;
        [Tooltip("Pictures: creeping 0/1, ringing (glowing, shaking), resting (dim).")] public Sprite[] frames;

        public enum State { Creep, Hum, Rest }
        public State Now { get; private set; }
        public int Rings { get; private set; }
        float t, waveT = 99f;
        SpriteRenderer warn;
        readonly SpriteRenderer[] waves = new SpriteRenderer[3];
        const float WaveLife = 0.35f, WaveGap = 0.08f;

        public override bool Attacking => false;           // the note does the harm

        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = sp.dir != 0 ? sp.dir : 1; }

        public override void OnSpawn()
        {
            base.OnSpawn();
            warn = MakeRing("Warn", warnSprite);
            for (int i = 0; i < waves.Length; i++) waves[i] = MakeRing("Wave", waveSprite);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var g = World.Grid;
            int roofY = Mathf.FloorToInt(pos.y + size.y + 0.05f);
            if (!g.IsSolid(Mathf.FloorToInt(pos.x), roofY)) { Die(new DamageInfo(1, DamageType.Fall, null, Vector2.zero, "a fall")); return; }   // its roof is gone
            var p = Player;
            t -= dt; waveT += dt;
            vel = Vector2.zero;
            switch (Now)
            {
                case State.Hum:
                    if (t <= 0f) { Ring(p); Now = State.Rest; t = restTime; }
                    return;
                case State.Rest:
                    if (t <= 0f) Now = State.Creep;
                    return;
                default:
                    {
                        if (p == null || p.IsDead) return;
                        bool below = p.Center.y < Center.y - 0.3f;
                        Vector2 to = p.Center - Center;
                        if (below && to.sqrMagnitude < sight * sight && World.LineClear(Center, p.Center))
                        {
                            Now = State.Hum; t = humTime;
                            Sfx.Play("crystal_hum", pos, 0.7f, 1.6f);
                            return;
                        }
                        if (Mathf.Abs(to.x) > 0.3f && to.sqrMagnitude < 12f * 12f) { facing = to.x > 0f ? 1 : -1; Creep(facing, dt, roofY); }
                        return;
                    }
            }
        }

        /// <summary>The note: 1 to the player inside the circle, and every whole crystal inside it set ringing.</summary>
        void Ring(PlayerController p)
        {
            Rings++;
            waveT = 0f;
            Sfx.Play("gem", pos, 1f, 0.8f);
            Fx.Motes(Center, new Color(0.8f, 0.7f, 1f), 10, reach * 0.6f, reach * 0.6f);
            if (p != null && !p.IsDead && (p.Center - Center).sqrMagnitude < reach * reach)
                p.TakeDamage(new DamageInfo(1, DamageType.Generic, this, new Vector2(Mathf.Sign(p.Center.x - Center.x) * 3f, 3f), "a bell snail's note"));
            foreach (var e in World.Entities)
                if (e is ResonantCrystal c && !c.Dead && c.Whole && (c.Center - Center).sqrMagnitude < reach * reach) c.Ring();
        }

        /// <summary>Along the roof, only where there is roof to hold and room to hang.</summary>
        void Creep(int dir, float dt, int roofY)
        {
            var g = World.Grid;
            float nx = pos.x + dir * speed * dt;
            int edge = Mathf.FloorToInt(nx + dir * size.x * 0.5f), row = Mathf.FloorToInt(pos.y + 0.1f);
            if (!g.IsSolid(edge, roofY) || g.IsSolid(edge, row) || g.IsSolid(edge, roofY - 1)) return;
            pos.x = nx;
        }

        /// <summary>A hidden ring picture of its own (not a child: it must not turn with the snail), unlit, behind it.</summary>
        SpriteRenderer MakeRing(string name, Sprite sprite)
        {
            if (sprite == null) return null;
            var go = new GameObject("BellSnail" + name);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            if (ringMaterial != null) r.sharedMaterial = ringMaterial;
            if (sr != null) { r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1; }
            r.enabled = false;
            return r;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            Color lilac = new Color(0.84f, 0.75f, 1f);
            float full = reach * 2f / 6f;                       // (the pictures are 6 cells across)
            if (warn != null)
            {
                bool show = !Dead && Now == State.Hum;
                warn.enabled = show;
                if (show)
                {
                    warn.transform.position = Center;
                    warn.transform.localScale = Vector3.one * full;
                    warn.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 40f);
                    lilac.a = 0.4f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 14f));
                    warn.color = lilac;
                }
            }
            for (int i = 0; i < waves.Length; i++)
            {
                var w = waves[i];
                if (w == null) continue;
                float lt = waveT - i * WaveGap;
                bool show = !Dead && lt >= 0f && lt < WaveLife;
                w.enabled = show;
                if (!show) continue;
                float k = lt / WaveLife;
                w.transform.position = Center;
                w.transform.localScale = Vector3.one * full * Mathf.Lerp(0.3f, 1f, k);
                lilac.a = 1f - 0.85f * k;
                w.color = lilac;
            }
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Hum ? 2 : Now == State.Rest ? 3 : (int)(Time.time * 2f + pos.x) % 2;
            sr.sprite = frames[f];
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (warn != null) Destroy(warn.gameObject);
            foreach (var w in waves) if (w != null) Destroy(w.gameObject);
        }
    }
}

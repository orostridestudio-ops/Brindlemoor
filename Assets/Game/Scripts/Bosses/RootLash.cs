using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Elderbark's lash: leaves are tossed up out of the floor where it will come out, then a long root breaks out, rears up
    /// and arches over, sways a moment (all of that the warning; it does not hurt yet), then comes down flat along the floor (2) and throws a wave on ahead of its tip (jump it).
    /// It lies there a moment and sinks back. Its base is where it stands; it comes down towards 'dir'. Get behind
    /// its base, or out past its tip and over the wave. Spawn it on the floor and call Arm(owner, dir).
    /// </summary>
    public class RootLash : Entity
    {
        public int damage = 2;
        [Tooltip("Seconds from the first earth spurting up to it coming down: the warning.")] public float tellTime = 0.85f;
        [Tooltip("Of the warning, seconds only earth spurts up before the root breaks out.")] public float spurtTime = 0.3f;
        [Tooltip("Of the warning, seconds it takes breaking out before it rears over.")] public float breakTime = 0.12f;
        [Tooltip("How far along the floor it reaches from its base.")] public float length = 4.1f;
        [Tooltip("How high over the floor the root lies once down (a jump clears it).")] public float lieHeight = 0.9f;
        [Tooltip("Seconds it takes to come down.")] public float slamTime = 0.12f;
        [Tooltip("Seconds it lies on the floor before it sinks back.")] public float lieTime = 0.5f;
        public float sinkTime = 0.3f;
        public float waveSpeed = 8f;
        [Tooltip("Pictures: 0 breaking out, 1 reared over, 2 coming down, 3 down along the floor.")] public Sprite[] frames;

        enum Phase { Rear, Slam, Lie, Sink }
        Phase phase;
        float timer;
        bool struck;
        Entity owner;
        int dir = 1;

        public override bool IsHazard => true;
        public bool Rearing => phase == Phase.Rear;
        public bool Down => phase == Phase.Slam || phase == Phase.Lie;
        public int Dir => dir;
        public float Tip => pos.x + dir * length;
        /// <summary>What it strikes once it is down: the floor from its base to its tip.</summary>
        public Rect HitRect => new Rect(Mathf.Min(pos.x, Tip) - 0.3f, pos.y, length + 0.6f, lieHeight);

        public void Arm(Entity by, int towards)
        {
            owner = by; dir = towards >= 0 ? 1 : -1; facing = dir;
            phase = Phase.Rear; timer = tellTime; struck = false; broke = false;
        }

        bool broke;
        /// <summary>How long it has been warning.</summary>
        float Told => tellTime - timer;

        public override void Tick(float dt)
        {
            timer -= dt;
            if (owner == null || owner.Dead) { Despawn(); return; }
            switch (phase)
            {
                case Phase.Rear:
                    if (Told < spurtTime)
                    {
                        // leaves are tossed up where it will come out
                        float k = Told / spurtTime;
                        if (World.Frame % 4 == 0) Fx.Leaves(pos, 2, k);
                    }
                    else if (!broke)
                    {
                        broke = true;
                        Fx.Debris(pos + Vector2.up * 0.3f, new Color(0.45f, 0.32f, 0.22f), 6);
                        Sfx.Play("root_burst", pos, 0.8f);
                    }
                    if (timer <= 0f) { phase = Phase.Slam; timer = slamTime; }
                    break;
                case Phase.Slam:
                    if (timer <= 0f)
                    {
                        phase = Phase.Lie; timer = lieTime;
                        Fx.Shake(0.5f);
                        for (float x = 0.5f; x < length; x += 1f) Fx.Dust(new Vector2(pos.x + dir * x, pos.y), 2);
                        Sfx.Play("thud", pos, 1f, 0.55f);
                        // a wave on ahead of the tip
                        var s = World.SpawnById("shockwave", new Vector2(Tip + dir * 0.4f, pos.y + 0.02f)) as BossShot;
                        if (s != null) { s.vel = new Vector2(dir * waveSpeed, 0f); s.owner = owner; s.onFloor = true; s.Tint(new Color(0.45f, 0.32f, 0.2f)); }
                    }
                    break;
                case Phase.Lie:
                    if (timer <= 0f) { phase = Phase.Sink; timer = sinkTime; }
                    break;
                case Phase.Sink:
                    if (timer <= 0f) { Despawn(); return; }
                    break;
            }
            if (Down && !struck)
            {
                var p = World.Player;
                if (p != null && !p.IsDead && HitRect.Overlaps(p.Bounds))
                {
                    struck = true;
                    p.TakeDamage(new DamageInfo(damage, DamageType.Contact, owner, new Vector2(dir * 5f, 9f), "a root"));
                }
            }
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            // only earth at first; then it breaks out, rears over and sways; comes down; lies along the floor; sinks back
            int f = 3;
            float rot = 0f;
            switch (phase)
            {
                case Phase.Rear:
                    f = Told < spurtTime ? -1 : Told < spurtTime + breakTime ? 0 : 1;
                    if (f == 1) rot = Mathf.Sin(Time.time * 14f) * 2.5f;
                    break;
                case Phase.Slam: f = 2; break;
                case Phase.Lie: f = 3; break;
                case Phase.Sink: f = timer > sinkTime * 0.5f ? 3 : 0; break;
            }
            sr.enabled = f >= 0;
            if (f >= 0) sr.sprite = frames[f];
            sr.transform.localScale = Vector3.one;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, -dir * rot);
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Thornwarden's root: first the floor cracks and twitches where it will come up (the warning), then a thorny
    /// root bursts out of it, taller than a jump (2), stands a moment and sinks back. Step off the crack.
    /// Spawn it on the floor and call Arm(owner, warn).
    /// </summary>
    public class RootSpike : Entity
    {
        public int damage = 2;
        [Tooltip("Seconds it stands up out of the floor.")] public float upTime = 0.5f;
        [Tooltip("How high it reaches.")] public float height = 2.6f;
        [Tooltip("Pictures: the crack (warning), the root up.")] public Sprite[] frames;

        float warn, timer;
        bool up, struck;
        Entity owner;
        int shown = -1;

        public override bool IsHazard => true;
        public bool Up => up;
        public bool Warning => !up;
        public Rect HitRect => new Rect(pos.x - size.x * 0.5f, pos.y, size.x, height);

        public void Arm(Entity by, float warnTime)
        {
            owner = by; warn = warnTime; timer = warnTime; up = false; struck = false;
        }

        public override void Tick(float dt)
        {
            timer -= dt;
            if (owner == null || owner.Dead) { Despawn(); return; }
            if (!up)
            {
                if (World.Frame % 6 == 0) Fx.Dust(pos, 1);
                if (timer <= 0f)
                {
                    up = true; timer = upTime;
                    Fx.Debris(pos + Vector2.up * 0.3f, new Color(0.45f, 0.32f, 0.22f), 6);
                    Sfx.Play("root_burst", pos, 0.8f);
                }
                return;
            }
            var p = World.Player;
            if (!struck && p != null && !p.IsDead && HitRect.Overlaps(p.Bounds))
            {
                struck = true;
                p.TakeDamage(new DamageInfo(damage, DamageType.Contact, owner, new Vector2((p.pos.x >= pos.x ? 1 : -1) * 5f, 10f), "a root"));
            }
            if (timer <= 0f) Despawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 2) return;
            int f = up ? 1 : 0;
            if (up)
            {
                // it shoots up and sinks back
                float k = Mathf.Clamp01(timer / upTime);
                float rise = k > 0.75f ? (1f - k) / 0.25f : k < 0.3f ? k / 0.3f : 1f;
                sr.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, rise), 1f);
            }
            else sr.transform.localScale = Vector3.one;
            if (f == shown) return;
            shown = f;
            sr.sprite = frames[f];
        }
    }
}

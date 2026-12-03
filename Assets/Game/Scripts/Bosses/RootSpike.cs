using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Elderbark's spear: first the floor cracks where it will come up and leaves are tossed up out of it (the warning), then a thorny
    /// root bursts out of it, taller than a jump (2), stands a moment and sinks back. Step off the crack. The roots of
    /// its sweep are the same, only short enough to jump. Spawn it on the floor and call Arm(owner, warn).
    /// </summary>
    public class RootSpike : Entity
    {
        public int damage = 2;
        [Tooltip("Seconds it stands up out of the floor.")] public float upTime = 0.5f;
        [Tooltip("How high it reaches (the picture is drawn at this height).")] public float height = 2.7f;
        [Tooltip("Pictures: the crack (warning), the root up.")] public Sprite[] frames;

        float warn, timer, reach, standTime;
        bool up, struck;
        Entity owner;
        int shown = -1;

        public override bool IsHazard => true;
        public bool Up => up;
        public bool Warning => !up;
        public Rect HitRect => new Rect(pos.x - size.x * 0.5f, pos.y, size.x, reach);
        public float Reach => reach;

        /// <summary>Starts the warning. 'tall' and 'stands' (when above 0) make a shorter or quicker root than the prefab's.</summary>
        public void Arm(Entity by, float warnTime, float tall = -1f, float stands = -1f)
        {
            owner = by; warn = warnTime; timer = warnTime; up = false; struck = false;
            reach = tall > 0f ? tall : height;
            standTime = stands > 0f ? stands : upTime;
        }

        public override void Tick(float dt)
        {
            timer -= dt;
            if (owner == null || owner.Dead) { Despawn(); return; }
            if (!up)
            {
                // leaves are tossed up out of the crack, more and higher as it comes
                float k = warn > 0f ? 1f - Mathf.Clamp01(timer / warn) : 1f;
                if (World.Frame % 5 == 0) Fx.Leaves(pos, k > 0.5f ? 2 : 1, k);
                if (timer <= 0f)
                {
                    up = true; timer = standTime;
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
                float k = Mathf.Clamp01(timer / standTime);
                float rise = k > 0.75f ? (1f - k) / 0.25f : k < 0.3f ? k / 0.3f : 1f;
                sr.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, rise * reach / height), 1f);
            }
            else sr.transform.localScale = Vector3.one;
            if (f == shown) return;
            shown = f;
            sr.sprite = frames[f];
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Hourless's rain of hourglasses, one of them: a little hourglass that falls straight down from the ceiling,
    /// a thread of golden sand trailing above it; on the floor where it will land a small star of light blinks from the
    /// moment it starts to fall. It hurts whoever it falls on (1) and breaks on the floor: a flash, glass and gold
    /// flying, the sand settling.
    /// </summary>
    public class HourglassDrop : Entity
    {
        public Sprite trailSprite;
        [Tooltip("The star on the floor where it will land, two beats.")] public Sprite[] glintFrames;
        [Tooltip("Breaking: the flash, the pieces flying, the sand settling.")] public Sprite[] burstFrames;
        public float speed = 11f;

        Sprite glassSprite;
        SpriteRenderer trail, glint;
        float landY, t;
        bool broken;
        [System.NonSerialized] public Entity owner;

        public override bool IsHazard => !broken;
        public bool Broken => broken;
        /// <summary>Where it will land (tests).</summary>
        public float LandX => pos.x;
        /// <summary>Seconds until it reaches the floor (tests).</summary>
        public float LandIn => Mathf.Max(0f, (pos.y - landY) / Mathf.Max(0.01f, speed));

        public override void OnSpawn()
        {
            base.OnSpawn();
            broken = false; t = 0f;
            if (sr == null) return;
            if (glassSprite == null) glassSprite = sr.sprite;
            sr.sprite = glassSprite; sr.color = Color.white;
            if (trail == null)
            {
                trail = Child("trail", trailSprite, sr.sortingOrder - 1, transform);
                glint = Child("glint", glintFrames != null && glintFrames.Length > 0 ? glintFrames[0] : null, sr.sortingOrder, transform.parent);
            }
            // the floor under it: where it lands, and where the star shows
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x), y = Mathf.FloorToInt(pos.y);
            while (y > 0 && !g.IsSolid(x, y - 1)) y--;
            landY = y;
            trail.enabled = true; glint.enabled = true;
        }

        SpriteRenderer Child(string name, Sprite s, int order, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = order;
            return r;
        }

        void OnDestroy() { if (glint != null) Destroy(glint.gameObject); }

        public override void Tick(float dt)
        {
            t += dt;
            if (broken)
            {
                if (t > 0.36f) Despawn();
                return;
            }
            pos.y -= speed * dt;
            var p = World.Player;
            if (p != null && !p.IsDead && !p.DashSafe && p.Bounds.Overlaps(Bounds))
            {
                p.TakeDamage(new DamageInfo(1, DamageType.Contact, owner != null ? owner : this, new Vector2(0f, 4f), "an hourglass"));
                Break();
                return;
            }
            if (pos.y <= landY) { pos.y = landY; Break(); }
        }

        void Break()
        {
            broken = true; t = 0f;
            Fx.Sparks(new Vector2(pos.x, pos.y + 0.3f), new Color(1f, 0.85f, 0.5f), 6, 3f);
            Sfx.Play("shatter", pos, 0.6f, 1.5f);
            if (glint != null) glint.enabled = false;
            if (trail != null) trail.enabled = false;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (broken)
            {
                int f = Mathf.Min(2, (int)(t / 0.12f));
                if (burstFrames != null && burstFrames.Length > f) sr.sprite = burstFrames[f];
                sr.transform.localPosition = Vector3.zero;
                return;
            }
            sr.sprite = glassSprite;
            if (trail != null && trailSprite != null) trail.transform.localPosition = new Vector3(0f, 1.25f + trailSprite.bounds.size.y * 0.5f - 0.1f, 0f);
            if (glint != null && glintFrames != null && glintFrames.Length > 1)
            {
                glint.sprite = glintFrames[(int)(t * 8f) % 2];
                glint.transform.position = new Vector3(pos.x, landY + 0.15f, 0f);
            }
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: a great blade on a chain, hung from the ceiling, swinging across the way below on a steady
    /// beat - always seen, always heard (a whoosh at the bottom of each swing). The blade hurts for 'damage' and throws
    /// the player the way it swings. Spawn point: the open cell under
    /// the ceiling it hangs from; param: where in its swing it starts.
    /// </summary>
    public class Pendulum : Entity
    {
        [Tooltip("From the hook to the middle of the blade (tiles).")] public float length = 3.6f;
        [Tooltip("How far it swings to each side (degrees).")] public float swing = 55f;
        [Tooltip("One full swing there and back (seconds).")] public float period = 2.4f;
        public int damage = 2;
        [Tooltip("The blade, hung from its top middle (the chain is drawn to it).")] public Sprite bladeSprite;
        public Sprite chainSprite;

        Vector2 hook;
        float t;
        float lastHit = -9f;
        SpriteRenderer blade, chain;

        /// <summary>The angle now (degrees; 0 straight down, positive to the right).</summary>
        public float Angle => swing * Mathf.Sin(t / period * Mathf.PI * 2f);
        /// <summary>The middle of the blade.</summary>
        public Vector2 BladeAt { get { float a = Angle * Mathf.Deg2Rad; return hook + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * length; } }

        public override void Configure(SpawnPoint sp)
        {
            hook = new Vector2(sp.cell.x + 0.5f, sp.cell.y + 1f);
            pos = hook;
            t = (sp.param % 6) * period / 6f;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(0.2f, 0.2f);
            // its chain is as long as it takes for the blade to sweep just over the floor under it
            var g = World.Grid;
            int x = Mathf.FloorToInt(hook.x), y = Mathf.FloorToInt(hook.y) - 1;
            while (y > 0 && !g.IsSolid(x, y)) y--;
            length = Mathf.Clamp(hook.y - (y + 1) - 0.75f, 1.5f, 5.5f);      // (where it is hung there is four to six cells of room)
            if (sr != null && blade == null)
            {
                sr.enabled = false;
                chain = Part(chainSprite, 0); blade = Part(bladeSprite, 1);
            }
        }

        SpriteRenderer Part(Sprite s, int order)
        {
            var go = new GameObject("part");
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + order;
            return r;
        }

        public override void Tick(float dt)
        {
            float before = Angle;
            t += dt;
            if (t >= period) t -= period;
            float now = Angle;
            if (Mathf.Sign(before) != Mathf.Sign(now)) Sfx.Play("whip", BladeAt, 0.5f, 0.45f);       // the bottom of the swing
            var p = World.Player;
            if (p == null || p.IsDead || p.DashSafe || Time.time - lastHit < 0.6f) return;
            Vector2 b = BladeAt;
            var r = new Rect(b.x - 0.65f, b.y - 0.45f, 1.3f, 0.75f);
            if (!p.Bounds.Overlaps(r)) return;
            int dir = now >= before ? 1 : -1;
            if (p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(dir * 8f, 6f), "a pendulum"))) lastHit = Time.time;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (blade == null) return;
            float a = Angle;
            Vector2 b = BladeAt;
            // (the blade turns with the swing; the chain runs from the hook to it)
            blade.transform.position = new Vector3(b.x, b.y, 0f);
            blade.transform.rotation = Quaternion.Euler(0f, 0f, a);
            if (chain != null)
            {
                Vector2 mid = (hook + b) * 0.5f;
                chain.transform.position = new Vector3(mid.x, mid.y, 0f);
                chain.transform.rotation = Quaternion.Euler(0f, 0f, a);
                chain.drawMode = SpriteDrawMode.Tiled;
                chain.size = new Vector2(0.1875f, length);
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Cinderfall Caldera: a crack in the floor over a vein of lava. Asleep it glows dull red; it wakes - the crack
    /// blazes and bubbles for 'warnTime' (the tell) - then throws a column of lava 'height' cells high for 'burnTime'
    /// (damage 2: the Fire Cloak keeps it off). The vents of a level wake out of step. It lights bombs and breaks pots in
    /// its column. Spawn point: the open cell over the cracked floor; param: where in its beat it starts.
    /// It goes when its floor does (a bomb).
    /// </summary>
    public class LavaVent : Entity, ITileBound
    {
        public float idleTime = 2.6f;
        public float warnTime = 0.7f;
        public float burnTime = 1f;
        public float height = 3f;
        public int damage = 2;
        [Tooltip("The cracked floor: asleep, waking.")] public Sprite[] crackFrames;
        [Tooltip("The bubbles while it wakes.")] public Sprite bubbles;
        [Tooltip("The column of lava: frames.")] public Sprite[] columnFrames;

        Vector2Int cell;
        float t;
        SpriteRenderer column, crack;
        GlowLight glow;
        readonly List<Entity> tmp = new List<Entity>();

        float Period => idleTime + warnTime + burnTime;
        public bool Waking => t >= idleTime && !Erupting;
        public bool Erupting => t >= idleTime + warnTime;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            pos = new Vector2(cell.x + 0.5f, cell.y);
            t = (sp.param % 7) * 0.61f;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            World.RegisterTileEntity(cell.x, cell.y - 1, this);
            size = new Vector2(0.8f, 0.3f);
            if (sr != null)
            {
                crack = Part(null, 0, new Vector2(0f, -0.5f));           // (over the floor tile, the crack)
                column = Part(null, 2, Vector2.zero);
                if (sr != null) sr.enabled = false;
            }
            glow = GetComponent<GlowLight>();
        }

        SpriteRenderer Part(Sprite s, int order, Vector2 at)
        {
            var go = new GameObject("part");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + order;
            return r;
        }

        public override void Tick(float dt)
        {
            if (!World.Grid.IsSolid(cell.x, cell.y - 1)) { Despawn(); return; }
            bool was = Erupting;
            t += dt;
            if (t >= Period) t -= Period;
            if (Waking && World.Frame % 6 == 0) Fx.Sparks(pos + new Vector2(0f, 0.1f), new Color(1f, 0.6f, 0.2f), 1, 1.8f);
            if (Erupting && !was) { Sfx.Play("lava_burst", pos, 0.9f); Fx.Shake(0.05f); }
            if (glow != null) glow.SetOn(Waking || Erupting);
            if (!Erupting) return;

            var r = new Rect(cell.x + 0.15f, cell.y, 0.7f, height);
            World.Query(r, tmp, e => e != this);
            foreach (var e in tmp)
            {
                if (e is Bomb b) { b.Ignite(); continue; }
                if (e.CanBeHitByItems)
                    e.TakeDamage(new DamageInfo(damage, DamageType.Fire, this, new Vector2(Mathf.Sign(e.pos.x - pos.x + 0.01f) * 3f, 8f), "a lava vent"));
                else if (e is Breakable br) br.Break();
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (crack != null && crackFrames != null && crackFrames.Length > 0) crack.sprite = crackFrames[Waking || Erupting ? Mathf.Min(1, crackFrames.Length - 1) : 0];
            if (column == null) return;
            if (Erupting && columnFrames != null && columnFrames.Length > 0)
            {
                column.enabled = true;
                column.sprite = columnFrames[(int)(Time.time * 10f) % columnFrames.Length];
                // it shoots up at the start, sinks back at the end
                float k = Mathf.Clamp01(Mathf.Min((t - idleTime - warnTime) / 0.12f, (Period - t) / 0.2f));
                column.transform.localScale = new Vector3(1f, Mathf.Max(0.05f, k), 1f);
            }
            else if (Waking && bubbles != null) { column.enabled = true; column.sprite = bubbles; column.transform.localScale = Vector3.one; }
            else column.enabled = false;
        }

        public void OnTileDestroyed() => Despawn();
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
        public override void OnWhipped(PlayerController p, int damage, int dir) { }
    }
}

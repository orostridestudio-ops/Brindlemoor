using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a tripwire charge. Blasting powder lashed to a board in the wall at floor height, and a wire run from it
    /// along the floor, a hand's breadth up, 'length' cells. Whatever walks into the wire (the player, a creature, a
    /// thing thrown onto it) trips it: the fuse burns back along the wire 'fuse' seconds - the spark shows how long is
    /// left - and the charge blows ('radius', a blast like a bomb's but smaller), setting off any gas pocket it reaches.
    /// Jump the wire, cut it with the blade (it is then harmless), or trip it from afar with something thrown.
    /// Spawn point: the cell of wall it is set in; dir = the way the wire runs out from it; param = the wire's length.
    /// </summary>
    public class TripCharge : Entity, ITileBound
    {
        [Tooltip("Seconds from the trip to the blast.")] public float fuse = 1.2f;
        public float radius = 1.5f;
        [Tooltip("Pictures: set, lit.")] public Sprite[] frames;
        public Sprite wireSprite;

        Vector2Int cell;
        int dir = 1, length = 4;
        float lit = -1f, tripAt;
        bool cut;
        readonly List<SpriteRenderer> wire = new List<SpriteRenderer>();
        SpriteRenderer chargeR;
        static readonly List<Entity> near = new List<Entity>();

        public bool Lit => lit >= 0f;
        public bool Cut => cut;
        public float WireY => cell.y;
        public override bool CanBeHitByItems => true;
        public override bool IsHazard => true;

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            dir = sp.dir != 0 ? sp.dir : 1;
            length = Mathf.Max(1, sp.param);
            // its hitbox is the wire: from the wall's face out along the floor
            float a = dir > 0 ? cell.x + 1 : cell.x - length, b = dir > 0 ? cell.x + 1 + length : cell.x;
            pos = new Vector2((a + b) * 0.5f, cell.y);
            size = new Vector2(length, 0.3f);
            facing = 1;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(length, 0.3f);
            World.RegisterTileEntity(cell.x, cell.y, this);
            if (sr == null) return;
            sr.enabled = false;
            chargeR = Part(frames != null && frames.Length > 0 ? frames[0] : null, new Vector2(cell.x + 0.5f, cell.y + 0.5f), 1);
            for (int k = 1; k <= length; k++) wire.Add(Part(wireSprite, new Vector2(cell.x + 0.5f + dir * k, cell.y), 0));
        }

        SpriteRenderer Part(Sprite s, Vector2 at, int order)
        {
            var go = new GameObject("part");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder + order;
            return r;
        }

        /// <summary>Tripped at 'x': the fuse runs back along the wire from there.</summary>
        public void Trip(float x)
        {
            if (cut || lit >= 0f) return;
            lit = fuse;
            tripAt = x;
            Sfx.Play("fuse", pos, 0.9f, 1.1f);
            if (chargeR != null && frames != null && frames.Length > 1) chargeR.sprite = frames[1];
        }

        public override void Tick(float dt)
        {
            if (cut) return;
            if (lit < 0f)
            {
                World.Query(Bounds, near, e => e != this && !e.Dead && (e is PlayerController || e.IsEnemy || (e.IsItem && e.TriggersTraps)));
                foreach (var e in near)
                {
                    if (e is PlayerController p && p.IsDead) continue;
                    Trip(e.pos.x);
                    break;
                }
                return;
            }
            lit -= dt;
            // the spark runs back along the wire to the charge
            float k = Mathf.Clamp01(1f - lit / fuse);
            float face = dir > 0 ? cell.x + 1 : cell.x;
            float sx = Mathf.Lerp(tripAt, face, k);
            if (World.Frame % 2 == 0) Fx.Sparks(new Vector2(sx, cell.y + 0.12f), new Color(1f, 0.8f, 0.3f), 2, 2f);
            for (int i = 0; i < wire.Count; i++)
                if (wire[i] != null) { float wx = cell.x + 0.5f + dir * (i + 1); wire[i].enabled = dir > 0 ? wx < sx + 0.5f : wx > sx - 0.5f; }
            if (lit > 0f) return;
            Blow();
        }

        void Blow()
        {
            cut = true;
            World.Explode(new Vector2(cell.x + 0.5f, cell.y + 0.5f), radius, this, 1);
            Despawn();
        }

        /// <summary>The blade cuts the wire: harmless from then on.</summary>
        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            if (cut || lit >= 0f) return;
            Disarm();
            Sfx.Play("snap", pos, 0.7f, 1.4f);
        }

        /// <summary>The wire cut: harmless from then on (the blade; and the autotest bot, which jumps no wires).</summary>
        public void Disarm()
        {
            cut = true;
            foreach (var w in wire) if (w != null) w.enabled = false;
        }

        /// <summary>Something thrown onto the wire trips it.</summary>
        public override bool TakeDamage(in DamageInfo d)
        {
            if (d.source != null) Trip(d.source.pos.x);
            return false;
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            if (source == this || cut) return;
            lit = Mathf.Min(lit >= 0f ? lit : 0.15f, 0.15f);
            tripAt = pos.x;
        }

        /// <summary>Its wall was blown away: the powder goes up with it.</summary>
        public void OnTileDestroyed()
        {
            if (cut) { Despawn(); return; }
            lit = Mathf.Min(lit >= 0f ? lit : 0.15f, 0.15f);
            tripAt = pos.x;
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
        }
    }
}

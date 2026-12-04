using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a timber prop, a post with a cross beam, holding up a stretch of loose roof (TileType.LooseRock, laid by
    /// Mine.Fill). Strike it twice (it creaks and splits at the first) or let a blast reach it, and it gives: dust and
    /// creaking for 'giveTime', then the loose rock comes down - every cell of it a falling lump (FallingRock) that hurts
    /// what it lands on and shatters, leaving the roof open above. It is how to bring rock down on a creature below, or to
    /// open the roof to what is over it. The route check takes the roof as rock (it only ever opens a way, never shuts one).
    /// Spawn point: the post's foot; param = how many cells tall it stands; text = "x0,x1" the span of loose roof over it.
    /// </summary>
    public class TimberProp : Entity
    {
        [Tooltip("Blows of the blade it takes before it gives.")] public int blows = 2;
        [Tooltip("Seconds it creaks before the roof comes down.")] public float giveTime = 0.8f;
        [Tooltip("Pictures: post whole, post split.")] public Sprite[] postFrames;
        public Sprite capSprite;
        public Sprite[] looseFrames;
        [Tooltip("Id of the falling lump.")] public string rockId = "fallrock";

        int height = 2, x0, x1, struck;
        float give = -1f;
        readonly List<SpriteRenderer> parts = new List<SpriteRenderer>();
        readonly List<(Vector2Int cell, SpriteRenderer r)> loose = new List<(Vector2Int, SpriteRenderer)>();

        public bool Giving => give >= 0f;
        public int Struck => struck;
        public override bool CanBeHitByItems => true;
        public override bool IsHazard => false;

        public override void Configure(SpawnPoint sp)
        {
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
            height = Mathf.Max(1, sp.param);
            x0 = x1 = sp.cell.x;
            if (!string.IsNullOrEmpty(sp.text))
            {
                var parts = sp.text.Split(',');
                if (parts.Length == 2 && int.TryParse(parts[0], out int a) && int.TryParse(parts[1], out int b)) { x0 = a; x1 = b; }
            }
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(0.5f, height);
            if (sr == null) return;
            sr.enabled = false;
            int foot = Mathf.FloorToInt(pos.y + 0.01f);
            for (int k = 0; k < height; k++) parts.Add(Part(postFrames != null && postFrames.Length > 0 ? postFrames[0] : null, new Vector2(pos.x, foot + k), 0));
            parts.Add(Part(capSprite, new Vector2(pos.x, foot + height - 10f / 16f), 1));
            // the loose roof it holds: every LooseRock cell over its span, up to two rows
            var g = World.Grid;
            for (int y = foot + height; y <= foot + height + 1; y++)
                for (int x = x0; x <= x1; x++)
                    if (g.Get(x, y) == TileType.LooseRock)
                        loose.Add((new Vector2Int(x, y), Part(looseFrames != null && looseFrames.Length > 0 ? looseFrames[0] : null, new Vector2(x + 0.5f, y + 0.5f), -1)));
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

        public override void OnWhipped(PlayerController p, int damage, int dir) => Strike();

        public override bool TakeDamage(in DamageInfo d)
        {
            if (d.type == DamageType.Explosion) Give();
            else Strike();
            return false;
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) => Give();

        void Strike()
        {
            if (give >= 0f) return;
            struck++;
            Sfx.Play("creak", pos, 0.8f, struck >= blows ? 0.8f : 1.1f);
            Fx.Debris(Center, new Color(0.6f, 0.42f, 0.25f), 3);
            if (postFrames != null && postFrames.Length > 1) foreach (var r in parts) if (r != null && r.sprite == postFrames[0]) r.sprite = postFrames[1];
            if (struck >= blows) Give();
        }

        /// <summary>It gives: creaking and dust, then the roof comes down.</summary>
        public void Give()
        {
            if (give >= 0f) return;
            give = giveTime;
            Sfx.Play("rumble", pos + Vector2.up * height, 0.7f, 1.2f);
        }

        public override void Tick(float dt)
        {
            // a cell of its roof blown away: its picture goes with it
            foreach (var l in loose) if (l.r != null && l.r.enabled && World.Grid.Get(l.cell.x, l.cell.y) != TileType.LooseRock) l.r.enabled = false;
            if (give < 0f)
            {
                // the roof it held is gone (blown away): nothing left to hold, it falls over
                bool any = false;
                foreach (var l in loose) if (World.Grid.Get(l.cell.x, l.cell.y) == TileType.LooseRock) { any = true; break; }
                if (!any && loose.Count > 0) { Collapse(); }
                return;
            }
            give -= dt;
            if (World.Frame % 4 == 0)
                foreach (var l in loose)
                    if (World.Grid.Get(l.cell.x, l.cell.y) == TileType.LooseRock && World.fxRandom.Next(3) == 0) Fx.Dust(new Vector2(l.cell.x + 0.5f, l.cell.y), 1);
            if (give > 0f) return;
            Collapse();
        }

        void Collapse()
        {
            var g = World.Grid;
            foreach (var l in loose)
            {
                if (l.r != null) l.r.enabled = false;
                if (g.Get(l.cell.x, l.cell.y) != TileType.LooseRock) continue;
                g.Set(l.cell.x, l.cell.y, TileType.Empty);
                var rock = World.SpawnById(rockId, new Vector2(l.cell.x + 0.5f, l.cell.y + 0.1f));
                if (rock != null) rock.vel = new Vector2(((l.cell.x * 7 + l.cell.y) % 5 - 2) * 0.15f, -1f);
            }
            Fx.Debris(Center + Vector2.up * height * 0.5f, new Color(0.6f, 0.42f, 0.25f), 8);
            Sfx.Play("crack", pos, 0.9f, 0.8f);
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (give < 0f || looseFrames == null || looseFrames.Length < 2) return;
            foreach (var l in loose) if (l.r != null) l.r.sprite = looseFrames[(World.Frame / 3) % 2];
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            foreach (var r in parts) if (r != null) Destroy(r.gameObject);
            foreach (var l in loose) if (l.r != null) Destroy(l.r.gameObject);
        }
    }
}

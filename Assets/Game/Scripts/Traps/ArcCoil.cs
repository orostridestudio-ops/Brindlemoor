using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Gearworks trap: two iron posts with coils on top, a few cells apart on one floor. On a beat sparks crackle between
    /// them ('tellTime', the warning), then an arc of lightning runs from post to post low over the floor ('arcTime'):
    /// whoever it touches loses 'damage' and is thrown back - creatures too, so one can be led into it. Then it rests.
    /// Run out from between the posts on the crackle, or cross while it rests. A switch wired to it (PowerSwitch) kills it for 'offTime'; a Tinker
    /// comes to switch it back on. Whoever carries the Spark Wrench is only thrown, not hurt. A bomb wrecks it.
    /// Spawn point: the cell of its left post; param is how many cells to the right the other post stands.
    /// </summary>
    public class ArcCoil : Entity, IPowered
    {
        public float restTime = 2.4f;
        [Tooltip("Seconds the sparks crackle before the arc (the warning).")] public float tellTime = 0.6f;
        public float arcTime = 0.8f;
        [Tooltip("Seconds a switch keeps it dead.")] public float offTime = 6f;
        public int damage = 1;
        [Tooltip("How high over the floor the arc reaches (a jump clears it).")] public float arcHeight = 0.5f;
        [Tooltip("Pictures: post idle, post charged.")] public Sprite[] postFrames;
        [Tooltip("Pictures of one cell of the arc (they flicker).")] public Sprite[] arcFrames;

        enum Phase { Rest, Tell, Arc, Off }
        Phase phase;
        float timer;
        Vector2Int cell;
        int span = 4;
        SpriteRenderer otherPost;
        readonly List<SpriteRenderer> arcCells = new List<SpriteRenderer>();
        readonly HashSet<Entity> struck = new HashSet<Entity>();
        static readonly List<Entity> near = new List<Entity>();

        public bool Arcing => phase == Phase.Arc;
        public bool Telling => phase == Phase.Tell;
        public bool Off => phase == Phase.Off;
        public bool OutOfOrder => phase == Phase.Off;
        public int Span => span;
        /// <summary>The band the arc fills, between the posts' middles.</summary>
        public Rect Band => new Rect(cell.x + 0.5f, cell.y, span, arcHeight);

        public override void Configure(SpawnPoint sp)
        {
            cell = sp.cell;
            span = Mathf.Max(2, sp.param);
            pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y);
            timer = restTime * ((sp.cell.x * 7 + sp.cell.y * 3) % 5) / 5f + 0.5f;     // (coils near each other do not fire together)
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sr == null) return;
            otherPost = NewChild("post", new Vector3(span, 0f, 0f), sr.sprite, sr.sortingOrder);
            otherPost.flipX = true;
            for (int k = 0; k < span; k++)
            {
                var a = NewChild("arc", new Vector3(k + 0.5f, 0.25f, 0f), arcFrames != null && arcFrames.Length > 0 ? arcFrames[0] : null, sr.sortingOrder + 1);
                a.enabled = false;
                arcCells.Add(a);
            }
        }

        SpriteRenderer NewChild(string name, Vector3 at, Sprite s, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = s; r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = order;
            return r;
        }

        /// <summary>The switch: dead for a while (struck again while dead, it comes back on at once).</summary>
        public void Power(PowerSwitch by)
        {
            if (phase == Phase.Off) { phase = Phase.Rest; timer = 0.8f; Sfx.Play("zap", pos, 0.4f, 1.6f); return; }
            phase = Phase.Off; timer = offTime;
            Sfx.Play("fizzle", pos, 0.7f, 0.9f);
        }

        /// <summary>Tests: fires right away (after its warning).</summary>
        public void FireNow() { phase = Phase.Tell; timer = tellTime; }
        /// <summary>Tests: keeps still.</summary>
        public void Hold() { phase = Phase.Rest; timer = 999f; }

        public override void Tick(float dt)
        {
            timer -= dt;
            switch (phase)
            {
                case Phase.Rest:
                    if (timer <= 0f) { phase = Phase.Tell; timer = tellTime; Sfx.Play("zap", pos + new Vector2(span * 0.5f, 0.5f), 0.3f, 1.8f); }
                    break;
                case Phase.Tell:
                    if (World.Frame % 5 == 0)
                    {
                        Fx.Sparks(new Vector2(pos.x, pos.y + 0.9f), new Color(0.6f, 0.9f, 1f), 1, 1.5f);
                        Fx.Sparks(new Vector2(pos.x + span, pos.y + 0.9f), new Color(0.6f, 0.9f, 1f), 1, 1.5f);
                    }
                    if (timer <= 0f) { phase = Phase.Arc; timer = arcTime; struck.Clear(); Sfx.Play("zap", pos + new Vector2(span * 0.5f, 0.3f), 1f, 0.9f); }
                    break;
                case Phase.Arc:
                    Strike();
                    if (timer <= 0f) { phase = Phase.Rest; timer = restTime; }
                    break;
                case Phase.Off:
                    if (timer <= 0f) { phase = Phase.Rest; timer = 0.8f; Sfx.Play("zap", pos, 0.4f, 1.6f); }
                    break;
            }
        }

        void Strike()
        {
            World.Query(Band, near);
            foreach (var e in near)
            {
                if (e == this || e.Dead || struck.Contains(e)) continue;
                int away = e.pos.x >= pos.x + span * 0.5f ? 1 : -1;
                if (e is PlayerController p)
                {
                    if (p.IsDead) continue;
                    struck.Add(e);
                    var knock = new Vector2(away * 4f, 7f);
                    if (RunSession.Current != null && RunSession.Current.stats.sparkWrench > 0f) p.Shove(knock * 0.8f, 0.15f);     // (the Spark Wrench takes the current)
                    else p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, knock, "an arc coil"));
                    Fx.Sparks(p.Center, new Color(0.7f, 0.95f, 1f), 6, 4f);
                }
                else if (e.IsEnemy && !(e is Boss))
                {
                    struck.Add(e);
                    e.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(away * 4f, 6f), "an arc coil"));
                    Fx.Sparks(e.Center, new Color(0.7f, 0.95f, 1f), 5, 4f);
                }
            }
        }

        public override void OnWhipped(PlayerController p, int damage, int whipDir) { }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int dmg)
        {
            Fx.Debris(new Vector2(pos.x + span * 0.5f, pos.y + 0.5f), new Color(0.45f, 0.45f, 0.5f), 8);
            Sfx.Play("metal_break", pos, 0.9f);
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            bool charged = phase == Phase.Tell || phase == Phase.Arc;
            if (postFrames != null && postFrames.Length >= 2)
            {
                sr.sprite = postFrames[charged ? 1 : 0];
                if (otherPost != null) otherPost.sprite = sr.sprite;
            }
            sr.color = phase == Phase.Off ? new Color(0.6f, 0.6f, 0.65f) : Color.white;
            if (otherPost != null) otherPost.color = sr.color;
            int f = arcFrames != null && arcFrames.Length > 0 ? (World.Frame / 3) % arcFrames.Length : 0;
            for (int k = 0; k < arcCells.Count; k++)
            {
                arcCells[k].enabled = phase == Phase.Arc;
                if (phase == Phase.Arc && arcFrames != null && arcFrames.Length > 0)
                {
                    arcCells[k].sprite = arcFrames[(f + k) % arcFrames.Length];
                    arcCells[k].flipY = (World.Frame / 4 + k) % 2 == 0;
                }
            }
        }
    }
}

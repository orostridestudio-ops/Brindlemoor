using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Hourless's time bomb: a ball of night glass with a little clock in it, thrown in an arc, turning as it flies.
    /// Down on the floor it shows the reach of its blast - a thin amber circle, blinking - for 'warnTime'; then it bursts
    /// into a ring where time stands still: whoever is in it then, or walks into it while it lasts, is frozen ('freeze'
    /// seconds, once). A moment after the burst cold knives show round the top of the ring, hang, and all go at its
    /// middle (1 each); with them one level knife each side, which flies straight on through the middle and away to the
    /// wall. Out of the circle before it bursts and off the line of the level knives, and nothing happens.
    /// </summary>
    public class TimeBomb : Entity
    {
        [Tooltip("The ball turning as it flies (four steps).")] public Sprite[] frames;
        public Sprite warnSprite, ringSprite;
        public string knifeId = "hourlessknife";
        public float radius = 2f;
        public float warnTime = 0.8f;
        public float ringTime = 1.5f;
        public float freeze = 1f;
        public float knifeDelay = 0.5f, knifeHang = 0.6f, knifeSpeed = 10f;
        public int knives = 6;
        public float fall = 22f;

        enum S { Fly, Warn, Ring }
        S s;
        float t;
        bool froze, knivesOut;
        [System.NonSerialized] public Entity owner;
        SpriteRenderer ring;

        public bool Landed => s != S.Fly;
        public bool Burst => s == S.Ring;
        public Vector2 Middle => new Vector2(pos.x, pos.y + 0.5f);
        public override bool IsHazard => true;

        /// <summary>Thrown from 'from' to land at 'to' in 'time' seconds.</summary>
        public void Throw(Vector2 from, Vector2 to, float time, Entity by)
        {
            owner = by; pos = from; prevPos = from;
            vel = new Vector2((to.x - from.x) / time, (to.y - from.y) / time + 0.5f * fall * time);
            s = S.Fly; t = 0f; froze = false; knivesOut = false;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sr != null && ring == null)
            {
                var go = new GameObject("ring"); go.transform.SetParent(transform, false);
                ring = go.AddComponent<SpriteRenderer>();
                ring.sharedMaterial = sr.sharedMaterial; ring.sortingLayerID = sr.sortingLayerID;
                ring.sortingOrder = -5;          // (behind the rock: the floor hides its lower half)
                ring.enabled = false;
            }
        }

        public override void Tick(float dt)
        {
            t += dt;
            var p = World.Player;
            switch (s)
            {
                case S.Fly:
                {
                    vel.y = Mathf.Max(vel.y - fall * dt, -20f);
                    var b = StepPhysics(dt, 0f);
                    if (b.hitLeft || b.hitRight) vel.x = 0f;
                    if (b.landed || grounded) { s = S.Warn; t = 0f; vel = Vector2.zero; Sfx.Play("tick", pos, 0.8f, 1.2f); Fx.Dust(pos, 3); }
                    if (t > 4f) Despawn();
                    break;
                }
                case S.Warn:
                    if (World.Frame % 12 == 0) Sfx.Play("tick", pos, 0.6f, 1.5f);
                    if (t >= warnTime)
                    {
                        s = S.Ring; t = 0f;
                        Fx.Shake(0.3f); Fx.Sparks(Middle, new Color(1f, 0.85f, 0.5f), 14, 5f);
                        Sfx.Play("freeze", pos, 0.9f, 0.7f);
                    }
                    break;
                case S.Ring:
                    // time stands still in it: whoever is in it is frozen (once)
                    if (!froze && p != null && !p.IsDead && In(p)) { froze = true; p.Freeze(freeze); }
                    if (!knivesOut && t >= knifeDelay) { knivesOut = true; Knives(); }
                    if (t >= ringTime) Despawn();
                    break;
            }
        }

        bool In(PlayerController p)
        {
            var r = p.Bounds;
            Vector2 c = Middle;
            float x = Mathf.Clamp(c.x, r.xMin, r.xMax), y = Mathf.Clamp(c.y, r.yMin, r.yMax);
            return (new Vector2(x, y) - c).sqrMagnitude < radius * radius;
        }

        void Knives()
        {
            // round the top of the ring, pointing at its middle: they go into it and no further
            Vector2 c = Middle;
            for (int i = 0; i < knives; i++)
            {
                float a = Mathf.Lerp(35f, 145f, knives > 1 ? i / (float)(knives - 1) : 0.5f) * Mathf.Deg2Rad;
                Knife(c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), knifeHang + (radius + 0.6f) / knifeSpeed);
            }
            // and one each side, level: these fly straight on through the middle and out the other side, to the walls
            for (int side = -1; side <= 1; side += 2) Knife(c, new Vector2(side, 0f), knifeHang + 4f);
            Sfx.Play("whip", pos, 0.7f, 1.6f);
        }

        void Knife(Vector2 c, Vector2 dir, float life)
        {
            if (!(World.SpawnById(knifeId, c + dir * (radius + 0.5f)) is BossShot k)) return;
            k.vel = -dir * knifeSpeed; k.owner = owner != null ? owner : this;
            k.hang = knifeHang; k.Last(life);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            sr.transform.localPosition = new Vector3(0f, 0.45f, 0f);       // (the ball's middle: it sits on the floor)
            if (s == S.Fly && frames != null && frames.Length > 0) { sr.enabled = true; sr.sprite = frames[(int)(t * 14f) % frames.Length]; }
            else if (s == S.Warn) { sr.enabled = true; if (frames != null && frames.Length > 0) sr.sprite = frames[0]; }
            else sr.enabled = false;
            if (ring == null) return;
            ring.enabled = s != S.Fly;
            if (s == S.Warn)
            {
                ring.sprite = warnSprite;
                ring.color = new Color(1f, 1f, 1f, (int)(t * 8f) % 2 == 0 ? 1f : 0.35f);
            }
            else if (s == S.Ring)
            {
                ring.sprite = ringSprite;
                ring.color = new Color(1f, 1f, 1f, Mathf.Clamp01((ringTime - t) / 0.3f));
            }
            if (ring.sprite != null)
            {
                ring.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                ring.transform.localScale = Vector3.one * (radius * 2f) / Mathf.Max(0.01f, ring.sprite.bounds.size.x * 0.92f);
            }
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}

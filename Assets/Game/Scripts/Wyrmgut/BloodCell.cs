using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: the white blood cell, in place of a bat. It drifts slowly after the player it has seen (never through
    /// rock). Close by it stops, squashes stiff with a "!" over it (the tell), then swells to twice its width for a
    /// moment - the swollen body hurts (1). Then it slumps, tired, sinking a little, and drifts on again. Two blows.
    /// Touching it at any other time does nothing. The Host Charm: it takes the player for part of the worm and ignores them.
    /// </summary>
    public class BloodCell : Enemy
    {
        public float noticeRange = 6f;
        public float speed = 1.2f;
        [Tooltip("How near it comes before it swells (cells, centre to centre).")] public float swellRange = 1.6f;
        public float tellTime = 0.6f;
        public float swellTime = 0.3f;
        [Tooltip("Radius of the swollen body (cells): what it hurts.")] public float swellRadius = 1.15f;
        [Tooltip("Slumped and tired after swelling: the time to strike it.")] public float tiredTime = 1.5f;
        [Tooltip("Idle, idle reaching, squashed (the tell), tired.")] public Sprite[] frames;
        [Tooltip("Swollen to twice its width.")] public Sprite swellSprite;

        public enum S { Idle, Chase, Tell, Swell, Tired }
        public S Now { get; private set; }
        float t;
        bool struck;
        Vector2 home;

        public override bool Attacking => false;           // the swell is dealt here
        public bool Swelling => Now == S.Swell;

        public override void OnSpawn() { base.OnSpawn(); home = pos; Now = S.Idle; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            t -= dt;
            bool sees = p != null && !p.IsDead && !Gut.CellWarded && (p.Center - Center).sqrMagnitude < noticeRange * noticeRange && World.LineClear(Center, p.Center);
            switch (Now)
            {
                case S.Idle:
                {
                    float k = Time.time * 0.7f + home.x;
                    vel = (home + new Vector2(Mathf.Sin(k) * 0.4f, Mathf.Sin(k * 1.3f) * 0.3f) - pos) * 1.5f;
                    if (sees && stunTimer <= 0f) Now = S.Chase;
                    break;
                }
                case S.Chase:
                {
                    if (!sees) { home = pos; Now = S.Idle; break; }
                    Vector2 to = p.Center - Center;
                    vel = stunTimer > 0f ? Vector2.zero : to.normalized * speed;
                    if (stunTimer <= 0f && to.magnitude < swellRange)
                    {
                        Now = S.Tell; t = tellTime; vel = Vector2.zero;
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.5f);
                        Sfx.Play("shroom_swell", pos, 0.5f, 1.3f);
                    }
                    break;
                }
                case S.Tell:
                    vel = Vector2.zero;
                    if (t <= 0f) { Now = S.Swell; t = swellTime; struck = false; Sfx.Play("spore_puff", pos, 0.7f, 0.8f); }
                    break;
                case S.Swell:
                    vel = Vector2.zero;
                    if (!struck && p != null && !p.IsDead && Touches(p.Bounds, Center, swellRadius))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, (p.Center - Center).normalized * 6f + Vector2.up * 2f, "a white blood cell"));
                    }
                    if (t <= 0f) { Now = S.Tired; t = tiredTime; }
                    break;
                case S.Tired:
                    vel = new Vector2(0f, -0.3f);
                    if (t <= 0f) { home = pos; Now = sees ? S.Chase : S.Idle; }
                    break;
            }
            StepPhysics(dt, 0f);                // (never through rock)
        }

        /// <summary>A box against a disc.</summary>
        static bool Touches(Rect r, Vector2 c, float radius)
        {
            float x = Mathf.Clamp(c.x, r.xMin, r.xMax), y = Mathf.Clamp(c.y, r.yMin, r.yMax);
            return (new Vector2(x, y) - c).sqrMagnitude <= radius * radius;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // (its picture is drawn about its middle)
            transform.position += new Vector3(0f, size.y * 0.5f, 0f);
            if (sr == null || frames == null || frames.Length < 4) return;
            sr.sprite = Now == S.Swell && swellSprite != null ? swellSprite
                      : Now == S.Tell ? frames[2] : Now == S.Tired ? frames[3] : frames[(World.Frame / 20) % 2];
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: a leaflurk, a lizard the colour of the leaves. Lying still it is all but invisible - a faint
    /// shimmer - until the player comes along its floor within reach: then it shows itself (the tell: it goes
    /// green, with a "!") and shoots its tongue straight out of its mouth, low along the floor (1). Jump it, or
    /// stay out of reach. After a while with no one about it fades away again. Two strokes; it can be stomped.
    /// </summary>
    public class Leaflurk : Enemy
    {
        public float speed = 1.1f;
        [Tooltip("How far along its floor it sees the player.")] public float sight = 4.2f;
        [Tooltip("How far its tongue reaches from its snout (tiles).")] public float tongueReach = 2.6f;
        [Tooltip("The tongue runs at this height over the floor (out of its mouth) ... ")] public float tongueLow = 0.08f;
        [Tooltip("... up to this height (a jump clears it).")] public float tongueHigh = 0.38f;
        public float windup = 0.5f, strike = 0.28f, recover = 1f;
        [Tooltip("Seconds with no one in sight before it fades away again.")] public float fadeAfter = 3f;
        [Tooltip("How much of it shows while it is hidden.")] [Range(0, 1)] public float hiddenAlpha = 0.16f;
        public SpriteAnim animWalk;
        public SpriteAnim animLash;
        public Sprite tongueSprite;

        bool shown;
        float lonely, alpha;
        SpriteRenderer tongue;
        bool struck;

        public bool Hidden => !shown;
        public bool Lashing => melee == MeleePhase.Strike;
        public bool WindingUp => melee == MeleePhase.Windup;
        public Rect TongueRect
        {
            get
            {
                float snout = pos.x + facing * size.x * 0.5f;
                return new Rect(facing > 0 ? snout : snout - tongueReach, pos.y + tongueLow, tongueReach, tongueHigh - tongueLow);
            }
        }
        public override bool Attacking => false;       // its body never hurts: only the tongue (below)

        public override void OnSpawn()
        {
            base.OnSpawn();
            anim?.Play(animWalk);
            alpha = hiddenAlpha;
            if (tongueSprite != null)
            {
                var go = new GameObject("Tongue");
                go.transform.SetParent(transform, false);
                tongue = go.AddComponent<SpriteRenderer>();
                tongue.sprite = tongueSprite;
                if (sr != null) { tongue.sortingLayerID = sr.sortingLayerID; tongue.sortingOrder = sr.sortingOrder - 1; tongue.sharedMaterial = sr.sharedMaterial; }
                tongue.enabled = false;
            }
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            bool sees = p != null && !p.IsDead && Mathf.Abs(p.pos.y - pos.y) < 1.1f && Mathf.Abs(p.pos.x - pos.x) < sight && SeesPlayer(sight);
            if (sees) { lonely = 0f; if (!shown) Show(); }
            else if (shown && melee == MeleePhase.None && (lonely += dt) > fadeAfter) shown = false;
            if (melee == MeleePhase.None && sees) facing = p.pos.x > pos.x ? 1 : -1;
            bool inReach = sees && Mathf.Abs(p.pos.x - pos.x) < tongueReach + size.x * 0.5f + 0.2f;
            bool busy = Melee(dt, inReach && stunTimer <= 0f, windup, strike, recover);
            float target = 0f;
            if (melee == MeleePhase.Strike)
            {
                anim?.Play(animLash);
                if (!struck && p != null && !p.IsDead && TongueRect.Overlaps(p.Bounds))
                {
                    struck = true;
                    p.TakeDamage(new DamageInfo(contactDamage, DamageType.Contact, this, new Vector2(facing * 5f, 4f), displayName + "'s tongue"));
                }
            }
            else
            {
                struck = false;
                anim?.Play(melee == MeleePhase.Windup ? animLash : animWalk);
                if (!busy && stunTimer <= 0f) target = (shown ? 0f : PatrolStep()) * speed;      // (shown, it holds still and watches)
            }
            vel.x = Mathf.MoveTowards(vel.x, target, 20f * dt);
            var b = StepPhysics(dt, gravity);
            if (b.hitLeft || b.hitRight) facing = -facing;
            CheckSpikes(b);
        }

        void Show()
        {
            shown = true;
            Sfx.Play("leaflurk_hiss", pos, 0.6f);
        }

        static bool Lensed => RunSession.Current != null && RunSession.Current.stats.mimicSight > 0f;
        /// <summary>How much of it shows (tests).</summary>
        public float Visibility => alpha;
        protected override Color RestColor => !shown && Lensed ? new Color(1f, 0.55f + 0.2f * Mathf.Sin(Time.time * 6f), 0.55f, alpha) : new Color(1f, 1f, 1f, alpha);

        protected override void LateUpdate()
        {
            // (the Truth Lens: the wearer sees it plainly, with the red cast of a thing that is not what it seems)
            bool seen = shown || Lensed;
            alpha = Mathf.MoveTowards(alpha, seen ? 1f : hiddenAlpha, Time.deltaTime * (seen ? 6f : 1.2f));
            base.LateUpdate();
            // (its see-through-ness every frame - but not over the red of a hit flash)
            if (sr != null && !(sr.color.r > 0.99f && sr.color.g < 0.4f)) sr.color = RestColor;
            if (tongue == null) return;
            tongue.enabled = melee == MeleePhase.Strike;
            if (!tongue.enabled) return;
            // the tongue runs out from the snout along its height band
            float snout = size.x * 0.5f;
            tongue.transform.localPosition = new Vector3(facing * snout, (tongueLow + tongueHigh) * 0.5f, 0f);
            tongue.transform.localScale = new Vector3(facing * tongueReach, 1f, 1f);
        }

    }
}

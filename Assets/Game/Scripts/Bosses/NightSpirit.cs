using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The sorrowful dark spirit of Mirth and Mourn, in the world below the lake. It has no strength of its own: every
    /// blow on it is a blow on the pair's bar (MoonSpirit.HitNight) - and counts only while it is the one fought (the
    /// second half of phase 1); before that it turns blows aside. MoonSpirit moves it and says what it shows.
    /// Touching it never hurts.
    /// </summary>
    public class NightSpirit : Enemy
    {
        [Tooltip("Floating, floating (wings a little up), casting.")] public Sprite[] frames;
        [System.NonSerialized] public MoonSpirit owner;
        float seen = 1f;
        bool casting;

        public override bool IsHazard => false;
        public override bool IsStompable => false;
        public override bool CanBeHitByItems => owner != null && !owner.Dead && owner.Now == MoonSpirit.Phase.Night && seen > 0.5f;
        protected override bool CanCrossMirror => false;

        public override void OnSpawn() { base.OnSpawn(); vel = Vector2.zero; seen = 1f; }

        /// <summary>Where it floats this step, which way it looks, how much of it is seen, and whether it casts.</summary>
        public void Follow(Vector2 at, int face, float alpha, bool cast)
        {
            pos = at; facing = face; seen = alpha; casting = cast; vel = Vector2.zero;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (owner == null || owner.Dead) return false;
            bool hurt = owner.HitNight(d);
            if (hurt) { Flash(); Fx.Sparks(Center, new Color(0.55f, 0.45f, 0.95f), 6, 2f); }
            return hurt;
        }

        /// <summary>Gone into the lake (the merging, or the pair beaten).</summary>
        public void Fade()
        {
            if (Dead) return;
            Fx.Sparks(Center, new Color(0.5f, 0.4f, 0.9f), 14, 2.5f);
            Despawn();
        }

        public override void Tick(float dt)
        {
            if (owner == null || owner.Dead) Fade();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (frames != null && frames.Length >= 3) sr.sprite = casting ? frames[2] : frames[(int)(Time.time * 2.5f + 0.7f) % 2];
            var c = sr.color; c.a = seen; sr.color = c;
            sr.flipX = false;
            sr.transform.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 1.8f + 1.3f) * 0.08f, 0f);
        }
    }
}

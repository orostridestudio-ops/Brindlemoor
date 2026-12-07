using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Twin Swan's shadow: it swims the other world's lake right where the swan swims its own (TwinSwan moves it
    /// every step). It has no strength of its own - every blow on it (blade, stomp, something thrown, a blast) is a
    /// blow on the Twin Swan. It never hurts by touch. Two stomps in a row are fair; a third while it still remembers
    /// them is answered: "!", it beats its wings and throws the player off (1 harm) - and so is every further one
    /// until its head is left alone for a moment (as every boss answers a greedy stomp).
    /// </summary>
    public class TwinSwanShadow : Enemy
    {
        public Sprite frame;
        [System.NonSerialized] public TwinSwan owner;
        bool diving;
        float stompGuard, flapT;
        int stompsInARow;
        const float FlapTime = 0.5f;

        public override bool IsHazard => false;
        public override bool IsStompable => !diving;
        public override bool CanBeHitByItems => !diving;
        protected override bool CanCrossMirror => false;

        public override void OnSpawn() { base.OnSpawn(); vel = Vector2.zero; }
        /// <summary>Tests: in the middle of its wing beat (the answer to a greedy stomp).</summary>
        public bool Countering => flapT > 0f;

        public override bool CounterStomp(PlayerController p)
        {
            if (owner == null || owner.Dead || diving) return false;
            if (stompGuard <= 0f) stompsInARow = 0;
            stompsInARow++;
            stompGuard = owner.stompCounterWindow;
            if (stompsInARow <= owner.freeStomps) return false;
            Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.45f), "!", new Color(1f, 0.85f, 0.3f), 0.55f);
            int away = p.pos.x >= pos.x ? 1 : -1;
            var throwOff = new Vector2(away * 8f, 10f);
            // thrown off even when they cannot be hurt right now (just hit): or they would sink onto it again
            if (!p.TakeDamage(new DamageInfo(1, DamageType.Contact, this, throwOff, "the Twin Swan's wings")))
                p.Shove(throwOff, 0.2f);
            flapT = FlapTime;
            Fx.PlayAnim(owner.counterFx, new Vector2(pos.x, pos.y + size.y + owner.counterFxScale * 0.9f), owner.counterFxScale, away < 0);
            Fx.Shake(0.3f);
            Sfx.Play("gust", pos, 1f, 0.9f);
            return true;
        }

        public void Follow(Vector2 at, int face, bool isDiving)
        {
            pos = at; facing = face; diving = isDiving; vel = Vector2.zero;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (owner == null || owner.Dead || diving) return false;
            bool hurt = owner.HitShadow(d);
            if (hurt) { Flash(); Fx.Sparks(Center, new Color(0.55f, 0.45f, 0.95f), 6, 2f); }
            return hurt;
        }

        public void Fade()
        {
            if (Dead) return;
            Fx.Sparks(Center, new Color(0.5f, 0.4f, 0.9f), 14, 2.5f);
            Despawn();
        }

        public override void Tick(float dt)
        {
            if (owner == null || owner.Dead) { Fade(); return; }
            stompGuard -= dt;
            flapT -= dt;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frame != null) sr.sprite = frame;
            if (sr == null) return;
            sr.transform.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2.2f) * 0.04f, 0f);
            // the wing beat that throws a greedy stomper off: two hard beats
            float beat = flapT > 0f ? Mathf.Abs(Mathf.Sin((1f - flapT / FlapTime) * Mathf.PI * 2f)) : 0f;
            sr.transform.localScale = new Vector3(1f + 0.32f * beat, 1f - 0.14f * beat, 1f);
        }
    }
}

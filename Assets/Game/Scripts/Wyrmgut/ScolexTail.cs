using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Scolex's tail, up out of another of her holes for her double lash: it comes up waving, rears with a "!" over it
    /// (the tell), lashes out low along the floor 'lashReach' cells towards the player (1: jump it), lies out a moment - a
    /// blow on it then is a blow on her - and slips back down. Touching it does nothing. Spawn it on its hole and Arm it.
    /// </summary>
    public class ScolexTail : Entity
    {
        public float riseTime = 0.4f;
        public float tellTime = 0.45f;
        public float lashTime = 0.18f;
        [Tooltip("Lying out after its lash: a blow on it is a blow on her.")] public float holdTime = 0.7f;
        public float sinkTime = 0.25f;
        public float lashReach = 2.4f;
        public float lashHeight = 0.9f;
        public int lashDamage = 1;
        [Tooltip("Pictures: waving, reared (the tell), lashing.")] public Sprite[] frames;

        public enum Phase { Rise, Tell, Lash, Hold, Sink }
        public Phase Now { get; private set; }
        public int HoleIndex { get; private set; } = -1;
        public bool Telling => Now == Phase.Tell;
        public bool Lashing => Now == Phase.Lash;
        public bool Lying => Now == Phase.Hold;
        float timer, holeX, floorY, lashOut;
        bool struck;
        Scolex owner;

        public override bool IsHazard => true;
        public override bool CanBeHitByItems => Now == Phase.Hold;
        public Rect LashRect
        {
            get
            {
                float reach = lashReach * lashOut;
                return new Rect(facing > 0 ? holeX + 0.2f : holeX - 0.2f - reach, floorY, reach, lashHeight);
            }
        }

        public void Arm(Scolex by, int holeIndex, float x, float y, int dir)
        {
            owner = by; HoleIndex = holeIndex; holeX = x; floorY = y; facing = dir;
            Now = Phase.Rise; timer = riseTime; struck = false; lashOut = 0f;
            pos = prevPos = new Vector2(x, y); size = new Vector2(1.2f, 2.6f);
            Fx.Dust(new Vector2(x, y), 6);
            Sfx.Play("crawl", pos, 0.8f, 1f);
        }

        public override void Tick(float dt)
        {
            if (owner == null || owner.Dead) { Despawn(); return; }
            timer -= dt;
            var p = World.Player;
            switch (Now)
            {
                case Phase.Rise:
                    if (timer <= 0f)
                    {
                        Now = Phase.Tell; timer = tellTime;
                        if (p != null) facing = p.pos.x >= holeX ? 1 : -1;
                        Fx.Text(new Vector2(holeX, floorY + 2.9f), "!", new Color(1f, 0.85f, 0.3f), 0.5f);
                        Sfx.Play("hiss", pos, 0.6f, 1.1f);
                    }
                    break;
                case Phase.Tell:
                    if (timer <= 0f) { Now = Phase.Lash; timer = lashTime; Sfx.Play("whip", pos, 0.8f, 0.8f); }
                    break;
                case Phase.Lash:
                    lashOut = 1f - Mathf.Clamp01(timer / lashTime);
                    if (!struck && p != null && !p.IsDead && LashRect.Overlaps(p.Bounds))
                    {
                        struck = true;
                        p.TakeDamage(new DamageInfo(lashDamage, DamageType.Contact, owner, new Vector2(facing * 6f, 4f), owner.displayName));
                    }
                    if (timer <= 0f)
                    {
                        lashOut = 1f; Now = Phase.Hold; timer = holdTime;
                        pos = prevPos = new Vector2(holeX + facing * lashReach * 0.5f, floorY); size = new Vector2(lashReach + 0.4f, 1f);
                        Fx.Dust(new Vector2(holeX + facing * lashReach, floorY), 5);
                    }
                    break;
                case Phase.Hold:
                    if (timer <= 0f)
                    {
                        Now = Phase.Sink; timer = sinkTime;
                        pos = prevPos = new Vector2(holeX, floorY); size = new Vector2(1.2f, 2.6f);
                    }
                    break;
                case Phase.Sink:
                    if (timer <= 0f) { Despawn(); return; }
                    break;
            }
        }

        public override bool TakeDamage(in DamageInfo d) => Now == Phase.Hold && owner != null && owner.TakeTailHit(d);
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            if (Now == Phase.Hold) base.OnExplosion(center, radius, source, generation, damage);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 3) return;
            sr.sprite = frames[Now == Phase.Tell ? 1 : Now == Phase.Lash || Now == Phase.Hold ? 2 : 0];
            float shake = Now == Phase.Tell ? (World.Frame % 4 < 2 ? 0.03f : -0.03f) : 0f;
            sr.transform.position = new Vector3(holeX + shake, floorY, sr.transform.position.z);
        }
    }
}

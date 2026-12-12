using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// One of the Wyrmheart's four valves, on its lower face. Shut, nothing reaches it. Opened while the heart is spent, a
    /// thick flap lolls out of it and down to within a blade's reach of the floor: a blow on the flap (or a bomb, or something
    /// thrown) is a blow on the heart, and 'hits' points of them break the valve for good. The heart moves it (it follows the
    /// heart's beating); it does nothing by itself.
    /// </summary>
    public class HeartValve : Entity
    {
        [Tooltip("Shut, open (the flap hanging), broken.")] public Sprite[] frames;

        public enum State { Shut, Open, Broken }
        public State Now { get; private set; }
        public int Index { get; private set; }
        /// <summary>Points of harm left in it before it breaks.</summary>
        public int Left { get; set; }
        public bool Open => Now == State.Open;
        public bool Broken => Now == State.Broken;
        Wyrmheart owner;
        Vector2 spot;               // where the valve itself is (the flap hangs from here)
        float floorY;

        public override bool CanBeHitByItems => Now == State.Open;
        public override bool IsHazard => false;

        public void Arm(Wyrmheart by, int index, int hits, float floor)
        {
            owner = by; Index = index; Left = hits; floorY = floor; Now = State.Shut;
        }

        /// <summary>Where the valve is now (the heart beats, the valves go with it).</summary>
        public void Follow(Vector2 at)
        {
            spot = at;
            if (Now == State.Open)
            {
                // the flap: from the valve down to just over the floor
                float bottom = floorY + 0.25f;
                pos = new Vector2(at.x, bottom); size = new Vector2(1.1f, Mathf.Max(0.5f, at.y - bottom));
            }
            else { pos = new Vector2(at.x, at.y - 0.4f); size = new Vector2(0.8f, 0.8f); }
            prevPos = pos;
        }

        public void SetOpen(bool open)
        {
            if (Now == State.Broken) return;
            Now = open ? State.Open : State.Shut;
            Follow(spot);
        }

        public void Break()
        {
            Now = State.Broken;
            Follow(spot);
            Fx.Blood(spot, new Color(0.6f, 0.05f, 0.1f), 16);
            Fx.Shake(0.35f);
            Sfx.Play("splash", spot, 1f, 0.6f);
        }

        public override void Tick(float dt) { if (owner == null || owner.Dead) Despawn(); }

        public override bool TakeDamage(in DamageInfo d) => Now == State.Open && owner != null && owner.ValveHit(this, d);

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            if (Now == State.Open) base.OnExplosion(center, radius, source, generation, damage);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 3) return;
            sr.sprite = frames[(int)Now];
            sr.transform.position = new Vector3(spot.x, spot.y, sr.transform.position.z);
        }
    }
}

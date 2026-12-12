using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The egg fly's egg on the floor: it hatches a maggot after 'hatchTime' (it cracks for the last second - the warning).
    /// One blow, a stomp or anything thrown breaks it first. Touching it does nothing.
    /// </summary>
    public class FlyEgg : Enemy
    {
        public float hatchTime = 4f;
        [Tooltip("Whole, cracking.")] public Sprite[] frames;
        float t;

        public override bool Attacking => false;
        public bool Cracking => t < 1f;

        public override void OnSpawn() { base.OnSpawn(); t = hatchTime; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            vel.x = 0f;
            StepPhysics(dt, gravity);
            t -= dt;
            if (t > 0f) return;
            World.SpawnById(Gut.MaggotId, pos);
            Sfx.Play("egg_hatch", pos, 0.5f, 1.2f);
            Fx.Blood(Center, bloodColor, 4);
            Despawn();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 2) return;
            sr.sprite = frames[Cracking ? 1 : 0];
            sr.transform.localPosition = Cracking ? new Vector3(World.Frame % 6 < 3 ? 0.02f : -0.02f, 0f, 0f) : Vector3.zero;
        }
    }
}

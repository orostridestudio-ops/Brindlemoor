using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Mirrormere's moon lamp: a stone lamp post on a floor of the marsh. Up there it is only light. Its
    /// reflection under the lake (MoonBeam, at the same place in the world below) gives out a wave of light, as the
    /// bell snail's note: a ring warns how far it goes, then whoever is inside loses 1. Something thrown at the lamp
    /// breaks it - and its reflection goes out.
    /// </summary>
    public class MoonLamp : Entity
    {
        [Tooltip("Pictures: lit (two, it flickers a little), broken.")] public Sprite[] frames;
        float t;
        bool broken;

        public override bool CanBeHitByItems => !broken;
        protected override bool CanCrossMirror => false;
        public bool Broken => broken;

        public override void Configure(SpawnPoint sp) { pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y); facing = 1; }
        public override void OnSpawn() { base.OnSpawn(); t = Random.value * 3f; }
        public override void Tick(float dt) { t += dt; }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (broken) return false;
            broken = true;
            Fx.Sparks(new Vector2(pos.x, pos.y + size.y - 0.2f), new Color(0.8f, 0.9f, 1f), 10, 2f);
            Sfx.Play("crystal_split", pos, 0.7f, 1.4f);
            var gl = GetComponent<GlowLight>();
            if (gl != null) gl.enabled = false;
            foreach (var b in MoonBeam.Of(this)) b.GoOut();
            return true;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frames != null && frames.Length >= 3) sr.sprite = frames[broken ? 2 : (t % 1.3f) < 0.12f ? 1 : 0];
        }
    }
}

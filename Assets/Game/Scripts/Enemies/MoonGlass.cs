using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The hanging glass: a small oval mirror on a silver chain, an eye in the glass. It sees the player below or
    /// beside it: the glass flashes white (0.5 s), then throws a bolt of light at them - 1 harm. It does not move;
    /// a thrown thing or a blow breaks it (harmless shards). One blow.
    /// </summary>
    public class MoonGlass : Enemy
    {
        [Tooltip("Pictures: still, the flash (the tell), the throw.")] public Sprite[] frames;
        public float range = 7f;
        public float glintTime = 0.5f;
        public float cooldown = 2.6f;
        public float boltSpeed = 8f;
        public string boltId = "moonglassbolt";
        public string shardsId = "";
        float t, throwT;
        bool glinting;
        Vector2 aim;

        public bool Glinting => glinting;
        public override bool Attacking => false;
        protected override bool CanCrossMirror => false;

        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); facing = 1; }

        public override void OnSpawn() { base.OnSpawn(); t = 1f + Random.value; }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            throwT -= dt;
            if (stunTimer > 0f) { glinting = false; return; }
            var p = Player;
            t -= dt;
            if (!glinting)
            {
                if (t <= 0f && p != null && !p.IsDead && p.Center.y <= Center.y + 0.5f && SeesPlayer(range))
                {
                    glinting = true; t = glintTime;
                    facing = p.Center.x >= Center.x ? 1 : -1;
                    Sfx.Play("glint_wake", pos, 0.5f, 2f);
                }
                return;
            }
            if (p != null && !p.IsDead && t > glintTime * 0.35f) aim = p.Center;     // (it fixes its aim a moment before it throws)
            if (t > 0f) return;
            glinting = false; t = cooldown; throwT = 0.25f;
            Vector2 d = aim - Center;
            if (d.sqrMagnitude < 0.01f) d = Vector2.down;
            var shot = World.SpawnById(boltId, Center + d.normalized * 0.4f) as BossShot;
            if (shot != null) { shot.vel = d.normalized * boltSpeed; shot.owner = this; }
            Sfx.Play("light_beam", pos, 0.5f, 2.2f);
        }

        protected override void Die(in DamageInfo d)
        {
            Fx.Sparks(Center, new Color(0.85f, 0.95f, 1f), 12, 2.5f);
            Sfx.Play("crystal_split", pos, 0.8f, 1.2f);
            base.Die(d);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (frames != null && frames.Length >= 3 && sr != null) sr.sprite = frames[glinting ? 1 : throwT > 0f ? 2 : 0];
        }
    }
}

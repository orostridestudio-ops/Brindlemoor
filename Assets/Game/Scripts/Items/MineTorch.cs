using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gloomdelve
{
    /// <summary>
    /// Emberdeep: a miner's torch, set in a bracket on the wall. Take it down (it is carried and thrown like a rock) and
    /// it lights the way about you; it burns 'burnTime' seconds, then it is spent. Its flame sets off any gas pocket it
    /// comes within 'reach' of - held up to one, lying by one, or thrown at one - and lights a bomb's fuse. It hurts
    /// nothing itself (it is fire on a stick, not a firebrand). A torch still in its bracket burns on and lights nothing:
    /// it is only once it is taken down that its clock runs.
    /// </summary>
    public class MineTorch : Item
    {
        [Tooltip("Seconds it burns once taken from its bracket.")] public float burnTime = 25f;
        [Tooltip("How near (cells, from its flame) a gas pocket is set off.")] public float reach = 1f;
        public Color lightColor = new Color(1f, 0.66f, 0.32f);
        public float lightRadius = 4f;

        bool mounted = true;
        float left;
        Light2D glow;
        static readonly System.Collections.Generic.List<Entity> near = new System.Collections.Generic.List<Entity>();

        public bool Mounted => mounted;
        public float Left => left;
        /// <summary>Where its flame is (the top of the stick, as it is held or lies).</summary>
        public Vector2 Flame => pos + new Vector2(0f, size.y * 0.9f);

        public override void Configure(SpawnPoint sp)
        {
            // in its bracket against the wall beside its cell, half a cell up
            int side = sp.dir != 0 ? sp.dir : 1;
            pos = new Vector2(sp.cell.x + 0.5f + side * 0.28f, sp.cell.y + 0.45f);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            left = burnTime;
            glow = LevelLighting.MakeLight(transform, "TorchLight", Light2D.LightType.Point, lightColor, 0.9f, 0.4f, lightRadius);
            glow.transform.localPosition = new Vector3(0f, size.y * 0.9f, 0f);
        }

        /// <summary>Tests: takes it from its bracket where it is.</summary>
        public void Unmount() { mounted = false; }

        protected override float CurrentGravity => mounted ? 0f : gravity;

        public override void OnPickedUp(PlayerController p) { mounted = false; base.OnPickedUp(p); }

        public override void OnWhipped(PlayerController p, int damage, int dir) { mounted = false; base.OnWhipped(p, damage, dir); }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { mounted = false; base.OnExplosion(center, radius, source, generation, damage); }

        public override bool TakeDamage(in DamageInfo d) { mounted = false; return base.TakeDamage(d); }

        public override void Tick(float dt)
        {
            if (mounted) { vel = Vector2.zero; Flicker(); return; }
            base.Tick(dt);
            if (Dead) return;
            left -= dt;
            Flicker();
            if (left <= 0f) { BurnOut(); return; }
            // its flame: gas pockets and bombs about it
            GasPocket.FireNear(World, Flame, reach);
            World.Query(new Rect(Flame.x - 0.5f, Flame.y - 0.6f, 1f, 1f), near);
            foreach (var e in near) if (e is Bomb b && !b.Dead) b.Ignite();
            if (World.Grid.Get(Mathf.FloorToInt(Flame.x), Mathf.FloorToInt(Flame.y)) == TileType.Empty && World.Frame % 9 == 0)
                Fx.Embers(Flame, 1);
        }

        void Flicker()
        {
            if (glow == null) return;
            float f = 0.85f + Mathf.PerlinNoise(Time.time * 7f, pos.x) * 0.25f;
            float fade = mounted ? 1f : Mathf.Clamp01(left / 4f);       // (it gutters in its last seconds)
            glow.intensity = f * Mathf.Lerp(0.35f, 1f, fade);
        }

        void BurnOut()
        {
            if (holder != null) holder.DropHeld();
            Fx.Smoke(Flame, 3);
            Sfx.Play("blow_out", pos, 0.6f);
            Despawn();
        }

        /// <summary>Water puts it out.</summary>
        public void Douse() { if (!mounted) left = 0f; }
    }
}

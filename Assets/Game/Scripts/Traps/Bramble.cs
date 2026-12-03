using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: a clump of thorns grown up out of the floor. Walking into it pricks (1) and throws you back;
    /// creatures blunder into it too. A stroke of the blade, a bomb or a thrown thing cuts it down to a stump - and
    /// some seconds later it has grown back (never while someone stands in it). The Briar Gloves let you through.
    /// Placed by the level generator (AreaConfig.brambleChance) on plain floor; the Thornwarden's pods sow
    /// ones that wither by themselves (Sow).
    /// </summary>
    public class Bramble : Entity
    {
        public int damage = 1;
        [Tooltip("Seconds a cut bramble takes to grow back.")] public float regrowTime = 9f;
        [Tooltip("Pictures: grown, cut down to a stump, sprouting.")] public Sprite[] frames;
        [Tooltip("Above 0: one sown by a boss (a seed or a pod left it) - it sprouts this long first, harmless ...")] public float sownWarn;
        [Tooltip("... then stands this long and withers.")] public float sownLife;

        float cutTimer, life = -1f, sprout;
        int shown = -1;

        public bool Cut => cutTimer > 0f;
        public override bool IsHazard => true;
        public override bool CanBeHitByItems => !Cut;

        /// <summary>A bramble sown by a boss: it sprouts (a moment that does not prick: the warning), stands so long,
        /// then withers away.</summary>
        public void Sow(float warn, float lasts)
        {
            sprout = warn; life = warn + lasts;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (sownLife > 0f) Sow(sownWarn, sownLife);
        }

        public override void Tick(float dt)
        {
            if (life > 0f) { life -= dt; if (life <= 0f) { Wither(); return; } }
            if (sprout > 0f) { sprout -= dt; return; }
            if (Cut)
            {
                cutTimer -= dt;
                // it does not grow back through someone standing in it
                var pl = World.Player;
                if (cutTimer <= 0f && pl != null && !pl.IsDead && Overlaps(pl)) cutTimer = 0.5f;
                if (cutTimer <= 0f) { Fx.Debris(Center, Leaf, 3); Sfx.Play("bramble_grow", pos, 0.4f); }
                return;
            }
            if (AutoTest.Active) return;            // the test bot replays a plan made without them
            var p = World.Player;
            if (p != null && !p.IsDead && Overlaps(p) && !ThornProof(p))
            {
                int away = p.pos.x >= pos.x ? 1 : -1;
                if (p.TakeDamage(new DamageInfo(damage, DamageType.Contact, this, new Vector2(away * 6f, 7f), "brambles")))
                    Fx.Debris(Center, Leaf, 3);
            }
            foreach (var e in World.Entities)
                if (e is Enemy en && !en.Dead && !(en is Boss) && en.grounded && Overlaps(en))
                {
                    en.TakeDamage(new DamageInfo(damage, DamageType.Contact, this, new Vector2((en.pos.x >= pos.x ? 1 : -1) * 4f, 5f), "brambles"));
                    break;
                }
        }

        static readonly Color Leaf = new Color(0.4f, 0.62f, 0.28f);

        /// <summary>Briar Gloves: the thorns do nothing.</summary>
        public static bool ThornProof(PlayerController p) => RunSession.Current != null && RunSession.Current.stats.thornGuard > 0f;

        void CutDown()
        {
            if (Cut || sprout > 0f) return;
            cutTimer = regrowTime;
            Fx.Debris(Center, Leaf, 8);
            Sfx.Play("bramble_cut", pos, 0.8f);
            if (life > 0f) Wither();           // a sown one does not grow back
        }

        void Wither()
        {
            Fx.Debris(Center, new Color(0.45f, 0.38f, 0.25f), 5);
            Despawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) => CutDown();
        public override bool TakeDamage(in DamageInfo d) { if (d.type == DamageType.Thrown || d.type == DamageType.Whip) { CutDown(); return true; } return false; }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) => CutDown();

        protected override void LateUpdate()
        {
            base.LateUpdate();
            int f = sprout > 0f ? 2 : Cut ? 1 : 0;
            if (sr == null || frames == null || f == shown || f >= frames.Length) return;
            shown = f;
            sr.sprite = frames[f];
        }
    }
}

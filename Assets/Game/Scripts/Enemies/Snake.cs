using UnityEngine;

namespace Gloomdelve
{
    /// <summary>Ground patrol: walks back and forth, turning at walls and ledges. Bites when the player comes close:
    /// it rears back for a moment, then lunges - only the lunge hurts.
    /// A frozen one (the tutorial's: Glim froze them for the lesson; spawn param FrozenParam) lies still in a block of
    /// ice and does nothing at all - a blow of the whip or a jump on it breaks the ice, and it with it.</summary>
    public class Snake : Enemy
    {
        public float speed = 1.4f;
        [Header("Bite")]
        public float biteRange = 1.15f;
        public float biteWindup = 0.35f;
        public float biteTime = 0.16f;
        public float biteLunge = 5.5f;
        public float biteRecover = 0.9f;
        public SpriteAnim animWalk;

        /// <summary>The spawn param of a snake frozen in ice (HandcraftedLevel: the mark "frozensnake").</summary>
        public const int FrozenParam = 1;
        public bool Frozen { get; private set; }
        /// <summary>Frozen snakes broken so far: by a jump on them, and by anything else (the whip) - the tutorial's lesson.</summary>
        public static int IceStomped, IceBroken;
        SpriteRenderer ice;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            Frozen = sp.param == FrozenParam;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            anim?.Play(animWalk);
            var art = GameDirector.Instance != null ? GameDirector.Instance.frozenIce : null;
            if (Frozen && ice == null && art != null && sr != null)
            {
                var go = new GameObject("Ice");
                go.transform.SetParent(sr.transform, false);
                ice = go.AddComponent<SpriteRenderer>();
                ice.sprite = art;
                ice.sharedMaterial = sr.sharedMaterial;
                ice.sortingLayerID = sr.sortingLayerID;
                ice.sortingOrder = sr.sortingOrder + 1;
            }
            if (ice != null) ice.enabled = Frozen;
        }

        protected override void Die(in DamageInfo d)
        {
            if (Frozen)
            {
                // the ice bursts: shards of frost, and the creature in it is gone with it
                Fx.Sparks(Center, new Color(0.75f, 0.92f, 1f), 16, 3.5f);
                Sfx.Play("ice_break", pos, 0.8f, 1.2f);
                Frozen = false;
                if (ice != null) ice.enabled = false;
                if (d.type == DamageType.Stomp) IceStomped++; else IceBroken++;
            }
            base.Die(d);
        }

        // it hisses as it rears back, and its jaws snap on the lunge
        protected virtual string RearSound => "hiss";
        protected virtual string BiteSound => "snap";
        protected override void OnMeleeWindup() { base.OnMeleeWindup(); Sfx.Play(RearSound, pos, 0.5f, 1.4f); }
        protected override void OnMeleeStrike() { Sfx.Play(BiteSound, pos, 0.6f, 1.2f); }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Frozen)
            {
                // held fast in its ice: it neither moves nor bites
                vel.x = 0f;
                StepPhysics(dt, gravity);
                if (anim != null) anim.speed = 0f;
                return;
            }
            if (stunTimer <= 0f && grounded)
            {
                var p = Player;
                bool near = p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < biteRange && Mathf.Abs(p.pos.y - pos.y) < 0.9f &&
                            World.LineClear(Center, p.Center);
                if (melee == MeleePhase.None && near && Mathf.Abs(p.pos.x - pos.x) > 0.1f) facing = p.pos.x > pos.x ? 1 : -1;
                if (Melee(dt, near, biteWindup, biteTime, biteRecover))
                    vel.x = melee == MeleePhase.Strike ? (BlockedAhead(facing) ? 0f : facing * biteLunge)
                                                       : (BlockedAhead(-facing) ? 0f : -facing * 0.5f);   // rears back
                else vel.x = PatrolStep() * speed;
            }
            else if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
            if (anim != null) anim.speed = stunTimer > 0f || (grounded && Mathf.Abs(vel.x) < 0.01f) ? 0f : 1f;
        }
    }
}

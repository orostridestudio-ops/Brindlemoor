using UnityEngine;

namespace Gloomdelve
{
    /// <summary>A boss whose shots the blade sends back at it (Aeon: struck back into its core).</summary>
    public interface IReflectTarget
    {
        /// <summary>Where a shot struck back flies to.</summary>
        Vector2 ReflectAt { get; }
        /// <summary>A shot struck back has reached it.</summary>
        void CatchReflected(BossShot s);
    }

    /// <summary>A boss projectile: flies straight, hurts the player it touches, bursts on terrain. A whip crack destroys it.</summary>
    public class BossShot : Entity
    {
        public int damage = 1;
        public float lifetime = 4f;
        public Color burstColor = new Color(0.7f, 0.5f, 1f);
        [Tooltip("Turn the picture along the flight direction (art must point right): feathers, venom.")] public bool faceVelocity;
        [Tooltip("Mirror the picture when flying left (art must run right): shockwaves.")] public bool flipByVelocity;
        [Tooltip("The blade and blasts do nothing to it (the Rot Heart's tendril): it has to be avoided.")] public bool unbreakable;
        [Tooltip("Gravity on it (0 = it flies straight): a glob that is lobbed.")] public float fall;
        [Tooltip("Prefab id left where it lands on the floor (a lobbed glob of venom leaves a puddle). Empty = nothing.")] public string leaveOnLand = "";
        [Tooltip("When it bursts (on rock or on the player, not when cut down by the blade) it breaks into this many shots of 'Shatter Into', flying out all round. 0 = none.")] public int shatterCount;
        public string shatterInto = "";
        public float shatterSpeed = 7f;
        [Tooltip("Above 0: whoever it hits is frozen this long (a fur coat only slows them).")] public float chill;
        [Tooltip("Above 0: whoever it hits is slowed to half speed this long (silk, honey).")] public float slowOnHit;
        [Tooltip("Honey (Waxhive): the Beekeeper's Veil takes its harm and its slowing away.")] public bool honey;
        [Tooltip("Silk (the Waxmoth's): the Beekeeper's Veil takes its slowing away (not its harm).")] public bool silk;
        [Tooltip("A wave along the floor that throws up dust and grit (in its own colour) as it runs: the shockwave.")] public bool floorTrail;
        [Tooltip("Pictures it runs through as it flies (the Hourless's wall of sand rolling); empty = its one picture.")] public Sprite[] frames;
        public float framesPerSecond = 10f;

        [Tooltip("Above 0: once 'Home Delay' has passed it steers after the player at 'Home Speed' - this is how fast it turns (tiles/s each second). A drifting spore.")]
        public float homing;
        public float homeSpeed = 2.6f;
        public float homeDelay = 0.4f;

        [System.NonSerialized] public Entity owner;
        float age;
        /// <summary>Seconds it does not touch the player yet (a wave that starts inside the body of the boss that threw it).</summary>
        [System.NonSerialized] public float harmless;
        /// <summary>Seconds it hangs still and shivers where it was made before it moves (the Reflection's shards show their gap first).</summary>
        [System.NonSerialized] public float hang;
        /// <summary>A wave along the floor (Boss.Shockwave): it ends where the floor under it ends rather than run on through the air.</summary>
        [System.NonSerialized] public bool onFloor;
        /// <summary>Struck back by the blade: it flies at its owner (an IReflectTarget), harmless to the player.</summary>
        [System.NonSerialized] public bool reflected;
        /// <summary>Not to be struck back (Aeon's great stars of the orbits): the blade does to it what it does to any other.</summary>
        [System.NonSerialized] public bool noStrikeBack;
        protected float life;
        Vector3 picAt;
        bool picAtKnown;

        public override void OnSpawn()
        {
            base.OnSpawn();
            life = lifetime;
            harmless = 0f;
            hang = 0f;
            onFloor = false; reflected = false; noStrikeBack = false;
            age = 0f;
            if (sr != null) { if (!picAtKnown) { picAt = sr.transform.localPosition; picAtKnown = true; } sr.transform.localPosition = picAt; }
        }

        public override void Tick(float dt)
        {
            if (hang > 0f)
            {
                hang -= dt;
                if (sr != null) sr.transform.localPosition = picAt + new Vector3(hang > 0f ? Mathf.Sin(Time.time * 70f) * 0.05f : 0f, 0f, 0f);
                if (hang > 0f) return;
            }
            life -= dt;
            harmless -= dt;
            if (reflected)
            {
                // struck back: straight at its owner's heart, through anything, until it gets there
                if (!(owner is IReflectTarget t) || owner.Dead || life <= 0f) { Burst(false); return; }
                var to = t.ReflectAt - Center;
                vel = to.normalized * 20f;
                pos += vel * dt;
                if (to.magnitude < 0.7f) { t.CatchReflected(this); Despawn(); }
                return;
            }
            if (fall > 0f) vel.y = Mathf.Max(vel.y - fall * dt, -20f);
            age += dt;
            if (homing > 0f)
            {
                var t = World.Player;
                if (age < homeDelay || t == null || t.IsDead) vel = Vector2.MoveTowards(vel, Vector2.zero, homing * 1.5f * dt);      // thrown out, it slows
                else vel = Vector2.MoveTowards(vel, (t.Center - Center).normalized * homeSpeed, homing * dt);
            }
            Vector2 v = vel;
            var b = new Body { pos = pos, vel = vel, hw = size.x * 0.5f, h = size.y };
            BodyPhysics.Move(World.Grid, ref b, dt, true);
            pos = b.pos;
            if (floorTrail) Trail();
            var p = World.Player;
            // a dashing player is not touched at all: the shot flies on through (and hits if they are still there after)
            if (harmless <= 0f && p != null && !p.IsDead && !p.DashSafe && Overlaps(p))
            {
                // the Antidote Vial: venom does one less (looked at here: the blow is put down to the boss that spat it)
                int dmg = damage;
                var run = RunSession.Current;
                if (displayName == "venom" && run != null && run.stats.venomGuard > 0f) dmg--;
                bool veiled = honey && Hive.HoneyProof;
                if (veiled) dmg = 0;
                if (slowOnHit > 0f && !veiled && !(silk && Hive.HoneyProof)) p.Slow(0.5f, slowOnHit);
                if (dmg <= 0) { Fx.Sparks(p.Center, new Color(0.6f, 1f, 0.5f), 6, 3f); Burst(); return; }
                bool hit = p.TakeDamage(new DamageInfo(dmg, DamageType.Contact, owner, new Vector2(Mathf.Sign(v.x) * 5f, 4f),
                    owner != null ? owner.displayName : displayName));
                if (hit && chill > 0f) IceSpike.Chill(p, chill);
                Burst();
                return;
            }
            if ((b.landed || b.grounded) && !string.IsNullOrEmpty(leaveOnLand)) World.SpawnById(leaveOnLand, new Vector2(pos.x, Mathf.Round(pos.y)));
            if (onFloor)
            {
                int cx = Mathf.FloorToInt(pos.x), row = Mathf.FloorToInt(pos.y - 0.1f);
                if (!World.Grid.IsSolid(cx, row) && !World.Grid.IsPlatformTop(cx, row)) { Burst(); return; }
            }
            if (b.hitLeft || b.hitRight || b.hitCeiling || b.landed || b.grounded || life <= 0f) Burst();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            if (faceVelocity && vel.sqrMagnitude > 0.01f)
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
            if (flipByVelocity) sr.flipX = vel.x < 0f;
            if (frames != null && frames.Length > 0) sr.sprite = frames[(int)(age * framesPerSecond) % frames.Length];
        }

        /// <summary>Dust and grit thrown up behind a wave as it runs along the floor.</summary>
        void Trail()
        {
            int k = World.Frame;
            float back = -Mathf.Sign(vel.x);
            if (k % 3 == 0) Fx.Grit(new Vector2(pos.x + back * 0.3f, pos.y + 0.05f), burstColor, 1);
            if (k % 6 == 0) Fx.Dust(new Vector2(pos.x + back * 0.4f, pos.y), 1);
        }

        /// <summary>How long this one lasts from now (once made: 'lifetime' alone is read only as it is made).</summary>
        public void Last(float seconds) { lifetime = seconds; life = seconds; }

        /// <summary>Recolours the shot (each boss has its own colour) and its burst.</summary>
        public void Tint(Color c)
        {
            burstColor = c;
            if (sr != null) sr.color = c;
        }

        void Burst(bool shatter = true)
        {
            Fx.Debris(Center, burstColor, 6);
            if (shatter && shatterCount > 0 && !string.IsNullOrEmpty(shatterInto) && World != null)
            {
                Vector2 c = Center + Vector2.up * 0.15f;
                for (int i = 0; i < shatterCount; i++)
                {
                    float a = (90f + 360f * i / shatterCount) * Mathf.Deg2Rad;
                    var s = World.SpawnById(shatterInto, c) as BossShot;
                    if (s == null) continue;
                    s.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * shatterSpeed; s.owner = owner; s.harmless = 0.05f;
                }
                Sfx.Play("shatter", pos, 0.8f, 1.1f);
            }
            Despawn();
        }

        /// <summary>A sealed lake's face is a floor: a shot that comes down on it bursts there, as on rock.</summary>
        protected override void OnSealedFace() => Burst();

        public override void OnWhipped(PlayerController p, int damage, int dir)
        {
            if (owner is IReflectTarget && !owner.Dead && !reflected && !noStrikeBack)
            {
                // struck back at the one that made it
                reflected = true; harmless = 99f; life = 3f;
                Sfx.Play("hit", pos, 1f, 1.5f); Fx.Sparks(Center, burstColor, 8, 4f);
                return;
            }
            if (unbreakable) return; Sfx.Play("hit", pos); Burst(false);
        }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { if (!unbreakable) Burst(); }
    }
}

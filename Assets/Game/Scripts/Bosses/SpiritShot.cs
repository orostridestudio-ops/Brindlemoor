using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A shot of Mirth and Mourn's: it first leaves the spirit that made it - flying from the body to where its move
    /// starts (harmless meanwhile, so it is seen coming) - and then goes as a shot does. One made by the dark spirit
    /// for the world above goes down to the lake's face below, through it, and comes up out of the face above (the
    /// lake is sealed to all else). It may keep to a least height over its floor: the orbs of nightfall drift at the
    /// height of a body, never along the ground.
    /// </summary>
    public class SpiritShot : BossShot
    {
        [Tooltip("Speed of the first leg, from the spirit to where the move starts (tiles/s).")] public float legSpeed = 11f;
        bool onLeg, throughFace;
        Vector2 legTo, after;
        float afterFall;
        float floorMin = float.NegativeInfinity;

        /// <summary>From where it is now to 'to' first; then 'velocity' (and 'gravity' on it). 'through': at 'to' it goes
        /// through the lake's face into the other world, at the same column.</summary>
        public void Leg(Vector2 to, Vector2 velocity, float gravity = 0f, bool through = false)
        {
            onLeg = true; legTo = to; after = velocity; afterFall = gravity; throughFace = through;
            fall = 0f; vel = Vector2.zero;
        }

        /// <summary>It keeps at least this high (its middle over 'floor' by 'height').</summary>
        public void KeepAbove(float floor, float height) { floorMin = floor + height - size.y * 0.5f; }

        public bool OnLeg => onLeg;
        float aimSpeed;
        /// <summary>Thrown at the player at this speed the moment its hang is over (it turns after them meanwhile): the dark
        /// one's blades of night.</summary>
        public void AimOnRelease(float speed) { aimSpeed = speed; vel = Vector2.zero; }
        protected override bool CanCrossMirror => !onLeg;

        public override void OnSpawn()
        {
            base.OnSpawn();
            onLeg = false; throughFace = false; floorMin = float.NegativeInfinity; aimSpeed = 0f;
        }

        public override void Tick(float dt)
        {
            if (onLeg)
            {
                if (hang > 0f) { base.Tick(dt); return; }          // (it shivers where it was made first)
                pos = Vector2.MoveTowards(pos, legTo, legSpeed * dt);
                if ((pos - legTo).sqrMagnitude > 0.0004f) return;
                onLeg = false;
                if (throughFace && World.Grid.mirror != null)
                {
                    var m = World.Grid.mirror;
                    bool fromB = m.InB(pos.y);
                    pos = new Vector2(pos.x, (fromB ? m.aLake : m.bLake) + 0.05f);
                    Fx.Splash(pos, 8);
                    Sfx.Play("splash", pos, 0.5f, 1.4f);
                }
                prevPos = pos;
                vel = after; fall = afterFall;
                return;
            }
            if (aimSpeed > 0f && hang - dt <= 0f)
            {
                // (let go: straight at where the player is now - at where they stand on the floor, when they are in the air:
                // a blade let go at a jump does not come in at head height)
                var p = World.Player;
                Vector2 aim = p != null ? p.Center : Vector2.zero;
                var mi = World.Grid.mirror;
                if (p != null && !p.grounded && mi != null && mi.sealedFace) aim.y = Mathf.Min(aim.y, mi.FaceFloor(p.pos.y) + (p.Center.y - p.pos.y));
                Vector2 d = p != null && !p.IsDead ? aim - Center : Vector2.down;
                vel = d.normalized * aimSpeed; aimSpeed = 0f;
            }
            base.Tick(dt);
            if (pos.y < floorMin) { pos.y = floorMin; if (vel.y < 0f) vel.y = 0f; }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && aimSpeed > 0f)
            {
                // (still held: it turns after the player, its edge towards them)
                var p = World != null ? World.Player : null;
                if (p != null) { Vector2 a = p.Center - Center; sr.flipX = false; sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(a.y, a.x) * Mathf.Rad2Deg); }
                return;
            }
            if (sr == null || !flipByVelocity) return;
            // (it faces the way it is going: on its first leg - flying down out of the spirit to its lane, with no speed of
            // its own - turned along that flight, its edge first; on the lane upright again, mirrored to run left or right)
            Vector2 d = legTo - pos;
            if (onLeg && hang <= 0f && d.sqrMagnitude > 0.0004f)
            {
                sr.flipX = false;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            else sr.transform.localRotation = Quaternion.identity;
        }
    }
}

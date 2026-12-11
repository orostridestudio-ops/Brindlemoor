using System;
using UnityEngine;

namespace Gloomdelve
{
    [Serializable]
    public class MotorStats
    {
        [Header("Hitbox (tiles)")]
        public float width = 0.6f;
        public float height = 0.85f;

        [Header("Horizontal")]
        [Tooltip("Default movement speed (auto-run).")] public float runSpeed = 6.4f;
        [Tooltip("Speed while holding the Walk key (careful steps).")] public float walkSpeed = 3.0f;
        public float crawlSpeed = 1.8f;
        public float groundAccel = 55f;
        public float groundDecel = 62f;
        public float airAccel = 34f;
        public float airDecel = 12f;

        [Header("Vertical")]
        public float gravity = 52f;
        public float fallGravityMultiplier = 1.15f;
        public float maxFallSpeed = 19f;
        [Tooltip("Max jump height = v^2 / (2*gravity). 15.8 -> ~2.4 tiles.")] public float jumpVelocity = 15.8f;
        [Tooltip("Velocity multiplier when jump is released early (variable jump height).")] public float jumpCutMultiplier = 0.45f;
        [Tooltip("Coyote time: can still jump this long after walking off a ledge.")] public float coyoteTime = 0.08f;
        [Tooltip("Jump buffer: a press this early before landing still jumps.")] public float jumpBufferTime = 0.12f;

        [Header("Climb / ledge")]
        public float climbSpeed = 4.2f;
        [Tooltip("How far below the ledge top the head may be and still grab.")] public float ledgeGrabReach = 0.38f;
        public float pullUpTime = 0.22f;
        [Tooltip("Horizontal speed fraction when jumping off a ladder/rope.")] public float ladderJumpSideFactor = 0.6f;

        [Header("Glider (gear)")]
        [Tooltip("Max fall speed while gliding (hold JUMP while falling with the glider equipped).")] public float glideFallSpeed = 1.9f;
        [Tooltip("Horizontal acceleration while gliding.")] public float glideAirAccel = 20f;

        [Header("Swimming (Drowned Grotto)")]
        [Tooltip("Speed through the water, sideways.")] public float swimSpeed = 3.4f;
        [Tooltip("Speed up (jump or up held) and down (down held) through the water.")] public float swimUpSpeed = 5.2f;
        [Tooltip("How fast someone who does nothing sinks.")] public float sinkSpeed = 1.3f;
        public float swimAccel = 22f;
        [Tooltip("How fast speed is lost in the water when nothing is pressed.")] public float swimDrag = 9f;
        [Tooltip("Fastest anyone falling into the water still goes once in it.")] public float waterEntrySpeed = 5f;

        [Header("Vines (Briarwood Canopy)")]
        [Tooltip("Hand over hand along a vine (tiles/s).")] public float vineSpeed = 4.2f;
        [Tooltip("A jump off a vine: this much of a jump up...")] public float vineJumpFactor = 0.75f;
        [Tooltip("...and this much of the running speed the way it is held.")] public float vineJumpSide = 0.8f;
        [Tooltip("How far over the head the hands close on a vine (tiles).")] public float vineHandGap = 0.2f;
        [Tooltip("How far over the head a vine is still caught (tiles beyond the hands).")] public float vineCatchReach = 0.45f;

        [Header("Honey walls (Waxhive)")]
        [Tooltip("Climbing a honey wall: this much of the ladder speed.")] public float clingClimbFactor = 0.55f;
        [Tooltip("Sliding down a honey wall (down held): this much of the ladder speed.")] public float clingSlideFactor = 0.8f;
        [Tooltip("A jump off a honey wall: this much of the running speed away from it...")] public float clingJumpSide = 0.75f;
        [Tooltip("...and this much of a jump up.")] public float clingJumpFactor = 0.95f;
    }

    public enum MotorMode : byte { Normal, Climb, Hang, PullUp, Vine, Cling }

    public struct MotorInput
    {
        public int x;
        public bool up, down, jumpPressed, jumpHeld, walk;
        public bool stunned, noGrab;
        /// <summary>The Obsidian Boots: the surface of lava is ground to stand and walk on.</summary>
        public bool lavaWalk;
        /// <summary>Glider equipped: holding jump while falling glides.</summary>
        public bool glide;
        /// <summary>Dashing: -1 / +1 the direction, 0 not dashing. Straight along at dashSpeed, no gravity, no steering.</summary>
        public int dash;
        public float dashSpeed;
        public float speedMult, jumpMult;
        /// <summary>Climbing speed on ladders and ropes: 1 (or 0 = not set) as usual.</summary>
        public float climbMult;
        /// <summary>Ground grip: 1 (or 0 = not set) is normal footing, lower is ice - slow to get going, slow to stop.</summary>
        public float grip;
        /// <summary>Swimming speed: 1 (or 0 = not set) as usual (the Flippers raise it).</summary>
        public float swimMult;
        /// <summary>How much further over the head a vine is caught (tiles), and how much faster the hands go along it: 0 as usual (the Vine Grip raises it).</summary>
        public float vineReach;
        /// <summary>Vines are not there (the route check proving a vine gate cannot be crossed without them).</summary>
        public bool noVines;
        /// <summary>Honey does not stick (the route check proving a honey gate cannot be crossed without clinging).</summary>
        public bool noHoney;
        /// <summary>Added to the honey wall climbing speed (fraction) and a little to the jump off it (the Comb Hooks).</summary>
        public float honeyClimb;
    }

    public struct MotorState
    {
        public Vector2 pos, vel;
        public MotorMode mode;
        public int facing;
        public bool grounded, crouching, jumping;
        public float coyote, jumpBuffer, grabCooldown, climbCooldown, dropThrough, pullTimer;
        public Vector2 pullFrom, pullTo;
        public int hangDir, hangX, hangY, climbX;
        /// <summary>Hanging from the edge it crawled off with the down button still held from crawling: that press does
        /// not let go - down has to be let up and pressed again (or the player would drop the moment the hang began).</summary>
        public bool hangDownHeld;
        public float apexY;
        /// <summary>On a vine (MotorMode.Vine): which.</summary>
        public int vine;

        // Per-step events
        public bool landed, jumpedThisStep, grabbedThisStep, hitSpikes, hitWall;
        /// <summary>The feet went into lava this step (Cinderfall Caldera): it burns and throws the body up out of it.</summary>
        public bool hitLava;
        public bool gliding;
        /// <summary>In the water (most of the body under its surface): swimming, not walking. splashed: came in this step.</summary>
        public bool swimming, splashed;
        /// <summary>Went through the Mirrormere's lake this step, into the other world (MirrorInfo).</summary>
        public bool mirrored;
        /// <summary>A swimming stroke was taken this step (jump in the water).</summary>
        public bool stroked;
        public float landImpact, fallDistance;

        public static MotorState At(Vector2 p) =>
            new MotorState { pos = p, facing = 1, grounded = true, apexY = p.y, mode = MotorMode.Normal };
    }

    /// <summary>
    /// Pure, deterministic platformer movement. Used by PlayerController in-game AND by LevelValidator,
    /// so reachability checks use the exact same jump/climb/collision rules as the real character.
    /// </summary>
    public static class PlayerMotor
    {
        public static void Step(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st, float dt)
        {
            s.landed = s.jumpedThisStep = s.grabbedThisStep = s.hitSpikes = s.hitWall = s.stroked = s.hitLava = s.mirrored = false;
            float midBefore = s.pos.y + st.height * 0.5f;
            s.landImpact = 0f; s.fallDistance = 0f;

            s.jumpBuffer = Mathf.Max(0f, s.jumpBuffer - dt);
            if (i.jumpPressed) s.jumpBuffer = st.jumpBufferTime;
            s.coyote = Mathf.Max(0f, s.coyote - dt);
            s.grabCooldown = Mathf.Max(0f, s.grabCooldown - dt);
            s.climbCooldown = Mathf.Max(0f, s.climbCooldown - dt);
            s.dropThrough = Mathf.Max(0f, s.dropThrough - dt);

            if (s.mode != MotorMode.PullUp && BodyPhysics.Unstick(g, ref s.pos, st.width * 0.5f, st.height))
            {
                // Was inside a solid tile (e.g. a tile appeared on top of the player): pop out and fall.
                s.mode = MotorMode.Normal;
                s.vel = Vector2.zero;
                s.grounded = false;
                s.apexY = s.pos.y;
            }

            s.splashed = false;
            if (s.mode != MotorMode.Normal || i.dash != 0) s.swimming = false;
            else
            {
                // in the water while the middle of the body is under its surface (a swimmer stays one while the
                // lower part of the body still is: treading water with the head out)
                float surf = g.SurfaceNear(s.pos.x, s.pos.y + st.height * 0.5f);
                bool wet = s.pos.y + st.height * (s.swimming ? 0.3f : 0.5f) < surf;
                if (wet && !s.swimming) s.splashed = true;
                s.swimming = wet;
                if (wet) { StepSwim(ref s, i, g, st, dt, surf); Lava(ref s, g); Mirror(ref s, g, st, midBefore); return; }
            }

            switch (s.mode)
            {
                case MotorMode.Normal: StepNormal(ref s, i, g, st, dt); break;
                case MotorMode.Climb: StepClimb(ref s, i, g, st, dt); break;
                case MotorMode.Hang: StepHang(ref s, i, g, st); break;
                case MotorMode.PullUp: StepPullUp(ref s, st, dt); break;
                case MotorMode.Vine: StepVine(ref s, i, g, st, dt); break;
                case MotorMode.Cling: StepCling(ref s, i, g, st, dt); break;
            }
            Lava(ref s, g);
            Mirror(ref s, g, st, midBefore);
        }

        /// <summary>Through the Mirrormere's lake: up out of the other world's, rising as fast as it fell and at least as
        /// fast as a full jump (MirrorInfo.Cross) - so the player comes up about a tile clear of the shore beside the hole
        /// and steps onto it (rising only as high as it fell left the feet a hair over the shore, and the way through
        /// was hard to take); a new fall starts there, so the dive itself never counts as a fall that hurts.</summary>
        static void Mirror(ref MotorState s, TileGrid g, MotorStats st, float midBefore)
        {
            if (g.mirror == null || s.mode != MotorMode.Normal) return;
            if (g.mirror.sealedFace)
            {
                // (the face sealed: it bears the feet as the shore does - never a way through)
                float face = g.mirror.FaceFloor(s.pos.y + st.height * 0.5f);
                if (s.pos.y < face && s.pos.y > face - 2.5f && s.vel.y <= 0f)
                {
                    s.pos.y = face; s.vel.y = 0f;
                    s.grounded = true; s.jumping = false;
                    s.apexY = s.pos.y; s.fallDistance = 0f;
                }
                return;
            }
            if (!g.mirror.Cross(ref s.pos, ref s.vel, st.height, midBefore, st.jumpVelocity)) return;
            s.mirrored = true;
            s.grounded = false;
            s.jumping = false;
            s.apexY = s.pos.y;
            s.fallDistance = 0f;
        }

        /// <summary>The feet in lava: flagged for the controller (it burns, PlayerController) and the route check (never).</summary>
        static void Lava(ref MotorState s, TileGrid g)
        {
            if (g.InLava(s.pos.x, s.pos.y + 0.15f)) s.hitLava = true;
        }

        /// <summary>Where feet stand on the lava under this point (the Obsidian Boots): level with its banks - the top of the
        /// cell its surface lies in; -infinity where there is no lava just under the feet.</summary>
        static float LavaStand(TileGrid g, float x, float y)
        {
            float surf = g.LavaSurfaceAt(Mathf.FloorToInt(x), Mathf.FloorToInt(y - 0.5f));
            return float.IsNegativeInfinity(surf) ? surf : Mathf.Ceil(surf - 0.01f);
        }

        static float JumpMult(in MotorInput i) => i.jumpMult > 0f ? i.jumpMult : 1f;

        static void StepNormal(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st, float dt)
        {
            float hw = st.width * 0.5f, h = st.height;
            bool stunned = i.stunned;
            int ix = stunned ? 0 : Math.Sign(i.x);

            // --- Dash: straight along, level, until it ends or meets a wall (the controller decides when) ---
            if (i.dash != 0 && !stunned)
            {
                s.crouching = false; s.jumping = false; s.gliding = false;
                s.facing = i.dash;
                s.vel = new Vector2(i.dash * i.dashSpeed, 0f);
                var db = new Body { pos = s.pos, vel = s.vel, hw = hw, h = h, grounded = s.grounded };
                BodyPhysics.Move(g, ref db, dt, false);
                s.pos = db.pos; s.vel = db.vel; s.grounded = db.grounded;
                s.hitWall = db.hitLeft || db.hitRight;
                s.apexY = s.pos.y;          // a dash is not part of a fall
                s.coyote = 0f;
                return;
            }

            // --- Catch a vine (in the air: jumping up into it, or up held; never with down held) ---
            if (!stunned && !s.grounded && (i.up || s.vel.y > 0f) && !i.down && !i.noVines && s.climbCooldown <= 0f && TryCatchVine(ref s, i, g, st)) return;

            // --- Stick to a honey wall (in the air, pushing against it) ---
            if (!stunned && !s.grounded && ix != 0 && !i.noHoney && g.HasHoney && s.climbCooldown <= 0f && TryCling(ref s, g, st, ix)) return;

            // --- Grab ladder / rope ---
            if (!stunned && s.climbCooldown <= 0f)
            {
                int cx = Mathf.FloorToInt(s.pos.x);
                float off = Mathf.Abs(s.pos.x - (cx + 0.5f));
                if (i.up && off < 0.45f && g.IsClimbable(cx, Mathf.FloorToInt(s.pos.y + 0.3f)))
                {
                    if (EnterClimb(ref s, g, st, cx)) return;
                }
                else if (i.down && s.grounded && off < 0.4f)
                {
                    int below = Mathf.FloorToInt(s.pos.y - 0.05f);
                    if (g.IsLadder(cx, below) && EnterClimb(ref s, g, st, cx))
                    {
                        s.pos.y = below + 0.69f;
                        return;
                    }
                }
            }

            bool wasGrounded = s.grounded;
            s.crouching = s.grounded && i.down && !stunned;

            // --- Horizontal ---
            float sm = i.speedMult > 0f ? i.speedMult : 1f;
            float maxSpeed = (s.crouching ? st.crawlSpeed : (i.walk ? st.walkSpeed : st.runSpeed)) * sm;
            float target = ix * maxSpeed;
            float accel;
            if (s.grounded)
            {
                if (stunned) accel = st.groundDecel * 0.5f;
                else if (ix != 0) accel = (Mathf.Abs(s.vel.x) > 0.01f && Mathf.Sign(target) != Mathf.Sign(s.vel.x)) ? st.groundAccel * 2f : st.groundAccel;
                else accel = st.groundDecel;
                // ice: stopping takes much longer, starting and turning a little longer
                // (in a snowdrift the footing holds)
                if (i.grip > 0f && i.grip < 1f && !g.IsSnow(Mathf.FloorToInt(s.pos.x), Mathf.FloorToInt(s.pos.y + 0.01f))) accel *= ix != 0 ? Mathf.Lerp(0.45f, 1f, i.grip) : i.grip;
            }
            else accel = stunned ? st.airDecel * 0.3f : (ix != 0 ? st.airAccel : st.airDecel);
            s.vel.x = Mathf.MoveTowards(s.vel.x, target, accel * dt);
            if (ix != 0) s.facing = ix;

            // Crawling never walks off an edge: it lowers you into a ledge hang instead.
            if (s.crouching && ix != 0)
            {
                float nx = s.pos.x + s.vel.x * dt;
                // (in Obsidian Boots the lava is floor to crawl on too)
                bool onLava = i.lavaWalk && LavaStand(g, nx, s.pos.y) >= s.pos.y - 0.05f;
                if (!BodyPhysics.HasSupport(g, nx, s.pos.y, hw) && !onLava)
                {
                    if (TryEdgeHang(ref s, g, st, ix)) return;
                    s.vel.x = 0f;
                }
            }

            // --- Jump / drop-through ---
            if (s.jumpBuffer > 0f && !stunned && (s.grounded || s.coyote > 0f))
            {
                if (i.down && s.grounded && StandingOnPlatformOnly(g, s.pos, hw))
                {
                    s.dropThrough = 0.2f;
                    s.jumpBuffer = 0f;
                    s.grounded = false;
                    s.crouching = false;
                }
                else
                {
                    s.vel.y = st.jumpVelocity * JumpMult(i);
                    s.jumping = true;
                    s.grounded = false;
                    s.coyote = 0f;
                    s.jumpBuffer = 0f;
                    s.jumpedThisStep = true;
                    s.crouching = false;
                }
            }
            if (s.jumping && !i.jumpHeld && s.vel.y > 0f) { s.vel.y *= st.jumpCutMultiplier; s.jumping = false; }
            if (s.vel.y <= 0f) s.jumping = false;

            float grav = st.gravity * (s.vel.y < 0f ? st.fallGravityMultiplier : 1f);
            s.vel.y = Mathf.Max(s.vel.y - grav * dt, -st.maxFallSpeed);
            // Glider: holding jump while falling caps the fall speed (a long glide never counts as a fall).
            s.gliding = i.glide && !stunned && !s.grounded && i.jumpHeld && s.vel.y < 0f;
            if (s.gliding)
            {
                s.vel.y = Mathf.Max(s.vel.y, -st.glideFallSpeed);
                if (ix != 0) s.vel.x = Mathf.MoveTowards(s.vel.x, target, st.glideAirAccel * dt);
            }

            var b = new Body { pos = s.pos, vel = s.vel, hw = hw, h = h, grounded = s.grounded };
            float yBefore = s.pos.y;
            BodyPhysics.Move(g, ref b, dt, s.dropThrough > 0f);
            s.pos = b.pos; s.vel = b.vel; s.grounded = b.grounded;
            s.hitWall = b.hitLeft || b.hitRight;
            // the Obsidian Boots: the lava holds the feet as ground does, level with its banks - landed on, walked on
            // (standing on it again each step), and lifting whoever it would close over
            if (i.lavaWalk && s.vel.y <= 0f)
            {
                float stand = LavaStand(g, s.pos.x, s.pos.y);
                if (s.pos.y < stand && s.pos.y >= stand - 0.9f)
                {
                    if (!s.grounded) b.impactVelY = b.preVelY;          // (a landing, as on ground)
                    s.pos.y = stand; s.vel.y = 0f; s.grounded = true;
                }
            }
            if (BodyPhysics.SpikeHit(g, s.pos, hw, b.preVelY)) s.hitSpikes = true;

            if (s.grounded)
            {
                if (!wasGrounded)
                {
                    s.landed = true;
                    s.landImpact = b.impactVelY;
                    s.fallDistance = s.apexY - s.pos.y;
                }
                s.apexY = s.pos.y;
                s.coyote = 0f;
            }
            else
            {
                if (wasGrounded)
                {
                    s.apexY = s.pos.y;
                    if (!s.jumpedThisStep && s.dropThrough <= 0f) s.coyote = st.coyoteTime;
                }
                else s.apexY = Mathf.Max(s.apexY, s.pos.y);
                if (s.gliding) s.apexY = s.pos.y;
                s.crouching = false;

                if (s.vel.y <= 0f && !i.down && !i.noGrab && !stunned && s.grabCooldown <= 0f)
                    TryLedgeGrab(ref s, g, st);
            }
        }

        /// <summary>
        /// In the water (Drowned Grotto). Left and right swim; jump or up held swims up, down held dives, and whoever
        /// does nothing sinks slowly. With the head out of the water, up treads water there and jump leaps out (as high
        /// as a jump from the ground). Ladders and ledges are caught as usual. A fall into the water is broken by it.
        /// </summary>
        static void StepSwim(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st, float dt, float surf)
        {
            float hw = st.width * 0.5f, h = st.height;
            bool stunned = i.stunned;
            int ix = stunned ? 0 : Math.Sign(i.x);
            s.crouching = false; s.gliding = false; s.coyote = 0f;
            if (s.splashed) s.vel.y = Mathf.Max(s.vel.y, -st.waterEntrySpeed);

            // ladders and ropes are caught in the water too
            if (!stunned && s.climbCooldown <= 0f && i.up)
            {
                int cx = Mathf.FloorToInt(s.pos.x);
                if (Mathf.Abs(s.pos.x - (cx + 0.5f)) < 0.45f && g.IsClimbable(cx, Mathf.FloorToInt(s.pos.y + 0.3f)) && EnterClimb(ref s, g, st, cx)) { s.swimming = false; return; }
            }

            float mult = (i.speedMult > 0f ? i.speedMult : 1f) * (i.swimMult > 0f ? i.swimMult : 1f);
            float target = ix * st.swimSpeed * mult;
            s.vel.x = Mathf.MoveTowards(s.vel.x, target, (ix != 0 ? st.swimAccel : st.swimDrag) * dt);
            if (ix != 0) s.facing = ix;

            bool headOut = s.pos.y + h * 0.8f >= surf;
            bool wantUp = !stunned && (i.jumpHeld || i.up);
            if (!stunned && s.jumpBuffer > 0f && headOut)
            {
                // a leap out of the water, as from the ground
                s.vel.y = st.jumpVelocity * JumpMult(i);
                s.jumping = true; s.jumpedThisStep = true; s.jumpBuffer = 0f; s.grounded = false;
            }
            else if (!stunned && i.jumpHeld && headOut && s.vel.y > 0.5f && !s.jumping)
            {
                // swum up with jump held and broken the surface: straight on out of the water
                s.vel.y = st.jumpVelocity * JumpMult(i);
                s.jumping = true; s.jumpedThisStep = true; s.grounded = false;
            }
            else
            {
                if (!stunned && s.jumpBuffer > 0f) { s.jumpBuffer = 0f; s.vel.y = Mathf.Max(s.vel.y, st.swimUpSpeed * mult * 1.2f); s.grounded = false; s.stroked = true; }      // a stroke
                if (s.jumping && s.vel.y <= st.swimUpSpeed) s.jumping = false;
                if (!s.jumping)
                {
                    float vy = wantUp ? st.swimUpSpeed * mult : (!stunned && i.down ? -st.swimUpSpeed * mult : -st.sinkSpeed);
                    // treading water: up (not jump) keeps the head just out of it
                    if (wantUp && !i.jumpHeld && headOut) vy = Mathf.Min(vy, (surf - h * 0.8f - s.pos.y) * 6f);
                    s.vel.y = Mathf.MoveTowards(s.vel.y, vy, st.swimAccel * dt);
                }
                else s.vel.y -= st.gravity * dt;
            }

            var b = new Body { pos = s.pos, vel = s.vel, hw = hw, h = h, grounded = s.grounded };
            BodyPhysics.Move(g, ref b, dt, s.dropThrough > 0f || (!stunned && i.down));
            s.pos = b.pos; s.vel = b.vel; s.grounded = b.grounded;
            s.hitWall = b.hitLeft || b.hitRight;
            if (BodyPhysics.SpikeHit(g, s.pos, hw, b.preVelY)) s.hitSpikes = true;
            s.apexY = s.pos.y;                       // the water breaks every fall
            // a ledge is caught while sinking, or swimming at it - not while swimming up with jump held (that leaps out)
            if (!s.grounded && !i.down && !i.noGrab && !stunned && s.grabCooldown <= 0f && (s.vel.y <= 0f || (ix == s.facing && !i.jumpHeld)))
                TryLedgeGrab(ref s, g, st);
            if (s.mode != MotorMode.Normal) s.swimming = false;
        }

        static bool StandingOnPlatformOnly(TileGrid g, Vector2 pos, float hw)
        {
            int row = Mathf.FloorToInt(pos.y - 0.02f);
            int x0 = Mathf.FloorToInt(pos.x - hw + BodyPhysics.Eps), x1 = Mathf.FloorToInt(pos.x + hw - BodyPhysics.Eps);
            bool anyPlatform = false;
            for (int x = x0; x <= x1; x++)
            {
                if (g.IsSolid(x, row)) return false;
                if (g.IsPlatformTop(x, row)) anyPlatform = true;
            }
            return anyPlatform;
        }

        // ------------------------------------------------------------------ vines (Briarwood Canopy)

        /// <summary>
        /// A vine stretched level over the head (between the hands and a little above, or the Vine Grip's reach) is
        /// caught: hanging under it by the hands, still, wherever along it they closed. A jump up into one catches it
        /// by itself; falling onto one, only with up held.
        /// </summary>
        static bool TryCatchVine(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st)
        {
            if (g.VineCount == 0) return false;
            float top = s.pos.y + st.height + st.vineHandGap;
            int y0 = Mathf.FloorToInt(s.pos.y + st.height * 0.5f), y1 = Mathf.FloorToInt(top + st.vineCatchReach + Mathf.Max(0f, i.vineReach));
            int cx = Mathf.FloorToInt(s.pos.x);
            for (int y = y1; y >= y0; y--)
            {
                int v = g.VineAt(cx, y);
                if (v < 0) continue;
                var vine = g.GetVine(v);
                float hand = vine.HandY;
                if (hand < s.pos.y + st.height * 0.5f || hand > top + st.vineCatchReach + Mathf.Max(0f, i.vineReach)) continue;
                var pos = new Vector2(Mathf.Clamp(s.pos.x, vine.x0 + 0.2f, vine.x1 - 0.2f), hand - st.vineHandGap - st.height);
                if (BodyPhysics.OverlapsSolid(g, pos, st.width * 0.5f, st.height)) continue;
                s.mode = MotorMode.Vine;
                s.vine = v;
                s.pos = pos;
                s.vel = Vector2.zero;
                s.grounded = false; s.jumping = false; s.crouching = false; s.gliding = false;
                s.apexY = s.pos.y;
                s.grabbedThisStep = true;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Hanging from a vine: left / right go hand over hand along it (to its ends, or until something is in the
        /// way), jump lets go with a hop up and on the way held, down lets go and drops.
        /// </summary>
        static void StepVine(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st, float dt)
        {
            if (s.vine < 0 || s.vine >= g.VineCount || i.noVines || i.stunned) { LetGo(ref s, Vector2.zero); return; }
            var vine = g.GetVine(s.vine);
            if (vine.cut) { LetGo(ref s, Vector2.zero); return; }        // (what it was tied to blown away)
            int ix = Math.Sign(i.x);
            if (s.jumpBuffer > 0f && !i.down)
            {
                s.jumpBuffer = 0f;
                if (ix != 0) s.facing = ix;
                LetGo(ref s, new Vector2(ix * st.runSpeed * st.vineJumpSide * (i.speedMult > 0f ? i.speedMult : 1f), st.jumpVelocity * st.vineJumpFactor * JumpMult(i)));
                s.jumping = true; s.jumpedThisStep = true;
                return;
            }
            if (i.down) { s.jumpBuffer = 0f; LetGo(ref s, Vector2.zero); return; }
            float speed = st.vineSpeed * (1f + Mathf.Max(0f, i.vineReach) * 0.5f);        // (the Vine Grip goes faster)
            float x = Mathf.Clamp(s.pos.x + ix * speed * dt, vine.x0 + 0.2f, vine.x1 - 0.2f);
            var next = new Vector2(x, vine.HandY - st.vineHandGap - st.height);
            s.hitWall = false;
            if (BodyPhysics.OverlapsSolid(g, next, st.width * 0.5f, st.height)) { next = s.pos; s.hitWall = ix != 0; }
            s.vel = new Vector2((next.x - s.pos.x) / dt, 0f);
            s.pos = next;
            if (ix != 0) s.facing = ix;
            s.apexY = s.pos.y;
            s.grounded = false;
        }

        /// <summary>Off the vine with this speed (none: it drops straight down).</summary>
        static void LetGo(ref MotorState s, Vector2 vel)
        {
            s.mode = MotorMode.Normal;
            s.vel = vel;
            s.vine = -1;
            s.climbCooldown = 0.3f;
            s.grounded = false;
            s.apexY = s.pos.y;
        }

        static bool EnterClimb(ref MotorState s, TileGrid g, MotorStats st, int cx)
        {
            var p = new Vector2(cx + 0.5f, s.pos.y);
            if (BodyPhysics.OverlapsSolid(g, p, st.width * 0.5f, st.height)) return false;
            s.mode = MotorMode.Climb;
            s.climbX = cx;
            s.pos = p;
            s.vel = Vector2.zero;
            s.jumping = false; s.grounded = false; s.crouching = false;
            s.apexY = s.pos.y;
            return true;
        }

        // ------------------------------------------------------------------ honey walls (Waxhive)

        /// <summary>The row the middle of the body is in: honey there holds the body.</summary>
        static int ClingRow(in MotorState s, MotorStats st) => Mathf.FloorToInt(s.pos.y + st.height * 0.5f);

        /// <summary>In the air, pushed against a honey wall: the body sticks to it where it is, every speed gone.</summary>
        static bool TryCling(ref MotorState s, TileGrid g, MotorStats st, int dir)
        {
            float hw = st.width * 0.5f;
            float face = s.pos.x + dir * hw;
            int wx = Mathf.FloorToInt(face + dir * 0.05f);
            float surf = dir > 0 ? wx : wx + 1;
            if (Mathf.Abs(surf - face) > 0.08f) return false;
            if (!g.IsHoney(wx, ClingRow(s, st))) return false;
            s.mode = MotorMode.Cling;
            s.hangDir = dir; s.hangX = wx;
            s.pos.x = surf - dir * (hw + 0.001f);
            s.vel = Vector2.zero;
            s.facing = dir;
            s.grounded = false; s.jumping = false; s.crouching = false; s.gliding = false;
            s.apexY = s.pos.y;
            s.grabbedThisStep = true;
            return true;
        }

        /// <summary>
        /// Stuck to a honey wall: it holds still by itself; up climbs it (slowly), down slides down it, pushing away lets
        /// go, jump leaps off it away from the wall. At the top of the wall the hands take its edge (a ledge hang: up
        /// again pulls over it); where the honey ends below or above the body, so does the hold.
        /// </summary>
        static void StepCling(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st, float dt)
        {
            int dir = s.hangDir;
            float hw = st.width * 0.5f, h = st.height;
            if (i.stunned || i.noHoney || !g.IsHoney(s.hangX, ClingRow(s, st))) { LetGoWall(ref s, 0f, 0.3f); return; }
            s.facing = dir;
            if (s.jumpBuffer > 0f)
            {
                s.jumpBuffer = 0f;
                if (i.down) { LetGoWall(ref s, -dir * 1.5f, 0.3f); return; }
                float boost = 1f + Mathf.Max(0f, i.honeyClimb) * 0.25f;
                LetGoWall(ref s, -dir * st.runSpeed * st.clingJumpSide, 0.25f);
                s.vel.y = st.jumpVelocity * st.clingJumpFactor * JumpMult(i) * boost;
                s.jumping = true; s.jumpedThisStep = true;
                s.facing = -dir;
                return;
            }
            int ix = Math.Sign(i.x);
            if (ix == -dir) { LetGoWall(ref s, -dir * 2f, 0.25f); return; }
            float climb = st.climbSpeed * (i.climbMult > 0f ? i.climbMult : 1f) * (1f + Mathf.Max(0f, i.honeyClimb));
            float vy = i.up ? climb * st.clingClimbFactor : (i.down ? -climb * st.clingSlideFactor : 0f);
            s.vel = new Vector2(0f, vy);
            if (vy == 0f) return;
            float y0 = s.pos.y;
            var b = new Body { pos = s.pos, vel = s.vel, hw = hw, h = h };
            BodyPhysics.Move(g, ref b, dt, true);
            s.pos = b.pos;
            if (vy > 0f)
            {
                // the wall ends above the head: its top edge is taken as a ledge
                int head = Mathf.FloorToInt(s.pos.y + h - 0.1f);
                if (!g.IsSolid(s.hangX, head) && g.IsSolid(s.hangX, head - 1))
                {
                    var hp = new Vector2(s.pos.x, head + 0.1f - h);
                    if (!BodyPhysics.OverlapsSolid(g, hp, hw, h))
                    {
                        s.mode = MotorMode.Hang;
                        s.hangY = head - 1;
                        s.pos = hp; s.vel = Vector2.zero;
                        s.grabbedThisStep = true;
                        s.apexY = s.pos.y;
                        return;
                    }
                }
                if (b.hitCeiling || !g.IsHoney(s.hangX, ClingRow(s, st))) { s.pos.y = b.hitCeiling ? s.pos.y : y0; s.vel.y = 0f; }
            }
            else
            {
                if (b.grounded) { s.mode = MotorMode.Normal; s.grounded = true; s.vel = Vector2.zero; s.apexY = s.pos.y; s.climbCooldown = 0.2f; return; }
                if (!g.IsHoney(s.hangX, ClingRow(s, st))) LetGoWall(ref s, 0f, 0.3f);      // slid off the foot of the honey
            }
            s.apexY = s.pos.y;
        }

        static void LetGoWall(ref MotorState s, float vx, float cooldown)
        {
            s.mode = MotorMode.Normal;
            s.vel = new Vector2(vx, 0f);
            s.climbCooldown = cooldown;
            s.grounded = false;
            s.apexY = s.pos.y;
        }

        static bool TryEdgeHang(ref MotorState s, TileGrid g, MotorStats st, int dir)
        {
            float hw = st.width * 0.5f, h = st.height;
            int row = Mathf.FloorToInt(s.pos.y - 0.02f);
            int x0 = Mathf.FloorToInt(s.pos.x - hw + BodyPhysics.Eps), x1 = Mathf.FloorToInt(s.pos.x + hw - BodyPhysics.Eps);
            int c = int.MinValue;
            if (dir > 0) { for (int x = x1; x >= x0; x--) if (g.IsSolid(x, row)) { c = x; break; } }
            else { for (int x = x0; x <= x1; x++) if (g.IsSolid(x, row)) { c = x; break; } }
            if (c == int.MinValue) return false;
            int side = dir > 0 ? c + 1 : c - 1;
            if (g.IsSolid(side, row) || g.IsSolid(side, row + 1)) return false;
            float top = row + 1;
            var p = new Vector2(dir > 0 ? c + 1 + hw + 0.001f : c - hw - 0.001f, top + 0.1f - h);
            if (BodyPhysics.OverlapsSolid(g, p, hw, h)) return false;
            s.mode = MotorMode.Hang;
            s.hangDir = -dir; s.hangX = c; s.hangY = row;
            s.pos = p; s.vel = Vector2.zero;
            s.facing = -dir;
            s.grounded = false; s.crouching = false; s.jumping = false;
            s.grabbedThisStep = true;
            s.apexY = s.pos.y;
            s.hangDownHeld = true;
            return true;
        }

        static bool TryLedgeGrab(ref MotorState s, TileGrid g, MotorStats st)
        {
            float hw = st.width * 0.5f, h = st.height;
            int dir = s.facing;
            float face = s.pos.x + dir * hw;
            int wx = Mathf.FloorToInt(face + dir * 0.05f);
            float surf = dir > 0 ? wx : wx + 1;
            if (Mathf.Abs(surf - face) > 0.06f) return false;
            float head = s.pos.y + h;
            int top = Mathf.CeilToInt(head - 0.15f);
            if (top - head > st.ledgeGrabReach) return false;
            if (!g.IsSolid(wx, top - 1) || g.IsSolid(wx, top)) return false;
            int px0 = Mathf.FloorToInt(s.pos.x - hw + BodyPhysics.Eps), px1 = Mathf.FloorToInt(s.pos.x + hw - BodyPhysics.Eps);
            for (int x = px0; x <= px1; x++) if (g.IsSolid(x, top)) return false;
            var hp = new Vector2(s.pos.x, top + 0.1f - h);
            if (BodyPhysics.OverlapsSolid(g, hp, hw, h)) return false;
            s.mode = MotorMode.Hang;
            s.hangDir = dir; s.hangX = wx; s.hangY = top - 1;
            s.pos = hp; s.vel = Vector2.zero;
            s.jumping = false; s.grounded = false;
            s.grabbedThisStep = true;
            s.hangDownHeld = false;
            return true;
        }

        static void StepHang(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st)
        {
            if (i.stunned || !g.IsSolid(s.hangX, s.hangY))
            {
                s.mode = MotorMode.Normal; s.grabCooldown = 0.3f; s.apexY = s.pos.y;
                return;
            }
            s.vel = Vector2.zero;
            s.facing = s.hangDir;
            if (s.hangDownHeld && !i.down) s.hangDownHeld = false;
            if (s.jumpBuffer > 0f)
            {
                s.jumpBuffer = 0f;
                s.mode = MotorMode.Normal;
                s.apexY = s.pos.y;
                if (i.down) { s.grabCooldown = 0.3f; return; }
                s.vel.y = st.jumpVelocity * JumpMult(i);
                s.jumping = true;
                s.jumpedThisStep = true;
                s.grabCooldown = 0.2f;
                return;
            }
            if (i.down && !s.hangDownHeld)
            {
                s.mode = MotorMode.Normal; s.grabCooldown = 0.3f; s.apexY = s.pos.y;
                return;
            }
            if (i.up)
            {
                float hw = st.width * 0.5f;
                float tx = s.hangDir > 0 ? s.hangX + hw + 0.05f : s.hangX + 1 - hw - 0.05f;
                var to = new Vector2(tx, s.hangY + 1);
                if (!BodyPhysics.OverlapsSolid(g, to, hw, st.height))
                {
                    s.mode = MotorMode.PullUp;
                    s.pullFrom = s.pos; s.pullTo = to; s.pullTimer = 0f;
                }
            }
        }

        static void StepPullUp(ref MotorState s, MotorStats st, float dt)
        {
            s.pullTimer += dt;
            float t = Mathf.Clamp01(s.pullTimer / Mathf.Max(0.01f, st.pullUpTime));
            var mid = new Vector2(s.pullFrom.x, s.pullTo.y);
            s.pos = t < 0.6f ? Vector2.Lerp(s.pullFrom, mid, t / 0.6f) : Vector2.Lerp(mid, s.pullTo, (t - 0.6f) / 0.4f);
            s.vel = Vector2.zero;
            if (t >= 1f)
            {
                s.pos = s.pullTo;
                s.mode = MotorMode.Normal;
                s.grounded = true;
                s.apexY = s.pos.y;
            }
        }

        static void StepClimb(ref MotorState s, in MotorInput i, TileGrid g, MotorStats st, float dt)
        {
            float hw = st.width * 0.5f, h = st.height;
            if (i.stunned || !g.IsClimbable(s.climbX, Mathf.FloorToInt(s.pos.y + 0.3f)))
            {
                s.mode = MotorMode.Normal; s.climbCooldown = 0.3f; s.apexY = s.pos.y;
                return;
            }
            s.pos.x = s.climbX + 0.5f;
            s.vel.x = 0f;
            if (s.jumpBuffer > 0f)
            {
                s.jumpBuffer = 0f;
                s.mode = MotorMode.Normal;
                s.climbCooldown = 0.25f;
                s.apexY = s.pos.y;
                if (!i.down)
                {
                    s.vel.y = st.jumpVelocity * JumpMult(i);
                    s.jumping = true;
                    s.jumpedThisStep = true;
                }
                int ix = Math.Sign(i.x);
                s.vel.x = ix * st.runSpeed * st.ladderJumpSideFactor;
                if (ix != 0) s.facing = ix;
                return;
            }

            float climb = st.climbSpeed * (i.climbMult > 0f ? i.climbMult : 1f);
            float vy = i.up ? climb : (i.down ? -climb : 0f);
            s.vel.y = vy;
            if (vy == 0f) return;

            var b = new Body { pos = s.pos, vel = new Vector2(0f, vy), hw = hw, h = h };
            BodyPhysics.Move(g, ref b, dt, true);
            s.pos = b.pos;
            int probe = Mathf.FloorToInt(s.pos.y + 0.3f);
            if (vy > 0f)
            {
                if (b.hitCeiling) s.vel.y = 0f;
                if (!g.IsClimbable(s.climbX, probe))
                {
                    int below = probe - 1;
                    if (g.IsLadder(s.climbX, below))
                    {
                        var top = new Vector2(s.pos.x, below + 1);
                        if (!BodyPhysics.OverlapsSolid(g, top, hw, h))
                        {
                            s.pos = top; s.mode = MotorMode.Normal; s.grounded = true; s.vel = Vector2.zero; s.apexY = top.y;
                            return;
                        }
                    }
                    s.pos.y = probe - 0.3f - 0.001f;
                    s.vel.y = 0f;
                }
            }
            else
            {
                if (b.grounded)
                {
                    s.mode = MotorMode.Normal; s.grounded = true; s.vel = Vector2.zero; s.apexY = s.pos.y; s.climbCooldown = 0.15f;
                    return;
                }
                if (!g.IsClimbable(s.climbX, probe))
                {
                    s.mode = MotorMode.Normal; s.vel.y = 0f; s.apexY = s.pos.y; s.climbCooldown = 0.25f;
                }
            }
        }
    }
}

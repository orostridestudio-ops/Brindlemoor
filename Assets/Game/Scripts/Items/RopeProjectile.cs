using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Thrown rope. It flies up to maxRise tiles and hooks onto a ceiling it bumps into. With no ceiling it
    /// falls back, and on the way down it catches the first wall or ledge beside it - the highest hold below
    /// its top, never one the thrower could reach by hand (LowestHoldRow). With nothing to hold it lands and can
    /// be picked up again (not wasted). A hooked rope stays for good (a blast still tears it down).
    /// Hooked over a ledge's lip, the hook is seen going over: straight up, half over, then down on the ledge
    /// (lipSwingSprites, lipSwing seconds in all) - pictures drawn for it, never a picture turned in the game.
    /// In flight the rope is seen trailing below the hook, paid out from where it was thrown (up to its length):
    /// it grows as the hook rises and shrinks as it falls back, so a hook never flies on its own and the rope
    /// does not appear out of nothing when it catches a hold.
    /// </summary>
    public class RopeProjectile : Entity
    {
        [Header("Rope")]
        public int maxRise = 7;
        public int length = 8;
        public float riseSpeed = 16f;
        public Sprite segmentSprite;
        public Sprite topSprite;
        public Sprite bottomSprite;
        [Tooltip("Top of a rope hooked over a ledge lip beside it (drawn for a wall on the right, flipped for the left).")]
        public Sprite lipSprite;
        [Tooltip("Piton driven into a wall face beside the rope top.")]
        public Sprite pitonSprite;
        public Material material;
        [Tooltip("The hook on its way over a ledge's lip, in order (straight up, half over): drawn like lipSprite, 32x40, the same pivot pixel.")]
        public Sprite[] lipSwingSprites;
        [Tooltip("Seconds the hook takes to go over a ledge's lip and come down on it.")] public float lipSwing = 0.16f;

        /// <summary>What the hooked rope is holding on to (decides how the hook is drawn).</summary>
        public enum HoldKind { Ceiling, Lip, LipBelow, Face, Corner, None }
        public HoldKind Hold { get; private set; } = HoldKind.None;
        public int HoldSide { get; private set; } = 1;
        public int Column => column;

        enum State { Rising, Falling, Hooked }
        State state = State.Rising;
        float startY;
        int column;
        /// <summary>Falling back: the highest row not yet looked at for a hold (below LowestHoldRow it stops looking).</summary>
        int seekRow = -1;
        readonly List<Vector2Int> cells = new List<Vector2Int>();
        readonly List<SpriteRenderer> segs = new List<SpriteRenderer>();
        // going over a lip: the rope's top bent over at the end (shown last), the hook on its way over, how far it is (0..1)
        SpriteRenderer lipPiece;
        float lipT = -1f;
        // the rope trailing below the hook while it flies (segmentSprite tiled down to where it was thrown from)
        SpriteRenderer trail;
        /// <summary>Where the hook's shaft ends, below its centre (the rope hangs on from there).</summary>
        const float ShaftEnd = 0.25f;

        public const float DefaultRiseSpeed = 16f;
        public enum Rise { Rising, Hooked, NoHold }

        /// <summary>The lowest row a falling rope catches a hold in: above the head of the one who threw it
        /// (startY is their feet + 0.4) - a lower hold is one they could reach without it.</summary>
        public static int LowestHoldRow(float startY) => Mathf.FloorToInt(startY) + 2;

        /// <summary>Of rows fromRow down to toRow, the highest where a rope in this column finds a hold, or -1.</summary>
        public static int HoldBelow(TileGrid g, int column, int fromRow, int toRow)
        {
            for (int r = fromRow; r >= toRow; r--) if (HasHold(g, column, r)) return r;
            return -1;
        }

        /// <summary>
        /// One frame of a rising rope. Shared by the rope itself and by LevelValidator, so the validator
        /// predicts exactly where a thrown rope hooks.
        /// </summary>
        public static Rise RiseStep(TileGrid g, int column, ref float y, float startY, int maxRise, float speed, float dt, out int anchor)
        {
            anchor = -1;
            float ny = y + speed * dt;
            int top = Mathf.FloorToInt(ny + 0.35f);
            if (g.IsSolid(column, top))
            {
                anchor = Mathf.FloorToInt(y + 0.35f);
                while (anchor > 0 && g.IsSolid(column, anchor)) anchor--;
                return Rise.Hooked;
            }
            y = ny;
            if (ny - startY >= maxRise)
            {
                int a = Mathf.FloorToInt(y + 0.35f);
                if (HasHold(g, column, a)) { anchor = a; return Rise.Hooked; }
                return Rise.NoHold;
            }
            return Rise.Rising;
        }

        /// <summary>Classifies the hold of a rope whose top cell is (c, a); side = direction of the wall.</summary>
        public static HoldKind ClassifyHold(TileGrid g, int c, int a, out int side)
        {
            side = 1;
            if (g.IsSolid(c, a + 1)) return HoldKind.Ceiling;
            for (int s = 1; s >= -1; s -= 2) if (g.IsSolid(c + s, a) && !g.IsSolid(c + s, a + 1)) { side = s; return HoldKind.Lip; }
            for (int s = 1; s >= -1; s -= 2) if (g.IsSolid(c + s, a)) { side = s; return HoldKind.Face; }
            for (int s = 1; s >= -1; s -= 2) if (g.IsSolid(c + s, a + 1)) { side = s; return HoldKind.Corner; }
            for (int s = 1; s >= -1; s -= 2) if (g.IsSolid(c + s, a - 1) && !g.IsSolid(c + s, a)) { side = s; return HoldKind.LipBelow; }
            return HoldKind.None;
        }

        public static bool HasHold(TileGrid g, int column, int y) =>
            g.IsSolid(column, y + 1) || g.IsSolid(column - 1, y) || g.IsSolid(column + 1, y) ||
            g.IsSolid(column - 1, y + 1) || g.IsSolid(column + 1, y + 1);

        /// <summary>Anchor row of a rope thrown up from a player standing with feet at feetY in this column, or -1.</summary>
        public static int SimulateThrow(TileGrid g, int column, float feetY, int maxRise, float speed = DefaultRiseSpeed)
        {
            float start = feetY + 0.4f, y = start;
            if (g.IsSolid(column, Mathf.FloorToInt(feetY + 0.5f))) return -1;
            for (int f = 0; f < 600; f++)
            {
                var r = RiseStep(g, column, ref y, start, maxRise, speed, GameConst.Dt, out int anchor);
                if (r == Rise.Hooked) return anchor;
                if (r == Rise.NoHold) return HoldBelow(g, column, Mathf.FloorToInt(y + 0.35f) - 1, LowestHoldRow(start));      // (as it falls back)
            }
            return -1;
        }

        /// <summary>Climbable cells of a rope hooked at (column, anchor), unrolling down to the floor or its length.</summary>
        public static List<Vector2Int> ComputeCells(TileGrid g, int column, int anchorY, int length)
        {
            var list = new List<Vector2Int>();
            for (int i = 0; i < length; i++)
            {
                int y = anchorY - i;
                if (g.IsSolid(column, y)) break;
                list.Add(new Vector2Int(column, y));
                if (i > 0 && g.IsSolid(column, y - 1)) break;
            }
            return list;
        }

        public bool Hooked => state == State.Hooked;

        /// <summary>Length of rope seen trailing below the flying hook (0 once hooked or back at the thrower's hand).</summary>
        public float TrailLength => trail != null && trail.enabled ? trail.size.y : 0f;

        public override void OnSpawn()
        {
            base.OnSpawn();
            var cfg = World.config.player;
            if (cfg != null) { maxRise = cfg.ropeThrowHeight; length = cfg.ropeLength; }
            var run = RunSession.Current;
            if (run != null && run.stats.ropeBonus > 0) { maxRise += run.stats.ropeBonus; length += run.stats.ropeBonus; }      // (the Grappling Hook)
        }

        public void LaunchUp()
        {
            startY = pos.y;
            column = Mathf.FloorToInt(pos.x);
            pos.x = column + 0.5f;
            state = State.Rising;
            seekRow = -1;
            UpdateTrail();
        }

        /// <summary>DOWN + rope at a ledge: hooks onto the ledge edge and unrolls down the drop.</summary>
        public void DeployDown(int x, int y)
        {
            column = x;
            Deploy(y);
            Sfx.Play("rope_deploy", pos);
        }

        public override void Tick(float dt)
        {
            switch (state)
            {
                case State.Rising: TickRising(dt); break;
                case State.Falling: TickFalling(dt); break;
            }
            UpdateTrail();
        }

        /// <summary>The rope paid out behind the flying hook: from the end of its shaft down to the thrower's hand.</summary>
        void UpdateTrail()
        {
            bool flying = state != State.Hooked && !Dead;
            float len = flying ? Mathf.Clamp(pos.y - ShaftEnd - startY, 0f, length) : 0f;
            if (len <= 0.01f) { if (trail != null) trail.enabled = false; return; }
            if (trail == null)
            {
                if (segmentSprite == null) return;
                var go = new GameObject("trail");
                go.transform.SetParent(transform, false);
                trail = go.AddComponent<SpriteRenderer>();
                if (material != null) trail.sharedMaterial = material;
                trail.sprite = segmentSprite;
                trail.drawMode = SpriteDrawMode.Tiled;
                trail.sortingOrder = 5;
            }
            trail.enabled = true;
            trail.size = new Vector2(1f, len);
            trail.transform.localPosition = new Vector3(0f, -ShaftEnd - len * 0.5f, 0f);
        }

        void TickRising(float dt)
        {
            float y = pos.y;
            var r = RiseStep(World.Grid, column, ref y, startY, maxRise, riseSpeed, dt, out int anchor);
            pos.y = y;
            if (r == Rise.Hooked)
            {
                Deploy(anchor);
                Sfx.Play("rope_deploy", pos);
            }
            else if (r == Rise.NoHold)
            {
                // nothing to hook onto up there: it drops back, catching the highest hold it passes
                state = State.Falling;
                vel = Vector2.zero;
                seekRow = Mathf.FloorToInt(pos.y + 0.35f) - 1;
            }
        }

        void TickFalling(float dt)
        {
            StepPhysics(dt, 40f);
            if (seekRow >= 0)
            {
                // every row it went past this frame, top down: the first with a hold is where it hooks
                int now = Mathf.FloorToInt(pos.y + 0.35f), low = LowestHoldRow(startY);
                int a = HoldBelow(World.Grid, column, seekRow, Mathf.Max(now, low));
                if (a >= 0) { seekRow = -1; Deploy(a); Sfx.Play("rope_deploy", pos); return; }
                seekRow = now <= low ? -1 : now - 1;
            }
            if (grounded || pos.y < 0.5f)
            {
                Sfx.Play("error", pos, 0.5f);
                var p = World.SpawnById("ropepile", new Vector2(pos.x, pos.y)) as Pickup;
                if (p != null) { p.value = 1; p.vel = new Vector2(0f, 2f); }
                Despawn();
            }
        }

        void Deploy(int anchorY)
        {
            state = State.Hooked;
            vel = Vector2.zero;
            if (trail != null) { Destroy(trail.gameObject); trail = null; }
            var g = World.Grid;
            foreach (var c in ComputeCells(g, column, anchorY, length))
            {
                cells.Add(c);
                g.AddRope(c.x, c.y, 1);
            }
            if (cells.Count == 0) { Despawn(); return; }
            int bottom = cells[cells.Count - 1].y;
            pos = new Vector2(column + 0.5f, bottom);
            prevPos = pos;
            size = new Vector2(0.4f, cells.Count);
            if (sr != null) sr.enabled = false;
            Hold = ClassifyHold(g, column, anchorY, out int side);
            HoldSide = side;
            for (int i = 0; i < cells.Count; i++)
            {
                Sprite sp = i == cells.Count - 1 && i > 0 ? bottomSprite : segmentSprite;
                float dy = 0f;
                bool flip = false;
                if (i == 0)
                {
                    switch (Hold)
                    {
                        case HoldKind.Lip when lipSprite != null: sp = lipSprite; flip = side < 0; break;
                        case HoldKind.LipBelow when lipSprite != null: sp = lipSprite; flip = side < 0; dy = -1f; break;
                        case HoldKind.Face when pitonSprite != null:
                        case HoldKind.Corner when pitonSprite != null: sp = segmentSprite; break;
                        default: sp = topSprite; break;
                    }
                }
                var piece = AddPiece(sp, cells.Count - 1 - i + 0.5f + dy, flip);
                if (i == 0 && sp == lipSprite && lipSwing > 0f && lipSwingSprites != null && lipSwingSprites.Length > 0)
                {
                    // the hook goes over the lip first, picture by picture, before it lies bent over it
                    lipPiece = piece;
                    lipPiece.sprite = lipSwingSprites[0];
                    lipT = 0f;
                }
            }
            // the hook visibly holds on to the wall beside the rope top
            if ((Hold == HoldKind.Face || Hold == HoldKind.Corner) && pitonSprite != null)
                AddPiece(pitonSprite, cells.Count - 0.5f + (Hold == HoldKind.Corner ? 0.35f : 0f), side < 0);
            transform.position = pos;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (lipT < 0f) return;
            lipT += Time.deltaTime / lipSwing;
            if (lipPiece == null) { lipT = -1f; return; }
            int n = lipSwingSprites.Length;
            // each picture of the way over for an equal share of the time, then down on the ledge, bent over it
            if (lipT < 1f) { lipPiece.sprite = lipSwingSprites[Mathf.Min(n - 1, (int)(lipT * n))]; return; }
            lipT = -1f;
            lipPiece.sprite = lipSprite;
        }

        SpriteRenderer AddPiece(Sprite sp, float y, bool flip)
        {
            var go = new GameObject("seg");
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<SpriteRenderer>();
            if (material != null) s.sharedMaterial = material;
            s.sprite = sp;
            s.flipX = flip;
            s.sortingOrder = 5;
            go.transform.localPosition = new Vector3(0f, y, 0f);
            segs.Add(s);
            return s;
        }

        void Remove()
        {
            if (state != State.Hooked) return;
            var g = World.Grid;
            foreach (var c in cells) g.AddRope(c.x, c.y, -1);
            cells.Clear();
            state = State.Falling;
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            Fx.Debris(Center, new Color(0.7f, 0.55f, 0.3f), 6);
            Despawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }

        protected override void OnDespawn() => Remove();

        void OnDestroy()
        {
            if (state == State.Hooked && World.Instance != null && World.Instance.Grid != null) Remove();
        }
    }
}

using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Wyrmgut: the egg fly, in place of a spider. A big green-black fly that drifts about where it hangs. It never bites:
    /// with the player about it goes down to a plain floor below it, lands, lays an egg (FlyEgg) and flies back up - the
    /// egg hatches a maggot a few seconds later unless it is broken first. At most 'maxEggs' of its eggs at a time.
    /// One blow kills it.
    /// </summary>
    public class EggFly : Enemy
    {
        [Tooltip("How near the player must be before it lays (cells).")] public float noticeRange = 8f;
        [Tooltip("Seconds between one laying and the next.")] public float layEvery = 6f;
        public float flySpeed = 2.6f;
        public float layTime = 0.8f;
        public int maxEggs = 2;
        [Tooltip("How far below it looks for a floor to lay on (cells).")] public int dropReach = 7;
        [Tooltip("Wings up, wings down, landed and laying.")] public Sprite[] frames;

        enum S { Drift, Down, Lay, Up }
        S s;
        float t, stuck, lastDist = float.MaxValue;
        Vector2 home, spot;
        readonly System.Collections.Generic.List<FlyEgg> eggs = new System.Collections.Generic.List<FlyEgg>();

        public override bool Attacking => false;
        public bool Laying => s == S.Lay;
        /// <summary>Eggs it has laid so far (tests).</summary>
        public int Laid { get; private set; }

        public override void OnSpawn() { base.OnSpawn(); home = pos; s = S.Drift; t = Random.Range(1.5f, 3f); }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            t -= dt;
            eggs.RemoveAll(e => e == null || e.Dead);
            switch (s)
            {
                case S.Drift:
                {
                    float k = Time.time * 1.3f + home.x * 0.7f;
                    Vector2 want = home + new Vector2(Mathf.Sin(k) * 1.4f, Mathf.Sin(k * 2.1f) * 0.4f);
                    vel = (want - pos) * 2.5f;
                    if (t <= 0f && stunTimer <= 0f && eggs.Count < maxEggs && p != null && !p.IsDead
                        && (p.Center - Center).sqrMagnitude < noticeRange * noticeRange && FindFloor(out spot))
                    { s = S.Down; stuck = 0f; lastDist = float.MaxValue; Sfx.Play("moth_flutter", pos, 0.5f, 0.8f); }
                    else if (t <= 0f) t = 1f;
                    break;
                }
                case S.Down:
                case S.Up:
                {
                    Vector2 to = (s == S.Down ? spot : home) - pos;
                    vel = to.sqrMagnitude > 0.0001f ? to.normalized * flySpeed : Vector2.zero;
                    if (to.magnitude <= flySpeed * dt)
                    {
                        pos = s == S.Down ? spot : home; vel = Vector2.zero;
                        if (s == S.Down) { s = S.Lay; t = layTime; }
                        else { s = S.Drift; t = layEvery; }
                        break;
                    }
                    // something in the way: it gives up where it is
                    stuck = to.magnitude > lastDist - flySpeed * dt * 0.3f ? stuck + dt : 0f;
                    lastDist = to.magnitude;
                    if (stuck > 0.6f) { if (s == S.Up) home = pos; s = s == S.Down ? S.Up : S.Drift; t = layEvery; stuck = 0f; lastDist = float.MaxValue; }
                    break;
                }
                case S.Lay:
                    vel = Vector2.zero;
                    if (t > 0f) break;
                    var egg = World.SpawnById(Gut.EggId, new Vector2(pos.x, Mathf.Floor(pos.y + 0.01f))) as FlyEgg;
                    if (egg != null) { eggs.Add(egg); Laid++; }
                    Sfx.Play("egg_hatch", pos, 0.35f, 1.6f);
                    s = S.Up; stuck = 0f; lastDist = float.MaxValue;
                    break;
            }
            StepPhysics(dt, 0f);                // (never through rock)
            if (s == S.Down || s == S.Up) facing = vel.x >= 0f ? 1 : -1;
            else if (p != null) facing = p.pos.x >= pos.x ? 1 : -1;
        }

        /// <summary>A plain floor cell under it (straight down, within reach) with room to stand.</summary>
        bool FindFloor(out Vector2 at)
        {
            at = default;
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x), y = Mathf.FloorToInt(pos.y);
            for (int d = 0; d <= dropReach; d++)
            {
                int yy = y - d;
                if (g.IsSolid(x, yy)) return false;
                if (g.IsSolid(x, yy - 1) && !g.IsSpike(x, yy) && g.Get(x, yy - 1) != TileType.PowerDoor && g.IsEmpty(x, yy + 1))
                { at = new Vector2(x + 0.5f, yy); return true; }
            }
            return false;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // (its picture is drawn about its middle)
            transform.position += new Vector3(0f, size.y * 0.5f, 0f);
            if (sr == null || frames == null || frames.Length < 3) return;
            sr.sprite = s == S.Lay ? frames[2] : frames[(World.Frame / 3) % 2];
        }
    }
}

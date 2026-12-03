using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: a vine hanging from the ceiling. The grid knows where it hangs (TileGrid.AddVine, put there by
    /// the level generator), and the motor catches it there: jump at it with up held and you swing on it (PlayerMotor:
    /// MotorMode.Swing). This only draws it - hanging still with a little sway, or swung out on its root under whoever
    /// is on it - and drops it when the rock it hangs from is blown away.
    /// Spawned at its top cell (the one under the rock), param = how many cells it hangs.
    /// </summary>
    public class Vine : Entity
    {
        int index = -1;
        float length;
        float swayT;
        Vector2 root;

        public override void Configure(SpawnPoint sp)
        {
            length = Mathf.Max(1, sp.param);
            root = new Vector2(sp.cell.x + 0.5f, sp.cell.y + 1f);
            pos = new Vector2(root.x, root.y - length);
            index = World != null ? World.Grid.VineAt(sp.cell.x, sp.cell.y) : -1;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(0.4f, length);
            swayT = (root.x * 0.73f) % 6f;
        }

        /// <summary>Which vine of the grid this is (tests).</summary>
        public int Index => index;

        public override void Tick(float dt)
        {
            swayT += dt;
            // the rock it hangs from is gone: it falls
            var g = World.Grid;
            if (!g.IsSolid(Mathf.FloorToInt(root.x), Mathf.FloorToInt(root.y + 0.5f)))
            {
                g.CutVine(index);
                Fx.Debris(Center, new Color(0.35f, 0.6f, 0.25f), 8);
                Despawn();
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var p = World != null ? World.Player : null;
            float ang, len = length;
            if (p != null && !p.IsDead && p.motor.mode == MotorMode.Swing && p.motor.swingVine == index)
            {
                ang = p.motor.swingAng * Mathf.Rad2Deg;
                len = Mathf.Max(length, p.motor.swingLen + 0.4f);
            }
            else ang = Mathf.Sin(swayT * 1.3f) * 3f;
            // the picture hangs from its top (pivot at the top): set at the root, turned about it, as long as the vine
            var t = sr.transform;
            t.position = new Vector3(root.x, root.y, t.position.z);
            t.localRotation = Quaternion.Euler(0f, 0f, ang);
            t.localScale = new Vector3(1f, len, 1f);
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}

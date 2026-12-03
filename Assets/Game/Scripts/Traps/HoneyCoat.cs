using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Waxhive: the honey on a cell of wall. The grid knows the cell is coated (TileGrid.SetHoney, put there by the
    /// level generator) and the motor sticks whoever jumps against it (PlayerMotor: MotorMode.Cling); this only draws
    /// the glaze over the wax - on the faces that are open (param: 1 the left face, 2 the right) - with a slow drip
    /// now and then, and goes when the wall is blown away.
    /// </summary>
    public class HoneyCoat : Entity
    {
        [Tooltip("Pictures: glaze on the left face, on the right face, on both.")] public Sprite[] frames;
        int mask, cx, cy;
        float dripT;

        public override void Configure(SpawnPoint sp)
        {
            base.Configure(sp);
            mask = sp.param; cx = sp.cell.x; cy = sp.cell.y;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(1f, 1f);
            dripT = 1f + ((cx * 7 + cy * 13) % 50) * 0.1f;
            if (sr != null && frames != null && frames.Length >= 3)
                sr.sprite = frames[mask == 1 ? 0 : mask == 2 ? 1 : 2];
        }

        public override void Tick(float dt)
        {
            if (World.Frame % 20 == 0 && !World.Grid.IsSolid(cx, cy)) { Fx.Debris(new Vector2(cx + 0.5f, cy + 0.5f), Amber, 4); Despawn(); return; }
            dripT -= dt;
            if (dripT <= 0f)
            {
                dripT = 3f + ((cx * 5 + World.Frame) % 40) * 0.1f;
                float x = mask == 1 ? cx - 0.05f : mask == 2 ? cx + 1.05f : cx + (World.Frame % 2 == 0 ? -0.05f : 1.05f);
                Fx.Debris(new Vector2(x, cy + 0.2f), Amber, 1);
            }
        }

        public static readonly Color Amber = new Color(0.95f, 0.66f, 0.18f);
    }
}

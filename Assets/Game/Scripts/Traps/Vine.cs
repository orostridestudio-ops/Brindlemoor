using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Briarwood Canopy: a vine stretched level across a gap, tied to rock or to a stake on a ledge at each end. The
    /// grid knows where it runs (TileGrid.AddVine, put there by Canopy), and the motor catches it there: jump up at it
    /// with up held and hang from it, hand over hand along it (PlayerMotor: MotorMode.Vine). This only draws it - the
    /// vine, its stakes, a little give under whoever hangs on it - and drops it when what it is tied to is blown away.
    /// Spawned at its first cell.
    /// </summary>
    public class Vine : Entity
    {
        [Tooltip("The stake a vine is tied to on a ledge (tiled up to the vine).")] public Sprite stakeSprite;

        int index = -1;
        TileGrid.VineDef def;
        SpriteRenderer stakeL, stakeR;
        float give;

        public override void Configure(SpawnPoint sp)
        {
            index = World != null ? World.Grid.VineAt(sp.cell.x, sp.cell.y) : -1;
            if (index >= 0) def = World.Grid.GetVine(index);
            else def = new TileGrid.VineDef { row = sp.cell.y, x0 = sp.cell.x, x1 = sp.cell.x + Mathf.Max(1, sp.param), tieL = sp.cell, tieR = sp.cell };
            pos = new Vector2((def.x0 + def.x1) * 0.5f, def.row + 0.3f);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            size = new Vector2(def.x1 - def.x0, 0.4f);
            stakeL = Stake(def.tieL, def.x0 + 0.35f);
            stakeR = Stake(def.tieR, def.x1 - 0.35f);
        }

        /// <summary>A stake standing on the ledge it is tied to (none when it is tied to rock beside it).</summary>
        SpriteRenderer Stake(Vector2Int tie, float x)
        {
            if (stakeSprite == null || sr == null || tie.y >= def.row) return null;
            var go = new GameObject("Stake");
            go.transform.SetParent(transform.parent, false);        // (beside the vine, not under it: the vine itself is moved about)
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = stakeSprite; r.sharedMaterial = sr.sharedMaterial;
            r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1;
            r.drawMode = SpriteDrawMode.Tiled;
            float bottom = tie.y + 1f, top = def.HandY + 0.35f;
            r.size = new Vector2(r.sprite.bounds.size.x, top - bottom);
            go.transform.position = new Vector3(x, bottom, sr.transform.position.z + 0.01f);
            return r;
        }

        /// <summary>Which vine of the grid this is (tests).</summary>
        public int Index => index;

        public override void Tick(float dt)
        {
            // what it is tied to is gone: it falls
            var g = World.Grid;
            if (!g.IsSolid(def.tieL.x, def.tieL.y) || !g.IsSolid(def.tieR.x, def.tieR.y))
            {
                g.CutVine(index);
                Fx.Debris(Center, new Color(0.35f, 0.6f, 0.25f), 10);
                Despawn();
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var p = World != null ? World.Player : null;
            bool held = p != null && !p.IsDead && p.motor.mode == MotorMode.Vine && p.motor.vine == index;
            give = Mathf.MoveTowards(give, held ? 0.08f : 0f, Time.deltaTime * 0.8f);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(def.x1 - def.x0, sr.sprite != null ? sr.sprite.bounds.size.y : 0.5f);
            var t = sr.transform;
            t.position = new Vector3((def.x0 + def.x1) * 0.5f, def.HandY - give, t.position.z);
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        }

        protected override void OnDespawn()
        {
            if (stakeL != null) Destroy(stakeL.gameObject);
            if (stakeR != null) Destroy(stakeR.gameObject);
            base.OnDespawn();
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }
        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage) { }
    }
}

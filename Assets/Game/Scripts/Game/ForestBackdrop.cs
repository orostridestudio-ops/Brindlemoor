using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The old forest behind an open-air area (Briarwood Canopy). Lives under the camera; GameDirector enables it
    /// in open-air areas, where the camera's own colour is the sky. Each layer slides at its own parallax factor:
    /// - Trunks: tall trunks that run the whole height, tiled both ways (far ones pale in the mist, near ones dark).
    /// - Canopy: the crowns, hanging from above the top of the level (tiled sideways only).
    /// - Undergrowth: ferns and roots standing up from below the bottom of the level (tiled sideways only).
    /// - Shafts: slanting light over the whole height of the view, sliding sideways with the trunks it falls on
    ///   (a shaft held still while the trunks slide past reads as something sweeping across them).
    /// </summary>
    // (after the camera has moved this frame: a backdrop placed from where it was a frame ago judders)
    [DefaultExecutionOrder(200)]
    public class ForestBackdrop : MonoBehaviour
    {
        public enum Kind { Trunks, Canopy, Undergrowth, Shafts }

        [System.Serializable]
        public class Layer
        {
            public SpriteRenderer renderer;
            public Kind kind;
            [Tooltip("0 = fixed to the camera, 1 = fixed to the world.")] public float parallax = 0.3f;
        }

        public Camera cam;
        public Layer[] layers;
        float levelTop, levelBottom;

        /// <summary>The level's height in tiles: the canopy hangs over its top, the undergrowth stands under its floor.</summary>
        public void Setup(float levelHeight) { levelBottom = 0f; levelTop = levelHeight; }

        void LateUpdate()
        {
            if (cam == null) cam = GetComponentInParent<Camera>();
            if (cam == null || layers == null) return;
            float h = cam.orthographicSize, w = h * cam.aspect;
            var cp = cam.transform.position;
            transform.position = new Vector3(cp.x, cp.y, 0f);
            foreach (var l in layers)
            {
                var r = l?.renderer;
                if (r == null || r.sprite == null) continue;
                Vector2 tile = r.sprite.bounds.size;
                r.drawMode = SpriteDrawMode.Tiled;
                float p = l.parallax;
                float ox = Mathf.Repeat(cp.x * p, tile.x);
                float sx = (Mathf.Ceil(w * 2f / tile.x) + 2f) * tile.x;
                switch (l.kind)
                {
                    case Kind.Trunks:
                    {
                        // constant size (whole tiles) so the tiling anchor never moves; shifted by less than one tile
                        float sy = (Mathf.Ceil(h * 2f / tile.y) + 2f) * tile.y;
                        r.size = new Vector2(sx, sy);
                        float oy = Mathf.Repeat(cp.y * p, tile.y);
                        r.transform.localPosition = new Vector3(tile.x * 0.5f - ox, tile.y * 0.5f - oy, 0f);
                        break;
                    }
                    case Kind.Canopy:
                    {
                        // its lower edge a little under the top of the level, drawn nearer the view the further it is
                        r.size = new Vector2(sx, tile.y);
                        float bottom = (levelTop - 2.5f - cp.y) * p;
                        r.transform.localPosition = new Vector3(tile.x * 0.5f - ox, bottom + tile.y * 0.5f, 0f);
                        break;
                    }
                    case Kind.Undergrowth:
                    {
                        r.size = new Vector2(sx, tile.y);
                        float top = (levelBottom + 2.5f - cp.y) * p;
                        r.transform.localPosition = new Vector3(tile.x * 0.5f - ox, top - tile.y * 0.5f, 0f);
                        break;
                    }
                    default:
                    {
                        // light from above: stretched over the whole view, sliding slowly sideways
                        r.size = new Vector2(sx, tile.y);
                        r.transform.localScale = new Vector3(1f, h * 2.2f / tile.y, 1f);
                        r.transform.localPosition = new Vector3(tile.x * 0.5f - ox, 0f, 0f);
                        break;
                    }
                }
            }
        }
    }
}

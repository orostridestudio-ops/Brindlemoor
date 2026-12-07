using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Outdoor sky: a gradient that always fills the view, mountain/hill silhouettes with parallax and drifting clouds.
    /// Lives under the camera; GameDirector enables it only in outdoor areas.
    /// </summary>
    // (after the camera has moved this frame: a backdrop placed from where it was a frame ago judders)
    [DefaultExecutionOrder(200)]
    public class SkyBackdrop : MonoBehaviour
    {
        public Camera cam;
        public SpriteRenderer gradient;
        public SpriteRenderer[] layers;
        [Tooltip("0 = fixed to the camera, 1 = fixed to the world.")] public float[] parallax = { 0.1f, 0.25f };
        public float[] layerHeight = { -1.5f, -3.2f };
        [Tooltip("Sun disc: stays at a fixed spot of the view.")] public SpriteRenderer sun;
        public Vector2 sunViewPos = new Vector2(0.55f, 0.5f);
        public SpriteRenderer[] clouds;
        [Tooltip("The colour of each layer's bottom row: below the picture the layer goes on in it, down past the view - its foot is never seen cut off (a low camera, a short boss hall).")]
        public Color[] layerBase;
        SpriteRenderer[] bases;
        Color tint = Color.white;
        public float cloudSpeed = 0.35f;

        float levelMidY;

        [Tooltip("Night skies: the moon that takes the sun's place, and the stars (a picture that fills the view).")]
        public Sprite moonSprite;
        public SpriteRenderer stars;
        Sprite sunSprite;

        /// <summary>Lays a colour over the whole backdrop (white = as drawn). A dark colour makes it night: the sun
        /// gives way to the moon and the stars come out.</summary>
        public void SetTint(Color c)
        {
            bool night = c.r + c.g + c.b < 1.8f;
            if (gradient != null) gradient.color = c;
            if (sun != null)
            {
                if (sunSprite == null) sunSprite = sun.sprite;
                sun.sprite = night && moonSprite != null ? moonSprite : sunSprite;
                sun.color = night ? new Color(0.93f, 0.95f, 1f) : c;
            }
            if (stars != null) stars.gameObject.SetActive(night);
            if (layers != null) foreach (var l in layers) if (l != null) l.color = c;
            tint = c;
            if (bases != null) for (int i = 0; i < bases.Length; i++) if (bases[i] != null) bases[i].color = layerBase[i] * c;
            if (clouds != null) foreach (var l in clouds) if (l != null) l.color = c;
        }
        float[] cloudX;

        /// <summary>How far below the street of the village the middle of its level lies: the height at which the far
        /// land stands as seen from the village (low on the horizon, under an open sky).</summary>
        public const float StreetAboveMiddle = 35.5f;

        /// <summary>The far land rises and sinks with the camera about the middle of the level - or, given the ground
        /// a level is played on (the village street, an open-air boss hall), stands as it does behind the village.</summary>
        public void Setup(float levelHeight, float groundY = -1f) { levelMidY = groundY >= 0f ? groundY - StreetAboveMiddle : levelHeight * 0.5f; }

        void Start()
        {
            // under each layer: one plain sheet of its bottom colour, drawn just behind it
            if (layers != null && layerBase != null)
            {
                var px = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 1f), 4f);
                bases = new SpriteRenderer[layers.Length];
                for (int i = 0; i < layers.Length && i < layerBase.Length; i++)
                {
                    if (layers[i] == null) continue;
                    var go = new GameObject("Base");
                    go.transform.SetParent(transform, false);
                    var r = go.AddComponent<SpriteRenderer>();
                    r.sprite = px; r.sharedMaterial = layers[i].sharedMaterial; r.sortingOrder = layers[i].sortingOrder;
                    r.color = layerBase[i] * tint;
                    bases[i] = r;
                }
            }
            cloudX = new float[clouds != null ? clouds.Length : 0];
            for (int i = 0; i < cloudX.Length; i++) cloudX[i] = i * 9f + Random.value * 4f;
        }

        void LateUpdate()
        {
            if (cam == null) cam = GetComponentInParent<Camera>();
            if (cam == null) return;
            float h = cam.orthographicSize, w = h * cam.aspect;
            var cp = cam.transform.position;
            transform.position = new Vector3(cp.x, cp.y, 0f);

            if (gradient != null)
            {
                gradient.drawMode = SpriteDrawMode.Sliced;
                gradient.size = new Vector2(w * 2f + 2f, h * 2f + 2f);
                gradient.transform.localPosition = Vector3.zero;
            }

            if (stars != null) stars.transform.localPosition = Vector3.zero;
            float dy = (cp.y - levelMidY) * 0.12f;
            if (sun != null) sun.transform.localPosition = new Vector3(w * sunViewPos.x, h * sunViewPos.y - dy * 0.3f, 0f);
            for (int i = 0; layers != null && i < layers.Length; i++)
            {
                var l = layers[i];
                if (l == null || l.sprite == null) continue;
                float tileW = l.sprite.bounds.size.x;
                l.drawMode = SpriteDrawMode.Tiled;
                l.size = new Vector2(w * 2f + tileW * 2f, l.sprite.bounds.size.y);
                float p = i < parallax.Length ? parallax[i] : 0.2f;
                float off = Mathf.Repeat(cp.x * p, tileW);
                float y = (i < layerHeight.Length ? layerHeight[i] : -2f) - dy * (1f + i);
                l.transform.localPosition = new Vector3(-off, y, 0f);
                if (bases != null && i < bases.Length && bases[i] != null)
                {
                    // its top a hair inside the picture's bottom row, reaching down past the bottom of the view
                    float foot = y + l.sprite.bounds.min.y + 0.5f / 16f;
                    bases[i].transform.localPosition = new Vector3(0f, foot, 0f);
                    bases[i].transform.localScale = new Vector3(w * 2f + 4f, Mathf.Max(1f, foot + h + 2f), 1f);
                }
            }

            for (int i = 0; clouds != null && i < clouds.Length; i++)
            {
                var c = clouds[i];
                if (c == null) continue;
                cloudX[i] += cloudSpeed * (1f + i * 0.3f) * Time.deltaTime;
                float span = w * 2f + 8f;
                float x = Mathf.Repeat(cloudX[i] - cp.x * 0.05f, span) - span * 0.5f;
                c.transform.localPosition = new Vector3(x, h * (0.25f + 0.18f * (i % 3)) - dy * 0.5f, 0f);
            }
        }
    }
}

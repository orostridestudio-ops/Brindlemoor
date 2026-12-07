using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Draws the Mirrormere's world below (band B, MirrorInfo) turned over under the lake's face: a second camera looks
    /// at B where the main camera's view would reach below A's lake, into a texture; a sheet in the world, laid from the
    /// lake's line down to the bottom of the main camera's view, shows that texture upside down. The main camera sees
    /// the sheet over whatever lies under A's lake in the grid (the empty rows, B's roof), so on screen B hangs from the
    /// lake like a reflection. The second camera never sees the sheet (its own layer).
    /// </summary>
    [DefaultExecutionOrder(150)]      // (after the camera has followed: CameraFollow runs at 100)
    public class MirrorView : MonoBehaviour
    {
        public const int SheetLayer = 31;
        const int SheetOrder = 30000;

        MirrorInfo m;
        Camera main;

        /// <summary>The lake's face: a row of shimmering cells along A's lake line, over the sheet.</summary>
        SpriteRenderer[] face;
        Sprite[] faceFrames;

        public static MirrorView Make(Camera main, MirrorInfo m, int width, Sprite[] faceFrames)
        {
            var go = new GameObject("MirrorView");
            var v = go.AddComponent<MirrorView>();
            v.Init(main, m);
            v.MakeFace(width, faceFrames);
            return v;
        }

        void MakeFace(int width, Sprite[] frames)
        {
            if (frames == null || frames.Length == 0 || frames[0] == null) return;
            faceFrames = frames;
            face = new SpriteRenderer[width];
            for (int x = 0; x < width; x++)
            {
                var go = new GameObject("LakeFace");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x + 0.5f, m.aLake, 0f);       // (hung from its top edge, on the line)
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = SheetOrder + 1;
                face[x] = sr;
            }
            Shimmer();
        }

        /// <summary>Each cell of the face a frame of its own, turning slowly (so the glints drift along the lake).</summary>
        void Shimmer()
        {
            int n = faceFrames.Length, tick = Mathf.FloorToInt(Time.time * 3f);
            for (int x = 0; x < face.Length; x++) face[x].sprite = faceFrames[(x * 3 + tick + (x * 7 % 5)) % n];
        }

        void Init(Camera mainCam, MirrorInfo info)
        {
            m = info; main = mainCam; live = this;
            main.cullingMask |= (1 << SheetLayer) | (1 << GhostLayer);
            sheet = new Pane(this, main, "MirrorSheet", SheetLayer, SheetOrder);
            lensAbove = new Pane(this, main, "LensAbove", GhostLayer, SheetOrder + 5);
            lensBelow = new Pane(this, main, "LensBelow", GhostLayer, SheetOrder + 5);
        }

        public const int GhostLayer = 30;
        Pane sheet, lensAbove, lensBelow;
        static MirrorView live;

        /// <summary>The camera that draws the world below under the lake's face.</summary>
        public static bool IsSheetCamera(Camera c) => live != null && live.sheet != null && live.sheet.Cam == c;
        /// <summary>A camera of the Quicksilver Lens's faint views of the other world.</summary>
        public static bool IsLensCamera(Camera c) => live != null && ((live.lensAbove != null && live.lensAbove.Cam == c) || (live.lensBelow != null && live.lensBelow.Cam == c));
        static readonly Color LensTint = new Color(0.7f, 1f, 0.95f, 0.28f);

        /// <summary>
        /// A second camera drawing a part of the world into a texture, shown on a sheet in the main camera's view: the
        /// strip of screen [y0, y1] shows, at each height Y seen, the world at y = a - Y (turned over) or Y + a.
        /// </summary>
        sealed class Pane
        {
            readonly Camera main, cam;
            public Camera Cam => cam;
            readonly MeshRenderer mr;
            readonly Mesh mesh;
            RenderTexture rt;
            readonly Vector3[] verts = new Vector3[4];
            readonly Vector2[] uvs = new Vector2[4];

            public Pane(MirrorView owner, Camera main, string name, int layer, int order)
            {
                this.main = main;
                var cgo = new GameObject(name + "Camera");
                cgo.transform.SetParent(owner.transform, false);
                cam = cgo.AddComponent<Camera>();
                cam.CopyFrom(main);
                cam.cullingMask = main.cullingMask & ~(1 << SheetLayer) & ~(1 << GhostLayer);
                cam.depth = main.depth - 1f;
                cam.enabled = false;
                var sgo = new GameObject(name);
                sgo.layer = layer;
                sgo.transform.SetParent(owner.transform, false);
                var mf = sgo.AddComponent<MeshFilter>();
                mr = sgo.AddComponent<MeshRenderer>();
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                mr.sharedMaterial = new Material(sh);
                mr.sortingOrder = order;
                mr.enabled = false;
                mesh = new Mesh { name = name };
                mesh.MarkDynamic();
                mf.sharedMesh = mesh;
            }

            public void Hide() { mr.enabled = false; cam.enabled = false; }

            public void Show(float y0, float y1, bool turned, float a, Color tint)
            {
                if (y1 <= y0) { Hide(); return; }
                int w = Mathf.Max(16, main.pixelWidth), h = Mathf.Max(16, main.pixelHeight);
                if (rt == null || rt.width != w || rt.height != h)
                {
                    if (rt != null) { cam.targetTexture = null; rt.Release(); Object.Destroy(rt); }
                    rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "MirrorPane" };
                    cam.targetTexture = rt;
                    mr.sharedMaterial.mainTexture = rt;
                }
                mr.enabled = true; cam.enabled = true;
                mr.sharedMaterial.color = tint;
                float hh = main.orthographicSize, hw = hh * main.aspect;
                Vector3 c = main.transform.position;
                float Src(float Y) => turned ? a - Y : Y + a;
                float cy = Src(c.y);
                cam.orthographicSize = hh;
                cam.backgroundColor = tint.a < 1f ? new Color(0f, 0f, 0f, 0f) : main.backgroundColor;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.transform.position = new Vector3(c.x, cy, c.z);
                float x0 = c.x - hw, x1 = c.x + hw;
                verts[0] = new Vector3(x0, y0, 0f); verts[1] = new Vector3(x1, y0, 0f);
                verts[2] = new Vector3(x0, y1, 0f); verts[3] = new Vector3(x1, y1, 0f);
                float v0 = (Src(y0) - (cy - hh)) / (2f * hh), v1 = (Src(y1) - (cy - hh)) / (2f * hh);
                uvs[0] = new Vector2(0f, v0); uvs[1] = new Vector2(1f, v0);
                uvs[2] = new Vector2(0f, v1); uvs[3] = new Vector2(1f, v1);
                mesh.Clear();
                mesh.vertices = verts;
                mesh.uv = uvs;
                mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                mesh.RecalculateBounds();
            }

            public void Release()
            {
                if (rt != null) { rt.Release(); Object.Destroy(rt); }
                if (mesh != null) Object.Destroy(mesh);
            }
        }

        void LateUpdate()
        {
            if (m == null || main == null) return;
            if (face != null) Shimmer();
            float hh = main.orthographicSize;
            Vector3 c = main.transform.position;
            float bottom = c.y - hh, top = c.y + hh;
            // under the lake's face: B, turned over (a point seen at Y shows B at m.Turn - Y: its shore starts under the face)
            if (bottom < m.aLake) sheet.Show(bottom, Mathf.Min(m.aLake, top), true, m.Turn, Color.white);
            else sheet.Hide();
            // the Quicksilver Lens: over each world, faintly, the other at the same place
            var run = RunSession.Current;
            bool lens = run != null && run.stats.mirrorSight > 0f;
            if (lens && top > m.aLake) lensAbove.Show(Mathf.Max(bottom, m.aLake), top, false, -(m.aLake - m.bLake), LensTint);
            else lensAbove.Hide();
            if (lens && bottom < m.aLake) lensBelow.Show(bottom, Mathf.Min(m.aLake, top), true, m.Turn + (m.aLake - m.bLake), LensTint);
            else lensBelow.Hide();
        }

        void OnDestroy()
        {
            sheet?.Release(); lensAbove?.Release(); lensBelow?.Release();
            if (live == this) live = null;
        }
    }
}

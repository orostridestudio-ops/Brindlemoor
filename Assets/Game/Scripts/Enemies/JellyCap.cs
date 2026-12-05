using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sporegloom: a jellycap - a glowing mushroom cap that drifts just under the ceiling, its tendrils trailing. It is a
    /// light moving in the dark. When it drifts over the player it stops, its tendrils blaze (the tell, 0.5 s), then they
    /// lash straight down to the floor: 1 harm to whoever stands in the column. Stand aside. It rests a while, then
    /// drifts on. One blow (a jump and a stroke, or something thrown) kills it.
    /// </summary>
    public class JellyCap : Enemy
    {
        public float driftSpeed = 0.8f;
        [Tooltip("How far below it the tendrils reach (cells), stopped by the first floor.")] public float lashReach = 5f;
        [Tooltip("Half the width of the column the tendrils strike.")] public float lashHalfWidth = 0.45f;
        public float tellTime = 0.5f, lashTime = 0.3f, restTime = 1.6f;
        public Color glow = new Color(0.45f, 1f, 0.85f);
        [Tooltip("Pictures: drifting a / b, blazing (the tell), lashing (cap drawn in).")] public Sprite[] frames;
        [Tooltip("One cell of tendril, hanging from its top.")] public Sprite lashSprite;
        public Material lashMaterial;

        public enum State { Drift, Tell, Lash, Rest }
        public State Now { get; private set; }
        public int Lashes { get; private set; }
        float t, homeY, bob, reachNow;
        bool struck;
        UnityEngine.Rendering.Universal.Light2D lamp;
        SpriteRenderer lash;

        const float Top = 2f / 16f;                            // (the lash starts just inside the picture's bottom, under its tendrils)

        public override bool Attacking => false;              // its lash does the harm, not its touch

        public override void Configure(SpawnPoint sp)
        {
            HangFromCeiling(sp);
            pos.y -= 0.25f;                                       // (it floats just under the roof)
            facing = sp.dir != 0 ? sp.dir : 1;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            homeY = pos.y;
            bob = Random.value * 6f;
            lamp = LevelLighting.MakeLight(transform, "Glow", UnityEngine.Rendering.Universal.Light2D.LightType.Point, glow, 0.55f, 0.3f, 3f);
            lamp.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            // one picture tiled down the whole length (one mesh: no seams between cells)
            if (lashSprite != null)
            {
                var go = new GameObject("Lash");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, Top, 0f);
                lash = go.AddComponent<SpriteRenderer>();
                lash.sprite = lashSprite;
                lash.drawMode = SpriteDrawMode.Tiled;
                lash.tileMode = SpriteTileMode.Continuous;
                if (lashMaterial != null) lash.sharedMaterial = lashMaterial;
                if (sr != null) { lash.sortingLayerID = sr.sortingLayerID; lash.sortingOrder = sr.sortingOrder - 1; }
                lash.enabled = false;
            }
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            t -= dt;
            bob += dt;
            if (stunTimer > 0f && Now != State.Rest) { Now = State.Rest; t = restTime; }
            switch (Now)
            {
                case State.Drift:
                {
                    var g = World.Grid;
                    float nx = pos.x + facing * driftSpeed * dt;
                    int edge = Mathf.FloorToInt(nx + facing * size.x * 0.5f);
                    if (g.IsSolid(edge, Mathf.FloorToInt(pos.y + 0.1f)) || g.IsSolid(edge, Mathf.FloorToInt(pos.y + size.y - 0.05f))) facing = -facing;
                    else pos.x = nx;
                    pos.y = homeY + Mathf.Sin(bob * 2f) * 0.08f;
                    if (Below(p))
                    {
                        Now = State.Tell; t = tellTime;
                        Sfx.Play("moth_flutter", pos, 0.5f, 0.7f);
                        Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.3f), "!", glow, 0.45f);
                    }
                    break;
                }
                case State.Tell:
                    if (t <= 0f)
                    {
                        Now = State.Lash; t = lashTime; struck = false; Lashes++;
                        reachNow = ReachDown();
                        Sfx.Play("whip", pos, 0.7f, 1.4f);
                    }
                    break;
                case State.Lash:
                    if (!struck && p != null && !p.IsDead)
                    {
                        float top = pos.y, bottom = pos.y - reachNow;
                        bool inX = Mathf.Abs(p.Center.x - pos.x) < lashHalfWidth + p.size.x * 0.5f;
                        bool inY = p.pos.y < top && p.pos.y + p.size.y > bottom;
                        if (inX && inY)
                        {
                            struck = true;
                            p.TakeDamage(new DamageInfo(1, DamageType.Generic, this, new Vector2(Mathf.Sign(p.Center.x - pos.x + 0.01f) * 3f, 2f), "a jellycap's sting"));
                        }
                    }
                    if (t <= 0f) { Now = State.Rest; t = restTime; }
                    break;
                default:
                    pos.y = homeY + Mathf.Sin(bob * 2f) * 0.08f;
                    if (t <= 0f) Now = State.Drift;
                    break;
            }
        }

        /// <summary>The player stands under it, in reach of the tendrils, nothing between.</summary>
        bool Below(PlayerController p)
        {
            if (p == null || p.IsDead) return false;
            if (Mathf.Abs(p.Center.x - pos.x) > 0.6f) return false;
            float dy = pos.y - (p.pos.y + p.size.y);
            return dy > -0.2f && pos.y - p.pos.y < ReachDown() + 0.1f && World.LineClear(Center, p.Center);
        }

        /// <summary>How far the tendrils fall from it before a floor stops them.</summary>
        float ReachDown()
        {
            var g = World.Grid;
            int x = Mathf.FloorToInt(pos.x);
            for (int y = Mathf.FloorToInt(pos.y) - 1; y >= Mathf.FloorToInt(pos.y - lashReach); y--)
                if (g.IsSolid(x, y)) return Mathf.Clamp(pos.y - (y + 1), 0.3f, lashReach);       // down to the floor's top
            return lashReach;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (lamp != null)
                lamp.intensity = Dead ? 0f : Now == State.Tell ? 0.55f + 0.6f * Mathf.Abs(Mathf.Sin(Time.time * 18f)) : Now == State.Lash ? 1.3f : 0.55f;
            if (lash != null)
            {
                bool show = !Dead && Now == State.Lash && reachNow > 0f;
                lash.enabled = show;
                if (show)
                {
                    lash.size = new Vector2(lashSprite.bounds.size.x, reachNow + Top);
                    lash.color = new Color(1f, 1f, 1f, t < lashTime * 0.3f ? Mathf.Clamp01(t / (lashTime * 0.3f)) : 1f);      // fading as it draws back
                }
            }
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Now == State.Tell ? 2 : Now == State.Lash ? 3 : (int)(bob * 3f) % 2;
            sr.sprite = frames[f];
        }
    }
}

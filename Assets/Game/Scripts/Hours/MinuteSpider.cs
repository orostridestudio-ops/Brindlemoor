using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: the minute spider, in place of a spider. It hangs from the ceiling on a thread of light. With the
    /// player below it shows a "!", then drops straight down its thread (1 to whoever it lands on), waits a moment on the
    /// floor and climbs back up. One blow.
    /// </summary>
    public class MinuteSpider : Enemy
    {
        public float tellTime = 0.45f;
        public float dropSpeed = 13f;
        public float climbSpeed = 3f;
        public float waitTime = 0.8f;
        public float restTime = 1.4f;
        [Tooltip("Hanging, dropping.")] public Sprite[] frames;
        public Sprite threadSprite;

        enum S { Hang, Tell, Drop, Wait, Climb }
        S s;
        float t;
        Vector2 anchor;
        SpriteRenderer thread;

        public override bool Attacking => s == S.Drop;
        /// <summary>Where it is in its round (tests): hanging, telling, dropping, waiting, climbing.</summary>
        public string State => s.ToString();
        public override void Configure(SpawnPoint sp) { HangFromCeiling(sp); anchor = new Vector2(sp.cell.x + 0.5f, sp.cell.y + 1f); }

        public override void OnSpawn()
        {
            base.OnSpawn();
            s = S.Hang; t = 0.5f;
            if (thread == null && sr != null)
            {
                var go = new GameObject("thread"); go.transform.SetParent(transform, false);
                thread = go.AddComponent<SpriteRenderer>(); thread.sprite = threadSprite; thread.sharedMaterial = sr.sharedMaterial;
                thread.sortingLayerID = sr.sortingLayerID; thread.sortingOrder = sr.sortingOrder - 1; thread.drawMode = SpriteDrawMode.Tiled;
            }
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            t -= dt;
            switch (s)
            {
                case S.Hang:
                    vel = Vector2.zero;
                    if (t <= 0f && p != null && !p.IsDead && Mathf.Abs(p.pos.x - pos.x) < 1.2f && p.pos.y < pos.y && World.LineClear(Center, p.Center))
                    {
                        s = S.Tell; t = tellTime;
                        Fx.Text(new Vector2(Center.x, pos.y - 0.5f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                    }
                    break;
                case S.Tell:
                    if (t <= 0f) { s = S.Drop; vel = new Vector2(0f, -dropSpeed); Sfx.Play("whip", pos, 0.4f, 1.8f); }
                    break;
                case S.Drop:
                {
                    var b = StepPhysics(dt, 0f);
                    if (b.landed || grounded) { s = S.Wait; t = waitTime; vel = Vector2.zero; Fx.Dust(pos, 4); }
                    break;
                }
                case S.Wait:
                    if (t <= 0f) { s = S.Climb; }
                    break;
                case S.Climb:
                    pos.y = Mathf.MoveTowards(pos.y, anchor.y - size.y, climbSpeed * dt);
                    grounded = false;
                    if (pos.y >= anchor.y - size.y - 0.01f) { s = S.Hang; t = restTime; }
                    break;
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frames != null && frames.Length >= 2) sr.sprite = s == S.Drop || s == S.Tell ? frames[1] : frames[0];
            if (thread != null)
            {
                float top = anchor.y, bottom = pos.y + size.y;
                float len = Mathf.Max(0.05f, top - bottom);
                thread.transform.position = new Vector3(pos.x, bottom + len * 0.5f, 0f);
                thread.size = new Vector2(0.0625f, len);
            }
        }
    }
}

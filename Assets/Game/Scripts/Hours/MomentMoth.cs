using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: the moment moth, in place of a bat. It drifts where it hangs about; with the player near it
    /// shows a "!" - and the spot where the player stands then is set. It turns to light and streaks straight there (as
    /// light nothing touches it, and it touches nothing), is a moth again on the spot and sweeps its wings across it (1):
    /// off the spot by then, it misses. Then it hangs there dazed for a moment, wings down, and drifts back up slowly -
    /// the time to strike it. One blow.
    /// </summary>
    public class MomentMoth : Enemy
    {
        public float noticeRange = 5f;
        public float tellTime = 0.55f;
        [Tooltip("How fast it streaks to the spot as light (cells/s).")] public float streakSpeed = 13f;
        public float sweepTime = 0.25f;
        [Tooltip("Dazed on the spot after its sweep: the time to strike it.")] public float dazeTime = 1f;
        [Tooltip("How fast it drifts back up to where it hangs about (cells/s).")] public float backSpeed = 1.6f;
        public float restTime = 1.2f;
        [Tooltip("Wings up, level, down; the moth as light.")] public Sprite[] frames;

        enum S { Drift, Tell, Streak, Sweep, Daze, Back }
        S s;
        float t;
        Vector2 home, target;
        float stuck, lastBack = float.MaxValue;

        public override bool Attacking => s == S.Sweep;
        /// <summary>Its "!" is up: the spot is set (tests).</summary>
        public bool Telling => s == S.Tell;
        public bool Sweeping => s == S.Sweep;
        /// <summary>Flying as light (tests).</summary>
        public bool Streaking => s == S.Streak;
        /// <summary>Dazed after its sweep (tests).</summary>
        public bool Dazed => s == S.Daze;
        // as light it can't be struck
        public override bool CanBeHitByItems => s != S.Streak && base.CanBeHitByItems;
        public override bool TakeDamage(in DamageInfo d) => s != S.Streak && base.TakeDamage(d);
        public override void OnSpawn() { base.OnSpawn(); home = pos; s = S.Drift; t = Random.Range(0.5f, 1.5f); }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            var p = Player;
            t -= dt;
            switch (s)
            {
                case S.Drift:
                {
                    float k = Time.time * 0.9f + home.x;
                    Vector2 want = home + new Vector2(Mathf.Sin(k) * 1.2f, Mathf.Sin(k * 1.7f) * 0.5f);
                    vel = (want - pos) * 2f;
                    if (t <= 0f && p != null && !p.IsDead && (p.Center - Center).sqrMagnitude < noticeRange * noticeRange && World.LineClear(Center, p.Center))
                    {
                        s = S.Tell; t = tellTime; target = p.Center - new Vector2(0f, size.y * 0.5f); vel = Vector2.zero;
                        Fx.Text(new Vector2(Center.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                    }
                    break;
                }
                case S.Tell:
                    vel = Vector2.zero;
                    if (t <= 0f)
                    {
                        // it turns to light
                        Fx.Sparks(Center, new Color(1f, 0.85f, 0.5f), 6, 2f);
                        Sfx.Play("whip", pos, 0.45f, 1.7f);
                        s = S.Streak;
                    }
                    break;
                case S.Streak:
                {
                    Vector2 to = target - pos;
                    float step = streakSpeed * dt;
                    vel = to.sqrMagnitude > 0.0001f ? to.normalized * streakSpeed : Vector2.zero;
                    if (to.magnitude <= step) pos = target;
                    else
                    {
                        // (as light it still keeps out of rock: stopped by a corner, it is a moth again where it is)
                        float before = to.magnitude;
                        StepPhysics(dt, 0f);
                        if ((target - pos).magnitude < before - step * 0.3f) break;
                    }
                    // a moth again, on the spot: its wings sweep across it
                    vel = Vector2.zero;
                    Fx.Sparks(Center, new Color(1f, 0.85f, 0.5f), 8, 2.5f);
                    s = S.Sweep; t = sweepTime;
                    return;
                }
                case S.Sweep:
                    vel = Vector2.zero;
                    if (t <= 0f) { s = S.Daze; t = dazeTime; }
                    break;
                case S.Daze:
                    // wings down, sinking a little - never into the floor
                    vel = World.Grid != null && World.Grid.IsSolid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y - 0.05f)) ? Vector2.zero : new Vector2(0f, -0.25f);
                    if (t <= 0f) { s = S.Back; stuck = 0f; lastBack = float.MaxValue; }
                    break;
                case S.Back:
                {
                    Vector2 to = home - pos;
                    vel = to.sqrMagnitude > 0.0001f ? to.normalized * backSpeed : Vector2.zero;
                    if (to.magnitude <= backSpeed * dt) { pos = home; vel = Vector2.zero; s = S.Drift; t = restTime; break; }
                    // rock in the way back: it hangs about where it is from now on
                    stuck = to.magnitude > lastBack - backSpeed * dt * 0.3f ? stuck + dt : 0f;
                    lastBack = to.magnitude;
                    if (stuck > 0.6f) { home = pos; stuck = 0f; s = S.Drift; t = restTime; }
                    break;
                }
            }
            if (s != S.Streak) StepPhysics(dt, 0f);         // (never through rock)
            if (p != null && s != S.Streak) facing = p.pos.x >= pos.x ? 1 : -1;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            // (its picture is drawn about its middle: the middle of its body, not its feet)
            transform.position += new Vector3(0f, size.y * 0.5f, 0f);
            if (sr == null || frames == null || frames.Length < 3) return;
            bool light = s == S.Streak && frames.Length >= 4;
            sr.sprite = light ? frames[3]
                      : s == S.Sweep || s == S.Daze ? frames[2]
                      : s == S.Tell ? frames[0]
                      : frames[(int)(Time.time * 8f) % 4 == 3 ? 1 : (int)(Time.time * 8f) % 4 % 3];
            // as light it points the way it flies
            float a = light && vel.sqrMagnitude > 0.01f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : 0f;
            if (light) sr.flipX = false;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, a);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: the star orb. A little sphere of night that wanders a loop about its place and leaves behind it a
    /// streak of light that stands still in the air for 'trailLife' seconds: the streak hurts (1), the orb itself does not.
    /// Two blows.
    /// </summary>
    public class StarOrb : Enemy
    {
        public float loopX = 1.8f, loopY = 0.9f, loopSpeed = 0.8f;
        public float trailEvery = 0.18f;
        public string trailId = "startrail";
        [Tooltip("Two: its ring turning.")] public Sprite[] frames;

        Vector2 home;
        float clock, nextTrail;
        public override bool Attacking => false;
        public override void OnSpawn() { base.OnSpawn(); home = pos; clock = Random.Range(0f, 6f); }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            clock += dt * loopSpeed;
            Vector2 want = home + new Vector2(Mathf.Sin(clock) * loopX, Mathf.Sin(clock * 2f) * loopY);
            // (it flies, but never through rock: its loop is kept to open air where it is placed, and walls stop it)
            Vector2 to = want - pos;
            vel = to.magnitude > 4f * dt ? to.normalized * 4f : to / Mathf.Max(dt, 0.0001f);
            StepPhysics(dt, 0f);
            nextTrail -= dt;
            if (nextTrail <= 0f) { nextTrail = trailEvery; World.SpawnById(trailId, Center); }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr != null && frames != null && frames.Length >= 2) sr.sprite = frames[(int)(Time.time * 4f) % 2];
        }
    }
}

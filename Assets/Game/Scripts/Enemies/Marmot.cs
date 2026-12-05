using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Sunfall: a marmot on watch. It stands up on its ledge. Seeing the player it whistles - a long shrill note, paws at
    /// its mouth (the tell, 0.8 s) - and the nearest hawk that can see the player breaks off its circling and dives at
    /// them (Hawk.Call). Kill it before the whistle ends and no hawk comes. Too close, it bites (a short wind-up first).
    /// One blow.
    /// </summary>
    public class Marmot : Enemy
    {
        [Tooltip("How far (cells) it sees the player.")] public float sight = 8f;
        public float whistleTime = 0.8f;
        [Tooltip("Seconds before it whistles again.")] public float whistleRest = 6f;
        [Tooltip("How far (cells) from the player a hawk may be and still answer.")] public float hawkReach = 18f;
        public float biteRange = 1.1f;
        [Tooltip("Pictures: standing a / b, whistling (the tell), biting.")] public Sprite[] frames;

        public bool Whistling { get; private set; }
        public int Calls { get; private set; }
        float t, rest;

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (facing == 0) facing = 1;
            rest = Random.Range(0.3f, 1f);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            if (Dead) return;
            var p = Player;
            rest -= dt;
            if (stunTimer > 0f) Whistling = false;
            else if (Whistling)
            {
                t -= dt;
                if (t <= 0f) { Whistling = false; rest = whistleRest; CallHawk(); }
            }
            else
            {
                bool seen = p != null && !p.IsDead && SeesPlayer(sight);
                if (seen && Mathf.Abs(p.pos.x - pos.x) > 0.3f && melee == MeleePhase.None) facing = p.pos.x > pos.x ? 1 : -1;
                bool near = seen && Mathf.Abs(p.pos.x - pos.x) < biteRange && Mathf.Abs(p.pos.y - pos.y) < 0.9f;
                if (!Melee(dt, near && grounded, 0.35f, 0.16f, 0.9f) && seen && rest <= 0f && grounded)
                {
                    Whistling = true; t = whistleTime;
                    Sfx.Play("marmot_whistle", pos, 0.9f, 1f);
                    Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.6f);
                }
                if (melee == MeleePhase.Strike && !BlockedAhead(facing)) vel.x = facing * 4f;
            }
            if (grounded && melee != MeleePhase.Strike) vel.x = Mathf.MoveTowards(vel.x, 0f, 25f * dt);
            var b = StepPhysics(dt, gravity);
            CheckSpikes(b);
        }

        /// <summary>The nearest hawk that can see the player dives at them.</summary>
        void CallHawk()
        {
            var p = Player;
            if (p == null || p.IsDead) return;
            Hawk best = null;
            float bestD = hawkReach * hawkReach;
            foreach (var e in World.Entities)
            {
                if (e.Dead || !(e is Hawk h) || !h.CanAnswer) continue;
                float d = (h.Center - p.Center).sqrMagnitude;
                if (d < bestD && World.LineClear(h.Center, p.Center)) { best = h; bestD = d; }
            }
            if (best == null) return;
            Calls++;
            best.Call();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null || frames == null || frames.Length < 4) return;
            int f = Whistling ? 2 : melee == MeleePhase.Windup || melee == MeleePhase.Strike ? 3 : (int)(Time.time * 1.5f + pos.x) % 2;
            sr.sprite = frames[f];
        }
    }
}

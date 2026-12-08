using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// A moon lamp's reflection, under the lake: the lamp's shadow, and the wave of light it gives out - the way the
    /// bell snail's note goes out (its own pictures, in moonlight). With the player near it, it flickers and a faint
    /// dashed ring shows how far the wave will go (1 s, the warning); then the wave spreads out in rings: whoever is
    /// still inside loses 1. Then it rests (2.4 s). The Moonsilk Veil keeps it from harming. Mirth and Mourn's song sets
    /// every one in the hall going at once. Its lamp above broken, it goes out.
    /// </summary>
    public class MoonBeam : Entity
    {
        [Tooltip("Pictures: the lamp's shadow (as the lamp's).")] public Sprite[] frames;
        public float restTime = 2.4f, warnTime = 1f;
        [Tooltip("How far the wave reaches from the lamp's head (cells).")] public float reach = 2.4f;
        [Tooltip("How near the player comes before it starts (cells from the lamp's head).")] public float sight = 4.5f;
        public int damage = 1;
        public Material ringMaterial;
        [Tooltip("The warning: a dashed ring at the edge of its reach (the bell snail's, 6 cells across, scaled to the reach).")] public Sprite warnSprite;
        [Tooltip("The wave: a ring drawn three times growing out from the lamp (the bell snail's).")] public Sprite waveSprite;

        [Tooltip("Set by Mirth and Mourn in their hall: it never goes of itself when the player comes near - only when the white spirit sings it.")]
        [System.NonSerialized] public bool waitsForSong;

        enum Phase { Rest, Warn, Out }
        Phase phase;
        float t, waveT = 99f;
        int waves;
        SpriteRenderer warn;
        readonly SpriteRenderer[] rings = new SpriteRenderer[3];
        const float WaveLife = 0.35f, WaveGap = 0.08f;
        static readonly Color Moon = new Color(0.7f, 1f, 0.95f);

        public bool Warning => phase == Phase.Warn;
        /// <summary>The wave is spreading (a moment after it went out).</summary>
        public bool Pulsing => waveT < WaveLife + 2 * WaveGap;
        public int Waves => waves;
        public bool IsOut => phase == Phase.Out;
        /// <summary>Where the wave starts: the lamp's head.</summary>
        public Vector2 Head => new Vector2(pos.x, pos.y + size.y - 0.35f);
        public float Reach => reach;
        protected override bool CanCrossMirror => false;

        public override void Configure(SpawnPoint sp) { pos = new Vector2(sp.cell.x + 0.5f, sp.cell.y); facing = 1; }

        public override void OnSpawn()
        {
            base.OnSpawn();
            phase = Phase.Rest; t = restTime * Random.value;
            warn = MakeRing("Warn", warnSprite);
            for (int i = 0; i < rings.Length; i++) rings[i] = MakeRing("Wave", waveSprite);
        }

        /// <summary>The lamps' shadows of a lamp above (the same place in the world below).</summary>
        public static System.Collections.Generic.IEnumerable<MoonBeam> Of(MoonLamp lamp)
        {
            var w = lamp.World; var m = w != null && w.Grid != null ? w.Grid.mirror : null;
            if (m == null) yield break;
            Vector2 at = new Vector2(lamp.pos.x, lamp.pos.y - (m.aLake - m.bLake));
            foreach (var e in w.Entities)
                if (e is MoonBeam b && !b.Dead && Vector2.Distance(b.pos, at) < 0.6f) yield return b;
        }

        /// <summary>The lamp above was broken.</summary>
        public void GoOut() { phase = Phase.Out; }

        /// <summary>Going now (after its warning), wherever the player is: Mirth and Mourn's song (the white spirit, from the world
        /// above - it sings the lamps of its hall one after another).</summary>
        public void Sing() { if (phase == Phase.Rest) { phase = Phase.Warn; t = warnTime; Sfx.Play("crystal_hum", pos, 0.6f, 1.9f); } }

        public override void Tick(float dt)
        {
            waveT += dt;
            if (phase == Phase.Out) return;
            t -= dt;
            var p = World.Player;
            if (phase == Phase.Rest)
            {
                if (!waitsForSong && t <= 0f && p != null && !p.IsDead && (p.Center - Head).sqrMagnitude < sight * sight && World.LineClear(Head, p.Center))
                {
                    phase = Phase.Warn; t = warnTime;
                    Sfx.Play("crystal_hum", pos, 0.6f, 1.9f);
                }
                return;
            }
            if (t > 0f) return;
            // the wave: 1 to the player still inside the ring
            phase = Phase.Rest; t = restTime;
            waves++; waveT = 0f;
            Sfx.Play("gem", pos, 0.9f, 1.3f);
            Fx.Motes(Head, Moon, 8, reach * 0.6f, reach * 0.6f);
            if (p == null || p.IsDead || p.DashSafe || (p.Center - Head).sqrMagnitude >= reach * reach) return;
            if (RunSession.Current != null && RunSession.Current.stats.beamWard > 0f) return;      // (the Moonsilk Veil)
            p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(Mathf.Sign(p.Center.x - Head.x + 0.01f) * 3f, 3f), "a moon lamp's light"));
        }

        /// <summary>A hidden ring picture of its own, unlit, behind the lamp.</summary>
        SpriteRenderer MakeRing(string name, Sprite sprite)
        {
            if (sprite == null) return null;
            var go = new GameObject("MoonLamp" + name);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            if (ringMaterial != null) r.sharedMaterial = ringMaterial;
            if (sr != null) { r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1; }
            r.enabled = false;
            return r;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            bool flicker = phase == Phase.Warn && (t * 10f) % 2f < 1f;
            if (sr != null && frames != null && frames.Length >= 3) sr.sprite = frames[phase == Phase.Out ? 2 : flicker ? 1 : 0];
            float full = reach * 2f / 6f;                       // (the pictures are 6 cells across)
            Color c = Moon;
            if (warn != null)
            {
                bool show = phase == Phase.Warn;
                warn.enabled = show;
                if (show)
                {
                    warn.transform.position = Head;
                    warn.transform.localScale = Vector3.one * full;
                    warn.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 40f);
                    c.a = 0.4f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 14f));
                    warn.color = c;
                }
            }
            for (int i = 0; i < rings.Length; i++)
            {
                var w = rings[i];
                if (w == null) continue;
                float lt = waveT - i * WaveGap;
                bool show = lt >= 0f && lt < WaveLife;
                w.enabled = show;
                if (!show) continue;
                float k = lt / WaveLife;
                w.transform.position = Head;
                w.transform.localScale = Vector3.one * full * Mathf.Lerp(0.3f, 1f, k);
                c.a = 1f - 0.85f * k;
                w.color = c;
            }
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            if (warn != null) Destroy(warn.gameObject);
            foreach (var w in rings) if (w != null) Destroy(w.gameObject);
        }
    }
}

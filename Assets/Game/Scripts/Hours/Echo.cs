using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Stilled Hours: the echo - Brann as Brann was three seconds ago, faint and cold, walking the same way. Where the
    /// player swung three seconds ago, the echo swings now (a "!" over it first): do not stand where you struck. Touching it
    /// does nothing; a blow scatters it, and it comes back ten seconds later.
    /// </summary>
    public class Echo : Entity
    {
        public float delay = 3f;
        public float tellAhead = 0.4f;
        public int damage = 1;
        public float scatteredFor = 10f;

        struct Moment { public Vector2 pos; public bool flip; public Sprite pic; public bool swing; public int facing; public float time;
            public Sprite weapon; public bool weaponFlip; public Vector3 weaponAt, weaponScale; }
        readonly List<Moment> past = new List<Moment>();
        float clock, gone;
        bool told;
        float lastTell = -9f;
        SpriteRenderer weaponSr, body;
        /// <summary>How many "!" it has shown (tests).</summary>
        public int Tells { get; private set; }
        /// <summary>Its weapon is drawn now (tests).</summary>
        public bool WeaponShown => weaponSr != null && weaponSr.enabled;

        /// <summary>Seen (three seconds behind the player, not scattered): only then can it be struck.</summary>
        public bool Shown => clock >= delay && gone <= 0f;
        public override bool CanBeHitByItems => Shown;
        public override void OnSpawn() { base.OnSpawn(); past.Clear(); clock = 0f; gone = 0f; Tells = 0; lastTell = -9f; }

        public override void Tick(float dt)
        {
            clock += dt;
            var p = World.Player;
            if (p == null) return;
            if (body == null) { body = p.GetComponent<SpriteRenderer>(); if (body == null) body = p.GetComponentInChildren<SpriteRenderer>(); }
            var w = p.whipRenderer;
            bool wOn = w != null && w.enabled;
            past.Add(new Moment { pos = p.pos, flip = body != null && body.flipX, pic = body != null ? body.sprite : null, swing = p.Swinging, facing = p.facing, time = clock,
                                  weapon = wOn ? w.sprite : null, weaponFlip = wOn && w.flipX, weaponAt = wOn ? w.transform.localPosition : Vector3.zero, weaponScale = wOn ? w.transform.localScale : Vector3.one });
            while (past.Count > 1 && past[0].time < clock - delay - 0.5f) past.RemoveAt(0);
            gone -= dt;
            if (clock < delay || gone > 0f) return;
            var now = At(clock - delay);
            pos = now.pos;
            // the swing coming (seen a moment ahead): a "!" over it
            var soon = At(clock - delay + tellAhead);
            // (only when the player is near enough for it to matter, and not more than once in a while: a player whipping
            // away far off does not fill the echo's head with marks)
            if (soon.swing && !now.swing && !told)
            {
                told = true;
                bool near = Mathf.Abs(p.pos.x - pos.x) < 3f && Mathf.Abs(p.pos.y - pos.y) < 2f;
                if (near && clock - lastTell > 0.8f)
                {
                    lastTell = clock; Tells++;
                    Fx.Text(new Vector2(pos.x, pos.y + size.y + 0.35f), "!", new Color(1f, 0.85f, 0.3f), 0.45f);
                }
            }
            if (!now.swing) told = false;
            if (now.swing && !p.IsDead && !p.DashSafe)
            {
                var r = new Rect(now.facing > 0 ? pos.x : pos.x - 1.3f, pos.y + 0.1f, 1.3f, 0.9f);
                if (p.Bounds.Overlaps(r)) p.TakeDamage(new DamageInfo(damage, DamageType.Generic, this, new Vector2(now.facing * 4f, 4f), "your own echo"));
            }
        }

        Moment At(float time)
        {
            for (int i = past.Count - 1; i >= 0; i--) if (past[i].time <= time) return past[i];
            return past.Count > 0 ? past[0] : default;
        }

        public override bool TakeDamage(in DamageInfo d)
        {
            if (!Shown) return false;
            // (the Hourglass Charm: what is struck down stays down - scattered, it does not come back)
            if (RunSession.Current != null && RunSession.Current.stats.sandBane > 0f) { Fx.Sparks(Center, new Color(0.7f, 0.85f, 1f), 16, 3.5f); Despawn(); return true; }
            gone = scatteredFor;
            Fx.Sparks(Center, new Color(0.7f, 0.85f, 1f), 10, 3f);
            return true;
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (sr == null) return;
            var m = At(clock - delay);
            bool shown = clock >= delay && gone <= 0f;
            sr.enabled = shown;
            // its whip (or blade), as the player held it then
            if (weaponSr == null)
            {
                var go = new GameObject("EchoWeapon");
                go.transform.SetParent(transform, false);
                weaponSr = go.AddComponent<SpriteRenderer>();
                weaponSr.sortingLayerID = sr.sortingLayerID; weaponSr.sortingOrder = sr.sortingOrder + 1;
                weaponSr.sharedMaterial = sr.sharedMaterial;
            }
            weaponSr.enabled = shown && m.weapon != null;
            if (!shown) return;
            sr.sprite = m.pic; sr.flipX = m.flip;
            sr.color = new Color(0.65f, 0.82f, 1f, 0.55f);
            if (weaponSr.enabled)
            {
                weaponSr.sprite = m.weapon; weaponSr.flipX = m.weaponFlip;
                weaponSr.transform.localPosition = m.weaponAt; weaponSr.transform.localScale = m.weaponScale;
                weaponSr.color = sr.color;
            }
        }
    }
}

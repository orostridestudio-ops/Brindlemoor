using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The hammer the old signs speak of (Story): whole once its three parts are in the bag. In hand, the use
    /// button swings it: it is raised over the shoulder and brought down in front of the player, and where it
    /// lands it does three damage to whatever stands there, and breaks the rock in front - the cell before the body
    /// and the one over it
    /// (PickGear.BreakWall: what nothing breaks stays). Never used up.
    /// It is also the one thing that breaks the Sunstone: struck where it lies once its keeper has fallen (or
    /// while it is carried), the stone breaks, and the game ends as it really ends (GameDirector.BreakSunstone).
    /// </summary>
    public class HammerGear : GearBehaviour
    {
        public const int Damage = 3;
        /// <summary>How far in front of the player the blow reaches, the time from the button to the blow, and the rest before the next.</summary>
        public const float Reach = 1.7f, WindUp = 0.13f, Rest = 0.5f;

        static float readyAt;
        static readonly List<Entity> tmp = new List<Entity>();

        public override void Use(PlayerController p, FrameInput fi)
        {
            if (p == null || p.World == null || Time.time < readyAt) return;
            readyAt = Time.time + Rest;
            p.PlayThrowAnim(0.3f);
            Sfx.Play("heavy_swing", p.pos, 0.9f, 0.6f);
            var def = p.World.config != null ? p.World.config.FindGear(Story.HammerGear) : null;
            HammerSwing.Begin(p, def != null ? (def.inHand != null ? def.inHand : def.icon) : null, WindUp, Strike);
        }

        /// <summary>The hammer lands: everything in front of the player takes the blow, and the Sunstone, if it is there, breaks.</summary>
        public static void Strike(PlayerController p) => Strike(p, p != null ? p.facing : 1);

        /// <summary>The blow lands on the side the hammer was swung to (turned round during the wind-up, it still lands where it is seen).</summary>
        public static void Strike(PlayerController p, int facing)
        {
            if (p == null || p.World == null || p.IsDead) return;
            facing = facing >= 0 ? 1 : -1;
            var hit = facing > 0 ? new Rect(p.pos.x, p.pos.y - 0.1f, Reach, 1.7f) : new Rect(p.pos.x - Reach, p.pos.y - 0.1f, Reach, 1.7f);
            p.World.Query(hit, tmp);
            Treasure stone = p.held is Treasure carried && carried.isHeartstone ? carried : null;
            foreach (var e in tmp)
            {
                if (e == null || e == p || e.Dead) continue;
                if (e is Treasure t && t.isHeartstone) { stone = t; continue; }
                if (e == p.held || e is Pickup || e is Door || e is ShopItem || e is Sign) continue;
                e.OnWhipped(p, Damage, facing);
                Fx.Sparks(e.Center, new Color(1f, 0.85f, 0.5f), 6, 4f);
            }
            var front = new Vector2(p.pos.x + facing * 1.05f, p.pos.y + 0.05f);
            // the rock in front breaks: the cell before the body and the one over it
            int wx = PickGear.FrontColumn(p, facing), row = PickGear.BodyRow(p);
            PickGear.BreakWall(p.World, wx, row);
            PickGear.BreakWall(p.World, wx, row + 1);
            Fx.Dust(front, 8);
            Fx.Sparks(front, new Color(0.7f, 0.95f, 1f), 8, 5f);
            LevelLighting.Flash(front, new Color(0.7f, 0.95f, 1f), 3.2f, 1.4f, 0.22f);
            Fx.Shake(0.22f);
            Sfx.Play("crack", p.pos, 1f, 0.8f);
            var dir = GameDirector.Instance;
            if (stone != null && dir != null) dir.BreakSunstone(stone);
        }
    }

    /// <summary>
    /// A hammer or pick seen in the hand for the length of one blow: held by the end of its haft at the player's hand,
    /// raised back over the shoulder, brought down in front, and left there a moment. The blow itself (the gear's
    /// strike) falls when it lands.
    /// </summary>
    public class HammerSwing : MonoBehaviour
    {
        PlayerController p;
        float t;
        bool struck;
        int facing;
        float windUp;
        System.Action<PlayerController, int> strike;
        const float Stay = 0.16f;

        public static void Begin(PlayerController p, Sprite hammer, float windUp, System.Action<PlayerController, int> strike)
        {
            var go = new GameObject("HammerSwing");
            var sw = go.AddComponent<HammerSwing>();
            sw.p = p;
            sw.windUp = windUp; sw.strike = strike;
            sw.facing = p.facing >= 0 ? 1 : -1;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = hammer;
            var body = p.GetComponentInChildren<SpriteRenderer>();
            if (body != null) { sr.sharedMaterial = body.sharedMaterial; sr.sortingLayerID = body.sortingLayerID; sr.sortingOrder = body.sortingOrder + 2; }
            // (never scaled: its pixels are the size of the player's own - the picture itself has the long haft)
            sw.Place(0f);
        }

        /// <summary>k: 0 = raised back over the shoulder, 1 = down in front.</summary>
        void Place(float k)
        {
            if (p == null) return;
            // (the picture is drawn head up, held by the foot of its haft: turned from leaning back to lying forward)
            float angle = Mathf.Lerp(55f, -112f, k) * facing;
            transform.position = new Vector3(p.transform.position.x + facing * 0.22f, p.transform.position.y + 0.62f, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        void LateUpdate()
        {
            if (p == null || p.IsDead) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, windUp));
            Place(k * k);
            if (!struck && t >= windUp) { struck = true; strike?.Invoke(p, facing); }
            if (t >= windUp + Stay) Destroy(gameObject);
        }
    }
}

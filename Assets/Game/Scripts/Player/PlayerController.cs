using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    public interface IInteractable
    {
        /// <summary>What the screen shows while the player stands at it (see HUD.SplitPrompt); null for none.</summary>
        string GetPrompt(PlayerController p);
        void Interact(PlayerController p);
    }

    /// <summary>
    /// Somebody (or something) that offers more than one thing to do: a villager who can be talked to or whose
    /// shop can be opened. Nothing opens to choose from: the prompt at the edge of the screen lists what there
    /// is, one row each; the row with the button on it is what the interact button does, and up / down moves
    /// that row (PlayerController.Interactions). While the list is up, up and down do nothing else.
    /// </summary>
    /// <summary>
    /// Something that holds the player still for a while (restingIn) and can be asked to let go: interact or jump
    /// asks it. While it holds them it may say what the button does (the kennel: crawl out); null for nothing.
    /// </summary>
    public interface IHoldsPlayer
    {
        void LetGo(PlayerController p);
        string HeldPrompt(PlayerController p);
    }

    /// <summary>
    /// Somebody to talk to (the elder, a shopkeeper, the stranger, a ghost): reached from a step or so away
    /// (PlayerController.TalkReach), not only face to face as a thing is.
    /// </summary>
    public interface ISpeaker : IInteractable { }

    public interface IInteractChoices : IInteractable
    {
        /// <summary>What can be done, by name, the usual one first. Null (or one) when there is nothing to choose: Interact is used.</summary>
        string[] Choices(PlayerController p);
        void Choose(PlayerController p, int index);
        /// <summary>Who (or what) this is: written over the list, so the player knows whom the rows belong to.</summary>
        string ChoiceTitle { get; }
    }

    /// <summary>The explorer. Movement is delegated to PlayerMotor; this class handles actions, damage and feedback.</summary>
    public class PlayerController : Entity
    {
        public PlayerConfig cfg;
        public PlayerInputReader input;

        [Header("Animations")]
        public SpriteAnim animIdle;
        public SpriteAnim animRun;
        public SpriteAnim animJump;
        public SpriteAnim animFall;
        public SpriteAnim animCrouch;
        public SpriteAnim animCrawl;
        public SpriteAnim animClimb;
        public SpriteAnim animHang;
        [Tooltip("Hanging from a vine, hand over hand (Briarwood Canopy).")] public SpriteAnim animVine;
        public SpriteAnim animWhip;
        public SpriteAnim animThrow;
        public SpriteAnim animStunned;
        public SpriteAnim animDead;
        public SpriteAnim animLookUp;

        [Header("Blade visuals")]
        public SpriteRenderer whipRenderer;
        [Tooltip("Glider canopy shown while gliding.")] public SpriteRenderer gliderRenderer;
        [Tooltip("The Hearth Wisp flying beside the player while it is worn (a child with its own light).")] public SpriteRenderer wispRenderer;
        [Tooltip("Its flicker, in order; the last is a blink.")] public Sprite[] wispFrames;
        GlowLight wispGlow;
        [Tooltip("One bubble of the breath shown over the head under water (Drowned Grotto).")] public Sprite bubbleSprite;
        [Tooltip("A bubble that has burst: the breath that is gone.")] public Sprite bubbleEmptySprite;

        // ---- breath (Drowned Grotto): it runs out with the head under water and comes back at once above it;
        // without any, the water hurts every few seconds. A Diving Helm (stats.breathBonus) makes it last longer.
        /// <summary>Seconds of breath with nothing worn: one bubble of the five every 3 s.</summary>
        public const float BreathTime = 15f;
        /// <summary>Seconds between two hurts once the breath is gone.</summary>
        public const float DrownEvery = 1.6f;
        float breath = -1f, drownT;
        public float BreathMax => BreathTime * (1f + (Run != null ? Run.stats.breathBonus : 0f));
        /// <summary>Breath left, 0..1.</summary>
        public float Breath => breath < 0f ? 1f : Mathf.Clamp01(breath / BreathMax);
        /// <summary>The head is under water.</summary>
        public bool Underwater { get; private set; }
        /// <summary>Swimming (the motor says so).</summary>
        public bool Swimming => motor.swimming;
        /// <summary>The walk button is held: careful, slow steps (the tutorial's lesson).</summary>
        public bool WalkHeld { get; private set; }
        readonly List<SpriteRenderer> bubbles = new List<SpriteRenderer>();
        const int BubbleCount = 5;
        // Over the head, for each timed state the player is in (frozen, slowed, dizzy): its icon and a bar draining as it
        // wears off, so it is plain what it is and when it will end. (icon, back, fill) per row.
        [Tooltip("Icon of the frozen state, in front of its bar over the head.")] public Sprite frozenIcon;
        [Tooltip("Icon of the slowed state, in front of its bar over the head.")] public Sprite slowedIcon;
        [Tooltip("Icon of the dizzy state (left and right swapped), in front of its bar over the head.")] public Sprite dizzyIcon;
        [Tooltip("Icon of sinking in quicksand, in front of the bar that runs out as the sand pulls the player under.")] public Sprite sinkingIcon;
        readonly List<SpriteRenderer> effectBars = new List<SpriteRenderer>();
        static Sprite barPixel;
        float frozenMax, slowMax, confusedMax;
        const float EffectBarWidth = 1f, EffectBarHeight = 0.125f, EffectIconWidth = 0.5f, EffectGap = 0.125f, EffectRow = 0.5625f;
        /// <summary>How many state rows are over the head now, how full each bar is and its icon (tests).</summary>
        public int EffectBarsShown { get; private set; }
        public float EffectBarFill(int i) => i >= 0 && i * 3 + 2 < effectBars.Count && effectBars[i * 3 + 2].enabled ? effectBars[i * 3 + 2].transform.localScale.x / EffectBarWidth : 0f;
        /// <summary>How far the icon of row i sits from the middle of the player, sideways (tiles).</summary>
        public float EffectIconX(int i) => i >= 0 && i * 3 < effectBars.Count ? effectBars[i * 3].transform.localPosition.x : 0f;
        public Sprite EffectIcon(int i) => i >= 0 && i * 3 < effectBars.Count && effectBars[i * 3].enabled ? effectBars[i * 3].sprite : null;
        public Sprite whipBackSprite;
        public Sprite whipFrontSprite;

        [NonSerialized] public MotorState motor;
        [NonSerialized] public Item held;
        [NonSerialized] public bool godMode;
        /// <summary>What hurt the player, on which step and where (tests: cleared by them).</summary>
        [NonSerialized] public string lastHurt = "";
        /// <summary>Lying in something (Tam's hammock): it holds the player where it likes and lays them down at restAngle; no control meanwhile.</summary>
        [NonSerialized] public Entity restingIn;
        [NonSerialized] public float restAngle;
        /// <summary>While held (restingIn): on all fours, crawling (into the kennel and out).</summary>
        [NonSerialized] public bool restCrawl;
        [NonSerialized] public IFrameInputSource bot;

        public bool IsDead { get; private set; }
        public string DeathCause { get; private set; }
        public float LookOffset { get; private set; }
        public string Prompt { get; private set; }
        /// <summary>The prompt is the writing on a sign (the screen shows it as a notice, not as something to do).</summary>
        public bool PromptIsSign { get; private set; }
        /// <summary>What Enter would use now (in reach, the nearest; null = nothing): it is outlined (InReach).</summary>
        public IInteractable Focus { get; private set; }
        public float InvulnTime => invuln;
        public bool IsStunned => stunTimer > 0f;
        float heldTimer;
        /// <summary>Falling through the broken mirror (the Reflection turning its hall over): the picture tumbles - turned
        /// 'mirrorSpin' degrees, moved 'mirrorOffset' from the feet, mirrored once it is through. Visual only.</summary>
        [NonSerialized] public bool mirrorPosed, mirrorFlip;
        [NonSerialized] public float mirrorSpin;
        [NonSerialized] public Vector3 mirrorOffset;

        /// <summary>Held where they are for a moment, no stars, nothing hurt: the hall is turning over around them.</summary>
        public void HoldStill(float seconds)
        {
            heldTimer = Mathf.Max(heldTimer, seconds);
            motor.vel = Vector2.zero; vel = Vector2.zero;
        }
        /// <summary>Encased in ice (snowball without a fur coat): cannot act until it wears off.</summary>
        public bool Frozen => frozen > 0f;
        float frozen;
        /// <summary>Chilled: moving slower for a moment (a snowball on someone with cold resistance).</summary>
        public bool Slowed => slowTimer > 0f || zoneSlowTimer > 0f;
        /// <summary>Slowed only by what is underfoot or around (a web, honey, quicksand, ink): no time to count down, so no bar.</summary>
        public bool SlowedByZone => zoneSlowTimer > 0f && slowTimer <= 0f;
        /// <summary>Breathing spores: left and right are swapped (Sporegloom).</summary>
        public bool Confused => confused > 0f;
        float confused;
        /// <summary>Jump was held in the last simulation step (bounce mushrooms throw higher then).</summary>
        public bool JumpHeld { get; private set; }
        float slowTimer, slowAmount;
        // slowed while standing in something (SlowWhileIn): kept up each step it is there, gone a moment after leaving it
        float zoneSlowTimer, zoneSlowAmount;
        // sinking in quicksand (Quicksand.Tick, each step the player stands in it): how far under, 0..1 (1 = pulled
        // under), kept a moment after the last step it was told
        float sinkK, sinkHold;
        /// <summary>How far the player has sunk into quicksand (0..1); 0 when not in it.</summary>
        public float SinkDepth => sinkHold > 0f ? sinkK : 0f;
        /// <summary>The picture's drop into the sand at the deepest (tiles): the boots and a little of the legs.</summary>
        const float SinkDrop = 3f / 16f;
        /// <summary>Quicksand: the player is this far (0..1) on the way under (the bar and the picture going down follow it).</summary>
        public void SinkIn(float k)
        {
            sinkK = Mathf.Clamp01(k);
            // (held as long as the sand's slowing is: the bar stands for the snail of a slowing ground, never beside it)
            sinkHold = k > 0f ? 0.25f : 0f;
            if (k <= 0f) zoneSlowTimer = 0f;          // pulled under and thrown out: out of the sand's grip too
        }
        int tintState;      // 0 normal, 1 frozen (blue), 2 dizzy (green)
        static Color TintOf(int tint) => tint == 1 ? new Color(0.55f, 0.82f, 1f) : tint == 2 ? new Color(0.72f, 1f, 0.6f) : Color.white;
        // (a hurt flash ends in the colour of the state the player is in: frozen stays blue)
        protected override Color RestColor => TintOf(Frozen ? 1 : Confused ? 2 : 0);

        float whipTimer = -1f, whipCooldown, invuln, stunTimer, lookTimer, throwAnimTimer;

        // The dash: a short burst straight along the way the player faces (or steers), on the ground or once in
        // the air. While it lasts - and for a moment after - nothing hurts: it goes through creatures, bosses
        // and whatever they throw. Walls stop it. Each dash is paid from an energy bar (PlayerConfig.dashCost of
        // dashEnergyMax); the bar fills again by itself once the player has not dashed for a moment.
        float dashTimer, dashGrace, ghostT, dashEnergy = -1f, sinceDash = 99f;
        int dashDir = 1;
        bool airDashed;
        static readonly Color DashColor = new Color(0.6f, 0.95f, 1f);
        readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
        readonly List<float> ghostLife = new List<float>();
        const float GhostTime = 0.22f;
        public bool Dashing => dashTimer > 0f;
        /// <summary>Nothing can hurt: dashing, or just out of a dash.</summary>
        public bool DashSafe => dashTimer > 0f || dashGrace > 0f;
        /// <summary>Its blade is out: a swing going on (the Reflection dashes away from one).</summary>
        public bool Swinging => whipTimer >= 0f;
        /// <summary>What is left in the energy bar, and how much it holds.</summary>
        public float DashEnergy => dashEnergy < 0f ? cfg.dashEnergyMax : dashEnergy;
        public float DashEnergyMax => cfg.dashEnergyMax;
        /// <summary>Enough energy for another dash.</summary>
        public bool CanAffordDash => DashEnergy >= cfg.dashCost;
        /// <summary>Goes up each time the dash button was pressed without the energy for it (the bar on the screen flashes).</summary>
        public int DashRefusals { get; private set; }
        /// <summary>Dashes made so far (tests).</summary>
        public int Dashes { get; private set; }
        readonly HashSet<Entity> whipHits = new HashSet<Entity>();
        readonly List<Entity> tmp = new List<Entity>();
        static readonly Color BloodRed = new Color(0.75f, 0.1f, 0.12f);

        RunState Run => RunSession.Current;
        float HalfW => cfg.motor.width * 0.5f;

        public override bool CanBeHitByItems => !IsDead;
        public override bool TriggersTraps => !IsDead && (Mathf.Abs(vel.x) > 0.3f || Mathf.Abs(vel.y) > 0.3f);

        public override void OnSpawn()
        {
            size = new Vector2(cfg.motor.width, cfg.motor.height);
            base.OnSpawn();
            motor = MotorState.At(pos);
            facing = 1;
            if (whipRenderer != null) whipRenderer.enabled = false;
        }

        /// <summary>Behaviour of the equipped gear (null when nothing usable is equipped).</summary>
        GearBehaviour EquippedGear => Run == null || World == null || World.config.FindGear(Run.EquippedId) == null
            ? null : GearRegistry.Get(Run.EquippedId);

        public float HalfWidth => HalfW;
        /// <summary>Down on the ground: crouched or crawling.</summary>
        public bool Crouching => motor.crouching;
        /// <summary>What can be struck of the player at a height: crouched, only the low part (PlayerConfig.crouchHeight) - a jet
        /// of blood along the floor at a crouching player's head passes over it.</summary>
        public Rect StandingBounds => Crouching ? new Rect(Bounds.x, Bounds.y, Bounds.width, Mathf.Min(Bounds.height, cfg.crouchHeight)) : Bounds;
        public void PlayThrowAnim(float seconds) => throwAnimTimer = seconds;

        public Vector2 HoldPos => new Vector2(pos.x + facing * 0.35f, pos.y + 0.22f);

        public override void Tick(float dt)
        {
            if (IsDead) { TickCorpse(dt); return; }
            if (restingIn != null)
            {
                if (restingIn.Dead) { restingIn = null; restAngle = 0f; }
                else
                {
                    // what is pressed meanwhile is not kept for later (it would act the moment they are let go); interact
                    // or jump asks what holds them to let go, where it can (the telescope)
                    FrameInput held = bot != null ? bot.Next() : (input != null ? input.Consume() : default);
                    var holder = restingIn as IHoldsPlayer;
                    if ((held.interactPressed || held.jumpPressed) && holder != null) holder.LetGo(this);
                    vel = Vector2.zero; Focus = null; interactable = false;
                    Prompt = holder != null ? holder.HeldPrompt(this) : null; PromptIsSign = false;
                    return;      // (whatever holds them moves them)
                }
            }

            FrameInput fi = bot != null ? bot.Next() : (input != null ? input.Consume() : default);
            // the Mirrormere's world below is seen upside down (MirrorView): there up and down are taken as seen - up on
            // the screen is down in the simulation - so a ladder is climbed, a look or a throw goes, the way the key points
            {
                var mm = World.Grid != null ? World.Grid.mirror : null;
                if (mm != null && mm.InB(pos.y)) { bool u = fi.up; fi.up = fi.down; fi.down = u; }
            }
            // somebody is speaking (the elder, a shopkeeper, Glim's goodbye): the player stands and listens, as in most
            // games - jump, the blade or the interact button reads on, and nothing else is done with them meanwhile.
            // (Glim's words while the tutorial is played go along with the player instead - HUD.TalkFollows.)
            {
                var gdL = GameDirector.Instance;
                var hL = gdL != null ? gdL.hud : null;
                if (hL != null && hL.TalkUp && !hL.TalkFollows)
                {
                    if (fi.jumpPressed || fi.attackPressed || fi.interactPressed) hL.AdvanceTalk();
                    fi = new FrameInput();
                    Listening = true;
                }
                else Listening = false;
            }
            invuln -= dt; stunTimer -= dt; heldTimer -= dt; whipCooldown -= dt; throwAnimTimer -= dt; frozen -= dt; slowTimer -= dt; zoneSlowTimer -= dt; confused -= dt; sinkHold -= dt;
            if (confused > 0f) fi.x = -fi.x;        // dizzy from spores: left is right
            JumpHeld = fi.jumpHeld;
            bool stunned = stunTimer > 0f || heldTimer > 0f;

            dashGrace -= dt;
            if (dashEnergy < 0f) dashEnergy = cfg.dashEnergyMax;        // the bar starts full
            if (dashTimer <= 0f)
            {
                // left alone for a moment, the energy comes back
                sinceDash += dt;
                if (sinceDash >= cfg.dashRegenDelay) dashEnergy = Mathf.Min(cfg.dashEnergyMax, dashEnergy + cfg.dashRegenRate * dt);
            }
            if (motor.grounded && dashTimer <= 0f) airDashed = false;
            if (fi.dashPressed && !(fi.interactPressed && interactable) && !stunned && dashTimer <= 0f && motor.mode == MotorMode.Normal && !(airDashed && !motor.grounded))
            {
                if (dashEnergy >= cfg.dashCost) StartDash(fi.x != 0 ? Math.Sign(fi.x) : facing);
                else { DashRefusals++; Sfx.Play("error", pos, 0.6f); }
            }

            WalkHeld = fi.walk;
            var mi = new MotorInput
            {
                x = fi.x, up = fi.up, down = fi.down, jumpPressed = fi.jumpPressed, jumpHeld = fi.jumpHeld, walk = fi.walk,
                stunned = stunned,
                lavaWalk = Run != null && Run.stats.lavaGuard > 0f,       // (the Obsidian Boots)
                dash = dashTimer > 0f ? dashDir : 0, dashSpeed = cfg.dashSpeed,
                speedMult = (held != null && held.heavy ? cfg.heavyCarrySpeed : 1f) * (1f - Mathf.Max(slowTimer > 0f ? slowAmount : 0f, zoneSlowTimer > 0f ? zoneSlowAmount : 0f)),
                jumpMult = Run != null ? 1f + Run.stats.jumpBonus : 1f,
                climbMult = Run != null ? 1f + Run.stats.climbBonus : 1f,          // (the Climbing Gloves)
                grip = Mathf.Max(World.Level != null ? World.Level.grip : 1f, Run != null ? Run.stats.iceGrip : 0f),     // (snow underfoot holds: PlayerMotor, TileGrid.IsSnow)
                swimMult = Run != null ? 1f + Run.stats.swimBonus : 1f,          // (the Flippers)
                vineReach = Run != null ? Run.stats.vineReach : 0f,               // (the Vine Grip)
                honeyClimb = Run != null ? Run.stats.honeyClimb : 0f,             // (the Comb Hooks)
            };
            EquippedGear?.ModifyMotor(this, ref mi);
            if (choiceOf != null && motor.mode == MotorMode.Normal && motor.grounded) { mi.up = false; mi.down = false; }      // (they move the chosen row: Interactions)
            var prevMode = motor.mode;
            float prevVy = motor.vel.y;
            PlayerMotor.Step(ref motor, mi, World.Grid, cfg.motor, dt);
            SyncFromMotor();
            MotorEvents(prevMode);
            if (IsDead) return;
            Breathe(dt);
            if (IsDead) return;

            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                ghostT -= dt;
                if (ghostT <= 0f) { ghostT = 0.035f; SpawnGhost(); }
                if (motor.hitWall || motor.mode != MotorMode.Normal || stunned || dashTimer <= 0f) EndDash();
            }

            if (!stunned && !Dashing) HandleActions(fi);
            TickWhip(dt);
            UpdateHeld();
            if (!godMode) Contacts(fi, prevVy, DashSafe);      // (in a dash only the Reaper still touches: TakeDamage)
            Pickups();
            Interactions(fi);
            Look(fi, dt);
        }

        void SyncFromMotor()
        {
            pos = motor.pos; vel = motor.vel; grounded = motor.grounded; facing = motor.facing;
            if (motor.mirrored) prevPos = pos;       // (through the Mirrormere's lake: no streak across the gap between the worlds)
        }

        /// <summary>The breath: spent while the head is under water, back at once above it; gone, the water hurts.</summary>
        void Breathe(float dt)
        {
            var g = World.Grid;
            float max = BreathMax;
            if (breath < 0f) breath = max;
            Vector2 head = new Vector2(pos.x, pos.y + size.y * 0.85f);
            Underwater = g.InWater(head.x, head.y);
            if (motor.splashed)
            {
                Fx.Splash(new Vector2(pos.x, g.SurfaceNear(pos.x, pos.y + size.y * 0.5f)), 8);
                Sfx.Play("splash", pos, 0.8f);
            }
            if (!Underwater || godMode)
            {
                if (breath < max && !godMode && Swimming && breath < max * 0.6f && World.Frame % 20 == 0) Sfx.Play("gasp", pos, 0.5f);
                breath = Mathf.Min(max, breath + max * 1.5f * dt);
                drownT = 0f;
                return;
            }
            breath = Mathf.Max(0f, breath - dt);
            if (World.Frame % 23 == 0) Fx.Bubbles(head + new Vector2(facing * 0.2f, 0f), 1);
            if (breath > 0f) return;
            drownT -= dt;
            if (drownT > 0f) return;
            drownT = DrownEvery;
            Fx.Bubbles(head, 6);
            TakeDamage(new DamageInfo(1, DamageType.Generic, null, Vector2.zero, "drowning"));
            invuln = Mathf.Min(invuln, 0.4f);        // (no grace from the water itself: it is the same water a moment later)
        }

        /// <summary>Carried along by moving water (a whirlpool): no damage, no stun, the player can still swim against it.</summary>
        public void Drift(Vector2 dv)
        {
            if (IsDead || godMode || DashSafe) return;
            if (motor.mode != MotorMode.Normal) return;
            motor.vel += dv;
            motor.grounded = false;
            vel = motor.vel;
        }

        /// <summary>The bubbles over the head while breath is being spent: one for each fifth of it.</summary>
        void UpdateBubbles()
        {
            bool show = !IsDead && bubbleSprite != null && (Underwater || Breath < 0.999f) && Swimming;
            if (!show) { foreach (var b in bubbles) if (b != null) b.enabled = false; return; }
            while (bubbles.Count < BubbleCount)
            {
                var go = new GameObject("Breath");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                if (sr != null) { r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = 60; }
                bubbles.Add(r);
            }
            float left = Breath * BubbleCount;
            for (int i = 0; i < BubbleCount; i++)
            {
                var b = bubbles[i];
                bool full = left > i + 0.01f;
                b.sprite = full || bubbleEmptySprite == null ? bubbleSprite : bubbleEmptySprite;
                b.enabled = full || bubbleEmptySprite != null;
                // the last one going wobbles
                float wob = full && left < i + 1f ? Mathf.Sin(Time.time * 20f) * 0.04f : 0f;
                b.transform.localPosition = new Vector3((i - (BubbleCount - 1) * 0.5f) * 0.32f + wob, 1.3f + Mathf.Sin(Time.time * 3f + i) * 0.03f, 0f);
                b.color = Breath < 0.3f ? new Color(1f, 0.7f, 0.7f) : Color.white;
            }
        }

        /// <summary>Of a timed state: what is left of it, 0..1, against the longest it was set to since it began.</summary>
        static float Left(float timer, float max) => timer > 0f && max > 0f ? Mathf.Clamp01(timer / max) : 0f;

        /// <summary>The bars over the head: one for each timed state, in its colour, emptying as it wears off.</summary>
        void UpdateEffectBars()
        {
            int n = 0;
            if (!IsDead)
            {
                n = PlaceBar(n, Left(frozen, frozenMax), TintOf(1), frozenIcon);
                // slowed for a time: its bar; slowed only by what it stands in: the icon alone (it ends on stepping out)
                if (slowTimer > 0f) n = PlaceBar(n, Left(slowTimer, slowMax), new Color(0.6f, 0.85f, 1f), slowedIcon);
                else if (zoneSlowTimer > 0f && SinkDepth <= 0f) n = PlaceBar(n, 1f, Color.clear, slowedIcon, bar: false);
                // in quicksand: the time left before it pulls the player under (in place of the snail of a slowing ground)
                if (sinkHold > 0f) n = PlaceBar(n, Mathf.Max(0.001f, 1f - sinkK), new Color(0.93f, 0.78f, 0.45f), sinkingIcon);
                n = PlaceBar(n, Left(confused, confusedMax), new Color(0.55f, 1f, 0.4f), dizzyIcon);
            }
            for (int i = n * 3; i < effectBars.Count; i++) effectBars[i].enabled = false;
            EffectBarsShown = n;
        }

        int PlaceBar(int n, float left, Color c, Sprite icon, bool bar = true)
        {
            if (left <= 0f) return n;
            if (barPixel == null) barPixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
            while (effectBars.Count < n * 3 + 3)
            {
                var go = new GameObject("StateBar");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                if (sr != null) { r.sharedMaterial = sr.sharedMaterial; r.sortingLayerID = sr.sortingLayerID; }
                int part = effectBars.Count % 3;                 // 0 icon, 1 back, 2 fill
                r.sprite = part == 0 ? null : barPixel;
                r.sortingOrder = part == 1 ? 60 : 61;
                effectBars.Add(r);
            }
            // above the head (above the breath bubbles when they are up), one row over the other: the icon, then its bar
            bool bubblesUp = bubbles.Count > 0 && bubbles[0] != null && bubbles[0].enabled;
            float y = (bubblesUp ? 1.6875f : 1.375f) + n * EffectRow;
            float x0 = -(EffectIconWidth + EffectGap + EffectBarWidth) * 0.5f, x = x0 + EffectIconWidth + EffectGap;
            var ic = effectBars[n * 3]; var back = effectBars[n * 3 + 1]; var fill = effectBars[n * 3 + 2];
            ic.sprite = icon;
            ic.enabled = icon != null;
            // (its pixels on the same grid as the player's: an odd-sized icon is not put half a pixel off)
            Vector2 isz = icon != null ? icon.rect.size / icon.pixelsPerUnit : Vector2.zero;
            float icx = bar ? x0 + EffectIconWidth * 0.5f : 0f;           // with no bar beside it (slowed by where one stands) it sits in the middle
            ic.transform.localPosition = new Vector3(Mathf.Round((icx - isz.x * 0.5f) * 16f) / 16f + isz.x * 0.5f,
                                                     Mathf.Round((y - isz.y * 0.5f) * 16f) / 16f + isz.y * 0.5f, 0f);
            back.enabled = fill.enabled = bar;
            if (!bar) return n + 1;
            back.color = new Color(0f, 0f, 0f, 0.6f);
            back.transform.localPosition = new Vector3(x - 0.0625f, y, 0f);
            back.transform.localScale = new Vector3(EffectBarWidth + 0.125f, EffectBarHeight + 0.125f, 1f);
            // the last moments: it blinks, about to end
            fill.color = left < 0.2f && Mathf.Repeat(Time.time * 6f, 1f) < 0.4f ? Color.white : c;
            fill.transform.localPosition = new Vector3(x, y, 0f);
            fill.transform.localScale = new Vector3(EffectBarWidth * left, EffectBarHeight, 1f);
            return n + 1;
        }

        void MotorEvents(MotorMode prevMode)
        {
            if (motor.jumpedThisStep) { Sfx.Play("jump", pos); Fx.Dust(pos, 3); squash = new Vector2(0.82f, 1.2f); }
            if (grounded && Mathf.Abs(vel.x) > 4f && !motor.crouching)
            {
                runDustTimer -= GameConst.Dt;
                if (runDustTimer <= 0f) { runDustTimer = 0.2f; Fx.Dust(pos - new Vector2(facing * 0.2f, 0f), 1); }
            }
            // footsteps: quicker when running; the first one comes soon after setting off
            if (grounded && !motor.swimming && motor.mode == MotorMode.Normal && Mathf.Abs(vel.x) > 1.5f)
            {
                stepTimer -= GameConst.Dt;
                if (stepTimer <= 0f) { stepTimer = Mathf.Abs(vel.x) > 4f ? 0.27f : 0.36f; Sfx.Play("step", pos, 0.55f); }
            }
            else stepTimer = 0.08f;
            // on a ladder or a rope: the grip, then a creak for each rung while moving along it
            if (motor.mode == MotorMode.Climb)
            {
                if (prevMode != MotorMode.Climb) { Sfx.Play("ladder_grab", pos); climbStepTimer = 0.25f; }
                else if (Mathf.Abs(motor.vel.y) > 0.5f) { climbStepTimer -= GameConst.Dt; if (climbStepTimer <= 0f) { climbStepTimer = 0.28f; Sfx.Play("ladder_step", pos, 0.6f); } }
            }
            // a honey wall: a squelch as it takes hold
            if (motor.mode == MotorMode.Cling && prevMode != MotorMode.Cling) Sfx.Play("honey_stick", pos, 0.7f);
            // water: a stroke, and coming up out of it
            if (motor.stroked) Sfx.Play("swim_stroke", pos, 0.7f);
            bool wetNow = World.Grid.InWater(pos.x, pos.y + 0.2f);
            if (wasWet && !wetNow && vel.y > 0f) Sfx.Play("water_exit", pos, 0.6f);
            wasWet = wetNow;
            // the glider catching the air
            if (motor.gliding && !wasGliding) Sfx.Play("glider_open", pos, 0.7f);
            wasGliding = motor.gliding;
            if (motor.landed)
            {
                float hard = Mathf.Clamp01(-motor.landImpact / 16f);
                squash = new Vector2(1f + 0.3f * hard, 1f - 0.28f * hard);
                Fx.Dust(pos, motor.landImpact < -10f ? 6 : 2);
                if (motor.landImpact < -7f) Sfx.Play("land", pos, Mathf.Clamp01(-motor.landImpact / 18f));
                // Landing on a creature's head breaks the fall: the stomp (Contacts, right after this) takes the hit instead.
                // (a snowdrift takes any fall softly)
                if (motor.fallDistance >= cfg.fallDamageHeight + (Run != null ? Run.stats.fallBonus : 0f) && !godMode && !StompTargetBelow() && !Snowdrift.At(motor.pos))      // (Soft-Sole Boots: fallBonus)
                {
                    TakeDamage(new DamageInfo(cfg.fallDamage, DamageType.Fall, null, Vector2.zero, "a long fall"));
                    stunTimer = Mathf.Max(stunTimer, cfg.fallStunTime);
                    Fx.Shake(0.4f);
                }
            }
            if (motor.grabbedThisStep) Sfx.Play("grab", pos);
            if (motor.mode == MotorMode.PullUp && prevMode != MotorMode.PullUp) Sfx.Play("climb", pos);
            if (motor.hitSpikes && !godMode)
            {
                // Spikes wound instead of killing outright: lose spikeDamage health and get thrown back up and
                // away, with the usual moment of invulnerability to get clear.
                // All spikes, everywhere: the thorn chasms under a glider's crossing used to kill outright, with
                // nothing to tell them from the others. Now they are spikes like any - whoever would rather pay
                // in hearts and walk may.
                int away = motor.vel.x > 0.5f ? -1 : motor.vel.x < -0.5f ? 1 : -facing;
                TakeDamage(new DamageInfo(Mathf.Max(1, cfg.spikeDamage), DamageType.Spikes, null,
                    new Vector2(away * 3f, cfg.spikeBounce), "spikes"));
            }
            if (motor.hitLava) Burn();
        }

        // ------------------------------------------------------------------ dash

        void StartDash(int dir)
        {
            dashDir = dir != 0 ? dir : 1;
            dashTimer = cfg.dashTime;
            dashEnergy = Mathf.Max(0f, dashEnergy - cfg.dashCost);
            sinceDash = 0f;
            if (!motor.grounded) airDashed = true;
            whipTimer = -1f;
            ghostT = 0f;
            Dashes++;
            squash = new Vector2(1.35f, 0.72f);
            Fx.Dust(pos, 4);
            Sfx.Play("dash", pos, 0.8f, 1.7f);
        }

        void EndDash()
        {
            dashTimer = 0f;
            dashGrace = cfg.dashGrace;
            sinceDash = 0f;
            // it does not coast on at dash speed
            float run = cfg.motor.runSpeed;
            motor.vel.x = Mathf.Clamp(motor.vel.x, -run, run);
            vel = motor.vel;
        }

        /// <summary>A fading picture of the player left behind in the dash.</summary>
        void SpawnGhost()
        {
            if (sr == null || sr.sprite == null) return;
            int slot = -1;
            for (int i = 0; i < ghosts.Count; i++) if (ghosts[i] != null && ghostLife[i] <= 0f) { slot = i; break; }
            if (slot < 0)
            {
                if (ghosts.Count >= 8) return;
                var go = new GameObject("DashGhost");
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = sr.sharedMaterial;
                r.sortingLayerID = sr.sortingLayerID; r.sortingOrder = sr.sortingOrder - 1;
                ghosts.Add(r); ghostLife.Add(0f);
                slot = ghosts.Count - 1;
            }
            var g = ghosts[slot];
            g.sprite = sr.sprite; g.flipX = sr.flipX;
            g.transform.position = sr.transform.position;
            g.transform.localScale = sr.transform.lossyScale;
            g.color = new Color(DashColor.r, DashColor.g, DashColor.b, 0.6f);
            g.enabled = true;
            ghostLife[slot] = GhostTime;
        }

        protected override void OnDespawn()
        {
            base.OnDespawn();
            foreach (var g in ghosts) if (g != null) Destroy(g.gameObject);
            ghosts.Clear(); ghostLife.Clear();
        }

        // ------------------------------------------------------------------ actions

        void HandleActions(FrameInput fi)
        {
            // at home in the village nobody draws a blade or lights a fuse
            var session = RunSession.Current;
            if (session != null && session.inVillage) return;
            if (fi.attackPressed)
            {
                if (held != null)
                {
                    if (fi.down && grounded) PlaceHeld(); else ThrowHeld(fi.up);
                }
                else if (fi.down && grounded && TryPickup()) { }
                else if (whipCooldown <= 0f && motor.mode == MotorMode.Normal) StartWhip();
            }
            if (fi.usePressed) UseGear(fi);
            EquippedGear?.Hold(this, fi);
        }

        bool TryPickup()
        {
            var r = Bounds; r.xMin -= 0.3f; r.xMax += 0.3f; r.yMax += 0.1f;
            World.Query(r, tmp, e => e is Item it && it.CanPickUp);
            Item best = null; float bd = float.MaxValue;
            foreach (var e in tmp)
            {
                float d = Mathf.Abs(e.pos.x - HoldPos.x);
                if (d < bd) { bd = d; best = (Item)e; }
            }
            if (best == null) return false;
            held = best;
            best.OnPickedUp(this);
            Sfx.Play("pickup", pos);
            return true;
        }

        void ThrowHeld(bool up)
        {
            var it = held; held = null;
            it.pos = HoldPos;
            Vector2 v = up ? new Vector2(facing * cfg.throwUpVelocity.x, cfg.throwUpVelocity.y)
                           : new Vector2(facing * cfg.throwVelocity.x, cfg.throwVelocity.y);
            if (it.heavy) v *= 0.6f;
            v.x += vel.x * 0.4f;
            it.Throw(this, v);
            throwAnimTimer = 0.2f;
            Sfx.Play("throw", pos);
        }

        void PlaceHeld()
        {
            var it = held; held = null;
            it.pos = new Vector2(pos.x + facing * 0.3f, pos.y + 0.05f);
            it.Place(new Vector2(facing * 0.5f, 0f));
        }

        public void DropHeld()
        {
            if (held == null) return;
            var it = held; held = null;
            it.pos = HoldPos;
            it.Place(new Vector2(facing * 1.5f, 2f));
        }

        void StartWhip()
        {
            whipTimer = 0f;
            whipHits.Clear();
            whipCooldown = cfg.whipDuration + cfg.whipCooldown;
            Sfx.Play("whip", pos);
        }

        void TickWhip(float dt)
        {
            if (whipTimer < 0f) return;
            whipTimer += dt;
            if (whipTimer > cfg.whipDuration) { whipTimer = -1f; return; }
            Rect hit;
            if (whipTimer < cfg.whipBackEnd)
                hit = new Rect(pos.x - facing * 0.55f - 0.4f, pos.y + 0.5f, 0.8f, 0.8f);
            else if (whipTimer < cfg.whipFrontEnd)
            {
                float range = cfg.whipFrontSize.x + (Run != null ? Run.stats.whipRangeBonus : 0f);
                float x0 = facing > 0 ? pos.x + HalfW - 0.1f : pos.x - HalfW + 0.1f - range;
                hit = new Rect(x0, pos.y + 0.45f - cfg.whipFrontSize.y * 0.5f, range, cfg.whipFrontSize.y);
            }
            else return;

            World.Query(hit, tmp);
            int dmg = cfg.whipDamage + (Run != null ? Run.stats.whipDamageBonus : 0);
            foreach (var e in tmp)
            {
                if (e == this || e == held || whipHits.Contains(e)) continue;
                if (e is Pickup || e is Door || e is ShopItem || e is Sign) continue;
                whipHits.Add(e);
                e.OnWhipped(this, dmg, facing);
                Fx.Sparks(e.Center, new Color(1f, 0.9f, 0.6f), 3, 3f);
            }
        }

        /// <summary>The "Use gear" button: uses whatever is equipped in the gear wheel (see GearBehaviour).</summary>
        void UseGear(FrameInput fi)
        {
            if (Run == null) return;
            var gear = EquippedGear;
            if (gear == null) { Sfx.Play("error", pos); return; }
            gear.Use(this, fi);
        }

        void UpdateHeld()
        {
            if (held == null) return;
            if (held.Dead || held.holder != this) { held = null; return; }
            held.pos = HoldPos;
            held.vel = vel;
            held.facing = facing;
        }

        // ------------------------------------------------------------------ contacts

        /// <summary>A stompable enemy right under the feet (so a long fall ends on it, not on the ground).</summary>
        bool StompTargetBelow()
        {
            var r = Bounds;
            r.xMin += 0.06f; r.xMax -= 0.06f; r.yMin -= 0.25f;
            World.Query(r, tmp, e => e.IsEnemy && e.IsStompable && !e.Dead);
            foreach (var e in tmp)
                if (prevPos.y >= e.pos.y + e.size.y * 0.45f) return true;
            return false;
        }

        void Contacts(FrameInput fi, float prevVy, bool dashSafe)
        {
            var me = Bounds;
            me.xMin += 0.06f; me.xMax -= 0.06f;
            World.Query(me, tmp, e => e.IsEnemy);
            foreach (var e in tmp)
            {
                if (e.Dead || IsDead) continue;
                var en = (Enemy)e;
                if (dashSafe && en.ContactType != DamageType.Wraith) continue;      // a dash goes through all but the Reaper
                bool falling = vel.y < 0f || prevVy < 0f;
                bool above = prevPos.y >= e.pos.y + e.size.y * 0.45f;
                if (en.IsStompable && falling && above && motor.mode == MotorMode.Normal)
                {
                    if (en.CounterStomp(this)) continue;      // it punished the stomp: no damage to it, no bounce
                    en.TakeDamage(new DamageInfo(1 + (Run != null ? Run.stats.stompBonus : 0), DamageType.Stomp, this, new Vector2(0f, -2f), "a stomp"));      // (Hobnail Boots: stompBonus)
                    motor.vel.y = fi.jumpHeld ? cfg.stompBounceHeld : cfg.stompBounce;
                    motor.jumping = fi.jumpHeld;
                    motor.grounded = false;
                    motor.apexY = motor.pos.y;      // the fall ended here: the bounce starts a new one
                    vel = motor.vel;
                    Sfx.Play("stomp", pos);
                    Fx.Dust(pos, 3);
                    continue;
                }
                if (en.ContactDamage > 0)
                {
                    int dir = pos.x < e.pos.x ? -1 : 1;
                    TakeDamage(new DamageInfo(en.ContactDamage, en.ContactType, e,
                        new Vector2(dir * cfg.hurtKnockback.x * en.knockbackScale, cfg.hurtKnockback.y), e.displayName));
                }
            }
        }

        void Pickups()
        {
            World.Query(Bounds, tmp, e => e is Pickup);
            foreach (var e in tmp) ((Pickup)e).Collect(this);
        }

        // Something within reach answers the interact button. On a pad that button is also the dash, so while
        // this is set the press goes to the thing and not to a dash.
        bool interactable;
        // which row of what somebody offers is chosen (IInteractChoices), and who that is
        IInteractable choiceOf;
        int choiceIndex;
        bool choiceUpWas, choiceDownWas;
        // everything in reach this frame (with how it ranks), and the rows of the list when there are several
        readonly List<(IInteractable it, int rank, float dist)> cands = new List<(IInteractable, int, float)>();
        readonly List<(IInteractable who, int choice, string label)> rowsOf = new List<(IInteractable, int, string)>();
        string rowsKey;
        /// <summary>Somebody's words are up: the player stands still and the buttons read on (tests).</summary>
        public bool Listening { get; private set; }
        /// <summary>How far to either side somebody can be spoken to from (tiles past touching them).</summary>
        public const float TalkReach = 1.75f;
        /// <summary>How many rows the list in reach has (0 or 1: no list).</summary>
        public int ChoiceRows => rowsOf.Count;
        /// <summary>What the interact button will do with whoever is in reach, by its row in their list (0 when there is no list).</summary>
        public int ChoiceIndex => choiceIndex;
        /// <summary>Where the words of every row begin: the up / down mark and the button's picture sit before the chosen row's.</summary>
        const int ChoiceTextAt = 112;

        /// <summary>Somebody to talk to (or who offers a choice of things), rather than a thing that is touched.</summary>
        static bool IsPerson(IInteractable it) => it is ISpeaker || it is IInteractChoices;

        void Interactions(FrameInput fi)
        {
            Prompt = null;
            PromptIsSign = false;
            interactable = false;
            // a companion is speaking (the tutorial's spirit): the button reads on, wherever the player stands
            {
                var gd = GameDirector.Instance;
                var h = gd != null ? gd.hud : null;
                if (h != null && h.TalkFollows && !h.TalkLocked && fi.interactPressed && !IsStunned) { h.AdvanceTalk(); interactable = true; return; }
            }
            var r = Bounds;
            // a thing is reached by touching it; somebody to talk to from a step or so away
            var wide = new Rect(r.x - TalkReach, r.y, r.width + TalkReach * 2f, r.height);
            World.Query(wide, tmp, e => e is IInteractable && (e is ISpeaker || e.Bounds.Overlaps(r)));
            // Everything in reach that answers the button, people first: somebody a quest wants spoken to, then whoever
            // has things to offer (the elder, a shopkeeper), then the rest, nearest first - a banner on the wall
            // last. One of them: its own prompt, as always. Several: one list of rows (each person's own
            // choices among them), the first chosen; up / down picks another, the button does the chosen one.
            cands.Clear();
            foreach (var e in tmp)
            {
                var it = (IInteractable)e;
                if (it.GetPrompt(this) == null) continue;   // nothing to do with it (opened chest, entrance door)
                int rank = e is IQuestTarget qt && QuestLog.TalkStep(qt.QuestId, out _) ? 0 : e is IInteractChoices ? 1 : e is RoomToy toy && toy.kind == RoomToy.Kind.Banner ? 3 : 2;
                cands.Add((it, rank, Mathf.Abs(e.pos.x - pos.x)));
            }
            cands.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.dist.CompareTo(b.dist));
            // of the things that are touched (wares on a shop's shelf side by side, a pot by a crate) only the one the
            // player stands at answers: things are chosen by walking to them, people from the list
            int touched = -1;
            for (int i = 0; i < cands.Count; i++)
            {
                if (IsPerson(cands[i].it)) continue;
                if (touched < 0 || cands[i].dist < cands[touched].dist) touched = i;
            }
            for (int i = cands.Count - 1; i >= 0; i--) if (!IsPerson(cands[i].it) && i != touched) cands.RemoveAt(i);
            IInteractable best = cands.Count > 0 ? cands[0].it : null;
            // the rows: a sign reads itself (its card), and words with no button in them (a sealed gate) say why
            // nothing can be done - neither is a row; the list is only for two rows or more
            rowsOf.Clear();
            if (best != null && !(best is Sign))
                foreach (var cnd in cands)
                {
                    if (cnd.it is Sign) continue;
                    string[] offers = cnd.it is IInteractChoices ic ? ic.Choices(this) : null;
                    if (offers != null && offers.Length > 0) { for (int k = 0; k < offers.Length; k++) rowsOf.Add((cnd.it, k, offers[k])); continue; }
                    string pr = cnd.it.GetPrompt(this);
                    if (pr == null || pr.IndexOf("[enter]", System.StringComparison.Ordinal) < 0) continue;
                    string label = pr.Replace("[enter]", "").Trim();
                    // somebody whose prompt is only their name: the row says what the button does (their name stands over the list)
                    if (cnd.it is IInteractChoices named && named.ChoiceTitle == label) label = "Talk";
                    rowsOf.Add((cnd.it, -1, label));
                }
            bool list = rowsOf.Count > 1;
            if (list)
            {
                // the same rows as a moment ago keep the chosen one; a new set starts at the top
                var key = new System.Text.StringBuilder();
                foreach (var row in rowsOf) key.Append(row.label).Append('|').Append(row.who.GetHashCode()).Append(';');
                string k2 = key.ToString();
                if (k2 != rowsKey) { rowsKey = k2; choiceIndex = 0; choiceUpWas = fi.up; choiceDownWas = fi.down; }
                choiceIndex = Mathf.Clamp(choiceIndex, 0, rowsOf.Count - 1);
                int step = !IsStunned ? (fi.down && !choiceDownWas ? 1 : 0) - (fi.up && !choiceUpWas ? 1 : 0) : 0;
                choiceUpWas = fi.up; choiceDownWas = fi.down;
                if (step != 0) { choiceIndex = (choiceIndex + step + rowsOf.Count) % rowsOf.Count; Sfx.PlayUI("menu_select", 0.5f); }
                best = rowsOf[choiceIndex].who;
                choiceOf = best;
            }
            else { rowsKey = null; choiceOf = null; choiceIndex = 0; }
            Focus = best;
            if (best != null)
            {
                interactable = true;
                Prompt = best.GetPrompt(this);
                PromptIsSign = best is Sign;
                if (list)
                {
                    var rows = new System.Text.StringBuilder();
                    // who it is, over the rows (the first in the list who has a name for it): smaller, in gold,
                    // beginning where the words of the rows begin
                    string title = rowsOf[0].who is IInteractChoices first ? first.ChoiceTitle : null;
                    if (!string.IsNullOrEmpty(title)) rows.Append("<pos=").Append(ChoiceTextAt).Append("><size=78%><color=#FFD98C>").Append(title).Append("</color></size>").Append((char)10);
                    for (int k = 0; k < rowsOf.Count; k++)
                    {
                        if (k > 0) rows.Append('\n');
                        if (k == choiceIndex) rows.Append("[updown] [enter]<pos=").Append(ChoiceTextAt).Append('>').Append(rowsOf[k].label);
                        else rows.Append("<pos=").Append(ChoiceTextAt).Append("><color=#FFFFFF8C>").Append(rowsOf[k].label).Append("</color>");
                    }
                    Prompt = rows.ToString();        // (no words about how to choose: the mark before the button says it)
                }
                if (fi.interactPressed && !IsStunned)
                {
                    // something is being read or heard: the same button puts it down (it does not start it over)
                    var hud = GameDirector.Instance != null ? GameDirector.Instance.hud : null;
                    if (hud != null && hud.TalkUp && !hud.TalkLocked) hud.AdvanceTalk();            // the rest of the sentence, the next one, the end
                    else if (hud != null && hud.NoteUp) hud.DismissHeld();
                    else if (best is Sign && hud != null) hud.ToggleSign(Prompt);    // a sign's card can be put away, and taken out again
                    else if (list && rowsOf[choiceIndex].choice >= 0) ((IInteractChoices)best).Choose(this, rowsOf[choiceIndex].choice);
                    else best.Interact(this);
                }
                return;
            }
            if (held == null && grounded)
            {
                World.Query(r, tmp, e => e is Item it && it.CanPickUp);
                if (tmp.Count > 0) Prompt = "[down] + [whip]  Pick up";
            }
            else if (held != null)
            {
                Prompt = held.heavy ? "[whip]  Throw  -  [down] + [whip]  Put down" : null;
            }
        }

        void Look(FrameInput fi, float dt)
        {
            bool still = grounded && Mathf.Abs(vel.x) < 0.1f && motor.mode == MotorMode.Normal && Prompt == null;
            int dir = fi.up ? 1 : (fi.down ? -1 : 0);
            if (still && dir != 0) lookTimer += dt; else lookTimer = 0f;
            float far = 1f + (Run != null ? Run.stats.lookBonus : 0f);         // (a Spyglass: lookBonus 1 = twice as far, in the same time)
            float target = lookTimer > cfg.lookDelay ? dir * cfg.lookDistance * far : 0f;
            LookOffset = Mathf.MoveTowards(LookOffset, target, dt * 9f * far);
        }

        // ------------------------------------------------------------------ damage

        public override bool TakeDamage(in DamageInfo d)
        {
            if (IsDead || godMode || Run == null) return false;
            // in a dash nothing hurts - except what nothing can stop (the Reaper, and whatever kills outright)
            if (DashSafe && d.type != DamageType.Wraith && d.amount < 99) return false;
            bool bypass = d.type == DamageType.Wraith || d.type == DamageType.Explosion || d.amount >= 99;
            if (invuln > 0f && !bypass) return false;
            int amount = d.amount;
            // a Fire Cloak: a flame vent or burning ground does nothing (a beam of light is not fire)
            if (d.type == DamageType.Fire && Run.stats.fireGuard > 0f && (d.source is FlameVent || d.source is FirePatch || d.source is LavaVent))
            {
                Fx.Smoke(Center, 2);
                if (World.Frame % 20 == 0) Sfx.Play("fizzle", pos, 0.6f);
                return false;
            }
            // an Antidote Vial: venom does one less
            if (Run.stats.venomGuard > 0f && d.source is BossShot vs && vs.displayName == "venom" && amount < 99)
            {
                amount--;
                if (amount <= 0) { Fx.Sparks(Center, new Color(0.6f, 1f, 0.5f), 6, 3f); Sfx.Play("fizzle", pos, 0.6f, 1.4f); invuln = Mathf.Max(invuln, 0.4f); return false; }
            }
            // an Iron Cap: something falling on the head does one less (a blow it takes all of glances off with a clank)
            if (d.type == DamageType.Falling && Run.stats.headGuard > 0f && amount < 99)
            {
                amount--;
                if (amount <= 0)
                {
                    Sfx.Play("metal_clank", pos, 0.8f, 1.6f);       // (high: metal)
                    Fx.Sparks(Center + Vector2.up * 0.5f, new Color(0.85f, 0.85f, 0.9f), 6, 3f);
                    invuln = Mathf.Max(invuln, 0.4f);
                    return false;
                }
            }
            // the Midnight Mail (a key item, kept for good): a blow does one less - but always at least one (it softens,
            // it never turns a hit away; the Reaper and what kills outright go straight through)
            if (Villagers.HasKey(Villagers.KeyMail) && amount > 1 && amount < 99 && d.type != DamageType.Wraith)
            {
                amount--;
                Sfx.Play("metal_clank", pos, 0.5f, 1.2f);
            }
            // (what is really lost: a blow of 3 on the last heart takes 1)
            if (TestMode.Invincible) amount = 0;          // (the test build: the blow lands - flash, knock - but takes nothing)
            int lost = Mathf.Min(amount, Mathf.Max(0, Run.health));
            Run.health -= amount;
            Run.damageTaken += lost;
            Flash(0.25f);
            Fx.Blood(Center, BloodRed, 8);
            Fx.Shake(0.35f);
            Sfx.Play("hurt", pos);
            // a blow that kills, unless a Hearth Wisp worn turns the death away: then it is told as a hurt, not a death
            bool fatal = Run.health <= 0 && (d.type == DamageType.Wraith || Run.stats.revive <= 0);
            lastHurt += $" [{Describe(d, false)} @{(World != null ? World.Frame : 0)} x{pos.x:0.0} y{pos.y:0.0}{(DashSafe ? " dashing" : "")}]";
            if (GameDirector.Instance != null) GameDirector.Instance.OnPlayerHurt(d, lost, Describe(d, fatal));
            // a Hearth Wisp worn: it gives its light, and the death is turned away once (the Reaper takes whom it takes)
            if (Run.health <= 0 && d.type != DamageType.Wraith && Run.stats.revive > 0 && Revive()) return true;
            if (Run.health <= 0)
            {
                Run.health = 0;
                Die(d);
                return true;
            }
            invuln = cfg.invulnTime;
            stunTimer = Mathf.Max(stunTimer, cfg.hurtStunTime);
            if (d.knockback != Vector2.zero)
            {
                motor.mode = MotorMode.Normal;
                motor.vel = new Vector2(d.knockback.x * HeavyFooted, d.knockback.y);
                motor.grounded = false;
                motor.jumping = false;
                vel = motor.vel;
            }
            return true;
        }

        /// <summary>How far a blow throws the player sideways: half as far in the Heavy Boots (StatModifiers.beltGrip).</summary>
        float HeavyFooted => Run != null && Run.stats.beltGrip > 0f ? 0.5f : 1f;

        /// <summary>Pushed without being hurt (snowballs): a short stagger and a knockback, no damage, no invulnerability.</summary>
        public void Shove(Vector2 knockback, float stun)
        {
            if (IsDead || godMode || DashSafe) return;
            knockback.x *= HeavyFooted;
            stunTimer = Mathf.Max(stunTimer, stun);
            motor.mode = MotorMode.Normal;
            motor.vel = knockback;
            motor.grounded = false;
            motor.jumping = false;
            vel = motor.vel;
            Fx.Shake(0.15f);
        }

        /// <summary>
        /// The feet went into lava (Cinderfall Caldera): it burns (PlayerConfig.lavaDamage, less with Obsidian Boots) and
        /// always throws the body up out of it - also while invulnerable, or it would sink - with the fall forgotten.
        /// </summary>
        void Burn()
        {
            if (IsDead) return;
            Fx.Sparks(new Vector2(pos.x, pos.y + 0.2f), new Color(1f, 0.55f, 0.15f), 10, 5f);
            Sfx.Play("lava_hiss", pos, 0.8f);
            if (!godMode)
            {
                int dmg = Mathf.Max(1, cfg.lavaDamage - Mathf.RoundToInt(Run != null ? Run.stats.lavaGuard : 0f));
                int away = motor.vel.x > 0.5f ? -1 : motor.vel.x < -0.5f ? 1 : -facing;
                TakeDamage(new DamageInfo(dmg, DamageType.Fire, null, new Vector2(away * 2f, cfg.lavaBounce), "lava"));
            }
            if (IsDead) return;
            motor.mode = MotorMode.Normal;
            motor.vel.y = Mathf.Max(motor.vel.y, cfg.lavaBounce);
            motor.grounded = false;
            motor.apexY = pos.y;
            vel = motor.vel;
        }

        /// <summary>Thrown straight up by something springy (bounce mushroom): the fall so far is forgotten, so no fall damage.</summary>
        public void Bounce(float upSpeed)
        {
            if (IsDead || godMode) return;
            motor.mode = MotorMode.Normal;
            motor.vel.y = upSpeed;
            motor.grounded = false;
            motor.jumping = false;
            motor.apexY = motor.pos.y;
            vel = motor.vel;
            squash = new Vector2(0.78f, 1.25f);
        }

        /// <summary>
        /// Carried sideways by a conveyor belt under the feet (Gearworks). Stops at walls. Heavy boots
        /// (stats.beltGrip) make the player ignore belts; the test bot (god mode) is not carried either.
        /// </summary>
        public void BeltCarry(float dx)
        {
            if (Run != null && Run.stats.beltGrip > 0f) return;
            Push(dx);
        }

        /// <summary>Moved sideways by something that is not a hit (a belt, a gale): no stun, no damage. Stops at walls.</summary>
        public void Push(float dx)
        {
            if (IsDead || godMode || dx == 0f) return;
            float edge = motor.pos.x + Mathf.Sign(dx) * HalfW + dx;
            int cx = Mathf.FloorToInt(edge);
            var g = World.Grid;
            if (g.IsSolid(cx, Mathf.FloorToInt(motor.pos.y + 0.1f)) || g.IsSolid(cx, Mathf.FloorToInt(motor.pos.y + cfg.motor.height - 0.1f))) return;
            motor.pos.x += dx;
            pos = motor.pos;
        }

        /// <summary>Carried by what it stands on (a rail cart): moved along with it, the test bot too (it rides the cart
        /// the route check rode). Stops at walls.</summary>
        public void Ride(float dx)
        {
            if (IsDead || dx == 0f) return;
            float edge = motor.pos.x + Mathf.Sign(dx) * HalfW + dx;
            int cx = Mathf.FloorToInt(edge);
            var g = World.Grid;
            if (g.IsSolid(cx, Mathf.FloorToInt(motor.pos.y + 0.1f)) || g.IsSolid(cx, Mathf.FloorToInt(motor.pos.y + cfg.motor.height - 0.1f))) return;
            motor.pos.x += dx;
            pos = motor.pos;
        }

        /// <summary>Stood on a winch lift's deck as it travels (WinchLift): held on its top, 'topY'.</summary>
        public void Carry(float topY)
        {
            if (IsDead) return;
            motor.pos.y = topY;
            if (motor.vel.y < 0f) motor.vel.y = 0f;
            motor.grounded = true;
            pos = motor.pos;
        }

        /// <summary>Put somewhere else at once, keeping its speed (pushed out of a shutting door).</summary>
        public void Teleport(Vector2 at)
        {
            motor.pos = at;
            pos = prevPos = at;
        }

        /// <summary>Dizzy for a while: left and right are swapped. No damage. A spore mask (stats.sporeResist) prevents it.</summary>
        public void Confuse(float seconds)
        {
            if (IsDead || godMode) return;
            if (Run != null && Run.stats.sporeResist > 0f) return;
            if (confused <= 0f) Sfx.Play("dizzy", pos, 0.35f, 0.6f);
            if (confused <= 0f || seconds > confused) confusedMax = seconds;
            confused = Mathf.Max(confused, seconds);
        }

        /// <summary>Moves slower by the given fraction (0.3 = 30%) for a set time (a snowball, a wrap, a shot): its bar
        /// over the head counts it down. No damage, full control.</summary>
        public void Slow(float amount, float seconds)
        {
            if (IsDead || godMode) return;
            bool already = Slowed;
            slowAmount = Mathf.Clamp01(amount);
            if (slowTimer <= 0f || seconds > slowTimer) slowMax = seconds;
            slowTimer = Mathf.Max(slowTimer, seconds);
            if (!already) Sfx.Play("sticky", pos, 0.4f, 1.7f);
        }

        /// <summary>Slower by the given fraction while standing in something (a web, honey, quicksand, ink, a drift):
        /// called each step it is there, and it ends 'hold' seconds after stepping out. No time to count down, so its
        /// icon shows over the head without a bar.</summary>
        public void SlowWhileIn(float amount, float hold = 0.25f)
        {
            if (IsDead || godMode) return;
            bool already = Slowed;       // kept slow by what is underfoot: the sound once, not every step
            zoneSlowAmount = Mathf.Clamp01(amount);
            zoneSlowTimer = Mathf.Max(zoneSlowTimer, hold);
            if (!already) Sfx.Play("sticky", pos, 0.4f, 1.7f);
        }

        /// <summary>
        /// Moved at once to 'at' (its feet there), standing still, with a moment of grace: taken through the lake by
        /// Mirth and Mourn (the hands of shadow pull the player down, the light lifts them back up).
        /// </summary>
        public void WarpTo(Vector2 at)
        {
            motor = MotorState.At(at);
            motor.facing = facing;
            motor.grounded = false;
            motor.apexY = at.y;
            pos = prevPos = motor.pos;
            vel = Vector2.zero;
            grounded = false;
            invuln = Mathf.Max(invuln, 0.8f);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }

        /// <summary>Frozen solid for a moment: no damage, but no control either.</summary>
        public void Freeze(float seconds)
        {
            if (IsDead || godMode || DashSafe) return;
            if (frozen <= 0f || seconds > frozen) frozenMax = seconds;
            frozen = Mathf.Max(frozen, seconds);
            stunTimer = Mathf.Max(stunTimer, seconds);
            Sfx.Play("freeze", pos, 0.6f, 1.4f);
        }

        public override void OnExplosion(Vector2 center, float radius, Entity source, int generation, int damage)
        {
            Vector2 d = Center - center;
            d = d.sqrMagnitude < 0.0001f ? Vector2.up : d.normalized;
            // a blast does its own (smaller) damage to the player, whatever it does to the rest
            int hurt = World != null ? World.config.playerExplosionDamage : damage;
            TakeDamage(new DamageInfo(hurt, DamageType.Explosion, source, d * 9f + Vector2.up * 5f, "an explosion"));
            if (IsDead) vel = d * 9f + Vector2.up * 6f;
        }

        public override void OnWhipped(PlayerController p, int damage, int dir) { }

        /// <summary>"a snake", "an ember bat", "the Broodmother" (names written with a capital are one of a kind).</summary>
        static string WithArticle(string name)
        {
            if (string.IsNullOrEmpty(name)) return "something";
            // already has one ("a snowball", "the Reaper", "the Yeti's snowball")
            string low = name.ToLowerInvariant();
            if (low.StartsWith("a ") || low.StartsWith("an ") || low.StartsWith("the ")) return name;
            if (char.IsUpper(name[0])) return "the " + name;
            return ("aeiou".IndexOf(char.ToLowerInvariant(name[0])) >= 0 ? "an " : "a ") + name;
        }

        /// <summary>
        /// What happened to the player, in words. fatal = this hit killed them (results screen, death text);
        /// otherwise it is the short line shown next to the damage number, which must not say "killed".
        /// </summary>
        string Describe(in DamageInfo d, bool fatal)
        {
            string src = d.source != null ? d.source.displayName : d.cause;
            string who = WithArticle(src);
            switch (d.type)
            {
                case DamageType.Spikes: return fatal ? "Impaled on spikes" : "Spiked";
                case DamageType.Explosion:
                    return d.source == this ? (fatal ? "Blown up by your own bomb" : "Caught in your own blast") : "Caught in an explosion";
                case DamageType.Arrow: return fatal ? "Shot by an arrow trap" : "Hit by an arrow";
                case DamageType.Fall: return fatal ? "Fell too far" : "Hard landing";
                case DamageType.Contact: return (fatal ? "Killed by " : "Hit by ") + who;
                case DamageType.Thrown: return d.source is Item it && it.thrower == this ? $"Hit by your own {src}" : $"Hit by a flying {src}";
                case DamageType.Crush: return $"Crushed by {who}";
                case DamageType.Falling: return $"Hit by a falling {src}";
                case DamageType.Fire:
                    if (d.source is FlameVent || src == null) return "Burned by a flame vent";
                    if (src == "lightning") return fatal ? "Killed by lightning" : "Struck by lightning";
                    return $"Burned by {who}";
                case DamageType.Wraith: return "Taken by the Reaper";
                default: return (fatal ? "Killed by " : "Hit by ") + who;
            }
        }

        /// <summary>The Hearth Wisp spends itself: back up with its health, a moment of grace, and the piece is gone.</summary>
        bool Revive()
        {
            string used = null;
            foreach (var id in Run.worn) { var o = Run.Owned(id); if (o != null && o.modifiers != null && o.modifiers.revive > 0) { used = id; break; } }
            if (used == null) return false;
            int hp = Mathf.Clamp(Run.Owned(used).modifiers.revive, 1, Mathf.Max(1, Run.maxHealth));
            Run.RemoveUpgrade(used);
            Run.health = hp;
            invuln = 2.5f;
            stunTimer = 0f;
            Vector2 at = wispRenderer != null && wispRenderer.enabled ? (Vector2)wispRenderer.transform.position : Center;
            Fx.Sparks(at, new Color(1f, 0.86f, 0.55f), 24, 6f);
            Fx.Sparks(Center, new Color(1f, 0.95f, 0.8f), 18, 4f);
            LevelLighting.Flash(Center, new Color(1f, 0.85f, 0.55f), 7f, 2f, 0.7f);
            Sfx.Play("revive", pos);
            var gd = GameDirector.Instance;
            if (gd != null) gd.ShowMessage("Your Hearth Wisp gave its light for you. You rise again.");
            Revived++;
            return true;
        }

        /// <summary>The Hearth Wisp, while one is worn: a little light bobbing at the player's shoulder, behind them.</summary>
        void UpdateWisp()
        {
            if (wispRenderer == null) return;
            bool on = Run != null && Run.stats.revive > 0 && !IsDead;
            if (wispRenderer.enabled != on)
            {
                wispRenderer.enabled = on;
                if (wispGlow == null) wispGlow = wispRenderer.GetComponent<GlowLight>();
                if (wispGlow != null) wispGlow.SetOn(on);
            }
            if (!on) return;
            float t = Time.time;
            wispRenderer.transform.localPosition = new Vector3(-facing * 0.6f + Mathf.Sin(t * 1.7f) * 0.12f, 1.3f + Mathf.Sin(t * 3.1f) * 0.12f, 0f);
            // the flame sways and pulses (8 frames a second); every few seconds it blinks
            if (wispFrames != null && wispFrames.Length >= 2)
            {
                int flick = wispFrames.Length - 1;
                bool blink = (t % 3.3f) < 0.14f;
                var f = blink ? wispFrames[flick] : wispFrames[Mathf.FloorToInt(t * 8f) % flick];
                if (f != null && wispRenderer.sprite != f) wispRenderer.sprite = f;
            }
            wispRenderer.flipX = facing < 0;
        }

        /// <summary>
        /// Up again after a death (the tutorial: its spirit brings the player back where the last lesson began).
        /// Full health, a moment of grace, standing still.
        /// </summary>
        public void Respawn(Vector2 at)
        {
            IsDead = false;
            DeathCause = null;
            motor = MotorState.At(at);
            motor.facing = facing;
            pos = prevPos = motor.pos;
            vel = Vector2.zero;
            grounded = false;
            stunTimer = 0f;
            invuln = 2.5f;
            whipTimer = -1f;
            if (Run != null) Run.health = Mathf.Max(1, Run.maxHealth);
            transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        }

        /// <summary>How many times a Hearth Wisp has turned death away from this player (tests).</summary>
        public int Revived { get; private set; }

        void Die(in DamageInfo d)
        {
            IsDead = true;
            DeathCause = Describe(d, true);
            DropHeld();
            whipTimer = -1f;
            vel = d.knockback != Vector2.zero ? d.knockback : new Vector2(0f, 6f);
            grounded = false;
            Fx.Blood(Center, BloodRed, 18);
            Sfx.Play("death", pos);
            Fx.Shake(0.6f);
            if (GameDirector.Instance != null) GameDirector.Instance.OnPlayerDied(DeathCause);
        }

        void TickCorpse(float dt)
        {
            var b = StepPhysics(dt, cfg.motor.gravity);
            if (grounded) vel.x = Mathf.MoveTowards(vel.x, 0f, 20f * dt);
            if (b.hitLeft || b.hitRight) vel.x = -b.impactVelX * 0.3f;
        }

        // ------------------------------------------------------------------ visuals

        // squash & stretch of the sprite on jump / landing (visual only)
        Vector2 squash = Vector2.one;
        float runDustTimer, stepTimer, climbStepTimer;
        bool wasWet, wasGliding;

        protected override void LateUpdate()
        {
            base.LateUpdate();
            UpdateWisp();
            UpdateBubbles();
            UpdateEffectBars();
            for (int i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i] == null || ghostLife[i] <= 0f) continue;
                ghostLife[i] -= Time.deltaTime;
                if (ghostLife[i] <= 0f) { ghosts[i].enabled = false; continue; }
                var gc = ghosts[i].color; gc.a = 0.6f * ghostLife[i] / GhostTime; ghosts[i].color = gc;
            }
            int tint = Frozen ? 1 : Confused ? 2 : 0;
            if (sr != null && tintState != tint)
            {
                tintState = tint;
                sr.color = TintOf(tint);
            }
            if (sr != null)
            {
                squash = Vector2.Lerp(squash, Vector2.one, 1f - Mathf.Exp(-14f * Time.deltaTime));
                sr.transform.localScale = new Vector3(squash.x, squash.y, 1f);
                sr.transform.localRotation = mirrorPosed ? Quaternion.Euler(0f, 0f, mirrorSpin)
                    : restingIn != null ? Quaternion.Euler(0f, 0f, restAngle) : Quaternion.identity;      // lying down in a hammock
                // (in quicksand the picture goes down into the sand: Quicksand draws its sand over the legs)
                sr.transform.localPosition = mirrorPosed ? mirrorOffset : new Vector3(0f, -SinkDrop * SinkDepth, 0f);
                if (mirrorPosed && mirrorFlip) sr.flipX = !sr.flipX;
            }
            if (anim == null) return;
            SpriteAnim a;
            anim.speed = 1f;
            if (IsDead) a = animDead;
            else if (restingIn != null) a = restCrawl && animCrawl != null ? animCrawl : animIdle;
            else if (stunTimer > 0f) a = animStunned;
            else if (motor.mode == MotorMode.Hang) a = animHang;
            else if (motor.mode == MotorMode.PullUp) a = animClimb;
            else if (motor.mode == MotorMode.Climb) { a = animClimb; anim.speed = Mathf.Abs(vel.y) > 0.01f ? 1f : 0f; }
            else if (motor.mode == MotorMode.Vine) { a = animVine != null ? animVine : animClimb; anim.speed = Mathf.Abs(vel.x) > 0.01f ? 1f : 0f; }      // hand over hand along a vine (Briarwood Canopy)
            else if (motor.mode == MotorMode.Cling) { a = animClimb; anim.speed = Mathf.Abs(vel.y) > 0.01f ? 1f : 0f; }      // on a honey wall (Waxhive)
            else if (whipTimer >= 0f) a = animWhip;
            else if (throwAnimTimer > 0f) a = animThrow;
            else if (!grounded) a = vel.y > 0f ? animJump : animFall;
            else if (motor.crouching) { a = Mathf.Abs(vel.x) > 0.1f ? animCrawl : animCrouch; }
            else if (Mathf.Abs(vel.x) > 0.1f) { a = animRun; anim.speed = Mathf.Clamp(Mathf.Abs(vel.x) / cfg.motor.runSpeed, 0.4f, 1.2f); }
            else if (LookOffset > 0.5f) a = animLookUp;
            else a = animIdle;

            if (a == animWhip && animWhip != null && animWhip.frames.Length >= 2)
                anim.SetFrame(animWhip, whipTimer < cfg.whipBackEnd ? 0 : 1);
            else anim.Play(a);

            if (sr != null) sr.enabled = (IsDead || invuln <= 0f || ((int)(Time.time * 18f) % 2 == 0));

            if (gliderRenderer != null)
            {
                bool g = !IsDead && motor.gliding;
                gliderRenderer.enabled = g;
                if (g) gliderRenderer.transform.localPosition = new Vector3(0f, 1.25f + Mathf.Sin(Time.time * 6f) * 0.03f, 0f);
            }
            if (whipRenderer != null)
            {
                bool show = !IsDead && whipTimer >= 0f && whipTimer < cfg.whipFrontEnd;
                whipRenderer.enabled = show;
                if (show)
                {
                    bool back = whipTimer < cfg.whipBackEnd;
                    whipRenderer.sprite = back ? whipBackSprite : whipFrontSprite;
                    whipRenderer.flipX = facing < 0;
                    float ext = Run != null && Run.HasActive(UpgradeIds.IronWhip) ? 1.15f : 1f;
                    whipRenderer.transform.localScale = new Vector3(back ? 1f : ext, 1f, 1f);
                    whipRenderer.transform.localPosition = back
                        ? new Vector3(-facing * 0.45f, 0.75f, 0f)
                        : new Vector3(facing * (0.3f + 0.65f * ext), 0.42f, 0f);
                    whipRenderer.color = Run != null && Run.HasActive(UpgradeIds.IronWhip) ? new Color(0.8f, 0.85f, 1f) : Color.white;
                }
            }
        }
    }
}

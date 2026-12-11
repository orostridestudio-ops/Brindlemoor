using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// Glim, a little snow spirit that walks a new climber through the tutorial. It floats at the player's shoulder;
    /// each lesson (a sign of the level, which it takes the place of) begins as its spot is reached, and is said one
    /// small step at a time: one thing to do, with its button - and Glim waits until it is done, says so ("Nice!"),
    /// and gives the next. The step in hand stays on the screen (HUD, in the quest's corner) until it is done.
    /// A lesson's words are written in the level file as steps parted by "||"; a step that begins with {goal} waits
    /// for that goal (Goal), one without is only said:
    ///     sign3: {hang} Jump at the wall and keep holding toward it. || {up:2.5} Now press [up] to climb on top.
    /// Lessons go in the order of their numbers (the level's sign1, sign2...: the way winds, right and left and down),
    /// and one begins when the player is at its spot. Reaching a later lesson's spot leaves what is left of the one before. The spot of the last lesson reached is
    /// where a fallen player is brought back (GameDirector). In the village, after the tutorial, it says a few last
    /// words and fades away (Farewell).
    /// </summary>
    public class TutorialSpirit : MonoBehaviour
    {
        public const string SpiritName = "Glim";
        public static TutorialSpirit Instance { get; private set; }

        struct Step { public string goal; public string text; }
        struct Lesson { public Vector2 at; public int order; public List<Step> steps; }
        readonly List<Lesson> lessons = new List<Lesson>();
        int next, touched = -1;
        int lesson = -1, step;
        float stepT;
        // where the step began: what it is measured from
        Vector2 stepFrom; int stepBlasts, stepRopes, lessonIceBroken, lessonIceStomped; bool heldDuring, swamDuring; float slowWalked;
        static readonly string[] Praise = { "Nice!", "Well done!", "That's it!", "Good!", "Great!" };
        int praised;

        /// <summary>The step in hand, as the screen shows it (null when there is nothing to do).</summary>
        public string Objective { get; private set; }
        /// <summary>The goal of the step in hand (tests).</summary>
        public string Goal => lesson >= 0 && lesson < lessons.Count && step < lessons[lesson].steps.Count ? lessons[lesson].steps[step].goal : null;
        /// <summary>Steps done so far (tests).</summary>
        public int StepsDone { get; private set; }

        Sprite[] frames;
        SpriteRenderer sr;
        float shown;            // 0..1: fades in when it comes, out when it goes
        bool leaving;
        Vector2 at;
        bool placed;

        /// <summary>Where a fallen player comes back: where the last lesson reached began.</summary>
        public Vector2 Checkpoint { get; private set; }
        public bool HasCheckpoint { get; private set; }
        /// <summary>How many lessons it has said (tests).</summary>
        public int LessonsSaid => next;
        public int LessonCount => lessons.Count;
        public bool Gone { get; private set; }

        public static TutorialSpirit Spawn(Sprite[] frames, Material mat, Vector2 near)
        {
            if (Instance != null) Destroy(Instance.gameObject);
            var go = new GameObject("Spirit " + SpiritName);
            var s = go.AddComponent<TutorialSpirit>();
            s.frames = frames;
            s.sr = go.AddComponent<SpriteRenderer>();
            if (mat != null) s.sr.sharedMaterial = mat;
            s.sr.sortingOrder = 40;
            s.sr.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
            s.sr.color = new Color(1f, 1f, 1f, 0f);
            // (no light of its own: it does not light up the cave around it)
            s.at = near + new Vector2(0f, 1.6f);
            go.transform.position = s.at;
            Instance = s;
            Fx.Sparks(s.at, new Color(0.8f, 0.92f, 1f), 16, 3f);
            Sfx.Play("glim_appear", s.at);
            return s;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>A lesson, begun when the player reaches its spot (in the order they lie along the way). Its
        /// steps are parted by "||"; "{goal} words" waits for the goal.</summary>
        public void AddLesson(Vector2 spot, string text, int order = -1)
        {
            var steps = new List<Step>();
            foreach (var raw in (text ?? "").Split(new[] { "||" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string part = raw.Trim(), goal = null;
                if (part.StartsWith("{"))
                {
                    int close = part.IndexOf('}');
                    if (close > 0) { goal = part.Substring(1, close - 1).Trim(); part = part.Substring(close + 1).Trim(); }
                }
                if (part.Length > 0 || goal != null) steps.Add(new Step { goal = goal, text = part });
            }
            lessons.Add(new Lesson { at = spot, order = order >= 0 ? order : lessons.Count, steps = steps });
            lessons.Sort((a, b) => a.order.CompareTo(b.order));
        }

        /// <summary>The number of the latest lesson begun (-1: none yet) - a lesson's picture board lights up then (TutorialBoard).</summary>
        public int ReachedOrder => lesson >= 0 ? lessons[lesson].order : -1;

        /// <summary>The player is at a lesson's spot: beside it, on its floor or a jump above it (the first: a few steps before it).</summary>
        bool AtSpot(int i, PlayerController p)
        {
            var d = p.pos - lessons[i].at;
            return Mathf.Abs(d.x) <= (i == 0 ? 4f : 1.2f) && d.y >= -1f && d.y <= 3f;
        }

        /// <summary>Has the player done what the step asks? (See the class: the words of the goals.)</summary>
        bool GoalDone(string goal, PlayerController p)
        {
            var run = RunSession.Current;
            var world = World.Instance;
            var at = lessons[lesson].at;
            if (goal.StartsWith("up:"))
            {
                float.TryParse(goal.Substring(3), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h);
                return p.pos.y >= at.y + h - 0.05f && p.motor.mode == MotorMode.Normal && p.motor.grounded;
            }
            // standing that far below the lesson's spot: let go of an edge, dropped through planks
            if (goal.StartsWith("down:"))
            {
                float.TryParse(goal.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float h);
                return p.pos.y <= at.y - h + 0.05f && p.motor.mode == MotorMode.Normal && p.motor.grounded;
            }
            switch (goal)
            {
                case "walk": return Mathf.Abs(p.pos.x - stepFrom.x) >= 2f;
                case "jump": return p.motor.jumping || (!p.motor.grounded && p.motor.vel.y > 1f && p.motor.mode == MotorMode.Normal);
                case "hang": return p.motor.mode == MotorMode.Hang || p.motor.mode == MotorMode.PullUp;
                // crawled off the edge of the floor the lesson began on, and hanging from it
                case "edgehang": return p.motor.mode == MotorMode.Hang && p.pos.y < at.y - 0.3f;
                // (counted from the start of the lesson: which snake goes first, and how, is the player's choice)
                case "icewhip": return Snake.IceBroken > lessonIceBroken;
                case "icestomp": return Snake.IceStomped > lessonIceStomped;
                case "walkslow": return slowWalked >= 2f;
                case "swim": return swamDuring && p.motor.grounded && !p.Swimming;
                case "ladder": return p.motor.mode == MotorMode.Climb;
                case "dash": return p.DashSafe;
                case "pickup": return p.held != null;
                case "throw": return heldDuring && p.held == null;
                case "bomb": return world != null && world.ExplosionsThisLevel > stepBlasts;
                case "ropeequip": return run != null && run.EquippedId == "rope";
                case "rope": return run != null && run.ropes < stepRopes;
                case "chest": return GameDirector.tutorialChestOpened;
                case "book": return GameDirector.tutorialBookRead;
                case "bag": return Bag() || Book() || GameDirector.tutorialBookRead;
                case "keys": return (Bag() && GameDirector.Instance.inventory.Tab == InventoryScreen.TabKeys) || Book() || GameDirector.tutorialBookRead;
                case "readclose": return GameDirector.tutorialBookRead && !Book() && !Bag();
                case "snake":
                    if (world == null) return true;
                    foreach (var e in world.Entities) if (e is Snake sn && !sn.Dead && Mathf.Abs(sn.pos.x - at.x) < 12f) return false;
                    return true;
                default: return false;      // (a goal the code does not know: the step waits until the next lesson)
            }
        }

        /// <summary>Goals that can already be true as their step begins (a place reached, a thing in hand, a chest open).</summary>
        bool GoalDoneAtStart(string goal, PlayerController p)
        {
            if (!(goal.StartsWith("up:") || goal.StartsWith("down:") || goal == "pickup" || goal == "chest" || goal == "book" || goal == "snake" || goal == "icewhip" || goal == "icestomp" || goal == "ropeequip" || goal == "bag" || goal == "keys")) return false;
            return GoalDone(goal, p);
        }

        static bool Bag() { var d = GameDirector.Instance; return d != null && d.inventory != null && d.inventory.IsOpen; }
        static bool Book() { var d = GameDirector.Instance; return d != null && d.codex != null && d.codex.IsOpen; }

        void StartStep(PlayerController p, string praise = null)
        {
            stepT = 0f;
            var steps = lessons[lesson].steps;
            // a step already done as it comes (the player jumped from the edge straight onto the wall): passed over
            // without a word
            while (step < steps.Count && steps[step].goal != null && p != null && GoalDoneAtStart(steps[step].goal, p)) { step++; StepsDone++; }
            if (step >= steps.Count) { Objective = null; return; }
            var st = steps[step];
            var run = RunSession.Current;
            stepFrom = p != null ? p.pos : Vector2.zero;
            stepBlasts = World.Instance != null ? World.Instance.ExplosionsThisLevel : 0;
            stepRopes = run != null ? run.ropes : 0;
            heldDuring = p != null && p.held != null;
            swamDuring = p != null && p.Swimming;
            slowWalked = 0f;
            Objective = st.goal != null ? st.text : null;
            // a thing to do stays up, as it is, until it is done (the button does not put it away); words only to be
            // read go a sentence at a time, and [enter] reads on
            string words = praise != null ? praise + " " + st.text : st.text;
            if (st.goal != null) Say(words, null, true, true);
            else if (words.Length > 0) Say(words);
        }

        /// <summary>Brought back after a fall: a word, and the step in hand again.</summary>
        public void AfterFall()
        {
            var p = GameDirector.Instance != null ? GameDirector.Instance.Player : null;
            string up = "Up you get! I carried you back.";
            if (lesson >= 0 && step < lessons[lesson].steps.Count && lessons[lesson].steps[step].goal != null)
                Say(up + " " + lessons[lesson].steps[step].text, null, true, true);
            else Say(up, null, true);
        }

        static HUD Hud => GameDirector.Instance != null ? GameDirector.Instance.hud : null;

        /// <summary>Says something in the talk box; 'done' when it has been read to the end. 'whole': all of it
        /// at once, not a sentence at a time (a step to do is short, and has to be seen while it is done).</summary>
        public void Say(string text, Action done = null, bool whole = false, bool locked = false)
        {
            var h = Hud;
            if (h != null) h.ShowTalk(SpiritName, text, 0f, done, follows: true, whole: whole, locked: locked);
            else done?.Invoke();
        }

        /// <summary>Its last words, then it fades away.</summary>
        public void Farewell(string text, Action gone = null)
        {
            // (said as somebody speaks: the player stands and listens, and the buttons read on. The words wait until the
            // scene is uncovered - a screen over the game puts words away - and however they end, read out or put away
            // some other way, it fades: see Update)
            onGone = gone;
            if (Hud == null) Vanish(); else farewellText = text;
        }
        Action onGone;
        /// <summary>Its goodbye, not said yet (the scene is still covered).</summary>
        string farewellText;
        /// <summary>The words of its goodbye on show (HUD.TalkSerial), 0 while it is not saying goodbye.</summary>
        int farewellTalk;

        static bool Covered(GameDirector d) =>
            d == null || d.Paused || (d.transition != null && d.transition.root != null && d.transition.root.activeSelf);

        void Vanish()
        {
            if (leaving) return;
            leaving = true; farewellTalk = 0;
            Sfx.Play("glim_vanish", at);
        }

        void Update()
        {
            var dir = GameDirector.Instance;
            var p = dir != null ? dir.Player : null;
            float dt = Time.deltaTime;
            // its goodbye: said once the scene is uncovered; no longer on show (closed, or somebody else spoke over it),
            // it goes all the same
            if (farewellText != null && !leaving && !Covered(dir))
            {
                var h = Hud;
                if (h == null) Vanish();
                else { h.ShowTalk(SpiritName, farewellText, 0f, Vanish); farewellTalk = h.TalkSerial; }
                farewellText = null;
            }
            else if (farewellTalk != 0 && !leaving) { var h = Hud; if (h == null || !h.TalkUp || h.TalkSerial != farewellTalk) Vanish(); }
            // the lessons: each begins when its spot is reached (the farthest reached, if several were passed at a run),
            // and goes a step at a time - a step with a goal waits until it is done
            if (p != null && !p.IsDead && !leaving)
            {
                // (a spot passed while the step before was still in hand is remembered: the lesson begins once it may)
                for (int i = next; i < lessons.Count; i++) if (AtSpot(i, p) && i > touched) touched = i;
                int reached = touched >= next ? touched : -1;
                // a lesson does not cut in on a step given only a moment ago (the player may have walked on while
                // reading it): it waits a few seconds - or until the step is done
                bool busy = lesson >= 0 && step < lessons[lesson].steps.Count && lessons[lesson].steps[step].goal != null && stepT < 4f;
                if (reached >= 0 && !busy)
                {
                    next = reached + 1;
                    if (HasCheckpoint) Sfx.Play("checkpoint", p.pos, 0.7f);      // (a new place to come back to after a fall)
                    Checkpoint = lessons[reached].at; HasCheckpoint = true;
                    lesson = reached; step = 0;
                    lessonIceBroken = Snake.IceBroken; lessonIceStomped = Snake.IceStomped;
                    StartStep(p);
                }
                if (lesson >= 0 && step < lessons[lesson].steps.Count)
                {
                    var st = lessons[lesson].steps[step];
                    stepT += dt;
                    if (p.held != null) heldDuring = true;
                    if (p.Swimming) swamDuring = true;
                    // careful steps: walking on the ground with the walk button held, two cells of it in a row
                    float sx = Mathf.Abs(p.motor.vel.x);
                    if (p.WalkHeld && p.motor.grounded && !p.Crouching && sx > 0.3f) slowWalked += sx * dt;
                    else if (!p.WalkHeld && sx > 0.3f) slowWalked = 0f;
                    if (st.goal != null && GoalDone(st.goal, p))
                    {
                        // done: a chime and a little shower of light, and the next step with a word of praise in front
                        // of it - the words change once, because of what the player did
                        StepsDone++;
                        Sfx.PlayUI("lesson_done", 0.9f);
                        Fx.Sparks(at, new Color(0.8f, 0.92f, 1f), 12, 3f);
                        step++;
                        string praise = Praise[praised++ % Praise.Length];
                        if (step < lessons[lesson].steps.Count) StartStep(p, praise);
                        else { Objective = null; Say(praise, null, true); }
                    }
                    else if (st.goal == null)
                    {
                        // only words: on to the next once they have been read ([enter] puts them away)
                        var h = Hud;
                        if (stepT > 0.3f && (h == null || !h.TalkFollows)) { step++; StartStep(p); }
                    }
                }
            }
            // it floats at the player's shoulder, behind them, bobbing
            if (p != null && !leaving)
            {
                float t = Time.time;
                var want = p.Center + new Vector2(-p.facing * 1.1f, 1.2f + Mathf.Sin(t * 2.2f) * 0.18f);
                if (!placed) { at = want; placed = true; }
                at = Vector2.Lerp(at, want, 1f - Mathf.Exp(-dt * 4f));
                transform.position = new Vector3(at.x, at.y, 0f);
                sr.flipX = p.pos.x < at.x;
            }
            // frames: floating (0-3), a blink now and then, the mouth moving while its words are written out
            if (frames != null && frames.Length >= 6)
            {
                float t = Time.time;
                var h = Hud;
                bool talking = h != null && h.TalkFollows && h.TalkTyping;
                Sprite f = (t % 3.1f) < 0.12f ? frames[4] : talking && ((int)(t * 9f) % 2 == 0) ? frames[5] : frames[(int)(t * 6f) % 4];
                if (sr.sprite != f) sr.sprite = f;
            }
            shown = Mathf.MoveTowards(shown, leaving ? 0f : 1f, dt * (leaving ? 1.1f : 2.5f));
            sr.color = new Color(1f, 1f, 1f, shown);
            if (leaving)
            {
                if (UnityEngine.Random.value < dt * 30f) Fx.Sparks(at + UnityEngine.Random.insideUnitCircle * 0.4f, new Color(0.8f, 0.92f, 1f), 1, 1.5f);
                transform.position += Vector3.up * dt * 0.8f;
                at = transform.position;
                if (shown <= 0f)
                {
                    Gone = true;
                    var g = onGone; onGone = null;
                    g?.Invoke();
                    Destroy(gameObject);
                }
            }
        }
    }
}

using System.Collections.Generic;

namespace Gloomdelve
{
    /// <summary>
    /// Choosing the way: a run's areas are not all drawn at its start. Before each area of the run (out of the village
    /// gate, and through the door of each boss arena) the player is offered three areas they have not been to on this
    /// run, drawn by the run's seed (the same run always offers the same three), and picks one. The pick is written
    /// into the run's plan (RunState.stageOrder) - the one place the way is kept - and RunState.areasChosen counts the
    /// areas picked so far; the slots after that hold the seed's own draw until each is picked in its turn.
    /// Only a run planned by RunPlan.Ensure picks its areas (RunState.pickAreas): a plan made some other way (the
    /// test build's stage picker, a Challenge fight, an editor play-test) and a run saved before there was any choosing
    /// keep the way they were given.
    /// </summary>
    public static partial class RunPlan
    {
        /// <summary>How many areas are offered to choose from.</summary>
        public const int Offered = 3;

        /// <summary>The run's area slots: for each, where it starts in the plan, how many stages it has, its area.</summary>
        public static List<(int start, int count, AreaConfig area)> Slots(GameConfig cfg, RunState run)
        {
            var slots = new List<(int, int, AreaConfig)>();
            if (cfg == null || run == null || run.stageOrder == null) return slots;
            AreaConfig prev = null;
            for (int i = 0; i < run.stageOrder.Length; i++)
            {
                int k = run.stageOrder[i];
                var st = k >= 0 && k < cfg.stages.Length ? cfg.stages[k] : null;
                bool areaStage = st != null && (st.kind == LevelKind.Area || st.kind == LevelKind.Boss);
                if (!areaStage) { prev = null; continue; }
                if (slots.Count == 0 || st.area != prev) slots.Add((i, 1, st.area));
                else { var s = slots[slots.Count - 1]; slots[slots.Count - 1] = (s.Item1, s.Item2 + 1, s.Item3); }
                prev = st.area;
            }
            return slots;
        }

        /// <summary>The slot whose first stage is at 'stageIndex' and has not been picked yet (-1: none - the way there
        /// is already set, or it is not the start of an area).</summary>
        public static int ChoiceAt(GameConfig cfg, RunState run, int stageIndex)
        {
            if (run == null || !run.pickAreas) return -1;
            var slots = Slots(cfg, run);
            for (int s = 0; s < slots.Count; s++)
                if (slots[s].start == stageIndex) return s >= run.areasChosen ? s : -1;
            return -1;
        }

        /// <summary>Is the stage at 'stageIndex' in a slot that is picked (so it can be built ahead)?</summary>
        public static bool Settled(GameConfig cfg, RunState run, int stageIndex)
        {
            if (run == null || !run.pickAreas) return true;
            var slots = Slots(cfg, run);
            for (int s = 0; s < slots.Count; s++)
                if (stageIndex >= slots[s].start && stageIndex < slots[s].start + slots[s].count) return s < run.areasChosen;
            return true;      // (the ending: always the same)
        }

        /// <summary>Every area of the catalogue with its block of stages (as Build reads them).</summary>
        static List<(AreaConfig area, List<int> block)> AreaBlocks(GameConfig cfg)
        {
            var list = new List<(AreaConfig, List<int>)>();
            var of = new Dictionary<AreaConfig, List<int>>();
            for (int i = 0; i < cfg.stages.Length; i++)
            {
                var st = cfg.stages[i];
                if ((st.kind != LevelKind.Area && st.kind != LevelKind.Boss) || st.area == null || !st.area.inRuns) continue;
                if (!of.TryGetValue(st.area, out var bl)) { bl = new List<int>(); of[st.area] = bl; list.Add((st.area, bl)); }
                bl.Add(i);
            }
            return list;
        }

        /// <summary>The areas offered for a slot: three not been to on this run (in the slots before it), by the seed.</summary>
        public static List<AreaConfig> Offers(GameConfig cfg, RunState run, int slot)
        {
            var slots = Slots(cfg, run);
            var been = new HashSet<AreaConfig>();
            for (int s = 0; s < slot && s < slots.Count; s++) been.Add(slots[s].area);
            var pool = new List<AreaConfig>();
            foreach (var (area, _) in AreaBlocks(cfg)) if (!been.Contains(area)) pool.Add(area);
            var rng = new Rng(Rng.Hash(run.seed, 9301 + slot * 31));
            var offers = new List<AreaConfig>();
            while (offers.Count < Offered && pool.Count > 0)
            {
                int k = rng.Range(0, pool.Count);
                offers.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return offers;
        }

        /// <summary>
        /// The player's pick for a slot: that area's stages go into the plan there (its late boss if the slot is the
        /// third or later), and the slot is counted as picked. If the seed's draw had put the area in a later slot,
        /// that slot takes the one it replaces (an area is never in a run twice).
        /// </summary>
        public static void Choose(GameConfig cfg, RunState run, int slot, AreaConfig area)
        {
            var slots = Slots(cfg, run);
            if (slot < 0 || slot >= slots.Count || area == null) return;
            var blocks = AreaBlocks(cfg);
            List<int> BlockOf(AreaConfig a) { foreach (var (ar, bl) in blocks) if (ar == a) return bl; return null; }
            var mine = BlockOf(area);
            if (mine == null) return;
            var old = slots[slot].area;
            var order = new List<int>(run.stageOrder);
            var names = new List<string>(run.stageNames ?? new string[order.Count]);
            while (names.Count < order.Count) names.Add("");
            // later slots first (splicing them leaves the earlier starts where they are)
            for (int s = slots.Count - 1; s > slot; s--)
                if (slots[s].area == area && old != null && BlockOf(old) != null) Put(cfg, order, names, slots[s], s, BlockOf(old));
            Put(cfg, order, names, slots[slot], slot, mine);
            run.stageOrder = order.ToArray();
            run.stageNames = names.ToArray();
            run.areasChosen = slot + 1;
        }

        static void Put(GameConfig cfg, List<int> order, List<string> names, (int start, int count, AreaConfig area) at, int slot, List<int> block)
        {
            var stages = Fight(cfg, block, slot >= 2);
            order.RemoveRange(at.start, at.count);
            names.RemoveRange(at.start, at.count);
            for (int j = 0; j < stages.Count; j++)
            {
                var st = cfg.stages[stages[j]];
                order.Insert(at.start + j, stages[j]);
                names.Insert(at.start + j, $"{slot + 1}-{(st.kind == LevelKind.Boss ? stages.Count : st.levelNumber)}");
            }
        }
    }
}

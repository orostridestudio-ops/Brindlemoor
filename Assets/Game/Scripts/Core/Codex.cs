using System.Collections.Generic;

namespace Gloomdelve
{
    /// <summary>How many of one kind of creature the player has killed (GameRecords.killCounts; see Codex).</summary>
    [System.Serializable]
    public class KillCount { public string name; public int count; }

    /// <summary>
    /// The Field Guide: the book found in the chest at the end of the tutorial (or handed over when the tutorial is
    /// skipped). It says what every place on the mountain asks of the player and how every creature in it fights.
    /// A key item: once got it is never lost, and it is read from the bag (KEY ITEMS) - see CodexScreen.
    /// The book itself is the list below: one page for each place, then its creatures, then whoever rules it.
    /// A page's picture is that of the prefab named in 'prefab'.
    /// </summary>
    public static class Codex
    {
        public const string Key = "codex";
        public const string Title = "Field Guide";
        public const string About = "Everything known of the mountain: what each place asks of you, and how each creature in it fights. Read it from the bag, under Key items.";

        public class Page
        {
            public string section, name, prefab, text;
            [UnityEngine.Tooltip("(Two names joined with a plus are two pictures, the second laid over the first: the arrow trap is a block and its face.)  A page with no prefab to take its picture from: a picture by name (\"Tiles/Frost/spikes\"), or \"scene:Frost\" - a little view of that place made of its own tiles.")]
            public string art;
            public bool place;
            [UnityEngine.Tooltip("Always readable: a place, a trap, something that cannot be killed. A creature's page is blank until one has been killed.")]
            public bool info;
        }

        // ---- what has been killed, by the name the creature goes by (kept with the save's records)
        static readonly Dictionary<string, int> killsInMemory = new Dictionary<string, int>();

        /// <summary>How many of these the player has killed in this save.</summary>
        public static int Kills(string creature)
        {
            if (string.IsNullOrEmpty(creature)) return 0;
            if (Testing) return killsInMemory.TryGetValue(creature, out int n) ? n : 0;
            var l = SaveSystem.Records.killCounts;
            if (l != null) foreach (var k in l) if (k.name == creature) return k.count;
            return 0;
        }

        /// <summary>One more of them killed by the player. The first of a kind is written to the save at once (its page opens).</summary>
        public static void CountKill(string creature)
        {
            if (string.IsNullOrEmpty(creature)) return;
            if (Testing) { killsInMemory[creature] = Kills(creature) + 1; return; }
            var rec = SaveSystem.Records;
            if (rec.killCounts == null) rec.killCounts = new List<KillCount>();
            foreach (var k in rec.killCounts) if (k.name == creature) { k.count++; return; }       // (goes out with the next save of the records)
            rec.killCounts.Add(new KillCount { name = creature, count = 1 });
            SaveSystem.SaveRecords();
        }

        /// <summary>Forgets every kill (tests).</summary>
        public static void ForgetKills() { killsInMemory.Clear(); }

        static readonly HashSet<string> inMemory = new HashSet<string>();
        static bool Testing => ScenarioRunner.Active || AutoTest.Active;

        /// <summary>A Challenge fight belongs to no save, so no save's book can be the one in the bag: there the
        /// book is always carried, and every page of it can be read (no kills are counted in it).</summary>
        public static bool AllKnown => !Testing && SaveSystem.Apart;

        /// <summary>The player has the book (in tests: only once it was given in this test run).</summary>
        public static bool Owned
        {
            get
            {
                if (AllKnown) return true;
                if (Testing) return inMemory.Contains(Key);
                var k = SaveSystem.Records.keyItems;
                return k != null && k.Contains(Key);
            }
        }

        /// <summary>Hands the book over. True if it was not owned before.</summary>
        public static bool Give()
        {
            if (Owned) return false;
            if (Testing) { inMemory.Add(Key); return true; }
            if (SaveSystem.Records.keyItems == null) SaveSystem.Records.keyItems = new List<string>();
            SaveSystem.Records.keyItems.Add(Key);
            SaveSystem.SaveRecords();
            return true;
        }

        /// <summary>Takes it away again (tests).</summary>
        public static void Forget() { inMemory.Remove(Key); }

        static List<Page> pages;
        public static List<Page> Pages => pages ?? (pages = Build());

        static List<Page> Build()
        {
            var l = new List<Page>();
            string sec = "";
            void Place(string name, string text) { sec = name; l.Add(new Page { section = name, name = name, text = text, place = true }); }
            void One(string name, string prefab, string text) { l.Add(new Page { section = sec, name = name, prefab = prefab, text = text }); }
            // (a trap, or anything else that is known without having to be killed first)
            void Info(string name, string prefab, string text) { l.Add(new Page { section = sec, name = name, prefab = prefab, text = text, info = true }); }

            Place("The Mountain",
                "Every climb is new: the areas come in a different order, and their levels are never laid the same way twice. " +
                "Each area ends in the hall of whatever rules it; past the last of them lies the Sunstone.\n\n" +
                "What you carry is lost when a climb ends. Embers, freed villagers and this book are not.");
            Info("The Reaper", "wraith",
                "Stay too long in one level and it comes. It drifts through walls straight at you, nothing can hurt it, and its touch is the end of the climb. " +
                "When the clock turns red, find the door.");
            Info("Shopkeeper", "shopkeeper",
                "He sells for gold, buys a golden idol for what it is worth, and wants no trouble. Strike him or his wares and he warns you - twice. After that he is your enemy, his wares are free, " +
                "and his brothers remember you for the rest of the climb.");
            Info("Arrow Trap", "arrowtrap",
                "A stone face in the wall. It looses one arrow at the first thing that moves in front of it - you, a creature, or a rock you threw to spend it.");
            Info("Spikes", null,
                "Walking into them does nothing. Falling onto them costs two hearts. Creatures knocked onto them die of it too.");

            Place("Mossroot Caverns",
                "Wet stone and old roots. Shafts drop a long way here, and the rope is how you come back up: throw it under a ledge and climb.\n\n" +
                "Arrow traps watch the corridors and stalactites shake before they fall.");
            Info("Stalactite", "stalactite", "Trap. It hangs from the roof and shakes when something passes below - then it falls. Walk on, or wait for it to break on the floor.");
            Info("Rotten Platform", "crumble", "Trap of the climbs. It holds for a moment when stood on, then gives way; a few seconds later it is back. Keep climbing - do not rest on it.");
            Info("Rock Dropper", "rockdropper", "Trap of the shafts. A stone mouth over a ladder: while someone is below, it rattles and lets a rock fall, again and again. Wait for a rock, then go.");
            One("Snake", "snake", "Walks its ledge back and forth. Close up it rears back for a moment, then lunges - only the lunge hurts. One stroke or a stomp.");
            One("Moss Turtle", "mossturtle", "Plods along with moss on its back. Close up it draws its head in, then snaps. Stomp it and it hides in its shell, unhurt - pick the shell up and throw it: it slides far and knocks over what it meets. Leave it, and the turtle comes back out. Two blows.");
            One("Bat", "bat", "Sleeps on the ceiling until it sees you. It flies up, hangs back a moment and swoops; only the swoop hurts. Strike it as it comes in.");
            One("Spider", "spider", "Hangs on the ceiling and drops when you pass below, then hops after you. Look up before you walk under a low roof.");
            One("Broodmother", "broodmother",
                "She fights from the ceiling. Grit trickles down under her as she crawls: when she stops above you, step aside - she lands stuck for a moment, and that is your opening. " +
                "Her egg sacs hatch if they are left, her web slows your feet, and her venom comes in fans. Burst the eggs. Keep moving.");
            One("Mossfang", "mossfang",
                "The old snake of the caverns, met by those who come to them late in a climb. When it rears back with its hood spread, it is about to strike flat along the floor, a long way: " +
                "jump over its head as it comes (only the fangs hurt) or keep out of reach. A strike that ends in the wall leaves its fangs stuck in the stone - that is your opening. " +
                "Its venom leaves burning puddles, its tail brings the roof down and wakes the arrow traps in the walls (they shoot it too), its eggs hatch snakes unless you cut them first, and at half its health it strikes twice.");

            Place("Emberdeep Mines",
                "Old workings, and warm. Rubble chokes the tunnels: a bomb opens them, and takes the dirt around it too - or gas in the rubble and a torch from the wall.\n\n" +
                "Strike a timber prop and the loose roof it holds comes down on whatever is under it. Gas swells in the rock; fire sets it off like a bomb. Carts wait on their rails to be sent along them.\n\n" +
                "Flame vents sputter before they blast. Crushers fall on whatever passes under them, then winch slowly back up. Mind the wires along the floor.");
            Info("Timber Prop", "timberprop", "A post holding up a stretch of loose roof. Strike it twice - it splits at the first - or let a blast reach it, and it creaks a moment before the roof comes down: lumps of rock that hurt whatever they land on, creatures most of all. Stand clear, or lure something under it.");
            Info("Gas Pocket", "gaspocket", "Trap and tool. A blister of mine gas in the rock. Fire sets it off - a torch held to it or thrown at it, a flame vent, a blast - and it hisses a moment, then blows like a bomb, rubble and all. One in a rubble wall is a way through without a bomb. Be well away when it goes.");
            Info("Mine Torch", "minetorch", "A torch in a bracket on the wall. Take it down and carry it: it lights the dark about you and burns a while before it is spent. Its flame sets off gas and lights a fuse. Throw it at a pocket of gas from a safe way off.");
            Info("Ore Cart", "orecart", "A cart of ore on a short rail. Nobody rides it: strike it, or throw something at it, and it runs along its rail, ramming whatever is in its way. Where the rail ends at rock, it smashes the rock - rubble too.");
            Info("Winch Lift", "winchlift", "A plank deck in a shaft, hung on ropes. Strike it and it carries you to the other end. Left empty, it goes back to wherever you are.");
            Info("Tripwire Charge", "tripcharge", "Trap. Blasting powder in the wall and a wire along the floor. Touch the wire and the fuse burns back to the charge - the spark shows how long you have - then it blows. Jump the wire, cut it with the blade, or trip it from afar with something thrown.");
            One("Miner", "miner", "A miner with a lamp on his helmet and a pick, gone strange down here. Once he has seen you he comes on, and he digs through earth to get at you. The pick goes up before it comes down. His helmet turns a stomp: use the blade.");
            One("Mine Rat", "minerat", "Fat, quick and never alone. Rats scurry about their floor and run at you when you come near, rearing before they bite. One blow kills one.");
            One("Kobold", "kobold", "It hangs upside down under the roof with a lamp too big for it and a sack of ore, and keeps its distance. Up goes a lump - then it lobs it where you stood; a miss breaks up on the floor. Three to a sack; then it stops to dig more. One blow.");
            Info("Flame Vent", "flamevent", "Trap. It sputters as a warning, then throws a column of flame two tiles high. It burns everything - creatures too - and lights a bomb left near it.");
            Info("Crusher", "crusher", "Trap. A block in the roof that drops when something passes under it, then winches slowly back up. Go while it is climbing.");
            One("Brute", "brute", "Slow until it sees you on its level; then it charges. Jump it: it runs into the wall and stands dazed. It takes more than one stroke.");
            One("Ember Bat", "emberbat", "A bat of the forges; Cindermaw calls them to its hall. It hunts as its cousins do - the wait, then the swoop - and it is the swoop that burns.");
            One("Forge Brute", "forgebrute",
                "It charges the whole width of its hall: jump it and let the wall stop it - dazed, it is yours, though rocks shake loose from the roof. " +
                "When it pounds the floor, fire comes up in five places: they glow first. Its leaps land with a wave along the ground - jump that too.");
            One("Cindermaw", "cindermaw",
                "A furnace toad, met by those who reach the mines late in a climb. When its throat glows, its tongue is coming - flat along the floor at the height of its mouth: jump it. " +
                "A tongue that hits the wall sticks there: strike the tongue, and you strike the toad. Its leap shakes the crushers out of the roof (it is not safe under them either), " +
                "it breathes fire at whoever stands at its lips, and it coughs up ember bats. Hotter at half its health, it does everything twice.");

            Place("Sunfall Cliffs",
                "The open face of the mountain, and a long way down. Nothing here can be crossed on foot: a chest by the first gate holds the glider. " +
                "Jump, then hold the jump button while you fall.");
            One("Mountain Goat", "goat", "Sure-footed and short-tempered. On its level it lowers its horns and paws the rock, then charges - and throws you hard, off the ledge if you stood near one. It pulls up at any edge itself. Into a wall, it is dazed. Two blows.");
            One("Wall Lizard", "walllizard", "Clings to the rock beside the climb. Pass in reach and its red frill fans out - then it springs at where you were. Missed, it lands on its back for a moment. One blow.");
            One("Marmot", "marmot", "Stands watch on a ledge. Seen, it puts its paws to its mouth and whistles - and the nearest hawk dives at you. Kill it before the whistle ends. Close up, it bites. One blow.");
            One("Hawk", "hawk", "Circles its perch, dives at whoever is below it, and climbs away again. Strike it at the bottom of the dive.");
            One("Storm Hawk", "stormhawk",
                "It circles out of reach. It dives - miss you, and it sits on the ground for a moment: strike then. It shoots fans of feathers, drops rocks that can be thrown back, " +
                "and sweeps the whole hall low: jump that.");
            One("Thunderhorn", "thunderhorn",
                "A storm ram, met by those who reach the cliffs late in a climb. When its horns crackle, marks of light appear on the floor - yours follows you for a moment, then stops: " +
                "walk off it before the bolt comes down. Calling the storm leaves it standing with its head hung: strike then. It bounds at you three times (keep moving, or run under it while it is high), " +
                "and if you stand close in front of it, it lowers its head and tosses you - step back. Half dead, more marks and more bounds.");

            Place("Frostdeep Hollows",
                "The ground is ice. You slide before you stop, so slow down before a ledge: hold the walk button. Cleats give your boots their grip back.\n\n" +
                "The cold freezes whoever it catches for a moment; a fur coat only lets it slow you.\n\n" +
                "Where the floor is pale green ice over a pit of spikes, keep running: thin ice holds you only while you do. The Ice Pick keeps you where you are in the wind - on your feet, hanging or climbing.");
            Info("Ice", null, "Not a trap, but it kills like one. On ice you slide before you stop, and a slide carries you off the ledge you meant to stand on. Walk near edges; cleats give your boots their grip back.");
            Info("Thin Ice", "thinice", "Trap. A sheet of ice over a drop. It cracks under weight and breaks if you stand on it about a second; run across without stopping and it holds. It freezes over again a few seconds later.");
            Info("Block of Ice", "iceblock", "Not a trap: a tool. Strike it with the blade and it slides until it meets a wall - running down whatever creature is in the way. One that drops into a hole fills it, a floor to walk over. A bomb shatters it.");
            Info("Snowdrift", "snowdrift", "Soft snow on the floor. A fall into it does no harm, however far - but you sink in and go slowly a moment (not in Sand Striders). A fox may lie hidden in one: look for the ears.");
            Info("Gust Vent", "gustvent", "Trap. A hole in the rock that blows a freezing wind on a beat. Snow whirls at its mouth first; then it pushes whoever stands in front of it along the floor. Harmless itself - it is the ice and what lies beyond that hurt. The Ice Pick holds you, on your feet or holding on; so do Heavy Boots, on your feet.");
            One("Snow Fox", "snowfox", "It lies hidden in a snowdrift, only its ears showing. Come near and it crouches, then springs at you (1). Jump it: it skids on and runs into the wall, dazed. Two strokes.");
            One("Penguin", "penguin", "Stands still until it sees you on its level; then it slides on its belly in a straight line - off ledges too - until a wall stops it. Jump it, or stomp it.");
            One("Walrus Hunter", "walrus", "A walrus on two feet in a parka, a bone blowpipe between its tusks. It keeps its distance and shuffles back if you come close. Cheeks puffed, pipe up - then an ice dart flies straight at where you stood. Step out of the line. Two strokes, or a stomp and a stroke.");
            One("Yeti", "yeti", "Holds its ground and lobs snowballs. They do no harm by themselves: they shove you and freeze you - next to a drop, that is harm enough.");
            One("Frost Bat", "frostbat", "A bat of the frozen caves. Killed, it freezes solid and drops as a chunk of ice you can pick up and throw.");
            One("Yeti King", "yetiking",
                "The king of the yetis, met by those who reach the hollows late in a climb. Snowballs in fans, a snow boulder that grows as it rolls (jump it early, or cut it down), icicles shaken loose above you, and a belly slide across the whole hall: " +
                "jump it, and the wall dazes him. His leap lands with a wave of ice. Never stand frozen in front of him: he runs in and punches. At half his health he is angrier and faster.");
            One("Rimecaller", "rimecaller",
                "A witch of ice. She floats just within reach of a jump and a stroke. When she points at the floor, a row of ice spikes runs at you: " +
                "frost glitters where each will come - jump between them. Her orb of ice bursts into shards wherever it breaks (cut it down first). " +
                "When she rises over you and hangs there, she is about to drop: step aside, and she kneels spent on the floor - that is your opening. Half dead, her spikes come from both sides.");

            Place("Sporegloom",
                "It is dark, and your lantern is small. The glowing mushrooms light the way - and the wide caps throw you high into the air and break your fall.\n\n" +
                "Spore clouds do no harm, but in one your left is your right. A spore mask makes them nothing.");
            Info("Bounce Cap", "bouncecap", "A wide glowing cap. Fall onto it and it throws you high into the air - higher with the jump held - and the fall does you no harm. A way up, and a light.");
            Info("Spore Cloud", "sporecloud", "What a puffshroom leaves. It does no harm: while you stand in it, and for a moment after, your left is your right. A spore mask makes it nothing.");
            One("Puffshroom", "puffshroom", "A walking mushroom that never bites. Come close and it swells, then bursts a cloud of spores - and it bursts when it dies. Bait the puff, step back, then strike.");
            One("Lurecap", "lurecap", "It looks like one of the mushrooms that light the way. Walk up to it and its glow turns red: it stands up and hops after you. Strike it while it still sits.");
            One("Jellycap", "jellycap", "A glowing cap that drifts under the roof, tendrils trailing - a light that moves. When it hangs right over you its tendrils blaze, then lash straight down to the floor. Stand aside. One blow.");
            One("Spore Ant", "sporeant", "An ant the fungus has taken: a little glowing cap grows out of its back and it staggers. Close by it doubles up, then lunges and bites. Kill it on the floor and its body sprouts a bounce cap.");
            One("Gloom Moth", "moth", "Drawn to your light. It never hurts you: it drinks the light, and while it flutters round your head your lantern shrinks. One stroke gives the light back.");
            One("Rot Heart", "sporeheart",
                "The rotten heart of the fungus forest, met by those who reach it late in a climb. It hangs from the roof and never moves, too high to reach from the floor. The bounce caps carry you up onto the platforms beside it: jump from there and strike, or throw things. " +
                "It answers with fans of darts, tendrils and spores.");
            One("Mycelord", "mycelord",
                "A great mushroom walking on its roots. Come near it and it lifts its cap: step out from under it before it comes down - " +
                "the slam drives the cap into the ground, and it stands stuck: strike then. From afar it lobs spore pods (cut them before a puffshroom grows out) " +
                "or breathes glowing spores that drift after you (outrun them, or cut them down). Half dead, more of everything, and every slam breathes spores.");

            Place("Gearworks",
                "Everything here turns. Belts in the floor carry you, the creatures and whatever lies on them: a jump starts where the belt has taken you. Heavy boots ignore them.\n\n" +
                "Saws run their rails for ever and cut creatures as gladly as you. They cannot be broken, only jumped.\n\n" +
                "The machines here obey switches. Strike one - blade, stone, arrow or blast - and an iron door opens for a few seconds, a coil goes dead, a belt turns round. " +
                "A switch struck by whoever carries the Spark Wrench stays as it was set: no Tinker comes to turn it back.");
            Info("Iron Door", "powerdoor", "A door of iron in a wall of bedrock; no bomb breaks it. Strike its switch and it rises - for a few seconds. It ticks as it waits and shakes before it drops: be through by then. It never crushes: it pushes you out.");
            Info("Switch", "powerswitch", "A lever on a post, wired to the machine nearest it. Strike it and the lever flips: a door opens, a coil goes dead, a belt runs the other way. A thrown stone works from afar.");
            Info("Rail Cart", "railcart", "A flat iron cart on a rail across a pit too wide to jump. Step on and it rolls you to the far end; left empty, it rolls back to the side you are on.");
            Info("Arc Coil", "arccoil", "Trap. Two iron posts; sparks crackle between them, then lightning runs low over the floor from one to the other. Get out from between them when the sparks crackle, and cross while it rests. It burns creatures too. A switch beside one kills it a while.");
            Info("Fast Belt", "conveyor", "A belt into a side vault, faster than you can run: no walking in against it. Strike its switch and it turns round and carries you in - mind the way out.");
            One("Tinker", "tinker", "A little clockwork mender with a wrench. It cannot bear a machine out of order: switch off a coil or turn a belt and it hurries to set it back. Up close it swings the wrench. One blow breaks it.");
            Info("Conveyor", "conveyor", "A belt in the floor. It carries whatever stands on it - you, creatures, a bomb. It does no harm by itself; it changes where your jump starts. Heavy boots ignore it.");
            Info("Saw", "sawblade", "Trap. It runs its rail back and forth for ever and cannot be broken: jump it. It cuts creatures as gladly as you, so a sentry can be led into it.");
            One("Sentry", "sentry", "A wind-up guard behind a shield: nothing gets through from the front. It turns slowly - jump over it and strike its back, stomp it, or lead it into a saw.");
            One("Scrap Beetle", "beetle", "It eats metal. A lit bomb nearby is a meal: it swallows the bomb, glows red and runs at you with the fuse still burning. Mind where you put a bomb down.");
            One("Drone", "drone", "A turret that hangs under the roof. When its eye turns red it has seen you: one slow bolt comes at where you stood. Walk on, or cut the bolt with your blade.");
            One("Clockwork Bat", "gearbat", "A bat of brass and iron plates, wound by a key in its back. It hunts as a bat does: up to you, a moment hanging back, then the swoop. Struck down, its wreck ticks and sparks - two seconds, then it blows up. Run, or throw it.");
            One("Cogwyrm", "gearwyrm",
                "A centipede of gears on a track round the hall. Only the head can be hurt; every segment is a saw. It runs the floor (jump against it, or dash through), spits bolts, " +
                "rolls up into a wheel nothing can hurt (run under it while it is high) - and dives head first into the floor, where it sticks. That is when you strike. " +
                "A segment drops off at every quarter of its health and rolls away as a saw.");
            One("The Foreman", "foreman",
                "An iron overseer, met by those who reach the machine hall late in a climb. When it pulls the lever on its back the belts stop and a row of presses rattles under the roof: " +
                "stand between them before they come down. Then the belts start again the other way, and it stands letting off steam - strike then. " +
                "When the magnet on its chest glows it pulls you in and brings its hammer down in front: run against the pull, or slip past to its back; the hammer sticks in the floor. " +
                "It also hurls gears. Half dead, a second row of presses between the first, and its hammer sends a wave along the floor.");

            Place("Sandsunk Tombs",
                "Sandstone, and sand that moves. Quicksand slows you and then swallows you: cross a pool in hops, never on foot.\n\n" +
                "Spear plates in the floor keep a steady beat: the tips show first. Cross between two beats.");
            Info("Quicksand", "quicksand", "Trap. Walking through it is slow, and whoever stays in it is pulled under, hurt and thrown back out. A jump gets you free - cross a pool in hops. It swallows bombs.");
            Info("Spear Plate", "speartrap", "Trap. Spears come up through it on a steady beat: the tips show first, then they stand for a moment. Cross between two beats, or jump it. Creatures are speared too.");
            One("Scarab", "scarab", "Small, quick and never alone. They run at you and, from a few steps off, crouch and pounce. One stroke each - but count them first.");
            One("Temple Cat", "templecat", "A basalt cat with a gold collar. Look at it and it is only a statue. Turn your back and it follows you; close by it meows, eyes blazing, and pounces. Turn and face it while it meows and it freezes to stone. Two blows break it.");
            One("Mummy", "mummy", "Slow and hard to put down. It throws a length of wrapping that drags you in, and its grab takes your gold, not your blood. Destroy it and the gold falls out again. A Warding Scarab keeps its hands - and its wrappings - off you.");
            One("Sand Worm", "sandworm", "A mound in the floor, and nothing but a blast hurts it down there. Come near and it rises to spit a clod of sand. Up, it can be struck.");
            One("Dune Queen", "dunequeen",
                "Her whole hall is quicksand. Three blocks of stone rise out of it - the only firm ground - and whatever she does breaks them, so no one stands still for long. " +
                "She breaches from below, spits, and calls her scarabs.");
            One("The Tomb King", "tombking",
                "A mummified king in a gilded mask, met by those who reach the tombs late in a climb. Three sarcophagi stand in his hall. He sinks into the sand and the lids rattle; " +
                "then the eyes of one mask glow - keep away from that one: he bursts out of it sweeping his khopesh, and stands dazed after. Strike then. " +
                "While he is under the sand, the coffin farthest from you spits sand at you - its lid shows a \"!\" first. " +
                "He throws his khopesh too, one each way - behind him is no shelter: each goes out high (stay on the floor) and comes back low (jump it). He flings his wrappings along the floor: caught, you are dragged " +
                "to him and he sweeps - jump them, or dash out when he shows \"!\". And he opens a coffin to let a mummy out. " +
                "Half dead, he bursts out of two coffins in turn, two coffins spit, and he throws twice - a pair each way each time, one high and one low.");

            Place("Shardlight Geode",
                "A hollow lined with crystal. Strike a cluster - or let anything strike it - and it rings, then bursts: shards fly to both sides and cut whatever they meet, creatures too. " +
                "A dampener makes you proof against them.\n\nLenses in the roof gather light on a beat and let it fall as a burning column: wait for the dark.");
            Info("Resonant Crystal", "crystal", "Left alone it does nothing. Struck - by a blade, a blast, a flying shard - it rings, and a moment later bursts: shards fly to both sides and up at a slant. Use it, or stand clear of it.");
            Info("Light Lens", "lightlens", "Trap. A lens in the roof gathers light on a beat - a thin line to the floor shows where - then lets it fall as a column that burns whoever stands in it. It cannot be jumped: wait for the dark.");
            One("Shardling", "shardling", "A crab grown over with crystal. It tucks in, then rushes; only the rush hurts. Its back is all points - it cannot be stomped - and broken, it comes apart into smaller ones.");
            One("Mimic", "mimic_gem", "It lies there looking like a gem, a pot or a crate. Reach for it and it shudders, then snaps. A truth lens shows a mimic red.");
            One("Bell Snail", "bellsnail", "It creeps along the roof, its shell a bell of crystal. Below it, near, it stops: the bell glows and a faint ring shows how far its note will go. Then the note - step out of the ring. Every crystal inside it rings too, and bursts. One blow, or anything thrown.");
            One("Glint", "glint", "A bat of living prism. It keeps its distance and shoots light: a thin line reaches for you, locks, and a moment later burns. Step out of the line once it has locked.");
            One("The Facet", "facet",
                "A colossus too big for its hall: only its fists come down, and their shell turns every stroke. What breaks a shell is crystal - a shard from the clusters in the floor. " +
                "A cracked fist lies open: every blow on it is a blow on the Facet. Its light bends off the crystals like off mirrors.");
            One("The Cantor", "cantor",
                "A hunched colossus of geode rock grown over with amethyst, that sings - met by those who reach the geode late in a climb. It throws chunks of amethyst at you (keep moving: " +
                "where one lands, a crystal stands), and it stamps and crystals grow out of the floor about you. " +
                "When the hollow in its chest glows it is gathering its voice: get clear of the crystals - when it sings, every one of them rings and bursts. " +
                "Their shards cut it too, so ring one beside it first. While it sings its chest is open and every blow counts double. " +
                "Stand close in front of it and it leans back, then falls flat on its face: step back or slip behind it, and strike while it lies there.");

            Place("Drowned Grotto",
                "Caves the sea comes into. Every hollow of the floor holds water, and the tide rises and falls in each pool on a beat of its own. " +
                "In the water you swim: jump or up to rise, down to dive, jump again with your head out to leap clear. A fall into water does no harm.\n\n" +
                "Under the water your breath runs out - the bubbles over your head count it - and then the water hurts. Flippers make you quicker in it, a diving helm makes a breath last.");
            Info("Water", null, "Not a trap, but it can drown you. Your head under the surface spends your breath; above it, the breath comes back at once. With none left, the water hurts every moment you stay under. The tide brings it higher, then lets it fall.");
            Info("Whirlpool", "whirlpool", "Trap. It turns at the bottom of a pool and drags swimmers towards its eye - swim against it and you get away. The eye wrings you and throws you up. Now and then it slackens: the time to swim past.");
            One("Piranha", "piranha", "It cares nothing for you on the bank. Come into its water and it sees you: a shiver, then a dart, and only the dart bites. One stroke. The ebbing tide leaves it flopping on the rock.");
            One("Jellyfish", "jelly", "It drifts, and it stings whoever touches it. One stroke bursts it - but strike it from the water and the shock comes up your blade. Strike from the bank, or throw something.");
            One("Crab", "crab", "On the bank and on the bottom of the pools alike. It raises its claws, then rushes you sideways. Its shell turns a stomp: use the blade, twice.");
            One("Leech", "leech", "It hangs in the pockets of air like a strand of weed. Pass under it: a shiver, and it drops. On you it drinks - a bite, and another if it is still there five breaths later. Dive, jump, or take a knock to shake it off. Missed, it crawls the floor and springs. One blow.");
            One("Deepjaw", "deepjaw",
                "A great anglerfish with a lantern on its brow, in a flooded pit. Under the water nothing reaches it. Its lantern breaks the surface where it will leap - through where you stand - and a leap that ends on a bank leaves it stranded and flapping: strike then. " +
                "It charges the water (be out of it), spits, calls up its jellyfish, and raises the water over the banks to hunt you in it: the ledges high on the walls stay dry.");
            One("The Kraken", "kraken",
                "A great coral-red octopus come up out of the sea, met by those who reach the drowned caves late in a climb. It spits great bubbles that drift after you: two strokes burst one - " +
                "but let one touch you and you are caught inside it: jump, again and again, to struggle free - it brings an arm down on a caught one at once. When it raises an arm, its shadow falls on the floor before it: " +
                "get out from under it (a jump will not do) - and strike the arm while it lies there, for that is the Kraken too. When it draws an arm back low, it lashes it out along the floor: jump that. " +
                "Its ink hangs in the air and slows whoever wades through it.");

            Place("Briarwood Canopy",
                "A forest grown over the caves, so thick its crowns are a floor of their own. Here the way goes up, not down: you start at the roots and climb to the light.\n\n" +
                "Vines hang from the branches. Jump at one holding up and you catch it; hold left or right to swing, up or down to climb, and jump to let go and fly off the swing. " +
                "Where the way crosses a pit of thorns, a vine is the only way over. Vine Grip from Tam makes your swing stronger; Briar Gloves blunt every thorn.");
            Info("Vine", "vine", "Not a trap: a way across. Stretched level over a drop: jump up into it to hang from it (falling onto it, hold up), go hand over hand with left and right, jump to let go with a hop, down to drop. Blow away what it is tied to and it falls.");
            Info("Bramble", "bramble", "Trap. A knot of thorns on the floor that scratches whoever walks into it (1). A stroke of the blade, anything thrown or a bomb cuts it down - but it grows back a few seconds later.");
            Info("Snapjaw", "snapjaw", "Trap. A great flower open on the floor. Step on it and it trembles, then snaps shut on whatever stands there (2). Jump clear while it trembles, or strike it first and it bites at nothing. A bomb tears it out.");
            One("Monkey", "monkey", "It keeps its distance and lobs nuts at you (1). Come close and it runs. One stroke.");
            One("Briar Shrike", "shrike", "A grey bird with a black mask and a hooked beak. It flits about until it sees you, then lines up beside you, hovers a moment and darts straight at you. Only the dart hurts. One stroke.");
            One("Leaflurk", "leaflurk", "A chameleon the colour of the leaves: you can hardly see it until it sees you (a Truth Lens shows it plainly). Its tongue lashes out a long way at the height of your chest - duck it, or jump it. Two strokes.");
            One("Flying Squirrel", "flyingsquirrel", "It hangs under the boughs. A screech - then it glides down the line to where you stood, once, and never steers. After that it stays on the ground and bites like a snake, rearing first. One blow.");
            One("Hedgehog", "hedgehog", "It waddles its floor. Come near and it bristles - a blade glances off its front then - and fires three spines in a fan. Duck the low one. Then it sags for breath. Its back hurts the foot that lands on it. Two strokes.");
            One("The Monkey King", "monkeyking",
                "The canopy's monkey grown big and lordly: a gold circlet, a cape of leaves. When he crouches he springs up into the canopy and hangs there by his tail - leaves fall where he will drop: run off the mark. He sits dazed after the landing: strike him then. " +
                "From up there he also hurls big fruit at you, one after another (keep moving); on the floor he bounds at you three times (move once he is in the air), and he hoots the monkeys down. Wounded, he dives twice.");
            One("The Elderbark", "elderbark",
                "An ancient tree that fills its hall and never moves, met by those who reach the canopy late in a climb. Its bark turns every blow. It fights with its roots: the floor cracks where spears will burst up (step off), " +
                "a long root rears over you and comes down along the floor (get behind its base, or jump the wave past its tip), a ripple of short roots runs from wall to wall (jump it). It shakes pods out of its crown and roars a gale at you: walk into the wind. " +
                "Every few moves it is spent - the heartwood knot low on its trunk splits open and glows: strike it there.");

            Place("Waxhive",
                "A hive as big as a mountain, its comb grown into the rock and warm as a kitchen. Bees built it; something else has been eating it.\n\n" +
                "Honey glazes the comb walls. Jump at one holding towards it and you stick: up and down climb, slowly, and a jump leaps you off. " +
                "Where a wall of comb is too tall to jump, the honey is the only way up. A Beekeeper's Veil keeps every drop of honey off you, and the moth's silk cannot slow you; Comb Hooks from Tam make you climb faster.");
            Info("Honey Wall", "honeycoat", "Not a trap: a way up. Jump at it holding towards it and you stick. [up] / [down] climb, [jump] leaps off, away from the wall. At the top, [up] pulls you over.");
            Info("Honey Puddle", "honeypuddle", "Trap. Honey on the floor: you wade through it at half speed. The puddles a glob leaves dry up after a while.");
            Info("Full Comb", "dripcomb", "Trap. A cell of comb under the ceiling, full of honey. Pass under it and it swells, then a glob drops (1) and leaves a puddle. It fills again. Anything thrown, the blade or a bomb breaks it.");
            One("Worker Bee", "bee", "It flits about until it sees you, then lines up beside you, hovers a moment and darts straight at you. Only the dart hurts. One stroke.");
            One("Honey Grub", "honeygrub", "A fat larva gorged on honey. When it sees you on its floor it curls into a ball and rolls at you, fast, until it hits a wall: jump it. It lies dizzy after. Two strokes; it bursts into a puddle of honey.");
            One("Stinger Bee", "stingerbee", "It keeps its distance. The tail curls forward and glows - then the sting flies straight where it aimed. Two stings and it is spent: it sits on the floor for breath. One blow.");
            One("Hive Beetle", "hivebeetle", "Only its feelers show, poking out of the wax floor. Step onto it and it heaves up with its claws raised, then bites - step off. After the bite it sits out for breath: one blow then. In its hole only a blast reaches it.");
            One("Soldier Bee", "soldierbee", "A bee twice the size of a worker, hanging over its patch of the hive. Pass under it and it shivers, then plunges straight down sting first - step out from under it. Its sting sticks in the floor a moment: strike it then. Two strokes.");
            One("The Hive Queen", "hivequeen",
                "The mother of the hive, hanging over her hall out of reach. When she draws up and shivers she stoops at you: run off the spot. Her sting sticks in the floor - the time to strike. " +
                "She drops honey over you and to either side (step into a gap, and mind the puddles), calls her workers and looses a fan of stingers. Wounded, she stoops twice.");
            One("The Waxmoth", "waxmoth",
                "A wax-moth grub as long as a cart, met by those who reach the hive late in a climb. When it rears and eats its way into the comb, the floor cracks under you a moment later: get off the crack before it bursts up. It lies dazed after - strike it. It spits sticky silk that slows. " +
                "It has two lives. When the grub's strength runs out it spins a cocoon nothing can hurt and comes out a moth at full strength: it swoops (it sits spent on the floor after) and sheds wing dust that sinks - inside it left and right swap.");

            Place("Cinderfall Caldera",
                "The mountain's heart: a crater of black basalt, and lava where the floor should be. Here the way goes up, not down: you start at the bottom and climb.\n\n" +
                "Lava costs two hearts and throws you up out of it - land on stone, or it takes two more. Anything thrown in is gone in a puff: a rock, pot or crate leaves a crust to stand on that sinks a few breaths later, a bomb goes off where it went in. " +
                "Where a river of lava is too wide to jump, a pumice raft is the way over. In Obsidian Boots you walk on the lava itself; a Fire Cloak keeps lava vents and burning ground off you, though not a fall into the lava. Frost flasks freeze a bridge over it. " +
                "Ember bats and fire toads have come up from the mines.");
            Info("Lava", null, "Not a trap, but worse than one. Fall in and it costs two and throws you up out of it: steer for the bank. Creatures that cannot bear it burn at once. A thrown rock, pot or crate leaves a crust to stand on for a few breaths; a frost flask a bridge three cells wide for a while longer; a bomb goes off at the surface.");
            Info("Lava Vent", "lavavent", "Trap. A crack in the floor that glows and bubbles a while - then throws a column of lava straight up (2). Off it while it bubbles. It lights a bomb. A Fire Cloak keeps it off you.");
            Info("Pumice Raft", "raft", "Not a trap: a way across. A slab of light, holed rock riding half-sunk in a river of lava, red where the lava licks it. Step on and it carries you to the far bank; left empty, it drifts back.");
            One("Fire Salamander", "salamander", "It drifts under the lava where nothing reaches it. Then its head comes up, its throat swells - and it spits a glob of magma in an arc at where you stood: step off. While its head is out, one blow.");
            One("Magma Scorpion", "scorpion", "Plates of basalt and a molten sting. It walks its floor; come near and it stops, draws its tail up high and the sting blazes - then strikes forward over its head. Step back. Lava does not burn it. Two blows.");
            One("The Cinder Tortoise", "cindertortoise",
                "A tortoise as big as a cottage with a volcano on its back. Its shell turns every blow: only its head counts, when it lies on the floor. It rears a foot and stomps - a wave runs along the floor both ways: jump it. " +
                "Its crater glows and marks light up round you: step off them before the lava bombs come down. After an eruption it lies spent, head on the floor - strike it then. " +
                "Its crater empty, it walks to the lava at the side of its hall and drinks, head down: strike it there too. Stand close in front of it and it pulls its head into its shell - then its neck shoots out along the floor: step back. Its neck lies on the floor after: strike it. " +
                "A bomb hurts it any time. Wounded, it stomps twice and throws more bombs.");
            One("Ashwing", "ashwing",
                "A bird of flame, met by those who reach the caldera late in a climb. It circles over you. When it shivers in the air it stoops at you and skims the floor, leaving fire: run on along the floor, and strike it where it sits after, in front of its fire. " +
                "It draws its wings back and throws a fan of embers where you stand: keep running. White-hot, it climbs high and follows you along the hall; when it stops, a mark glows under it - get off it, it falls like a stone, and jump the wave of flame its crash sends both ways. It sits where it fell: strike it. It has two lives: when its strength runs out it falls into a heap of ash nothing can hurt, and a moment on it is reborn burning blue, at full strength and with moves all its own: a starfall onto every other cell around you (step into a gap, then back), a lance the length of the hall (a line of sparks shows the height - low, jump it; high, stay down), and three shades of blue fire that stoop head first one after another before it does (run off each). It comes down spent after each: strike it.");

            Place("The Mirrormere",
                "A moonlit marsh over a still lake - and under the lake its reflection, upside down, where the stars still move. Drop through a gap in the lowest floor and you come up out of the lake in the world below, as fast as you fell; fall straight and it throws you back up, so steer onto the ground beside the gap.\n\n" +
                "The two worlds are the same but for their mirror gates: a wall from floor to roof in one is open in the other. Where a wall shuts your way, cross over. The way out is always in the world below. " +
                "The moon lamps of the marsh are only light; their reflections below send out waves of light. A Moonsilk Veil keeps the waves off you; a Quicksilver Lens shows the other world faintly over this one.");
            Info("Moon Lamp", "moonlamp", "Trap, of a kind. A stone lamp in the marsh - harmless. Its reflection under the lake, when you come near, flickers and shows a faint ring: then a wave of light spreads out to that ring (1). Step out of the ring. Break the lamp above with something thrown and its reflection goes out. A Moonsilk Veil keeps the waves off you.");
            One("Silver Heron", "heron", "It stands in the shallows fishing, and never strikes. But under the lake its shadow stands where it stands. Strike the heron and its shadow reels; kill it and the shadow is gone too. Two blows.");
            One("Shadow Heron", "shadowheron", "The heron's reflection, and not as gentle. Come along its floor and it draws its neck back - then lunges two cells at you, beak first, and walks back to its place. Step back out of reach. Two blows; a blow on the heron above stuns it.");
            One("Mirror Swallow", "swallow", "It loops about where it woke. When it stops dead it has marked where you are: it darts there a moment later. Step aside. A dart into the lake comes out of the other world. One blow.");
            One("Hanging Glass", "moonglass", "A small oval mirror on a silver chain, an eye in the glass. When the glass flashes white it throws a bolt of light at where you stood. A blow or anything thrown breaks it.");
            One("Moon Koi", "koi", "It lives in the lake's face at the gaps in the lowest floor. When the face ripples, it leaps - out on your side, over, down through the lake and out of the other world - and bites along the way. Step back from the gap. A leap that comes down on rock leaves it flopping there, harmless, before it hops back to its gap: strike it then. Out of the water it can be struck; under it, never. Two blows.");
            One("Moon Rabbit", "moonrabbit", "A white rabbit with a pestle, hopping after you. Close by, it lifts the pestle high - and slams it down: a ring of light runs along its floor two cells either way. Jump it. It can be stomped. Two blows.");
            One("Mirth and Mourn", "moonspirit",
                "Two spirits of the lake, faceless under great cowls - the laughing white one in the moonlit world, the sorrowful dark one in the world below. Their hall has no ground: you stand on the lake's face, hard as glass, and stay in the world you are in until they take you. After each move the one you fight sinks low and keeps still for a moment: strike then. Touching them does no harm. " +
                "First the white one. It rains light: orbs shiver under the ceiling, then fall straight - stand between them. It fans light from its eyes: slip through. It fades and comes back over you, and a pillar of light falls under it: step out. From under the lake the dark one sends orbs of darkness down through its side of the glass: they burst up out of yours and come down where you are. " +
                "Halfway, hands of shadow take you down through the lake. Now the dark one: three blades of night called up over it and thrown at you, one after another, each aimed at where you stand - jump out of its line as it comes, or run. Fingertips break through the glass under you: move on before the hand claws up. Nightfall: three orbs of darkness are tossed high and come down about you - step off where they fall. Above, the white one sings, and the moon lamps below go one after another, in time: stand between two of them. " +
                "Beat it, and light lifts you back up - the dark one rises out of the glass beside the white, and the two glide into one, half laughing, half sorrowful. It rises under the ceiling and sweeps the hall wall to wall and back, letting fall light as it goes - stand between, then step over as it comes back. It brings the blades, five now and faster, breaks off its horns to fly out and back - one low, one high - and sends a row of hands clawing up along the floor, fingertips first: stand in a gap of the row, or jump it. After each move it slips away a few steps before it rests.");
            One("Nnarb", "reflection",
                "You, stepped out of the lake - darker. Met by those who reach the Mirrormere late in a climb, in a bare hall. It fights the way you do. It runs in and draws its blade back: step back. It lobs a lit bomb at you: run from the blast. " +
                "It takes aim with its sling, following you, then holds still: a stone flies - jump or step aside - and it aims again for a second. It shoots from a distance: come close and it leaps back - again and again - and its stones keep coming, even from the air. It leaps onto where you stood, three times running: keep moving. Stomp it a third time in a row and it cuts straight up at you. " +
                "Swing at it while it waits and it dashes away, as you can - strike in the moment after one of its moves. " +
                "At half its strength it breaks the mirror: cracks run along the floor, it shatters, and you and it fall through to the same places in the world below, where the fight ends. " +
                "There it crouches and dashes along the floor blade first: jump over it. It climbs a rope, swings over you and hangs - and two shadows of it hang beside it: one after the other each shows a \"!\" and dives at where you stood then, cutting as it lands - be gone from the spot, or dash through it as it comes. Then it drops, and where it lands two more shadows spring out and run along the floor both ways to the walls, blades levelled: jump them. It raises the hammer of the old signs and leaps straight up; at the top it shows a \"!\" and dives at where you stand then, bringing the hammer down as it lands, and waves of shadow run out along the floor both ways: be off that spot as it dives, then jump the waves. It shoots four sling stones, one after another, leaping back if you close in: jump each.");

            Place("The Stilled Hours",
                "A tower where time has stopped: sandstone and gold, built round a clock that no longer turns. Here the way goes up, not down: you start at the bottom and climb.\n\n" +
                "Over its gaps stand bridges of tick blocks, two kinds that take turns on the beat - the gold ones there while the night ones are gone, then the other way. A block about to go blinks first; whoever stands on it when it goes falls. " +
                "Pendulum blades swing from its ceilings down to the floor under them. And somewhere behind you walks your own echo, three seconds late. A Pocket Watch makes the tick blocks blink twice as long before they go; an Hourglass Charm stops the sand wraiths from rising again and keeps your echo away twice as long.");
            Info("Tick Block", "tickblock", "Trap, of a kind: a way over. Blocks of sandstone with a clock face, two kinds - gold and night - that take turns on the beat of the clock: one kind is there, the other gone, every second and a half. A block about to go blinks. Stand on one when it goes and you fall. It never comes back into anyone: it waits for its cell to be clear. A Pocket Watch makes them blink twice as long.");
            Info("Pendulum", "pendulum", "Trap. A crescent blade of night on a gold chain, swinging on a steady beat from the ceiling down to just over the floor under it, a whoosh at the bottom of each swing (2, and a shove the way it swings). Time the run under it, or dash through.");
            One("Moment Moth", "hoursmoth", "A moth of night and gold. It drifts where it hangs about; near it, it shows a \"!\" and the spot where you stand is set - then it turns to light and streaks straight there, a moth again on the spot, its wings sweeping (1). Off the spot by then, it misses. As light nothing touches it. After its sweep it hangs dazed a moment, wings down: strike it then. One blow.");
            One("Sand Wraith", "sandwraith", "A hunched shape of running sand with two cold lights for eyes. It walks its floor and, close by, shows a \"!\" and lunges claws first (1). Struck down it falls into a heap of sand - its eyes still lit in it - and a moment later it stands up again, whole. Stomp the heap, or blow it up, and it is gone for good. An Hourglass Charm keeps it from rising again.");
            One("Minute Spider", "minutespider", "A spider of night with an hourglass in its body, hanging on its thread. When you pass under it, it shows a \"!\" and drops straight down (1), waits on the floor a moment, then climbs back up. Don't stop under it. One blow.");
            One("Star Orb", "starorb", "A little sphere of night that wanders a loop about its place, leaving a streak of light that stands still in the air a while behind it. The streak hurts (1); the orb itself does not. Two blows.");
            One("Echo", "echo", "You, three seconds ago - faint and cold, walking where you walked. Where you swung three seconds before, it swings now, a \"!\" over it first: don't stand where you struck. Touching it does nothing. A blow scatters it for eight seconds - sixteen, with an Hourglass Charm.");
            One("The Hourless", "hourless",
                "A tall figure of sand under a hood of night, the halo of the twelve hours behind its head, and after it, faint, itself a moment ago. Every move shows a \"!\" over its head first; touching it does nothing. " +
                "It leaps and comes down, and a wall of sand runs out along the floor both ways: dash through it. It stands a moment after: strike it. " +
                "It throws a time bomb that turns as it flies - three when it is hurt - one where you are, the others ahead of you and behind. On the floor each shows the reach of its blast, then bursts into a ring where time stands still: inside, you are frozen; cold knives go into the ring from above, and one each side flies level the length of the hall. Be out of the ring before it bursts, and jump the level knives. " +
                "A faint clock face shows behind it and its hands sweep round from its chest - the long gold one slow, the short night one quick, the other way. Keep out of their reach, or dash through; a pebble that meets a hand is knocked away. " +
                "Arms up, it brings little hourglasses down from the ceiling one after another round you, a star of light on the floor where each will land: keep running, and read the stars when you turn. After the rain it is spent a moment: strike it.");
            One("Aeon", "aeon",
                "The serpent of time, a ring with its tail in its mouth that never lets go. Met by those who reach the tower late in a climb. It hangs in the middle of its hall, turning, and works light, stars and time. Every move shows a \"!\" first. " +
                "The hole in its ring goes dark and becomes a well that draws you in - running against it you go at half speed - while eight stars go out from its rim and wind back in, sweeping the floor (1). Then the well bursts and stars shoot straight out all round (1): be far enough out, or between two of them. " +
                "The well opens in its middle and it spins up; three great stars - gold, blue, rose - are born in it and flung out, and go round it, each on its own orbit, widening as it drifts after you; their low pass runs along the floor (1): jump one as it comes, or dash through it when two cross. At the end (\"!\") they blink as they go round and burst where they are (1): be clear of them. " +
                "The well opens and the poles of its ring light up; then two beams of light burst out of it both ways and turn slowly round it, the one on your side going down and sweeping the floor (1): run ahead of it, or dash through the beam as it comes. Spent, it falls like a stone and lies dazed on the floor a moment: any blow lands then. " +
                "Its well turns white and eight motes of light drift slowly round it; then they flash white-hot, each set on where you stand, and all rush there (1): be off that spot. " +
                "It lets go two small black holes either side and shoots stars at them, each slung round its hole, up over where you stood when it was shot and straight down on it (1): keep moving. " +
                "It never rests: a moment, and the next move. It bobs on a beat, from high over the hall down to a jump over your head and back, every seven seconds. Its body takes no blows - only its core, while it is open in a move: jump and strike it at the low of its bob (1); whip back one of its stars as it comes and it flies into the core (2) - but not the great stars of its orbits; a bomb or a thrown thing (1). At half its strength it leaves what it was doing, rises and roars - nothing hurts it then - and draws its stars back; its well becomes an eclipse, and from then on everything it throws goes faster.");

            Place("Wyrmgut",
                "The belly of a great worm, asleep under the mountain: walls of wet flesh, floors of it, bone for its hardest rock, and no torch anywhere - only your own light. The way goes down.\n\n" +
                "Its gates are walls of muscle that breathe: open a while, a twitch, then shut tight. Go through while one is open; shutting, it only pushes you back out. " +
                "Carpets of soft villi lie on its floors - stand on one and the hairs stand up stiff, then wrap your feet and squeeze.");
            Info("Breathing Wall", Gut.WallId, "A wall of muscle between a roof and a floor of bone; no bomb breaks it. It breathes on its own beat: open for two seconds, a twitch (still open - the warning), then shut for a second and a half. Go through while it is open. Shutting, it pushes whoever is in the gap back out to their side - it never crushes, never hurts. Two side by side are never shut at once.");
            Info("Villi", Gut.VilliId, "Trap. A carpet of soft hairs on the floor. Step on it and the hairs stand up stiff, a \"!\" over them: jump or walk off now and nothing happens. Stay, and they wrap your feet, hold you a moment and squeeze (1). A stroke of the blade cuts them down for a while; a bomb tears them out.");
            One("Tapeworm", Gut.TapewormId, "A pale worm of flat segments, in a hole in the floor - only the pucker of the hole shows. Come near along its floor and it peeks out, rears back in a hook with a \"!\" over it, and lashes out flat along the floor two cells your way (1). It lies out a moment after: one blow then. Down its hole only a bomb reaches it.");
            One("Egg Fly", Gut.FlyId, "A big green-black fly that hangs about under the roof. It never bites: it goes down to a floor below it, lays an egg and flies back up. One blow.");
            One("Fly Egg", Gut.EggId, "An egg fly's egg on the floor. It cracks, and a few seconds after it was laid a maggot comes out - unless you break it first (a blow, a stomp, anything thrown).");
            One("Maggot", Gut.MaggotId, "Out of a fly egg: it crawls after you along its floor and, close by, rears its head with a \"!\" and bites (1). One blow, or a stomp.");
            One("Macrophage", Gut.MacrophageId, "A pale heap of a cell crawling the floors, two small eyes, the leavings of its meals in it. It eats what is thrown at it - a rock goes into it, and a moment later comes straight back at you. A bomb it swallows goes off inside it, and that is the end of it. Close by it draws itself up with a \"!\" and flings an arm of itself out along the floor (1). Three blows.");
            One("Spurting Vein", Gut.VeinId, "A living vein grown out of a wall just over the floor, beating. Stand on its floor in front of it and it swells with a \"!\" and spurts a jet of blood straight along the floor to the first rock (1, and a shove): crouch under it, or jump it. One stroke cuts it open.");
            One("The Scolex", "scolex",
                "A great tapeworm queen under the floor of her hall, a crown of hooks on her head; only her three holes show. A \"!\" over a hole and it quivers: she bursts up out of it - get off it. " +
                "She rears back with a \"!\" over her head and lashes out low along the floor towards you: jump it, or be out of her reach. After the lash she lies out along the floor, hooks slack - strike her then; your blows count only then, a bomb whenever she is out of her holes. " +
                "Each blow sheds a segment of her that inches after you; close by it humps up with a \"!\" and bites (1) - step back - then lies flat a moment. Two blows break it. Wounded, now and then her tail comes up out of another hole first and lashes (1) - then her head, a beat later.");
            One("The Wyrmheart", "wyrmheart",
                "The great heart of the sleeping worm, hung from the roof of its chamber by its vessels; met by those who reach Wyrmgut late in a climb. Its body takes no harm. Every move comes with a \"!\". " +
                "It draws in and beats: a wave of flesh runs along the floor both ways - jump it. A vein on one of the walls swells with a \"!\" and shoots a stream of blood that flies across the chamber: crouch under it or jump it. It lets white blood cells loose. It flings clots onto where you stand and either side: step into a gap. " +
                "It draws blood back into itself and you with it - then beats at once. " +
                "After every three moves it hangs spent and one of its four valves opens, a flap hanging down to the floor: strike the flap. Break all four valves. Wounded, it beats twice, jets low then high, and twice at most it stops - the chamber goes dark - then beats three times running; after that it hangs spent longer, two valves open.");
            One("White Blood Cell", Gut.CellId, "A pale cell with a purple heart, drifting slowly after you once it has seen you. Close by it stops, squashes stiff with a \"!\" over it, then swells to twice its size for a moment - the swollen body hurts (1). Then it slumps, tired: strike it then. Two blows.");

            Place("The Sunken Vault",
                "The last hall, under all the others: bare stone, no traps, nothing alive but its keeper. The Sunstone is here - in his chest.");
            One("Eclipse King", "eclipseking",
                "First a shell: a beast of black stone with the Sunstone's light in its cracks. A breath of fire out of its chest (jump it), a charge that leaves its horns in the wall (dash through it), a leap with a wall of light along the floor (dash through that too). " +
                "Break the shell and the hall goes dark: what was inside rises - pure light, out of the blade's reach, with two hands of its own. A column of light walks the hall (nothing shelters you - dash through it), a hand comes down on you, both sweep the floor until they meet (jump them), the stone bursts, and it vanishes to come back over your head. " +
                "With its horns stuck, and each time the light sinks to the floor after a move, its chest is unguarded: every blow of yours counts double.");
            // pictures for the pages that have no creature or trap to show: every place a view of its own stone,
            // and the two things that are part of the floor
            foreach (var pg in l)
            {
                if (pg.place && TileSets.TryGetValue(pg.name, out var set)) pg.art = "scene:" + set;
                else if (pg.name == "Spikes") pg.art = "Tiles/Mossroot/spikes";
                else if (pg.name == "Ice") pg.art = "Tiles/Frost/dirt_15_0";
                else if (pg.name == "Water") pg.art = "Sprites/Props/bubble";
                else if (TrapArt.TryGetValue(pg.name, out var art)) pg.art = art;
            }
            return l;
        }

        /// <summary>
        /// Traps shown by a picture of their own rather than by whatever their prefab happens to draw first (an
        /// arrow trap's prefab starts with the little mark that says it is loaded, not with the trap).
        /// </summary>
        static readonly Dictionary<string, string> TrapArt = new Dictionary<string, string>
        {
            { "Arrow Trap", "Tiles/Mossroot/trapblock+Sprites/Traps/arrowtrap_armed" }, { "Stalactite", "Sprites/Traps/stalactite" }, { "Rotten Platform", "Sprites/Traps/crumble" },
            { "Rock Dropper", "Sprites/Traps/dropper" }, { "Flame Vent", "Tiles/Common/ventblock" }, { "Crusher", "Sprites/Traps/crusher" },
            { "Saw", "Sprites/Traps/saw" }, { "Spear Plate", "Sprites/Traps/spear_2" }, { "Resonant Crystal", "Sprites/Traps/crystal_0" }, { "Light Lens", "Sprites/Traps/lens" },
            { "Whirlpool", "Sprites/Traps/whirlpool_0" }, { "Vine", "Sprites/Traps/vinerope" }, { "Bramble", "Sprites/Traps/bramble_0" }, { "Snapjaw", "Sprites/Traps/snapjaw_0" },
            { "Thin Ice", "Sprites/Traps/thinice_0" }, { "Block of Ice", "Sprites/Traps/iceblock" }, { "Snowdrift", "Sprites/Traps/snowdrift" }, { "Gust Vent", "Sprites/Traps/gustvent_1" },
            { "Timber Prop", "Sprites/Traps/timberpost_0" }, { "Gas Pocket", "Sprites/Traps/gaspocket_0" }, { "Ore Cart", "Sprites/Traps/orecart" }, { "Winch Lift", "Sprites/Traps/winch_0" }, { "Tripwire Charge", "Sprites/Traps/tripcharge_0" },
            { "Iron Door", "Sprites/Traps/powerdoor" }, { "Switch", "Sprites/Traps/switch_1" }, { "Rail Cart", "Sprites/Traps/railcart" }, { "Arc Coil", "Sprites/Traps/coilpost_1" }, { "Fast Belt", "Sprites/Props/conveyor_0" },
            { "Honey Wall", "Sprites/Traps/honeycoat_2" }, { "Honey Puddle", "Sprites/Traps/honeypuddle" }, { "Full Comb", "Sprites/Traps/dripcomb_0" },
            { "Lava", "Sprites/Traps/lavatop_0" }, { "Lava Vent", "Sprites/Traps/lavavent_1" }, { "Pumice Raft", "Sprites/Traps/raft" },
            { "Tick Block", "Sprites/Traps/tickblock_0" }, { "Pendulum", "Sprites/Traps/pendulumblade" },
            { "Breathing Wall", "Sprites/Traps/breathwall_3" }, { "Villi", "Sprites/Traps/villi_0" },
        };

        /// <summary>Which tiles each place is built of (the name of its tile set).</summary>
        public static readonly Dictionary<string, string> TileSets = new Dictionary<string, string>
        {
            { "The Mountain", "Sunfall" }, { "Mossroot Caverns", "Mossroot" }, { "Emberdeep Mines", "Emberdeep" }, { "Sunfall Cliffs", "Sunfall" },
            { "Frostdeep Hollows", "Frost" }, { "Sporegloom", "Sporegloom" }, { "Gearworks", "Gearworks" }, { "Sandsunk Tombs", "Sandsunk" },
            { "Shardlight Geode", "Geode" }, { "Drowned Grotto", "Grotto" }, { "Briarwood Canopy", "Briarwood" }, { "Waxhive", "Waxhive" }, { "Cinderfall Caldera", "Caldera" }, { "The Mirrormere", "Mirrormere" }, { "The Stilled Hours", "Hours" }, { "Wyrmgut", "Wyrmgut" }, { "The Sunken Vault", "Vault" },
        };
    }
}

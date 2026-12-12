using UnityEngine;

namespace Gloomdelve
{
    [CreateAssetMenu(menuName = "Brindlemoor/Area Config", fileName = "Area")]
    public class AreaConfig : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Mossroot Caverns";
        public int areaNumber = 1;
        public TileSet tiles;
        public string musicId = "area1";
        public Color cameraBackground = new Color(0.07f, 0.05f, 0.05f);

        [Header("Layout")]
        public int roomsX = 4;
        public int roomsY = 4;
        [Tooltip("Outdoor area: open sky above the top rooms, sky backdrop, trees, no ceiling border.")]
        public bool outdoor;
        [Tooltip("Open air (Briarwood Canopy): no earth between the rooms. Earth is kept only as islands - a top face and two rows under it, an underside - everything else opens to a forest backdrop; no back wall, no border but the floor.")]
        public bool openAir;
        /// <summary>Its levels lie under the open sky (the cliffs of Sunfall, the canopy of Briarwood): no walls to hang a torch on.</summary>
        public bool UnderSky => outdoor || openAir;
        [Tooltip("Empty sky rows added above the rooms (outdoor only).")]
        public int skyRows = 7;
        [Range(0, 1)] public float treeChance = 0.25f;

        [Header("Path shape (which way the level leads)")]
        [Tooltip("0 = classic: enter at the top, leave at the bottom, the path only goes sideways and down. Above 0 the path may also climb: relative weight of a step UP.")]
        public float pathUp = 0f;
        [Tooltip("Relative weight of a sideways step (only used when Path Up > 0).")] public float pathSide = 3f;
        [Tooltip("Relative weight of a step DOWN (only used when Path Up > 0).")] public float pathDown = 1f;
        [Tooltip("Enter in the bottom row and leave in the top row (a climb) instead of top to bottom. Only used when Path Up > 0.")]
        public bool pathStartBottom = false;
        [Tooltip("The level runs sideways: enter at one side of the map and leave at the other. The path heads for the far side (weight Path Side) and now and then goes up or down a floor (Path Up / Path Down). Rooms X should be much larger than Rooms Y.")]
        public bool pathAcross = false;
        [Tooltip("Outdoor areas: colour laid over the whole sky backdrop (white = the daytime sky as drawn; a dark blue makes it night).")]
        public Color skyTint = Color.white;
        [Tooltip("Branches off the main path, as a share of all cells of the room grid (0.17 = about one branch per six cells). Cells that are neither path nor branch are solid rock, which is what gives a level its shape.")]
        [Range(0, 0.4f)] public float branchDensity = 0.17f;
        [HideInInspector] public int layoutVersion = 0;

        [Header("Footing")]
        [Tooltip("1 = normal ground. Lower = ice: the player slides when stopping and is slower to turn (0.25 = very slippery).")]
        [Range(0.1f, 1f)] public float groundGrip = 1f;

        [Header("Enemies (ids from PrefabRegistry)")]
        public WeightedId[] groundEnemies = { new WeightedId("snake", 1f) };
        public WeightedId[] ceilingEnemies = { new WeightedId("bat", 1f) };
        [Range(0, 1)] public float groundEnemyChance = 0.45f;
        [Range(0, 1)] public float ceilingEnemyChance = 0.4f;
        [Tooltip("Extra random ground enemies per room (path rooms).")] public float extraEnemiesPerRoom = 0.25f;
        [Tooltip("Every room the way goes through (not the first, the last, a shop or a gate) has at least this many creatures of the area's tables: an empty one gets a ground creature on a floor of it. 0 = as the rooms lay them.")]
        public int minCreaturesPerPathRoom = 0;
        [Tooltip("No room holds more than this many creatures of the area's tables (ground, ceiling, air together): the rest are left out. 0 = no limit.")]
        public int maxCreaturesPerRoom = 0;
        [Tooltip("Flying enemies placed in open air (e.g. hawks).")]
        public WeightedId[] airEnemies = new WeightedId[0];
        public float airEnemiesPerLevel = 0f;
        [Tooltip("Multiplier for enemy/trap chances in side rooms (off the main path) - more risk, more reward.")]
        public float sideRoomRiskMultiplier = 1.4f;

        [Header("Items & treasure")]
        public WeightedId[] items = { new WeightedId("rock", 2f), new WeightedId("pot", 3f), new WeightedId("crate", 1f) };
        [Range(0, 1)] public float itemChance = 0.5f;
        [Range(0, 1)] public float treasureChancePath = 0.35f;
        [Range(0, 1)] public float treasureChanceSide = 0.7f;
        [Range(0, 1)] public float goldVeinChance = 0.035f;
        [Range(0, 1)] public float gemVeinChance = 0.008f;
        [Range(0, 1)] public float idolRoomChance = 0.35f;
        [Tooltip("The first level of this area has a room of singing crystals (template tag song: eight 'Q').")] public bool songRoom;
        [Range(0, 1)] public float vaultRoomChance = 0.3f;

        [Header("Traps")]
        public bool spikes = true;
        public bool arrowTraps = true;
        public bool stalactites = true;
        public bool crushers = false;
        public bool flameVents = false;
        [Range(0, 1)] public float spikeDensity = 0.04f;
        [Range(0, 1)] public float arrowTrapDensity = 0.025f;
        [Range(0, 1)] public float ceilingHazardChance = 0.6f;
        [Range(0, 1)] public float markedTrapChance = 0.75f;

        [Header("Sporegloom plants")]
        [Tooltip("Chance of a bounce mushroom on each suitable floor spot (open air above). 0 = none.")]
        [Range(0, 0.3f)] public float bounceCapChance = 0f;
        [Tooltip("Chance of a small glowing mushroom on each floor spot: the lights of a dark area. 0 = none.")]
        [Range(0, 0.3f)] public float glowPlantChance = 0f;
        [Tooltip("Which glowing plant grows there (a PrefabRegistry id): the Sporegloom's mushrooms, the Drowned Grotto's corals.")]
        public string glowPlantId = "glowshroom";

        [Header("Gearworks machinery")]
        [Tooltip("Chance that a long, plain stretch of floor carries a conveyor belt. 0 = none.")]
        [Range(0, 1)] public float conveyorChance = 0f;
        [Tooltip("Chance that a stretch of plain floor (with room to jump) carries a saw blade on a rail. 0 = none.")]
        [Range(0, 1)] public float sawChance = 0f;

        [Header("Sandsunk Tombs")]
        [Tooltip("Chance that a long, plain stretch of floor holds a pool of quicksand. 0 = none.")]
        [Range(0, 1)] public float quicksandChance = 0f;
        [Tooltip("Chance that a stretch of plain floor (with room to jump) holds a spear plate or two. 0 = none.")]
        [Range(0, 1)] public float spearChance = 0f;
        [Tooltip("Chance of a temple cat statue on each plain floor spot (they keep apart) - on top of the ground-enemy table's creatures, so those keep their numbers. 0 = none.")]
        [Range(0, 0.2f)] public float templeCatChance = 0f;

        [Header("Shardlight Geode")]
        [Tooltip("Chance of a resonant crystal on each suitable floor spot (they keep apart from each other). 0 = none.")]
        [Range(0, 0.3f)] public float crystalChance = 0f;
        [Tooltip("Chance of a light lens in each suitable ceiling spot over plain floor (they keep apart from each other). 0 = none.")]
        [Range(0, 0.3f)] public float lensChance = 0f;

        [Header("Drowned Grotto")]
        [Tooltip("The caves are flooded: the water rises from the bottom up to the top row of rooms (which stays dry), and air stays only where a ceiling traps it - the way on is a dive, from pocket of air to pocket of air.")]
        public bool floodRooms = false;
        [Tooltip("Rows of rooms at the top that stay dry (the shop stands up there).")]
        public int floodDryRows = 1;
        [Tooltip("The shop goes in the highest row of rooms it can (and the water never reaches it).")]
        public bool shopHigh = false;
        [Tooltip("A flooded level whose water in a room lies further than this from air (swimming, in tiles) is made again: nowhere a breath that cannot be reached.")]
        public int maxDive = 30;
        [Tooltip("Chance that a stretch of floor shut in by rock at both ends fills with water (one to three rows deep). 0 = none.")]
        [Range(0, 1)] public float poolChance = 0f;
        [Tooltip("Chance that a long, plain stretch of floor has a flooded pit let into it. 0 = none.")]
        [Range(0, 1)] public float pitChance = 0f;
        [Tooltip("How many rows higher the water stands at high tide, at most (where the rock holds it).")]
        public int tideRows = 0;
        [Tooltip("Seconds of one tide, low -> high -> low (each pool a little different). 0 = no tide.")]
        public float tidePeriod = 0f;
        [Tooltip("Chance of piranhas in a pool of fair size.")] [Range(0, 1)] public float piranhaChance = 0f;
        [Tooltip("Chance of a jellyfish in a pool of fair size.")] [Range(0, 1)] public float jellyChance = 0f;
        [Tooltip("Chance of a whirlpool at the bottom of a wide, deep pool.")] [Range(0, 1)] public float whirlpoolChance = 0f;

        [Header("Briarwood Canopy")]
        [Tooltip("Chance of a vine stretched level from each ledge's edge over a drop to the next ledge or rock (they keep apart). Vine gates (template tag gate_vine, 'J') have theirs whatever this is. 0 = none.")]
        [Range(0, 0.3f)] public float vineChance = 0f;
        [Tooltip("Chance of a bramble on each plain floor spot (a blade cuts it, it grows back). 0 = none.")]
        [Range(0, 0.3f)] public float brambleChance = 0f;
        [Tooltip("Chance of a snapjaw on each plain floor spot with room over it to jump. 0 = none.")]
        [Range(0, 0.3f)] public float snapjawChance = 0f;

        [Header("Waxhive")]
        [Tooltip("Chance of honey on each run of wall (three cells or more) beside a shaft: it sticks whoever jumps against it, and can be climbed. Honey gates (template tag gate_honey, 'Y') have theirs whatever this is. 0 = none.")]
        [Range(0, 0.5f)] public float honeyWallChance = 0f;
        [Tooltip("Chance of a honey puddle on each plain floor spot (it slows whoever walks through it). 0 = none.")]
        [Range(0, 0.3f)] public float honeyPuddleChance = 0f;
        [Tooltip("Chance of a dripcomb on each ceiling spot with a drop under it (it lets a glob of honey fall on whoever passes under). 0 = none.")]
        [Range(0, 0.3f)] public float dripcombChance = 0f;
        [Tooltip("Chance of a hive beetle dug into each plain floor spot - on top of the ones the ground-enemy table brings, so the other enemies keep their numbers. 0 = none.")]
        [Range(0, 0.1f)] public float hiveBeetleChance = 0f;

        [Header("Cinderfall Caldera")]
        [Tooltip("Chance of a lava pit let into each long plain floor (eight cells or more): two to four cells wide, one deep. Lava laid by the room templates ('u') is there whatever this is. 0 = none.")]
        [Range(0, 0.5f)] public float lavaPitChance = 0f;
        [Tooltip("Chance of a lava vent on each plain floor spot with room over it (it glows, then throws a column of lava three cells high). 0 = none.")]
        [Range(0, 0.3f)] public float lavaVentChance = 0f;
        [Tooltip("Chance of a fire salamander in each lava pool three cells wide or more. 0 = none.")]
        [Range(0, 1)] public float salamanderChance = 0f;
        [Tooltip("What rides the rails the room templates lay ('_'): the Gearworks' iron cart (railcart), or the Caldera's pumice raft (raft). Empty = railcart.")]
        public string cartId = "";

        [Header("The Mirrormere")]
        [Tooltip("Each level is two worlds: the marsh above a lake, and its reflection under it (drawn upside down), where the way goes on - see Mirrormere.Fold. The rooms are made for the world above; the world below is its copy, with the mirror gates turned the other way.")]
        public bool mirrorWorld = false;
        [Tooltip("The tiles of the world under the lake (empty = the same as above).")]
        public TileSet mirrorTiles;
        [Tooltip("The lake's face, frames that shimmer in turn (MirrorView: a row of them along the lake's line).")]
        public Sprite[] mirrorFace = new Sprite[0];
        [Tooltip("Chance of a way down into the lake let into each stretch of the lowest floor (two cells wide). The mirror gates have theirs whatever this is.")]
        [Range(0, 1)] public float mirrorPitChance = 0f;
        [Tooltip("Chance of a moon koi in each way down into the lake. 0 = none.")]
        [Range(0, 1)] public float koiChance = 0f;
        [Tooltip("Chance of a moon lamp on each plain floor of the world above (they keep apart); its beam burns in the world below. 0 = none.")]
        [Range(0, 0.3f)] public float moonLampChance = 0f;

        [Header("The Stilled Hours")]
        [Tooltip("Chance of a bridge of tick blocks (two kinds taking turns on the beat of the clock) over each gap of three to six cells between two floors at the same height; they keep apart. 0 = none.")]
        [Range(0, 1)] public float tickBridgeChance = 0f;
        [Tooltip("Chance of a pendulum blade hung from each stretch of ceiling with room under it to swing. 0 = none.")]
        [Range(0, 0.6f)] public float pendulumChance = 0f;
        [Tooltip("Each level has one echo: the player three seconds ago, who swings where the player swung.")]
        public bool echo = false;
        [Tooltip("Chance of a star orb in each open spot of a room (they keep apart). 0 = none.")]
        [Range(0, 0.4f)] public float starOrbChance = 0f;
        [Tooltip("Off: the area is not drawn for runs (it is being made: its levels can be tried, its bosses are not there yet).")]
        public bool inRuns = true;

        [Header("Frostdeep Hollows")]
        [Tooltip("Chance of a gust vent in each cell of wall with plain floor running four cells or more in front of it (it blows whoever is there away from the wall, on a beat). 0 = none.")]
        [Range(0, 0.3f)] public float gustVentChance = 0f;
        [Tooltip("Chance of a snowdrift on each plain floor spot (a fall into it does not hurt; it slows whoever goes through it). 0 = none.")]
        [Range(0, 0.3f)] public float snowdriftChance = 0f;
        [Tooltip("Chance that a snowdrift has a snow fox hidden in it.")]
        [Range(0, 1f)] public float foxInDriftChance = 0f;
        [Tooltip("Chance of a block of ice on each plain floor spot with room about it (a blow of the blade sends it sliding). 0 = none.")]
        [Range(0, 0.3f)] public float iceBlockChance = 0f;

        [Header("Gearworks")]
        [Tooltip("Chance of an arc coil on each long plain floor (two posts 4-6 cells apart; lightning runs between them on a beat). 0 = none.")]
        [Range(0, 1f)] public float arcCoilChance = 0f;
        [Tooltip("Chance that an arc coil has a switch beside it that kills it a while.")]
        [Range(0, 1f)] public float coilSwitchChance = 0f;

        [Header("Emberdeep Mines")]
        [Tooltip("Chance of a timber prop under each stretch of low roof (2-3 cells over a plain floor, 3-5 wide): the roof becomes loose rock that comes down when the prop is struck. 0 = none.")]
        [Range(0, 1f)] public float timberChance = 0f;
        [Tooltip("Chance of a gas pocket in each cell of wall at head height beside a floor (fire sets it off; its blast breaks rubble). 0 = none.")]
        [Range(0, 0.3f)] public float gasPocketChance = 0f;
        [Tooltip("Chance that a plain floor six cells or longer has an ore cart on a short rail (strike it: it runs, rams and breaks the rock at the rail's end). 0 = none.")]
        [Range(0, 1f)] public float oreCartChance = 0f;
        [Tooltip("Chance of a tripwire charge in each cell of wall at the end of a plain floor four cells or longer. 0 = none.")]
        [Range(0, 0.3f)] public float tripwireChance = 0f;
        [Tooltip("Chance that a mine rat has one or two more beside it.")]
        [Range(0, 1f)] public float ratPackChance = 0f;
        [Tooltip("Share of the flame-vent slots ('f') that do get a vent (the rest: rock, sometimes spikes).")]
        [Range(0, 1f)] public float flameVentShare = 1f;

        [Header("Wyrmgut")]
        [Tooltip("Chance that a plain floor five cells or longer holds a carpet of villi (three to five cells; stand on it and it wraps the feet, then squeezes). 0 = none.")]
        [Range(0, 0.5f)] public float villiChance = 0f;
        [Tooltip("Chance of a spurting vein on each spot of wall beside a plain floor with four cells or more of open floor in front of it (they keep apart; its jet runs along that floor). 0 = none.")]
        [Range(0, 0.3f)] public float veinChance = 0f;

        [Header("Difficulty scaling per level (added per level beyond the first)")]
        public float perLevelDensityBonus = 0.15f;

        [Header("Terrain puzzles (required gear)")]
        [Tooltip("Equipment id required to get through this area's obstacles: 'rope' (sheer cliffs) or 'bomb' (rubble walls). Empty = none.")]
        public string requiredGear = "";
        [Tooltip("Number of obstacle rooms on the main path for level 1, 2, 3.")]
        public int[] gatesByLevel = { 1, 1, 2 };
        [Tooltip("Equipment given to the player when the area starts (if not owned yet), e.g. 'glider'.")]
        public string grantGear = "";

        [Header("Lighting & atmosphere (visual only)")]
        [Tooltip("Colour of the ambient light. Caves: cool and dim; outdoors: bright and warm.")]
        public Color ambientColor = new Color(0.62f, 0.7f, 0.85f);
        [Tooltip("Brightness away from any light source. Below 0 = not set yet (Build Everything fills in the built-in areas).")]
        public float ambientIntensity = -1f;
        [Tooltip("Light carried by the player (0 = none).")] public float playerLightIntensity = 0.85f;
        public float playerLightRadius = 7.5f;
        public Color torchColor = new Color(1f, 0.72f, 0.4f);
        [Tooltip("Chance of a wall torch on each suitable spot (0 = no torches).")] [Range(0, 0.3f)] public float torchChance = 0.06f;
        [Tooltip("This area's own wall light in place of a torch (Wyrmgut: a glowing vein): what it hangs on. Empty = the torch's bracket.")] public Sprite torchBracket;
        [Tooltip("... and its light's pictures (the flame's place). Empty = the torch's flame.")] public Sprite[] torchFlames;
        [Tooltip("How fast its light's pictures go round (a torch's flame flickers at 9 a second).")] public float torchFps = 9f;
        public AmbientParticles ambientParticles = AmbientParticles.Dust;
        public int ambientParticleCount = 40;
        [Tooltip("Tint of the parallax rock layers behind the terrain (indoor areas).")]
        public Color backdropTint = new Color(0.42f, 0.36f, 0.34f);

        [Header("Shop")]
        [Tooltip("Chance of a shop on level 1,2,3 of this area.")]
        public float[] shopChanceByLevel = { 0f, 1f, 0.4f };
        [Tooltip("Upgrade ids every shop of this area stocks first (e.g. ice cleats in the frozen caves). The rest of the shelf is random.")]
        public string[] shopFeatured = new string[0];
    }
}

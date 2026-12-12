using System;
using UnityEngine;

namespace Gloomdelve
{
    [Serializable]
    public class WeightedId
    {
        public string id;
        public float weight = 1f;
        public WeightedId() { }
        public WeightedId(string id, float weight) { this.id = id; this.weight = weight; }

        public static string Pick(WeightedId[] list, Rng rng)
        {
            if (list == null || list.Length == 0) return null;
            float total = 0f;
            foreach (var w in list) total += Mathf.Max(0f, w.weight);
            if (total <= 0f) return null;
            float r = rng.Value() * total;
            foreach (var w in list)
            {
                r -= Mathf.Max(0f, w.weight);
                if (r <= 0f) return w.id;
            }
            return list[list.Length - 1].id;
        }
    }

    [Serializable]
    public class StageDef
    {
        public string displayName = "1-1";
        public LevelKind kind = LevelKind.Area;
        public AreaConfig area;
        [Tooltip("1-based level number inside the area (used for difficulty scaling).")] public int levelNumber = 1;
        [Tooltip("Hand-made layout (Final / Tutorial only).")] public TextAsset handcrafted;
        [Tooltip("Boss stages only: the area's harder boss, fought when the area comes third or later in a run (the other one is fought when it comes first or second). An area with one boss stage fights it wherever it comes.")]
        public bool lateBoss;

        /// <summary>The same stage under the name it has in one particular run ("3-2": third area of that run).</summary>
        public StageDef Named(string name) => new StageDef { displayName = name, kind = kind, area = area, levelNumber = levelNumber, handcrafted = handcrafted, lateBoss = lateBoss };
    }

    /// <summary>Resource ids understood by RunState.AddResource. Any other id is stored as a custom counter.</summary>
    public static class Res
    {
        public const string Gold = "gold", Health = "health", Bombs = "bombs", Ropes = "ropes";
        /// <summary>Raises the health limit by the amount and refills health completely.</summary>
        public const string MaxHealth = "maxhealth";
        /// <summary>Shot for the slingshot. Only so many can be carried (RunState.PebbleCap).</summary>
        public const string Pebbles = "pebbles";
    }

    /// <summary>Upgrade ids that game code asks about by name (RunState.HasUpgrade). Pure stat upgrades need no entry here.</summary>
    public static class UpgradeIds
    {
        public const string IronWhip = "ironwhip", Compass = "compass";
    }

    /// <summary>
    /// Passive stat bonuses of an upgrade. Everything is additive and 0 means "no change", so a new stat-only
    /// upgrade is just a new ShopConfig offer with numbers in here - no code.
    /// </summary>
    [Serializable]
    public class StatModifiers
    {
        [Tooltip("Added to the jump multiplier (0.17 = jump 17% stronger).")] public float jumpBonus;
        [Tooltip("Added to whip damage.")] public int whipDamageBonus;
        [Tooltip("Added to whip reach (tiles).")] public float whipRangeBonus;
        [Tooltip("Added to bomb blast radius (tiles).")] public float blastRadiusBonus;
        [Tooltip("Footing on ice: 1 = never slides (the ground grip of the level is raised to at least this).")] public float iceGrip;
        [Tooltip("Above 0: snowballs and other cold attacks cannot freeze the wearer.")] public float coldResist;
        [Tooltip("Above 0: spore clouds cannot make the wearer dizzy.")] public float sporeResist;
        [Tooltip("Added to the reach of the light the player carries (0.6 = 60% further). Helps in dark areas.")] public float lightBonus;
        [Tooltip("Above 0: conveyor belts do not carry the wearer, a gust does not push them on their feet, and a blow throws them half as far (the Heavy Boots).")] public float beltGrip;
        [Tooltip("Above 0: the wearer's blade goes through a sentry's shield (an iron shield is pulled aside: the Magnet Charm).")] public float shieldPierce;
        [Tooltip("Gold and gems this near (tiles) fly to the wearer, if no rock is between (the Magnet Charm).")] public float goldPull;
        [Tooltip("Above 0: quicksand neither slows nor swallows the wearer, and they walk over a snowdrift without sinking in (the Sand Striders).")] public float sandGrip;
        [Tooltip("Above 0: nothing can take hold of the wearer: a mummy's grab cannot take their gold, its wrappings cannot pull them, a leech cannot latch on (the Warding Scarab).")] public float goldWard;
        [Tooltip("Above 0: the shards of a bursting crystal pass through the wearer.")] public float shardWard;
        [Tooltip("Above 0: a mimic lying still is shown with a red cast, and a leaflurk hidden in the leaves is seen plainly (the Truth Lens).")] public float mimicSight;
        [Tooltip("Above 0: light does not hurt the wearer: the waves of the moon lamps under the Mirrormere's lake, a glint's beam, a lens's beam - not a boss's (the Moonsilk Veil).")] public float beamWard;
        [Tooltip("Above 0: the world on the other side of the Mirrormere's lake shows faintly over this one (the Quicksilver Lens).")] public float mirrorSight;
        [Tooltip("More pebbles can be carried: added to PlayerConfig.pebbleCapacity.")] public int pebbleBonus;
        [Tooltip("Added to the damage a stomp does (1 = a stomp hits for 2).")] public int stompBonus;
        [Tooltip("Above 0: something falling on the wearer's head (a stalactite, a dropped rock or pot) does 1 less damage.")] public float headGuard;
        [Tooltip("Added to the height of a fall before it hurts (tiles; 3 = a fall must be 12 tiles instead of 9).")] public float fallBonus;
        [Tooltip("Added to how far the view moves when looking up or down (1 = twice as far).")] public float lookBonus;
        [Tooltip("Above 0: a death is turned away once - the wearer rises with this much health and the piece is gone (the Hearth Wisp).")] public int revive;
        [Tooltip("Health given back at the start of every level on the mountain (the Mending Charm).")] public int mend;
        [Tooltip("Above 0: webs do not hold the wearer, and venom does 1 less damage (the Antidote Vial).")] public float venomGuard;
        [Tooltip("Added to how high a rope is thrown and how long it hangs, in tiles (the Grappling Hook).")] public int ropeBonus;
        [Tooltip("Added to the climbing speed on ladders and ropes (0.5 = half as fast again: the Climbing Gloves).")] public float climbBonus;
        [Tooltip("Above 0: flame vents and burning ground do not hurt the wearer (the Fire Cloak).")] public float fireGuard;
        [Tooltip("Above 0: the wearer walks on the lava as on ground (the Obsidian Boots); should they be in it all the same, it costs this much less (never below 1).")] public float lavaGuard;
        [Tooltip("Added to the swimming speed (0.6 = 60% faster: the Flippers).")] public float swimBonus;
        [Tooltip("Added to how long the breath lasts under water (2 = three times as long: the Diving Helm).")] public float breathBonus;
        [Tooltip("Above 0: brambles do not hurt the wearer and a snapjaw bites 1 less (the Briar Gloves).")] public float thornGuard;
        [Tooltip("Added to how far to either side a vine is caught (tiles), and the swing is pushed this much harder (the Vine Grip).")] public float vineReach;
        [Tooltip("Above 0: honey puddles and silk do not slow the wearer, and a glob of honey does no harm (the Beekeeper's Veil).")] public float honeyGuard;
        [Tooltip("Above 0: a gust cannot push the wearer on their feet, or hanging from an edge or climbing (the Ice Pick).")] public float icePick;
        [Tooltip("Above 0: a Tinker leaves alone what the wearer switched (the Spark Wrench).")] public float sparkWrench;
        [Tooltip("Added to the honey wall climbing speed (fraction), and a little to the leap off one (the Comb Hooks).")] public float honeyClimb;
        [Tooltip("Above 0: what goes by the clock warns twice as long: a tick block blinks, a spear trap's tips show, a flame vent sputters (the Pocket Watch).")] public float watchSense;
        [Tooltip("Above 0: what is struck down stays down: a sand wraith's heap is gone at once, a scattered echo takes twice as long to come back (the Hourglass Charm).")] public float sandBane;
        [Tooltip("Above 0: worms leave the wearer alone: a tapeworm stays down its hole, a sand worm under its mound, a leech neither drops nor springs (the Wormskin Cloak).")] public float wormWard;
        [Tooltip("Above 0: blood cells ignore the wearer: a white blood cell does not follow or swell at them, a macrophage does not follow or lash, and spits what it swallowed away from them (the Host Charm).")] public float cellWard;

        public void Add(StatModifiers o)
        {
            if (o == null) return;
            jumpBonus += o.jumpBonus; whipDamageBonus += o.whipDamageBonus;
            whipRangeBonus += o.whipRangeBonus; blastRadiusBonus += o.blastRadiusBonus;
            iceGrip = Mathf.Max(iceGrip, o.iceGrip); coldResist += o.coldResist; sporeResist += o.sporeResist; lightBonus += o.lightBonus; beltGrip += o.beltGrip; shieldPierce += o.shieldPierce; goldPull = Mathf.Max(goldPull, o.goldPull); sandGrip += o.sandGrip; goldWard += o.goldWard; shardWard += o.shardWard; mimicSight += o.mimicSight; beamWard += o.beamWard; mirrorSight += o.mirrorSight; pebbleBonus += o.pebbleBonus;
            stompBonus += o.stompBonus; headGuard += o.headGuard; fallBonus += o.fallBonus; lookBonus += o.lookBonus; revive = Mathf.Max(revive, o.revive);
            mend += o.mend; venomGuard += o.venomGuard; ropeBonus += o.ropeBonus; climbBonus += o.climbBonus; fireGuard += o.fireGuard; lavaGuard += o.lavaGuard;
            swimBonus += o.swimBonus; breathBonus += o.breathBonus;
            thornGuard += o.thornGuard; vineReach += o.vineReach; honeyGuard += o.honeyGuard; honeyClimb += o.honeyClimb; icePick += o.icePick; sparkWrench += o.sparkWrench;
            watchSense += o.watchSense; sandBane += o.sandBane; wormWard += o.wormWard; cellWard += o.cellWard;
        }

        public void Clear()
        {
            jumpBonus = 0f; whipDamageBonus = 0; whipRangeBonus = 0f; blastRadiusBonus = 0f; iceGrip = 0f; coldResist = 0f; sporeResist = 0f; lightBonus = 0f; beltGrip = 0f; shieldPierce = 0f; goldPull = 0f; sandGrip = 0f; goldWard = 0f; shardWard = 0f; mimicSight = 0f; beamWard = 0f; mirrorSight = 0f; pebbleBonus = 0; stompBonus = 0; headGuard = 0f; fallBonus = 0f; lookBonus = 0f; revive = 0; mend = 0; venomGuard = 0f; ropeBonus = 0; climbBonus = 0f; fireGuard = 0f; lavaGuard = 0f; swimBonus = 0f; breathBonus = 0f; thornGuard = 0f; vineReach = 0f; honeyGuard = 0f; honeyClimb = 0f; icePick = 0f; sparkWrench = 0f; watchSense = 0f; sandBane = 0f; wormWard = 0f; cellWard = 0f;
        }

        public bool IsZero => jumpBonus == 0f && whipDamageBonus == 0 && whipRangeBonus == 0f && blastRadiusBonus == 0f && iceGrip == 0f && coldResist == 0f && sporeResist == 0f && lightBonus == 0f && beltGrip == 0f && shieldPierce == 0f && goldPull == 0f && sandGrip == 0f && goldWard == 0f && shardWard == 0f && mimicSight == 0f && beamWard == 0f && mirrorSight == 0f && pebbleBonus == 0 && stompBonus == 0 && headGuard == 0f && fallBonus == 0f && lookBonus == 0f && revive == 0 && mend == 0 && venomGuard == 0f && ropeBonus == 0 && climbBonus == 0f && fireGuard == 0f && lavaGuard == 0f && swimBonus == 0f && breathBonus == 0f && thornGuard == 0f && vineReach == 0f && honeyGuard == 0f && honeyClimb == 0f && icePick == 0f && sparkWrench == 0f && watchSense == 0f && sandBane == 0f && wormWard == 0f && cellWard == 0f;
    }

    /// <summary>
    /// Something a shop sells. Consumable: gives 'amount' of 'resource'. Upgrade (isUpgrade): owned once per run,
    /// applies 'modifiers', and code can ask RunState.HasUpgrade(id) for bespoke behaviour.
    /// </summary>
    [Serializable]
    public class ShopOffer
    {
        public string id;
        public string displayName;
        public int price;
        [Tooltip("Resource granted: gold / health / bombs / ropes, or any custom counter id. Empty = none.")]
        public string resource;
        public int amount = 1;
        public bool isUpgrade;
        [Tooltip("Where an upgrade is worn: feet / body / hand / charm (two charms fit). Only worn items have an effect; the player swaps them on the equipment screen. Empty = always on.")]
        public string slot;
        [Tooltip("Passive bonuses while this upgrade is worn (upgrades only).")]
        public StatModifiers modifiers = new StatModifiers();
        [Tooltip("A piece used with the use button rather than worn: the gear (EquipmentDef id) owning it puts in the gear wheel for the climb, never used up (the Miner's Pick). Leave 'slot' empty. Empty = an ordinary piece.")]
        public string gear;
        /// <summary>A piece that is worn (in a slot of the body), not used from the gear wheel.</summary>
        public bool IsWearable => isUpgrade && string.IsNullOrEmpty(gear);
        public Sprite icon;
        [TextArea] public string description;
        [Tooltip("What its blueprint costs at a villager's stall, in embers (Blueprints). 0 = worked out from the gold price (about one ember for 250 gold).")]
        public int blueprintPrice;
    }

    public enum MarkerPlacement { Anywhere, OnFloor, UnderCeiling }

    /// <summary>
    /// A custom room-template symbol (GameConfig.customMarkers): lets designers place a prefab in room templates
    /// and hand-made levels without touching the generator. Built-in symbols are listed in RoomLegend.
    /// </summary>
    [Serializable]
    public class MarkerDef
    {
        [Tooltip("One character used in RoomTemplates.txt. Must not clash with a built-in symbol.")] public string symbol = "";
        public string label = "";
        [Tooltip("PrefabRegistry id to spawn in this cell.")] public string spawnId = "";
        [Range(0, 1)] public float chance = 1f;
        public MarkerPlacement placement = MarkerPlacement.OnFloor;
        [Tooltip("Tile written into the cell (usually Empty).")] public TileType tile = TileType.Empty;
        [Tooltip("Colour in the Room Template Editor.")] public Color color = new Color(0.9f, 0.5f, 0.9f);

        public char Char => string.IsNullOrEmpty(symbol) ? ' ' : symbol[0];
    }
}

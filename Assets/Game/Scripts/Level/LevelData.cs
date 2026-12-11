using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gloomdelve
{
    [Serializable]
    public struct SpawnPoint
    {
        public string id;
        public Vector2Int cell;
        public int dir;
        public int param;
        public string text;

        public SpawnPoint(string id, Vector2Int cell, int dir = 0, int param = 0, string text = null)
        {
            this.id = id; this.cell = cell; this.dir = dir; this.param = param; this.text = text;
        }
    }

    /// <summary>
    /// A picture board on the wall of the tutorial (TutorialBoard): its art (Sprites/Tutorial/board_&lt;art&gt;), the
    /// middle of it in the world, and the buttons drawn on it - one group per step pictured ("[down] + [use]").
    /// </summary>
    [Serializable]
    public struct BoardSpec
    {
        public string art;
        public Vector2 at;
        public string[] keys;
        /// <summary>Drawn facing left (a stretch of the way that goes left): the picture turned, the buttons on its right.</summary>
        public bool flip;
        /// <summary>The number of its lesson (its sign's): it is dark until that lesson begins.</summary>
        public int order;
    }

    /// <summary>Output of the generator / handcrafted parser. Pure data, no Unity objects.</summary>
    public class LevelData
    {
        public string name;
        public LevelKind kind;
        /// <summary>Symbols of a hand-made map that mean nothing (HandcraftedLevel): left empty, and refused by the build.</summary>
        public readonly HashSet<char> unknownMarks = new HashSet<char>();
        /// <summary>A boss hall that keeps its area's darkness (header "dark: yes": the Rot Heart's, whose fight is its glowing
        /// plants going out); every other boss hall is lit up (LevelLighting).</summary>
        public bool darkHall;
        public int seed;
        public int attempts;
        public TileGrid grid;
        public Vector2Int entrance;
        public Vector2Int exit;
        public Vector2Int? goal;                 // final level: Heartstone altar cell
        public readonly List<SpawnPoint> spawns = new List<SpawnPoint>();
        /// <summary>What the generator took out for standing inside a wall (not bound to its tile): tests look at it.</summary>
        public readonly List<SpawnPoint> droppedInWalls = new List<SpawnPoint>();
        public readonly List<RectInt> shopRects = new List<RectInt>();
        public readonly List<string> signs = new List<string>();
        /// <summary>Picture boards on the walls (the tutorial's lessons): header "boardN" by sign N.</summary>
        public readonly List<BoardSpec> boards = new List<BoardSpec>();
        public int[,] roomTypes;                 // procedural levels only
        public string[,] roomTemplates;
        /// <summary>Where each room of the grid lies in the level [column, row] (procedural levels only).</summary>
        public RectInt[,] roomRects;
        /// <summary>Cells of the grid that are solid rock, not rooms.</summary>
        public bool[,] roomSolid;
        /// <summary>Holes in the floor of path rooms: the ones the path really goes down by, and the ones that lead to a dead end.</summary>
        public int trueDrops, falseDrops;
        public bool hasShop;
        public bool hasIdol;

        // Terrain puzzles
        /// <summary>Equipment id the main path requires ('rope' / 'bomb'), or null.</summary>
        /// <summary>Ground grip (AreaConfig.groundGrip): below 1 the floor is icy.</summary>
        public float grip = 1f;
        /// <summary>Flooded caves: the furthest any water in a room lies from air to breathe, swimming (tiles; 0 = no water).</summary>
        public int longestDive;
        public string gateGear;
        public int gateCount;
        public int gatesWanted;
        /// <summary>Cells where a player stands to throw a rope up a cliff (rope gates).</summary>
        public readonly List<Vector2Int> ropeSpots = new List<Vector2Int>();
        /// <summary>Rooms filled with GenRequest.forceTemplate (Room Template Editor test runs).</summary>
        public readonly List<RectInt> forcedRooms = new List<RectInt>();
        public ValidationResult validation;
        public List<string> notes = new List<string>();

        public int Width => grid.Width;
        public int Height => grid.Height;
    }
}

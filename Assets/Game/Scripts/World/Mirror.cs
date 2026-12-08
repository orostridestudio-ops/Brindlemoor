using UnityEngine;

namespace Gloomdelve
{
    /// <summary>
    /// The Mirrormere's two worlds in one grid. Each is a band of rows, the right way up in the simulation, with a lake
    /// along its bottom: band A (above, the moonlit marsh) and band B (the reflection, kept lower in the grid). Whatever
    /// sinks through one band's lake comes up out of the other's at the same column, its fall turned into a rise (so a
    /// dive is a bounce unless it steers onto the far side's ground). On screen B is drawn upside down under A's lake
    /// (MirrorView), so the two meet at the lake's face like a thing and its reflection; nothing in the simulation is
    /// upside down, and no physics changes for it.
    /// Layout: rows [0, bLake) empty, B = [bLake, bTop), empty rows, A = [aLake, aTop).
    /// </summary>
    public sealed class MirrorInfo
    {
        public int aLake, aTop, bLake, bTop;

        /// <summary>The fastest anything comes up out of a lake (tiles/s): about 2.9 tiles of rise, enough to step onto the
        /// ground beside the hole it came through, never a fall that hurts on the way back.</summary>
        public const float MaxRise = 17.5f;

        public bool InB(float y) => y < bTop + 0.5f * (aLake - bTop);

        /// <summary>
        /// The lake's face sealed (Mirth and Mourn's hall, "mirrorFace: sealed"): hard as glass, the floor of both worlds -
        /// the player and whatever falls stand on its line, a boss's shot breaks on it, and nobody goes through to the
        /// other world (the boss takes the player there itself).
        /// </summary>
        public bool sealedFace;

        /// <summary>A boss's hall: the fight is in one world at a time, so the view leans into the world the player is in
        /// (CameraFollow.mirrorLean) and shows it whole, not half of each.</summary>
        public bool leanView;

        /// <summary>Where the sealed face bears feet in the band of 'y': on the lake's line itself (a step down from the shores).</summary>
        public float FaceFloor(float y) => InB(y) ? bLake : aLake;
        public int BandHeight => aTop - aLake;

        /// <summary>How deep the lake's face is (tiles): the shimmering strip hangs from A's lake line, and B is seen
        /// turned over from under it - so the face covers neither world's shore (it once hid half of B's).</summary>
        public const float FaceDepth = 0.5f;

        /// <summary>The line B is turned over about, as seen: a point at height Y under the face shows B at Turn - Y.</summary>
        public float Turn => bLake + aLake - FaceDepth;

        /// <summary>Where a simulated point is seen: A as it is, B turned over under the lake's face.</summary>
        public Vector2 Visual(Vector2 p) => InB(p.y) ? new Vector2(p.x, Turn - p.y) : p;

        /// <summary>The world, as seen, spans: B's depth under the lake's face up to A's top.</summary>
        public Rect VisualBounds(int width) => new Rect(0f, aLake - FaceDepth - (bTop - bLake), width, (aTop - aLake) + FaceDepth + (bTop - bLake));

        /// <summary>
        /// The body (bottom-centre 'pos', height 'h') has sunk through a lake when its middle is under the lake's line
        /// and was not the step before: puts it in the other band, mirrored about the lines, its upward speed the
        /// fall it had (capped), and never less than minRise. Returns true when it crossed.
        /// </summary>
        /// <param name="minRise">The least speed it comes up at (tiles/s): the player's is a full jump's, so it comes up
        /// clear of the shore beside the hole and can step onto it; a thing's only enough to clear the water line.</param>
        public bool Cross(ref Vector2 pos, ref Vector2 vel, float h, float prevMidY, float minRise = 2f)
        {
            float mid = pos.y + h * 0.5f;
            float lake = InB(mid) || InB(prevMidY) ? bLake : aLake, other = lake == aLake ? bLake : aLake;
            if (!(mid < lake && prevMidY >= lake)) return false;
            float newMid = other + (lake - mid);
            pos.y = newMid - h * 0.5f;
            vel.y = Mathf.Max(Mathf.Min(-vel.y, MaxRise), minRise);
            return true;
        }

        /// <summary>The level the game is playing, when it has a mirror (else null).</summary>
        public static MirrorInfo Active => World.Instance != null && World.Instance.Grid != null ? World.Instance.Grid.mirror : null;

        /// <summary>Where a simulated point is seen in the level being played (as it is, without a mirror).</summary>
        public static Vector2 Seen(Vector2 p) { var m = Active; return m != null ? m.Visual(p) : p; }
    }
}

using UnityEngine;

namespace Game.Presentation.Greybox
{
    /// <summary>
    /// World positions for the Classic board, traced from the physical board (serpentine 1 to 25, homes at the
    /// bottom, checkpoint at the top). Presentation only: the rules know spaces by number, never by position.
    /// Will become an authored asset once the real board model exists.
    /// </summary>
    public static class ClassicBoardLayout
    {
        public const float Unit = 1.25f;

        // Grid coordinates (x to the right, y up the board), in board units.
        private static readonly Vector2[] Grid =
        {
            new Vector2(1f, 0f), new Vector2(2f, 0f), new Vector2(3f, 0f),                                           // 1-3
            new Vector2(3.5f, 1f), new Vector2(2.5f, 1f), new Vector2(1.5f, 1f), new Vector2(0.5f, 1f),              // 4-7
            new Vector2(0f, 2f), new Vector2(1f, 2f), new Vector2(2f, 2f), new Vector2(3f, 2f), new Vector2(4f, 2f), // 8-12
            new Vector2(4f, 3.3f), new Vector2(3f, 3.3f), new Vector2(2f, 3.3f), new Vector2(1f, 3.3f), new Vector2(0f, 3.3f), // 13-17
            new Vector2(0.5f, 4.3f), new Vector2(1.5f, 4.3f), new Vector2(2.5f, 4.3f), new Vector2(3.5f, 4.3f),      // 18-21
            new Vector2(3f, 5.3f), new Vector2(2f, 5.3f), new Vector2(1f, 5.3f),                                      // 22-24
            new Vector2(2f, 6.4f),                                                                                    // 25
        };

        private static readonly Vector2[] SlotOffsets =
        {
            new Vector2(-0.22f, 0.22f), new Vector2(0.22f, 0.22f), new Vector2(-0.22f, -0.22f), new Vector2(0.22f, -0.22f),
        };

        public static int SpaceCount { get { return Grid.Length; } }

        public static Vector3 SpacePosition(int space)
        {
            var g = Grid[Mathf.Clamp(space, 1, Grid.Length) - 1];
            return new Vector3(g.x * Unit, 0f, g.y * Unit);
        }

        public static Vector3 HomeCenter(int player)
        {
            return new Vector3((0.2f + player * 1.2f) * Unit, 0f, -1.5f * Unit);
        }

        public static Vector3 HomeSlot(int player, int slot)
        {
            var o = SlotOffsets[slot % SlotOffsets.Length];
            return HomeCenter(player) + new Vector3(o.x * Unit, 0f, o.y * Unit);
        }

        public static Vector3 GatePosition { get { return new Vector3(2f * Unit, 0f, 7.5f * Unit); } }

        /// <summary>Where a pawn rests after passing the checkpoint.</summary>
        public static Vector3 FinishedSlot(int player, int slot)
        {
            var o = SlotOffsets[slot % SlotOffsets.Length];
            return new Vector3((0.2f + player * 1.2f + o.x) * Unit, 0f, (8.7f + o.y) * Unit);
        }

        public static Vector3 Center { get { return new Vector3(2f * Unit, 0f, 3.6f * Unit); } }
        public static float Width { get { return 5.6f * Unit; } }
        public static float Depth { get { return 12.2f * Unit; } }
    }
}

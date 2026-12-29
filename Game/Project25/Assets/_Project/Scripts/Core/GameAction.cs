using System;

namespace Game.Core
{
    public enum ActionType
    {
        /// <summary>Home to the entry space.</summary>
        Deploy = 0,
        /// <summary>Forward along the route by the roll.</summary>
        Move = 1,
        /// <summary>Entry is blocked by an opposing tower: the pawn waits at the gate, nothing moves.</summary>
        WaitAtGate = 2,
        /// <summary>The pawn that waited at the gate leaves home and crosses the blocking tower.</summary>
        GateJump = 3,
        /// <summary>On a Swap tile: trade places with the lone opposing pawn standing on To.</summary>
        Swap = 4,
    }

    public readonly struct GameAction : IEquatable<GameAction>
    {
        public readonly ActionType Type;
        public readonly int Pawn;
        /// <summary>Starting space, 0 for home.</summary>
        public readonly int From;
        /// <summary>Destination space, 0 when the pawn stays home.</summary>
        public readonly int To;

        public GameAction(ActionType type, int pawn, int from, int to)
        {
            Type = type;
            Pawn = pawn;
            From = from;
            To = to;
        }

        public bool Equals(GameAction other)
        {
            return Type == other.Type && Pawn == other.Pawn && From == other.From && To == other.To;
        }

        public override bool Equals(object obj) { return obj is GameAction && Equals((GameAction)obj); }
        public override int GetHashCode() { return ((int)Type * 31 + Pawn) * 31 * 31 + From * 31 + To; }
        public override string ToString() { return Type + " pawn " + Pawn + " " + From + "->" + To; }
    }

    /// <summary>Why a pawn cannot act on the current roll. Shown to the player by the UI.</summary>
    public enum MoveBlock
    {
        None = 0,
        PawnCompleted = 1,
        NeedsDeployRoll = 2,
        EntryBlockedByTower = 3,
        WouldOvershoot = 4,
        CrossesOpposingTower = 5,
        LandsOnOpposingTower = 6,
        PawnBusy = 7,
        /// <summary>A lone opposing pawn on a Safe tile cannot be landed on.</summary>
        LandsOnSafePawn = 8,
    }
}

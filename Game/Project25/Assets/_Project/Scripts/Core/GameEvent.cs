namespace Game.Core
{
    public enum GameEventType
    {
        DieRolled,
        RollForfeited,
        PawnDeployed,
        PawnMoved,
        PawnWaitingAtGate,
        PawnJumpedGate,
        PawnCaptured,
        TowerFormed,
        TowerBroken,
        CheckpointReached,
        CheckpointRolled,
        DuelRolled,
        DuelTied,
        DuelWon,
        DuelLost,
        PawnPenalised,
        PawnCompleted,
        ExtraRollGranted,
        TurnPassed,
        MatchWon,
        /// <summary>A player completed every pawn (or was the last one left). Value = finishing place.</summary>
        PlayerFinished,
        /// <summary>A pawn set off a special tile. From = the tile's space, Value = <see cref="TileType"/>. Sent even when the effect could not happen.</summary>
        TileTriggered,
        /// <summary>A face-down tile was turned over. From = space, Value = its real type.</summary>
        TileRevealed,
        /// <summary>A tile moved the pawn (boost or trap). From/To = spaces (To 0 = sent home).</summary>
        PawnShifted,
        /// <summary>Two pawns traded places. Player/Pawn at From goes to To; Value = other player * 10 + other pawn.</summary>
        PawnsSwapped,
        ShieldGained,
        /// <summary>A shielded pawn was hit: Player = its owner, it drops From -> To (0 = home) and loses the shield. Value = attacker.</summary>
        ShieldBroken,
    }

    /// <summary>
    /// Something that happened as the result of a step. The presentation layer animates these in order;
    /// it never works out outcomes by itself.
    /// </summary>
    public readonly struct GameEvent
    {
        public readonly GameEventType Type;
        public readonly int Player;
        public readonly int Pawn;
        public readonly int From;
        public readonly int To;
        /// <summary>Die value, tower height or other number, depending on the type.</summary>
        public readonly int Value;

        public GameEvent(GameEventType type, int player, int pawn = -1, int from = 0, int to = 0, int value = 0)
        {
            Type = type;
            Player = player;
            Pawn = pawn;
            From = from;
            To = to;
            Value = value;
        }

        public override string ToString()
        {
            return Type + " p" + Player + (Pawn >= 0 ? " pawn" + Pawn : "") + " " + From + "->" + To + " v" + Value;
        }
    }
}

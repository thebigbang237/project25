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
        /// <summary>The player had no pawn on the route and gets another try at the deploy number. Value = tries left.</summary>
        EntryRetryGranted,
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

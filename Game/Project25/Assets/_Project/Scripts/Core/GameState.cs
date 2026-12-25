using System;

namespace Game.Core
{
    public enum PawnStatus
    {
        Home = 0,
        OnRoute = 1,
        /// <summary>Standing at the checkpoint while its duel is being resolved. Not capturable, blocks nothing.</summary>
        AtCheckpoint = 2,
        Completed = 3,
    }

    public readonly struct PawnState : IEquatable<PawnState>
    {
        public readonly PawnStatus Status;

        /// <summary>Logical space (1..BoardLength) when on the route or at the checkpoint, otherwise 0.</summary>
        public readonly int Space;

        public PawnState(PawnStatus status, int space)
        {
            Status = status;
            Space = space;
        }

        public static PawnState AtHome { get { return new PawnState(PawnStatus.Home, 0); } }
        public static PawnState Done { get { return new PawnState(PawnStatus.Completed, 0); } }
        public static PawnState OnRoute(int space) { return new PawnState(PawnStatus.OnRoute, space); }
        public static PawnState AtCheckpoint(int space) { return new PawnState(PawnStatus.AtCheckpoint, space); }

        public bool Equals(PawnState other) { return Status == other.Status && Space == other.Space; }
        public override bool Equals(object obj) { return obj is PawnState && Equals((PawnState)obj); }
        public override int GetHashCode() { return ((int)Status * 397) ^ Space; }
        public override string ToString() { return Status == PawnStatus.OnRoute ? "Route:" + Space : Status.ToString(); }
    }

    public enum TurnPhase
    {
        /// <summary>The active player must roll the movement die.</summary>
        AwaitingRoll = 0,
        /// <summary>The active player must choose one of the legal actions for the current roll.</summary>
        AwaitingAction = 1,
        /// <summary>A pawn reached the checkpoint; the checkpoint rolls first.</summary>
        AwaitingCheckpointRoll = 2,
        /// <summary>The active player rolls against the checkpoint's number.</summary>
        AwaitingDuelRoll = 3,
        Finished = 4,
    }

    /// <summary>
    /// Complete logical state of a match. Contains no Unity types and no world positions.
    /// Instances handed out by <see cref="RulesEngine"/> are never mutated afterwards.
    /// </summary>
    public sealed class GameState
    {
        internal PawnState[] Pawns;

        public int PlayerCount { get; internal set; }
        public int PawnsPerPlayer { get; internal set; }
        public int ActivePlayer { get; internal set; }
        public TurnPhase Phase { get; internal set; }

        /// <summary>Movement roll currently being resolved, 0 when none.</summary>
        public int CurrentRoll { get; internal set; }

        /// <summary>Movement rolls made by the active player in this turn so far.</summary>
        public int RollsThisTurn { get; internal set; }

        /// <summary>Pawn of the active player waiting at a blocked entry this turn, or -1.</summary>
        public int GatePawn { get; internal set; }

        /// <summary>Pawn of the active player currently in a checkpoint duel, or -1.</summary>
        public int DuelPawn { get; internal set; }

        /// <summary>The checkpoint's roll for the duel in progress, 0 when none.</summary>
        public int CheckpointRoll { get; internal set; }

        /// <summary>Winning player, or -1 while the match is running.</summary>
        public int Winner { get; internal set; }

        /// <summary>Incremented on every accepted step. Used for ordering, reconnect and replay.</summary>
        public int Sequence { get; internal set; }

        internal GameState() { }

        public static GameState CreateNew(RulesetConfig config, int playerCount)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (playerCount < 2 || playerCount > 4) throw new ArgumentOutOfRangeException("playerCount", "2 to 4 players.");

            var state = new GameState
            {
                PlayerCount = playerCount,
                PawnsPerPlayer = config.PawnsPerPlayer,
                Pawns = new PawnState[playerCount * config.PawnsPerPlayer],
                ActivePlayer = 0,
                Phase = TurnPhase.AwaitingRoll,
                GatePawn = -1,
                DuelPawn = -1,
                Winner = -1,
            };
            for (int i = 0; i < state.Pawns.Length; i++) state.Pawns[i] = PawnState.AtHome;
            return state;
        }

        public GameState Clone()
        {
            var copy = (GameState)MemberwiseClone();
            copy.Pawns = (PawnState[])Pawns.Clone();
            return copy;
        }

        public PawnState GetPawn(int player, int pawn)
        {
            return Pawns[player * PawnsPerPlayer + pawn];
        }

        internal void SetPawn(int player, int pawn, PawnState value)
        {
            Pawns[player * PawnsPerPlayer + pawn] = value;
        }

        /// <summary>Number of this player's pawns standing on the given route space.</summary>
        public int CountAt(int player, int space)
        {
            int count = 0;
            int start = player * PawnsPerPlayer;
            for (int i = 0; i < PawnsPerPlayer; i++)
            {
                var p = Pawns[start + i];
                if (p.Status == PawnStatus.OnRoute && p.Space == space) count++;
            }
            return count;
        }

        public int CountWithStatus(int player, PawnStatus status)
        {
            int count = 0;
            int start = player * PawnsPerPlayer;
            for (int i = 0; i < PawnsPerPlayer; i++)
            {
                if (Pawns[start + i].Status == status) count++;
            }
            return count;
        }

        /// <summary>
        /// Finds an opponent of <paramref name="player"/> occupying the space.
        /// Returns the opponent's index and how many pawns they have there, or -1 when no opponent is present.
        /// Different players never share a space, so at most one opponent can be found.
        /// </summary>
        public int OpponentAt(int player, int space, out int count)
        {
            for (int other = 0; other < PlayerCount; other++)
            {
                if (other == player) continue;
                int c = CountAt(other, space);
                if (c > 0)
                {
                    count = c;
                    return other;
                }
            }
            count = 0;
            return -1;
        }
    }
}

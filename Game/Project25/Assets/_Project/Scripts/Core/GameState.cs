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

        /// <summary>Carries a shield from a Shield tile: the next capture only knocks it back instead of sending it home.</summary>
        public readonly bool Shielded;

        public PawnState(PawnStatus status, int space, bool shielded = false)
        {
            Status = status;
            Space = space;
            Shielded = shielded;
        }

        public static PawnState AtHome { get { return new PawnState(PawnStatus.Home, 0); } }
        public static PawnState Done { get { return new PawnState(PawnStatus.Completed, 0); } }
        public static PawnState OnRoute(int space, bool shielded = false) { return new PawnState(PawnStatus.OnRoute, space, shielded); }
        public static PawnState AtCheckpoint(int space, bool shielded = false) { return new PawnState(PawnStatus.AtCheckpoint, space, shielded); }

        public bool Equals(PawnState other) { return Status == other.Status && Space == other.Space && Shielded == other.Shielded; }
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
        /// <summary>The active player's pawn stands on a Swap tile and must pick which lone opposing pawn to trade places with.</summary>
        AwaitingSwapChoice = 5,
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
        /// <summary>The pawn waiting to swap while the phase is AwaitingSwapChoice, otherwise -1.</summary>
        public int SwapPawn { get; internal set; }

        /// <summary>Special tile per space (index = space number), or null when the match has none. See <see cref="TileLayout"/>.</summary>
        internal int[] Tiles;

        public bool HasTiles { get { return Tiles != null; } }

        /// <summary>The real tile on a space, whether or not it has been revealed.</summary>
        public TileType TileAt(int space)
        {
            if (Tiles == null || space < 0 || space >= Tiles.Length) return TileType.None;
            return (TileType)(Tiles[space] % TileLayout.HiddenFlag);
        }

        /// <summary>What players are shown: face-down tiles read as <see cref="TileType.Mystery"/>.</summary>
        public TileType VisibleTileAt(int space)
        {
            if (Tiles == null || space < 0 || space >= Tiles.Length) return TileType.None;
            return Tiles[space] >= TileLayout.HiddenFlag ? TileType.Mystery : (TileType)Tiles[space];
        }

        /// <summary>
        /// The copy a server sends to players: face-down tiles no longer carry their real type, so a
        /// modified app cannot peek. Everything else is public information.
        /// </summary>
        public GameState ForPlayers()
        {
            var copy = Clone();
            if (copy.Tiles != null)
            {
                for (int i = 0; i < copy.Tiles.Length; i++)
                {
                    if (copy.Tiles[i] >= TileLayout.HiddenFlag) copy.Tiles[i] = (int)TileType.Mystery + TileLayout.HiddenFlag;
                }
            }
            return copy;
        }

        /// <summary>Puts a tile layout on a fresh state. Call before the first roll.</summary>
        public GameState WithTiles(int[] tiles)
        {
            var copy = Clone();
            copy.Tiles = tiles == null ? null : (int[])tiles.Clone();
            return copy;
        }

        /// <summary>Per player: 0 = still playing, 1..n = finishing place, <see cref="Absent"/> = not in this match.</summary>
        internal int[] Places;
        public const int Absent = -1;

        /// <summary>Finishing place of a player (1 = first), 0 while still playing, <see cref="Absent"/> if not taking part.</summary>
        public int PlaceOf(int player) { return Places[player]; }
        public bool IsPlaying(int player) { return Places[player] == 0; }
        public bool IsAbsent(int player) { return Places[player] == Absent; }

        public int PlayingCount
        {
            get { int n = 0; for (int i = 0; i < PlayerCount; i++) if (Places[i] == 0) n++; return n; }
        }

        public int ParticipantCount
        {
            get { int n = 0; for (int i = 0; i < PlayerCount; i++) if (Places[i] != Absent) n++; return n; }
        }

        /// <summary>The player holding a place, or -1.</summary>
        public int PlayerInPlace(int place)
        {
            for (int i = 0; i < PlayerCount; i++) if (Places[i] == place) return i;
            return -1;
        }

        internal GameState() { }

        public static GameState CreateNew(RulesetConfig config, int playerCount)
        {
            return CreateNew(config, playerCount, null);
        }

        /// <summary>
        /// Seats marked absent keep their seat number (and so their colour) but take no part: used by series
        /// modes where an eliminated player sits out the following rounds.
        /// </summary>
        public static GameState CreateNew(RulesetConfig config, int playerCount, bool[] absent)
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
                SwapPawn = -1,
                Winner = -1,
            };
            for (int i = 0; i < state.Pawns.Length; i++) state.Pawns[i] = PawnState.AtHome;
            state.Places = new int[playerCount];
            if (absent != null)
            {
                for (int i = 0; i < playerCount; i++) if (absent[i]) state.Places[i] = Absent;
                if (state.ParticipantCount < 2) throw new ArgumentException("At least two players must take part.", "absent");
                while (state.Places[state.ActivePlayer] == Absent) state.ActivePlayer++;
            }
            return state;
        }

        public GameState Clone()
        {
            var copy = (GameState)MemberwiseClone();
            copy.Pawns = (PawnState[])Pawns.Clone();
            copy.Places = (int[])Places.Clone();
            if (Tiles != null) copy.Tiles = (int[])Tiles.Clone();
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

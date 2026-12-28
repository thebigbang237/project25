using System;
using Game.Core;

namespace Game.App
{
    /// <summary>
    /// Knockout: every round is played to the last place, the loser of the round sits out from then on,
    /// and the rest start a new round. The winner of the two-player final is the champion.
    /// Seats keep their number (and colour) for the whole series.
    /// </summary>
    public sealed class KnockoutSeries
    {
        private readonly bool[] _out;

        public KnockoutSeries(int playerCount)
        {
            if (playerCount < 2 || playerCount > 4) throw new ArgumentOutOfRangeException("playerCount");
            _out = new bool[playerCount];
            Round = 1;
            Champion = -1;
            LastEliminated = -1;
        }

        public int PlayerCount { get { return _out.Length; } }
        public int Round { get; private set; }
        public int TotalRounds { get { return _out.Length - 1; } }
        public int Champion { get; private set; }
        public int LastEliminated { get; private set; }
        public bool IsOver { get { return Champion >= 0; } }
        public bool IsOut(int player) { return _out[player]; }

        public int Remaining
        {
            get { int n = 0; for (int i = 0; i < _out.Length; i++) if (!_out[i]) n++; return n; }
        }

        /// <summary>Rules for a round: Classic, played on until only the loser is left.</summary>
        public void Configure(RulesetConfig config)
        {
            config.PlayToLastPlace = true;
        }

        /// <summary>Starting position for the current round, with eliminated seats sitting out.</summary>
        public GameState NewRoundState(RulesetConfig config)
        {
            return GameState.CreateNew(config, _out.Length, (bool[])_out.Clone());
        }

        /// <summary>Records a finished round. Returns the seat that was eliminated.</summary>
        public int Record(GameState finished)
        {
            if (finished.Phase != TurnPhase.Finished) throw new InvalidOperationException("The round is not over.");
            if (IsOver) throw new InvalidOperationException("The series is already over.");

            int loser = finished.PlayerInPlace(finished.ParticipantCount);
            _out[loser] = true;
            LastEliminated = loser;
            if (Remaining == 1) Champion = finished.Winner;
            else Round++;
            return loser;
        }
    }
}

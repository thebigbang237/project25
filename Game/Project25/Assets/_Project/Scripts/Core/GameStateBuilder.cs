using System;

namespace Game.Core
{
    /// <summary>
    /// Builds a match position directly: for tutorials, puzzles, restoring a saved match and repeatable tests.
    /// The builder does not check that a position could arise in real play; callers set up sensible ones.
    /// </summary>
    public sealed class GameStateBuilder
    {
        private readonly GameState _state;
        private readonly RulesetConfig _config;

        public GameStateBuilder(RulesetConfig config, int playerCount)
        {
            _config = config;
            _state = GameState.CreateNew(config, playerCount);
        }

        public GameStateBuilder Place(int player, int pawn, int space)
        {
            if (space < 1 || space >= _config.CheckpointSpace) throw new ArgumentOutOfRangeException("space");
            _state.SetPawn(player, pawn, PawnState.OnRoute(space));
            return this;
        }

        public GameStateBuilder Complete(int player, int pawn)
        {
            _state.SetPawn(player, pawn, PawnState.Done);
            return this;
        }

        public GameStateBuilder ActivePlayer(int player)
        {
            _state.ActivePlayer = player;
            return this;
        }

        public GameState Build()
        {
            return _state.Clone();
        }
    }
}

namespace Game.Core
{
    /// <summary>
    /// Decides how a movement die is drawn. Normally every face is equally likely. One published exception:
    /// a player who is stuck (nothing but the deploy number would let them move) gets a better chance of that
    /// number, so nobody sits out turn after turn. The rule depends only on the board, is the same for every
    /// seat, human or bot, and never looks at who is winning. Duel dice are always plain.
    /// </summary>
    public static class DiceModel
    {
        /// <summary>
        /// True when the active player is about to roll for movement, no face other than the deploy number
        /// would give a legal move, and the deploy number would.
        /// </summary>
        public static bool IsStuck(GameState state, RulesetConfig config)
        {
            if (state.Phase != TurnPhase.AwaitingRoll) return false;

            int player = state.ActivePlayer;
            bool sixHelps = false;
            for (int die = 1; die <= config.DieSides; die++)
            {
                bool any = false;
                for (int pawn = 0; pawn < state.PawnsPerPlayer && !any; pawn++)
                {
                    GameAction ignored;
                    any = LegalActionGenerator.Check(state, config, player, pawn, die, out ignored) == MoveBlock.None;
                }
                if (die == config.DeployRoll) sixHelps = any;
                else if (any) return false;
            }
            return sixHelps;
        }

        /// <summary>Chance, in percent, that the next movement roll is the deploy number. 0 means "plain die".</summary>
        public static int BoostPercent(GameState state, RulesetConfig config)
        {
            return config.StuckSixChancePercent > 0 && IsStuck(state, config) ? config.StuckSixChancePercent : 0;
        }

        /// <summary>Draws the next die for the current phase.</summary>
        public static int Roll(GameState state, RulesetConfig config, IRandomSource random)
        {
            int boost = BoostPercent(state, config);
            if (boost <= 0) return random.RollDie(config.DieSides);

            if (random.RollDie(100) <= boost) return config.DeployRoll;
            int other = random.RollDie(config.DieSides - 1);
            return other >= config.DeployRoll ? other + 1 : other;
        }
    }
}

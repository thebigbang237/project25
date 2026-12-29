using System.Collections.Generic;

namespace Game.Core.Simulation
{
    /// <summary>
    /// Plays carelessly: half the time it picks any legal move, otherwise it plays like <see cref="GreedyPolicy"/>.
    /// Meant for new players. It never cheats and sees only the board.
    /// </summary>
    public sealed class CasualPolicy : IActionPolicy
    {
        private readonly GreedyPolicy _greedy = new GreedyPolicy();

        public GameAction Choose(GameState state, RulesetConfig config, List<GameAction> legal, IRandomSource random)
        {
            if (legal.Count > 1 && random.RollDie(2) == 1) return legal[random.RollDie(legal.Count) - 1];
            return _greedy.Choose(state, config, legal, random);
        }
    }

    /// <summary>
    /// Weighs each legal move: ground gained, captures, the checkpoint, and above all how likely each of its
    /// pawns is to be captured before its next turn. Keeps pawns paired in towers when the route behind is
    /// dangerous. Uses only public board information and the same dice as everyone else.
    /// </summary>
    public sealed class TacticalPolicy : IActionPolicy
    {
        // Weights, in "spaces of progress". Chosen by head-to-head simulation against GreedyPolicy
        // (Project > Run Balance Simulation). Two findings from that: bringing a pawn out on a six matters
        // more than anything else, and the capture-risk estimate is worth about five points of win rate.
        public double RiskWeight = 1.0;
        public double CaptureBase = 6.0;
        public double CaptureProgressWeight = 1.0;
        public double CheckpointBonus = 14.0;
        public double DeployBonus = 25.0;
        public double RedeployCost = 6.0;
        public double BlockWeight = 0.5;

        public GameAction Choose(GameState state, RulesetConfig config, List<GameAction> legal, IRandomSource random)
        {
            int best = 0;
            double bestScore = double.NegativeInfinity;
            for (int i = 0; i < legal.Count; i++)
            {
                double score = Score(state, config, legal[i]);
                if (score > bestScore + 1e-9 || (score > bestScore - 1e-9 && legal[i].To > legal[best].To))
                {
                    bestScore = score;
                    best = i;
                }
            }
            return legal[best];
        }

        private double Score(GameState state, RulesetConfig config, GameAction action)
        {
            int me = state.ActivePlayer;

            // Nothing moves; the pawn only gets a one-in-six chance of jumping the tower on the next roll.
            if (action.Type == ActionType.WaitAtGate) return 1.0;

            // Play the move on a copy of the board and compare the whole position before and after, so that
            // captures, broken towers, rescued pawns and special tiles are all counted as they really land.
            var step = RulesEngine.ApplyAction(state, config, action);
            if (!step.Ok) return double.NegativeInfinity;
            var next = step.State;

            double score = MatchSimulator.Progress(next, config, me) - MatchSimulator.Progress(state, config, me);
            if (action.Type == ActionType.Deploy || action.Type == ActionType.GateJump) score += DeployBonus;
            if (action.To == config.CheckpointSpace)
            {
                // The duel is a coin flip between finishing the pawn and a short step back. Always worth having.
                score += CheckpointBonus;
            }

            // What the move costs the others: pawns sent home, and ground they lose.
            double share = state.PlayerCount == 2 ? 1.0 : 0.7;
            for (int other = 0; other < state.PlayerCount; other++)
            {
                if (other == me) continue;
                int sentHome = next.CountWithStatus(other, PawnStatus.Home) - state.CountWithStatus(other, PawnStatus.Home);
                int lost = MatchSimulator.Progress(state, config, other) - MatchSimulator.Progress(next, config, other);
                score += share * (CaptureBase * sentHome + CaptureProgressWeight * lost);
            }

            // Tile extras: another roll, or a shield picked up.
            if (next.Phase == TurnPhase.AwaitingRoll && next.ActivePlayer == me && state.CurrentRoll != config.ExtraTurnRoll) score += 3.0;
            if (action.Type == ActionType.Move && next.GetPawn(me, action.Pawn).Shielded && !state.GetPawn(me, action.Pawn).Shielded) score += 2.0;

            score += RiskWeight * (TotalExposure(state, config, me) - TotalExposure(next, config, me));
            score += BlockWeight * (TowerBlocking(next, config, me) - TowerBlocking(state, config, me));
            return score;
        }

        /// <summary>Summed danger of every pawn of mine that stands alone on the route.</summary>
        private double TotalExposure(GameState state, RulesetConfig config, int me)
        {
            double total = 0.0;
            for (int space = config.EntrySpace; space < config.CheckpointSpace; space++)
            {
                if (state.CountAt(me, space) == 1) total += Exposure(state, config, me, space);
            }
            return total;
        }

        /// <summary>A tower holds back every opposing pawn behind it unless they roll a six.</summary>
        private static int TowerBlocking(GameState state, RulesetConfig config, int me)
        {
            int total = 0;
            for (int space = config.EntrySpace; space < config.CheckpointSpace; space++)
            {
                if (state.CountAt(me, space) >= config.MinTowerSize) total += OpponentsBehind(state, me, space);
            }
            return total;
        }

        /// <summary>Chance that a lone pawn on this space is captured before its owner plays again, times what that would cost.</summary>
        private double Exposure(GameState state, RulesetConfig config, int me, int space)
        {
            double survive = 1.0;
            for (int other = 0; other < state.PlayerCount; other++)
            {
                if (other == me) continue;
                int hits = 0;
                for (int die = 1; die <= config.DieSides; die++)
                {
                    if (CanReach(state, config, other, me, space, die)) hits++;
                }
                survive *= 1.0 - (double)hits / config.DieSides;
            }
            return (1.0 - survive) * (space + RedeployCost);
        }

        private static bool CanReach(GameState state, RulesetConfig config, int attacker, int me, int space, int die)
        {
            int origin = space - die;
            if (origin == 0 || (space == config.EntrySpace && die == config.DeployRoll))
            {
                // Only a deploying pawn lands on the entry space.
                return space == config.EntrySpace && die == config.DeployRoll
                    && state.CountWithStatus(attacker, PawnStatus.Home) > 0;
            }
            if (origin < config.EntrySpace) return false;
            if (state.CountAt(attacker, origin) == 0) return false;
            if (die == config.TowerPassRoll) return true;

            // A non-six cannot cross a tower that is not the attacker's own.
            for (int s = origin + 1; s < space; s++)
            {
                for (int p = 0; p < state.PlayerCount; p++)
                {
                    if (p != attacker && state.CountAt(p, s) >= config.MinTowerSize) return false;
                }
            }
            return true;
        }

        private static int OpponentsBehind(GameState state, int me, int space)
        {
            int count = 0;
            for (int other = 0; other < state.PlayerCount; other++)
            {
                if (other == me) continue;
                for (int pawn = 0; pawn < state.PawnsPerPlayer; pawn++)
                {
                    var p = state.GetPawn(other, pawn);
                    if (p.Status == PawnStatus.OnRoute && p.Space < space) count++;
                }
            }
            return count;
        }
    }
}

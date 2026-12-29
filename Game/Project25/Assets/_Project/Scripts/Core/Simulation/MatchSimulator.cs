using System.Collections.Generic;

namespace Game.Core.Simulation
{
    /// <summary>Chooses among legal actions. Used by simulations now and as the base for AI opponents later.</summary>
    public interface IActionPolicy
    {
        GameAction Choose(GameState state, RulesetConfig config, List<GameAction> legal, IRandomSource random);
    }

    /// <summary>Picks any legal action with equal probability.</summary>
    public sealed class RandomPolicy : IActionPolicy
    {
        public GameAction Choose(GameState state, RulesetConfig config, List<GameAction> legal, IRandomSource random)
        {
            return legal[random.RollDie(legal.Count) - 1];
        }
    }

    /// <summary>
    /// Plays like a sensible casual player: go for the checkpoint, capture, bring pawns out, build towers,
    /// otherwise advance the leading pawn. Uses only public board information.
    /// </summary>
    public sealed class GreedyPolicy : IActionPolicy
    {
        public GameAction Choose(GameState state, RulesetConfig config, List<GameAction> legal, IRandomSource random)
        {
            int best = 0;
            int bestScore = int.MinValue;
            for (int i = 0; i < legal.Count; i++)
            {
                int score = Score(state, config, legal[i]);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return legal[best];
        }

        private static int Score(GameState state, RulesetConfig config, GameAction action)
        {
            if (action.Type == ActionType.WaitAtGate) return 1;

            int player = state.ActivePlayer;
            int score = action.To;
            if (action.To == config.CheckpointSpace) return 1000;

            int count;
            if (state.OpponentAt(player, action.To, out count) >= 0) score += 500;
            if (state.CountAt(player, action.To) > 0) score += 50;
            if (action.Type == ActionType.Deploy) score += 200;
            if (action.Type == ActionType.GateJump) score += 300;
            return score;
        }
    }

    public sealed class MatchResult
    {
        public int Winner = -1;
        /// <summary>In play-to-last-place matches: the player who finished last. Otherwise -1.</summary>
        public int Loser = -1;
        /// <summary>Movement rolls made when the first player finished.</summary>
        public int RollsAtFirstFinish;
        /// <summary>True when the roll limit was reached without a winner.</summary>
        public bool Stalled;
        public int MovementRolls;
        public int Turns = 1;
        public int ForfeitedRolls;
        /// <summary>Longest run of turns in which one player could not move at all.</summary>
        public int LongestIdleTurns;
        public int Captures;
        public int Duels;
        public int DuelsWon;
        public int GateWaits;
        public int GateJumps;
        public int TowersFormed;
        public int TileEffects;
        /// <summary>How many times the lead (most progress) changed hands.</summary>
        public int LeadChanges;
        public string FinalState;
    }

    /// <summary>Plays a whole match without any presentation. Same seed and policies give the same match.</summary>
    public static class MatchSimulator
    {
        public const int DefaultRollLimit = 200000;

        public static MatchResult Play(RulesetConfig config, int playerCount, ulong seed, IActionPolicy policy, int rollLimit = DefaultRollLimit)
        {
            var policies = new IActionPolicy[playerCount];
            for (int i = 0; i < playerCount; i++) policies[i] = policy;
            return Play(config, seed, policies, rollLimit);
        }

        /// <summary>One policy per seat, so different kinds of player can be matched against each other.</summary>
        public static MatchResult Play(RulesetConfig config, ulong seed, IActionPolicy[] policies, int rollLimit = DefaultRollLimit, int tileCount = 0)
        {
            int playerCount = policies.Length;
            var random = new SeededRandom(seed);
            var state = GameState.CreateNew(config, playerCount);
            if (tileCount > 0) state = state.WithTiles(TileLayout.Generate(config, random, tileCount));
            var result = new MatchResult();
            int lastLeader = -1;
            var idle = new int[playerCount * 2]; // per player: current idle run, whether this turn moved anything

            while (state.Phase != TurnPhase.Finished)
            {
                if (result.MovementRolls >= rollLimit)
                {
                    result.Stalled = true;
                    break;
                }

                StepResult step;
                if (state.Phase == TurnPhase.AwaitingAction || state.Phase == TurnPhase.AwaitingSwapChoice)
                {
                    var legal = LegalActionGenerator.Generate(state, config);
                    step = RulesEngine.ApplyAction(state, config, policies[state.ActivePlayer].Choose(state, config, legal, random));
                }
                else
                {
                    step = RulesEngine.ApplyRoll(state, config, DiceModel.Roll(state, config, random));
                }

                TrackIdle(result, state, step, idle);
                if (!step.Ok) throw new System.InvalidOperationException("Simulation produced a rejected step: " + step.Error);
                Tally(result, step.Events);
                state = step.State;
                int leader = Leader(state);
                if (leader >= 0 && leader != lastLeader) { if (lastLeader >= 0) result.LeadChanges++; lastLeader = leader; }
            }

            result.Winner = state.Winner;
            if (config.PlayToLastPlace && !result.Stalled) result.Loser = state.PlayerInPlace(state.ParticipantCount);
            result.FinalState = GameStateCodec.Encode(state);
            return result;
        }

        /// <summary>Total progress of a player's pawns (a completed pawn counts as the full route plus a little).</summary>
        public static int Progress(GameState state, RulesetConfig config, int player)
        {
            int total = 0;
            for (int i = 0; i < state.PawnsPerPlayer; i++)
            {
                var p = state.GetPawn(player, i);
                if (p.Status == PawnStatus.OnRoute || p.Status == PawnStatus.AtCheckpoint) total += p.Space;
                else if (p.Status == PawnStatus.Completed) total += config.CheckpointSpace;
            }
            return total;
        }

        // The player clearly in front, or -1 while it is tied.
        private static int Leader(GameState state)
        {
            int best = -1, bestScore = -1; bool tie = false;
            for (int p = 0; p < state.PlayerCount; p++)
            {
                int score = 0;
                for (int i = 0; i < state.PawnsPerPlayer; i++)
                {
                    var pawn = state.GetPawn(p, i);
                    if (pawn.Status == PawnStatus.Completed) score += 30;
                    else if (pawn.Status != PawnStatus.Home) score += pawn.Space;
                }
                if (score > bestScore) { bestScore = score; best = p; tie = false; }
                else if (score == bestScore) tie = true;
            }
            return tie ? -1 : best;
        }

        private static void TrackIdle(MatchResult result, GameState before, StepResult step, int[] idle)
        {
            if (!step.Ok) return;
            int player = before.ActivePlayer;
            if (before.Phase == TurnPhase.AwaitingAction) idle[player * 2 + 1] = 1;
            for (int i = 0; i < step.Events.Count; i++)
            {
                if (step.Events[i].Type != GameEventType.TurnPassed) continue;
                if (idle[player * 2 + 1] == 1) idle[player * 2] = 0;
                else if (++idle[player * 2] > result.LongestIdleTurns) result.LongestIdleTurns = idle[player * 2];
                idle[player * 2 + 1] = 0;
            }
        }

        private static void Tally(MatchResult result, IReadOnlyList<GameEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i].Type)
                {
                    case GameEventType.DieRolled: result.MovementRolls++; break;
                    case GameEventType.PlayerFinished: if (events[i].Value == 1) result.RollsAtFirstFinish = result.MovementRolls; break;
                    case GameEventType.TurnPassed: result.Turns++; break;
                    case GameEventType.RollForfeited: result.ForfeitedRolls++; break;
                    case GameEventType.PawnCaptured: result.Captures++; break;
                    case GameEventType.CheckpointReached: result.Duels++; break;
                    case GameEventType.DuelWon: result.DuelsWon++; break;
                    case GameEventType.PawnWaitingAtGate: result.GateWaits++; break;
                    case GameEventType.PawnJumpedGate: result.GateJumps++; break;
                    case GameEventType.TowerFormed: result.TowersFormed++; break;
                    case GameEventType.TileTriggered: result.TileEffects++; break;
                }
            }
        }
    }
}

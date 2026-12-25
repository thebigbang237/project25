using System.Collections.Generic;

namespace Game.Core
{
    public sealed class StepResult
    {
        public readonly bool Ok;
        public readonly string Error;
        /// <summary>The new state when accepted; the unchanged input state when rejected.</summary>
        public readonly GameState State;
        public readonly IReadOnlyList<GameEvent> Events;

        private static readonly GameEvent[] NoEvents = new GameEvent[0];

        private StepResult(bool ok, string error, GameState state, IReadOnlyList<GameEvent> events)
        {
            Ok = ok;
            Error = error;
            State = state;
            Events = events;
        }

        internal static StepResult Accepted(GameState state, List<GameEvent> events)
        {
            return new StepResult(true, null, state, events);
        }

        internal static StepResult Rejected(GameState state, string error)
        {
            return new StepResult(false, error, state, NoEvents);
        }
    }

    /// <summary>
    /// The rules of the game as two pure transitions: a die result arrives, or the active player picks an action.
    /// The engine never generates randomness; whoever drives it (local match, server, test) supplies die values.
    /// Resolution order follows Documentation/03 section D.
    /// </summary>
    public static class RulesEngine
    {
        /// <summary>
        /// Feeds a die result. Depending on the phase this is the active player's movement roll,
        /// the checkpoint's roll, or the player's duel roll.
        /// </summary>
        public static StepResult ApplyRoll(GameState state, RulesetConfig config, int die)
        {
            if (die < 1 || die > config.DieSides) return StepResult.Rejected(state, "Die value out of range.");

            var events = new List<GameEvent>(6);
            GameState s;
            int player = state.ActivePlayer;

            switch (state.Phase)
            {
                case TurnPhase.AwaitingRoll:
                    s = state.Clone();
                    s.CurrentRoll = die;
                    s.RollsThisTurn++;
                    events.Add(new GameEvent(GameEventType.DieRolled, player, value: die));
                    s.Phase = TurnPhase.AwaitingAction;
                    if (LegalActionGenerator.Generate(s, config).Count == 0)
                    {
                        events.Add(new GameEvent(GameEventType.RollForfeited, player, value: die));
                        EndRoll(s, config, events);
                    }
                    break;

                case TurnPhase.AwaitingCheckpointRoll:
                    // The checkpoint rolls once per challenge. A six does not make it roll again.
                    s = state.Clone();
                    s.CheckpointRoll = die;
                    s.Phase = TurnPhase.AwaitingDuelRoll;
                    events.Add(new GameEvent(GameEventType.CheckpointRolled, player, s.DuelPawn, value: die));
                    break;

                case TurnPhase.AwaitingDuelRoll:
                    s = state.Clone();
                    ResolveDuelRoll(s, config, die, events);
                    break;

                default:
                    return StepResult.Rejected(state, "No roll is expected in phase " + state.Phase + ".");
            }

            s.Sequence++;
            return StepResult.Accepted(s, events);
        }

        /// <summary>Applies the action chosen by the active player for the current roll.</summary>
        public static StepResult ApplyAction(GameState state, RulesetConfig config, GameAction action)
        {
            if (state.Phase != TurnPhase.AwaitingAction) return StepResult.Rejected(state, "No action is expected in phase " + state.Phase + ".");
            if (action.Pawn < 0 || action.Pawn >= state.PawnsPerPlayer) return StepResult.Rejected(state, "Unknown pawn.");

            int player = state.ActivePlayer;
            GameAction legal;
            var block = LegalActionGenerator.Check(state, config, player, action.Pawn, state.CurrentRoll, out legal);
            if (block != MoveBlock.None) return StepResult.Rejected(state, "Illegal action: " + block + ".");
            if (!legal.Equals(action)) return StepResult.Rejected(state, "Action does not match the legal action for that pawn.");

            var s = state.Clone();
            var events = new List<GameEvent>(6);

            switch (action.Type)
            {
                case ActionType.WaitAtGate:
                    s.GatePawn = action.Pawn;
                    events.Add(new GameEvent(GameEventType.PawnWaitingAtGate, player, action.Pawn));
                    break;

                case ActionType.Deploy:
                    s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To));
                    events.Add(new GameEvent(GameEventType.PawnDeployed, player, action.Pawn, 0, action.To));
                    ResolveLanding(s, config, player, action.To, events);
                    break;

                case ActionType.GateJump:
                    s.GatePawn = -1;
                    s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To));
                    events.Add(new GameEvent(GameEventType.PawnJumpedGate, player, action.Pawn, 0, action.To));
                    ResolveLanding(s, config, player, action.To, events);
                    break;

                case ActionType.Move:
                    int towerBefore = s.CountAt(player, action.From);
                    if (action.To == config.CheckpointSpace)
                    {
                        s.SetPawn(player, action.Pawn, PawnState.AtCheckpoint(action.To));
                        events.Add(new GameEvent(GameEventType.PawnMoved, player, action.Pawn, action.From, action.To));
                        NoteTowerBroken(s, config, player, action.From, towerBefore, events);
                        events.Add(new GameEvent(GameEventType.CheckpointReached, player, action.Pawn, action.From, action.To));
                        s.DuelPawn = action.Pawn;
                        s.CheckpointRoll = 0;
                        s.Phase = TurnPhase.AwaitingCheckpointRoll;
                        s.Sequence++;
                        // The movement roll stays stored: its extra-turn effect is settled after the duel.
                        return StepResult.Accepted(s, events);
                    }

                    s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To));
                    events.Add(new GameEvent(GameEventType.PawnMoved, player, action.Pawn, action.From, action.To));
                    NoteTowerBroken(s, config, player, action.From, towerBefore, events);
                    ResolveLanding(s, config, player, action.To, events);
                    break;
            }

            EndRoll(s, config, events);
            s.Sequence++;
            return StepResult.Accepted(s, events);
        }

        private static void ResolveDuelRoll(GameState s, RulesetConfig config, int die, List<GameEvent> events)
        {
            int player = s.ActivePlayer;
            int pawn = s.DuelPawn;
            int checkpoint = s.CheckpointRoll;
            events.Add(new GameEvent(GameEventType.DuelRolled, player, pawn, value: die));

            if (die == checkpoint)
            {
                // A tie is not a loss: the player rolls again against the same checkpoint number.
                events.Add(new GameEvent(GameEventType.DuelTied, player, pawn, value: die));
                return;
            }

            if (die > checkpoint)
            {
                s.SetPawn(player, pawn, PawnState.Done);
                events.Add(new GameEvent(GameEventType.DuelWon, player, pawn, value: die));
                events.Add(new GameEvent(GameEventType.PawnCompleted, player, pawn, config.CheckpointSpace, 0));

                if (s.CountWithStatus(player, PawnStatus.Completed) == s.PawnsPerPlayer)
                {
                    s.Winner = player;
                    s.Phase = TurnPhase.Finished;
                    s.DuelPawn = -1;
                    s.CheckpointRoll = 0;
                    s.CurrentRoll = 0;
                    events.Add(new GameEvent(GameEventType.MatchWon, player));
                    return;
                }
            }
            else
            {
                events.Add(new GameEvent(GameEventType.DuelLost, player, pawn, value: die));
                ApplyPenalty(s, config, player, pawn, checkpoint, events);
            }

            s.DuelPawn = -1;
            s.CheckpointRoll = 0;

            if (config.DuelRollsGrantExtraTurn && die == config.ExtraTurnRoll)
            {
                // Mode option: treat the duel roll as the roll that decides the extra turn.
                s.CurrentRoll = die;
            }
            EndRoll(s, config, events);
        }

        /// <summary>
        /// Losing the duel moves the pawn back by the checkpoint's number. If that space is an opposing tower,
        /// the pawn is placed one space further back, repeated until it is clear of towers (owner ruling 2026-12-25).
        /// </summary>
        private static void ApplyPenalty(GameState s, RulesetConfig config, int player, int pawn, int checkpointRoll, List<GameEvent> events)
        {
            int from = config.CheckpointSpace;
            int target = from - checkpointRoll;
            while (target >= config.EntrySpace && LegalActionGenerator.IsOpposingTower(s, config, player, target))
            {
                target--;
            }

            if (target < config.EntrySpace)
            {
                // Only reachable on very short custom boards: nowhere left to stand, back home.
                s.SetPawn(player, pawn, PawnState.AtHome);
                events.Add(new GameEvent(GameEventType.PawnPenalised, player, pawn, from, 0, checkpointRoll));
                return;
            }

            s.SetPawn(player, pawn, PawnState.OnRoute(target));
            events.Add(new GameEvent(GameEventType.PawnPenalised, player, pawn, from, target, checkpointRoll));
            ResolveLanding(s, config, player, target, events);
        }

        /// <summary>Captures a single opposing pawn on the space and reports tower formation.</summary>
        private static void ResolveLanding(GameState s, RulesetConfig config, int player, int space, List<GameEvent> events)
        {
            int count;
            int opponent = s.OpponentAt(player, space, out count);
            if (opponent >= 0)
            {
                // Legality checks guarantee this is a single pawn; towers can never be landed on.
                for (int i = 0; i < s.PawnsPerPlayer; i++)
                {
                    var p = s.GetPawn(opponent, i);
                    if (p.Status == PawnStatus.OnRoute && p.Space == space)
                    {
                        s.SetPawn(opponent, i, PawnState.AtHome);
                        events.Add(new GameEvent(GameEventType.PawnCaptured, opponent, i, space, 0, player));
                    }
                }
            }

            int own = s.CountAt(player, space);
            if (own >= config.MinTowerSize)
            {
                events.Add(new GameEvent(GameEventType.TowerFormed, player, -1, space, space, own));
            }
        }

        private static void NoteTowerBroken(GameState s, RulesetConfig config, int player, int space, int countBefore, List<GameEvent> events)
        {
            int after = s.CountAt(player, space);
            if (countBefore >= config.MinTowerSize && after < config.MinTowerSize)
            {
                events.Add(new GameEvent(GameEventType.TowerBroken, player, -1, space, space, after));
            }
        }

        /// <summary>Closes the current movement roll: another roll after a six, otherwise the next player.</summary>
        private static void EndRoll(GameState s, RulesetConfig config, List<GameEvent> events)
        {
            int roll = s.CurrentRoll;
            s.CurrentRoll = 0;
            s.Phase = TurnPhase.AwaitingRoll;

            bool underLimit = config.MaxRollsPerTurn <= 0 || s.RollsThisTurn < config.MaxRollsPerTurn;
            if (roll == config.ExtraTurnRoll && underLimit)
            {
                events.Add(new GameEvent(GameEventType.ExtraRollGranted, s.ActivePlayer, value: roll));
                return;
            }

            // Optional: a player with nothing on the route keeps trying for the deploy number.
            if (s.RollsThisTurn < config.EntryAttempts
                && s.CountWithStatus(s.ActivePlayer, PawnStatus.OnRoute) == 0
                && s.CountWithStatus(s.ActivePlayer, PawnStatus.AtCheckpoint) == 0
                && s.CountWithStatus(s.ActivePlayer, PawnStatus.Home) > 0)
            {
                events.Add(new GameEvent(GameEventType.EntryRetryGranted, s.ActivePlayer, value: config.EntryAttempts - s.RollsThisTurn));
                return;
            }

            s.ActivePlayer = (s.ActivePlayer + 1) % s.PlayerCount;
            s.RollsThisTurn = 0;
            s.GatePawn = -1;
            events.Add(new GameEvent(GameEventType.TurnPassed, s.ActivePlayer));
        }
    }
}

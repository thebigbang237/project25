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

        /// <summary>Wraps a step that a server has already decided, so a client can replay it.</summary>
        public static StepResult FromServer(GameState state, List<GameEvent> events)
        {
            return new StepResult(true, null, state, events);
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
            if (state.Phase == TurnPhase.AwaitingSwapChoice) return ApplySwap(state, config, action);
            if (state.Phase != TurnPhase.AwaitingAction) return StepResult.Rejected(state, "No action is expected in phase " + state.Phase + ".");
            if (action.Pawn < 0 || action.Pawn >= state.PawnsPerPlayer) return StepResult.Rejected(state, "Unknown pawn.");

            int player = state.ActivePlayer;
            GameAction legal;
            var block = LegalActionGenerator.Check(state, config, player, action.Pawn, state.CurrentRoll, out legal);
            if (block != MoveBlock.None) return StepResult.Rejected(state, "Illegal action: " + block + ".");
            if (!legal.Equals(action)) return StepResult.Rejected(state, "Action does not match the legal action for that pawn.");

            var s = state.Clone();
            var events = new List<GameEvent>(6);
            var ctx = new MoveContext();

            switch (action.Type)
            {
                case ActionType.WaitAtGate:
                    s.GatePawn = action.Pawn;
                    events.Add(new GameEvent(GameEventType.PawnWaitingAtGate, player, action.Pawn));
                    break;

                case ActionType.Deploy:
                    s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To));
                    events.Add(new GameEvent(GameEventType.PawnDeployed, player, action.Pawn, 0, action.To));
                    Land(s, config, ctx, player, action.Pawn, action.To, events);
                    break;

                case ActionType.GateJump:
                    s.GatePawn = -1;
                    s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To));
                    events.Add(new GameEvent(GameEventType.PawnJumpedGate, player, action.Pawn, 0, action.To));
                    Land(s, config, ctx, player, action.Pawn, action.To, events);
                    break;

                case ActionType.Move:
                    int towerBefore = s.CountAt(player, action.From);
                    if (action.To == config.CheckpointSpace)
                    {
                        s.SetPawn(player, action.Pawn, PawnState.AtCheckpoint(action.To, s.GetPawn(player, action.Pawn).Shielded));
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

                    s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To, s.GetPawn(player, action.Pawn).Shielded));
                    events.Add(new GameEvent(GameEventType.PawnMoved, player, action.Pawn, action.From, action.To));
                    NoteTowerBroken(s, config, player, action.From, towerBefore, events);
                    Land(s, config, ctx, player, action.Pawn, action.To, events);
                    break;
            }

            Settle(s, config, ctx, events);
            s.Sequence++;
            return StepResult.Accepted(s, events);
        }

        private static void ResolveDuelRoll(GameState s, RulesetConfig config, int die, List<GameEvent> events)
        {
            int player = s.ActivePlayer;
            int pawn = s.DuelPawn;
            int checkpoint = s.CheckpointRoll;
            var ctx = new MoveContext();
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
                    int place = s.ParticipantCount - s.PlayingCount + 1;
                    s.Places[player] = place;
                    events.Add(new GameEvent(GameEventType.PlayerFinished, player, value: place));
                    s.DuelPawn = -1;
                    s.CheckpointRoll = 0;
                    s.CurrentRoll = 0; // a finished player has nothing left to roll for

                    bool over = !config.PlayToLastPlace || s.PlayingCount <= 1;
                    if (over)
                    {
                        if (config.PlayToLastPlace)
                        {
                            // Whoever is still on the board takes the last place.
                            for (int other = 0; other < s.PlayerCount; other++)
                            {
                                if (s.Places[other] != 0) continue;
                                s.Places[other] = s.ParticipantCount;
                                events.Add(new GameEvent(GameEventType.PlayerFinished, other, value: s.ParticipantCount));
                            }
                        }
                        s.Winner = s.PlayerInPlace(1);
                        s.Phase = TurnPhase.Finished;
                        events.Add(new GameEvent(GameEventType.MatchWon, s.Winner));
                        return;
                    }

                    EndRoll(s, config, events);
                    return;
                }
            }
            else
            {
                events.Add(new GameEvent(GameEventType.DuelLost, player, pawn, value: die));
                ApplyPenalty(s, config, ctx, player, pawn, checkpoint, events);
            }

            s.DuelPawn = -1;
            s.CheckpointRoll = 0;

            if (config.DuelRollsGrantExtraTurn && die == config.ExtraTurnRoll)
            {
                // Mode option: treat the duel roll as the roll that decides the extra turn.
                s.CurrentRoll = die;
            }
            Settle(s, config, ctx, events);
        }

        /// <summary>
        /// Losing the duel moves the pawn back by the checkpoint's number. If that space is an opposing tower,
        /// the pawn is placed one space further back, repeated until it is clear of towers (owner ruling 2026-12-25).
        /// </summary>
        private static void ApplyPenalty(GameState s, RulesetConfig config, MoveContext ctx, int player, int pawn, int checkpointRoll, List<GameEvent> events)
        {
            int from = config.CheckpointSpace;
            int target = from - checkpointRoll;
            while (target >= config.EntrySpace && LegalActionGenerator.CannotLandOn(s, config, player, target))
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

            // A shield is only ever lost by absorbing a capture, so it comes back from the challenge.
            s.SetPawn(player, pawn, PawnState.OnRoute(target, s.GetPawn(player, pawn).Shielded));
            events.Add(new GameEvent(GameEventType.PawnPenalised, player, pawn, from, target, checkpointRoll));
            Land(s, config, ctx, player, pawn, target, events);
        }

        /// <summary>Captures a single opposing pawn on the space and reports tower formation.</summary>
        private static void ResolveLanding(GameState s, RulesetConfig config, MoveContext ctx, int player, int space, List<GameEvent> events)
        {
            int count;
            int opponent = s.OpponentAt(player, space, out count);
            if (opponent >= 0)
            {
                // Legality checks guarantee this is a single pawn; towers can never be landed on.
                for (int i = 0; i < s.PawnsPerPlayer; i++)
                {
                    var p = s.GetPawn(opponent, i);
                    if (p.Status == PawnStatus.OnRoute && p.Space == space && p.Shielded)
                    {
                        // The shield takes the hit: the pawn drops back one space (further only past a tower
                        // or a pawn on safe ground it may not land on), loses the shield, and lands there like
                        // any other pawn: it can capture, form a tower and set off a tile.
                        int back = space - 1;
                        while (back >= config.EntrySpace && LegalActionGenerator.CannotLandOn(s, config, opponent, back)) back--;
                        bool onBoard = back >= config.EntrySpace;
                        s.SetPawn(opponent, i, onBoard ? PawnState.OnRoute(back) : PawnState.AtHome);
                        events.Add(new GameEvent(GameEventType.ShieldBroken, opponent, i, space, onBoard ? back : 0, player));
                        if (onBoard) Land(s, config, ctx, opponent, i, back, events);
                    }
                    else if (p.Status == PawnStatus.OnRoute && p.Space == space)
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

        /// <summary>What one move has set off so far. A tile works once per move, which is what ends every chain.</summary>
        private sealed class MoveContext
        {
            public long UsedTiles;
            public bool RollAgain;
            public int SwapPawn = -1;
            public bool NoSwap;
            public int Depth;
        }

        /// <summary>
        /// A pawn has just been put on a space, by whatever means: dice, boost, trap, shield knock-back or a
        /// lost challenge. It lands by the normal rules (captures a lone opponent, joins its own pawns) and then
        /// sets off the tile there, unless that tile has already worked during this move.
        /// </summary>
        private static void Land(GameState s, RulesetConfig config, MoveContext ctx, int player, int pawn, int space, List<GameEvent> events)
        {
            ResolveLanding(s, config, ctx, player, space, events);

            var me = s.GetPawn(player, pawn);
            if (me.Status != PawnStatus.OnRoute || me.Space != space) return;
            var tile = s.TileAt(space);
            if (tile == TileType.None || tile == TileType.Safe) return;

            long bit = 1L << space;
            if ((ctx.UsedTiles & bit) != 0 || ctx.Depth >= 32) return;

            // A pawn pushed onto a tile during someone else's turn cannot roll or choose a swap.
            bool ownTurn = player == s.ActivePlayer;
            if (!ownTurn && (tile == TileType.RollAgain || tile == TileType.Swap)) return;

            ctx.UsedTiles |= bit;
            ctx.Depth++;
            if (s.Tiles[space] >= TileLayout.HiddenFlag)
            {
                s.Tiles[space] = (int)tile;
                events.Add(new GameEvent(GameEventType.TileRevealed, player, pawn, space, space, (int)tile));
            }
            events.Add(new GameEvent(GameEventType.TileTriggered, player, pawn, space, space, (int)tile));

            switch (tile)
            {
                case TileType.RollAgain:
                    ctx.RollAgain = true;
                    break;

                case TileType.Shield:
                    if (!me.Shielded)
                    {
                        s.SetPawn(player, pawn, PawnState.OnRoute(space, true));
                        events.Add(new GameEvent(GameEventType.ShieldGained, player, pawn, space, space));
                    }
                    break;

                case TileType.Boost:
                {
                    int target = space + config.TileBoostSpaces;
                    if (target >= config.CheckpointSpace) break;
                    bool blocked = LegalActionGenerator.CannotLandOn(s, config, player, target);
                    for (int between = space + 1; between < target && !blocked; between++)
                    {
                        blocked = LegalActionGenerator.IsOpposingTower(s, config, player, between);
                    }
                    if (!blocked) ShiftPawn(s, config, ctx, player, pawn, space, target, events);
                    break;
                }

                case TileType.Trap:
                {
                    int target = space - config.TileTrapSpaces;
                    while (target >= config.EntrySpace && LegalActionGenerator.CannotLandOn(s, config, player, target)) target--;
                    ShiftPawn(s, config, ctx, player, pawn, space, target < config.EntrySpace ? 0 : target, events);
                    break;
                }

                case TileType.Swap:
                    // A pawn that has just joined its own pawns here stays with them.
                    if (!ctx.NoSwap && s.CountAt(player, space) == 1) ctx.SwapPawn = pawn;
                    break;
            }
        }

        private static void ShiftPawn(GameState s, RulesetConfig config, MoveContext ctx, int player, int pawn, int from, int to, List<GameEvent> events)
        {
            int ownBefore = s.CountAt(player, from);
            bool shield = s.GetPawn(player, pawn).Shielded;
            s.SetPawn(player, pawn, to > 0 ? PawnState.OnRoute(to, shield) : PawnState.AtHome);
            events.Add(new GameEvent(GameEventType.PawnShifted, player, pawn, from, to));
            NoteTowerBroken(s, config, player, from, ownBefore, events);
            if (to > 0) Land(s, config, ctx, player, pawn, to, events);
        }

        /// <summary>Closes a move: a pending swap choice first, then a Roll Again tile, otherwise the usual end of roll.</summary>
        private static void Settle(GameState s, RulesetConfig config, MoveContext ctx, List<GameEvent> events)
        {
            int player = s.ActivePlayer;
            if (ctx.SwapPawn >= 0)
            {
                var pawn = s.GetPawn(player, ctx.SwapPawn);
                if (pawn.Status == PawnStatus.OnRoute && LegalActionGenerator.SwapTargets(s, config, player, pawn.Space).Count > 0)
                {
                    // The movement roll stays stored: a six still gives its extra roll after the swap.
                    s.SwapPawn = ctx.SwapPawn;
                    s.Phase = TurnPhase.AwaitingSwapChoice;
                    return;
                }
            }

            if (ctx.RollAgain && s.CurrentRoll != config.ExtraTurnRoll)
            {
                // A Roll Again tile: same player, fresh roll. (A six already grants this.)
                s.CurrentRoll = 0;
                s.Phase = TurnPhase.AwaitingRoll;
                events.Add(new GameEvent(GameEventType.ExtraRollGranted, player, value: 0));
                return;
            }

            EndRoll(s, config, events);
        }

        /// <summary>The player on a Swap tile has chosen. Swapping is compulsory whenever a target exists.</summary>
        private static StepResult ApplySwap(GameState state, RulesetConfig config, GameAction action)
        {
            bool legal = false;
            foreach (var option in LegalActionGenerator.Generate(state, config)) legal |= option.Equals(action);
            if (!legal) return StepResult.Rejected(state, "That pawn cannot be swapped with.");

            var s = state.Clone();
            var events = new List<GameEvent>(4);
            int player = s.ActivePlayer;
            int count;
            int other = s.OpponentAt(player, action.To, out count);
            for (int i = 0; i < s.PawnsPerPlayer; i++)
            {
                var theirs = s.GetPawn(other, i);
                if (theirs.Status != PawnStatus.OnRoute || theirs.Space != action.To) continue;
                var mine = s.GetPawn(player, action.Pawn);
                s.SetPawn(player, action.Pawn, PawnState.OnRoute(action.To, mine.Shielded));
                s.SetPawn(other, i, PawnState.OnRoute(action.From, theirs.Shielded));
                events.Add(new GameEvent(GameEventType.PawnsSwapped, player, action.Pawn, action.From, action.To, other * 10 + i));
                break;
            }
            s.SwapPawn = -1;

            // The arriving pawn sets off whatever tile it now stands on, except another swap. The pawn sent
            // to the Swap tile triggers nothing: that tile has already worked this move.
            var ctx = new MoveContext { NoSwap = true };
            ctx.UsedTiles |= 1L << action.From;
            Land(s, config, ctx, player, action.Pawn, action.To, events);
            Settle(s, config, ctx, events);
            s.Sequence++;
            return StepResult.Accepted(s, events);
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

            do { s.ActivePlayer = (s.ActivePlayer + 1) % s.PlayerCount; }
            while (!s.IsPlaying(s.ActivePlayer));
            s.RollsThisTurn = 0;
            s.GatePawn = -1;
            events.Add(new GameEvent(GameEventType.TurnPassed, s.ActivePlayer));
        }
    }
}

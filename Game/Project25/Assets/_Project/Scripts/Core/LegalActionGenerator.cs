using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Works out what the active player may do with the current roll, and why a pawn may not act.</summary>
    public static class LegalActionGenerator
    {
        /// <summary>All legal actions for the active player and the roll stored in the state.</summary>
        public static List<GameAction> Generate(GameState state, RulesetConfig config)
        {
            var actions = new List<GameAction>(state.PawnsPerPlayer);
            if (state.Phase == TurnPhase.AwaitingSwapChoice)
            {
                int from = state.GetPawn(state.ActivePlayer, state.SwapPawn).Space;
                foreach (int target in SwapTargets(state, config, state.ActivePlayer, from))
                {
                    actions.Add(new GameAction(ActionType.Swap, state.SwapPawn, from, target));
                }
                return actions;
            }
            if (state.Phase != TurnPhase.AwaitingAction) return actions;

            for (int pawn = 0; pawn < state.PawnsPerPlayer; pawn++)
            {
                GameAction action;
                if (Check(state, config, state.ActivePlayer, pawn, state.CurrentRoll, out action) == MoveBlock.None)
                {
                    actions.Add(action);
                }
            }
            return actions;
        }

        /// <summary>
        /// Checks one pawn against a roll. Returns <see cref="MoveBlock.None"/> and the resulting action when
        /// the pawn can act, otherwise the reason it cannot.
        /// </summary>
        public static MoveBlock Check(GameState state, RulesetConfig config, int player, int pawn, int roll, out GameAction action)
        {
            action = default(GameAction);
            var p = state.GetPawn(player, pawn);

            switch (p.Status)
            {
                case PawnStatus.Completed:
                    return MoveBlock.PawnCompleted;
                case PawnStatus.AtCheckpoint:
                    return MoveBlock.PawnBusy;
                case PawnStatus.Home:
                    return CheckDeploy(state, config, player, pawn, roll, out action);
                default:
                    return CheckMove(state, config, player, pawn, p.Space, roll, out action);
            }
        }

        public static bool IsOpposingTower(GameState state, RulesetConfig config, int player, int space)
        {
            int count;
            return state.OpponentAt(player, space, out count) >= 0 && count >= config.MinTowerSize;
        }

        /// <summary>
        /// Spaces holding a lone opposing pawn that a pawn on a Swap tile may trade places with: anywhere on the
        /// route, ahead or behind, except towers and pawns on Safe ground.
        /// </summary>
        public static List<int> SwapTargets(GameState state, RulesetConfig config, int player, int fromSpace)
        {
            var targets = new List<int>();
            for (int space = config.EntrySpace; space < config.CheckpointSpace; space++)
            {
                if (space == fromSpace || state.TileAt(space) == TileType.Safe) continue;
                int count;
                if (state.OpponentAt(player, space, out count) >= 0 && count < config.MinTowerSize) targets.Add(space);
            }
            return targets;
        }

        /// <summary>True when an opposing pawn stands on a Safe tile there.</summary>
        public static bool IsSafePawn(GameState state, int player, int space)
        {
            int count;
            return state.TileAt(space) == TileType.Safe && state.OpponentAt(player, space, out count) >= 0;
        }

        /// <summary>A space this player's pawn may not end on: an opposing tower, or an opposing pawn on Safe ground.</summary>
        public static bool CannotLandOn(GameState state, RulesetConfig config, int player, int space)
        {
            return IsOpposingTower(state, config, player, space) || IsSafePawn(state, player, space);
        }

        private static MoveBlock CheckDeploy(GameState state, RulesetConfig config, int player, int pawn, int roll, out GameAction action)
        {
            action = default(GameAction);
            if (roll != config.DeployRoll) return MoveBlock.NeedsDeployRoll;

            int entry = config.EntrySpace;
            if (!IsOpposingTower(state, config, player, entry))
            {
                action = new GameAction(ActionType.Deploy, pawn, 0, entry);
                return MoveBlock.None;
            }

            if (config.BlockedEntry != BlockedEntryRule.GateThenJump) return MoveBlock.EntryBlockedByTower;

            if (state.GatePawn == -1)
            {
                action = new GameAction(ActionType.WaitAtGate, pawn, 0, 0);
                return MoveBlock.None;
            }

            // Only the pawn that already waited may jump; the others stay blocked this turn.
            if (state.GatePawn != pawn) return MoveBlock.EntryBlockedByTower;

            int destination = entry + roll;
            if (destination > config.CheckpointSpace) return MoveBlock.WouldOvershoot;

            // The jump crosses the entry space itself, so the path starts just before it.
            var block = CheckPath(state, config, player, entry - 1, destination, roll);
            if (block != MoveBlock.None) return block;

            action = new GameAction(ActionType.GateJump, pawn, 0, destination);
            return MoveBlock.None;
        }

        private static MoveBlock CheckMove(GameState state, RulesetConfig config, int player, int pawn, int from, int roll, out GameAction action)
        {
            action = default(GameAction);
            int destination = from + roll;
            if (destination > config.CheckpointSpace) return MoveBlock.WouldOvershoot;

            var block = CheckPath(state, config, player, from, destination, roll);
            if (block != MoveBlock.None) return block;

            action = new GameAction(ActionType.Move, pawn, from, destination);
            return MoveBlock.None;
        }

        /// <summary>Tower rules for travelling from (exclusive) to destination (inclusive).</summary>
        private static MoveBlock CheckPath(GameState state, RulesetConfig config, int player, int from, int destination, int roll)
        {
            int towersCrossed = 0;
            for (int space = from + 1; space < destination; space++)
            {
                if (IsOpposingTower(state, config, player, space)) towersCrossed++;
            }

            if (towersCrossed > 0)
            {
                if (roll != config.TowerPassRoll) return MoveBlock.CrossesOpposingTower;
                if (towersCrossed > 1 && !config.SixPassesMultipleTowers) return MoveBlock.CrossesOpposingTower;
            }

            // Nobody rests on the checkpoint space, so only route spaces can hold a tower.
            if (destination < config.CheckpointSpace && IsOpposingTower(state, config, player, destination))
            {
                return MoveBlock.LandsOnOpposingTower;
            }
            if (destination < config.CheckpointSpace && IsSafePawn(state, player, destination))
            {
                return MoveBlock.LandsOnSafePawn;
            }

            return MoveBlock.None;
        }
    }
}

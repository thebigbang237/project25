using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    /// <summary>Shared helpers: build a board position directly, then feed rolls and actions.</summary>
    public abstract class RulesTestBase
    {
        protected RulesetConfig Config;

        [SetUp]
        public void SetUpConfig()
        {
            Config = RulesetConfig.ClassicV1();
        }

        protected GameState NewGame(int players = 4)
        {
            return GameState.CreateNew(Config, players);
        }

        protected static void Place(GameState state, int player, int pawn, int space)
        {
            state.SetPawn(player, pawn, PawnState.OnRoute(space));
        }

        protected static void Complete(GameState state, int player, params int[] pawns)
        {
            foreach (var pawn in pawns) state.SetPawn(player, pawn, PawnState.Done);
        }

        protected StepResult Roll(GameState state, int die)
        {
            var result = RulesEngine.ApplyRoll(state, Config, die);
            Assert.IsTrue(result.Ok, "Roll rejected: " + result.Error);
            return result;
        }

        protected List<GameAction> Legal(GameState state)
        {
            return LegalActionGenerator.Generate(state, Config);
        }

        protected StepResult Act(GameState state, ActionType type, int pawn)
        {
            var matches = Legal(state).Where(a => a.Type == type && a.Pawn == pawn).ToList();
            Assert.AreEqual(1, matches.Count, "Expected exactly one legal " + type + " for pawn " + pawn + ". Legal: " + string.Join(", ", Legal(state)));
            var result = RulesEngine.ApplyAction(state, Config, matches[0]);
            Assert.IsTrue(result.Ok, "Action rejected: " + result.Error);
            return result;
        }

        protected MoveBlock Block(GameState state, int pawn)
        {
            GameAction ignored;
            return LegalActionGenerator.Check(state, Config, state.ActivePlayer, pawn, state.CurrentRoll, out ignored);
        }

        protected static bool Has(StepResult result, GameEventType type)
        {
            return result.Events.Any(e => e.Type == type);
        }
    }
}

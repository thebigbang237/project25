using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class MovementRulesTests : RulesTestBase
    {
        [Test]
        public void NewGame_AllPawnsHome_FirstPlayerRolls()
        {
            var s = NewGame();
            Assert.AreEqual(0, s.ActivePlayer);
            Assert.AreEqual(TurnPhase.AwaitingRoll, s.Phase);
            for (int player = 0; player < 4; player++)
                Assert.AreEqual(4, s.CountWithStatus(player, PawnStatus.Home));
        }

        [Test]
        public void NonSix_WithAllPawnsHome_IsForfeitedAndTurnPasses()
        {
            var r = Roll(NewGame(), 3);
            Assert.IsTrue(Has(r, GameEventType.RollForfeited));
            Assert.AreEqual(1, r.State.ActivePlayer);
            Assert.AreEqual(TurnPhase.AwaitingRoll, r.State.Phase);
        }

        [Test]
        public void Six_DeploysToSpaceOne_AndGrantsAnotherRoll()
        {
            var r = Roll(NewGame(), 6);
            Assert.AreEqual(TurnPhase.AwaitingAction, r.State.Phase);
            Assert.IsTrue(Legal(r.State).All(a => a.Type == ActionType.Deploy));

            r = Act(r.State, ActionType.Deploy, 0);
            Assert.AreEqual(PawnState.OnRoute(1), r.State.GetPawn(0, 0));
            Assert.AreEqual(0, r.State.ActivePlayer, "A six grants another roll.");
            Assert.AreEqual(TurnPhase.AwaitingRoll, r.State.Phase);
            Assert.IsTrue(Has(r, GameEventType.ExtraRollGranted));
        }

        [Test]
        public void Six_LetsPlayerChooseBetweenDeployAndMove()
        {
            var s = NewGame();
            Place(s, 0, 0, 5);
            var r = Roll(s, 6);
            var legal = Legal(r.State);
            Assert.IsTrue(legal.Any(a => a.Type == ActionType.Move && a.Pawn == 0 && a.To == 11));
            Assert.IsTrue(legal.Any(a => a.Type == ActionType.Deploy));
        }

        [Test]
        public void SixesAreUnlimited()
        {
            var s = NewGame();
            Place(s, 0, 0, 1);
            for (int i = 0; i < 3; i++)
            {
                s = Roll(s, 6).State;
                s = Act(s, ActionType.Move, 0).State;
                Assert.AreEqual(0, s.ActivePlayer);
            }
            Assert.AreEqual(PawnState.OnRoute(19), s.GetPawn(0, 0));
            s = Roll(s, 6).State;
            s = Act(s, ActionType.Deploy, 1).State;
            Assert.AreEqual(0, s.ActivePlayer, "Fourth six in a row still grants a roll.");
        }

        [Test]
        public void NonSix_MovesAndPassesTurn()
        {
            var s = NewGame();
            Place(s, 0, 0, 4);
            s = Roll(s, 3).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(PawnState.OnRoute(7), r.State.GetPawn(0, 0));
            Assert.AreEqual(1, r.State.ActivePlayer);
        }

        [Test]
        public void FriendlyPawnsStack_AndFormTower()
        {
            var s = NewGame();
            Place(s, 0, 0, 4);
            Place(s, 0, 1, 7);
            s = Roll(s, 3).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(2, r.State.CountAt(0, 7));
            Assert.IsTrue(Has(r, GameEventType.TowerFormed));
        }

        [Test]
        public void TowerSplits_WhenOnePawnLeaves()
        {
            var s = NewGame();
            Place(s, 0, 0, 7);
            Place(s, 0, 1, 7);
            s = Roll(s, 2).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.IsTrue(Has(r, GameEventType.TowerBroken));
            Assert.AreEqual(1, r.State.CountAt(0, 7));
            Assert.AreEqual(1, r.State.CountAt(0, 9));
        }

        [Test]
        public void LandingOnSingleOpponent_CapturesIt()
        {
            var s = NewGame();
            Place(s, 0, 0, 4);
            Place(s, 1, 2, 7);
            s = Roll(s, 3).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(PawnState.AtHome, r.State.GetPawn(1, 2));
            Assert.AreEqual(PawnState.OnRoute(7), r.State.GetPawn(0, 0));
            Assert.IsTrue(Has(r, GameEventType.PawnCaptured));
        }

        [Test]
        public void Deploying_CapturesSingleOpponentOnSpaceOne()
        {
            var s = NewGame();
            Place(s, 1, 0, 1);
            s = Roll(s, 6).State;
            var r = Act(s, ActionType.Deploy, 0);
            Assert.AreEqual(PawnState.AtHome, r.State.GetPawn(1, 0));
            Assert.AreEqual(PawnState.OnRoute(1), r.State.GetPawn(0, 0));
        }

        [Test]
        public void SingleOpponentPawn_DoesNotBlockPassing()
        {
            var s = NewGame();
            Place(s, 0, 0, 4);
            Place(s, 1, 0, 6);
            s = Roll(s, 4).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(PawnState.OnRoute(8), r.State.GetPawn(0, 0));
            Assert.AreEqual(PawnState.OnRoute(6), r.State.GetPawn(1, 0));
        }

        [Test]
        public void IllegalAction_IsRejected_AndStateIsUnchanged()
        {
            var s = NewGame();
            Place(s, 0, 0, 4);
            s = Roll(s, 3).State;
            var before = GameStateCodec.Encode(s);
            var r = RulesEngine.ApplyAction(s, Config, new GameAction(ActionType.Move, 0, 4, 9));
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(before, GameStateCodec.Encode(r.State));
        }

        [Test]
        public void Action_BeforeRolling_IsRejected()
        {
            var s = NewGame();
            Place(s, 0, 0, 4);
            var r = RulesEngine.ApplyAction(s, Config, new GameAction(ActionType.Move, 0, 4, 7));
            Assert.IsFalse(r.Ok);
        }
    
        [Test]
        public void EntryAttempts_Option_GivesThreeTriesOnlyWhileNothingIsOnTheRoute()
        {
            Config.EntryAttempts = 3;
            var s = NewGame(2);

            var first = Roll(s, 2);
            Assert.IsTrue(Has(first, GameEventType.EntryRetryGranted));
            Assert.AreEqual(0, first.State.ActivePlayer);

            var second = Roll(first.State, 3);
            Assert.AreEqual(0, second.State.ActivePlayer);

            var third = Roll(second.State, 4);
            Assert.IsTrue(Has(third, GameEventType.TurnPassed));
            Assert.AreEqual(1, third.State.ActivePlayer);

            // With a pawn already out, a wasted roll simply ends the turn.
            var t = NewGame(2);
            Place(t, 0, 0, 24);
            var wasted = Roll(t, 5);
            Assert.IsFalse(Has(wasted, GameEventType.EntryRetryGranted));
            Assert.AreEqual(1, wasted.State.ActivePlayer);
        }

        [Test]
        public void EntryAttempts_Default_IsOneTry()
        {
            var s = NewGame(2);
            Assert.AreEqual(1, Roll(s, 2).State.ActivePlayer);
        }
    }
}

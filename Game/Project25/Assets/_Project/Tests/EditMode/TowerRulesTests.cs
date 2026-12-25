using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class TowerRulesTests : RulesTestBase
    {
        private GameState WithOpposingTowerAt(int space)
        {
            var s = NewGame();
            Place(s, 1, 0, space);
            Place(s, 1, 1, space);
            return s;
        }

        [Test]
        public void NonSix_CannotCrossOpposingTower()
        {
            var s = WithOpposingTowerAt(8);
            Place(s, 0, 0, 5);
            s.CurrentRoll = 4;
            s.Phase = TurnPhase.AwaitingAction;
            Assert.AreEqual(MoveBlock.CrossesOpposingTower, Block(s, 0));
        }

        [Test]
        public void BlockedOnlyPawn_ForfeitsRoll_AndPawnDoesNotMove()
        {
            var s = WithOpposingTowerAt(8);
            Place(s, 0, 0, 5);
            var r = Roll(s, 4);
            Assert.IsTrue(Has(r, GameEventType.RollForfeited));
            Assert.AreEqual(PawnState.OnRoute(5), r.State.GetPawn(0, 0));
            Assert.AreEqual(1, r.State.ActivePlayer);
        }

        [Test]
        public void BlockedPawn_PlayerMayMoveAnotherPawn()
        {
            var s = WithOpposingTowerAt(8);
            Place(s, 0, 0, 5);
            Place(s, 0, 1, 10);
            var r = Roll(s, 4);
            var legal = Legal(r.State);
            Assert.AreEqual(1, legal.Count);
            Assert.AreEqual(1, legal[0].Pawn);
        }

        [Test]
        public void PawnMayMoveCloserToTower_WithoutCrossing()
        {
            var s = WithOpposingTowerAt(8);
            Place(s, 0, 0, 5);
            s = Roll(s, 2).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(PawnState.OnRoute(7), r.State.GetPawn(0, 0));
        }

        [Test]
        public void Six_PassesOverOpposingTower()
        {
            var s = WithOpposingTowerAt(8);
            Place(s, 0, 0, 5);
            s = Roll(s, 6).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(PawnState.OnRoute(11), r.State.GetPawn(0, 0));
            Assert.AreEqual(2, r.State.CountAt(1, 8), "The tower is untouched.");
        }

        [Test]
        public void Six_CannotLandOnOpposingTower()
        {
            var s = WithOpposingTowerAt(11);
            Place(s, 0, 0, 5);
            s.CurrentRoll = 6;
            s.Phase = TurnPhase.AwaitingAction;
            Assert.AreEqual(MoveBlock.LandsOnOpposingTower, Block(s, 0));
        }

        [Test]
        public void NonSix_CannotLandOnOpposingTower()
        {
            var s = WithOpposingTowerAt(8);
            Place(s, 0, 0, 5);
            s.CurrentRoll = 3;
            s.Phase = TurnPhase.AwaitingAction;
            Assert.AreEqual(MoveBlock.LandsOnOpposingTower, Block(s, 0));
        }

        [Test]
        public void OwnTower_NeverBlocksItsOwner()
        {
            var s = NewGame();
            Place(s, 0, 1, 8);
            Place(s, 0, 2, 8);
            Place(s, 0, 0, 5);
            s = Roll(s, 4).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(PawnState.OnRoute(9), r.State.GetPawn(0, 0));
        }

        [Test]
        public void TowerOnSpaceOne_FirstSixOnlyWaitsAtGate()
        {
            var s = WithOpposingTowerAt(1);
            var r = Roll(s, 6);
            var legal = Legal(r.State);
            Assert.IsTrue(legal.All(a => a.Type == ActionType.WaitAtGate));

            r = Act(r.State, ActionType.WaitAtGate, 0);
            Assert.AreEqual(4, r.State.CountWithStatus(0, PawnStatus.Home), "Nothing left home.");
            Assert.AreEqual(0, r.State.ActivePlayer, "The six still grants another roll.");
            Assert.AreEqual(0, r.State.GatePawn);
        }

        [Test]
        public void TowerOnSpaceOne_SecondSixJumpsOverIt()
        {
            var s = WithOpposingTowerAt(1);
            s = Roll(s, 6).State;
            s = Act(s, ActionType.WaitAtGate, 0).State;
            s = Roll(s, 6).State;
            var r = Act(s, ActionType.GateJump, 0);
            Assert.AreEqual(PawnState.OnRoute(7), r.State.GetPawn(0, 0));
            Assert.AreEqual(2, r.State.CountAt(1, 1));
            Assert.AreEqual(-1, r.State.GatePawn);
        }

        [Test]
        public void TowerOnSpaceOne_WaitIsLostWhenNextRollIsNotSix()
        {
            var s = WithOpposingTowerAt(1);
            s = Roll(s, 6).State;
            s = Act(s, ActionType.WaitAtGate, 0).State;
            var r = Roll(s, 4);
            Assert.IsTrue(Has(r, GameEventType.RollForfeited));
            Assert.AreEqual(1, r.State.ActivePlayer);
            Assert.AreEqual(-1, r.State.GatePawn);
            Assert.AreEqual(4, r.State.CountWithStatus(0, PawnStatus.Home));
        }

        [Test]
        public void TowerOnSpaceOne_OwnerCanStillDeployOntoIt()
        {
            var s = WithOpposingTowerAt(1);
            s.ActivePlayer = 1;
            s = Roll(s, 6).State;
            var r = Act(s, ActionType.Deploy, 2);
            Assert.AreEqual(3, r.State.CountAt(1, 1));
        }
    }
}

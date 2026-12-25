using NUnit.Framework;

namespace Game.Core.Tests
{
    public class CheckpointRulesTests : RulesTestBase
    {
        /// <summary>Player 0 has one pawn on 22 and has just moved it onto 25 with a three.</summary>
        private GameState AtCheckpoint(GameState s = null, int from = 22)
        {
            s = s ?? NewGame();
            Place(s, 0, 0, from);
            s = Roll(s, 25 - from).State;
            var r = Act(s, ActionType.Move, 0);
            Assert.AreEqual(TurnPhase.AwaitingCheckpointRoll, r.State.Phase);
            Assert.IsTrue(Has(r, GameEventType.CheckpointReached));
            return r.State;
        }

        [Test]
        public void Overshoot_IsNotALegalMove()
        {
            var s = NewGame();
            Place(s, 0, 0, 22);
            s.CurrentRoll = 4;
            s.Phase = TurnPhase.AwaitingAction;
            Assert.AreEqual(MoveBlock.WouldOvershoot, Block(s, 0));
        }

        [Test]
        public void Overshoot_PlayerMayMoveAnotherPawn()
        {
            var s = NewGame();
            Place(s, 0, 0, 22);
            Place(s, 0, 1, 10);
            s = Roll(s, 4).State;
            var legal = Legal(s);
            Assert.AreEqual(1, legal.Count);
            Assert.AreEqual(1, legal[0].Pawn);
        }

        [Test]
        public void Overshoot_WithSix_PlayerMayDeploy()
        {
            var s = NewGame();
            Place(s, 0, 0, 22);
            s = Roll(s, 6).State;
            var legal = Legal(s);
            Assert.IsTrue(legal.Count > 0);
            Assert.IsTrue(legal.TrueForAll(a => a.Type == ActionType.Deploy));
        }

        [Test]
        public void Overshoot_WithNoAlternative_ForfeitsRoll()
        {
            var s = NewGame();
            Place(s, 0, 0, 22);
            var r = Roll(s, 5);
            Assert.IsTrue(Has(r, GameEventType.RollForfeited));
            Assert.AreEqual(PawnState.OnRoute(22), r.State.GetPawn(0, 0));
            Assert.AreEqual(1, r.State.ActivePlayer);
        }

        [Test]
        public void HigherRoll_WinsDuel_AndCompletesPawn()
        {
            var s = AtCheckpoint();
            s = Roll(s, 3).State;
            Assert.AreEqual(TurnPhase.AwaitingDuelRoll, s.Phase);
            var r = Roll(s, 5);
            Assert.AreEqual(PawnStatus.Completed, r.State.GetPawn(0, 0).Status);
            Assert.IsTrue(Has(r, GameEventType.DuelWon));
            Assert.AreEqual(1, r.State.ActivePlayer, "Arrived with a three, so the turn passes.");
        }

        [Test]
        public void LowerRoll_LosesDuel_AndMovesBackByCheckpointRoll()
        {
            // Owner's reference example: checkpoint 4, player 2, pawn goes from 25 to 21.
            var s = AtCheckpoint();
            s = Roll(s, 4).State;
            var r = Roll(s, 2);
            Assert.AreEqual(PawnState.OnRoute(21), r.State.GetPawn(0, 0));
            Assert.IsTrue(Has(r, GameEventType.DuelLost));
            Assert.AreEqual(1, r.State.ActivePlayer);
        }

        [Test]
        public void Tie_PlayerRollsAgain_AgainstSameCheckpointNumber()
        {
            var s = AtCheckpoint();
            s = Roll(s, 4).State;
            var r = Roll(s, 4);
            Assert.IsTrue(Has(r, GameEventType.DuelTied));
            Assert.AreEqual(TurnPhase.AwaitingDuelRoll, r.State.Phase);
            Assert.AreEqual(4, r.State.CheckpointRoll);
            Assert.AreEqual(0, r.State.ActivePlayer);

            r = Roll(r.State, 5);
            Assert.AreEqual(PawnStatus.Completed, r.State.GetPawn(0, 0).Status);
        }

        [Test]
        public void CheckpointSix_DoesNotRollAgain_AndCanOnlyBeTiedOrLost()
        {
            var s = AtCheckpoint();
            s = Roll(s, 6).State;
            Assert.AreEqual(TurnPhase.AwaitingDuelRoll, s.Phase);
            s = Roll(s, 6).State;
            Assert.AreEqual(TurnPhase.AwaitingDuelRoll, s.Phase, "Tie: roll again.");
            var r = Roll(s, 5);
            Assert.AreEqual(PawnState.OnRoute(19), r.State.GetPawn(0, 0));
        }

        [Test]
        public void DuelSix_DoesNotGrantExtraTurn()
        {
            var s = AtCheckpoint();
            s = Roll(s, 2).State;
            var r = Roll(s, 6);
            Assert.AreEqual(PawnStatus.Completed, r.State.GetPawn(0, 0).Status);
            Assert.AreEqual(1, r.State.ActivePlayer);
        }

        [Test]
        public void ArrivingWithSix_StillGrantsExtraRollAfterDuel()
        {
            var s = AtCheckpoint(null, 19);
            s = Roll(s, 5).State;
            var r = Roll(s, 1);
            Assert.AreEqual(PawnState.OnRoute(20), r.State.GetPawn(0, 0));
            Assert.AreEqual(0, r.State.ActivePlayer);
            Assert.AreEqual(TurnPhase.AwaitingRoll, r.State.Phase);
        }

        [Test]
        public void Penalty_OntoSingleOpponent_CapturesIt()
        {
            var s = NewGame();
            Place(s, 1, 0, 21);
            s = AtCheckpoint(s);
            s = Roll(s, 4).State;
            var r = Roll(s, 1);
            Assert.AreEqual(PawnState.OnRoute(21), r.State.GetPawn(0, 0));
            Assert.AreEqual(PawnState.AtHome, r.State.GetPawn(1, 0));
        }

        [Test]
        public void Penalty_OntoOwnPawn_FormsTower()
        {
            var s = NewGame();
            Place(s, 0, 1, 21);
            s = AtCheckpoint(s);
            s = Roll(s, 4).State;
            var r = Roll(s, 1);
            Assert.AreEqual(2, r.State.CountAt(0, 21));
            Assert.IsTrue(Has(r, GameEventType.TowerFormed));
        }

        [Test]
        public void Penalty_OntoOpposingTower_PlacesPawnOneSpaceBehindIt()
        {
            var s = NewGame();
            Place(s, 1, 0, 21);
            Place(s, 1, 1, 21);
            s = AtCheckpoint(s);
            s = Roll(s, 4).State;
            var r = Roll(s, 1);
            Assert.AreEqual(PawnState.OnRoute(20), r.State.GetPawn(0, 0));
            Assert.AreEqual(2, r.State.CountAt(1, 21));
        }

        [Test]
        public void OneCompletedPawn_DoesNotWin()
        {
            var s = AtCheckpoint();
            s = Roll(s, 1).State;
            var r = Roll(s, 2);
            Assert.AreEqual(-1, r.State.Winner);
            Assert.AreNotEqual(TurnPhase.Finished, r.State.Phase);
        }

        [Test]
        public void FourthCompletedPawn_WinsTheMatch()
        {
            var s = NewGame();
            Complete(s, 0, 1, 2, 3);
            s = AtCheckpoint(s);
            s = Roll(s, 1).State;
            var r = Roll(s, 2);
            Assert.AreEqual(0, r.State.Winner);
            Assert.AreEqual(TurnPhase.Finished, r.State.Phase);
            Assert.IsTrue(Has(r, GameEventType.MatchWon));
            Assert.IsFalse(RulesEngine.ApplyRoll(r.State, Config, 3).Ok, "No rolls after the match ends.");
        }

        [Test]
        public void PawnInDuel_CannotBeCaptured_AndBlocksNothing()
        {
            var s = AtCheckpoint();
            Assert.AreEqual(PawnStatus.AtCheckpoint, s.GetPawn(0, 0).Status);
            Assert.AreEqual(0, s.CountAt(0, 25));
        }
    }
}

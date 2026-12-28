using NUnit.Framework;
using Game.Core.Simulation;

namespace Game.Core.Tests
{
    /// <summary>Playing on for second and third place, and seats that sit out.</summary>
    public class RankedFinishTests : RulesTestBase
    {
        // Player 0's last pawn stands on 19; a six takes it to 25, the checkpoint rolls 1 and the player 6.
        private StepResult FinishPlayer(GameState s, int player)
        {
            s.ActivePlayer = player;
            Complete(s, player, 0, 1, 2);
            Place(s, player, 3, 19);
            var moved = Act(Roll(s, 6).State, ActionType.Move, 3);
            var cp = Roll(moved.State, 1);
            return Roll(cp.State, 6);
        }

        [Test]
        public void Classic_EndsAtTheFirstFinisher()
        {
            var done = FinishPlayer(NewGame(4), 0);
            Assert.AreEqual(TurnPhase.Finished, done.State.Phase);
            Assert.AreEqual(0, done.State.Winner);
            Assert.AreEqual(1, done.State.PlaceOf(0));
        }

        [Test]
        public void PlayToLastPlace_ContinuesAndSkipsFinishedPlayers()
        {
            Config.PlayToLastPlace = true;
            var first = FinishPlayer(NewGame(4), 0);

            Assert.AreNotEqual(TurnPhase.Finished, first.State.Phase);
            Assert.AreEqual(1, first.State.PlaceOf(0));
            Assert.AreEqual(1, first.State.ActivePlayer, "The six that finished the player gives no further roll.");
            Assert.IsTrue(Has(first, GameEventType.PlayerFinished));

            // Players 1, 2 and 3 waste a roll each; the turn must come back to 1, not to the finished 0.
            var s = first.State;
            s = Roll(s, 2).State;
            s = Roll(s, 2).State;
            s = Roll(s, 2).State;
            Assert.AreEqual(1, s.ActivePlayer);
        }

        [Test]
        public void PlayToLastPlace_EndsWhenOnePlayerIsLeft_AndThatPlayerIsLast()
        {
            Config.PlayToLastPlace = true;
            var s = FinishPlayer(NewGame(3), 0).State;
            var end = FinishPlayer(s, 1);

            Assert.AreEqual(TurnPhase.Finished, end.State.Phase);
            Assert.AreEqual(0, end.State.Winner);
            Assert.AreEqual(2, end.State.PlaceOf(1));
            Assert.AreEqual(3, end.State.PlaceOf(2));
            Assert.IsTrue(Has(end, GameEventType.MatchWon));
        }

        [Test]
        public void AbsentSeats_NeverGetATurn_AndDoNotCountAsPlaces()
        {
            Config.PlayToLastPlace = true;
            var s = GameState.CreateNew(Config, 4, new[] { true, false, false, true });
            Assert.AreEqual(1, s.ActivePlayer);
            Assert.AreEqual(2, s.ParticipantCount);

            s = Roll(s, 2).State;
            Assert.AreEqual(2, s.ActivePlayer);
            s = Roll(s, 2).State;
            Assert.AreEqual(1, s.ActivePlayer);

            var end = FinishPlayer(s, 2);
            Assert.AreEqual(TurnPhase.Finished, end.State.Phase);
            Assert.AreEqual(2, end.State.Winner);
            Assert.AreEqual(2, end.State.PlaceOf(1));
            Assert.AreEqual(GameState.Absent, end.State.PlaceOf(0));
        }

        [Test]
        public void Codec_KeepsPlaces()
        {
            Config.PlayToLastPlace = true;
            var s = FinishPlayer(GameState.CreateNew(Config, 4, new[] { false, false, false, true }), 0).State;
            var back = GameStateCodec.Decode(GameStateCodec.Encode(s));
            Assert.AreEqual(1, back.PlaceOf(0));
            Assert.AreEqual(GameState.Absent, back.PlaceOf(3));
            Assert.AreEqual(GameStateCodec.Encode(s), GameStateCodec.Encode(back));
        }

        [Test]
        public void PlayToLastPlace_WholeMatches_RankEveryone()
        {
            Config.PlayToLastPlace = true;
            for (ulong seed = 1; seed <= 25; seed++)
            {
                var r = MatchSimulator.Play(Config, 4, seed, new GreedyPolicy(), 100000);
                Assert.IsFalse(r.Stalled);
                Assert.GreaterOrEqual(r.Loser, 0);
                Assert.AreNotEqual(r.Winner, r.Loser);
            }
        }
    }
}

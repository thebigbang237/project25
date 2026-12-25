using NUnit.Framework;
using Game.Core.Simulation;

namespace Game.Core.Tests
{
    public class DeterminismTests : RulesTestBase
    {
        [Test]
        public void Codec_RoundTripsEveryField()
        {
            var s = NewGame(3);
            Place(s, 0, 0, 12);
            Place(s, 1, 3, 24);
            Complete(s, 2, 0);
            s.ActivePlayer = 2;
            s.Phase = TurnPhase.AwaitingDuelRoll;
            s.CurrentRoll = 6;
            s.RollsThisTurn = 3;
            s.GatePawn = 1;
            s.DuelPawn = 2;
            s.CheckpointRoll = 4;
            s.Sequence = 77;

            var text = GameStateCodec.Encode(s);
            var back = GameStateCodec.Decode(text);
            Assert.AreEqual(text, GameStateCodec.Encode(back));
            Assert.AreEqual(PawnState.OnRoute(24), back.GetPawn(1, 3));
            Assert.AreEqual(TurnPhase.AwaitingDuelRoll, back.Phase);
        }

        [Test]
        public void SameSeed_ProducesIdenticalMatch()
        {
            var a = MatchSimulator.Play(Config, 4, 42, new GreedyPolicy());
            var b = MatchSimulator.Play(Config, 4, 42, new GreedyPolicy());
            Assert.AreEqual(a.FinalState, b.FinalState);
            Assert.AreEqual(a.MovementRolls, b.MovementRolls);
            Assert.AreEqual(a.Winner, b.Winner);
        }

        [Test]
        public void SaveAndLoadMidMatch_ContinuesIdentically()
        {
            // Play the same dice twice; the second run is encoded and decoded after every step.
            var diceA = new SeededRandom(7);
            var diceB = new SeededRandom(7);
            var policy = new GreedyPolicy();
            var a = NewGame();
            var b = NewGame();

            for (int step = 0; step < 400 && a.Phase != TurnPhase.Finished; step++)
            {
                a = Step(a, diceA, policy);
                b = GameStateCodec.Decode(GameStateCodec.Encode(Step(b, diceB, policy)));
                Assert.AreEqual(GameStateCodec.Encode(a), GameStateCodec.Encode(b), "Diverged at step " + step);
            }
        }

        [Test]
        public void SimulatedMatches_Finish_AndNeverMixPlayersOnOneSpace()
        {
            foreach (var policy in new IActionPolicy[] { new GreedyPolicy(), new RandomPolicy() })
            {
                for (int players = 2; players <= 4; players++)
                {
                    var dice = new SeededRandom((ulong)(100 + players));
                    var s = NewGame(players);
                    int steps = 0;
                    while (s.Phase != TurnPhase.Finished && steps++ < 400000)
                    {
                        s = Step(s, dice, policy);
                        AssertNoMixedSpaces(s);
                    }
                    Assert.AreEqual(TurnPhase.Finished, s.Phase, policy.GetType().Name + " with " + players + " players did not finish.");
                    Assert.AreEqual(4, s.CountWithStatus(s.Winner, PawnStatus.Completed));
                }
            }
        }

        [Test]
        public void SeededDie_IsRoughlyFair()
        {
            var dice = new SeededRandom(2026);
            var counts = new int[7];
            for (int i = 0; i < 60000; i++) counts[dice.RollDie(6)]++;
            for (int face = 1; face <= 6; face++)
                Assert.That(counts[face], Is.InRange(9500, 10500), "Face " + face);
        }

        private GameState Step(GameState s, IRandomSource dice, IActionPolicy policy)
        {
            StepResult r = s.Phase == TurnPhase.AwaitingAction
                ? RulesEngine.ApplyAction(s, Config, policy.Choose(s, Config, Legal(s), dice))
                : RulesEngine.ApplyRoll(s, Config, dice.RollDie(Config.DieSides));
            Assert.IsTrue(r.Ok, r.Error);
            return r.State;
        }

        private void AssertNoMixedSpaces(GameState s)
        {
            for (int space = 1; space <= Config.BoardLength; space++)
            {
                int owners = 0;
                for (int player = 0; player < s.PlayerCount; player++)
                    if (s.CountAt(player, space) > 0) owners++;
                Assert.LessOrEqual(owners, 1, "Space " + space + " holds pawns of more than one player.");
            }
        }
    }
}

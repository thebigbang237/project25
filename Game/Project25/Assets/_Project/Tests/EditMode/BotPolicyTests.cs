using NUnit.Framework;
using Game.Core.Simulation;

namespace Game.Core.Tests
{
    /// <summary>The computer players: they must always play legally, and the Hard one must show its reasoning.</summary>
    public class BotPolicyTests : RulesTestBase
    {
        private GameAction Choice(IActionPolicy policy, GameState state, int die)
        {
            var rolled = Roll(state, die).State;
            return policy.Choose(rolled, Config, Legal(rolled), new SeededRandom(1));
        }

        [Test]
        public void Hard_KeepsTowerTogether_WhenAnOpponentIsCloseBehind()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 10);
            Place(s, 0, 1, 10);
            Place(s, 0, 2, 3);
            Place(s, 1, 0, 8);

            // Splitting the tower would leave both pawns in reach of the pawn on 8.
            Assert.AreEqual(2, Choice(new TacticalPolicy(), s, 2).Pawn);
            // The Normal bot just pushes its front pawn.
            Assert.AreEqual(12, Choice(new GreedyPolicy(), s, 2).To);
        }

        [Test]
        public void Hard_TakesACapture_OverPlainProgress()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 0, 1, 15);
            Place(s, 1, 0, 8);

            var choice = Choice(new TacticalPolicy(), s, 3);
            Assert.AreEqual(0, choice.Pawn);
            Assert.AreEqual(8, choice.To);
        }

        [Test]
        public void Hard_BringsAPawnOut_OnASix()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 10);

            Assert.AreEqual(ActionType.Deploy, Choice(new TacticalPolicy(), s, 6).Type);
        }

        [Test]
        public void Hard_RescuesAPawnInDanger_BeforeAdvancingASafeOne()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 14); // three ahead of the opponent: can be hit
            Place(s, 0, 1, 20); // nine ahead: out of reach
            Place(s, 1, 0, 11);

            // 14 -> 18 takes the pawn out of reach. The Normal bot would push the front pawn to 24 instead.
            Assert.AreEqual(0, Choice(new TacticalPolicy(), s, 4).Pawn);
            Assert.AreEqual(1, Choice(new GreedyPolicy(), s, 4).Pawn);
        }

        [Test]
        public void EveryBot_PlaysWholeMatchesLegally()
        {
            var seats = new IActionPolicy[] { new TacticalPolicy(), new CasualPolicy(), new GreedyPolicy(), new RandomPolicy() };
            for (ulong seed = 1; seed <= 40; seed++)
            {
                // The simulator throws if any bot offers a move the rules reject.
                var result = MatchSimulator.Play(Config, seed, seats, 50000);
                Assert.IsFalse(result.Stalled, "Stalled on seed " + seed);
                Assert.GreaterOrEqual(result.Winner, 0);
            }
        }

        [Test]
        public void MixedBots_SameSeed_ProduceIdenticalMatch()
        {
            var a = MatchSimulator.Play(Config, 7, new IActionPolicy[] { new TacticalPolicy(), new CasualPolicy(), new GreedyPolicy() });
            var b = MatchSimulator.Play(Config, 7, new IActionPolicy[] { new TacticalPolicy(), new CasualPolicy(), new GreedyPolicy() });
            Assert.AreEqual(a.FinalState, b.FinalState);
            Assert.AreEqual(a.MovementRolls, b.MovementRolls);
        }
    }
}

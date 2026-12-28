using NUnit.Framework;
using Game.Core.Simulation;

namespace Game.Core.Tests
{
    public class TileRulesTests : RulesTestBase
    {
        private GameState WithTile(GameState s, int space, TileType type, bool hidden = false)
        {
            var tiles = new int[Config.BoardLength + 1];
            if (s.HasTiles) for (int i = 0; i < tiles.Length; i++) tiles[i] = (int)s.TileAt(i);
            tiles[space] = (int)type + (hidden ? 10 : 0);
            return s.WithTiles(tiles);
        }

        private StepResult Move(GameState s, int die, int pawn)
        {
            return Act(Roll(s, die).State, ActionType.Move, pawn);
        }

        [Test]
        public void Boost_CarriesThePawnForward_AndCapturesWhereItLands()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 1, 0, 11);
            s = WithTile(s, 8, TileType.Boost);

            var r = Move(s, 3, 0);
            Assert.AreEqual(PawnState.OnRoute(11), r.State.GetPawn(0, 0));
            Assert.AreEqual(PawnStatus.Home, r.State.GetPawn(1, 0).Status);
            Assert.IsTrue(Has(r, GameEventType.PawnShifted));
        }

        [Test]
        public void Boost_DoesNothing_WhenAnOpposingTowerIsInTheWay()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 1, 0, 10);
            Place(s, 1, 1, 10);
            s = WithTile(s, 8, TileType.Boost);

            Assert.AreEqual(PawnState.OnRoute(8), Move(s, 3, 0).State.GetPawn(0, 0));
        }

        [Test]
        public void Trap_SendsThePawnBack()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            s = WithTile(s, 8, TileType.Trap);

            Assert.AreEqual(PawnState.OnRoute(5), Move(s, 3, 0).State.GetPawn(0, 0));
        }

        [Test]
        public void RollAgain_KeepsTheTurn_WithoutASix()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            s = WithTile(s, 8, TileType.RollAgain);

            var r = Move(s, 3, 0);
            Assert.AreEqual(0, r.State.ActivePlayer);
            Assert.AreEqual(TurnPhase.AwaitingRoll, r.State.Phase);
        }

        [Test]
        public void Shield_AbsorbsOneCapture_ThenIsGone()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 1, 0, 6);
            s = WithTile(s, 8, TileType.Shield);

            var shielded = Move(s, 3, 0).State;                 // player 0: 5 -> 8, picks up the shield
            Assert.IsTrue(shielded.GetPawn(0, 0).Shielded);

            var hit = Move(shielded, 2, 0);                      // player 1: 6 -> 8, hits the shield
            Assert.AreEqual(8, hit.State.GetPawn(1, 0).Space);
            Assert.AreEqual(PawnState.OnRoute(7), hit.State.GetPawn(0, 0), "Knocked back one space, shield gone.");
            Assert.IsTrue(Has(hit, GameEventType.ShieldBroken));
            Assert.IsFalse(Has(hit, GameEventType.PawnCaptured));
        }

        [Test]
        public void Shield_TravelsWithThePawn()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            s = WithTile(s, 8, TileType.Shield);
            var a = Move(s, 3, 0).State;
            var b = Roll(a, 2).State;                            // player 1 has nothing to move
            Assert.IsTrue(Move(b, 4, 0).State.GetPawn(0, 0).Shielded);
        }

        [Test]
        public void SafeGround_CannotBeLandedOn_ButCanBePassed()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 0, 1, 15);   // a second pawn, so the roll is not simply forfeited
            Place(s, 1, 0, 8);
            s = WithTile(s, 8, TileType.Safe);

            var three = Roll(s, 3).State;
            Assert.AreEqual(MoveBlock.LandsOnSafePawn, Block(three, 0));
            Assert.AreEqual(PawnState.OnRoute(9), Move(s, 4, 0).State.GetPawn(0, 0));
        }

        [Test]
        public void Swap_TradesPlacesWithTheNearestLoneOpponentAhead()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 1, 0, 12);
            Place(s, 1, 1, 12);   // a tower: skipped
            Place(s, 1, 2, 20);
            s = WithTile(s, 8, TileType.Swap);

            var r = Move(s, 3, 0);
            Assert.AreEqual(PawnState.OnRoute(20), r.State.GetPawn(0, 0));
            Assert.AreEqual(PawnState.OnRoute(8), r.State.GetPawn(1, 2));
            Assert.IsTrue(Has(r, GameEventType.PawnsSwapped));
        }

        [Test]
        public void Mystery_IsHiddenUntilLandedOn()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            s = WithTile(s, 8, TileType.Trap, hidden: true);
            Assert.AreEqual(TileType.Mystery, s.VisibleTileAt(8));

            var r = Move(s, 3, 0);
            Assert.IsTrue(Has(r, GameEventType.TileRevealed));
            Assert.AreEqual(TileType.Trap, r.State.VisibleTileAt(8));
            Assert.AreEqual(PawnState.OnRoute(5), r.State.GetPawn(0, 0));
        }

        [Test]
        public void Layout_IsRepeatable_KeepsClearOfTheEnds_AndSpacesTilesOut()
        {
            var a = TileLayout.Generate(Config, new SeededRandom(5), 6);
            var b = TileLayout.Generate(Config, new SeededRandom(5), 6);
            CollectionAssert.AreEqual(a, b);

            int count = 0;
            for (int space = 0; space < a.Length; space++)
            {
                if (a[space] == 0) continue;
                count++;
                Assert.That(space, Is.InRange(3, 21));
                Assert.AreNotEqual(7, space);
                Assert.AreEqual(0, a[space - 1]);
            }
            Assert.AreEqual(6, count);
        }

        [Test]
        public void TileMatches_PlayToTheEnd_AndRoundTripThroughTheCodec()
        {
            var seats = new IActionPolicy[] { new TacticalPolicy(), new GreedyPolicy(), new CasualPolicy(), new RandomPolicy() };
            for (ulong seed = 1; seed <= 40; seed++)
            {
                var r = MatchSimulator.Play(Config, seed, seats, 50000, 6);
                Assert.IsFalse(r.Stalled, "Stalled on seed " + seed);
                Assert.AreEqual(r.FinalState, GameStateCodec.Encode(GameStateCodec.Decode(r.FinalState)));
            }
        }

        [Test]
        public void NoTwoPlayersEverShareASpace_WithTiles()
        {
            var seats = new IActionPolicy[] { new RandomPolicy(), new RandomPolicy(), new RandomPolicy(), new RandomPolicy() };
            for (ulong seed = 100; seed < 130; seed++)
            {
                var final = GameStateCodec.Decode(MatchSimulator.Play(Config, seed, seats, 50000, 7).FinalState);
                for (int space = 1; space < Config.CheckpointSpace; space++)
                {
                    int owners = 0;
                    for (int p = 0; p < final.PlayerCount; p++) if (final.CountAt(p, space) > 0) owners++;
                    Assert.LessOrEqual(owners, 1);
                }
            }
        }
    }
}

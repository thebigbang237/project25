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
        public void Swap_PlayerMustChoose_AmongLonePawnsAheadOrBehind()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 1, 0, 3);    // behind: allowed
            Place(s, 1, 1, 12);
            Place(s, 1, 2, 12);   // a tower: not allowed
            Place(s, 1, 3, 20);   // ahead: allowed
            s = WithTile(s, 8, TileType.Swap);

            var landed = Move(s, 3, 0).State;
            Assert.AreEqual(TurnPhase.AwaitingSwapChoice, landed.Phase);
            Assert.AreEqual(0, landed.ActivePlayer);
            var options = Legal(landed);
            Assert.AreEqual(2, options.Count);
            Assert.IsTrue(options.TrueForAll(o => o.Type == ActionType.Swap && (o.To == 3 || o.To == 20)));
            Assert.IsFalse(RulesEngine.ApplyRoll(landed, Config, 4).Ok, "No rolling until the swap is chosen.");

            var swapped = RulesEngine.ApplyAction(landed, Config, options.Find(o => o.To == 3));
            Assert.IsTrue(swapped.Ok);
            Assert.AreEqual(PawnState.OnRoute(3), swapped.State.GetPawn(0, 0));
            Assert.AreEqual(PawnState.OnRoute(8), swapped.State.GetPawn(1, 0));
            Assert.AreEqual(1, swapped.State.ActivePlayer, "The turn then passes as usual.");
            Assert.IsTrue(Has(swapped, GameEventType.PawnsSwapped));
        }

        [Test]
        public void Swap_StaysPut_WhenNoLoneOpponentIsOnTheBoard()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            Place(s, 1, 1, 12);
            Place(s, 1, 2, 12);
            s = WithTile(s, 8, TileType.Swap);

            var r = Move(s, 3, 0);
            Assert.AreEqual(PawnState.OnRoute(8), r.State.GetPawn(0, 0));
            Assert.AreEqual(1, r.State.ActivePlayer);
        }

        [Test]
        public void Swap_AfterASix_StillGivesTheExtraRoll()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 2);
            Place(s, 1, 0, 20);
            s = WithTile(s, 8, TileType.Swap);

            var landed = Move(s, 6, 0).State;
            var swapped = RulesEngine.ApplyAction(landed, Config, Legal(landed)[0]).State;
            Assert.AreEqual(0, swapped.ActivePlayer);
            Assert.AreEqual(TurnPhase.AwaitingRoll, swapped.Phase);
        }

        [Test]
        public void ShieldKnockBack_LandsLikeAnyPawn_CapturingAndSettingOffTiles()
        {
            // Knocked back onto a lone enemy: that enemy goes home.
            var s = NewGame(3);
            s.SetPawn(0, 0, PawnState.OnRoute(8, true));
            Place(s, 1, 0, 6);
            Place(s, 2, 0, 7);
            s.ActivePlayer = 1;
            var hit = Move(s, 2, 0);
            Assert.AreEqual(PawnState.OnRoute(7), hit.State.GetPawn(0, 0));
            Assert.AreEqual(PawnStatus.Home, hit.State.GetPawn(2, 0).Status);

            // Knocked back onto a trap: the trap works on it.
            var t = NewGame(2);
            t.SetPawn(0, 0, PawnState.OnRoute(8, true));
            Place(t, 1, 0, 6);
            t.ActivePlayer = 1;
            t = WithTile(t, 7, TileType.Trap);
            Assert.AreEqual(PawnState.OnRoute(4), Move(t, 2, 0).State.GetPawn(0, 0));
        }

        [Test]
        public void ForcedLandingOnShieldTile_GivesTheShield_ButOffTurnPawnsGetNoRollOrSwap()
        {
            var s = NewGame(2);
            s.SetPawn(0, 0, PawnState.OnRoute(8, true));
            Place(s, 1, 0, 6);
            s.ActivePlayer = 1;
            var onShield = WithTile(s, 7, TileType.Shield);
            Assert.IsTrue(Move(onShield, 2, 0).State.GetPawn(0, 0).Shielded, "Lost one shield, landed on another.");

            var onRollAgain = WithTile(s, 7, TileType.RollAgain);
            var r = Move(onRollAgain, 2, 0);
            Assert.AreEqual(0, r.State.ActivePlayer, "Player 1's turn simply ends; player 0 got no free roll out of turn.");
            Assert.AreEqual(TurnPhase.AwaitingRoll, r.State.Phase);
            Assert.IsFalse(Has(r, GameEventType.ExtraRollGranted));
        }

        [Test]
        public void LostChallenge_KeepsTheShield_AndSetsOffTheTileItLandsOn()
        {
            var s = NewGame(2);
            s.SetPawn(0, 0, PawnState.OnRoute(22, true));
            s = WithTile(s, 20, TileType.Boost);

            var atCheckpoint = Move(s, 3, 0).State;            // 22 -> 25
            var cp = Roll(atCheckpoint, 5).State;               // checkpoint rolls 5
            var lost = Roll(cp, 2);                             // player rolls 2: back 5 to space 20, a Boost
            var pawn = lost.State.GetPawn(0, 0);
            Assert.AreEqual(23, pawn.Space);
            Assert.IsTrue(pawn.Shielded);
            Assert.IsTrue(Has(lost, GameEventType.PawnShifted));
        }

        [Test]
        public void BoostIntoTrap_EndsOnTheBoost_BecauseEachTileWorksOncePerMove()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 5);
            s = WithTile(s, 8, TileType.Boost);
            s = WithTile(s, 11, TileType.Trap);

            Assert.AreEqual(PawnState.OnRoute(8), Move(s, 3, 0).State.GetPawn(0, 0));
        }

        [Test]
        public void TrapNearTheStart_CanSendAPawnHome()
        {
            var s = NewGame(2);
            Place(s, 0, 0, 1);
            s = WithTile(s, 3, TileType.Trap);

            Assert.AreEqual(PawnStatus.Home, Move(s, 2, 0).State.GetPawn(0, 0).Status);
        }

        [Test]
        public void Layout_NeverPutsATrapOneBoostAfterABoost()
        {
            for (ulong seed = 1; seed <= 300; seed++)
            {
                var tiles = TileLayout.Generate(Config, new SeededRandom(seed), 7);
                for (int space = 1; space + 3 < tiles.Length; space++)
                {
                    Assert.IsFalse(tiles[space] % 10 == (int)TileType.Boost && tiles[space + 3] % 10 == (int)TileType.Trap, "seed " + seed);
                }
            }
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

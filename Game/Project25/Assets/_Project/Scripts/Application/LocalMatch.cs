using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Simulation;

namespace Game.App
{
    public enum SeatKind
    {
        Human = 0,
        Bot = 1,
    }

    /// <summary>
    /// A match played on one device: humans pass the phone, bots fill the other seats.
    /// Owns the dice and the current state; all rule decisions are delegated to <see cref="RulesEngine"/>.
    /// An online match will expose the same surface but receive its steps from the server.
    /// </summary>
    public sealed class LocalMatch
    {
        private readonly IRandomSource _dice;
        private readonly IActionPolicy _botPolicy = new GreedyPolicy();
        private readonly SeatKind[] _seats;

        public RulesetConfig Config { get; private set; }
        public GameState State { get; private set; }

        /// <summary>How often each face came up for movement rolls, index 1..DieSides. Shown to players for transparency.</summary>
        public int[] MovementRollCounts { get; private set; }
        public int TotalMovementRolls { get; private set; }

        public LocalMatch(RulesetConfig config, SeatKind[] seats, ulong seed)
            : this(config, seats, new SeededRandom(seed))
        {
        }

        public LocalMatch(RulesetConfig config, SeatKind[] seats, IRandomSource dice, GameState initialState = null)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (seats == null) throw new ArgumentNullException("seats");
            if (dice == null) throw new ArgumentNullException("dice");
            Config = config;
            _seats = (SeatKind[])seats.Clone();
            _dice = dice;
            State = initialState ?? GameState.CreateNew(config, seats.Length);
            if (State.PlayerCount != seats.Length) throw new ArgumentException("Seat count does not match the state.", "seats");
            MovementRollCounts = new int[config.DieSides + 1];
        }

        public int PlayerCount { get { return _seats.Length; } }

        public bool IsHuman(int player)
        {
            return _seats[player] == SeatKind.Human;
        }

        /// <summary>Rolls for whoever the current phase expects (player or checkpoint) and applies the result.</summary>
        public StepResult Roll()
        {
            bool movement = State.Phase == TurnPhase.AwaitingRoll;
            int die = _dice.RollDie(Config.DieSides);
            var result = RulesEngine.ApplyRoll(State, Config, die);
            if (result.Ok)
            {
                if (movement)
                {
                    MovementRollCounts[die]++;
                    TotalMovementRolls++;
                }
                State = result.State;
            }
            return result;
        }

        public List<GameAction> LegalActions()
        {
            return LegalActionGenerator.Generate(State, Config);
        }

        public MoveBlock WhyBlocked(int pawn)
        {
            GameAction ignored;
            return LegalActionGenerator.Check(State, Config, State.ActivePlayer, pawn, State.CurrentRoll, out ignored);
        }

        public GameAction BotChoice(List<GameAction> legal)
        {
            return _botPolicy.Choose(State, Config, legal, _dice);
        }

        public StepResult Act(GameAction action)
        {
            var result = RulesEngine.ApplyAction(State, Config, action);
            if (result.Ok) State = result.State;
            return result;
        }
    }
}

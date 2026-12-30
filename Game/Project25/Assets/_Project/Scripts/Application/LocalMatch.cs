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
    /// <summary>How well the computer players choose their moves. They never get better dice.</summary>
    public enum BotLevel
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }

    public sealed class LocalMatch
    {
        private readonly IRandomSource _dice;
        private readonly IActionPolicy _botPolicy;
        // Separate from the dice so that a bot's own coin flips never change what anyone rolls.
        private readonly IRandomSource _botRandom = new SeededRandom(0x51ED5EEDUL);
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

        public LocalMatch(RulesetConfig config, SeatKind[] seats, IRandomSource dice, GameState initialState = null, BotLevel botLevel = BotLevel.Normal)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (seats == null) throw new ArgumentNullException("seats");
            if (dice == null) throw new ArgumentNullException("dice");
            Config = config;
            _seats = (SeatKind[])seats.Clone();
            _dice = dice;
            BotLevel = botLevel;
            _botPolicy = PolicyFor(botLevel);
            State = initialState ?? GameState.CreateNew(config, seats.Length);
            if (State.PlayerCount != seats.Length) throw new ArgumentException("Seat count does not match the state.", "seats");
            MovementRollCounts = new int[config.DieSides + 1];
        }

        public BotLevel BotLevel { get; private set; }

        /// <summary>True when the last movement roll used the better odds given to a stuck player.</summary>
        public bool LastRollBoosted { get; private set; }

        public static IActionPolicy PolicyFor(BotLevel level)
        {
            switch (level)
            {
                case BotLevel.Easy: return new CasualPolicy();
                case BotLevel.Hard: return new TacticalPolicy();
                default: return new GreedyPolicy();
            }
        }

        /// <summary>Online play: replaces the state with the one the server sent. The server is the authority.</summary>
        public void Adopt(GameState state)
        {
            if (state == null) throw new ArgumentNullException("state");
            State = state;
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
            LastRollBoosted = movement && DiceModel.BoostPercent(State, Config) > 0;
            int die = DiceModel.Roll(State, Config, _dice);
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
            return _botPolicy.Choose(State, Config, legal, _botRandom);
        }

        public StepResult Act(GameAction action)
        {
            var result = RulesEngine.ApplyAction(State, Config, action);
            if (result.Ok) State = result.State;
            return result;
        }
    }
}

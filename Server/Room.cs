using System.Text.Json;
using Game.App;
using Game.Core;
using Game.Core.Simulation;

namespace Game.Server;

public enum SeatType { Empty, Human, Bot }

public sealed class Seat
{
    public SeatType Type = SeatType.Empty;
    public Player Player;          // set for humans, also while they are disconnected
    public int MissedTurns;        // consecutive turns the server had to play for them
    public bool TakenOver;         // a human seat that the server now plays for good
}

public sealed class RoomOptions
{
    public int Players = 2;        // 2..4
    public int Pawns = 4;          // 2 or 4
    public int Mode = 0;           // 0 first home wins, 1 play for every place, 2 knockout
    public bool Tiles = false;
    public int BotLevel = 1;       // 0 easy, 1 normal, 2 hard
    public const int TilesPerBoard = 5;

    public string Validate()
    {
        if (Players < 2 || Players > 4) return "Players must be 2 to 4.";
        if (Pawns != 2 && Pawns != 4) return "Pawns must be 2 or 4.";
        if (Mode < 0 || Mode > 2) return "Unknown mode.";
        if (BotLevel < 0 || BotLevel > 2) return "Unknown bot level.";
        return null;
    }
}

/// <summary>
/// One table: its seats, the authoritative match state and the turn clock. Every public method takes the
/// room lock, so a room is always changed by one caller at a time. Nothing here trusts the client: an
/// intent is checked against the rules engine, and only the server draws dice.
/// </summary>
public sealed class Room
{
    private readonly object _gate = new object();
    private readonly ServerSettings _settings;
    private readonly IRandomSource _dice;
    private readonly IRandomSource _botRandom;
    private readonly IActionPolicy _botPolicy;
    private readonly IActionPolicy _stepInPolicy = new GreedyPolicy(); // plays for a human who ran out of time
    private RulesetConfig _config;
    private KnockoutSeries _series;
    private DateTime _deadline;
    private int _seq;

    public string Code { get; }
    public RoomOptions Options { get; }
    public Seat[] Seats { get; }
    public Player Host { get; private set; }
    public GameState State { get; private set; }
    public bool Started { get { return State != null; } }
    public bool Closed { get; private set; }
    public DateTime LastActivity { get; private set; } = DateTime.UtcNow;
    public int Champion { get; private set; } = -1;

    public Room(string code, RoomOptions options, Player host, ServerSettings settings, ulong seed)
    {
        Code = code;
        Options = options;
        _settings = settings;
        Host = host;
        Seats = new Seat[options.Players];
        for (int i = 0; i < Seats.Length; i++) Seats[i] = new Seat();
        _dice = new SeededRandom(seed);
        _botRandom = new SeededRandom(seed ^ 0x9E3779B97F4A7C15UL);
        _botPolicy = LocalMatch.PolicyFor((BotLevel)options.BotLevel);
    }

    // ------------------------------------------------------------------ lobby

    public string Join(Player player)
    {
        lock (_gate)
        {
            if (Closed) return "That room is closed.";
            int mine = SeatOf(player);
            if (mine >= 0)
            {
                // Coming back after a lost connection: the seat was kept.
                Touch();
                SendRoom();
                if (Started) player.Send(StateMessage(null));
                return null;
            }
            if (Started) return "That match has already started.";
            for (int i = 0; i < Seats.Length; i++)
            {
                if (Seats[i].Type != SeatType.Empty) continue;
                Seats[i].Type = SeatType.Human;
                Seats[i].Player = player;
                player.Room = this;
                Touch();
                SendRoom();
                return null;
            }
            return "That room is full.";
        }
    }

    public string Start(Player player, bool fillWithBots)
    {
        lock (_gate)
        {
            if (Started) return "The match has already started.";
            if (player != Host) return "Only the player who made the room can start it.";
            int humans = 0;
            foreach (var seat in Seats)
            {
                if (seat.Type == SeatType.Human) humans++;
                else if (fillWithBots) seat.Type = SeatType.Bot;
            }
            if (!fillWithBots && humans < Seats.Length) return "Waiting for more players.";

            _series = Options.Mode == 2 && Seats.Length > 2 ? new KnockoutSeries(Seats.Length) : null;
            BeginRound();
            return null;
        }
    }

    private void BeginRound()
    {
        _config = RulesetConfig.ClassicV1();
        _config.PawnsPerPlayer = Options.Pawns;
        _config.PlayToLastPlace = Options.Mode != 0;
        var state = _series != null ? _series.NewRoundState(_config) : GameState.CreateNew(_config, Seats.Length);
        if (Options.Tiles) state = state.WithTiles(TileLayout.Generate(_config, _dice, RoomOptions.TilesPerBoard));
        State = state;
        foreach (var seat in Seats) seat.MissedTurns = 0;
        ArmClock();
        SendRoom();
        Broadcast(StateMessage(null));
    }

    public void Leave(Player player)
    {
        lock (_gate)
        {
            int seat = SeatOf(player);
            if (seat < 0) return;
            player.Room = null;
            if (!Started)
            {
                Seats[seat] = new Seat();
                if (player == Host) Host = FirstHuman();
                if (Host == null) Closed = true;
            }
            else
            {
                // Mid-match: the seat stays on the board and the server plays it.
                Seats[seat].TakenOver = true;
                Seats[seat].Player = null;
                if (player == Host) Host = FirstHuman(); // the room carries on without the player who made it
                if (FirstHuman() == null) Closed = true;
            }
            SendRoom();
        }
    }

    // ------------------------------------------------------------------ play

    public string Roll(Player player)
    {
        lock (_gate)
        {
            string problem = CheckTurn(player);
            if (problem != null) return problem;
            if (State.Phase == TurnPhase.AwaitingAction) return "Choose a pawn first.";
            if (State.Phase == TurnPhase.AwaitingSwapChoice) return "Choose the pawn to swap with.";
            // The checkpoint's own die is rolled by the server, never by a player.
            if (State.Phase == TurnPhase.AwaitingCheckpointRoll) return "The checkpoint is rolling.";
            Seats[State.ActivePlayer].MissedTurns = 0;
            ApplyRoll();
            return null;
        }
    }

    /// <summary>Moves a pawn, or on a Swap tile picks the space of the pawn to trade places with (<paramref name="to"/>).</summary>
    public string Act(Player player, int pawn, int to = -1)
    {
        lock (_gate)
        {
            string problem = CheckTurn(player);
            if (problem != null) return problem;
            bool swap = State.Phase == TurnPhase.AwaitingSwapChoice;
            if (State.Phase != TurnPhase.AwaitingAction && !swap) return "Roll first.";
            foreach (var action in LegalActionGenerator.Generate(State, _config))
            {
                if (swap ? action.To != to : action.Pawn != pawn) continue;
                Seats[State.ActivePlayer].MissedTurns = 0;
                Apply(RulesEngine.ApplyAction(State, _config, action));
                return null;
            }
            return "That pawn cannot move with this roll.";
        }
    }

    public string Chat(Player player, int phrase)
    {
        lock (_gate)
        {
            int seat = SeatOf(player);
            if (seat < 0) return "You are not in this room.";
            if (phrase < 0 || phrase >= _settings.QuickChatPhrases) return "Unknown phrase.";
            if ((DateTime.UtcNow - player.LastChat).TotalSeconds < _settings.ChatCooldownSeconds) return "Slow down.";
            player.LastChat = DateTime.UtcNow;
            Broadcast(new { t = "chat", seat, phrase });
            return null;
        }
    }

    /// <summary>Starts the next knockout round. Only the host, only between rounds.</summary>
    public string NextRound(Player player)
    {
        lock (_gate)
        {
            if (_series == null || _series.IsOver) return "There is no next round.";
            if (State == null || State.Phase != TurnPhase.Finished) return "The round is not over.";
            if (player != Host) return "Only the player who made the room can continue.";
            BeginRound();
            return null;
        }
    }

    /// <summary>
    /// A player whose seat the server has been playing (after missed turns) asks for it back. They get a
    /// full turn clock if it is their turn right now.
    /// </summary>
    public string TakeBack(Player player)
    {
        lock (_gate)
        {
            int seat = SeatOf(player);
            if (seat < 0) return "You are not in this room.";
            if (!Seats[seat].TakenOver && Seats[seat].MissedTurns == 0) return null;
            Seats[seat].TakenOver = false;
            Seats[seat].MissedTurns = 0;
            if (Started && State.Phase != TurnPhase.Finished && State.ActivePlayer == seat) ArmClock();
            SendRoom();
            Touch();
            return null;
        }
    }

    private DateTime? _hostGoneSince;

    /// <summary>Called a few times a second: plays bot seats, and human seats whose time ran out.</summary>
    public void Tick(DateTime now)
    {
        lock (_gate)
        {
            // In the waiting room, a host whose phone has been gone for a while hands the Start button on.
            if (!Started && !Closed && Host != null)
            {
                if (Host.Connected) _hostGoneSince = null;
                else
                {
                    _hostGoneSince ??= now;
                    if ((now - _hostGoneSince.Value).TotalSeconds > _settings.HostAwaySeconds)
                    {
                        Player next = null;
                        foreach (var s in Seats) if (s.Type == SeatType.Human && s.Player != null && s.Player.Connected) { next = s.Player; break; }
                        if (next != null) { Host = next; _hostGoneSince = null; SendRoom(); }
                    }
                }
            }

            if (!Started || Closed || State.Phase == TurnPhase.Finished) return;
            int seatIndex = State.ActivePlayer;
            var seat = Seats[seatIndex];
            bool serverPlays = seat.Type == SeatType.Bot || seat.TakenOver || State.Phase == TurnPhase.AwaitingCheckpointRoll;

            if (serverPlays)
            {
                if (now < _deadline) return; // a short pause so players can follow what a bot does
            }
            else
            {
                if (now < _deadline) return;
                seat.MissedTurns++;
                if (seat.MissedTurns >= _settings.MissedTurnsBeforeTakeover)
                {
                    seat.TakenOver = true;
                    SendRoom();
                }
            }

            if (State.Phase == TurnPhase.AwaitingAction || State.Phase == TurnPhase.AwaitingSwapChoice)
            {
                var legal = LegalActionGenerator.Generate(State, _config);
                var policy = seat.Type == SeatType.Bot ? _botPolicy : _stepInPolicy;
                Apply(RulesEngine.ApplyAction(State, _config, policy.Choose(State, _config, legal, _botRandom)));
            }
            else
            {
                ApplyRoll();
            }
        }
    }

    private void ApplyRoll()
    {
        Apply(RulesEngine.ApplyRoll(State, _config, DiceModel.Roll(State, _config, _dice)));
    }

    private void Apply(StepResult step)
    {
        if (!step.Ok) throw new InvalidOperationException("Server produced a rejected step: " + step.Error);
        State = step.State;
        _seq++;
        Touch();

        object roundOver = null;
        if (State.Phase == TurnPhase.Finished)
        {
            if (_series != null)
            {
                int eliminated = _series.Record(State);
                if (_series.IsOver) Champion = _series.Champion;
                roundOver = new { eliminated, champion = Champion, round = _series.Round, rounds = _series.TotalRounds };
            }
            else
            {
                Champion = State.Winner;
            }
        }
        else
        {
            ArmClock();
        }

        var events = new object[step.Events.Count];
        for (int i = 0; i < events.Length; i++)
        {
            var e = step.Events[i];
            events[i] = new { type = e.Type.ToString(), player = e.Player, pawn = e.Pawn, from = e.From, to = e.To, value = e.Value };
        }
        Broadcast(StateMessage(events, roundOver));
    }

    private void ArmClock()
    {
        var seat = Seats[State.ActivePlayer];
        bool serverPlays = seat.Type == SeatType.Bot || seat.TakenOver || State.Phase == TurnPhase.AwaitingCheckpointRoll;
        double seconds = serverPlays ? _settings.BotDelaySeconds : _settings.TurnSeconds;
        _deadline = DateTime.UtcNow.AddSeconds(seconds);
    }

    private string CheckTurn(Player player)
    {
        if (!Started) return "The match has not started.";
        if (State.Phase == TurnPhase.Finished) return "The match is over.";
        int seat = SeatOf(player);
        if (seat < 0) return "You are not in this room.";
        if (seat != State.ActivePlayer) return "It is not your turn.";
        if (Seats[seat].TakenOver)
        {
            // A player who comes back takes their seat over again.
            Seats[seat].TakenOver = false;
            Seats[seat].MissedTurns = 0;
            SendRoom();
        }
        return null;
    }

    // ------------------------------------------------------------------ messages

    private object StateMessage(object[] events, object roundOver = null)
    {
        var legal = new List<object>();
        if (State.Phase == TurnPhase.AwaitingAction || State.Phase == TurnPhase.AwaitingSwapChoice)
        {
            foreach (var a in LegalActionGenerator.Generate(State, _config))
            {
                legal.Add(new { pawn = a.Pawn, type = a.Type.ToString(), from = a.From, to = a.To });
            }
        }
        return new
        {
            t = "state",
            seq = _seq,
            // Face-down tiles are masked before the state leaves the server.
            state = GameStateCodec.Encode(State.ForPlayers()),
            events = events ?? Array.Empty<object>(),
            legal,
            turn = State.ActivePlayer,
            phase = State.Phase.ToString(),
            secondsLeft = Math.Max(0, (int)Math.Ceiling((_deadline - DateTime.UtcNow).TotalSeconds)),
            roundOver,
        };
    }

    private void SendRoom()
    {
        var seats = new object[Seats.Length];
        for (int i = 0; i < Seats.Length; i++)
        {
            var s = Seats[i];
            seats[i] = new
            {
                type = s.Type.ToString(),
                name = s.Type == SeatType.Human && s.Player != null ? s.Player.Name : null,
                connected = s.Player != null && s.Player.Connected,
                takenOver = s.TakenOver,
            };
        }
        foreach (var seat in Seats)
        {
            if (seat.Player == null) continue;
            seat.Player.Send(new
            {
                t = "room",
                code = Code,
                you = SeatOf(seat.Player),
                host = Host != null ? SeatOf(Host) : -1,
                started = Started,
                options = new { Options.Players, Options.Pawns, Options.Mode, Options.Tiles, Options.BotLevel },
                seats,
            });
        }
    }

    public void NotifyConnectionChanged()
    {
        lock (_gate) { SendRoom(); }
    }

    private void Broadcast(object message)
    {
        string json = JsonSerializer.Serialize(message, Json.Options);
        foreach (var seat in Seats) seat.Player?.SendRaw(json);
    }

    private int SeatOf(Player player)
    {
        for (int i = 0; i < Seats.Length; i++) if (Seats[i].Player == player) return i;
        return -1;
    }

    private Player FirstHuman()
    {
        foreach (var seat in Seats) if (seat.Type == SeatType.Human && seat.Player != null) return seat.Player;
        return null;
    }

    private void Touch() { LastActivity = DateTime.UtcNow; }
}

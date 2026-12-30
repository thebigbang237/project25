using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Game.Core;

namespace Game.Server;

/// <summary>
/// "dotnet run -- selftest": plays real matches against a real server on this machine and checks the
/// results. Exit code 0 means every check passed. Run it before every deployment.
/// </summary>
public static class SelfTest
{
    private static int _failed;

    public static async Task<int> RunAsync()
    {
        string dir = Path.Combine(Path.GetTempPath(), "p25-selftest-" + Guid.NewGuid().ToString("N"));
        var settings = new ServerSettings { TurnSeconds = 0, BotDelaySeconds = 0, DataDir = dir };

        RoomsPlayThemselves(settings);

        settings = new ServerSettings { TurnSeconds = 30, BotDelaySeconds = 0.01, DataDir = dir, MaxMessagesPerSecond = 1000000 };
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:5099");
        var lobby = new Lobby(settings);
        var app = builder.Build();
        ServerHost.Configure(app, lobby);
        await app.StartAsync();
        try
        {
            await TwoPlayersOverTheNetwork(lobby);
            await CheatingIsRefused();
            await ReconnectKeepsTheSeat();
            settings.TurnSeconds = 0.15;
            await SilentPlayerIsPlayedFor();
            await ComingBackRestoresControl();
            settings.TurnSeconds = 30;
            await KnockoutWithBotsOverTheNetwork();
            AccountsSurviveARestart(settings);
        }
        finally
        {
            await app.StopAsync();
            try { Directory.Delete(dir, true); } catch (Exception) { }
        }

        Console.WriteLine(_failed == 0 ? "SELFTEST PASSED" : "SELFTEST FAILED: " + _failed + " check(s)");
        return _failed == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ checks

    private static void RoomsPlayThemselves(ServerSettings settings)
    {
        int matches = 0, rounds = 0;
        for (int mode = 0; mode <= 2; mode++)
        {
            foreach (bool tiles in new[] { false, true })
            {
                for (int i = 0; i < 40; i++)
                {
                    var host = new Player { Id = "h", Token = "t", Name = "Host" };
                    var options = new RoomOptions { Players = 2 + i % 3, Pawns = i % 2 == 0 ? 2 : 4, Mode = mode, Tiles = tiles, BotLevel = i % 3 };
                    var room = new Room("TEST", options, host, settings, (ulong)(1000 + i + mode * 100));
                    room.Join(host);
                    room.Start(host, true);
                    var clock = DateTime.UtcNow.AddHours(1);
                    int guard = 0;
                    while (room.Champion < 0 && guard++ < 400000)
                    {
                        if (room.State.Phase == TurnPhase.Finished) { room.NextRound(host); rounds++; }
                        else room.Tick(clock);
                    }
                    Check(room.Champion >= 0, "room finished (mode " + mode + ", tiles " + tiles + ", #" + i + ")");
                    string text = GameStateCodec.Encode(room.State);
                    Check(GameStateCodec.Encode(GameStateCodec.Decode(text)) == text, "final state round-trips");
                    matches++;
                }
            }
        }
        Console.WriteLine("  " + matches + " server-run matches finished (" + rounds + " extra knockout rounds)");
    }

    private static async Task TwoPlayersOverTheNetwork(Lobby lobby)
    {
        await using var a = await Client.Connect("Awa");
        await using var b = await Client.Connect("Bob");
        a.Send(new { t = "create", players = 2, pawns = 2, mode = 0, tiles = true });
        string code = (await a.Wait("room")).GetProperty("code").GetString();
        Check(code.Length == 5, "room code issued");
        b.Send(new { t = "join", code });
        await b.Wait("room");
        a.Send(new { t = "start", bots = false });

        var playA = a.PlayToEnd();
        var playB = b.PlayToEnd();
        await Task.WhenAll(playA, playB);
        Check(playA.Result == playB.Result, "both phones end on the same state");
        var final = GameStateCodec.Decode(playA.Result);
        Check(final.Phase == TurnPhase.Finished && final.Winner >= 0, "match has a winner");
        Console.WriteLine("  two players finished a match over WebSocket (" + a.StatesSeen + " updates)");
    }

    private static async Task CheatingIsRefused()
    {
        await using var a = await Client.Connect("Awa");
        await using var b = await Client.Connect("Bob");
        a.Send(new { t = "create", players = 2, pawns = 4 });
        string code = (await a.Wait("room")).GetProperty("code").GetString();
        b.Send(new { t = "join", code });
        await b.Wait("room");

        b.Send(new { t = "start" });
        Check((await b.Wait("error")).GetProperty("message").GetString().Contains("Only the player"), "a guest cannot start the room");

        a.Send(new { t = "start", bots = false });
        await a.Wait("state");
        await b.Wait("state");

        b.Send(new { t = "roll" });
        Check((await b.Wait("error")).GetProperty("message").GetString().Contains("not your turn"), "rolling out of turn is refused");
        a.Send(new { t = "act", pawn = 0 });
        Check((await a.Wait("error")).GetProperty("message").GetString().Contains("Roll first"), "moving before rolling is refused");
        a.Send(new { t = "act", pawn = 99 });
        await a.Wait("error");
        a.Send(new { t = "nonsense" });
        Check((await a.Wait("error")).GetProperty("message").GetString().Contains("Unknown"), "unknown messages are refused");
        Console.WriteLine("  out-of-turn and malformed requests are refused");
    }

    private static async Task ReconnectKeepsTheSeat()
    {
        var a = await Client.Connect("Awa");
        await using var b = await Client.Connect("Bob");
        a.Send(new { t = "create", players = 2, pawns = 2 });
        string code = (await a.Wait("room")).GetProperty("code").GetString();
        b.Send(new { t = "join", code });
        await b.Wait("room");
        a.Send(new { t = "start", bots = false });
        await a.Wait("state");
        string token = a.Token;
        await a.DisposeAsync(); // the connection drops mid-match

        await using var again = await Client.Connect("Awa", token);
        var room = await again.Wait("room");
        Check(room.GetProperty("code").GetString() == code && room.GetProperty("you").GetInt32() == 0, "the returning player gets the same seat");
        again.Answer(await again.Wait("state")); // the state sent on return says it is their turn

        var playA = again.PlayToEnd();
        var playB = b.PlayToEnd();
        await Task.WhenAll(playA, playB);
        Check(playA.Result == playB.Result, "match completes after a reconnect");
        Console.WriteLine("  a dropped player reconnected with their token and finished the match");
    }

    private static async Task ComingBackRestoresControl()
    {
        await using var a = await Client.Connect("Awa");
        await using var b = await Client.Connect("Back");
        a.Send(new { t = "create", players = 2, pawns = 4 });
        string code = (await a.Wait("room")).GetProperty("code").GetString();
        b.Send(new { t = "join", code });
        await b.Wait("room");
        a.Send(new { t = "start", bots = false });

        // Nobody answers, so seat 1 is taken over; then its player asks for it back.
        async Task<bool> Until(Client c, Func<JsonElement, bool> test, int seconds)
        {
            var limit = DateTime.UtcNow.AddSeconds(seconds);
            while (DateTime.UtcNow < limit)
            {
                var m = await c.Next();
                if (m.GetProperty("t").GetString() == "room" && test(m)) return true;
            }
            return false;
        }
        bool Taken(JsonElement room, int seat) => room.GetProperty("seats")[seat].GetProperty("takenOver").GetBoolean();

        Check(await Until(b, m => Taken(m, 1), 60), "the silent seat is taken over");
        b.Send(new { t = "back" });
        Check(await Until(b, m => !Taken(m, 1), 10), "asking for the seat back returns it");

        a.Send(new { t = "leave" });
        Check(await Until(b, m => m.GetProperty("host").GetInt32() == 1, 10), "the room carries on under a new host when its maker leaves");
        Console.WriteLine("  a player took their seat back, and the room survived its maker leaving");
    }

    private static async Task SilentPlayerIsPlayedFor()
    {
        await using var a = await Client.Connect("Awa");
        await using var b = await Client.Connect("Sleepy");
        a.Send(new { t = "create", players = 2, pawns = 2 });
        string code = (await a.Wait("room")).GetProperty("code").GetString();
        b.Send(new { t = "join", code });
        await b.Wait("room");
        a.Send(new { t = "start", bots = false });

        // Neither phone ever answers: the server must still bring the match to an end.
        string final = null;
        bool takenOver = false;
        var limit = DateTime.UtcNow.AddSeconds(120);
        while (final == null && DateTime.UtcNow < limit)
        {
            var m = await a.Next();
            string type = m.GetProperty("t").GetString();
            if (type == "room")
            {
                foreach (var seat in m.GetProperty("seats").EnumerateArray()) takenOver |= seat.GetProperty("takenOver").GetBoolean();
            }
            if (type == "state" && m.GetProperty("phase").GetString() == "Finished") final = m.GetProperty("state").GetString();
        }
        Check(final != null, "a match with silent players still ends");
        Check(takenOver, "a seat that misses three turns is taken over");
        Console.WriteLine("  silent players were played for by the server");
    }

    private static async Task KnockoutWithBotsOverTheNetwork()
    {
        await using var a = await Client.Connect("Awa");
        a.Send(new { t = "create", players = 4, pawns = 2, mode = 2, tiles = true, botLevel = 2 });
        await a.Wait("room");
        a.Send(new { t = "start" });

        int champion = -1, roundsSeen = 0;
        var limit = DateTime.UtcNow.AddSeconds(120);
        while (champion < 0 && DateTime.UtcNow < limit)
        {
            var m = await a.Next();
            if (m.GetProperty("t").GetString() != "state") continue;
            if (m.TryGetProperty("roundOver", out var over))
            {
                roundsSeen++;
                champion = over.GetProperty("champion").GetInt32();
                if (champion < 0) a.Send(new { t = "next" });
                continue;
            }
            a.Answer(m);
        }
        Check(champion >= 0 && roundsSeen == 3, "a four-seat knockout runs three rounds to a champion (saw " + roundsSeen + ")");
        Console.WriteLine("  one player and three bots finished a knockout series");
    }

    private static void AccountsSurviveARestart(ServerSettings settings)
    {
        var first = new Lobby(settings);
        var player = first.SignIn(null, "  Zoé <b>!  ");
        var second = new Lobby(settings);
        var same = second.SignIn(player.Token, null);
        Check(same.Id == player.Id && same.Name == player.Name, "an account is still there after a restart");
        Check(!player.Name.Contains("<"), "names are cleaned");
        Console.WriteLine("  accounts survive a restart");
    }

    private static void Check(bool ok, string what)
    {
        if (ok) return;
        _failed++;
        Console.WriteLine("  FAILED: " + what);
    }

    // ------------------------------------------------------------------ a minimal phone

    private sealed class Client : IAsyncDisposable
    {
        private readonly ClientWebSocket _socket = new ClientWebSocket();
        private readonly Channel<JsonElement> _inbox = Channel.CreateUnbounded<JsonElement>();
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        public string Token;
        public int Seat = -1;
        public int StatesSeen;

        public static async Task<Client> Connect(string name, string token = null)
        {
            var c = new Client();
            await c._socket.ConnectAsync(new Uri("ws://127.0.0.1:5099/ws"), CancellationToken.None);
            _ = c.ReadLoop();
            c.Send(new { t = "hello", name, token });
            c.Token = (await c.Wait("welcome")).GetProperty("token").GetString();
            return c;
        }

        public void Send(object message)
        {
            var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message, Json.Options));
            _socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None).GetAwaiter().GetResult();
        }

        public async Task<JsonElement> Next()
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var m = await _inbox.Reader.ReadAsync(limit.Token);
            if (m.GetProperty("t").GetString() == "room") Seat = m.GetProperty("you").GetInt32();
            if (m.GetProperty("t").GetString() == "state") StatesSeen++;
            return m;
        }

        public async Task<JsonElement> Wait(string type)
        {
            while (true)
            {
                var m = await Next();
                if (m.GetProperty("t").GetString() == type) return m;
            }
        }

        /// <summary>Plays like the simplest possible phone: roll when asked, move the first legal pawn.</summary>
        public void Answer(JsonElement state)
        {
            if (state.GetProperty("turn").GetInt32() != Seat) return;
            string phase = state.GetProperty("phase").GetString();
            if (phase == "AwaitingRoll" || phase == "AwaitingDuelRoll") Send(new { t = "roll" });
            else if (phase == "AwaitingSwapChoice") Send(new { t = "act", pawn = state.GetProperty("legal")[0].GetProperty("pawn").GetInt32(), to = state.GetProperty("legal")[0].GetProperty("to").GetInt32() });
            else if (phase == "AwaitingAction") Send(new { t = "act", pawn = state.GetProperty("legal")[0].GetProperty("pawn").GetInt32() });
        }

        public async Task<string> PlayToEnd()
        {
            while (true)
            {
                var m = await Next();
                if (m.GetProperty("t").GetString() != "state") continue;
                if (m.GetProperty("phase").GetString() == "Finished") return m.GetProperty("state").GetString();
                Answer(m);
            }
        }

        private async Task ReadLoop()
        {
            var buffer = new byte[16384];
            try
            {
                while (_socket.State == WebSocketState.Open)
                {
                    int length = 0;
                    WebSocketReceiveResult part;
                    do
                    {
                        part = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer, length, buffer.Length - length), _stop.Token);
                        length += part.Count;
                    } while (!part.EndOfMessage);
                    if (part.MessageType == WebSocketMessageType.Close) break;
                    using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(buffer, 0, length));
                    _inbox.Writer.TryWrite(doc.RootElement.Clone());
                }
            }
            catch (Exception) { }
            _inbox.Writer.TryComplete();
        }

        public async ValueTask DisposeAsync()
        {
            _stop.Cancel();
            try { _socket.Abort(); } catch (Exception) { }
            _socket.Dispose();
            await Task.Delay(50);
        }
    }
}

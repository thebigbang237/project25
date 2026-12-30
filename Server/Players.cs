using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Game.Server;

public static class Json
{
    public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };
}

/// <summary>Everything that can be tuned without touching code. Each value can be set by an environment variable.</summary>
public sealed class ServerSettings
{
    public double TurnSeconds = 20;
    public double BotDelaySeconds = 1.2;
    public int MissedTurnsBeforeTakeover = 3;
    public double HostAwaySeconds = 30; // waiting room: how long a disconnected host keeps the Start button
    public int QuickChatPhrases = 16; // 8 phrases, then 8 emoji
    public double ChatCooldownSeconds = 1.5;
    public double EmptyRoomMinutes = 10;
    public int MaxMessagesPerSecond = 30;
    public string DataDir = "data";

    public static ServerSettings FromEnvironment()
    {
        var s = new ServerSettings();
        s.TurnSeconds = Number("P25_TURN_SECONDS", s.TurnSeconds);
        s.BotDelaySeconds = Number("P25_BOT_DELAY_SECONDS", s.BotDelaySeconds);
        s.MissedTurnsBeforeTakeover = (int)Number("P25_MISSED_TURNS", s.MissedTurnsBeforeTakeover);
        s.EmptyRoomMinutes = Number("P25_EMPTY_ROOM_MINUTES", s.EmptyRoomMinutes);
        s.DataDir = Environment.GetEnvironmentVariable("P25_DATA_DIR") ?? s.DataDir;
        return s;
    }

    private static double Number(string name, double fallback)
    {
        double value;
        return double.TryParse(Environment.GetEnvironmentVariable(name), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out value) ? value : fallback;
    }
}

/// <summary>A guest account. The token is the player's only credential; it is stored on their phone.</summary>
public sealed class Player
{
    public string Id;
    public string Token;
    public string Name;
    public Room Room;
    public DateTime LastChat;
    public Connection Connection;
    public bool Connected { get { return Connection != null; } }

    public void Send(object message) { SendRaw(JsonSerializer.Serialize(message, Json.Options)); }
    public void SendRaw(string json) { Connection?.Enqueue(json); }
}

/// <summary>One open socket. Messages are queued and written by a single loop, so sends never overlap.</summary>
public sealed class Connection
{
    private readonly WebSocket _socket;
    private readonly System.Threading.Channels.Channel<string> _outbox =
        System.Threading.Channels.Channel.CreateBounded<string>(256);

    public Connection(WebSocket socket) { _socket = socket; }

    public void Enqueue(string json)
    {
        // A client too slow to read 256 messages is dropped rather than allowed to hold memory.
        if (!_outbox.Writer.TryWrite(json)) _outbox.Writer.TryComplete();
    }

    public async Task PumpAsync(CancellationToken stop)
    {
        try
        {
            await foreach (var json in _outbox.Reader.ReadAllAsync(stop))
            {
                await _socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, stop);
            }
        }
        catch (Exception) { /* the read loop notices the closed socket and cleans up */ }
    }

    public void Close() { _outbox.Writer.TryComplete(); }
}

/// <summary>Accounts and rooms. Accounts are kept in a small JSON file so they survive a restart.</summary>
public sealed class Lobby
{
    private readonly ConcurrentDictionary<string, Player> _byToken = new ConcurrentDictionary<string, Player>();
    private readonly ConcurrentDictionary<string, Room> _rooms = new ConcurrentDictionary<string, Room>();
    private readonly object _fileGate = new object();
    private readonly string _accountsPath;
    public ServerSettings Settings { get; }

    public Lobby(ServerSettings settings)
    {
        Settings = settings;
        Directory.CreateDirectory(settings.DataDir);
        _accountsPath = Path.Combine(settings.DataDir, "accounts.json");
        if (File.Exists(_accountsPath))
        {
            var saved = JsonSerializer.Deserialize<List<SavedAccount>>(File.ReadAllText(_accountsPath)) ?? new List<SavedAccount>();
            foreach (var a in saved) _byToken[a.Token] = new Player { Id = a.Id, Token = a.Token, Name = a.Name };
        }
    }

    public int RoomCount { get { return _rooms.Count; } }
    public int AccountCount { get { return _byToken.Count; } }

    public Player SignIn(string token, string name)
    {
        Player player;
        if (!string.IsNullOrEmpty(token) && _byToken.TryGetValue(token, out player))
        {
            if (!string.IsNullOrWhiteSpace(name) && CleanName(name) != player.Name) { player.Name = CleanName(name); Save(); }
            return player;
        }
        player = new Player { Id = RandomText(10), Token = RandomText(32), Name = CleanName(name) };
        _byToken[player.Token] = player;
        Save();
        return player;
    }

    public Room CreateRoom(Player host, RoomOptions options)
    {
        for (int attempt = 0; attempt < 50; attempt++)
        {
            string code = RoomCode();
            var room = new Room(code, options, host, Settings, BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(8)));
            if (_rooms.TryAdd(code, room)) return room;
        }
        throw new InvalidOperationException("Could not find a free room code.");
    }

    public Room FindRoom(string code)
    {
        Room room;
        return code != null && _rooms.TryGetValue(code.Trim().ToUpperInvariant(), out room) ? room : null;
    }

    public void TickAll()
    {
        var now = DateTime.UtcNow;
        foreach (var pair in _rooms)
        {
            var room = pair.Value;
            try { room.Tick(now); }
            catch (Exception e) { Console.Error.WriteLine("Room " + room.Code + " failed: " + e); }
            if (room.Closed || (now - room.LastActivity).TotalMinutes > Settings.EmptyRoomMinutes) _rooms.TryRemove(pair.Key, out _);
        }
    }

    private static string CleanName(string name)
    {
        name = (name ?? "").Trim();
        var kept = new StringBuilder();
        foreach (char c in name) if (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-') kept.Append(c);
        name = kept.ToString().Trim();
        if (name.Length > 16) name = name.Substring(0, 16);
        return name.Length == 0 ? "Player" + RandomNumberGenerator.GetInt32(1000, 9999) : name;
    }

    // No vowels and no look-alike characters: codes cannot spell words and are easy to read aloud.
    private const string CodeAlphabet = "BCDFGHJKMNPQRTVWXY2346789";
    private static string RoomCode()
    {
        var code = new char[5];
        for (int i = 0; i < code.Length; i++) code[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
        return new string(code);
    }

    private static string RandomText(int length)
    {
        const string alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var text = new char[length];
        for (int i = 0; i < length; i++) text[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        return new string(text);
    }

    private void Save()
    {
        lock (_fileGate)
        {
            var list = _byToken.Values.Select(p => new SavedAccount { Id = p.Id, Token = p.Token, Name = p.Name }).ToList();
            string temp = _accountsPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(list));
            File.Move(temp, _accountsPath, true);
        }
    }

    private sealed class SavedAccount
    {
        public string Id { get; set; }
        public string Token { get; set; }
        public string Name { get; set; }
    }
}

using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Game.Server;

/// <summary>Reads one client's messages and turns them into calls on the lobby and its room.</summary>
public static class Session
{
    private const int MaxMessageBytes = 2048;

    public static async Task RunAsync(WebSocket socket, Lobby lobby, CancellationToken stop)
    {
        var connection = new Connection(socket);
        var pump = connection.PumpAsync(stop);
        Player player = null;
        var buffer = new byte[MaxMessageBytes];
        var window = DateTime.UtcNow;
        int inWindow = 0;

        try
        {
            while (socket.State == WebSocketState.Open && !stop.IsCancellationRequested)
            {
                int length = 0;
                WebSocketReceiveResult part;
                do
                {
                    part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, length, buffer.Length - length), stop);
                    length += part.Count;
                } while (!part.EndOfMessage && length < buffer.Length);

                if (part.MessageType == WebSocketMessageType.Close) break;
                if (!part.EndOfMessage) break; // oversized message: drop the connection

                // A phone sends a handful of messages a minute; anything far beyond that is dropped.
                if ((DateTime.UtcNow - window).TotalSeconds >= 1) { window = DateTime.UtcNow; inWindow = 0; }
                if (++inWindow > lobby.Settings.MaxMessagesPerSecond) break;

                string error;
                try
                {
                    using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(buffer, 0, length));
                    error = Handle(doc.RootElement, lobby, connection, ref player);
                }
                catch (JsonException) { error = "Unreadable message."; }
                catch (InvalidOperationException) { error = "Unreadable message."; }
                catch (KeyNotFoundException) { error = "Unreadable message."; }

                if (error != null) connection.Enqueue(JsonSerializer.Serialize(new { t = "error", message = error }, Json.Options));
            }
        }
        catch (WebSocketException) { }
        catch (OperationCanceledException) { }
        finally
        {
            // Losing the connection does not give up the seat: the player can come back with their token.
            if (player != null && player.Connection == connection)
            {
                player.Connection = null;
                player.Room?.NotifyConnectionChanged();
            }
            connection.Close();
            await pump;
        }
    }

    private static string Handle(JsonElement m, Lobby lobby, Connection connection, ref Player player)
    {
        string type = m.GetProperty("t").GetString();

        if (type == "hello")
        {
            player = lobby.SignIn(Text(m, "token"), Text(m, "name"));
            player.Connection?.Close(); // the same account opened on another phone: the newest wins
            player.Connection = connection;
            player.Send(new { t = "welcome", id = player.Id, token = player.Token, name = player.Name });
            if (player.Room != null && !player.Room.Closed) player.Room.Join(player);
            else player.Room = null;
            return null;
        }

        if (player == null) return "Say hello first.";
        var room = player.Room;

        switch (type)
        {
            case "create":
            {
                if (room != null) return "Leave your current room first.";
                var options = new RoomOptions
                {
                    Players = Number(m, "players", 2),
                    Pawns = Number(m, "pawns", 4),
                    Mode = Number(m, "mode", 0),
                    Tiles = m.TryGetProperty("tiles", out var tiles) && tiles.ValueKind == JsonValueKind.True,
                    BotLevel = Number(m, "botLevel", 1),
                };
                string problem = options.Validate();
                if (problem != null) return problem;
                return lobby.CreateRoom(player, options).Join(player);
            }
            case "join":
            {
                if (room != null) return "Leave your current room first.";
                var target = lobby.FindRoom(Text(m, "code"));
                return target == null ? "No room has that code." : target.Join(player);
            }
            case "start": return room == null ? "You are not in a room." : room.Start(player, !m.TryGetProperty("bots", out var bots) || bots.ValueKind != JsonValueKind.False);
            case "roll": return room == null ? "You are not in a room." : room.Roll(player);
            case "act": return room == null ? "You are not in a room." : room.Act(player, Number(m, "pawn", -1), Number(m, "to", -1));
            case "chat": return room == null ? "You are not in a room." : room.Chat(player, Number(m, "phrase", -1));
            case "back": return room == null ? "You are not in a room." : room.TakeBack(player);
            case "next": return room == null ? "You are not in a room." : room.NextRound(player);
            case "leave":
                room?.Leave(player);
                player.Send(new { t = "left" });
                return null;
            default: return "Unknown message.";
        }
    }

    private static string Text(JsonElement m, string name)
    {
        return m.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static int Number(JsonElement m, string name, int fallback)
    {
        return m.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int n) ? n : fallback;
    }
}

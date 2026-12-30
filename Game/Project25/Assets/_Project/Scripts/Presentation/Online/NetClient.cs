using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.Presentation.Online
{
    [Serializable] public sealed class SeatInfo { public string type; public string name; public bool connected; public bool takenOver; }
    [Serializable] public sealed class EventInfo { public string type; public int player; public int pawn; public int from; public int to; public int value; }
    [Serializable] public sealed class RoomOptionsInfo { public int players; public int pawns; public int mode; public bool tiles; public int botLevel; }
    [Serializable] public sealed class RoundOverInfo { public int eliminated; public int champion; public int round; public int rounds; }

    /// <summary>Every message the server sends, flattened: fields that a message does not carry keep their defaults.</summary>
    [Serializable]
    public sealed class ServerMessage
    {
        public string t;
        // welcome
        public string id; public string token; public string name;
        // room
        public string code; public int you; public int host; public bool started; public RoomOptionsInfo options; public SeatInfo[] seats;
        // state
        public int seq; public string state; public EventInfo[] events; public int turn; public string phase; public int secondsLeft; public RoundOverInfo roundOver;
        // chat
        public int seat; public int phrase;
        // error
        public string message;
    }

    /// <summary>
    /// The connection to the game server. Network work happens on background threads; the game reads the
    /// received messages from a queue on its own thread with <see cref="TryNext"/>.
    /// </summary>
    public sealed class NetClient
    {
        private readonly ConcurrentQueue<string> _inbox = new ConcurrentQueue<string>();
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private ClientWebSocket _socket;

        public bool Connected { get { return _socket != null && _socket.State == WebSocketState.Open; } }
        public bool Failed { get; private set; }
        /// <summary>True when a message from the server is waiting to be read.</summary>
        public bool HasPending { get { return !_inbox.IsEmpty; } }
        public string Error { get; private set; }

        public void Connect(string url, string name, string token)
        {
            Task.Run(async () =>
            {
                try
                {
                    _socket = new ClientWebSocket();
                    await _socket.ConnectAsync(new Uri(url), _stop.Token);
                    Send("{\"t\":\"hello\",\"name\":\"" + Clean(name) + "\"" + (string.IsNullOrEmpty(token) ? "" : ",\"token\":\"" + Clean(token) + "\"") + "}");
                    await ReceiveLoop();
                }
                catch (Exception e)
                {
                    Error = e.Message;
                    Failed = true;
                }
            });
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[65536];
            while (_socket.State == WebSocketState.Open)
            {
                int length = 0;
                WebSocketReceiveResult part;
                do
                {
                    part = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer, length, buffer.Length - length), _stop.Token);
                    length += part.Count;
                } while (!part.EndOfMessage && length < buffer.Length);
                if (part.MessageType == WebSocketMessageType.Close) break;
                _inbox.Enqueue(Encoding.UTF8.GetString(buffer, 0, length));
            }
            Failed = true;
            Error = "Connection closed";
        }

        public void Send(string json)
        {
            var socket = _socket;
            if (socket == null || socket.State != WebSocketState.Open) return;
            var bytes = Encoding.UTF8.GetBytes(json);
            Task.Run(async () =>
            {
                await _sendGate.WaitAsync();
                try { await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _stop.Token); }
                catch (Exception e) { Error = e.Message; Failed = true; }
                finally { _sendGate.Release(); }
            });
        }

        public bool TryNext(out ServerMessage message)
        {
            message = null;
            string json;
            if (!_inbox.TryDequeue(out json)) return false;
            try { message = JsonUtility.FromJson<ServerMessage>(json); }
            catch (Exception) { return false; }
            return message != null && message.t != null;
        }

        public void Close()
        {
            try { _stop.Cancel(); if (_socket != null) _socket.Abort(); } catch (Exception) { }
        }

        /// <summary>Keeps letters, digits, spaces, dashes and underscores, so a value can never break the message.</summary>
        public static string Clean(string text)
        {
            var kept = new StringBuilder();
            foreach (char c in text ?? "") if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') kept.Append(c);
            return kept.ToString().Trim();
        }
    }
}

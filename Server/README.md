# Game server

The online server for the game. It is a small ASP.NET Core program that compiles the **same rules source
files** the phone app uses (`Game/Project25/Assets/_Project/Scripts/Core`), so the phone and the server can
never disagree about the rules. The server owns the dice, the tile layout and the turn clock; phones only
send what the player wants to do.

Status: the server works on its own and tests itself. The phone app does not connect to it yet.

## Check it on your PC

Needs the .NET 10 SDK. In PowerShell, in `D:\Project25\Server`:

```
dotnet run -- selftest
```

It starts a real server on this machine, plays matches against it and prints `SELFTEST PASSED`:
240 matches run by the server alone (all modes, with and without tiles), a two-player match over a real
connection, refused cheating attempts, a player who drops and reconnects, players who never answer, a
knockout series, and accounts surviving a restart. Run it after every change to the rules.

## Run it

```
dotnet run
```

- `http://localhost:5000/health` answers with the number of rooms and accounts.
- Phones connect to `ws://localhost:5000/ws`.

## Settings (environment variables)

| Variable | Default | Meaning |
|---|---|---|
| `P25_TURN_SECONDS` | 20 | Time a player has to roll or move before the server plays for them |
| `P25_MISSED_TURNS` | 3 | Missed turns in a row before the server takes the seat over |
| `P25_BOT_DELAY_SECONDS` | 1.2 | Pause before a bot plays, so people can follow |
| `P25_EMPTY_ROOM_MINUTES` | 10 | Idle time after which a room is removed |
| `P25_DATA_DIR` | `data` | Folder for `accounts.json` (must survive restarts) |
| `ASPNETCORE_URLS` | `http://localhost:5000` | Address to listen on |

## Put it on a server (when one is available)

On any Linux server with Docker, from the repository root:

```
docker build -f Server/Dockerfile -t p25-server .
docker run -d --name p25 --restart unless-stopped -p 8080:8080 -v p25-data:/data p25-server
```

Then put a reverse proxy with HTTPS in front (Caddy is the simplest) so phones can use `wss://`.

## Free hosting on Render (current plan, 2026-12-30)

The app connects to `wss://play.swiftconverts.com/ws`. That name is a DNS record in Cloudflare that points
at wherever the server runs, so the server can move later without rebuilding the app.

1. Push this repository to GitHub (the file `render.yaml` at the root describes the service).
2. On https://render.com sign up with GitHub, then New > Blueprint, pick the `project25` repository, Apply.
   Wait for the first deploy, then open `https://<service-name>.onrender.com/health`: it must show `"ok":true`.
3. In the service: Settings > Custom Domains > Add `play.swiftconverts.com`.
4. In Cloudflare, `swiftconverts.com` > DNS > Add record: type `CNAME`, name `play`,
   target `<service-name>.onrender.com`, proxy status **DNS only** (grey cloud). Back on Render press Verify.
5. Open `https://play.swiftconverts.com/health`.

Limits of the free plan: the server sleeps after 15 minutes without any traffic and takes about a minute to
wake (the app shows "Starting the game server" and keeps trying); guest accounts and rooms are kept in memory
and on a temporary disk, so they are forgotten whenever the server sleeps or is redeployed. Fine for test
rounds; a paid instance or an always-on virtual machine removes both limits without any change to the app.

## Messages

Every message is one JSON object with a `t` field.

| Phone sends | Meaning |
|---|---|
| `{"t":"hello","name":"Awa","token":null}` | Sign in. Without a token a guest account is created; keep the returned token on the phone. |
| `{"t":"create","players":4,"pawns":2,"mode":2,"tiles":true,"botLevel":1}` | Make a room. mode: 0 first home wins, 1 every place, 2 knockout. |
| `{"t":"join","code":"K7Q2M"}` | Join a room by its code. |
| `{"t":"start","bots":true}` | Host only. Empty seats become bots unless `bots` is false. |
| `{"t":"roll"}` | Roll (the checkpoint's own die is rolled by the server). |
| `{"t":"act","pawn":2}` | Move that pawn. On a Swap tile: `{"t":"act","pawn":2,"to":14}` picks the pawn on space 14. |
| `{"t":"chat","phrase":3}` | Quick chat phrase number. |
| `{"t":"next"}` | Host only: next knockout round. |
| `{"t":"leave"}` | Leave the room. |

| Server sends | Meaning |
|---|---|
| `welcome` | Your id, token and cleaned name. |
| `room` | Code, your seat, the host, the options, every seat (type, name, connected, taken over). |
| `state` | The whole match state (same text format the app uses), the rule events of the last step, the legal moves, whose turn, seconds left, and `roundOver` at the end of a knockout round. |
| `chat` | A seat sent a quick phrase. |
| `error` | The request was refused, with the reason. |

Face-down mystery tiles are masked in every state the server sends.

## Not built yet

- The phone side (an online twin of `LocalMatch`).
- Quick match with strangers (rooms by code work now).
- A database: accounts are in a JSON file, which is enough for one server; results are not stored.
- Free-text chat, reporting and blocking.

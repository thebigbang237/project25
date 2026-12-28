# 11 — Online Play: Design for Approval

Status: PROPOSAL (2026-12-25). Nothing here is built. Items marked **DECISION** need the owner's answer.

## 1. What online play must do

- 2 to 4 players in one match, any mix of friends and strangers, in every mode the game has (first home wins, play for every place, Knockout, with or without special tiles).
- The server decides everything that matters: dice, tile layout, whose turn it is, what is legal. A modified app can only ask; it can never decide.
- Survive bad mobile connections: a player who drops for a minute comes back to the same match.
- Chat during the match.
- Cheap to run while the game is small, with a clear path to grow.

## 2. The key fact that shapes the design

The rules engine (`Game.Core`) is plain C# with no Unity code in it. Any .NET server can load the same compiled rules the phone uses. So the rules are written once and can never disagree between phone and server. Every option below is judged first on whether it keeps that.

## 3. Server options

| | A. Our own .NET server | B. Unity Cloud Code (C# modules) | C. Nakama (open source) |
|---|---|---|---|
| Runs `Game.Core` as it is | Yes | Yes (modules run on .NET, no Unity classes allowed, which Core already respects) | No: server logic is TypeScript, Lua or Go, so the rules would be written a second time and kept in step by hand |
| Who operates it | We do (one small server + a database) | Unity | We do, or pay for the managed service |
| Live push to players (opponent's move, chat) | Built in (WebSocket) | Through Unity's multiplayer session services | Built in |
| Chat, friends, matchmaking | We build the simple versions we need | Partly provided, partly built | Provided |
| Lock-in | None | Tied to Unity's services and pricing | None if self-hosted |
| Cost while small | One small cloud server and database per month | Pay per use (price list not checked yet) | Self-hosted: infrastructure only |

**Recommendation: A, our own .NET server.** Reasons: the rules run unchanged; the features that make this game different (Knockout series, spectating after elimination, special tiles, the confidential stuck-player dice help, chat) are all custom, so a ready-made backend saves less than it seems; the owner already runs backends and databases; and there is no per-player fee or vendor to depend on. B is the serious alternative if not running a server matters more than control; it deserves a one-day trial before committing if the owner prefers it. C is not recommended because of the second copy of the rules.

**DECISION 1:** A (recommended), or trial B first?

## 4. Architecture (option A)

```
Phone (Unity)  <— WebSocket, small JSON messages —>  Game server (ASP.NET Core)
                                                        |  Game.Core (same rules DLL)
                                                        |  Match rooms in memory
                                                        v
                                                   PostgreSQL (accounts, results, reports)
```

- **One process, many rooms.** A match is a small object in memory: the current `GameState`, the seats, a turn timer. A turn-based board game is light; one small server holds thousands of matches.
- **Database** only for things that must survive a restart: accounts, finished-match results, Knockout standings, chat reports, bans. Supabase Postgres fits (already in the owner's stack).
- **Snapshots:** every state change is written as the existing compact state text (`GS2;...`), so a server restart or a reconnect restores a match exactly.
- **Hosting:** one small Linux server to start. The region (Europe or South Africa) should be chosen by measuring from real phones in Cameroon; this has not been measured yet. Because the game is turn-based, a quarter-second of delay is invisible either way.

### What the phone sends and receives

The phone sends only intentions; the server answers with what actually happened.

| Phone -> server | Server -> everyone in the room |
|---|---|
| `roll` | the list of rule events (die value, moves, captures, tile effects...) and the new state |
| `act` (pawn number) | same |
| `chat` (phrase id, or text) | the chat line, after filtering |
| `leave` | seat status |

The phone already animates from the engine's event list, so online play reuses the whole presentation layer: `LocalMatch` gets an online twin with the same interface.

### What only the server knows

- The dice, including the better odds of a six for a stuck player. Online, that logic never ships inside the app, which suits the decision to keep it confidential.
- The real type of face-down mystery tiles (phones are sent "mystery" until one is revealed).
- The random seeds.

## 5. Accounts

1. **Guest first:** the app creates an account silently on first launch (an id and a secret stored on the phone). The player picks a display name. No form, no password: nothing stands between install and first match.
2. **Link later:** Google sign-in on Android and Apple sign-in on iOS, so progress moves to a new phone. Phone-number sign-in is popular in the target markets but costs money per SMS; proposed as a later step.

**DECISION 2:** guest-first with optional linking (recommended)?

## 6. Finding a match

- **Play with friends:** create a room, get a short code (for example `K7Q2`) and a share link to send by WhatsApp. This is likely the main way people will play at first.
- **Quick match:** choose a mode, wait for others. If the room is not full after about 20 seconds, the empty seats are filled with bots (clearly labelled as bots) so nobody waits forever.
- **Knockout:** the room stays together between rounds; an eliminated player may watch or leave.

**DECISION 3:** may quick matches be filled with labelled bots when not enough people are online (recommended while the player base is small)?

## 7. Turn timer and disconnections

- Each roll and each move has a time limit (proposed: 20 seconds). When it runs out the server plays for the player: it rolls, or makes the Normal bot's move.
- A player who disconnects keeps the seat. The server plays their turns as above; if they return they simply take over again.
- After 3 timed-out turns in a row the seat becomes a bot for the rest of the match (in ranked play this counts as a loss).

**DECISION 4:** are 20 seconds and "3 missed turns" right?

## 8. Chat

Built in two steps.

**Step 1: quick chat (ships with online play).** A wheel of emotes and ready phrases ("Nice move!", "Ouch!", "Good luck", "Hurry up!"...), translated automatically for each reader (the sender taps the French phrase, an English reader sees English). Zero moderation risk, works on any keyboard, fast on a phone.

**Step 2: free text.** Both app stores require an app with user-written content to let players report content and block users, and to have terms of use. So free text ships together with:
- report a message / a player, from inside the match;
- block a player (their chat is hidden from you; optionally never matched again);
- mute everyone, as a setting;
- a word filter (French and English, extensible) and rate limiting;
- stored reports and a way for the owner to act on them (a simple admin page);
- chat off by default for anyone who says they are under 18, if an age question is asked.

Chat is kept only as long as needed to handle reports (proposed: 30 days).

**DECISION 5:** quick chat first, free text in a following release (recommended)?

## 9. Fair play and safety

- Every message is checked against the real state with the same `RulesEngine` the phone uses; anything illegal is rejected.
- One connection per account per match; messages are rate-limited.
- Results are written by the server only.
- No real-money wagering and no purchases that change dice or rules, as the product documents already require.

## 10. Data kept

Account (id, display name, linked sign-in), match results, Knockout results, chat reports, blocks, bans. No contacts, no location. A privacy policy and terms of use are required before any store release with online play.

## 11. Build order

1. **Server skeleton:** .NET project that references `Game.Core`, creates rooms, plays a whole match between two test clients. Automated test: thousands of bot-versus-bot online matches produce the same results as the offline simulator.
2. **Phone client:** `OnlineMatch` with the same interface as `LocalMatch`; private room with a code; reconnection.
3. **Accounts and names;** results saved.
4. **Quick match, bots filling seats, turn timer.**
5. **Quick chat.**
6. **Knockout online and spectating.**
7. **Free-text chat with report, block, mute, filter, admin page.**
8. **Load test, then a closed test with real phones on mobile data.**

Steps 1 and 2 are where the real risks are (connection handling on poor networks); they come first on purpose.

## 12. What the owner needs to provide

- A small cloud server and a Postgres database (or approval to use the existing Supabase and AWS accounts), and a domain name for the server.
- The .NET SDK installed on the development PC (free) so the server can be built and tested locally.
- Later: Google Play Games and Apple sign-in set up in the two developer consoles.

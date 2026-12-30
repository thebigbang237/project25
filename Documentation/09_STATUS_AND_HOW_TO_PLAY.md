# 09 — Current Status and How to Play the Prototype

Last updated: 2026-12-25. Milestone 1 (playable rules prototype) is in place. Milestone 2 has started: the board, pawns and dice are now Blender models.

## How to play in Unity
1. Open the project `Game/Project25` in Unity 6000.7.1f1.
2. In the top menu bar choose **Project > Play Greybox**.
3. For a phone-shaped view, set the Game view's aspect dropdown (top-left of the Game tab) to a portrait size such as 1080x1920.
4. On the start screen choose the number of players, set each seat to Human or Bot, then press START. "Pawns each: 2" is a quick-test option; Classic is 4.
5. Tap ROLL. When more than one move is possible, the pawns that can move pulse and green rings mark where they can go: tap a pawn, a ring, or your home pad.
6. "Speed x4" speeds everything up. "Menu" abandons the match.

Several humans can share the screen (pass-and-play): set more than one seat to Human.

## Menu items under "Project"
| Item | What it does |
|---|---|
| Play Greybox | Starts the prototype. |
| Play Bot Match | Four bots play a whole match at high speed. Result and any errors go to `Logs/dev-runtime.txt`. |
| Play Scripted Test | Red (human) opens with 6, 6, 2 so pawn selection can be tried immediately. |
| Play Duel Test | Bots play two checkpoint duels (tie then win, then a loss). Screenshots are saved to `Logs/shots`. |
| Game View Portrait | Sets the Game view to a 1080x1920 phone shape. |
| Recreate Kit Material | Re-creates the material the models are painted from, if it is ever deleted. |
| Play Tutorial Test | Runs the five tutorial lessons by itself. Screenshots are saved to `Logs/shots`. |
| Stop Play | Leaves Play mode. |
| Run Core Tests | Runs all rules tests. Result in `Logs/dev-tests.txt`. |
| Run Balance Simulation | Plays 6000 automated matches. Report in `Logs/dev-sim.txt`. |
| Build Android APK | Builds `Builds/Android/p25-greybox.apk`. Outcome in `Logs/dev-build.txt`. |
| Apply Baseline Settings | Re-applies portrait lock, company name and bundle ID. |

## What exists
- `Scripts/Core` — the rules engine. Plain C#, no Unity code (enforced by a test). 47 automated tests.
- `Scripts/Core/Simulation` — match simulator and two bot policies.
- `Scripts/Application` — `LocalMatch`: one-device match with humans and bots.
- `Scripts/Presentation/Greybox` — the prototype's board, pawns, HUD and menus, all built from code with primitive shapes.
- `Scripts/Editor` — the menu items above.

## Art pipeline (Milestone 2)
- `Art/Blender/scripts/build_classic_kit.py` builds the kit of parts (tile, ring, pawn, four emblems, die, home pad, gate, path segment, slab) and exports `Assets/_Project/Resources/Classic/ClassicKit.fbx`. Run it from Blender's Python console; the command is at the top of the script.
- The models carry no layout and no colour. `ClassicBoardLayout` places them along the route and `BoardTheme` paints them, so a new route or a new theme needs no new models.
- Spaces sit on springs (`TileView`): they dip when a pawn lands or passes and rest lower while occupied.
- The dice (`DieView`) tumble and land on the number the rules engine already chose. A second, dark die near the gate is the checkpoint's.
- If the FBX is missing, the game falls back to primitive shapes and still runs.

## Interface and checkpoint duel (Milestone 2)
- **Player chips** across the top show who is playing, whose turn it is (bright with a white outline) and each player's pawns at home, out and done.
- **Messages** appear in one bar under the chips, with the previous message faintly below it.
- **ROLL** is a round button at the bottom in the active player's colour; it pulses when it is that player's turn.
- **Checkpoint duel:** when a pawn reaches 25 the camera closes in on the gate, the player's die comes up to face the checkpoint's dark die, the Ambassador (the large dark pawn under the gate) reacts, and a panel shows both numbers with the result: tie, passed, or back N spaces.
- **Languages:** English and French, switched from the settings screen (first launch follows the phone's language). All text lives in `Scripts/Application/Loc.cs`.
- Space numbers hide while a pawn stands on them.
- The camera framing is handled by `CameraDirector`; it has a reduced-motion switch for later settings screens.

## Environment and tutorial (Milestone 2)
- **Floating island:** the board rests on an island with rocks and trees along its left, right and far edges, clouds drifting below and a sky gradient behind. All of it is decoration built by `EnvironmentView`; none of it can be tapped or overlaps the route.
- **How to play:** a button on the start screen runs five short lessons (bring a pawn out, capture, build a tower, pass a tower, the checkpoint). Each lesson is a small prepared position with fixed dice; it ends when the player does the thing being taught, and restarts if they choose the wrong pawn.
- Lessons are data: see the `Lessons` list in `GreyboxGame.cs` and the `tut_*` texts in `Loc.cs`.
- `build_classic_kit.py` now deletes what its earlier runs created before building, so re-running it in the same Blender session no longer renames parts.

## Sound and settings (Milestone 2)

- **Sound:** 14 effects (tap, dice shake and landing, pawn step, deploy, capture, tower, checkpoint, duel tie / win / lose, blocked, six again, victory) and one 12-second ambient loop. All of them are generated in code at start-up (`Scripts/Presentation/Audio/Synth.cs`, `SoundBank.cs`), so there are no audio files and nothing licensed. They are placeholders: a sound designer can later replace any of them by loading a clip instead of synthesising it in `SoundBank`.
- **AudioDirector** plays them (6 voices plus a music source). Automated test runs are muted.
- **Settings / pause:** the "II" button in a match pauses the game (`Time.timeScale = 0`) and opens the panel; the start screen has a Settings button that opens the same panel without the "Quit match" button. Switches: music, sounds, reduced motion, language. Saved in PlayerPrefs through `GameSettings.cs`.
- **Your own sounds:** a file named after an effect in `Assets/_Project/Resources/Audio/` replaces the generated one. See `10_SOUND_DESIGN_GUIDE.md`.
- `Project > Play Tutorial Test` now also opens the pause panel, flips every switch twice and checks that the game resumes.

## Computer players (Milestone 2)

The start screen has a **Bots** button: Easy, Normal or Hard (remembered between sessions). All three use the same dice as a human and see only the board; the difference is only in which pawn they choose.

- **Easy** (`CasualPolicy`): half of its choices are random, the rest are Normal's.
- **Normal** (`GreedyPolicy`): checkpoint, then capture, then bring a pawn out, then push the front pawn.
- **Hard** (`TacticalPolicy`): for each legal move it plays the move on a copy of the board and compares, before and after, how likely each of its lone pawns is to be captured before its next turn. It keeps towers together when an opponent is close behind and rescues threatened pawns before advancing safe ones.

Measured with `Project > Run Balance Simulation` (two players, 4000 matches per pairing, each side starting half):

| Pairing | First-named wins |
|---|---|
| Hard vs Normal | 56.4% |
| Normal vs Easy | 58.8% |
| Hard vs Easy | 65.5% |
| One Hard among three Normal (4 players) | 31.3% (25% = no advantage) |

The game is mostly dice, so these gaps are about as large as choice of pawn alone can make them. Removing the capture-risk estimate drops Hard to 50.6% against Normal, so that is where its edge comes from.

## Help for a stuck player (owner decision, 2026-12-25)

When the player about to roll could move with nothing but a six (all pawns at home, or every pawn held behind an opposing tower), the chance of a six rises from 1 in 6 to 1 in 3. It is not announced on screen (owner decision). It depends only on the board, is identical for every seat, human or bot, and never looks at who is ahead. Duel dice are always plain. Code: `Core/DiceModel.cs`, value `RulesetConfig.StuckSixChancePercent` (0 switches it off).

Simulation, Normal bots, 1000 matches per row:

| Six chance when stuck | Players | Median turns | Wasted rolls | Longest wait in a match (median / 9 in 10 under) | Captures per match |
|---|---|---|---|---|---|
| 17% (plain) | 2 | 118 | 32% | 12 / 21 turns | 6.6 |
| 33% | 2 | 112 | 23% | 7 / 12 turns | 8.8 |
| 17% (plain) | 4 | 309 | 39% | 18 / 28 turns | 30.0 |
| 33% | 4 | 283 | 26% | 9 / 14 turns | 41.2 |

The waits that remain are mostly at the end of the route, where a pawn needs one exact number to reach 25. That is not covered by this rule.

## Winning modes (Milestone 2)

The **Mode** button on the start screen cycles three modes:

- **First home wins** (Classic): the match ends when one player has completed every pawn.
- **Play for every place**: finishers wait while the others play on for 2nd, 3rd... The last player left is the loser. (`RulesetConfig.PlayToLastPlace`)
- **Knockout** (3 or 4 players): each round is played for every place, the loser of the round is out (their seat stays on screen, dimmed, with no pawns), and the rest start a new round until a two-player final. Code: `Application/KnockoutSeries.cs`.

How much longer playing on is (Normal bots, median movement rolls, 1000 matches):

| Setup | First player finishes | Only the loser is left |
|---|---|---|
| 3 players, 4 pawns | 239 | 291 |
| 4 players, 4 pawns | 360 | 483 |
| 3 players, 2 pawns | 102 | 136 |
| 4 players, 2 pawns | 141 | 223 |

A four-player Knockout with four pawns each is three long rounds; two pawns each is the comfortable setting.

## Special tiles (Milestone 2)

The **Tiles** button on the start screen switches them on. Each match then gets 5 tiles in random places (never on spaces 1, 2, 7 or 22–25, never next to each other). The layout is part of the match state, so online the server will own it. A tile acts only on a pawn that arrives by a dice move; effects never chain.

| Tile | Code on board | Ring | Effect |
|---|---|---|---|
| Boost | +3 | orange | Jumps 3 spaces ahead (captures there as usual). Does nothing if a tower is in the way. |
| Roll again | x2 | yellow | The player rolls again. |
| Shield | SH | cyan | The pawn carries a shield (its emblem turns cyan). The next capture only knocks it back to the nearest free space behind, and the shield is gone. |
| Safe ground | OK | green | A lone pawn standing here cannot be landed on. It can be passed. |
| Trap | -3 | red | Slides back 3 spaces (lands by the usual rules; never onto a tower). |
| Swap | <> | magenta | Trades places with the nearest lone opposing pawn ahead (not towers, not pawns on safe ground). |
| Mystery | ? | silver | About one tile in four starts face-down and is revealed by the first pawn to land on it. |

### Tile rules as revised on 2026-12-29 (owner decisions after play-testing)

These replace the earlier "a tile acts only on a dice move, effects never chain" rule and the table's Shield and Swap wording above.

1. **Every landing counts.** A pawn sets off the tile it lands on however it got there: dice, boost, trap, shield knock-back or a lost challenge.
2. **Each tile works once per move.** A boost into a trap brings the pawn back to the boost, which has already worked, so it stops there. This is what ends every chain.
3. **Forced landings follow the normal landing rules:** a lone opponent is sent home, the pawn joins its own pawns, and if the space holds an opposing tower or an opponent on safe ground the pawn goes one space further back.
4. **Shield hit:** the pawn drops back exactly one space (rule 3 applies), loses the shield and sets off the tile there.
5. **The shield survives the challenge.** It is lost only by absorbing a capture.
6. **Swap is compulsory and chosen:** the player must pick a lone opposing pawn anywhere on the route, ahead or behind (not towers, not pawns on safe ground). The pawn stays only when there is nobody to swap with. The pawn moved onto the Swap tile sets nothing off; the player's pawn sets off the tile it arrives on, except another swap. A six still gives its extra roll afterwards. New phase `AwaitingSwapChoice`, new action `Swap`.
7. **Off-turn pawns** (pushed onto a tile during someone else's turn) set off Boost, Trap and Shield, never Roll again or Swap.
8. **Placement:** a trap may sit on space 3 and send a pawn home (kept on purpose for the surprise); a boost never sits past space 21; a trap is never exactly three spaces after a boost.
9. **A boost blocked by a tower does nothing** (kept).
10. **Safe ground holding an opponent** cannot be landed on, only passed.

Also from that play-test: when only one move is possible the game now says so ("only one move possible") instead of silently playing it, and phones vibrate with the sounds (Android; switch in Settings; `Presentation/Audio/Haptics.cs`).

Simulation with these rules, Hard bots, 1000 matches per row (5 tiles): 2 players 107 turns median, 17.6 tile effects, seat wins 49.8–50.2%; 4 players 275 turns, 43.4 tile effects, seat wins 23.0–26.7%. Hard beats Normal 57.3% with tiles.

Earlier simulation (first tile rules), Hard bots, 1000 matches per row:

| Players | Tiles | Median turns | Tile effects per match | Lead changes | Seat wins (min–max) |
|---|---|---|---|---|---|
| 2 | 0 | 115 | 0 | 5.8 | 48–52% |
| 2 | 5 | 110 | 19 | 7.0 | 45–55% |
| 4 | 0 | 301 | 0 | 14.3 | 22–28% |
| 4 | 5 | 280 | 47 | 15.6 | 23–27% |

Each tile has its own sound (`TileBoost`, `TileTrap`, `TileShield`, `TileSwap`, `TileBonus`, `TileReveal`, `ShieldBreak`), replaceable like the others.

## Themes and tile icons (Milestone 2)

- **Themes:** Settings (from the start screen) has a **Board** button that cycles Classic (navy, gold, cream), Savanna (terracotta, ivory, deep green, sunset sky) and Night (charcoal, teal, pink, night sky). The choice is saved. Changing it rebuilds the scene on the spot, which is why the button is hidden while a match is paused. A theme is one method in `Presentation/Board/BoardTheme.cs`; adding another means copying one and changing colours, then raising `BoardTheme.Count`.
- **Tile icons:** special tiles now show an icon instead of a text code: double arrow up (Boost), double arrow down (Trap), circular arrow (Roll again), shield, tick (Safe ground), opposite arrows (Swap); Mystery keeps its "?". The icons are flat meshes made in code (`Presentation/Board/TileIcons.cs`), tinted from the tile colour, so they need no art files. They are placeholders an artist can replace.
- `Project > Play Theme Test` shows a tiles board in every theme and saves `Logs/shots/theme-0..2.png`.
- **Not done:** a proper typeface (it needs a font file, which is a licensing and binary-file decision for the owner) and icons for the interface buttons.

## Online play, first version (2026-12-30)

- **Server:** `Server/` (see `Server/README.md`). Start it with `dotnet run` in `D:\Project25\Server`; check it with `dotnet run -- selftest`.
- **In the game:** the **Online** button on the start screen opens a screen with your name, the server address, Create a room (uses the players, pawns, mode, tiles and bot settings of the start screen) and Join by code. The host presses Start; empty seats become bots.
- **How it works:** the game sends only "roll" and "move this pawn" (or the swap choice). The server decides and sends back the rule events, which are replayed through the same animations, sounds and vibration as a local match. Code: `Presentation/Online/NetClient.cs`, `Presentation/Greybox/GreyboxGame.Online.cs`.
- **Server address:** `ws://localhost:5000/ws` from Unity on the same PC, `ws://10.0.2.2:5000/ws` from the Android emulator, `ws://<PC address>:5000/ws` from a phone on the same Wi-Fi (start the server with `dotnet run --urls http://0.0.0.0:5000`).
- **Test:** `Project > Play Online Test` creates a room on the local server and plays a whole match unattended.
- **Verified:** one full 3-seat match with tiles against server bots, from the Unity editor. Not yet verified: two real players, the emulator, a phone, reconnection from the game.
- **Not yet online:** Knockout (a Knockout room plays as "every place"), quick match with strangers, chat buttons, reconnecting to a match from the game after a drop.

## Interface pass and hosting (2026-12-30)

- **Typeface:** Baloo 2 (SIL Open Font Licence, licence file beside the font in `Resources/Fonts`).
- **Start:** a short home screen (Play, Online, How to play, Settings), then one "New game" screen.
- **Colours:** each local seat picks its colour on the set-up screen; picking a colour another seat holds swaps
  the two, so colours are never shared. Online still uses the fixed order (needs a server message).
- **Special tiles are on by default** (owner decision); the set-up screens can switch them off.
- **No "bot" wording** anywhere a player can see (owner decision): seats are "Human" or "Computer" at set-up
  and carry no label during a match, local or online.
- **Match screen:** player chips show one dot per pawn (gold = home, white = on the board, dark = at base);
  the roll button has a white ring when it is waiting for a press; online, the chat button sits above pause.
- **First launch:** the how-to-play lesson opens by itself once.
- **Online address:** built into the app (`wss://play.swiftconverts.com/ws`); the address field is hidden behind
  the small "..." button on the online screen, for tests against a PC. Hosting steps: `Server/README.md`.
- **Online extras:** 20-second turn timer with auto-play, rejoin after a dropped connection, eight quick-chat
  phrases, vibration on events.

## What the prototype deliberately is not
- No saving of matches in progress or online play yet.
- The interface is a first pass: shapes are generated in code and the typeface is Unity's default. A proper typeface and icons are still to come.
- Player four is purple rather than yellow so it stays readable on the gold half of the board.

## Verified so far
- All rules tests pass in Unity 6000.7.1f1 (81 at the last run).
- 6000 simulated matches finished without a stall.
- A four-bot match ran to completion in Play mode with no runtime errors.
- Human roll, home-pad tap and destination tap were exercised in Play mode.
- With sound and settings in: two four-bot matches finished (221 and 467 rolls) with no runtime errors; duel and tutorial runs completed; pause opened and resumed.
- With the three bot levels in: 53 rules tests pass (6 new ones for the bots, including 40 mixed-bot matches played legally to the end); a four-Hard-bot match finished in Play mode (275 rolls).
- Sounds were checked numerically only (levels, length, pitch, loop seam). Nobody has listened to them yet, and the pause button has not been pressed by hand.

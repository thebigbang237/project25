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
- **Languages:** English and French, switched from the start screen. All text lives in `Scripts/Application/Loc.cs`.
- Space numbers hide while a pawn stands on them.
- The camera framing is handled by `CameraDirector`; it has a reduced-motion switch for later settings screens.

## Environment and tutorial (Milestone 2)
- **Floating island:** the board rests on an island with rocks and trees along its left, right and far edges, clouds drifting below and a sky gradient behind. All of it is decoration built by `EnvironmentView`; none of it can be tapped or overlaps the route.
- **How to play:** a button on the start screen runs five short lessons (bring a pawn out, capture, build a tower, pass a tower, the checkpoint). Each lesson is a small prepared position with fixed dice; it ends when the player does the thing being taught, and restarts if they choose the wrong pawn.
- Lessons are data: see the `Lessons` list in `GreyboxGame.cs` and the `tut_*` texts in `Loc.cs`.
- `build_classic_kit.py` now deletes what its earlier runs created before building, so re-running it in the same Blender session no longer renames parts.

## What the prototype deliberately is not
- No sound, saving, settings screen or online play yet.
- The interface is a first pass: shapes are generated in code and the typeface is Unity's default. A proper typeface, icons and settings screen are still to come.
- Player four is purple rather than yellow so it stays readable on the gold half of the board.

## Verified so far
- All 47 rules tests pass in Unity 6000.7.1f1.
- 6000 simulated matches finished without a stall.
- A four-bot match ran to completion in Play mode with no runtime errors.
- Human roll, home-pad tap and destination tap were exercised in Play mode.

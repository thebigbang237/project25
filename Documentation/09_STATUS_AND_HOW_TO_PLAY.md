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

## What the prototype deliberately is not
- No environment art, sound, tutorial, saving, or online play yet.
- The interface is throwaway and will be replaced by the real UI kit in Milestone 2.
- Player four is purple rather than yellow so it stays readable on the gold half of the board.

## Verified so far
- All 47 rules tests pass in Unity 6000.7.1f1.
- 6000 simulated matches finished without a stall.
- A four-bot match ran to completion in Play mode with no runtime errors.
- Human roll, home-pad tap and destination tap were exercised in Play mode.

# 03 — Gameplay Rules and Edge Cases

> **Note (2026-12-25):** the open decisions below have since been answered by the owner. The current, authoritative Classic rules are in `RULESET_CLASSIC_v1.md`. This file is kept as the original record.

This document distinguishes confirmed rules from open decisions. Do not silently resolve open decisions in code.

## A. Confirmed by the game owner
1. There are four players in the physical reference game.
2. Each player has four pawns.
3. All players use the same shared numbered route.
4. The route contains spaces 1 through 25.
5. A pawn begins in its player's home.
6. A six is required to deploy a pawn from home onto space 1.
7. Rolling a six grants another roll.
8. A player may use a six to deploy another pawn rather than move a pawn already on the route.
9. Multiple pawns belonging to the same player may occupy the same numbered space.
10. Opponent pawns can be captured by landing on their space; captured pawns return to their home.
11. Friendly pawns can form a tower.
12. An opposing tower blocks movement. A six is required to pass over it.
13. An opponent cannot capture a tower.
14. A pawn reaching 25 must face the checkpoint challenge.
15. Each pawn must win its own checkpoint challenge.
16. Losing the checkpoint challenge moves the pawn backward by the checkpoint's roll.
17. A player wins only after all four of their pawns have successfully completed the checkpoint.

## Confirmed clarifications from the game owner
- If a non-six move would cross an opposing tower, the entire move is cancelled; the pawn does not move.
- Pawns belonging to different players cannot share a numbered space. Landing on an opponent's occupied space captures that pawn and returns it home.
- A six allows a pawn to pass over an opposing tower, but it cannot land on the tower's occupied space.
- If the player and checkpoint roll the same number in the final challenge, the player rolls again.
- A pawn must roll the exact number needed to reach space 25. Overshooting 25 is not allowed.

## B. Checkpoint challenge — confirmed example
Pawn arrives at 25. Checkpoint rolls 4. Player rolls 2. Player loses and moves backward from 25 to 21.

The exact order of rolls, ties, repeat attempts and whether the player's roll itself grants an extra turn must be specified.

## C. Open decisions requiring owner confirmation
### 1. Route geometry and player entry
- Does every player enter space 1 from their own visually separate home lane, then share the same 1–25 path?
- Is the path a loop or a linear route that ends at 25?
- A pawn must roll the exact number needed to reach space 25. A roll that would overshoot 25 is not a valid move for that pawn; confirm whether the player may choose another pawn or must forfeit that movement.

### 2. Tower composition
- Is a tower any two or more friendly pawns on the same space?
- Can pawns from different players share a space? If so, is that a mixed stack, a capture, or an invalid landing?
- Can a pawn join an existing friendly tower?
- Can a tower split when one pawn moves away?
- Can a tower be formed on space 25?

### 3. Tower traversal
Current understanding: an opposing pawn may pass a tower only when the die result is exactly six / the move is made with a six. A non-six move that would encounter the tower cannot pass it.
Confirm:
- Does a six permit passing any number of towers on the same move?
- Can a pawn land on the tower's space with a six? Current understanding: no; towers cannot be captured and landing on them is invalid.
- If a move would pass an opposing tower without rolling a six, the entire move is cancelled. The pawn does not move at all.
- A pawn may move closer to a tower if its destination does not require crossing it.
- A six permits passing over an opposing tower, but the pawn cannot land on the tower's occupied space.

### 4. Capture
- Pawns belonging to different players cannot occupy the same numbered space. Landing on an opponent's occupied space captures the opponent pawn and returns it to its home.
- Confirm how a destination occupied by multiple opposing pawns is resolved; mixed-player occupancy is not allowed, but the number of captures caused by one landing still needs confirmation.
- Can a pawn capture an opponent on space 1?
- Are there safe spaces?
- Can a pawn capture on space 25?

### 5. Six and extra turns
- Can a player roll consecutive sixes indefinitely?
- Is there a maximum number of consecutive sixes?
- Does rolling a six always grant an extra roll even if the player has no legal move?
- If a player deploys a pawn with a six, do they immediately roll again? Current understanding: yes.
- If a six is rolled but no legal action exists, is the extra roll retained?

### 6. Checkpoint
- Does the ambassador/checkpoint roll first every time?
- A tie means the player rolls again. The checkpoint does not win a tie.
- If the checkpoint roll is six, does it roll again?
- If the player's checkpoint roll is six, does the player roll again?
- If a pawn loses and moves backward, can it land on or capture another pawn?
- Can a checkpoint penalty move a pawn behind space 1? If so, what happens?
- Once a pawn wins, is it removed from the board and unavailable for capture?
- Does a player need an exact roll to reach 25?

### 7. Match end and player count
- Is a player eliminated if all pawns are at home and they cannot roll a six? Presumably not.
- For 2- or 3-player matches, which player positions are used?
- In Team mode, what constitutes team victory?

## D. Recommended deterministic resolution order
Subject to confirmation:
1. Validate active player and roll.
2. Generate legal actions.
3. Validate selected pawn/action.
4. Check route traversal and tower obstruction.
5. Apply movement.
6. Resolve destination occupancy and captures.
7. Resolve tower formation.
8. Resolve checkpoint entry/challenge.
9. Update pawn status and player victory.
10. Determine extra turn or next player.

## E. Required automated tests
Create unit tests for:
- Deploy only on six.
- Six grants extra roll.
- Deploying a pawn with six and then rolling again.
- Multiple friendly pawns on one space.
- Friendly tower formation and splitting.
- Opponent single-pawn capture.
- Tower cannot be captured.
- Non-six cannot pass tower.
- Six can pass tower, if confirmed.
- Invalid landing on tower, if confirmed.
- Checkpoint win.
- Checkpoint loss and backward movement.
- Four completed pawns triggers victory.
- A single completed pawn does not trigger victory.
- Match state remains deterministic after save/load.
- Same input and same initial state produce same result.

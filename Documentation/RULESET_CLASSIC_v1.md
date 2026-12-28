# Classic Ruleset v1 (DRAFT)

Status: draft for owner sign-off. Built from `03_GAMEPLAY_RULES_AND_EDGE_CASES.md` plus the owner's answers of 2026-12-24 and 2026-12-25 (two rounds). Implemented in `Game.Core`; every rule below has a matching setting in `RulesetConfig` and a test. Where this file and `03` disagree, this file is the newer one.

Legend: **CONFIRMED** = stated by the owner. **PROPOSED** = recommendation awaiting owner approval. **ASSUMED** = not yet asked or answered; implemented behind a configurable policy and easy to change.

## 1. Board
- CONFIRMED. One shared linear route, spaces 1 to 25. Every player enters at space 1.
- CONFIRMED. Layout follows the physical board (photo of 2026-12-25): a serpentine path.
  - Row 1 (bottom): 1 → 2 → 3, left to right
  - Row 2: 4 → 5 → 6 → 7, right to left
  - Row 3: 8 → 9 → 10 → 11 → 12, left to right
  - Row 4: 13 → 14 → 15 → 16 → 17, right to left
  - Row 5: 18 → 19 → 20 → 21, left to right
  - Row 6: 22 → 23 → 24, right to left
  - 25: top centre, in front of the checkpoint ("zone de tir")
  - Four player homes along the bottom edge.
- The layout is data, not code. Other board shapes and lengths can be authored later for other modes or themes without touching the rules.
- The physical board carries third-party branding. None of it is reused in the game.

## 2. Setup
- CONFIRMED. Four pawns per player, all starting at home.
- ASSUMED. 2 to 4 players; seats play in fixed order (Player 1, 2, 3, 4), Player 1 first.

## 3. Turn
1. Roll one die.
2. Choose one legal action (section 4). ASSUMED: if at least one legal action exists, the player must take one.
3. If there is no legal action, the roll is forfeited.
4. CONFIRMED. A six grants another roll, including when the six itself could not be used.
5. CONFIRMED. There is no limit on sixes. Every six grants another roll until the player rolls a different number.

## 4. Legal actions
- CONFIRMED. **Deploy**: only with a six, from home to space 1.
- CONFIRMED. **Move**: one pawn on the route moves forward by exactly the roll.
- CONFIRMED. With a six the player may freely choose between deploying and moving.
- CONFIRMED. A pawn has no legal move when:
  - the move would overshoot 25 (exact roll required), or
  - the move would land on an opposing tower, or
  - the roll is not a six and the move would cross an opposing tower.
- CONFIRMED. When a pawn has no legal move, the player picks another pawn that does. If none does and the roll is a six, a pawn may be deployed. Otherwise the roll is forfeited.
- ASSUMED. Single opposing pawns never block passing. A player's own towers never block that player.
- ASSUMED. One six may pass over any number of opposing towers.

## 5. Stacking, towers and capture
- CONFIRMED. Pawns of the same player may share a space. Two, three or four of them on one space form a tower. Pawns join and leave individually.
- CONFIRMED. Pawns of different players never share a space.
- CONFIRMED. Landing on a single opposing pawn captures it; it returns to its owner's home. This includes deploying onto space 1.
- CONFIRMED. A tower cannot be captured and cannot be landed on by opponents.
- ASSUMED. There are no safe spaces.
- CONFIRMED. Space 1 can hold a tower like any other space.
- CONFIRMED. While an opposing tower stands on space 1, a six cannot deploy a pawn. If the player has no other pawn to move, the six is simply lost (it still grants another roll).
- CONFIRMED. **Two sixes cross the gate.**
  - First six: the player chooses a home pawn to wait at the gate. Nothing moves, and the six still grants another roll. If the player instead uses that six on a pawn already on the board, no pawn is waiting.
  - Next six in the same turn: the waiting pawn leaves home and lands on space 7 (space 1 plus six), following the normal landing rules there. This six also grants another roll.
  - If the next roll is not a six, the wait is lost. A six with no pawn waiting can only start a new wait, so the player then needs yet another six.

## 6. Checkpoint duel (space 25)
- CONFIRMED. A pawn that lands exactly on 25 faces the checkpoint.
- ASSUMED. The duel is resolved immediately, within the same turn.
- CONFIRMED. The checkpoint rolls first, once. It does not re-roll on a six.
- CONFIRMED. The player then rolls. Strictly higher wins. Equal means the player rolls again against the same checkpoint number.
- CONFIRMED. Win: the pawn is completed and leaves the board.
- CONFIRMED. Loss: the pawn moves back by the checkpoint's number (to a space between 19 and 24).
- Penalty landing:
  - CONFIRMED. On the player's own pawn or pawns: it joins them and forms a tower.
  - CONFIRMED. On a single opposing pawn: that pawn is sent home and the penalised pawn stays.
  - CONFIRMED. On an opposing tower: the penalised pawn is placed one space behind the tower (so the penalty becomes one more). If that space is also an opposing tower, one further back again.
- ASSUMED. Dice rolled inside the duel never grant extra turns. If the pawn reached 25 using a six, that six still grants its extra roll after the duel.

## 7. Victory
- CONFIRMED. The first player to complete all four pawns wins.
- ASSUMED. In matches with more than two players, play may continue for remaining places (option, off by default).

## 8. Known properties (not rules)
- A checkpoint roll of 6 cannot be beaten; the pawn always returns to 19.
- Overall duel win chance is 50% (simulation: 49.8% to 50.3%).
- Simulated match length, 1000 matches each, bots that play sensibly (run "Project > Run Balance Simulation" in Unity to refresh):

| Players | Median turns | Median rolls | 90% finish within (rolls) | Captures per match |
|---|---|---|---|---|
| 2 | 118 | 141 | 201 | 6.6 |
| 3 | 200 | 241 | 345 | 16.6 |
| 4 | 309 | 372 | 517 | 30.0 |

- About 4 in 10 rolls are forfeited (no legal move), mostly while waiting for a six or an exact number.
- In 4-player matches the first seat won 27.6% and the last seat 21.4% (25% would be even).
- No simulated match stalled.

## Dice: help for a stuck player — CONFIRMED (owner, 2026-12-25)

Every movement roll is a plain die, except: when the player about to roll could move with nothing but a six, the chance of a six is 1 in 3 instead of 1 in 6. The rule depends only on the board position, applies equally to every player and bot. It is not announced on screen (owner decision, 2026-12-25). Checkpoint and duel rolls are always plain. A "three tries per turn" rule was considered and rejected by the owner.

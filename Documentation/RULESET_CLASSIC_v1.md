# Classic Ruleset v1 (DRAFT)

Status: draft for owner sign-off. Built from `03_GAMEPLAY_RULES_AND_EDGE_CASES.md` plus the owner's answers of 2026-12-24 and 2026-12-25. Where this file and `03` disagree, this file is the newer one.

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
5. PROPOSED. Six limit: a player may roll at most three times in one turn. The third six is played normally but grants no further roll.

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
- PROPOSED. **Space 1 rule:** a player cannot deploy while one of their own pawns is still on space 1. Space 1 therefore never holds a tower, and the entry space can never be locked against other players.

## 6. Checkpoint duel (space 25)
- CONFIRMED. A pawn that lands exactly on 25 faces the checkpoint.
- ASSUMED. The duel is resolved immediately, within the same turn.
- CONFIRMED. The checkpoint rolls first, once. It does not re-roll on a six.
- CONFIRMED. The player then rolls. Strictly higher wins. Equal means the player rolls again against the same checkpoint number.
- CONFIRMED. Win: the pawn is completed and leaves the board.
- CONFIRMED. Loss: the pawn moves back by the checkpoint's number (to a space between 19 and 24).
- Penalty landing:
  - ASSUMED. On the player's own pawns: it stacks.
  - CONFIRMED (interpretation to verify). On a single opposing pawn: that pawn is captured and returns home.
  - PROPOSED. On an opposing tower: the penalised pawn keeps moving back one space at a time until it reaches a space not held by an opposing tower, then resolves that space normally.
- ASSUMED. Dice rolled inside the duel never grant extra turns. If the pawn reached 25 using a six, that six still grants its extra roll after the duel.

## 7. Victory
- CONFIRMED. The first player to complete all four pawns wins.
- ASSUMED. In matches with more than two players, play may continue for remaining places (option, off by default).

## 8. Known properties (not rules)
- A checkpoint roll of 6 cannot be beaten; the pawn always returns to 19.
- Overall duel win chance is 50%.
- Match length will be measured by simulation before any tuning.

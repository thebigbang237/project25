# 02 — Game Design Document (GDD)

## 1. Game overview
Genre: social, turn-based, multiplayer pawn-racing / strategy board game.
Platforms: Android and iOS.
Engine: Unity.
Art pipeline: Blender plus Unity materials, lighting, animation and VFX.
Player count: target 2–4 players, subject to mode-specific configuration.
Classic board: one shared route containing 25 numbered spaces.

## 2. Classic mode — canonical concept
All players use the same numbered route. Each player owns four pawns that begin in that player's home area. A player needs a six to deploy a pawn onto space 1. A six grants another turn. Players move pawns along the shared route toward space 25.

Players may:
- Deploy a new pawn when eligible.
- Move one of their pawns already on the route.
- Stack their own pawns on the same space.
- Capture an opponent pawn by landing on it, returning the captured pawn to its home.
- Form towers from multiple friendly pawns. Towers block opposing movement under the tower rule.

Space 25 is a checkpoint, not an automatic finish. Each pawn reaching it must face a checkpoint/ambassador challenge. If the pawn loses, it moves backward by the checkpoint's roll. A pawn that wins the challenge is completed/removed from the active route. A player wins only after all four of their pawns have successfully completed the checkpoint.

## 3. Player turn loop
1. Confirm active player and available actions.
2. Player rolls the die.
3. Resolve whether the roll grants an extra turn (six).
4. Present legal pawn actions.
5. Player chooses a legal action.
6. Rules engine validates and applies the move.
7. Resolve pass-through, landing, capture, tower and checkpoint effects in the agreed order.
8. Animate the resulting state.
9. If the roll was six, grant the additional roll subject to the agreed six-chain policy; otherwise advance to next player.
10. Check win condition and update match state.

The game state must be updated by rules logic, not by animation completion.

## 4. Five planned modes
### Classic
The original physical rules. This is the reference mode and the source of truth for the core engine.

### Speed
Shorter sessions using a separately documented configuration (for example fewer pawns, shorter route, or adjusted turn timer). Do not select final values without playtesting. Preserve the recognizable movement/capture identity.

### Team
Two teams of two. Define teammate interaction, shared victory conditions, whether teammates can stack, and whether captures affect allies before implementation. These are OPEN DECISIONS.

### Survival
A challenge mode with constrained resources, hazards or escalating objectives. It must remain fair and understandable. Specify all hazards and failure conditions before coding.

### Boss
A mode that makes the final checkpoint a featured encounter against a boss/AI opponent, potentially with multiple challenge patterns. The Classic checkpoint duel remains the baseline; boss-specific rules must be separately configured.

## 5. Social experience
Launch target:
- Private room creation and join code.
- Friend invite/share link where supported.
- Quick emotes/reactions.
- Predefined safe chat phrases.
- Mute, block and report controls.
- Rematch with same group.
- Spectating only if it does not compromise match integrity.

Free-form text and voice chat can be deferred until moderation, reporting and operational support are ready.

## 6. Progression
- Player profile, avatar and display name.
- XP and levels.
- Match history and statistics.
- Achievements.
- Cosmetic inventory.
- Seasonal leaderboard and optional cosmetic reward track.

Progression should reward participation and skill without altering dice odds or giving competitive gameplay advantages.

## 7. UX principles
- The active player is always obvious.
- Legal moves are clearly highlighted.
- Invalid moves explain why they are invalid.
- A player can understand the board without relying on color alone; use icons, outlines and player labels.
- Animations are skippable or shortened where appropriate.
- Reconnection must restore the authoritative match state.
- Tutorial teaches by letting the player perform actions, not by presenting a wall of text.

## 8. Accessibility and device constraints
- Readable labels and strong contrast.
- Color-blind-safe player differentiation.
- Adjustable music and sound effects.
- Reduced motion option.
- Haptics can be disabled.
- UI safe areas for notches and different aspect ratios.
- Performance presets for low, medium and high device tiers.
- Avoid tiny tap targets and excessive screen clutter.

## 9. Ethical and competitive principles
- Dice outcomes must be fair and not secretly adjusted.
- No pay-to-win items.
- Ads must not interrupt a player's turn or determine match outcomes.
- Matchmaking should aim for reasonable skill/latency fit, not covertly engineer wins or losses.
- Provide transparent rules and clear purchase disclosures.

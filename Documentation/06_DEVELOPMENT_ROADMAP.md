# 06 — Development Roadmap

The release vision is ambitious. The roadmap sequences implementation so every milestone leaves the project in a testable state. Dates should be estimated only after a short technical spike and asset-production assessment.

## Milestone 0 — Project discovery and rule lock
Deliverables:
- Confirm all open gameplay decisions.
- Draw an exact top-down route map and coordinate system from the physical board.
- Define Classic ruleset version 1.
- Select Unity LTS and target device baseline.
- Confirm game name search/ownership and IP review.
Exit criteria:
- No unresolved rule that blocks the Classic rules engine.
- Owner signs off on rules and route map.

## Milestone 1 — Playable rules prototype
Deliverables:
- Logical board and 25-space path.
- Four players and four pawns each.
- Dice interface with deterministic test results.
- Deployment, movement, six extra roll.
- Captures and towers.
- Checkpoint challenge.
- Win condition.
- Automated unit tests.
Exit criteria:
- Complete matches can be played with primitive visuals.
- Rules tests pass.
- Replays produce identical state transitions for identical inputs/results.

## Milestone 2 — Premium Classic vertical slice
Deliverables:
- Finalized visual direction and UI kit.
- Classic floating-board environment.
- Dice, pawns, towers, checkpoint gate.
- Core animation and sound.
- Main menu, tutorial and match HUD.
- Performance settings.
Exit criteria:
- A polished, complete local match works on representative Android and iOS devices.
- Board remains readable and responsive.

## Milestone 3 — AI opponents and all mode rules
Deliverables:
- AI difficulty levels based on legal-action evaluation, not hidden dice manipulation.
- Speed ruleset.
- Team ruleset.
- Survival ruleset.
- Boss ruleset.
- Mode-specific tutorials and balancing configuration.
Exit criteria:
- Each advertised mode has written rules, tests, a complete playable loop and balanced playtest results.

## Milestone 4 — Online multiplayer foundation
Deliverables:
- Authentication/session.
- Private room creation/join.
- Server-authoritative turn and dice.
- State synchronization.
- Disconnect/reconnect.
- Rematch.
- Basic matchmaking.
Exit criteria:
- Complete matches work across two physical devices on both mobile platforms.
- Client cannot force illegal moves or dice results.
- Network interruption tests pass.

## Milestone 5 — Social and progression
Deliverables:
- Profiles and avatars.
- XP/levels and achievements.
- Match history and statistics.
- Leaderboards.
- Quick reactions and predefined chat.
- Mute/block/report.
Exit criteria:
- Progression persists correctly.
- Safety controls work.
- Social features do not obstruct match flow.

## Milestone 6 — Worlds, cosmetics and seasons
Deliverables:
- Additional board environments.
- Dice/pawn/avatar cosmetics.
- Inventory and entitlement system.
- Seasonal leaderboard and reward configuration.
- Daily/weekly challenges.
Exit criteria:
- Cosmetic content cannot affect competitive rules.
- Season reset/reward logic is tested.
- Asset loading and memory use remain acceptable.

## Milestone 7 — Monetization and business readiness
Deliverables:
- Optional rewarded ads, if suitable.
- Cosmetic purchases and receipt validation.
- Store disclosures and refund handling.
- Privacy policy, terms, support process and account deletion.
- Analytics dashboards.
Exit criteria:
- Purchases are secure and restore correctly.
- Ads do not interrupt active turns.
- No pay-to-win mechanics.

## Milestone 8 — Beta and launch
Deliverables:
- Closed beta across Android and iOS.
- Device/performance matrix.
- Load and network testing.
- Localization and accessibility review.
- Store screenshots, trailer and descriptions.
- Incident response and customer support plan.
Exit criteria:
- No release-blocking crashes or known critical fairness bugs.
- Match completion, reconnect and server capacity meet agreed targets.
- Store compliance review completed.

## Work breakdown approach
Every task sent to Claude should contain:
- Context and source documents.
- One specific objective.
- Files/systems allowed to change.
- Acceptance criteria.
- Tests to add/run.
- Explicit non-goals.
- Requirement to summarize changed files and unresolved risks.

Do not ask an agent to implement several unrelated milestones in one prompt.

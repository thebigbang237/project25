# 05 — Technical Architecture

## Architecture principles
1. Rules are deterministic, testable and independent of Unity scene objects.
2. Presentation never decides game outcomes.
3. Online matches are server-authoritative.
4. All modes use a shared rules engine with explicit configuration/policies.
5. Save/reconnect uses serializable game state, not scene snapshots.
6. Prefer simple, maintainable systems over premature microservices.
7. Keep client secrets out of the shipped app.

## Unity client
Recommended baseline:
- Unity LTS version selected at project kickoff and pinned for the project.
- C#.
- Input System package.
- TextMeshPro/UI Toolkit or uGUI selected consistently.
- Addressables only where they provide clear asset-delivery value.
- ScriptableObjects for authored mode, board, cosmetic and presentation configuration.
- Unity Test Framework for EditMode/PlayMode tests.

Do not upgrade Unity or packages casually during active milestones.

## Suggested code boundaries
### Core / domain (plain C# where practical)
- GameState
- PlayerState
- PawnState
- TurnState
- DiceResult
- BoardDefinition
- GameModeConfig
- GameAction
- GameEvent
- RulesEngine
- LegalActionGenerator
- CheckpointResolver
- WinConditionEvaluator

### Presentation
- BoardView
- PawnView
- DiceView
- CameraDirector
- AnimationController
- VfxController
- AudioController
- HUD presenters

### Application
- MatchController
- LobbyController
- ProfileController
- InventoryController
- ProgressionController

### Networking
- NetworkSession
- MatchTransport
- ServerCommandClient
- StateReplicator
- ReconnectCoordinator

## Rules engine
Use pure functions or controlled state transitions:
- Input: current state + player action + authoritative random result.
- Output: new state + emitted domain events + validation result.
- No direct Transform, Rigidbody, Animator, UI or network calls inside core rules.
- Store pawn location as a logical board position/status, not a Unity world coordinate.
- Presentation maps logical positions to world positions.

Suggested pawn status:
- Home
- OnRoute
- AtCheckpointChallenge
- Completed

Suggested state must include:
- Match ID and ruleset version.
- Mode ID/config version.
- Players and turn order.
- Pawn statuses and logical positions.
- Active player.
- Turn/roll sequence.
- Pending checkpoint challenge.
- Match phase.
- Randomness metadata needed for server verification/audit.
- State version/sequence number.

## Randomness and dice
- Offline: use a suitable random source behind an interface, enabling deterministic tests with seeded/fake results.
- Online: server generates authoritative dice outcomes using a cryptographically secure server-side random source.
- Client requests a roll; server validates turn and returns result plus state version.
- Client animates a die to visually show the server result.
- Never trust client-supplied dice outcomes or pawn positions.
- Never secretly alter outcomes based on spend, engagement or player status.

## Multiplayer options
Evaluate and prototype before committing:
- Photon Fusion / Photon services.
- Unity Multiplayer Services / Netcode for GameObjects with suitable hosting/relay architecture.
- A custom authoritative service if requirements and operating costs justify it.

Decision criteria:
- Mobile support and iOS/Android parity.
- Server authority and cheat resistance.
- Reconnect and session recovery.
- Matchmaking/private rooms.
- Hosting regions and latency for target audiences, including Africa.
- Concurrent-user pricing and operational complexity.
- Persistence and observability.
- Vendor lock-in and migration path.

Do not assume a networking SDK automatically solves authoritative game rules, matchmaking, chat moderation or persistence.

## Backend
A small modular backend is sufficient initially:
- Authentication and account identity.
- Player profile.
- Matchmaking/lobby coordination.
- Match metadata and results.
- Progression and inventory.
- Leaderboards.
- Season configuration.
- Purchase receipt validation (only when monetization is introduced).
- Moderation/reporting records.

A Node.js/NestJS API and PostgreSQL are reasonable candidates given the developer's existing experience, but choose based on the multiplayer provider and operational needs. Avoid creating microservices before scale requires them.

## Persistence
Persist:
- Account/profile.
- Inventory and entitlements.
- Progression and achievements.
- Match history/results.
- Season standings.
- Reports and moderation actions.
For active matches, use authoritative server state with versioned snapshots/event log sufficient for reconnect and recovery.

## Security and fair play
- Validate every command server-side.
- Enforce turn order, legal moves, mode configuration and match phase.
- Rate-limit account and lobby operations.
- Use authenticated sessions and secure transport.
- Do not embed server credentials in client.
- Add basic abuse reporting and moderation before open chat.
- Keep purchase validation server-side.
- Log suspicious impossible actions without automatically banning on a single signal.

## Observability
Track client crashes, frame rate, memory, load times, network latency, disconnects, reconnect outcomes, match completion, invalid action attempts and backend errors. Avoid collecting unnecessary personal data.

## Testing
- Unit tests for every rules edge case.
- Property/state-machine tests for legal transitions.
- Deterministic replay tests.
- Multiplayer integration tests with latency and disconnect simulation.
- Device matrix tests for iOS and Android.
- Performance profiling on lower/mid-range devices.
- Store build and purchase sandbox tests before release.

## Build and release
- Separate Development, Staging and Production environments.
- CI build for Android and iOS.
- Versioned ruleset and backend API.
- TestFlight and Google Play internal testing before public rollout.
- Crash reporting and staged rollout.
- Privacy policy, terms, account deletion and age-appropriate safety review before launch.

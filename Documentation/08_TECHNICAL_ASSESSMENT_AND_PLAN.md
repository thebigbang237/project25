# 08 — Technical Assessment and Implementation Plan

Date: 2026-12-24. Status: **awaiting owner approval**. Nothing in the Unity project has been changed.
"Project 25" is treated as a codename throughout; nothing below bakes the name into code, bundle IDs or assets.

Scope of inspection: all eight files in `Documentation/`, the Unity project in `Game/Project25/` (ProjectSettings, Packages, Assets, quality and URP assets), and the git repository state. Not inspected: the Unity Hub install folder (outside the connected folder), so installed platform modules are unverified.

---

## 1. Current project status

| Area | Finding |
|---|---|
| Unity version | 6000.0.66f2 (Unity 6.0 LTS) |
| Render pipeline | URP 17.0.4, "URP blank" template. Two quality levels: Mobile and PC. Android and iOS default to Mobile. |
| Mobile URP asset | Render scale 0.8, MSAA off, HDR on, 1 shadow cascade, 1024 shadow map, soft shadows off, SRP Batcher on. Sensible starting point. |
| Color space / input | Linear. New Input System only. |
| Android player | IL2CPP, ARM64 only, min SDK 23. Correct for Play Store. |
| iOS player | Minimum iOS 13.0. |
| Identity | Company `DefaultCompany`; bundle IDs still the template's (`com.UnityTechnologies.com.unity.template.urpblank`). Version 0.1.0. |
| Orientation | Auto-rotate, all four orientations allowed. No decision made yet. |
| Assets | Template content only: `SampleScene`, `TutorialInfo/`, `Readme.asset`, `InputSystem_Actions`, URP settings. No game code, no assembly definitions, no tests. |
| Packages present | URP, Input System 1.17.0, uGUI 2.0.0, Test Framework 1.6.0, Timeline, Visual Scripting, AI Navigation, Multiplayer Center, Version Control (collab-proxy), Rider and Visual Studio integrations, plus every built-in module. |
| Git | Initialised on `main`, **zero commits**, no remote. `.gitignore` has three lines (`Library/`, `Temp/`, `Obj/`). No `.gitattributes`, no Git LFS. |
| Other folders | `Art/`, `Audio/`, `Builds/`, `Research/` exist and are empty. |

### Configuration issues found
1. **Unity 6.0 LTS is past its standard support window.** Unity lists 6.0 LTS as supported through October 2026 and 6.3 LTS through December 2027. The project is empty, so moving to 6.3 LTS now costs almost nothing; moving later costs real time.
2. **`.gitignore` is incomplete.** `Logs/`, `UserSettings/`, generated `*.csproj` / `*.slnx`, `.vs/`, `Builds/` output and Blender backup files (`*.blend1`) would all be committed.
3. **No Git LFS.** `.blend`, `.fbx`, textures and audio will bloat the repository quickly without it.
4. **Template identity values** (company, bundle ID) must be replaced before any device build. A placeholder reverse-domain ID is fine until the name is final; the bundle ID only becomes permanent on first store upload.
5. ~~iOS quality default is unset~~ Correction (2026-12-25): iOS already defaults to the Mobile quality level; no change needed.
6. **Documentation drift.** `03` still lists as open several items the owner has since confirmed (exact roll to 25, tie handling, tower landing). `README_FIRST` shows `Assets/` at the repository root while the project actually lives in `Game/Project25/`. `07` says to create a clean Unity project, which already exists.
7. **iOS builds need macOS and Xcode.** This machine is Windows. Simultaneous Android and iOS launch needs either a Mac or a cloud macOS build service. Not urgent for Milestone 1, but it should be decided before Milestone 2 device testing.

---

## 2. Recommended Unity configuration

- **Editor:** upgrade to the latest Unity 6.3 LTS patch and pin it. Install Android Build Support (with SDK/NDK/OpenJDK) and iOS Build Support modules.
- **Render pipeline:** stay on URP, Forward rendering. Keep one Mobile asset as the baseline; later add Low / Medium / High mobile tiers instead of the PC tier.
- **Mobile baseline:** HDR off on the Low tier, render scale 0.8 to 1.0 by tier, baked lighting plus one realtime directional light, single shadow cascade, post-processing limited to cheap colour grading and vignette. Frame-rate target selectable 30 / 60.
- **Scripting:** IL2CPP, ARM64, .NET Standard 2.1, managed stripping Medium (raised after testing).
- **Android:** min SDK raised to 24 or 25 unless very old devices matter; target SDK set to "highest installed". Play Store requires a recent target API level.
- **UI:** uGUI + TextMeshPro for all in-match and menu UI. It is already installed and is the lowest-risk option for world-space elements and animation. Pick one system and do not mix.
- **Orientation:** owner decision (see questions). Recommendation is portrait-locked.
- **Editor settings:** keep Force Text serialization and Visible Meta Files (already set).

---

## 3. Recommended folder architecture

Repository (unchanged at the top level):

```text
D:\Project25\
  Documentation\        specs, this assessment, later a RULESET_CLASSIC_v1.md
  Art\                  Blender sources, references, exports (Git LFS)
  Audio\                source audio (Git LFS)
  Research\
  Builds\               ignored by git
  Game\Project25\       Unity project
```

Inside the Unity project:

```text
Assets/_Project/
  Art/            Models, Materials, Textures, VFX, Animations
  Audio/
  Prefabs/
  Scenes/         Boot, MainMenu, Match, Sandbox_Greybox
  ScriptableObjects/   Boards, Modes, Themes
  Settings/       URP assets, volume profiles, input actions
  Scripts/
    Core/           asmdef: Game.Core          (no UnityEngine reference)
    Application/    asmdef: Game.App           (match flow, AI, local session)
    Presentation/   asmdef: Game.Presentation  (board, pawn, dice, camera, VFX, audio)
    UI/             asmdef: Game.UI
    Networking/     asmdef: Game.Networking    (empty until Milestone 4)
    Editor/         asmdef: Game.EditorTools
  Tests/
    EditMode/       asmdef: Game.Core.Tests
    PlayMode/       asmdef: Game.PlayMode.Tests
```

Key points:
- **`Game.Core` has "No Engine References" switched on.** The compiler then enforces the rule that rules logic never touches Unity objects, and the same code can later run inside a .NET server unchanged.
- Dependency direction is one way: Core ← Application ← Presentation / UI. Networking depends on Core and Application only.
- Assembly and namespace names are codename-neutral (`Game.*`), so the final brand never requires a code rename.

### Core design (Milestone 1)
- `GameState` (immutable snapshot, serialisable, versioned), `PlayerState`, `PawnState` (Home / OnRoute / Completed + logical space).
- `RulesetConfig`: board length, pawns per player, deploy value, and **one explicit policy field per open decision** (six-chain limit, tower definition, multi-tower pass, checkpoint penalty landing, and so on). Unresolved policies have no default; a test fails until the owner sets them.
- `LegalActionGenerator` returns every legal action for a roll plus a reason for every illegal one (the GDD requires invalid moves to explain themselves).
- `RulesEngine.Apply(state, action, roll) → (newState, events[])`. Events (`PawnMoved`, `PawnCaptured`, `TowerFormed`, `CheckpointRolled`, …) are what the presentation layer animates.
- `IRandomSource` with seeded and scripted implementations for tests and replays.

---

## 4. Required packages

**Keep:** URP, Input System, uGUI (includes TextMeshPro), Test Framework, Visual Studio integration, Timeline (useful for the checkpoint duel sequence).

**Add for Milestone 1:** none.

**Add later, each with separate approval:** Cinemachine (camera framing, Milestone 2), a tween library or a small in-house one (Milestone 2), Addressables (only when multiple themes exist), Localization (French and English at minimum), networking stack (Milestone 4), crash reporting and analytics (before beta).

**Recommended removals (optional, low risk, reversible):** Visual Scripting, AI Navigation, Multiplayer Center, Version Control/collab-proxy (git is in use), Rider integration if only VS Code / Visual Studio is used. Unused built-in modules (Cloth, Terrain, Vehicles, VR, XR, Wind, Tilemap, Physics 2D) can be disabled later to reduce build size.

Note for VS Code: the Unity extension for VS Code works through the Visual Studio Editor package, which is already installed.

---

## 5. Gameplay specification review

### 5.1 Rules treated as confirmed (after the latest clarifications)
Deploy on six to space 1. Six grants another roll. Friendly pawns stack. Different players never share a space; landing on an opponent captures. Towers cannot be captured. A non-six move that would cross an opposing tower is cancelled entirely. A six passes over an opposing tower but cannot land on it. Exact roll needed for 25. On overshoot the player may use another route pawn with a legal move; failing that a six may deploy; failing that the movement is forfeited and the normal extra-turn rule applies. Checkpoint rolls once per challenge even on a six; on a tie the player rolls again. Losing moves the pawn back by the checkpoint's roll. Four completed pawns win.

### 5.2 Consequences worth knowing before locking the rules
These follow directly from the confirmed rules. They are observations, not proposed rule changes.

1. **A tower on space 1 locks every opponent out of the board.** Deployment lands on space 1, and nobody may land on an opposing tower. While a tower sits on space 1, no other player can deploy at all. A player with all pawns at home has no way to break it. This needs an explicit ruling.
2. **A checkpoint roll of 6 cannot be beaten.** The player can only tie (and re-roll against the same 6) or lose. The pawn is certain to go back to space 19.
3. **The checkpoint is exactly a 50% duel overall.** With ties re-rolled, the win chance is (6 − c)/5 for checkpoint roll c, which averages to 50%. Each player needs four wins, so about eight attempts on average, and every failed attempt needs an exact roll to get back. Classic matches may run long for mobile. This should be measured by simulation in Milestone 1 before any tuning is discussed.
4. **"Can a penalty push a pawn behind space 1?"** cannot happen in Classic: the worst case is 25 − 6 = 19. The question only matters for modes with shorter routes.
5. **If a tower is "any two or more friendly pawns"**, then a space holding several opposing pawns is always a tower, and the open question about multi-pawn captures disappears.
6. **If the checkpoint duel resolves the moment a pawn arrives**, no pawn ever rests on 25, so "capture on 25" and "tower on 25" also disappear.

### 5.3 Contradictions and ambiguities
- **"Cancelled" versus "illegal".** The tower rule says a blocked move "is cancelled; the pawn does not move". The overshoot rule lets the player pick another pawn. It is unclear whether a tower-blocked pawn is simply not selectable (player picks another pawn) or whether choosing it wastes the turn.
- **Overshoot wording reads like a priority order** (other route pawn first, deployment only if none). Rule A8 says a six can always be used to deploy. These need reconciling.
- **Forced moves.** Nothing says whether a player with a legal move must take one.
- **Checkpoint order.** The example has the checkpoint rolling first; `03` still lists this as open.
- **Win condition of the duel.** The example implies the player needs a strictly higher roll. Not stated outright.

The complete list of decisions needed is in section 9.

---

## 6. Potential technical risks

| Risk | Why it matters | Mitigation |
|---|---|---|
| Scope of first release | Five modes, online, AI, progression, seasons, cosmetics and moderation is a large-studio scope for a small team. | Keep the vision, but ship in stages: soft launch with Classic, AI, pass-and-play and private rooms; add modes as updates. Owner decision. |
| Unresolved rules | Blocks the rules engine and every test. | Lock a written `RULESET_CLASSIC_v1.md`; anything still open sits behind a policy flag. |
| Match length | See 5.2 item 3. Long matches hurt completion rate. | Monte Carlo simulation harness in Milestone 1; data drives Speed mode. |
| Networks and devices in target markets | Entry-level Android phones with 2–3 GB RAM, unstable and expensive mobile data. | Low tier from day one, small download size budget, tiny turn messages, long reconnect grace, bot takeover for absent players. |
| Server authority | Common networking SDKs are built for real-time games and do not provide authoritative rules by themselves. | Because `Game.Core` is engine-free C#, a small .NET match server can run the exact same rules assembly. Evaluate against Photon / Unity services at Milestone 4. A NestJS match server would mean rewriting and double-maintaining the rules in TypeScript; NestJS remains a good fit for profiles, inventory and leaderboards. |
| iOS pipeline | No Mac on this machine. | Decide Mac versus cloud build before Milestone 2 exit. |
| Art production | Premium stylised 3D for five worlds is the largest single cost. | Greybox first; lock one Classic environment; themes are data-driven reskins. |
| Dice trust | "The dice are rigged" is the most common complaint in this genre. | Server RNG, visible per-match dice statistics, auditable event log. |
| Unity version drift | See section 1. | Upgrade now, then freeze. |
| Naming / IP | Name not final. | Codename-neutral code and placeholder bundle ID until cleared. |

---

## 7. Suggested improvements (proposals, not rules)

1. **Pass-and-play on one phone.** The Milestone 1 engine already supports it. It costs no data, matches how the physical game is played, and is the fastest way to playtest.
2. **Simulation harness.** Run thousands of automated matches in the editor to report match length, turn counts, lockout frequency and first-player advantage. Rule discussions become evidence-based.
3. **Make the checkpoint duel the signature moment.** Camera push-in, a characterful Ambassador, a held beat before the reveal, and a visible "need more than N" indicator. No rule change.
4. **Move preview.** Tapping a pawn shows the destination and the outcome (capture, stack, blocked and why, checkpoint).
5. **Turn timer with auto-move and bot takeover** for absent or disconnected players, so one drop never kills a four-player match.
6. **Transparent dice.** Per-match roll distribution visible to all players.
7. **Replays and shareable highlights.** The deterministic event log makes this nearly free and suits social sharing.
8. **French and English from the start**, with strings externalised from the first UI screen.
9. **Staged release** as described in the risk table.

---

## 8. First development milestone

### Step 0 — Project hygiene (about half a day, after approval)
- Complete `.gitignore`, add `.gitattributes` with Git LFS rules.
- Upgrade the editor to 6.3 LTS if approved.
- Create the `_Project` folder skeleton and assembly definitions.
- Remove template leftovers (`TutorialInfo/`, `Readme.asset`); rename `SampleScene`.
- Set company name, placeholder bundle ID, orientation, iOS quality default.
- Remove approved unused packages.
- First commit.

### Milestone 0 close-out — Rule lock
- Owner answers section 9.
- Write `Documentation/RULESET_CLASSIC_v1.md` and update `03` so the documents agree.
- Owner supplies the physical board's top-down route layout (photo or sketch).

### Milestone 1 — Playable rules prototype
1. Core state model, ruleset config and policies.
2. Legal action generation with reasons for illegal moves.
3. Movement, deployment, six extra roll, captures, towers.
4. Checkpoint duel.
5. Win condition, turn order, 2–4 players.
6. Serialisation and deterministic replay.
7. Unit tests for every item in `03` section E, plus the clarified rules.
8. Simulation harness and a short balance report.
9. Greybox scene: primitive board, pawns and die, tap to roll and move, pass-and-play.

Exit criteria (from the roadmap): complete matches playable with primitive visuals, all rules tests passing, identical replays for identical inputs.

Explicitly out of scope: final art, AI opponents, networking, other modes, menus.

---

## 9. Questions requiring owner approval

### A. Setup
- A1. Upgrade to Unity 6.3 LTS now?
- A2. Portrait-locked, landscape-locked, or both?
- A3. Company name and a placeholder bundle ID (for example `com.<company>.p25`)?
- A4. Approve the folder structure and assembly layout in section 3?
- A5. Remove unused packages listed in section 4?
- A6. Approve `.gitignore` / Git LFS setup and a first commit? Is there a remote (GitHub) to push to?
- A7. Minimum device target: Android version and RAM floor?
- A8. Is a Mac available for iOS builds, or should a cloud build service be planned?
- A9. Add pass-and-play and the simulation harness to Milestone 1?
- A10. Staged release, or hold everything for one large launch?

### B. Rules (Classic)
- B1. Is a tower any two or more friendly pawns on one space? Can pawns join and leave freely, each moving individually?
- B2. Tower on space 1: is it allowed, and if so can opponents still deploy?
- B3. Deploying onto space 1 when a single opposing pawn is there: capture?
- B4. Is a tower-blocked move simply not selectable (choose another pawn), or does attempting it lose the turn?
- B5. With a six, may the player always choose between deploying and moving, including after an overshoot?
- B6. If a legal move exists, must the player take one?
- B7. Can one six pass over several opposing towers?
- B8. Do single opposing pawns ever block passing? (Assumed no.)
- B9. Are there any safe spaces?
- B10. Consecutive sixes: unlimited, or capped (and what happens at the cap)?
- B11. Does a six still grant the extra roll when no legal action exists?
- B12. Checkpoint: does the checkpoint always roll first, and does the player need a strictly higher number?
- B13. Is the duel resolved immediately on arrival, in the same turn?
- B14. Does a six rolled by the player during the duel grant an extra turn? Does the six that carried the pawn to 25 still grant its extra roll afterwards?
- B15. Checkpoint penalty landing on a single opposing pawn: capture? Landing on an opposing tower: what happens? Landing on own pawns: stack?
- B16. Is the route a straight line from 1 to 25 with all players entering at space 1?
- B17. With 2 or 3 players, any change other than fewer seats? Who goes first, and in what order?

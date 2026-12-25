# Game Project Blueprint — Read This First

## Project status
This is the initial product and production blueprint for an independent 3D multiplayer mobile board game based on the user's physical 25-space game. The working title is **Project 25**; it is a placeholder, not a final brand name.

## Product decisions already made
- Independent game/IP, not a BetMomo-branded product.
- Android and iOS are simultaneous launch targets.
- Unity + C# for the game; Blender for original 3D assets.
- Preserve the original physical game's core rules in Classic mode.
- Ambitious first public release: polished visuals and all five planned modes are part of the product target.
- Use AI coding assistants, but keep architecture, specifications, code review, testing and release decisions under human control.

## Read in this order
1. `01_PRODUCT_VISION.md`
2. `02_GAME_DESIGN_DOCUMENT.md`
3. `03_GAMEPLAY_RULES_AND_EDGE_CASES.md`
4. `04_VISUAL_DIRECTION.md`
5. `05_TECHNICAL_ARCHITECTURE.md`
6. `06_DEVELOPMENT_ROADMAP.md`
7. `07_CLAUDE_PROJECT_INSTRUCTIONS.md`

## Important rule
Do not let an AI assistant silently invent missing rules. Items marked **OPEN DECISION** must be resolved with the game owner before implementation. Until then, isolate the rule behind a configurable policy and write tests for the agreed behaviour.

## Suggested local project structure
```text
Project25/
  Assets/
    _Project/
      Art/
      Audio/
      Materials/
      Prefabs/
      Scenes/
      Scripts/
        Core/
        Rules/
        Presentation/
        Networking/
        UI/
      ScriptableObjects/
      Tests/
  Packages/
  ProjectSettings/
  Documentation/
```

## Definition of a good first release
A player can install the game on a supported Android or iOS device, understand it quickly, play a complete and fair match in each advertised mode, play online with friends or matched players, recover sensibly from interruptions, and enjoy a polished visual/audio experience without requiring a flagship phone.

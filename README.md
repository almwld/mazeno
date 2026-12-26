# Luminary Maze — Twilight Gardens

**Target engine: Unreal Engine 5.6 (C++).** Luminary Maze is being migrated to a high-fidelity third-person fantasy maze adventure for Android ARM64. The intended experience features dense twilight gardens, a blue-armored hero, a horned guardian, collectible crystals, a magical exit, and cinematic lighting.

## Unreal Engine 5 project

The Unreal project descriptor is `LuminaryMazeUE5.uproject`. Its initial C++ foundation is under `Source/LuminaryMazeUE5/` and currently includes:

- Unreal Engine 5.6 game and editor targets.
- A runtime game module and game mode.
- A procedural 21×21 DFS maze generator.
- Instanced ground and hedge-wall geometry to reduce draw-call overhead.
- A player start placed at the maze entrance.

**Migration status:** this is the initial engine foundation, not a finished or device-tested game. Character animation, guardian AI, combat/chase tuning, crystal collection, gate logic, HUD, touch controls, art assets, audio, performance profiling, and Android packaging still need to be implemented and validated in Unreal.

## Android build requirements

Unreal Android packaging requires a compatible installed Unreal Engine version, its Android platform support, and the matching Android SDK/NDK/JDK toolchain. A normal GitHub-hosted runner does not include Unreal Engine. The Android pipeline must run on a licensed, provisioned Unreal-capable build machine or a compatible managed build service. Do not treat the previous Godot export as an Unreal build.

## Godot fallback

The previous Godot project remains under `godot/` as a preserved fallback and reference until the Unreal project can be built and tested on Android. Its existing APK is not an Unreal Engine build.

## Original game direction

- Third-person fantasy maze adventure, not an open-world city.
- 21×21 procedural hedge maze, growing difficulty, and stage progression.
- Blue/silver hero with a glowing chest star and cape.
- Dark armored horned guardian that hunts the player.
- Cyan/purple crystals, lantern-lit garden paths, and a sealed exit portal.
- Mobile touch movement, camera, jump, dodge, HUD, minimap, win/loss and retry flow.

See [the Unreal migration plan](Documentation/UNREAL_MIGRATION.md) for implementation order and build constraints.

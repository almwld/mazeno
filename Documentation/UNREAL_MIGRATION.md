# Luminary Maze — Unreal Engine 5 migration

## Decision

Unreal Engine 5.6 is the target engine for the full 3D game. The Godot project is retained as a fallback/reference only until an Unreal Android build has been produced and tested. No existing Godot APK is to be labelled as an Unreal build.

## Current repository foundation

- `LuminaryMazeUE5.uproject`: Unreal project descriptor.
- `Source/LuminaryMazeUE5`: C++ runtime module, game mode, and procedural maze builder.
- Maze builder: 21×21 depth-first maze generation and instanced ground/wall geometry.
- Game mode: default pawn and player start at the maze entrance.

This foundation is deliberately small. It is not yet the complete game and has not yet been compiled by UnrealBuildTool or run on a device.

## Production implementation sequence

1. **Open and compile:** open the project with Unreal Engine 5.6, generate IDE project files, compile the Editor target, and resolve any engine-version/API differences.
2. **Playable character:** replace the default pawn with a third-person character, camera boom, animation blueprint, movement, jump, dodge, and touch input.
3. **Maze presentation:** replace placeholder cube geometry with authored modular hedge, stone, lantern, foliage, and portal assets; add collision and navigation data.
4. **Guardian:** implement a Character with animation, perception, navigation/path following, pursuit states, and fail/retry behavior.
5. **Objectives:** crystal placement and collection, score, locked/unlocked exit, stage progression, save data, timer, and difficulty scaling.
6. **Game UI:** title, HUD, minimap, pause, win/loss, retry and next-stage screens with mobile-safe layout.
7. **Mobile optimization:** Android renderer profile, scalable quality levels, texture/mesh budgets, LODs, instancing, shader warm-up, thermal and memory profiling.
8. **Android packaging:** configure the exact Android SDK/NDK/JDK versions supported by the selected UE 5.6 installation, package ARM64, sign, install, and test on physical devices.

## Build infrastructure constraint

GitHub-hosted Ubuntu/Windows runners do not ship with Unreal Engine. A valid UE Android workflow therefore needs a licensed Unreal Engine installation plus Android platform support on a self-hosted runner or an explicitly compatible managed Unreal build provider. The existing Godot workflow must not be repurposed or renamed as an Unreal build. Until that infrastructure is available, no Unreal APK can honestly be claimed.

## Acceptance gates

- Unreal Editor opens the project without missing modules.
- Editor and Android Development builds compile successfully.
- The game launches into a playable 3D maze on Android ARM64.
- Movement, camera, jump, dodge, guardian pursuit, crystals, exit, HUD, pause and retry work on device.
- Performance and thermal behavior are measured on the intended phone tier.


## GitHub Actions runner provisioning

The workflow `.github/workflows/unreal-android.yml` is committed, but it deliberately targets a self-hosted runner labelled `unreal` and `android`. GitHub-hosted runners do not include the Unreal Engine installation or a licensed Android-ready UE toolchain.

Provision a Linux x86_64 machine with adequate disk space (at least 300 GB recommended for the engine, Android toolchains, caches, and build outputs), 8+ CPU cores, and 32+ GB RAM for a practical first build. Install Unreal Engine 5.6 from an authorized Epic source, including Android platform support and the Android SDK/NDK/JDK versions selected by that engine's Turnkey setup. Accept the Android SDK licenses and verify the engine's `RunUAT.sh` can run.

Register that machine as a repository self-hosted GitHub Actions runner for `almwld/mazeno`, and add the custom labels `unreal` and `android` (the default `self-hosted` label is automatic). Keep the runner online and use a dedicated machine/account rather than a personal device.

Set these repository Actions variables (Settings → Secrets and variables → Actions → Variables):
- `UNREAL_ENGINE_ROOT`: absolute engine root, the directory containing `Engine/Build/BatchFiles/RunUAT.sh`.
- `ANDROID_HOME`: Android SDK root.
- `ANDROID_NDK_ROOT`: NDK directory selected by Unreal Turnkey.
- `JAVA_HOME`: JDK directory selected by Unreal Turnkey.

The workflow validates these paths and then runs Unreal AutomationTool to compile, cook, stage, package, verify, and upload the Android ARM64 artifact. The first run is the real compatibility check; do not label the project buildable until it passes.

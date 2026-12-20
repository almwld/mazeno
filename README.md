# Luminary Maze: Journey through the Twilight Gardens

A Unity URP mobile third-person maze adventure. The project assembles a playable 21×21 twilight garden maze from pinned third-party art sources, with a runner, cyan gems, a pursuing guardian, touch controls and a 60-second run.

## Open the project

1. Install **Unity 6.7 LTS (6000.6.12f1)** using Unity Hub. Include Android Build Support, Android SDK & NDK Tools, and OpenJDK if you intend to build for Android.
2. Clone the repository with its pinned art sources:

   ```bash
   git clone --recurse-submodules https://github.com/almwld/mazeno.git
   cd mazeno
   ```

   If the repository is already cloned:

   ```bash
   git submodule sync --recursive
   git submodule update --init --recursive
   ```

3. Open this repository root in Unity Hub. The project manifest resolves Universal Render Pipeline 17.6.0 and TextMeshPro.
4. Allow Package Manager, asset import and shader compilation to finish.
5. The editor bootstrap imports selected art sources, creates URP settings and generated prefabs, and assembles `Assets/LuminaryMaze/Scenes/Main.unity`.
6. If automatic assembly did not run, use **Luminary Maze → Import art and assemble playable scene**.
7. Open the generated Main scene and press Play.

See [the complete Unity setup guide](Documentation/UNITY_SETUP.md) for toolchain modules, asset import, scene wiring and Android packaging.

## Visual identity

The launcher identity uses a polished twilight portal, a fleeing adventurer and a charging stone guardian. The adaptive Android icon uses matching hero/guardian silhouettes. The landscape chase illustration adds a lush grass path, flowers, crystals and the glowing exit gate:

![Luminary Maze guardian chase artwork](Assets/LuminaryMaze/Art/Brand/LuminaryMaze-ChaseScene.svg)

Master icon: `Assets/LuminaryMaze/Art/Brand/LuminaryMaze-AppIcon.svg`.

## Controls

- Mobile: drag on the left side to move; tap on the right to jump; swipe horizontally on the right to dodge; tap the lower-right pause glyph to pause/resume.
- Keyboard: WASD / arrow keys to move, Space to jump, Shift to dodge, Escape to pause/resume, R to restart after winning or losing.

## Game loop

- 21×21 procedural maze using Recursive Backtracker.
- 18 cyan collectible gems, a lantern-lit start and a glowing exit gate that unlocks only after all gems are collected.
- A guardian waits near the exit and follows traversable maze cells when the runner enters its five-unit detection radius.
- 60-second round, score, stage, best score, pause/resume and local persistence.
- Twilight ambient lighting, fog, Bloom, vignette, mixed foliage wall modules and a third-person collision-aware camera.
- Full-maze top-down minimap, guardian horn glow and spatial warning pulse.

## Art sources and licenses

Pinned source repositories live under `ThirdParty/SourceRepositories`. Selected assets are copied into `Assets/LuminaryMaze/Art/Imported` by the Unity Editor bootstrap. Upstream license files are retained with imported content. See [Third-party source catalog](Documentation/ASSET_SOURCES.md).

The generated maze now includes a lightweight combined grass-blade mesh: small tufts are distributed along alternating cell corners so the central running lanes stay clear, while the existing foliage wall prefabs form the hedge-maze corridors. Grass is rendered as one mesh per maze rather than thousands of separate GameObjects. The project uses OpenKit3D HeroRig and monster prefabs where available, plus Stylized Vegetation bush/tree LOD prefabs. If a source repository is not initialized, run `git submodule sync --recursive` and `git submodule update --init --recursive`, then rerun the menu command.

## Android build

The project is configured for Android ARM64, IL2CPP and Landscape orientation. The generated Main scene is added to Build Settings automatically. Set the application signing configuration before publishing.

### Build separate APKs by CPU architecture

1. Open the project in Unity 6.7 LTS with Android Build Support, SDK & NDK Tools, and OpenJDK installed.
2. Wait for the editor bootstrap to finish and confirm that `Assets/LuminaryMaze/Scenes/Main.unity` is enabled in Build Settings.
3. Select **Luminary Maze → Build Android → Split APKs (ARM64 + ARMv7)**.
4. Choose an output folder. Unity builds two independently installable files:
   - `LuminaryMaze-arm64-v8a.apk` — 64-bit ARM devices.
   - `LuminaryMaze-armeabi-v7a.apk` — 32-bit ARM devices.
5. The build tool restores the project's previous Android architecture selection after both builds.

This is per-ABI APK output (two APK files), not an Android App Bundle or Play Store dynamic-feature split. Each APK contains only its selected CPU architecture. The SVG master icon is at `Assets/LuminaryMaze/Art/Brand/LuminaryMaze-AppIcon.svg`; Android adaptive and legacy vector launcher resources are supplied under `Assets/Plugins/Android/res`.

The repository contains Unity source and an editor scene assembler, not prebuilt APKs. Android output must be produced from an installed and licensed Unity 6.7 LTS environment.

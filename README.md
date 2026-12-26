# Luminary Maze — Twilight Gardens

A third-person fantasy maze adventure built with **Godot 4.4.1** for Android ARM64. Luminary Maze is a world of dense living hedges, twilight gardens, warm lanterns, glowing crystals, a horned guardian, and a sealed magical exit — **not** an open-world street city.

## Current gameplay foundation

- Procedurally generated hedge maze with connected paths.
- Third-person hero movement and follow camera.
- Independent multi-touch movement and camera controls, plus dedicated jump, dodge, and pause actions.
- A 60-second timed run, score and best-score tracking, stage progression, and win/loss result screens.
- A live minimap showing the hero, guardian, and exit.
- Eighteen collectible crystals placed through the maze.
- A magical exit gate that only accepts the required crystal count.
- A horned guardian that pursues the hero using grid pathfinding.
- Twilight lighting, garden lanterns, crystal glow, and perimeter trees.
- Godot GL Compatibility renderer for broad Android device support.

This is an original fantasy adventure. It does not use GTA assets, branding, characters, maps, or proprietary code.

## Android build

Every push to `main` that changes `godot/**` or the Android workflow starts **Luminary Maze — Godot Android APK**. You can also start it manually from **Actions → Luminary Maze — Godot Android APK → Run workflow**.

The workflow installs Java 17, Android SDK components, Godot 4.4.1 and matching export templates, then exports `LuminaryMaze-Android-arm64.apk`. The APK is uploaded as a workflow artifact and published to Appetize when `APPETIZE_API_TOKEN` is configured.

## Controls

- Desktop: WASD / arrow keys to move; hold right mouse button and drag to look.
- Android: drag the left half to move; drag the right half with another finger to rotate the camera. Use JUMP, DODGE, and pause controls on the right.

## Project

Open the `godot/` directory with Godot 4.4.1. The repository's Unity files are legacy content and are not part of this game's build pipeline.

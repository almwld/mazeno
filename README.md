# Luminary Maze: Journey through the Twilight Gardens

Unity URP Mobile starter implementation for a 21×21 twilight maze, third-person runner controls, collectible cyan gems, guardian pursuit and optional Flutter embedding.

## Repository state
This repository previously contained only a minimal README. The `feat/luminary-maze-unity-core` branch adds the gameplay code foundation and setup notes. It is **not yet a fully art-authored Unity project**: meshes, textures, audio, scenes, prefabs and platform builds must be authored/imported in the Unity Editor.

## Requirements
- Unity 2022.3 LTS or newer (URP package matching the Editor version)
- TextMeshPro Essentials imported
- Active Input Handling: Both (legacy input is used by this starter)
- Optional: `flutter_unity_widget` in a Flutter host project

## Quick setup
See [Unity setup and integration](Documentation/UNITY_SETUP.md). Attach the scripts to scene objects and assign prefab/material references in the Inspector.

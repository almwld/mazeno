# Night City — Open City Action Adventure

An original third-person open-city action-adventure prototype built with Godot 4.4.1. The project targets Android ARM64 and is built through GitHub Actions; no Unity installation or Unity Cloud Build account is required.

## Current playable foundation

- Procedurally assembled night-time city grid with roads, buildings, lit windows and street lamps.
- Third-person character movement and follow camera.
- Keyboard controls (WASD / arrow keys) and touch-drag controls for mobile.
- Godot GL Compatibility renderer for broad Android device support.

This is an original project inspired by the open-world city-adventure genre. It does not use GTA assets, branding, characters, maps, or proprietary code.

## Build Android APK in GitHub

Every push to the main branch that changes the Godot project or workflow starts **Night City — Godot Android APK**. You can also start it manually from **Actions → Night City — Godot Android APK → Run workflow**.

The workflow installs Java 17, Android SDK components, Godot 4.4.1 and matching export templates, then exports NightCity-Android-arm64.apk. The APK is uploaded to the run's **Artifacts** section.

No Unity service-account secrets or Unity license are used.

## Run locally

Install Godot 4.4.1, open the godot/ directory as a project, and run the main scene. The repository's Unity files are legacy content and are not part of the Night City build.

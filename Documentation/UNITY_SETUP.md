# Unity scene, prefab and mobile setup

## 1. Create the project
Create a Unity 2022.3 LTS project using the **Universal 3D (URP)** template. In Project Settings > Player, set Active Input Handling to **Both**. Import TextMeshPro Essentials. Target Android ARM64; use IL2CPP and an appropriate minimum API for your devices.

Create these folders:
```
Assets/LuminaryMaze/
  Scenes/
  Scripts/Core/
  Scripts/Maze/
  Scripts/Player/
  Scripts/Enemy/
  Scripts/UI/
  Scripts/Integration/
  Prefabs/
  Materials/
  Shaders/
  Audio/
  Art/Environment/
```

## 2. Layers and tags
Create layers: Environment, Player, Enemy, Collectible, Exit, UI. Add tags Runner and Guardian. Put static tree/wall colliders on Environment; player CharacterController on Player; gem and gate trigger colliders on Collectible and Exit. Camera obstruction mask should include Environment only.

## 3. Required prefabs
- **FloorTile**: low-poly stone/grass mesh, scale to cellSize, BoxCollider, static.
- **TreeWall**: dense shrub/tree silhouette with a simplified capsule/box collider. Add LODGroup with 3 LODs; enable GPU Instancing on shared foliage materials. Avoid hundreds of unique materials.
- **Gem**: cyan mesh, trigger SphereCollider, GemPickup; emissive URP/Lit material and a small point light only if budget allows.
- **ExitGate**: arch mesh, trigger BoxCollider, ExitGate; warm/cyan particle effect.
- **StartMarker**: lantern/stone marker.
- **Runner**: CharacterController, RunnerController, lantern child with warm spot/point light.
- **Guardian**: stylized horned monster mesh, GuardianChase, optional horn lights and warning AudioSource.
- **GameSystems**: GameManager and TouchInput.
- **Main Camera**: FollowCamera, target set to Runner.
- **HUD Canvas**: TMP labels assigned to HudPresenter; create CHASE label and a minimap RawImage/RenderTexture separately.

## 4. Scene wiring
Create `Scenes/Main.unity`. Add a MazeRoot and MazeGenerator. Assign FloorTile, TreeWall, Gem, ExitGate and StartMarker prefabs. Set width=21, height=21, cellSize=4, gemCount=18. Put Runner at `MazeGenerator.CellWorld(StartCell)`; put Guardian near the runner but not on the same cell and assign MazeGenerator and Runner references. The generated maze is a perfect maze, so there is a path between start and exit.

Add a directional moonlight with cool blue tint, warm lantern lights, a twilight skybox, subtle fog, and URP Volume with restrained Bloom. On mobile, use one shadowed directional light, low shadow resolution/distance, MSAA 2x and render scale 0.85–1.0. Use baked lighting for static scenery. Do not add a realtime light to every gem or lantern.

## 5. Performance notes
The starter uses prefab instantiation for clarity, not a final draw-call-optimized renderer. For production, replace wall instantiation with pooled/combined meshes or Graphics.RenderMeshInstanced using shared meshes/materials; keep colliders in a separate low-cost grid. TreeWall prefab should use LODGroup and shared GPU-instanced materials. Profile on target hardware; 60 FPS is a target, not guaranteed.

## 6. Controls
Keyboard: WASD/arrow keys to run/steer; Space is intended as jump (wire Input.GetButtonDown("Jump") or a UI button to RunnerController.QueueJump). Touch: left-side drag steers; a tap on the right half queues a jump. Add a visible virtual joystick and jump/dodge buttons in the Canvas for discoverability. TouchInput is a basic multi-touch starter; production UI should use pointer IDs and drag regions to avoid gesture conflicts.

## 7. Game flow
Call GameManager.StartRun from the Start button. Pause/Resume from menu buttons. Time freezes automatically outside Playing. The round ends after 60 seconds or when the guardian catches the runner; entering ExitGate wins. Score and stage/best score persist with PlayerPrefs.

## 8. Optional Flutter embedding
In Flutter, add a compatible `flutter_unity_widget` release and place Unity's exported Android library in the host project as required by that package's version. Unity sends messages to Flutter via the package's UnityMessageManager convention; Flutter sends messages to the Unity GameObject named `FlutterGameBridge` and method `ReceiveFromFlutter`. Example Flutter:
```dart
unityWidgetController.postMessage(
  'FlutterGameBridge',
  'ReceiveFromFlutter',
  '{"action":"start"}',
);
```
Example Unity-to-Flutter event payloads should be JSON strings such as `{"event":"won","score":420}`. Wire the package's message receiver in Flutter and call `SendToFlutter` from game events. Package APIs and Android Gradle requirements vary by version; pin and verify the exact package version before integration. Keep Flutter responsible for outer navigation/settings/account screens and Unity responsible for in-game 3D rendering and gameplay.

## 9. Smoke test
1. Enter Play Mode: verify 21×21 maze generation and no open boundary leaks.
2. Confirm 18 gems spawn and increment HUD score on trigger.
3. Walk to exit: verify Won; wait 60 seconds: verify Lost.
4. Move guardian within 5 world units: CHASE appears, horn glow/audio starts, and it follows navigable cell paths.
5. Test corners and narrow passages; tune guardian speed/catch radius.
6. Pause, background the app, and reopen: timer should remain paused.
7. Profile Android device with Unity Profiler; reduce foliage LOD and shadow cost if frame time exceeds 16.7 ms.

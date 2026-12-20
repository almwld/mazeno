# Luminary Maze — Third-party asset shortlist

This is a curated source list for importing existing art into the Unity project. Prefer importing assets over recreating models. Do not bulk-copy entire demo projects without reviewing their dependencies and licenses.

## Recommended first import: stylized vegetation

### ProblematicToucan/stylized-vegetation
- Source: https://github.com/ProblematicToucan/stylized-vegetation
- License: MIT (retain copyright and license notice).
- Unity: Unity 2020.3.36f1 URP project; README explicitly describes mobile/desktop compatibility.
- Included: FBX tree, bush and grass meshes; LOD prefabs; LOD materials; Shader Graph shaders; demo scene.
- Import candidates:
  - Assets/GarammStudio/Stylized/Tree/
  - Assets/GarammStudio/Stylized/Bush/
  - Assets/GarammStudio/Stylized/Grass/
- Use: primary foliage wall kit. Use tree/bush prefabs as visual wall modules and preserve a separate simple collider grid for maze navigation.
- Compatibility: migrate/verify Shader Graph and material settings against the project's selected URP version before shipping.

### mozankatip/StylizedTrees
- Source: https://github.com/mozankatip/StylizedTrees
- License: MIT (retain copyright and license notice).
- Included: stylized tree meshes, LOD-ready assets/materials, Shader Graph leaves with wind animation and wind particles.
- Use: secondary tree silhouettes and wind motion; avoid mixing too many tree styles in a single sightline.

### Parrot222/EndlessMeadow
- Source: https://github.com/Parrot222/EndlessMeadow
- License: MIT.
- Requirement: Unity 6 / URP 17+, compute shaders and indirect drawing.
- Included: GPU-generated grass clumps, wind, distance bands, far grass.
- Use: optional high-end grass quality tier only after Android GPU/device validation. Not the default mobile path.

### marwaha-raghav/Forest-Environment
- Source: https://github.com/marwaha-raghav/Forest-Environment
- Included: a complete older Unity forest scene with terrain, conifers, bushes, grass, rocks, skybox and post-processing.
- License: no clear root license file was found in the repository listing. Treat as visual reference only until rights to redistribute/reuse its bundled third-party assets are confirmed.
- Compatibility: older project and Built-in/legacy assets; not a direct URP drop-in.

## Characters, creatures and props

### GrokCodeReliant/OpenKit3D
- Source: https://github.com/GrokCodeReliant/OpenKit3D
- License: CC0-1.0 according to repository license.
- Release includes Unity package and GLB downloads; release notes list modular environment pieces, props and five rigged monsters with idle/walk animations.
- Use: candidate source for guardian prototype and modular props. Current Unity package targets Unity 6 URP; GLB assets may be imported into earlier Unity using glTFast, but verify rigs/materials and import pipeline.
- The included monsters are not a ready-made horned twilight guardian; select a rigged creature as a base and use its existing silhouette/animation rather than building a full rig from scratch.

### KayKit Adventurers Character Pack
- Source: https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0
- License: CC0-1.0 according to the repository.
- Included: four rigged/animated stylized characters, 75 animations, accessories and weapons.
- Use: candidate runner body. Add a lantern as a held/hand-mounted prop and retarget/check run/jump clips.

### KayKit Skeletons Character Pack
- Source: https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0
- License: CC0-1.0 according to the repository.
- Included: four rigged/animated skeletons, 90+ animations and accessories.
- Use: alternate enemy/guardian prototype if a skeletal guardian fits the art direction.

### Vuena/free-low-poly-characters-cc0
- Source: https://github.com/Vuena/free-low-poly-characters-cc0
- License: CC0 according to the repository.
- Included: eight rigged low-poly characters sharing a Mixamo-named skeleton; FBX/GLB and 10 animations each.
- Use: fast placeholder runner or NPCs; the blocky style may be less suitable for the final cinematic art direction.

### dbrizov/Unity-CharacterController
- Source: https://github.com/dbrizov/Unity-CharacterController
- License: MIT.
- Use: optional reference/controller alternative; existing Luminary Maze movement code should remain the gameplay source of truth unless a measured test proves this controller is better.

## Import order and art direction

1. Import the primary Stylized Vegetation tree/bush/grass prefabs and verify URP materials.
2. Build tree/shrub maze wall variants from those prefabs; keep low-cost primitive colliders separate from foliage meshes.
3. Add the KayKit Adventurer as a temporary runner and attach a lantern prop; validate Humanoid rig and animation mapping.
4. Prototype the guardian from one OpenKit3D rigged monster or KayKit skeleton; test path following and animation clips.
5. Use OpenKit3D modular props for stones/ruins/props where visually consistent.
6. Apply one shared twilight palette: cool blue/purple ambient, warm lantern emissive, cyan gem emission and a distinct exit-gate glow. Reuse materials/atlases and avoid one realtime light per prop.

## Mobile performance constraints

- Prefer the LOD prefabs from the vegetation projects; use shared materials and GPU instancing where supported.
- Keep collision geometry independent from the high-poly foliage.
- Use baked/static lighting for the forest and one primary realtime light; use emissive materials instead of many point lights.
- Do not assume a repository's desktop demo frame rate translates to Android. Profile target devices and keep the standard path compatible with URP mobile.
- Do not include EndlessMeadow compute-based grass in the default Android build until device support and frame time are confirmed.

## License handling

Keep each upstream LICENSE file and copyright notice with imported assets. CC0 and MIT sources are preferred. A repository having no visible license is not permission to reuse or redistribute its bundled assets. Recheck upstream license and release version before publishing the game.

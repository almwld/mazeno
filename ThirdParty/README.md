# Third-party source repositories

This directory tracks the upstream repositories used as source pools for Luminary Maze.

These entries are Git submodules pinned to reviewed upstream commit SHAs. They are not copied into the game's runtime Assets folder automatically. This keeps upstream history and attribution intact while allowing selected content to be imported deliberately.

## Initialize the source repositories

```bash
git clone --recurse-submodules https://github.com/almwld/mazeno.git
# or, in an existing checkout:
git submodule update --init --recursive
```

## Source map

| Source | Intended use |
|---|---|
| ProblematicToucan/stylized-vegetation | Main tree, bush, grass and LOD source |
| mozankatip/StylizedTrees | Alternate trees, wind shader and foliage effects |
| Parrot222/EndlessMeadow | Optional advanced GPU grass; validate Android compute support first |
| GrokCodeReliant/OpenKit3D | CC0 modular props and rigged monster candidates |
| KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0 | Runner character and animation candidates |
| KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0 | Skeleton guardian/enemy candidate |
| marwaha-raghav/Forest-Environment | Visual reference only until asset redistribution rights are established |
| Math-Man/MazeGenerator | Maze implementation reference; do not replace current generator without tests |
| orifmilod/maze-generator | Recursive-backtracker reference |
| Kartoshka/ProceduralMazeGenerator | Procedural maze/scene reference |
| Hakkology/Unity-Procedural-Maze-Generation | Maze/pathfinding/modular-design reference |
| dbrizov/Unity-CharacterController | Optional movement-controller reference |

## Import policy

- Keep upstream content in this source area; copy only selected production assets into `Assets/LuminaryMaze/ThirdParty/` after reviewing their package structure, license, dependencies and target Unity version.
- Preserve each upstream LICENSE, NOTICE and attribution file with any imported content.
- Repositories without a clear license are source references only; do not redistribute their bundled assets.
- KayKit repositories currently report no SPDX license in GitHub repository metadata. Verify the included license/README text before copying or redistributing their files.
- OpenKit3D is marked CC0-1.0; MIT repositories require retaining their copyright and license notices.
- Submodules are pinned to exact commits so builds do not silently change when upstream branches move.
- The GitHub submodule pointers do not mean Unity has imported or validated the assets. The actual import, URP material conversion, prefab wiring and Android profiling remain separate steps.

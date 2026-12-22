# Conventions

Rules for code, the world and folders. Milestones and tasks live in the project's Notion, on the Roadmap page.

## Fixed choices

| Topic | Choice |
|---|---|
| Engine | Godot 4.7, GDScript, Forward+ |
| Look | Blocky, 16×16 pixel textures |
| Players | Single-player |
| Addons | Only for generic chores (debug console, UI helpers, tests) |

## Code

- Typed GDScript everywhere: `var count: int = 0`, `func build() -> void:`.
- Descriptive names (`block_index`, not `i`), except for domain terms (`uv`, `lerp`, `normal`).
- `class_name` on reusable scripts.
- One responsibility per script. Data (blocks, items, recipes) lives in `Resource` files, not in code.

## World

- 1 block = 1 meter. Y is up.
- A block at integer position `(x, y, z)` fills the cube from `(x, y, z)` to `(x + 1, y + 1, z + 1)`.
- Chunks are 16 × 16 × 16 blocks.

## Folders

```
res://
  main.tscn  main.gd   the starting scene, nothing else at the root
  DESIGN.md
  docs/                conventions, design/ (decisions per feature), notes/, images/ (ignored by Godot)
  common/              small helpers used everywhere (utils.gd)
  world/               World facade, coordinates, voxel raycast
    chunks/            chunk data, mesher, map, streamer, presenter, chunk shader
    generation/        terrain generator, noises, biomes/ (biomes/data/: biome .tres),
                       features/ (nodes, trees, caves, plants), landmarks/ (ruins, bridges, roads)
    environment/       time of day, sun and moon, sky
    resource_nodes/    boulders and their footprint
    save/              world saves
  blocks/              BlockType, registry, drops, resource node types
    data/              every BlockType .tres (the registry loads this folder)
    textures/          the block texture array
    breaking/          breaker, break rules, crack and particles
  items/               ItemDefinition, registry, stacks, inventory
    data/              every ItemDefinition .tres (the registry loads this folder)
    tools/  meshing/  icons/
  player/              player, hand; cameras/, targeting/ (aimed-block outline)
  ui/                  hud/, screens/, theme/ (fonts, styles)
  debug/               in-game debug tools (overlay, chunk outline, screenshot spots)
  dev/                 never runs in the game: labs/, benchmarks/, tests/ (whole-game tests),
                       playtest/ (scripted runs with screenshots and profiling)
  art_src/             art source files (ignored by Godot)
```

- **Folders are game features, not file types.** No `shaders/` or `scenes/`: a shader lives next to the thing that uses it.
- **Data a registry loads goes in a `data/` folder** of its feature, and nothing else goes there.
- **A folder past about 15 files splits** into sub-features.
- **Tests sit next to the code** (`*_test.gd`). Only tests that need the whole game go in `dev/tests/`.
- **Game folders hold only the game.** Labs and benchmarks go in `dev/`, sources in `art_src/`.
- **Create a folder when its first file arrives**, not before.

Planned folders: `crafting/`, `building/` (rules, saved designs, construction sites), `navigation/` (pathfinding), `villagers/`, `town/`, `progression/` (tiers), `machines/`, `logistics/`.

## Design decisions

Before building a large feature, write its game decisions in `docs/design/<feature>.md`. When the code plan and the design file disagree, the design file wins.

## References

- **Free art:** [Kenney](https://kenney.nl) (CC0).
- **Voxels:** [0fps.net](https://0fps.net), "Meshing in a Minecraft game"; Amanatides and Woo, "A Fast Voxel Traversal Algorithm".
- **Pathfinding:** Red Blob Games, "Introduction to A*".
- **Villager decisions:** "Game AI Pro", chapters on utility AI.

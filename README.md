# Voxel Town

A first-person voxel game in **Godot 4.8** (C#). You start alone in an endless block world and harvest it by hand. The plan is to grow into a network of towns, where villagers and machines run the production you design.

![A town square at dusk, with a volcano and streams of lava behind it](docs/images/town/volcano.jpg)

| | |
|---|---|
| ![A market square at dusk, with villagers around a fountain and lamps lit](docs/images/town/market_at_dusk.jpg) | ![The same square by day](docs/images/town/market_by_day.jpg) |
| ![A town of timber-framed houses between a river and wooded hills](docs/images/town/from_above.jpg) | ![A minecart crossing a river towards the town](docs/images/town/riverside.jpg) |
| ![Villagers on a stone bridge beside a watermill](docs/images/town/watermill.jpg) | ![A hillside with trees, mountains in the distance](docs/images/readme_world.jpg) |

*The town was placed by a script for these pictures. Its blocks, villagers and landscape are the game's own.*

> **Status:** early, work in progress. A first rough version can be played from the first tree to a town with a hundred villagers. Its numbers are guesses, and it needs playtesting. [How to play it](docs/playing_the_core_loop.md) starts with a tour of five minutes.

## The game

**The town is the factory.** You design a production system, but its moving parts are people. You start by doing every job yourself, hand the work to villagers, and grow a camp into a town of a hundred or more.

| Inspiration | What it brings |
|---|---|
| Towns | Villagers with names and needs, jobs, a growing crowd |
| Satisfactory | Production chains, tiered unlocks, layouts and bottlenecks |
| Minecraft | An infinite generated world with biomes, mining, building and caves |

The town leads, and exploration and machines serve it. The design, with its pillars, progression and open questions, is in [`DESIGN.md`](DESIGN.md).

## What's implemented

- **Endless chunked world**: 16×16×16 chunks are generated and meshed on worker threads, then streamed in and out around the player (`world/chunks/`: `ChunkMap`, `ChunkStreamer`, `ChunkPresenter`).
- **Meshing**: one mesh per chunk with hidden-face culling, baked per-vertex ambient occlusion, a block texture array and cross-shaped plants that sway in a wind shader (`world/chunks/meshing/`).
- **Terrain generation**: noise-based biomes with trees, plants, resource nodes and ruins placed deterministically from the seed (`world/generation/`).
- **Player**: first- and third-person cameras, walking, sprinting and flying. Blocks are picked with a DDA voxel raycast (`world/VoxelRaycast.cs`).
- **Look**: a custom sky shader, a sun and moon driven by the time of day, fog and tonemapping (`world/environment/`).
- **Saving**: the seed plus only the blocks you changed, saved in per-system sections (`world/save/`).
- **Items**: data-driven `Resource` definitions, an inventory with a hotbar and a bag, generated item icons and meshes (`items/`).
- **Gathering**: breaking a block takes time and depends on the tool, with drops defined as data (`blocks/breaking/`).
- **Villagers**: they walk, eat, sleep, and gather, craft, mine and build for the stock goals of the town (`villagers/`, `town/work/`).
- **Buildings**: a closed room with the right furniture is a home, and a workshop is any place with its workstation. Saved designs can be placed again, and builders build them (`building/`).
- **Growing**: stages that unlock recipes, trade, crews with a foreman, roads and rails (`progression/`, `town/`).

[Architecture](docs/architecture.md) describes the systems and how they work together. [Reading the code](docs/reading_the_code.md) says where each part starts, and which pull request added it.

## Running it

1. Install [Godot 4.8, **.NET edition**](https://godotengine.org/download) and the [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Clone the repo and open `project.godot`.
3. Press **F5**. Godot builds the C# code first. The title screen lists your worlds and creates new ones.

### Controls

| Action | Key |
|---|---|
| Move / jump / sprint | WASD / Space / Shift |
| Break / place block | Left / right mouse |
| Hotbar | 1–9, mouse wheel |
| Bag, town, designs, map | E, T, P, M |
| Every key | H |
| Quicksave | F5 (in game) |

These help to test the game. Most of them need Ctrl, so that nobody presses one by accident. A released version doesn't have them.

| Action | Key |
|---|---|
| Debug overlay | F3 |
| Fly mode (up / down) | Ctrl + F (Space / Ctrl) |
| Chunk outlines | Ctrl + O |
| Add a villager where you look (hold for up to 30) | Ctrl + V |
| Time: faster / advance / freeze | Ctrl + numpad 7 / 8 / 9 |

## Tests

Unit and snapshot tests use [gdUnit4Net](https://github.com/MikeSchulze/gdUnit4Net) and sit next to the code they test (`*Test.cs`).

```sh
make test                        # every test (headless)
make test TESTS=InventoryTest    # one class or test
make snapshots                   # re-record terrain and mesh snapshot baselines
make start                       # start the game without a window, and fail on any error
make check                       # the style rules of .editorconfig
make format                      # fix the style where it can be done automatically
make hooks                       # before every commit: the style, and the tests next to the changed files
```

`dev/run_tests.sh` looks for Godot in `/Applications`. Set `GODOT_BIN` if yours is installed somewhere else.

The snapshot tests save the generated terrain and the chunk meshes for fixed seeds. That's how the refactors of the generator and the mesher were checked to change nothing.

Known issue: `dev/tests/world_race_test.tscn` has one check that fails, as it did before the move to C#.

## Scripted playtests

`dev/playtest/playtest.sh` runs the game without anyone at the keyboard: it sends timed inputs from a JSON plan, saves screenshots, and prints errors and frame times. It never touches your saved worlds.

```sh
dev/playtest/playtest.sh                        # the example plan
dev/playtest/playtest.sh my_plan.json           # your own plan
dev/playtest/playtest.sh --profile              # also the cost of each GDScript function (C# needs a .NET profiler)
```

The plan format is described at the top of the script. A game window opens and captures the mouse until the run ends.

## Project layout

Folders are organized by game feature, not by file type:

```
town/       work, storage, trade, crews, rails
villagers/  walking, looks, needs, errands
building/   rules for buildings, designs, sites, roads
world/      chunks/ (data, meshing, streaming), generation/, environment/, save/
blocks/     block types, registry, breaking rules
items/      item definitions, inventory, tools, item meshing
player/     player, cameras, block targeting
ui/         HUD, screens, theme
debug/      in-game debug tools
dev/        labs, benchmarks, playtests, whole-game tests (never shipped)
docs/       architecture.md, conventions.md, reading_the_code.md, playing_the_core_loop.md, design/, notes/
```

## Working on the project

Milestones and tasks are planned outside this repository. Code and folder rules are in [`docs/conventions.md`](docs/conventions.md), and design decisions are in [`DESIGN.md`](DESIGN.md) and [`docs/design/`](docs/design/).

## Third-party

- [gdUnit4](https://github.com/MikeSchulze/gdUnit4) (MIT), in `addons/gdUnit4/`.
- [Voxel Pack](https://kenney.nl/assets/voxel-pack) by Kenney (CC0): block textures and item icons. `bread.png` in `items/icons/` is edited from its bowl and cooked fish.
- [Blocky Characters](https://kenney.nl/assets/blocky-characters) by Kenney (CC0): the villagers' model, animations and skins, in `villagers/look/`.
- [Impact Sounds](https://kenney.nl/assets/impact-sounds), [RPG Audio](https://kenney.nl/assets/rpg-audio) and [Interface Sounds](https://kenney.nl/assets/interface-sounds) by Kenney (CC0): every sound, in `sounds/kenney/`.
- [Barlow](https://github.com/jpt/barlow) by Jeremy Tribby (SIL Open Font License): the fonts, in `ui/theme/fonts/`.
- [Phosphor Icons](https://phosphoricons.com) (MIT): the symbols on buttons and beside texts, in `ui/theme/icons/`.

## License

[MIT](LICENSE) © Roch Dionnet

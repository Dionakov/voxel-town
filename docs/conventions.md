# Conventions

Rules for code, the world and folders. Milestones and tasks live in the project's Notion, on the Roadmap page.

## Fixed choices

| Topic | Choice |
|---|---|
| Engine | Godot 4.8 (.NET edition), C#, Forward+ |
| Look | Blocky, 16×16 pixel textures |
| Players | Single-player |
| Addons | Only for generic chores (debug console, UI helpers, tests) |

## Code

- C# with explicit types: `int count = 0`, or `new()` when the type is already written on the left.
- Descriptive names (`blockIndex`, not `i`), except for domain terms (`uv`, `lerp`, `normal`).
- A type without `?` is never null, and the compiler checks it. `= null!` is only for what the scene or `_Ready()` sets. A method that may find nothing returns a `?` type.
- Give ids and shared data a named type, such as `BlockId` or `WorldEdits`, not a bare `int` or nested dictionaries. Data that is passed around is a record or read-only; what must change stays private to its class.
- What a save keeps is a record next to its system, such as `PlayerState`, and `SaveJson` writes it as it is. The record is therefore the format: a save with a missing, unknown or wrong value doesn't load, so say in the pull request when you change such a record. A type from Godot may need a converter in `world/save/`. Change each new part in `SavedGame.Play()` too: `GameSaverTest` then checks that it comes back after loading, and fails until you do.
- A line has at most 200 characters. `make check` fails on longer lines of code, but it doesn't see long comments. Put each parameter of a long list on its own line.
- One class per file, named like its file, in the `VoxelTown` namespace. `[GlobalClass]` when scenes or `.tres` files use it.
- `[Tool]` on every class that a `[Tool]` class exports or loads: without it the editor can't read that property, and saving the scene loses it.
- `Rounding` instead of `Mathf.Round`: halves must round like the engine does, or existing worlds change.
- One responsibility per class. Data (blocks, items, recipes) lives in `Resource` files, not in code.
- A class gets what it needs through its constructor, or `Setup()` for a node in a scene. `Main` creates the shared objects and passes them on. No global state, except the read-only `BlockRegistry`.
- Game rules are plain C# classes, tested without a scene. Nodes read input, call the rules and show the result.
- `.editorconfig` holds the style rules. Rider shows them while you type, `make check` and the commit hook fail on them, and `make format` fixes many of them. The hook also runs the tests in the folders of the changed files. GitHub also runs Rider's own inspections on every pull request, and a single issue fails it, even a hint. When a rule doesn't fit the project, turn it off in `.editorconfig` and say why there. `ExternalAnnotations/` tells Rider which code Godot and gdUnit4 use. When that folder changes, Rider still shows its old results, until you clear them with File > Invalidate Caches.
- To clean a file up each time you save it, open Rider's settings, Tools > Actions on Save, check "Reformat and Cleanup Code" and choose the profile "Voxel Town". It is in the repository, and leaves the layout of the lines alone.
- Comment only what the code can't show, and prefer a clear name to a comment.
- A comment is made of full, plain sentences that make sense without reading the code around it. It says what it is about: "Villagers make what is missing.", not "From villagers." Only a unit or a null can stay short: "In blocks.", "Null if there is none."

## Screens and HUD

- A screen extends `PanelScreen` (title, close button, dark background, refresh twice a second) and is a child of `Screens`. `TownScreens` creates the ones that a block opens. The HUD hides by itself while a screen is open.
- Build screens in code from the pieces of `ui/widgets/`. Add a piece there when a second screen needs it. Sizes and colors come from `Widgets` and `game_theme.tres`, not from the screen.
- A title or a group is a `Widgets.Heading`. The one action that the player most likely wants is a `Widgets.MainButton`, in orange: at most one per screen or card. Symbols come from `Symbols`, and texts over the world lie on a `Widgets.Note`.
- A screen about one thing in the world, such as a villager, stays at the side (`isAtSide`), so that the player still sees the world.
- Write as little as possible: a number, a bar or a button instead of a sentence. Show what is wrong first, with a button that fixes it. Explanations go in tooltips.
- A screen reads the model in `Refresh()` and calls it from its buttons. Rules, such as whether something can be bought, stay in the model.
- A list that is refreshed keeps its rows with `RowList`: otherwise an open menu closes, and the list jumps when it scrolls.
- A screen of one thing, such as a villager, has `Choose()`. Open it with `Open()`, or with `OpenOver()` to come back to the screen before.
- When something isn't possible, say why, and what to do about it.
- Never show a state by color alone.
- Run `dev/labs/ui_lab.tscn` to see every screen over a sample town, without loading a world. Add new screens to it.

## World

- 1 block = 1 meter. Y is up.
- A block at integer position `(x, y, z)` fills the cube from `(x, y, z)` to `(x + 1, y + 1, z + 1)`.
- Chunks are 16 × 16 × 16 blocks.

## Folders

```
res://
  main.tscn  Main.cs   the game in one world, nothing else at the root
  DESIGN.md
  docs/                conventions, design/ (decisions per feature), notes/, images/ (ignored by Godot)
  common/              small helpers used everywhere (Utils.cs)
  world/               World facade, coordinates, voxel raycast
    chunks/            chunk data, mesher, map, streamer, presenter, chunk shader
    generation/        terrain generator, noises, biomes/ (biomes/data/: biome .tres),
                       features/ (nodes, trees, plants), landmarks/ (ruins, bridges, roads)
    environment/       time of day, sun and moon, sky
    resource_nodes/    boulders and their footprint
    save/              world saves
  blocks/              BlockType, registry (global, read-only), drops, resource node types
    data/              every BlockType .tres (the registry loads this folder)
    textures/          the block texture array
    breaking/          breaker, break rules, crack and particles
    trees/             what counts as a tree when it's felled, and what it gives (trees/data/)
    models/            blocks made of boxes, such as furniture
    fixtures/          where the furniture, doors and stations are
    doors/             doors that open by themselves
    growing/           seedlings and crops that change with time
  items/               ItemDefinition, catalog, stacks, inventory
    data/              every ItemDefinition .tres (the catalog loads this folder)
    tools/  meshing/  icons/
  building/            what makes a room a home, a mill...; data/, designs/ (copies of buildings), sites/ (where a design is being built), roads/ (roads and rails drawn on the map), digging/ (zones to dig up)
  crafting/            recipes (data/: every Recipe .tres), and crafting from the bag
  navigation/          where one can stand, and finding a path across the blocks
  town/                what people build and own; storage/ (chests), work/ (tasks, stock goals), production/ (what is made and used in a day), history/ (its past days), arrivals/ (people who ask to join, and who gets which bed), crews/ (foremen; data/: which jobs), rails/ (rails and minecarts)
  machines/            what makes work faster around it, such as a water wheel; data/
  progression/         stages, their goals and what they unlock; data/
  exploring/           what the player finds away from town: old chests, old maps, the ways home; data/ (what they can hold), settlers/ (people who live in ruins)
  villagers/           villagers: walking, strolling, their look/, who they are (people/), what they do (work/)
  player/              player, hand; cameras/, targeting/ (aimed-block outline)
  sounds/              what one hears, and when; kenney/ (the recordings)
  settings/            what the player prefers, the same in every world
  ui/                  title/ (the first screen of the game), hud/, screens/, theme/ (fonts, styles), widgets/ (small pieces for screens built in code)
  debug/               in-game debug tools (overlay, chunk outline, screenshot spots, adding villagers, a whole town)
  dev/                 never runs in the game: labs/, benchmarks/, tests/ (whole-game tests),
                       playtest/ (scripted runs with screenshots and profiling)
  art_src/             art source files (ignored by Godot)
```

- **Folders are game features, not file types.** No `shaders/` or `scenes/`: a shader lives next to the thing that uses it.
- **Data that code loads by folder goes in a `data/` folder** of its feature, and nothing else goes there.
- **A folder past about 15 files splits** into sub-features.
- **Tests sit next to the code** (`*Test.cs`). Only tests that need the whole game go in `dev/tests/`.
- **Game folders hold only the game.** Labs and benchmarks go in `dev/`, sources in `art_src/`.
- **Create a folder when its first file arrives**, not before.

## Design decisions

Before building a large feature, write its game decisions in `docs/design/<feature>.md`. When the code plan and the design file disagree, the design file wins.

## References

- **Free art:** [Kenney](https://kenney.nl) (CC0).
- **Voxels:** [0fps.net](https://0fps.net), "Meshing in a Minecraft game"; Amanatides and Woo, "A Fast Voxel Traversal Algorithm".
- **Pathfinding:** Red Blob Games, "Introduction to A*".
- **Villager decisions:** "Game AI Pro", chapters on utility AI.

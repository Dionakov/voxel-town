# Architecture

The systems of the game, where each one ends, and how they work together. This is the view from above:

- [reading_the_code.md](reading_the_code.md) says which files to read first, and which pull request added each part.
- [conventions.md](conventions.md) has the rules for writing code, and what each folder contains.
- [notes/world_generation.md](notes/world_generation.md) explains the terrain generator.

## The big picture

```mermaid
flowchart TD
    main["<b>Main</b><br>creates and connects everything"]
    screen["<b>What the player sees</b><br>ui, debug"]
    hands["<b>What the player does</b><br>player"]
    rules["<b>The rules of the town</b><br>town, villagers, building, machines,<br>crafting, progression, exploring"]
    ground["<b>The ground they stand on</b><br>world, blocks, items, navigation"]
    save["<b>Saving</b><br>world/save"]

    screen --> hands
    screen --> rules
    screen --> ground
    hands --> rules
    hands --> ground
    rules --> ground
    main -.->|creates every layer| screen
    save -.->|reads and restores<br>the state| hands
```

An arrow means "knows the classes of". The two dotted ones are simplified: `Main` knows every layer, and `world/save` knows
all of them except the screen. Two small folders are left out: `common/` has helpers for everyone, and `settings/` applies
the player's preferences to the camera, the window and the world.

Four ideas explain most of the design:

1. **The world is a set of blocks, and the rules only see blocks.** A house, a field or a road isn't an object in the
   world. The rules recognize it by looking at the blocks.
2. **The rules are plain C# classes.** Godot nodes read the input, call the rules and draw the result. Most rules can
   therefore be tested without a scene. The main exception is `Villagers`, which is a node and runs the villagers too.
3. **Objects receive what they need.** `Main` creates the shared objects and passes them to constructors, like a Spring
   configuration written by hand. There is no container. The only global object is the read-only `BlockRegistry`,
   and a few static caches keep loaded files and meshes.
4. **Content is data.** Blocks, items, recipes, jobs, buildings, stages and biomes are `.tres` files, and the code only
   knows their kinds.

## The systems

### The ground

| System | Responsible for | Where it ends | Start with |
|---|---|---|---|
| Chunks, `world/chunks/` | Which chunks are loaded, their blocks, their meshes, and the list of changed blocks | Doesn't know the player. `Main` tells it which chunk to load around | `world/World.cs` |
| Generation, `world/generation/` | The blocks of any chunk, computed from the seed | Never reads the loaded world, and doesn't know what players changed | `TerrainGenerator.cs` |
| Environment, `world/environment/` | Time of day, sun, sky, and the air of each biome | Shows the time and place, and never changes blocks | `TimeOfDay.cs` |
| Blocks, `blocks/` | What each block is, how it breaks, grows and can be placed, and where furniture stands | Holds the rules of single blocks. Rooms and towns come later | `BlockRegistry.cs`, `fixtures/Fixtures.cs` |
| Items, `items/` | What each item is, the player's bag, item icons and meshes | A chest or a villager's load is not here, but in `town/` and `villagers/` | `ItemCatalog.cs`, `Inventory.cs` |
| Navigation, `navigation/` | Where someone can stand, and the path between two cells | Only finds the path. `Walker` follows it | `WalkGrid.cs`, `Pathfinder.cs` |

### The rules

| System | Responsible for | Where it ends | Start with |
|---|---|---|---|
| Town, `town/` | The stock, the goals, the jobs, the money, trade, rails, and other towns | Chooses the work. The villagers do the walking and the work | `Towns.cs`, `Town.cs` |
| Villagers, `villagers/` | Who the villagers are, their needs, walking, and carrying out an errand | Asks the town for an errand, and doesn't know why it is useful | `Villagers.cs`, `work/Worker.cs` |
| Building, `building/` | Whether a room counts as a home or a mill, saved designs, construction sites, and planning roads | Says what is missing on a site. Builders are villagers, sent by `town/work/BuildWork.cs` | `BuildingInspector.cs`, `sites/ConstructionSites.cs` |
| Machines, `machines/` | How much faster a station works near a running machine | Answers a question. The task that works at the station asks it | `Machines.cs` |
| Crafting, `crafting/` | The recipes, and crafting from the bag | Villagers use the same recipes, but through `town/work/CraftTask.cs` | `Recipe.cs`, `Crafter.cs` |
| Progression, `progression/` | The current stage, its goals, and which recipes are unlocked | Doesn't know towns. It receives a function that counts things | `Progression.cs` |
| Exploring, `exploring/` | Old chests, the old map, and the way home | The ruins themselves come from the terrain generator | `OldChests.cs`, `OldMap.cs` |

### The player and the screen

| System | Responsible for | Where it ends | Start with |
|---|---|---|---|
| Player, `player/` | Moving, the cameras, aiming, breaking, placing and using | Reports that a block was used, and doesn't know which screen opens | `Player.cs`, `BlockInteractor.cs` |
| UI, `ui/` | The HUD and all the screens | Reads the rules and calls them from its buttons. It doesn't decide what is allowed | `screens/UseScreens.cs`, `screens/PanelScreen.cs` |
| Debug, `debug/` | The overlay and the debug keys | Only `Main` knows it | `DebugTown.cs` |

`dev/` contains labs, benchmarks and test helpers. The game never uses it.

## Inside the town

`Towns` holds what all the towns share: the money (`Purse`), the rails, the shipments, and the fixtures of the whole world.
Each `Town` has its own villagers, chests, goals, construction sites and trade. Its main parts form a circle:

```mermaid
flowchart LR
    subgraph town["One Town"]
        goals[StockGoals<br>what should be in stock]
        sites[ConstructionSites<br>what should be built]
        priorities[Priorities<br>what comes first]
        work[TownWork<br>finds the next errand]
        chests[Chests<br>the stock]
        villagers[Villagers<br>do the errands]
        log[ProductionLog<br>what was made and used]
    end
    goals --> priorities
    sites --> priorities
    priorities --> work
    work -->|errand| villagers
    villagers -->|goods| chests
    villagers -->|made, used| log
    chests -->|what is missing| goals
```

- **Land.** `Towns.FindAt(position)` says which town owns a place. The first town owns everything that isn't within 128
  blocks of another town's flag.
- **Fixtures.** `Fixtures` remembers where furniture, chests, stations and rails stand, because searching the world would
  take too long. Each town sees only the part on its own land. Chests, buildings, machines and minecarts all start from it.
- **Special jobs.** Foremen, merchants and carriers have no stock goal. `Crews`, `Sales` and `Shipments` register a
  function with `TownWork.AddSpecialJob()` to provide their errands.
- **Far away.** Villagers only work where chunks are loaded. When a town has nobody in a loaded chunk, `DistantWork` changes
  its stock by the hourly average of its last day of work. Minecarts and shipments continue as usual.

## How the systems talk to each other

There are three ways, and each one has its purpose.

| Way | Used when | Example |
|---|---|---|
| A method call | The caller knows the other system | `TownWork` asks `Chests.FindNearest()` |
| A function passed in | A lower system needs an answer from a higher one | `Progression` receives `Towns.CountFor` |
| An event | Something happened, and the sender doesn't need to know who cares | `World.BlockChanged`, `BlockInteractor.BlockUsed` |

Godot signals do the same as events. They connect nodes in `main.tscn`, such as the player and the loading screen.

These types are the main contracts between systems:

| Type | What it hides |
|---|---|
| `IBlockSpace` | The chunks. Rules read and change blocks through it, and tests replace it with a small sketch of blocks |
| `BlockRegistry`, `ItemCatalog` | The data files of blocks and items |
| `WalkGrid` | How blocks decide where one can walk |
| `Errand` and `Step` | What a job consists of. The town creates errands, and a `Worker` carries out the steps |
| The `...State` records | How a system is saved |

## What happens when...

### ...a block changes

Everyone changes blocks the same way: the player, a builder or a growing plant.

```mermaid
sequenceDiagram
    participant Any as Player, villager<br>or plant
    participant World
    participant Growth
    participant Towns
    participant Worker as Worker thread
    Any->>World: SetBlock()
    World->>World: changes the chunk, remembers the edit
    World->>Growth: BlockChanged
    World->>Towns: BlockChanged
    Towns->>Towns: Fixtures first, then the buildings<br>and sites of each town
    Note over World: next frame
    World->>Worker: mesh this chunk again
    Worker-->>World: triangles
    World->>World: shows the new mesh and collision
```

`SetBlock()` returns false and changes nothing where no chunk is loaded, or on a resource node. Otherwise, the rules are up
to date as soon as it returns, and only the picture comes a little later. The order inside `Towns` matters, because
buildings are checked against the fixtures.

### ...a villager works

```mermaid
sequenceDiagram
    participant Villagers
    participant TownWork
    participant Priorities
    participant Task as WorkTask<br>or BuildWork
    participant Worker
    Villagers->>TownWork: FindErrand(worker)
    Note over TownWork: first load, needs, tools
    TownWork->>Priorities: ListToDo(worker)
    Priorities-->>TownWork: duties, in order
    TownWork->>Task: FindErrand()
    Task-->>TownWork: an errand, or the reason why not
    TownWork-->>Villagers: the choice
    Villagers->>Worker: Start(choice)
    loop every tick, until the errand ends
        Worker->>Worker: does the current step
    end
```

The reason is as important as the errand: the screens show it to the player, for example "No flour in the chests".

### ...the player uses a block

`BlockInteractor` finds the block and raises `BlockUsed`. `UseScreens` finds the town that owns the place, and its
`TownScreens` opens the right screen. `UseScreens` itself handles what isn't part of a town, such as an old chest or
a flag where no town is founded yet. An open screen reads the town twice a second, and its buttons call methods of the town.

Messages go the other way: a rule raises an event, and the UI or `Main` turns it into a text on the HUD.

### ...the player walks into new land

`Main` tells `World` the new chunk. `ChunkStreamer` decides which chunks are needed, `ChunkQueue` gives them to worker
threads, and `ChunkPresenter` turns the results into nodes, a few in each frame.

**Only chunk jobs run on other threads.** They receive data that never changes, and return plain data. Everything else,
including all the rules, runs on the main thread and needs no locks. The only lock is in the terrain generator's `PlanCache`,
because several workers use it at once.

### ...the game saves and loads

A world is its seed, the changed blocks, and one state record for each system that has something to remember. Chunks are
never saved: they are generated again, and the changes are applied on top.

- **Saving:** `GameSaver` asks each system for its state, and `WorldSave` writes the files. The state records are the
  format of `world.json`: `SaveJson` turns them into JSON as they are.
- **Loading:** `SaveJson` refuses a file that doesn't match the records exactly. You then get a new world that is never
  saved, so the file stays as it is. Otherwise, `Main` reads the state first, because the towns find their fixtures in
  the changed blocks. Then come the player and the other systems, the new towns, the first town, and `World.Start()` at
  the end.

The first town is saved in the sections `villagers` and `town`. The others are together in `new_towns`.

## Who advances the time

| Who | What |
|---|---|
| `Main`, each physics tick, once the world is loaded | `Growth`, then `Towns` (each `Town`, then `Shipments`), then `Progression` |
| `Villagers`, one node for each town, each physics tick | Paths, errands, and every villager |
| `World`, each frame | Loading and showing chunks |
| Other nodes | Themselves: the player, the time of day, the doors, the HUD |

Slow work has a limit, so that a crowd doesn't freeze the game. In each tick, a town looks for one errand and explores about
200 cells for paths. In each frame, the world has a budget of a few milliseconds to scan for chunks and show them.

## Where the boundaries are soft

All the folders are compiled together, in one project and one namespace. The compiler doesn't stop a class from using
any other, so the layers above are a habit, not a guarantee. The exceptions today:

| Exception | Why |
|---|---|
| `world/save/` knows the systems above it | It collects their state records. Only its folder is in `world/` |
| `building/` knows the player and one UI class | `DesignPlacer`, `BuildingPicker` and `RoadPlacer` are tools in the player's hands. They sit beside the rules they use |
| `blocks/doors/Doors.cs` knows the player and the towns | Doors open for whoever is near |
| `world/environment/` knows the player | The air effects follow the player, and debug keys change the time |
| `world/generation/landmarks/` knows `exploring/` | Ruins contain old chests and their loot |
| `player/BlockInteractor.cs` knows `AimHint` in the UI | It describes the block that the player aims at |
| `crafting/ItemFacts.cs` knows the player's hunger | It explains to the player what a meal does |

Inside a layer, folders may know each other. The closest pair is `town/` and `villagers/`: the town creates errands for
workers, and `Villagers` calls `TownWork` to get them. Read them together.

# Reading the code of the town

Where to start, what each part does, and in which pull request it came. The rules for writing code are in
[conventions.md](conventions.md), and how to play is in [playing_the_core_loop.md](playing_the_core_loop.md).
[architecture.md](architecture.md) shows how the parts fit together.

## What to read first

1. `town/Town.cs`: everything that one town has, created in one place. Its constructor is the best list of the systems.
2. `villagers/work/Worker.cs`: what one villager does. A worker has an errand, and an errand is a list of steps: go there, work,
   take, put down.
3. `town/work/TownWork.cs`: chooses the next errand. First putting down what is in the hands, then sleep and food, then a tool or a cart,
   then the job.
4. `town/work/WorkTask.cs` and `CraftTask.cs`: one kind of work, such as baking bread. Each one is a `.tres` file in `town/work/data/`.
5. `town/work/StockGoals.cs`: what the town should have, and so what there is to do.
6. `building/BuildingInspector.cs`: which rooms count as a home, a mill or a smithy.
7. `Main.cs`: creates the shared objects and passes them on.

`town/work/TownWorkTest.cs` shows the same rules at work, in a few lines each.

## Each part, and where it came from

The number is the pull request that added it. Later ones often changed it.

| Part | Start with | Pull requests |
|---|---|---|
| Gathering and crafting by hand | `player/BlockInteractor.cs`, `crafting/Crafter.cs` | 34, 35 |
| Buildings | `building/BuildingInspector.cs`, `building/Room.cs` | 36 |
| Selling and hiring | `town/trading/Trade.cs`, `Recruiter.cs` | 37 |
| Jobs, chests and stock goals | `town/work/TownWork.cs` | 38, 39, 47, 70, 80 |
| Stages and what they unlock | `progression/Progression.cs` | 39, 77 |
| Saved designs and builders | `building/designs/`, `building/sites/`, `town/work/BuildWork.cs` | 41, 44, 63, 64 |
| Tools, carts and the water wheel | `town/work/Equipment.cs`, `machines/Machines.cs` | 48, 50 |
| Groups who ask to join | `town/arrivals/Arrivals.cs` | 54, 67 |
| Crews with a foreman | `town/crews/Crews.cs` | 56 |
| What people do first | `town/work/Priorities.cs`, `ui/widgets/PriorityList.cs` | 97 |
| Rails and minecarts | `town/rails/Rails.cs`, `Minecarts.cs` | 57 |
| A town while the player is far away | `town/production/DistantWork.cs` | 58 |
| Several towns | `town/Towns.cs`, `town/founding/Founder.cs` | 59, 60, 75 |
| Goods between towns | `town/shipping/Shipments.cs` | 60, 72, 73 |
| Merchants | `town/trading/Sales.cs` | 76 |
| The map | `ui/screens/map/MapScreen.cs` | 61, 74 |
| Roads and rails drawn on the map | `building/roads/RoadPlanner.cs` | 62, 66, 69, 82 |
| Where time goes, and the days of a town | `villagers/work/TimeUse.cs`, `town/history/` | 68, 83, 85 |
| Old chests, old maps and the way home | `exploring/` | 71, 78, 86, 88 |
| How villagers look: what they carry, talking, names | `villagers/look/VillagerLook.cs`, `villagers/Chats.cs` | 32, 81, 90, 91 |
| The direction of furniture and steps | `blocks/Facing.cs` | 35 |
| Testing keys | `debug/DebugTown.cs`, `debug/DebugSettlement.cs` | 39, 89 |
| Screens | `ui/screens/PanelScreen.cs`, `ui/widgets/Widgets.cs` | 40, 43, 45, 49, 52, 53 |

## To change the content

Most content needs no code. Copy a `.tres` file and change it in the editor.

| To add | Copy a file in |
|---|---|
| An item, a block, a recipe | `items/data/`, `blocks/data/`, `crafting/data/` |
| Work that villagers do for a recipe | `town/work/data/`. Its job must be in one crew: `town/crews/data/` |
| A piece of furniture or decoration | `blocks/data/`, with `ModelBoxes`. `Facing` gives it a direction, and the `Part` of a box makes it join its neighbors |
| A kind of building | `building/data/`: one special block, and what else the room needs |
| A machine | `machines/data/` |
| A stage | `progression/data/` |

Saves use the names of these files, so don't rename them. Tests check that recipes and drops name items that exist, and that every job is in one crew.

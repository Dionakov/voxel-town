# How the world is generated

A guide to `world/generation/`, in the order the code was reviewed. Each chapter came with its own
pull request, so the chapter and the code it explains can be read side by side.

```mermaid
flowchart LR
    seed([seed]) --> shape[TerrainShape<br>height and biome<br>of any column]
    shape --> plan[ColumnPlan<br>what the 9 stacked<br>chunks share]
    plan --> canvas[ChunkCanvas<br>the blocks of<br>one chunk]
    canvas --> mesh[ChunkMesher<br>triangles]
```

Three rules explain most of the code:

1. **The world is a function.** The same seed and position always give the same block. Nothing is
   remembered, so chunks can be built in any order, on any thread, and thrown away.
2. **A chunk never asks its neighbor.** A tree on a chunk's edge is planned by both chunks, each
   draws the part it can see, and they agree because both used rule 1.
3. **Plan once, draw many times.** Deciding *what* is there is slow and doesn't depend on the
   layer. It is done once per column of 9 chunks. Drawing is done for each chunk.

Words used everywhere:

| Word | Meaning |
|---|---|
| Block column | One x and z, from the bottom to the top of the world |
| Chunk | 16×16×16 blocks |
| Chunk column | The 9 chunks stacked at one place |
| Padding | One extra block on every side of a chunk (18×18×18 stored), so a chunk can tell which of its faces are hidden without asking its neighbor |
| Surface height | The y of the first air block. The top ground block is one lower |
| Noise | A smooth random function of x and z, from about -1 to 1. `frequency` sets how fast it changes |
| Cell | A square of the world that holds at most one of something: a tree, a node, a landmark |

The numbers that shape the terrain (heights, biome borders, rivers, lakes, ravines) are all in
`Terrain`.

A slice through a finished world:

![A slice through the world, with the chunk grid](../images/world_generation/section.png)

## 1. Tools to look at worlds, and faster meshes

**Look at worlds.** `dev/world_tour/world_tour.sh` has three commands:

- `map 42 1200 map.png` draws a world from above in a few seconds. The numbers are the seed and the size in blocks.
- `photos plan.json folder` opens the game and takes pictures from chosen spots.
- `cost` measures how long columns take to generate and mesh. Run it before and after a change.

**Faster meshes.** `ChunkMesher` turns blocks into triangles, and only faces that touch something
see-through are drawn. Most blocks are buried, so most of the work was finding out that there was
nothing to draw.

`_find_visible_blocks` answers that for a whole column of blocks at once, in two steps.
`_read_columns` turns each column into one number, where bit `y` is 1 if the block at height `y` is
opaque. `_remove_buried_blocks` then finds the blocks that are opaque and whose 6 neighbors are too:

```
around  = left & right & front & back      (4 other columns, same bit)
buried  = around & (here >> 1) & (here << 1)      (the block above, the block below)
visible = here & ~buried
```

Three `&` operations handle 18 blocks each time, instead of 6 lookups per block.

The other two speedups use the same idea of doing more per step. `CubeEmitter` appends the 6
normals of a face as one array. `ChunkData.compute_is_enclosed` first checks for "all stone".


## 2. Plan a chunk column once

Before, each of the 9 chunks in a column worked out the same heights, trees and nodes again. Now
`TerrainGenerator.generate` asks for a `ColumnPlan` first, and all 9 share it.

- **`ColumnPlan`** holds the height and the biome of the 18×18 block columns, then the features that
  stand there. It is never changed once built, so several threads can read it safely.
- **`PlanCache`** keeps the last plans. Two threads may build the same plan at the same time. That
  wastes a little time but gives the same result (rule 1), and is simpler than making one wait.
- **Placers are split in two.** `plan_…` decides, once per column. `draw` writes blocks, once per chunk.

The plan also lets `generate` leave early. Above the highest block, the shared `empty_chunk` is
returned. Below `lowest_non_stone`, the shared `stone_chunk`. Neither needs its blocks filled.

The arrays are flat. For column `x, z` in the chunk, the index is `(x + 1) + (z + 1) * 18`. The
`+ 1` is the padding. `to_local` and `to_block` go the other way.


## 3. Where biomes are: landform and climate

![From two noises to a world](../images/world_generation/layers.png)

Biomes used to sit on one line, so mountains only ever touched hills. They now sit on a grid,
in `TerrainShape`:

- The **landform** noise picks the row: mountains, hills, plains, lowlands. It changes every 100 blocks or so.
- The **climate** noise picks the column: frozen, cool, mild, warm, hot. It changes much more slowly, so a cold region holds several landforms.

`BiomeRegistry.build_grid` fills the grid from the biome files. A biome lists the `climates` it
claims in its `landform` row. One biome per row claims none: it is the fallback for every free cell.

**Heights blend, biomes don't.** Near a border the heights of both biomes are mixed (`_get_height`
across landforms, `_get_row_height` across climates), so there is no cliff. `BLEND_START`
and `BLEND_END` keep the mix narrow, and away from a border only one noise is computed. The blocks can't blend, so
`_get_biome_id` shifts each column by a tiny random amount (the *jitter*), which mixes the two
grounds along the line.

**A good start.** Godot's noises are 0 at their origin for every seed, so every world used to start on
the same border. `_move_to_a_good_start` slides all the noises together to a random place, checks
the center, and tries again until it likes it: open plains around, other biomes within 160 blocks.

**Numbers to play with:** `LANDFORM_JITTER`, `START_VARIETY_RADIUS`, and `frequency` in
`biome_noise.tres` and `climate_noise.tres`. Look at the result with `world_tour.sh map`.


## 4. Water, rivers, lakes and ravines

**Water never flows.** It is a block placed by the generator, always up to `WATER_LEVEL` (63). In
`TerrainGenerator._fill_columns`, a column whose surface is lower gets water on top, and sand or
clay as its bed. When a block next to water is removed, `World.remove_block` puts water in its place
instead of air.

**Carvers change heights.** Each takes the height of the ground and returns a new one. `sample`
calls them one after the other:

| Carver | Where it cuts |
|---|---|
| `RiverCarver` | Where a noise is close to 0. Those places form long winding lines that never end |
| `LakeCarver` | Where a noise is high. Those places are blobs. Where it is even higher, an island rises |
| `RavineCarver` | Close to 0 again, but only in high ground, and only where a second noise allows it. So ravines have two ends |

A river through a mountain cuts a valley, and the valley is wider when the ground is higher
(`VALLEY_WIDENING_PER_BLOCK`). Otherwise its sides would be cliffs.

**Drawing it.** Water has its own mesh and shader, because see-through things are drawn after
the rest. `WaterEmitter` skips the faces between two water blocks, and puts the surface at 0.85 of
a block so that banks show. Its shader is more see-through when you look straight down.

**Starter ores stay dry.** `NodePlacer` treats a flooded spot as very steep ground, and draws the
whole starter layout again, up to 60 times, until the three ores are out of the water.


## 5. Trees and plants

**Trees.** `TreePlacer` cuts the world into 8×8 cells, and each cell holds one tree at most. The cell
and the seed give the random numbers, so every chunk near the tree finds the same one (rule 2).

What the tree looks like comes from a `TreeSpecies` file: trunk block, leaves block, trunk height and
canopy shape. A biome lists its species, and listing one twice makes it twice as common. Boulders and
fallen logs are species too: they are placed the same way, and only the drawing differs.

**Small plants** are planned last, on what is left of the ground:

| Script | Adds |
|---|---|
| `GroundPatchPlacer` | Patches of other ground, such as bare stone on hills |
| `GroundPlantPlacer` | Grass, flowers and mushrooms, by a chance per block. Reeds next to water |
| `ForagePlacer` | Fields of flowers or wheat, one per 24×24 cell. They replace the plants above |

**Why the order matters.** `ChunkCanvas.put_over_air` never writes over a solid block. So whoever draws
first wins: nodes, then trees, then plants. The exception is a trunk, which may replace leaves.

**To add a kind of tree:** copy a file in `features/trees/`, change its blocks, and add it to
`tree_species` in a biome.


## 6. Twenty biomes

Almost everything here is data: one file per biome in `biomes/data/`. The main fields:

| Field | Meaning |
|---|---|
| `landform`, `climates` | Its cells in the grid (chapter 3) |
| `height_noise`, `height_curve` | The noise gives a number, the curve turns it into a height. A flat curve gives plains, a steep one gives cliffs |
| `rise_curve`, `edge_height` | For tall biomes: start low at the border and rise towards the middle |
| `surface_block`, `below_block`, `shore_block` | What the ground is made of |
| `tree_density`, `tree_species`, `ground_plants` | What grows there |

Which biome sits where:

| | Frozen | Cool | Mild | Warm | Hot |
|---|---|---|---|---|---|
| **Mountains** | Ice peaks | High plateau | *Mountains* | Volcanic land | Mesa |
| **Hills** | Snowy forest | Pine forest | *Hills* | Autumn forest | Red canyon |
| **Plains** | Snowfield | Birch meadow | *Plains* | Blossom grove | Savanna |
| **Lowlands** | Frozen lake | Marsh | Forest | Jungle | *Desert* |

Names in *italics* are the fallback of their row.

**Two biomes have code**, because a file can't describe them. `StrataBiome` (red canyon, mesa) colors
the rock by its height, so layers run level through every cliff, and rounds the ground into terraces.
`VolcanicBiome` replaces the ground with magma where a noise is close to 0: the river trick again.

**Columns come from templates.** A biome builds its possible columns once
(`_build_column_templates_with`): "surface at 5", "surface at 6" and so on. Filling a chunk copies
them, which is much faster than choosing block by block.

**To add a biome:** copy a file, give it a new `id` and `name`, and claim a free or fallback cell. A
cell can only have one biome, and a test checks that none is empty.


## 7. Landmarks

A landmark is a place worth walking to: a ruin, a giant tree, a bridge. There is one per 144×144 cell
at most.

| Class | Its job |
|---|---|
| `Landmark` | One kind. Its file says which biomes it fits and how common it is, `fits` checks the ground, `draw` builds it |
| `LandmarkPlan` | One landmark in the world: a dictionary from position to block |
| `LandmarkPlacer` | Decides which landmark stands where, and gives each chunk column its blocks |
| `OldRoadPlacer` | Joins landmarks that people built, when they are less than 280 blocks apart |

**Two steps again.** `_plan_site` finds the spot and the kind, and is cheap. `_plan_landmark` builds
all its blocks, and only runs when a chunk needs them. Roads look at many cells but only need the sites.

**`reach` is a promise.** A landmark may not write farther than that from its center. Chunks farther away
don't look at it, so a block outside would be missing in some chunks. A test checks every kind.

**`draw` works with offsets** from the center of the landmark at ground level. `put_box` fills a box, with air
to clear a room. `put_support` goes down to the real ground, so nothing floats on a slope.

**Good first reads:** `stone_circle.gd`, then `ruined_house.gd`, then `broken_bridge.gd`.

**To add a landmark:** write a script in `kinds/` that extends `Landmark`, and a file in `data/` that uses
it. Nothing else needs to change, because the registry loads the folder.


## 8. More landmarks

Twenty-eight more, all built with the tools of chapter 7. You don't need to read them all. These show
something new:

| Kind | What to look at |
|---|---|
| `lake_landmark.gd` | A base class for what stands on a lake bed: shipwrecks, reefs, sunken temples |
| `abandoned_mine.gd` | Looks in four directions for a hillside to dig into. `node_anchors` puts an ore node at the end |
| `ravine_bridge.gd` | `find_center` lets it leave the picked spot: it looks around for a ravine narrow enough to cross |
| `mountain_stream.gd` | Walks downhill one step at a time to find where the water goes |
| `sinkhole.gd` | A ledge that winds down along the wall |
| `step_pyramid.gd` | One script, two landmarks: the jungle temple and the desert pyramid only differ by their file |

The rest are shapes: read one when you meet it in the game and wonder how it's made.

**`weight` keeps things fair.** A landmark that only fits a rare biome gets a high weight, so that it is
still found. A test looks for every kind in three worlds.


## 9. Air, sky and names

None of this changes the blocks. `BiomeAir` and `PlaceName`, two nodes in `main.tscn`, look at where the
player is twice a second:

- **`BiomeAir`** fills the air around the player with the biome's `AirEffect`: snow, petals, embers, dust, fireflies. The particles are made on the graphics card. A collider that sees the ground from above stops them at roofs.
- It also moves **`DaySky.tint`** slowly to the biome's `sky_tint`. The tint is as bright as the sky was, so nights stay dark.
- **`PlaceName`** shows the name of a landmark the first time, and of a biome after 2 seconds inside, so walking along a border doesn't flash names.

Pictures of everything in the world: [world_generation_ideas.md](../world_generation_ideas.md).

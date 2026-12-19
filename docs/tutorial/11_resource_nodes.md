# Part 11: Resource Nodes

**Act II: Alone in the wild**. Previous: Part 10, Gathering and tools. Next:
Part 12, Crafting by hand.

*The design decisions behind this part are in `docs/design/11_resource_nodes.md`
(validated before writing). When the two disagree, the design file wins.*

---

## Goal

Walk out of spawn. Thirty blocks away, a grey boulder sits half-buried in
the grass, orange crystals sticking out of it: a copper node. Look at it:
"Copper node · Normal". Hold the mouse with a pickaxe: the boulder trembles,
and every two seconds it pops and a copper ore lands in your hotbar. It
never runs out, it never disappears, and nothing you do can remove it. Far
away, in the hills, you find an iron boulder bristling with glowing
crystals: a pure node, twice as fast.

**Why this matters for the game:** nodes are where automation starts.
Every tier (Part 16) is paid in items made from ore, and ore only comes from
nodes. Because nodes are infinite and permanent, tech progress never eats
the world: broken world blocks go to the town, nodes go to the factory
(*DESIGN.md, Resources*). A node is also a **place**: later a villager
stands at it (Part 19), and a miner sits on it (Part 27). Finding a pure one
far away is the first reward for curiosity.

**What you'll learn**
- **The one hard idea: deterministic placement with rarity.** Every chunk
  must agree on where the nodes are, what they are and how pure, from the
  seed alone, with weights that change with the biome and the distance from
  spawn, plus a guarantee that a few exist near spawn whatever the seed.
- A block that is a *place*: one anchor and filler blocks under a model, so
  every grid system (raycast, saves, edits, pathfinding later) keeps working
- Building a low-poly model in code that fits a pixel-textured voxel world
- Versioned saves: upgrading old files, and what to do when the generator
  changes under an existing world

**Time:** 3 evenings, 7 steps. 11.3 (the model) and 11.5 (placement) are
the long ones; 11.1, 11.6 and 11.7 are short.

---

## Where you are

- `BreakRules.break_seconds()` is `hardness`, divided by `tool.speed` when
  the tool's kind matches, times 3 when it can't harvest. Stone pickaxe
  speed is 2, steel 4. Stone (hardness 4) takes 2 s with a stone pickaxe.
- `BlockBreaker.update()` returns `true` once, when the time is reached;
  `Player._break_block()` then rolls drops and sets air. Nothing loops.
- `ChunkMap.set_block()` accepts any id anywhere, and the static
  `ChunkMap.apply_edits()` writes every stored edit over the generated
  chunk. Nodes need both to refuse.
- `ChunkMesher.build_arrays()` meshes every non-air block, and
  `Chunk.apply_arrays()` builds the **collision from the mesh**. So a block
  the mesher skips has no collision: the boulder brings its own.
- `ChunkPresenter._build_node()` returns `null` when the arrays are empty,
  and `ChunkEntry.meshed()` frees the old node when it gets `null`.
- `TerrainGenerator`: tree cells of 8, `_plan_tree()` (rng order: roll,
  offset x, offset z, height), `_place_tree()`, `_put_block()` which writes
  **only over air** (and log over leaves). Trunks start at
  `get_surface_height()`: that's the first air block of a column.
- `BlockRegistry` builds per-id tables (`_opaque_by_id`, `_face_layers`)
  for hot loops, `_enrich_blocks()` computes fields (particle color), and
  `_assert_chunk_data_ids()` checks the `ChunkData` ids. Ids 0–7 are taken
  (air, stone, dirt, grass, sand, snow, log, leaves).
- `WorldSave` saves a **block palette by name**: two block types with the
  same `name` would collide. There is no version in the files yet (8.6 was
  skipped on purpose: it lands here, in 11.7).
- `ItemRegistry` gives non-block items a `SpriteMesher` mesh from their
  icon: ore items will show in the hand for free. Their icons are ready in
  `items/icons/` (`iron_ore`, `copper_ore`, `coal`, `limestone`, 128 px like
  `stick.png`).
- `BreakCrack` draws the crack cube and emits the particle bursts at the
  face you look at. It listens to `Player.new_look_target` and
  `block_breaker_progress_changed`.

---

## 11.1 Nodes as data

**Why.** Before anything shows in the world, the game must know what a node
*is*: which ore it gives, how pure it is, how long a cycle takes. All of it
data, like blocks and items.

**How it works.** A node is two kinds of blocks:

```
side view of one node, footprint 2×2×2         block types
												 anchor: "Iron node · Pure"
	  ┌────┬────┐   ← filler  filler   (air)     filler: "Node filler"
  ────┼────┼────┼────  ground level              (one shared by every node)
	  │ A  │    │   ← anchor  filler   (ground)
	  └────┴────┘
```

- The **anchor** is the node itself: its block type says iron, pure. It
  sits at the footprint's **lowest corner** (smallest x, y and z).
- The **fillers** are solid, invisible blocks that fill the rest of the
  footprint. One shared type: a filler only says "part of a node".
- Purity is **part of the anchor's block type**: `iron_node_impure`,
  `iron_node`, `iron_node_pure`. 4 resources × 3 purities = 12 anchors.
  No extra system: ids are all a chunk stores, and ids are all a save needs.

The node part of a block type is a small resource:

```
ResourceNodeType                 multiplier   hardness = 4 ÷ multiplier
  kind: &"iron"                  impure 0.5   8   → 4 s stone pick, 2 s steel
  purity: Purity.PURE            normal 1     4   → 2 s,            1 s
  crystal_color: Color           pure   2     2   → 1 s,            0.5 s
  rock_layer: int  (texture of the boulder's rock)
```

A node is mined in cycles: one cycle = one `break_seconds()`, so a normal
node with a stone pickaxe gives 30 ore per minute, a pure one with steel
120. Hardness is *computed* from purity, never typed by hand: two numbers
that must agree should be one number.

**Your turn**

1. `blocks/resource_node_type.gd`: `class_name ResourceNodeType extends
   Resource`, with `enum Purity { IMPURE, NORMAL, PURE }`, the four exports
   above, `const BASE_HARDNESS: float = 4.0` and a static
   `multiplier(purity) -> float`.
2. `BlockType`: `@export var resource_node: ResourceNodeType` (null for
   ordinary blocks) and `@export var is_chunk_meshed: bool = true`.
3. `blocks/data/node_filler.tres`: id 8, solid, **not** opaque, not meshed, no
   drops. `ChunkData.NODE_FILLER_ID = 8`, checked in
   `_assert_chunk_data_ids()`.
4. Twelve anchors, ids 9–20, named `"Iron node · Impure"`, `"Iron node ·
   Normal"`, … (unique names: the save palette uses them). Solid, not
   opaque, not meshed, `tool_kind` pickaxe, `needs_tool`. Faces: the ore
   tile (never drawn, but `_enrich_blocks()` averages them into the
   particle color). One drop: its ore, 1×. Make one, then duplicate it in
   the FileSystem dock.

   | Resource | Item | Crystal color | Rock |
   |---|---|---|---|
   | Iron | `iron_ore` | grey-silver | stone tile |
   | Copper | `copper_ore` | orange | stone tile |
   | Coal | `coal` | black | stone tile |
   | Limestone | `limestone` | off-white | a pale stone tile |

   Pick the colors from the sheet's ore tiles (the color picker's dropper
   works on the texture preview).
5. Four items (`max_stack` 100, no block, no tool) with the icons from
   `items/icons/`.
6. `BlockRegistry`:
   - `_enrich_blocks()` sets an anchor's `hardness` from its purity.
   - Two new per-id tables like `_opaque_by_id`: chunk-meshed, and
	 node part (anchor or filler). `is_node_part(id)` reads the second.
7. `ChunkMesher.build_arrays()`: skip blocks that aren't chunk-meshed, next
   to the air test (a table read, no resource lookup in the hot loop).
8. Tests in `blocks/breaking/break_rules_test.gd`: a normal node with a stone
   pickaxe takes 2 s, a pure one with steel 0.5 s, by hand it drops nothing.

**Check:** the game starts (the registry asserts pass), the ore items show
in the bag with their icons (add them to `Main.starting_items` for now), and
the tests pass. No item places a node block: nodes are never placed by the
player.

<details><summary>Stuck?</summary>

The hardness is set at load, so the `.tres` files can keep any value
there. If a test builds its fixture in code (like 10.4's), set the hardness
in the fixture from `BASE_HARDNESS / multiplier()` too, or call the same
helper `_enrich_blocks()` uses.
</details>

**Think:** why one shared filler type, and not a filler per resource?
What would a filler per footprint *offset* (7 types) buy you?

---

## 11.2 One boulder, by hand

**Why.** The footprint crosses chunk borders, it's half in the ground, and
it must refuse every edit. Prove all of that with **one node at a fixed
spot**, drawn as a plain box, before any randomness or modelling (the same
trick as 10.1.3's single tree).

**How it works.** Three owners, three jobs:

```
generator (worker)  writes anchor + fillers into the 18³ array, wherever
					they fall (padding included), and lists the anchors
					that are INSIDE this chunk in ChunkData.node_anchors
ChunkMap            refuses set_block() on node parts; apply_edits() skips
					edits that land on them
ChunkPresenter      for each anchor in node_anchors, adds a boulder
					(model + StaticBody3D box) as a child of the chunk node
```

- **Where it sits.** Footprint columns `x..x+1`, `z..z+1`. Ground height =
  the **lowest** `get_surface_height()` of the four columns. Bottom layer
  at ground − 1 (replaces the top ground blocks), top layer at ground (in
  the air). On a slope, the uphill side keeps its ground above: the
  boulder is half-buried in the hill.
- **The node is written last over the terrain and first before trees**:
  it overwrites whatever is there (unlike `_put_block()`), and the trees'
  `_put_block()` then can't overwrite it (it only writes over air).
- **The boulder belongs to the anchor's chunk.** The neighbors hold
  fillers in their blocks, but only the anchor's chunk spawns the model.
- A chunk with anchors must **always get a chunk node**, even when the
  mesh arrays are empty: the boulders live under it, and are freed with it.

**Your turn**

1. `world/resource_nodes/node_footprint.gd`: `class_name NodeFootprint`, `const SIZE:
   Vector3i = Vector3i(2, 2, 2)`, static `get_cells(anchor) ->
   Array[Vector3i]`, and static `find_anchor(block_position,
   get_block: Callable) -> Variant`: the anchor whose footprint contains
   this block, or `null`. From a filler, the anchor is one of the 8
   positions `block_position - (0|1, 0|1, 0|1)`; nodes are always at least
   8 blocks apart (11.5), so the first anchor found is the right one.
2. `TerrainGenerator`: a `_put_node(blocks, local_anchor, block_id) -> int`
   that force-writes the 8 blocks (inside the 18³ array only) and returns
   how many **air blocks inside the chunk** it filled, for `air_count`.
   For now call it once, for one hard-coded node at columns **(15, 15)**:
   its footprint touches four chunks.
3. `ChunkData.node_anchors: Array[Vector3i]` (local positions inside the
   chunk). `duplicate()` copies it (`apply_edits()` duplicates shared
   chunks).
4. `ChunkMap.set_block()`: return `false` when the current block is a node
   part. `apply_edits()`: skip an edit when the generated block is a node
   part.
5. `world/resource_nodes/boulder.gd`: `class_name Boulder extends Node3D`. In `_init`,
   for now: a `MeshInstance3D` with a 2×2×2 `BoxMesh` (any bright
   material), and a `StaticBody3D` with a 2×2×2 `BoxShape3D`, on the same
   collision layer as `chunk.scn`'s body. Position: the footprint's center
   for the box, `anchor + Vector3(1, 1, 1)`.
6. `ChunkPresenter`: on chunk load, one `Boulder` per anchor under the
   chunk node; `_build_node()` creates the node when the arrays are empty
   but there are anchors.

**Check:**
- The box stands at (15, ?, 15), half in the ground, across the four
  chunks. Fly around it with the chunk outline on (`debug_toggle_chunk_outline`).
- You can't walk through it. You can't break it (it cracks forever with
  nothing happening: 11.4 fixes that). You can't place a block inside it,
  and placing against it works.
- Walk away until its chunks unload, come back: still there, no
  duplicate. Quit and reload: same.
- The 10.1 padding check (neighbor chunks agree on every padding block,
  in all directions) still finds 0 mismatches: ask Ziva to run it again if
  you don't have it as a script.

<details><summary>Stuck?</summary>

The box is floating or sunk too deep: the footprint's bottom layer is at
the lowest surface height **minus one**, and the box's center is one block
above the anchor (the anchor is the bottom corner block, the box spans
two). If the chunk with the anchor has nothing else to draw (high above
the hills), its node was never created: check `_build_node()`.
</details>

**Think:** an old save has an edit at a spot where a node now stands
(you broke the grass there before Part 11). `apply_edits()` drops it. Is
there any case where dropping an edit loses something the player cares
about?

---

## 11.3 The boulder

**Why.** A box says "test object". A boulder with crystals says "this is a
place, and it's worth something", and its crystals tell you what and how
pure before you even look at the name.

**How it works.** Built once in code, cached, shared:

```
one rock body (same shape for every node)  + crystals (per anchor block type)
  a "lathe": rings of 8 points, stacked       count:  impure 2, normal 4, pure 7
	y 0.0   the footprint's square × 1.08     color:  ResourceNodeType.crystal_color
	y 0.5   the footprint's square × 1.02     pure:   a slight glow (emission)
	y 0.95  between square and round, r 1.0
	y 1.3   almost round, r 0.75            each crystal: a thin square prism
	apex    y 1.6, a bit off-center           (0.1–0.18 wide, 0.4–0.65 tall), its
  radius ±10 %, height ±0.07                  top pulled to a point, sunk into the
  (seeded RNG: same rock every time)          rock, tilted outwards
  flat shading: one normal per triangle
```

The "footprint's square" ring has radius `1 / max(|cos θ|, |sin θ|)`: 1 on
the sides, 1.41 on the diagonals, so its 8 points sit on the 2×2 square.

- **Same art rules as the blocks.** The rock uses the chunk material with
  `ChunkMesher`'s vertex layout (UV in blocks, UV2 = texture layer and AO
  level), exactly like `BlockMesher`. UVs come from a **planar projection**
  on the triangle's main axis (x/y for a front face, x/z for a top face…),
  in meters: 16 texels per meter, like every block. UVs go past 1, so the
  texture must repeat.
- **Contact shadow for free.** A rock vertex's AO level grows with its
  height, from 0 at the base to 3 at 0.8: the chunk shader darkens the
  bottom like a corner.
- **The chunk shader assumed chunks never rotate**: its face shading reads
  `NORMAL` as a world normal. A rotated boulder needs
  `normalize(mat3(MODEL_MATRIX) * NORMAL)` (same result for chunks).
- **Crystals** are a second surface with a `StandardMaterial3D`: flat
  color, a bit glossy (roughness ~0.3), emission for pure. Fog and sun come
  from the `Environment` for every spatial material, so both surfaces fade
  into the horizon like the terrain.
- **Variety without new models**: the boulder turns by `(hash(anchor) %
  4) × 90°`. The footprint is square, so nothing else changes.
- **Sunk half a block.** The model's origin is the center of its base, at
  `anchor + Vector3(1, 0.5, 1)`: the bottom half-block of the rock is in
  the ground, and the rock's base must cover the whole 2×2 at ground level,
  or you'd see the pit the bottom fillers leave. That's why the two lowest
  rings are the square itself, and their jitter only pushes them **out**.
  The collision box moves with it: its center is now at
  `Vector3(0, 0.5, 0)` in the boulder.

**Your turn**

1. `items/meshing/boulder_mesher.gd` (next to `BlockMesher`): `class_name
   BoulderMesher`, static `mesh_boulder(block: BlockType) -> ArrayMesh`,
   with a static cache `Dictionary[int, ArrayMesh]` by block id. Build it
   with `SurfaceTool` (`set_normal()`, `set_uv()`, `set_uv2()`, then
   `add_vertex()`), one call to `commit(mesh)` per surface.
2. Rock: the rings, a quad between each pair of rings per sector (2
   triangles), a fan to the apex. Normal from the cross product of two
   edges. Mind the winding: Godot's front faces are **clockwise** seen
   from outside. Rather than getting every quad's order right by hand,
   give each triangle a point inside the shape and swap two vertices when
   the cross product points toward it.
3. Crystals: positions and tilts from a fixed-seed RNG, the same for every
   boulder, so a pure node has the 4 crystals of a normal one plus 3. To
   put a crystal **on** the rock, cast a ray down through the rock's
   triangles (`Geometry3D.ray_intersects_triangle()`) and keep the highest
   hit. Spread them with the golden angle (2.4 rad) around the top.
4. Materials: the rock surface uses `chunk_material.tres`; the crystals a
   `StandardMaterial3D` per anchor type (cached with the mesh). Add
   `repeat_enable` to the `block_textures` uniform hint in `chunk.gdshader`
   (blocks only use 0..1, they don't change), and the `MODEL_MATRIX` normal.
5. `Boulder`: takes the anchor's `BlockType` (`ChunkPresenter` reads it
   from the chunk data), replaces the `BoxMesh` with
   `BoulderMesher.mesh_boulder()`, rotation from the anchor's hash. The
   collision box stays 2×2×2.
6. A lab scene (`dev/labs/boulder_lab.tscn`): the 12 anchors in a grid on
   a flat ground at surface height. Much faster than walking to the test
   node for every tweak.

**Check:**
- Walk around the boulder at noon, at sunset and at night: it's lit like
  the terrain, the rock texture has the same pixel size as the blocks
  around it, no hole at the base.
- In the boulder lab: 2, 4, 7 crystals per row; the pure ones glow a
  little (not coal: black light is no light).
- Far away, it fades into the fog with the hills behind it.

<details><summary>Stuck?</summary>

Black or missing rock: the chunk shader reads the layer from `UV2.x`; a
`SurfaceTool` without `set_uv2()` gives layer 0. Use the stone tile's
layer for `UV2.x` and 1.0 or 3.0 for `UV2.y`. Crystals not glowing: the
material needs `emission_enabled = true` before `emission` does anything.
</details>

---

## 11.4 Mining a node

**Why.** The boulder must give ore, forever, and feel like a dig, not like
a block that refuses to break.

**How it works.**

```
hold break on any block of the footprint
  target = NodeFootprint.find_anchor(hit)   (a filler resolves to the anchor:
											 moving across the boulder doesn't
											 reset the progress)
  BlockBreaker counts to break_seconds(anchor, tool)
  done → roll the anchor's drops, restart the count (don't set air)
```

- **No crack cube**: it fits a block, not a boulder. Instead, the boulder
  **trembles** (a few millimeters, more as the cycle nears its end, like
  10's last crack), the usual particle puffs fly from the face you hit,
  and when a cycle ends it **pops** (a quick scale punch, 1.06 → 1 in
  0.12 s) with a bigger burst.
- Without a pickaxe, the cycle runs 3 times slower and drops nothing,
  like stone. (Part 10's "Needs a pickaxe" message was never added: the
  HUD label from step 6 is a good place for it.)

**Your turn**

1. `Player`: before `_block_breaker.update()`, resolve the target with
   `find_anchor()` when the block is a node part, and pass the anchor's
   position and id.
2. When a cycle ends on a node: roll and add the drops like
   `_break_block()` does, never call `set_block()`, and restart the
   breaker (`BlockBreaker.restart()`: elapsed back to 0, same target).
3. `World.get_boulder(anchor) -> Boulder` (the presenter knows them).
   `Boulder.set_mining_progress(ratio)` shakes the mesh instance only (not
   the body), `Boulder.pop()` punches the scale.
4. `BreakCrack`: hide the cube when the block type has a `resource_node`,
   keep the puffs at the face you look at (the hit filler, not the anchor,
   which is underground), and a 3× burst on each cycle.
5. `TargetBlockOutline`: on a node, outline the whole footprint (scale it
   to 2 at the anchor's corner).
6. The HUD: a label under the crosshair showing the looked-at node's block
   name ("Copper node · Normal"). Nothing for ordinary blocks.

**Check:**
- A normal node with the stone pickaxe: one ore every 2 s, the hotbar
  fills, the boulder never changes. With the steel pickaxe: every second.
- Sweeping the crosshair across the boulder while holding doesn't reset
  the cycle. Looking away does.
- By hand: slow, nothing drops.
- Inventory full: the "lost" message, the node keeps going.

**Think:** a villager will mine this node in Part 19 with the same rule,
and a drill in Part 27 with a rate per minute. Which of today's pieces does
each of them reuse, and which one stays only in the player?

---

## 11.5 Nodes across the world

**Why.** One hard-coded node is a test. The world needs nodes everywhere,
rare enough to be worth finding, different by biome, better far away, and
every chunk must agree on every one of them.

**How it works.** The same cells as trees, bigger, and **three** seeded
choices instead of one:

```
cells of 48×48 columns, rng seeded with hash(cell, seed + NODE_SALT)
  roll      < 0.35 → this cell has a node            (≈ one node every 80 blocks)
  offset x, offset z in [4, 44)                       (nodes ≥ 8 blocks apart)
  kind      weighted by the biome at the node         (plains: coal 50, iron 35, …)
  purity    weighted by the distance from spawn       (better far away)
```

**Weighted choice.** Weights `{coal: 50, iron: 35, copper: 15, limestone: 15}`
sum to 115. Draw `r` in `[0, 115)` and walk the list, subtracting:
`r = 70` → past coal (70 − 50 = 20), inside iron (20 < 35) → iron. Same
for purity.

**Biome weights** (data on `BiomeDefinition`):

| Biome | Coal | Iron | Copper | Limestone |
|---|---|---|---|---|
| Plains | 50 | 35 | 15 | 15 |
| Hills | 25 | 45 | 30 | 20 |
| Desert | 20 | 25 | 55 | 25 |

**Purity by distance.** `t = clamp(distance / 1000, 0, 1)` from the world
center (column 0, 0, where you spawn), then blend the two tables:

| | Impure | Normal | Pure |
|---|---|---|---|
| Near (t = 0) | 50 | 40 | 10 |
| 500 blocks (t = 0.5) | 35 | 42.5 | 22.5 |
| Far (t ≥ 1) | 20 | 45 | 35 |

**Rng order is part of the save format.** Roll, offset x, offset z, kind,
purity: always drawn in this order, **all of them, even when the cell is
empty**. Change the order and every existing world's nodes move.

**Which cells touch a chunk?** A node reaches 1 block beyond its anchor
column, plus the padding: the same `first_cell..last_cell` loop as
`_place_trees()`, with a reach of `PAD_SIZE + 1`. Generalize
`_get_tree_cell()` into `_get_cell(column, cell_size)`.

**Your turn**

1. `BiomeDefinition`: `@export var node_weights: Dictionary[StringName,
   int]`, filled for the three biomes.
2. `TerrainGenerator`: at `_init`, build `kind → [impure id, normal id,
   pure id]` from `BlockRegistry` (anchors with a `resource_node`).
3. A `NodePlan` inner class (anchor, block id) and `_plan_node(cell)`. Keep
   the **cheap part separate**: whether a cell has a node, and its column,
   come from the rng alone; kind, purity and the ground height need the
   noise. 11.6 needs only the cheap part.
4. `_place_nodes(blocks, chunk_start)`: every node touching the chunk,
   through `_put_node()`, anchors inside the chunk into `node_anchors`.
   Replace the hard-coded test node. Order in `generate()`: columns, nodes,
   trees.
5. Check the early outs: the footprint goes from surface − 1 to surface, so
   both still hold. Say why in a comment.
6. A debug key (`debug_teleport_node`, F6 or any free key): teleport above
   the nearest node. `TerrainGenerator.find_nearest_node(column,
   max_rings)`: check cells in growing rings around the player's cell, keep
   the closest anchor.

**Check:**
- Press the debug key a few times from different places: plains show
  mostly coal and iron, deserts copper. Count purities over ~20 nodes near
  spawn: mostly impure and normal.
- Fly 2000 blocks away (fly mode + sprint, or set the player position in
  the remote scene tree): pure nodes are common.
- Same seed, new world: the same nodes in the same places.
- The padding check: still 0 mismatches. Generation time per chunk
  (`chunk_benchmark`): within a few percent of before.

<details><summary>Stuck?</summary>

Nodes jump around between two runs: an rng draw is skipped on some path
(an early `return null` before drawing kind and purity, for example). Draw
everything first, decide after. Nodes cut in half at chunk borders: the
loop over cells doesn't reach far enough on the negative side; a node in
the next cell at offset 4 can't reach, but one at offset 43 in the
previous cell can.
</details>

**Think:** why does the purity depend on the distance from spawn, and not
on a noise like the biomes? What would a "purity noise" do to a player who
happens to spawn in a bad area?

---

## 11.6 A start for everyone, and room for trees

**Why.** Random cells can leave a seed with no copper for 300 blocks around
spawn: an unplayable start. And a tree growing through a boulder looks
broken.

**How it works.**
- **Starter set.** Three nodes planned at `_init`, from the seed: iron,
  copper, coal. Each at an angle around the world center (0°, 120°, 240°,
  ±20° jitter) and a distance of 30–80 blocks; purity impure or normal
  (50/50). They're computed once, so their ground height is too.
- A **cell node closer than 8 blocks** to a starter is skipped (it keeps
  the "≥ 8 apart" rule that `find_anchor()` relies on).
- **Trees.** No trunk within 3 blocks of a footprint. In `_plan_tree()`,
  after the column is known, check the node cells around it (cheap part
  only: no noise) and the starters. Trees elsewhere don't change: the
  tree rng draws stay in the same order.

**Your turn**

1. `_plan_starters()` at `_init`, with its own salt. `_place_nodes()`
   writes the starters that touch the chunk too.
2. `_plan_node()` returns null for a cell node too close to a starter.
3. `_is_near_node(column) -> bool` and the test in `_plan_tree()`.
4. `find_nearest_node()` includes the starters.

**Check:**
- Ten new worlds with random seeds: each time, the debug key from spawn
  lands on a node within 80 blocks, and you can find all three starter
  kinds.
- No tree trunk next to a boulder; the forest around is the one you had.

**Think:** the starters skip limestone. When will the player first need
it, and is "find one" a good first exploration goal?

---

## 11.7 Versioned saves

**Why.** Your Part 10 worlds were made without nodes. Loading them now gives
boulders in the middle of your builds' surroundings and edits that no
longer apply. The save must know **which format** it is and **which
generator** made it.

**How it works.** Two numbers in `world.json`, for two different things:

| | Meaning | When it changes | On load |
|---|---|---|---|
| `format_version` | How the file is laid out | You change what `write()` stores | Upgrade old files in code, step by step |
| `generator_version` | Which terrain the seed gives | The generator's output changes (trees, nodes) | Load anyway, warn. Edits stay; the ones on a node are dropped (11.2) |

- Today: `FORMAT_VERSION = 1` (files without it are 0),
  `TerrainGenerator.VERSION = 2` (files without it are 1).
- **Upgrades as a chain.** One function per step, `0 → 1`, `1 → 2`…, each
  taking the parsed dictionary and returning the next one. Loading a
  version-0 file runs every step in order. Each function is tiny and never
  changes once written.
- A file from a **newer** format than the game knows: refuse to load it
  (Main already disables saving when `read()` returns null: the file is
  safe).

**Your turn**

1. `WorldSave.FORMAT_VERSION`, `TerrainGenerator.VERSION`; `write()`
   stores both.
2. `read()`: read `format_version` (default 0), refuse a newer one,
   upgrade with `_UPGRADES[version]` until current. Step `0 → 1`: move the
   defaults `read()` has today (missing `inventory` for pre-Part 9 saves…)
   into it, so `read()` only reads current files.
3. `State.generator_version`; Main prints a warning when it differs from
   `TerrainGenerator.VERSION`. Saving writes the current one.

**Check:** load a world saved before this part: a warning, your edits are
there, boulders stand where the generator now puts them. Save, reload: no
warning. Edit `format_version` to 99 by hand: refused, and the file isn't
overwritten.

**Think:** the generator version changes again in Part 24 (caves). A cave
now runs under a house you built. What does the player see, and is a
warning enough?

---

## Make it feel good

- **Ore flies to you.** On each cycle, the ore's `SpriteMesher` mesh jumps
  from the hit point to the bottom of the screen in 0.25 s (a `Tween` on a
  `top_level` node, then freed). You *see* where it went.
- **First find.** The first time you look at each kind of node, a short
  toast: "New: Copper node". Remember the kinds found in the save.
- **Pure shimmer.** The pure crystals' emission pulses slowly (a 3 s sine
  in a tiny shader, or a `Tween` on the material).

## Stretch goals

- **Resource scanner.** An item that pings the nearest node of a chosen
  kind: a marker on screen for 10 s (Satisfactory-style).
- **Compass or map markers** for nodes you've found.
- **Node clusters.** Sometimes 2–4 nodes of the same kind together in a
  cell: a site worth building a mine at.
- **Rock variants.** 2–3 rock bodies instead of one, picked by hash like
  the rotation.
- **Better contact.** Darken the ground blocks under and around the
  boulder (AO from the footprint, in the mesher).

## Done when…

- [ ] Twelve node anchors and one filler, with hardness from purity, ore
      items with icons, tested in `BreakRules`
- [ ] Nodes are boulders that fit the world's look, with crystals that
	  show the resource and the purity
- [ ] Nodes are permanent: no edit, save or system can replace them
- [ ] Mining loops forever, with tremble, pop and the HUD name
- [ ] Placement is deterministic, weighted by biome and distance, with a
	  starter set and no trees in the way
- [ ] Saves carry `format_version` and `generator_version`, old saves
	  load
- [ ] Everything committed

**Next:** Part 12, Crafting by hand. When you're done (or stuck), write
`next part`, `hint for 11.x` or `review 11.x` in the Ziva chat.

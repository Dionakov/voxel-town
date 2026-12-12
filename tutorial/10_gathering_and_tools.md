# Part 10: Gathering and Tools

**Act II: Alone in the wild**. Previous: Part 9, Items and inventory. Next:
Part 11, Crafting.

---

## Goal

Walk into a forest. Hold the mouse on a tree trunk: cracks spread over the
bark, and after two seconds the log pops into your hotbar. Try stone with
your bare hands: it cracks very slowly, and gives you nothing. Take a wooden
pickaxe: the same stone breaks in two seconds and drops. Use it long enough
and it breaks in your hand.

**Why this matters for the game:** gathering is the first thing the player
does with their hands, and the first job a villager will take over (Part 16).
If chopping feels good, delegating it will feel like a reward (pillar 1: *your
hands first*). And tools are the first **progress you can feel**: a better
pickaxe changes how fast the world gives way.

**What you'll learn**
- **The one hard idea: a rule between two pieces of data.** How long a block
  takes to break and what it drops depend on the block *and* the tool. Neither
  knows the other. The rule lives in one small, pure, tested function that
  takes both, and the player (and later every villager) just asks it.
- Breaking as a process: state that lives over many frames, and the events
  that reset it
- Deterministic structures: trees that every chunk agrees on, without asking
  its neighbors
- A small shader that draws cracks from two noise textures
- Per-stack state (durability), and the day a save format really changes

**Time:** 3 evenings, 6 steps. 10.1 (split into six small sub-steps) and
10.4 are the long ones; 10.3 and 10.5 are short.

---

## Where you are

- `Player._break_block()` breaks the target at once on a click, and once per
  `BreakBlockTimer` tick (0.25 s) while the button is held. Every block takes
  the same time. 10.2 replaces the timer.
- What a block drops is data already: `BlockType.dropped_item_id`, a string
  (your answer to 9.1's *Think*: grass drops dirt). A string id and not a
  reference to the `ItemDefinition`, because `stone.tres` (item) already
  points at `stone.tres` (block): a reference back would be a cycle.
  `ItemRegistry` checks every id at load. 10.5 turns the single id into a
  small drop table, with the same trick.
- `ItemDefinition` has `id`, `display_name`, `icon`, `max_stack` (100) and
  `block`. Nothing yet for "this item is a tool".
- `ItemStack` is an item and a count, nothing else. Its `count` setter
  asserts 1..`max_stack`. `Inventory` changes slots only through
  `_set_slot()`, and announces with `slot_changed` / `items_added`.
- The world has **nothing to chop**: blocks are air, stone, dirt, grass, sand,
  snow. The spritesheet has what you need: log bark (layer 1), log top
  rings (layer 81), plain green for leaves (layers 14 and 15).
- `TerrainGenerator.generate()` fills the 18³ array column by column from the
  biome, with two early outs: above `MAX_HEIGHT + PAD_SIZE` it returns the
  shared `empty_chunk`. Trees are taller than the terrain: that early out will
  cut their tops off. It also counts `air_count` itself.
- `TargetBlockOutline` already follows `Player.new_look_target`. The crack
  overlay in 10.3 copies that pattern.
- Saves: you skipped 8.6 (`format_version`). Two things in this part change
  what a save means: trees change the generator (10.1), and durability
  changes the shape of a slot (10.6). 10.6 is where you finally add the
  version.

---

## 10.1 Something to chop

**Why.** A tool needs a reason. Trees are the first resource that isn't the
ground, and Part 11's planks come from them.

**How it works.** A tree crosses chunk borders: its leaves stick out two
blocks from the trunk, its trunk can cross a chunk layer. Your pipeline
generates each chunk alone, on a worker, from the seed (Part 3: *the
generator fills the padding itself*). So every chunk must be able to say,
on its own, **"which trees touch me?"**, and every chunk must give the same
answer for the same tree.

The trick: trees are decided per **cell** of a coarse grid, from the seed
and the cell's coordinates only. Nothing depends on the order chunks are
generated in.

```
cells of 8×8 columns (top view)             one cell
┌───────┬───────┬───────┐                  ┌────────┐
│   ♣   │       │  ♣    │                  │        │  hash(cell, seed) → a number
├───────┼───────┼───────┤                  │   ♣    │   - is there a tree? (biome density)
│       │ ♣     │       │                  │        │   - where in the cell? (jitter)
├───────┼─▓▓▓▓▓▓▓▓▓▓▓▓▓▓│▓▓   ← this chunk  └────────┘   - how tall?
│  ♣    │ ▓     │♣     ▓│     (with padding)
└───────┴─▓▓▓▓▓▓▓▓▓▓▓▓▓▓┘
```

For a chunk, look at every cell that could hold a tree reaching it: trunk
columns from −1 − 2 to 16 + 2 (padding plus canopy radius). For each tree,
write its blocks **only where they fall inside the 18³ array**, and only
over air. The chunk next door does the same with the same tree and writes
the other half. Nobody waits for anybody.

**Seeded randomness.** The same inputs must give the same numbers, on any
thread, in any order:

```gdscript
var rng: RandomNumberGenerator = RandomNumberGenerator.new()
rng.seed = hash(Vector3i(cell.x, cell.y, _seed))
var has_tree: bool = rng.randf() < biome.tree_density
```

One `RandomNumberGenerator` per cell, never a shared one: a shared one gives
different trees depending on which chunk asked first.

(This is a small preview of Part 25. Ruins are bigger than a cell and read
the terrain more, but it's the same question: *what touches me?*)

**Where to start.** Don't write the whole thing at once. You'll build it
in six small sub-steps, and each one ends with something you can look at in
the game:

```
10.1.1 blocks + density      (data only)
10.1.2 the stamping tool     (write one block into the 18³ array, safely)
10.1.3 ONE tree, by hand     (fixed spot on a chunk corner: proves borders work)
10.1.4 a tree in every cell  (no randomness: an orchard on a grid)
10.1.5 seeded randomness     (density, jitter, height: it becomes a forest)
10.1.6 bookkeeping           (air_count, the early out: tree tops stop vanishing)
```

The order matters: the hard part (borders) is checked in 10.1.3 with a single
tree, before randomness makes everything harder to see.

### 10.1.1 Blocks and density

**Your turn**

1. Blocks: `log.tres` (bark on the sides, rings on top and bottom) and
   `leaves.tres` (opaque, plain green: transparent leaves are a stretch
   goal). Items for both. Breaking them gives their own item for now.
2. `BiomeDefinition`: a `tree_density` export (0 to 1): the chance that one
   cell holds a tree. Plains a little (0.15), hills more (0.6), desert 0.

**Check:** place a log and leaves from the hotbar: the right faces, the
right drops.

### 10.1.2 The stamping tool

**How it works.** Trees are written *after* the columns, straight into the
`blocks` array that `generate()` is building. Three coordinate systems meet
here, and mixing them up is the classic bug:

```
world block      (1234, 70, -18)       what the noise and the cells use
chunk_start      chunk_position * 16   world block of the chunk's local (0, 0, 0)
local            world - chunk_start   −1..16 on each axis (padding included)
index            coords_to_index(local) → position in the PackedByteArray
```

- `ChunkData.coords_to_index()` already does local → index, but it doesn't
  check bounds: a local x of 17 lands in some other column, silently. Check
  first: `local == local.clampi(-1, 16)` (that's what
  `ChunkData._are_coords_out_of_bounds()` does: make it public if you want to
  reuse it).
- **What may overwrite what.** Leaves only over air. Logs over air *and*
  leaves. With that rule, two trees whose canopies overlap give the same
  blocks whichever is written first. That matters: the chunk on the left and
  the chunk on the right may not write them in the same order.
- `PackedByteArray` is passed **by reference** to a function in Godot 4: a
  helper can write into `blocks` without returning it.
- The helper also tells you whether it turned an **air block inside the
  chunk** (not the padding) into something solid. You'll need that count in
  10.1.6.

**Your turn**

1. A helper in `TerrainGenerator`, something like
   `_put_block(blocks: PackedByteArray, local: Vector3i, block_id: int) -> bool`:
   out of bounds → nothing; apply the overwrite rule; return `true` only if
   it replaced air inside the chunk (`ChunkData.is_inside_chunk()`).
2. Don't call it yet. Read it again with three cases in mind: local
   (−1, 5, 5) (padding: written, not counted), (18, 5, 5) (outside: skipped),
   a log over leaves (written, not counted).

**Check:** nothing to see in game yet. If you want to be sure, a few lines
in `terrain_generator_test.gd` that call it on a fresh 18³ array and print
the results for those three cases.

### 10.1.3 One tree, by hand

**How it works.** Before any grid or randomness, plant **one** tree at a
fixed world column, chosen to be the worst case: **(0, 0) is the corner of
four chunks** (chunks x −1/0 and z −1/0 meet there). The trunk is in one
chunk, the canopy spreads into all four. If this one tree looks whole, your
border logic is right.

The shape, from the trunk base `base` (a world position):

```
 y = base.y + h        . ▒ ▒ ▒ .         3×3 leaves
 y = base.y + h - 1    ▒ ▒ █ ▒ ▒   ┐
 y = base.y + h - 2    ▒ ▒ █ ▒ ▒   ┘     5×5 leaves (logs win over leaves)
 ...                       █             logs: base.y .. base.y + h - 1
 y = base.y                █             (h = 4..6)
 ground              ▓ ▓ ▓ ▓ ▓
```

- **Where is the ground?** `get_surface_height(x, z)` returns the height of
  the **first air block** of the column (look at `build_column_templates()`:
  the surface block is at `g - 1`). So the trunk base is
  `Vector3i(x, get_surface_height(x, z), z)`, no `+ 1`.
- The tree is described in **world** coordinates, then each block is
  converted to local (`- chunk_start`) and given to `_put_block()`. The tree
  code never asks "am I in this chunk?": `_put_block()` answers that, block
  by block.

```gdscript
## Writes one tree into blocks. Returns how many air blocks inside the chunk it filled.
func _place_tree(blocks: PackedByteArray, chunk_start: Vector3i, base: Vector3i, trunk_height: int) -> int:
    var filled: int = 0
    # your part: logs, then the two 5×5 layers, then the 3×3 layer.
    # Each block: if _put_block(blocks, world_position - chunk_start, id): filled += 1
    return filled
```

**Your turn**

1. Keep the seed in `TerrainGenerator._init()` (`_seed`): you'll need it in
   10.1.5.
2. Write `_place_tree()`. Use the block ids from your `.tres` files (log 6,
   leaves 7), as constants next to `ChunkData.STONE_ID` and friends, or read
   from the resources once in `_init()`.
3. In `generate()`, after the column loop and before `ChunkData.new()`, call
   it once: column (0, 0), height 5.
4. In `main.tscn`, set `Main.spawn_column` to (6, 6), or you spawn inside
   the trunk. Use `start_fresh` (or a new `world_name`) from now on.

**Check:** turn on `debug_toggle_chunk_outline`. The trunk stands where four
chunk outlines meet, and the canopy is a full square across all four
chunks: no missing quarter, no flat cut. Break a leaf in each quarter: it
behaves like any block.

<details><summary>Stuck?</summary>

- **The tree floats one block up, or is buried one block:** the `+ 1`
  question above. The surface block is at `get_surface_height() - 1`.
- **Only one quarter of the canopy:** every chunk runs this code, so every
  chunk *should* write its quarter. If only one does, something returns
  early: is the call before the `ChunkData.new()`, for every chunk, not
  only in some branch?
- **Leaves appear in strange columns far from the tree:** the bounds check
  is missing or wrong, and out-of-range locals wrap into other columns
  through `coords_to_index()`.
- **The top of the tree is missing, cut exactly at a horizontal chunk
  line:** not your tree code. That's `air_count`, fixed in 10.1.6: skip
  ahead and come back.
</details>

### 10.1.4 A tree in every cell

**How it works.** Now replace the one hand-placed tree with "one tree per
**cell**", still without randomness: a tree in the middle of every 8×8 cell,
height 5. A perfectly regular orchard is easy to check by eye.

Which cells can touch this chunk? A trunk can reach the 18³ array if its
column is within `PAD_SIZE + canopy radius` (1 + 2 = 3) of the chunk:

```
chunk columns:       chunk_start.x  ..  chunk_start.x + 15
trunk columns:       chunk_start.x - 3  ..  chunk_start.x + 15 + 3
cells:               floori(first / 8.0)  ..  floori(last / 8.0)     (same for z)
```

- **`floori(column / 8.0)`, with a float.** `-3 / 8` is integer division in
  GDScript: it gives 0, but column −3 is in cell −1. Divide by a float,
  then floor.
- A cell's trunk column is `cell * 8 + offset`; for now the offset is 4 on
  both axes. Cells near the chunk can have their trunk *outside* the range
  above: skip those, or let `_put_block()` drop every block. Both are fine;
  the first is less work.

```gdscript
const TREE_CELL_SIZE = 8
const CANOPY_RADIUS = 2

## Writes every tree that touches this chunk. Returns how many air blocks inside the chunk they filled.
func _place_trees(blocks: PackedByteArray, chunk_start: Vector3i) -> int:
```

**Your turn**

1. `_place_trees()`: compute the cell range, loop over `Vector2i` cells,
   find each trunk column, its surface height, call `_place_tree()`, add up
   what it returns.
2. `generate()` calls `_place_trees()` instead of the single tree.

**Check:** rows of identical trees every 8 blocks, everywhere (desert too:
density comes next). Fly along chunk borders and over chunk corners in
**negative** coordinates as well (walk towards −x, −z): every tree whole.

<details><summary>Stuck?</summary>

Leaves missing exactly on one side of a chunk border, and only on the
negative side of the world? That chunk didn't look at a cell far enough
away. Print the cell range for chunk (−1, y, −1): it should start at −1, not
0. That's the integer division.
</details>

### 10.1.5 Seeded randomness

**How it works.** Each cell now decides, from the seed and its coordinates
only: is there a tree? where in the cell? how tall?

- One `RandomNumberGenerator` **per cell**, seeded from the cell (the
  snippet above). Never a shared one, never `randf()`: those give a
  different forest depending on which chunk asked first.
- **Always draw the numbers in the same order**, even when there's no tree:
  `randf()` for the density, then x offset, z offset, height. Then the same
  cell gives the same tree whether you ask for the tree or not.
- Density belongs to the biome **of the trunk column**: `get_biome(x, z)`.
  It uses the same `roundi()` as the column loop, so the tree's biome is the
  one whose blocks it stands on.
- Jitter keeps the trunk anywhere in the cell (0..7): neighbors can end up
  touching, and the overwrite rule from 10.1.2 makes that safe.

**Your turn**

1. In `_place_trees()`, per cell: seed an RNG, roll `randf()`, the two
   offsets (`randi_range(0, TREE_CELL_SIZE - 1)`) and the height
   (`randi_range(4, 6)`).
2. Skip the tree when the roll is above the biome's `tree_density`.

**Check:** a forest on the hills, scattered trees on the plains, none in the
desert. Note where a few distinctive trees are, quit, restart with the same
seed (`new_world_seed` set, `start_fresh` on): the same trees, in the same
places. Change the seed: a different forest.

### 10.1.6 Bookkeeping

**How it works.** Two things in `generate()` still assume the chunk holds
only terrain:

- **`air_count`.** It's counted from the terrain height, column by column.
  A chunk just above the ground that only holds tree tops still counts as
  4096 air, so `is_empty()` is true and **the chunk is never meshed**: the
  tree tops are invisible (and you can walk through them, since there's no
  collision either). That's why `_put_block()` counts: subtract the total.
- **The early out.** `chunk_start.y > MAX_HEIGHT + PAD_SIZE` returns the
  shared `empty_chunk`, before any tree is placed. A tree on a peak at 90
  reaches 97: its top is cut flat. Raise the limit by the tallest tree
  (6 logs + 1 leaf layer above the surface: 7), as a constant.
- `is_enclosed` is already computed after the trees if you call
  `_place_trees()` before `ChunkData.new()`. Keep it that way: a canopy in
  the padding can change the answer.

**Your turn**

1. `air_count -= _place_trees(blocks, chunk_start)`.
2. `const MAX_TREE_HEIGHT = 7`, and the early out uses it.
3. Run `_benchmark()` in `terrain_generator_test.gd` before and after the
   trees. Generation was about 0.2 ms per chunk; it should stay far below
   meshing time (8 ms).

**Check:** look for trees whose canopy sits in the chunk layer above their
trunk (chunk outline on, on slopes): the top is there, solid, and you can
stand on it. Trees on the highest peaks have their top layer. The benchmark
number barely moved.

<details><summary>Stuck?</summary>

Tree tops still invisible after the fix? Print `air_count` for the chunk
just above a tree: if it's still 4096, nothing was subtracted. Either the
subtraction happens after `ChunkData.new()` (too late: the count was already
copied in), or `_put_block()` never returns `true` (check that it compares
the *old* block with air, before writing). And only blocks that pass
`ChunkData.is_inside_chunk()` count: a leaf in the padding belongs to the
neighbor's `air_count`, and the neighbor counts it itself.
</details>

**Think:** your old save has edits. Load it: trees appear, some in the middle
of things you built. The edits win where they exist, the generator wins
everywhere else. That's what 8.6's `generator_version` was for. For now, use
`start_fresh` or a new `world_name`, and remember the feeling.

---

## 10.2 Breaking takes time

**Why.** When every block breaks in a click, there's nothing to get better
at. Time is what tools will reduce.

**How it works.** Each block gets a **hardness**: seconds to break by hand.
Breaking becomes a process with state, living over many frames:

```
          ┌────────────── hold, same block, same tool ─────────────┐
          ▼                                                        │
 idle ──press──► breaking (elapsed += delta) ──elapsed ≥ needed──► break, idle
                     │
                     └── release / look at another block / change selected
                         slot / the block changes under you  ──► idle (reset)
```

- The state is small: the target position, the block id it had, seconds
  elapsed, seconds needed. A `RefCounted` the player owns (`BlockBreaker`, or
  any name you like), not a pile of fields in `Player`.
- **Check the block id**, not just the position: in Part 16 a villager can
  break or replace the block you're working on. If it changed, start over.
- The time a block needs is a rule: `break_seconds(block)`. Put it in its own
  file now (`items/break_rules.gd`, static functions, no state), even if
  today it's one line. 10.4 gives it a second argument.
- The view needs to know the progress (10.3). Same lesson as Part 9: the
  breaker emits a signal, `progress_changed(position, ratio)`, and doesn't
  know who listens.

**Your turn**

1. `BlockType.hardness` (float, seconds). Air 0, leaves 0.2, sand and snow
   0.5, dirt 0.6, grass 0.7, log 2.0, stone 4.0. A hardness of 0 breaks
   instantly.
2. `BreakRules.break_seconds(block: BlockType) -> float`.
3. The breaker: `update(delta, target, block_id) -> bool` (true on the frame
   it finishes), `reset()`, and the signal.
4. `Player`: call it from `_physics_process()` while `break_block` is held,
   reset it otherwise. Remove `BreakBlockTimer`.
5. Reset when the selected slot changes too (it's the tool, next step).

**Check:** dirt breaks in about half a second, stone in four. Hold on stone,
look away for a frame, look back: it starts over. Release at 90%: nothing.

**Think:** Minecraft resets progress when you look away. Some games keep it
on the block for a few seconds. Which feels better when you're chopping a
tree and get bumped? Where would the second version keep its state?

---

## 10.3 See it crack

**Why.** Four seconds of holding a button with no feedback feels like a bug.
The player must see the block giving way.

**How it works.** A slightly larger cube over the target block, drawn with a
small transparent shader. The cracks come from two textures:

```
 where cracks CAN be           in what ORDER they appear         result at 40%
 (cellular noise: dark lines   (smooth noise: 0 here,            ┌───────────┐
  along the cell edges)         1 there)                         │ ╲    ╱    │
 ┌───────────┐                 ┌───────────┐                     │  ╲──╱     │
 │ ╲  │ ╱ ╲  │                 │ ░░▒▒▓▓██  │    crack where      │   │       │
 │  ╲─┼╱   ╲ │        +        │ ░░▒▒▓▓██  │    edge < width     │           │
 │   ─┼──  ──│                 │ ░▒▒▓▓███  │    AND order <      │           │
 └───────────┘                 └───────────┘    progress         └───────────┘
```

```glsl
shader_type spatial;
render_mode unshaded, cull_back;

uniform float progress : hint_range(0.0, 1.0);
uniform sampler2D crack_edges;  // NoiseTexture2D, cellular, distance-2-sub
uniform sampler2D crack_order;  // NoiseTexture2D, simplex

void fragment() {
	// your part: two texture() reads, a step() or smoothstep() each,
	// ALBEDO dark, ALPHA = the product
}
```

- `NoiseTexture2D` with a `FastNoiseLite`: set *Cellular*, return type
  *Distance 2 Sub*, and it draws thin lines along cell edges. Turn on
  *Seamless*, or the cracks jump at the texture's edge.
- Size the cube 1.002, not 1.0: two surfaces at the same depth flicker
  (z-fighting).
- `BoxMesh` UVs put the six faces side by side in one texture, so each face
  shows a different part of the noise. That's fine: cracks don't need to
  match across edges.

**Your turn**

1. `world/break_crack.gd` on a `MeshInstance3D` (`top_level`, like
   `TargetBlockOutline`), with a `BoxMesh` and a `ShaderMaterial`.
2. `world/break_crack.gdshader`, with the two noise textures.
3. Connect the breaker's `progress_changed`: show at the position, set
   `progress` with `set_shader_parameter()`, hide at 0.

**Check:** cracks grow from a few lines to most of the block, on all six
faces. No flicker. They vanish when you release.

<details><summary>Stuck?</summary>

The whole cube goes dark at once instead of cracking? Your two masks aren't
both used: check that `ALPHA` needs *both* "near an edge" and "order below
progress". Print nothing in a shader: set `ALBEDO` to one mask at a time and
look.
</details>

---

## 10.4 Tools

**Why.** The hard step. Now the time depends on two things: the block and
what you hold. That's the rule this part is about.

**How it works.** Each side describes only itself:

```
BlockType (stone)               ToolStats (wooden pickaxe)
  hardness: 4.0                   kind: PICKAXE
  tool_kind: PICKAXE              tier: 1
  harvest_tier: 1                 speed: 2.0
         \                           /
          \                         /
       BreakRules.break_seconds(block, tool)
       BreakRules.can_harvest(block, tool)
```

- `tool_kind`: which tool is *right* for this block (pickaxe for stone, axe
  for logs, shovel for dirt, none for leaves).
- `harvest_tier`: the minimum tool tier to get **anything** from it. Stone
  needs 1: by hand you can break it, but it drops nothing.
- `null` tool = your hand: tier 0, speed 1, no kind.

The rule, in words:

```
seconds = hardness
if the tool's kind is the block's tool_kind:  seconds /= tool.speed
if not can_harvest(block, tool):              seconds *= 3     (too weak: slow, no drop)
```

Worked numbers:

| Block | Hand | Wooden pickaxe (tier 1, ×2) | Stone pickaxe (tier 2, ×4) | Wooden axe |
|---|---|---|---|---|
| stone (4.0, pickaxe, tier 1) | 12 s, no drop | 2 s | 1 s | 12 s, no drop |
| log (2.0, axe, tier 0) | 2 s | 2 s | 2 s | 1 s |
| dirt (0.6, shovel, tier 0) | 0.6 s | 0.6 s | 0.6 s | 0.6 s |

**Why a pure function.** `Player` could compute this. But a villager will
break blocks too (Part 16), with its own tool. A function with no state, that
only reads its arguments, can be shared by both and **tested** without a
world, a player or a scene. That's where you want your rules.

`BlockType` will name a `ToolStats.Kind`: a script referencing another
script's enum is fine. It's two *resources* pointing at each other that
makes a cycle.

**Your turn**

1. `items/tool_stats.gd`: `class_name ToolStats extends Resource`, an
   `enum Kind { NONE, PICKAXE, AXE, SHOVEL }`, and exports `kind`, `tier`,
   `speed`. (`max_durability` comes in 10.6.)
2. `ItemDefinition.tool: ToolStats` (null for non-tools). Tools have
   `max_stack` 1 and no `block`.
3. `BlockType`: `tool_kind` and `harvest_tier`. Fill them in for every block.
4. `BreakRules.break_seconds(block, tool)` and `can_harvest(block, tool)`.
   Tests first (`items/break_rules_test.gd`): every cell of the table above,
   plus the hand.
5. Items: wooden pickaxe, stone pickaxe, wooden axe, wooden shovel. Icons:
   the Kenney *Voxel Pack* has tool PNGs in its `Items` folder (copy them to
   `items/icons/`); otherwise draw 16×16 ones in Pixelorama, or ask Ziva to
   generate them. Put two in `starting_items` until Part 11 can craft them.
6. The breaker passes the selected stack's tool.

**Check:** the tests pass. In game, stone by hand takes 12 s and gives
nothing; with the wooden pickaxe, 2 s and a stone. Switch to the axe halfway:
it starts over.

<details><summary>Stuck?</summary>

Every test with the hand fails with "Invalid access to property on a null
instance"? `tool` is null for the hand, and the rule reads `tool.kind`. Turn
null into hand values once, at the top of each rule, and the rest of the
function never sees null.
</details>

**Think:** should a pickaxe be *required* to break stone at all, or only to
get the drop? What does each choice do to a player who's stuck in a hole
with no pickaxe?

---

## 10.5 Drops as data

**Why.** "A block drops one of its own item" was a good start. Now leaves
should sometimes give a stick, stone should give nothing by hand, and grass
dirt, and none of that should be an `if` in the player.

**How it works.** A block has a list of possible drops. Each is a small
resource:

```
Drop                         leaves.drops = [
  item_id: &"stick"            Drop(stick, 1..1, chance 0.2),
  min_count: 1               ]
  max_count: 1               stone.drops  = [ Drop(stone, 1..1, chance 1.0) ]
  chance: 0.2                grass.drops  = [ Drop(dirt,  1..1, chance 1.0) ]
```

- Still **ids, not references**: the same cycle as before (`stone` item →
  `stone` block → drop → `stone` item). The registry validates them, as it
  does `dropped_item_id` today.
- `can_harvest()` gates the whole list: too weak a tool, no drops at all.
- Randomness: the rule takes a `RandomNumberGenerator` as an argument instead
  of calling `randf()`. Tests pass one with a fixed seed and get the same
  rolls every run.

**Your turn**

1. `blocks/drop.gd`: `class_name Drop extends Resource`.
2. `BlockType.drops: Array[Drop]` replaces `dropped_item_id`. Move every
   block over (sub-resources in the `.tres`, or one shared `.tres` per drop).
3. A stick item (`max_stack` 100, no block, no tool): Part 11 needs it.
4. `BreakRules.roll_drops(block, tool, rng) -> Array[ItemStack]`. Tests: by
   hand on stone → nothing; with a pickaxe → one stone; leaves over 1000
   rolls with a seeded RNG → about 200 sticks.
5. `ItemRegistry`: validate every `Drop.item_id`.
6. `Player`: add every rolled stack (keep the "inventory full" message).

**Check:** chop leaves for a while: sticks, sometimes. Grass gives dirt.
Stone by hand still gives nothing.

---

## 10.6 Tools wear out

**Why.** A tool that lasts forever is bought once and forgotten. Wear makes
the player come back to the crafting table (Part 11), and it's the first item
that's more than a count.

**How it works.** Your answer to 9.6's *Think*: durability lives **on the
stack**. Two wooden pickaxes share one definition but not their wear.

```
ItemDefinition (shared)          ItemStack (per slot)
  tool.max_durability: 60          item: wooden_pickaxe
                                   count: 1
                                   durability: 37     ← new, only for tools
```

- **Every copy copies it.** `ItemStack.duplicate()`, `get_slot()`,
  `get_held()`, swaps: forget one, and a worn pickaxe comes back new. Your
  `get_slot()` returns copies, so test exactly that.
- **Tools never merge.** `max_stack` 1 does that already. But look at your
  click table: "same item, slot full" does nothing. Two pickaxes: you click
  one onto the other and nothing happens. For tools, swap instead.
- **Use goes through the model.** Each block broken *with the right kind of
  tool* costs 1. At 0 the tool breaks and the slot empties. A new
  `Inventory` function, through `_set_slot()`, like everything else.

**The save changes shape.** Today a slot is `["wooden_pickaxe", 1]`. Now it
needs `["wooden_pickaxe", 1, 37]`. Your `_import_stack()` rejects any entry
that isn't exactly two long: a new save loaded by today's code loses every
tool, silently, as "unreadable". That's the moment 8.6 was written for:

```json
{ "format_version": 2, "seed": 3293283, ... }
```

- No `format_version` in the file: it's version 1 (every save you have).
- Newer than the game knows: refuse to load (`read()` returns null), and
  `Main` already refuses to overwrite it.
- Read old shapes, write only the new one.

**Your turn**

1. `ToolStats.max_durability`. `ItemStack.durability` (-1 or unused for
   non-tools: your choice, written down). New tool stacks start full.
2. `Inventory.use_tool(index)` (or a name you prefer): durability −1, empty
   the slot at 0, emit as usual. Tests.
3. The click table: tools swap instead of doing nothing. One more test row.
4. `Player`: after a break with the right tool kind, use it.
5. Save the durability as a third element; import it with the usual rules
   (missing → full, out of range → clamp).
6. `WorldSave`: write `format_version`, read it, refuse newer ones.
7. `ItemSlot`: a thin bar under tools (`ProgressBar`, or a `ColorRect`
   whose width you set), green to red.

**Check:** a pickaxe with 60 uses breaks on the 60th stone. Swap two
pickaxes in the bag: their bars swap. Quicksave, quit, reload: same wear.
Edit `format_version` to 99 in `world.json`: the game refuses it, and doesn't
overwrite it.

<details><summary>Stuck?</summary>

Pickaxes come back new after you move them in the bag? Find every place that
builds an `ItemStack` from another one: `ItemStack.new(slot.item, ...)` in
`_put_down()` and `_pick_up()` doesn't carry the durability. For tools,
those paths should move the stack (or a full copy), not rebuild it from the
item.
</details>

**Think:** should a broken tool vanish, or stay as "broken wooden pickaxe"
that can be repaired? What would each need in the data?

---

## Make it feel good

- **Hit feedback.** Every 0.25 s while breaking, a tiny puff of particles at
  the hit point (`GPUParticles3D`, one-shot, a few small cubes, gravity on).
  Tint them with the block's average color: one `Color` export on
  `BlockType` is enough.
- **The last crack.** In the final 10% of progress, shake the crack cube by
  a hair (a few millimeters, random each frame). The player feels it's about
  to go.
- **A tool breaking** pops its slot and shows "Wooden Pickaxe broke" where
  the selected item name appears.

## Stretch goals

- **Transparent leaves.** The spritesheet's real leaf tile (layer 76) has
  holes. It needs `is_opaque = false` (so the faces behind it are meshed)
  and an alpha cutout in `chunk.gdshader` (`ALPHA_SCISSOR_THRESHOLD`).
- **Trees per biome.** A tree shape as data (`TreeShape` resource), birches
  on the plains (layer 72 bark), tall pines on the hills.
- **Falling leaves.** Leaves with no log within 4 blocks decay over time.
- **The tool in your hand.** A small 3D model at the bottom right of the
  view, swinging while you break.
- **Fruit.** Leaves drop an apple, rarely. Hold on: eating is Part 18.

## Done when…

- [ ] Trees grow in some biomes, cross chunk borders cleanly, and are the
      same every time for a seed
- [ ] Every block has a hardness; breaking takes time and resets when it
      should
- [ ] Cracks show the progress
- [ ] Break time and harvest come from `BreakRules`, tested, with the block
      and the tool as data
- [ ] Drops are data on the block, validated at load, with chances
- [ ] Tools wear out and break; durability survives the bag and the save
- [ ] Saves have a `format_version`, and a save from the future is refused
- [ ] Everything committed

**Next:** Part 11, Crafting. When you're done (or stuck), write `next part`,
`hint for 10.x` or `review 10.x` in the Ziva chat.

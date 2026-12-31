# Resource nodes: design decisions

Edit freely. For each decision: leave **Proposal** as is to accept, or rewrite it /
add a note under **Your call**. ★ = shapes the game most.

---

## A. What a node is

### 1. ★ Shape
**Proposal:** a node is a **3D boulder model**, but **still blocks in the data**:
- One **anchor** block (the node block type) plus invisible solid **filler** blocks
  make a **2×2×2 footprint** snapped to the grid. Hitting a filler mines the anchor.
  You can't build inside the boulder.
- The chunk mesher skips node and filler blocks. `ChunkPresenter` spawns the boulder
  (`MeshInstance3D` + `StaticBody3D` box) when the chunk loads, frees it on unload.
- The base is sunk ~half a block into the terrain to hide the seam.
- No rocky mound.

**Why:** a model reads as "a place, not a building material" (fits decision 2).
Keeping blocks underneath means the raycast, saves, mining loop, `BreakRules`,
pathfinding and miners (sitting on the anchor) all work unchanged.
**Cost:** about one extra step compared to a plain block.
**Alternatives:** one plain node block in a stone mound (cheapest); a free object
with no blocks under it (special cases everywhere, avoid).
**Your call:**

### 1b. ★ The boulder's look and how it's made
**Proposal:**
- **Low-poly, chunky:** rough flat faces, a few ore crystals sticking out. No smooth
  or high-poly surfaces.
- **Same art rules as blocks:** 16 texels per meter, pixel textures from the sheet,
  nearest filtering.
- **Same lighting as chunks:** a shader sharing `chunk.gdshader`'s fog and sun, so it
  fades into the horizon like the terrain.
- **One rock body shared by every node**; only the crystals change (color per
  resource, count per purity, see 7).
- **Made in code** (a few deformed boxes, built once, cached) since the Pro 3D
  generator isn't available. You may model it in Blender instead.
- **Cracking:** no crack cube (it fits a block, not a boulder). Instead: hit
  particles, a small shake while mining, and a pop + bigger burst per finished cycle.

**Alternatives:** you model it in Blender; a crack overlay in the boulder's shader.
**Your call:** 

### 2. ★ Permanence
**Proposal:** mining **never removes it**. Nothing can replace it (world, villagers,
later systems): `SetBlock` refuses on the anchor and its fillers. Saved edits that
land on a node's footprint are ignored. You can build around and over it.
**Alternatives:** removable but regrows.
**Your call:**

### 3. ★ Ore only from nodes
**Proposal:** **no finite ore veins** in ordinary stone (DESIGN.md: no finite ores).
**Alternatives:** rare finite ore in caves as a small exploration bonus.
**Your call:**

---

## B. Resources

### 4. ★ Which nodes come first
**Proposal:**

| Node | Gives | Used for |
|---|---|---|
| Iron | iron ore | first ingots |
| Copper | copper ore | lantern posts, roof tiles, the town bell |
| Coal | coal | furnace fuel |

Gold, quartz/diamond, red crystal (on the tile sheet) are kept for caves.
**Why coal:** otherwise the furnace burns logs, and automation would eat forests
(the wasteland problem).
**Open:** a **stone** node (stone-based tier materials like concrete, so tiers never
eat world stone)? Proposal: **yes**, or wait until a recipe needs it.
**Your call:** yes. It gave limestone at first. Since playtest 1 it gives the same stone as the ground.

### 5. Textures and colors
**Proposal:** the rock body uses the sheet's stone tile (stone node: a pale stone
tile). The crystals use a flat color per resource, picked from the sheet's ore tiles:
iron = grey-silver, copper = orange, coal = black, stone = off-white. No
sparse/dense tile variants (purity shows through crystal count, see 7).
**Your call:** 

### 6. Items and icons
**Proposal:** items `iron_ore`, `copper_ore`, `coal`, stack 100,
not placeable. Icons come from Kenney's Voxel Pack, like the blocks and tools.
**Alternatives:** you draw them.
**Your call:**

---

## C. Purity

### 7. ★ Purity levels
**Proposal:** three purities like Satisfactory: **impure ×0.5, normal ×1, pure ×2**.
Purity is part of the block type (`iron_node_impure`, `iron_node`, `iron_node_pure`):
9 anchor block types (12 with stone), plus one shared filler block.
Purity shows on the model through **crystal count**: impure 1–2, normal 3–4, pure
6+ with a slight glow.
**Alternatives:** purity stored beside the block (more systems, no gain).
**Your call:** 

### 8. ★ What purity changes
**Proposal:** purity changes **mining speed**: time per ore = base ÷ purity. Becomes
items/minute for machines later.
**Alternatives:** purity changes the ore count per cycle.
**Your call:**

### 9. Showing it
**Proposal:** looking at a node shows its name and purity on the HUD
("Iron node · Pure").
**Your call:**

---

## D. Mining by hand

### 10. ★ The mining loop
**Proposal:** hold break → each finished cycle drops ore (particles + pop), the crack
resets, and it continues while you hold. Needs a pickaxe; by hand: nothing (like
stone).
**Your call:**

### 11. ★ Numbers
**Proposal:** base 2 s per ore with a stone pickaxe → normal node = 30 ore/min.

| Purity | Stone pickaxe | Steel pickaxe (speed 2) |
|---|---|---|
| Impure | 15/min | 30/min |
| Normal | 30/min | 60/min |
| Pure | 60/min | 120/min |

Later machines must beat the steel pickaxe on a normal node: a first miner around
60/min.
**Alternatives:** slower hand mining so machines feel like a bigger relief.
**Your call:**

---

## E. Placement in the world

### 12. ★ Density
**Proposal:** grid cells like trees, own seed offset. Cells of **48×48 blocks, 35%
get a node**: about one node every ~80 blocks, a given type every ~160. Random spot in
the cell, on the surface, at least 4 blocks inside it, so nodes are at least 8 blocks
apart.
**Your call:** yes, and avoid steep ground (12b).

### 12b. Steep ground
**Decision:** a node sits on the lowest of its four columns, so where the ground rises
2 blocks or more across them, dirt or stone would end up on top of the boulder. Each
cell draws **four spots** and uses the first where the ground rises 1 block at most, or
the flattest if none does. Always draw all four, so every chunk agrees.

Simulated share of partly buried nodes:

| Biome | One spot | Four spots |
|---|---|---|
| Mountains | 27% | 3% |
| Hills | 13% | 0.1% |
| Plains | 5% | under 0.1% |
| Desert | 3% | under 0.1% |

### 13. Biome weights
**Decision (Roch, 2026-12-30):** copper only exists in the red canyon and the mesa. It is the first reason to settle far
away. The rule is that copper takes the place of iron there:

| Biome | Coal | Metal | Stone |
|---|---|---|---|
| Red canyon, mesa | 25% | 50% copper | 25% |
| Every other biome | 25% | 50% iron | 25% |

Such land is 500 to 1,500 blocks from most starts, too far to be part of a town. So every world gets a red canyon whose
middle is 420 blocks from the center. In 200 simulated worlds, the nearest copper is 240 to 530 blocks away, 307 in the
middle, and all but one have copper within 512 blocks, the view distance.

The rich nodes of mines and fallen stars follow the same table. The weights are data on each biome.

### 14. ★ Purity vs. distance
**Proposal:** purity improves away from spawn. Near spawn impure 50 / normal 40 /
pure 10; beyond ~1000 blocks 20 / 45 / 35, blended in between ("curiosity pays",
never forced).
**Your call:** 

### 15. ★ Starter guarantee
**Proposal:** two iron nodes and one coal node always placed 30–80 blocks from
spawn (impure or normal), so no seed is unplayable. One of the iron nodes was copper until copper became regional.
**Your call:** the player must be able to complete the early game without traveling
too long.

How that rule applies:
- Any ore needed up to tier 3 is guaranteed within 80 blocks of the world center.
- The three nodes are spread around the center: one every 120°, ±20°.
- They follow the steep ground rule (12b). A random node closer than 8 blocks to one of
  them is skipped.
- **Stone** has a node of its own, 20 to 40 blocks from the center, because it is what the first
  villager mines. Before, only one world in four had a stone node close enough to a chest at the start.

### 16. Trees and nodes
**Proposal:** no tree trunk within 3 blocks of a node. Trees elsewhere unchanged
(same seed, same trees).
**Your call:**

### 17. Underground
**Proposal:** no underground nodes until caves.
**Your call:**

---

## F. Saves

### 18. ★ Versioned saves (old 8.6)
**Proposal:** `world.json` gets `format_version` (1: the layout changes) and
`generator_version` (2: nodes are new). Older format → upgraded in code on load.
Different generator version → loads with a warning, edits kept, edits landing on a
node dropped (decision 2).
**Alternatives:** refuse old worlds (simpler, loses test saves).
**Your call:** no versioned saves for now.

---

## G. Out of scope

**Proposal:** later / stretch goals: resource scanner (Satisfactory-style ping),
compass or map markers, node clusters, regrowing nodes.
**In:** a debug key that teleports to the nearest node (for checking).
**Your call:**

---

## Anything missing?

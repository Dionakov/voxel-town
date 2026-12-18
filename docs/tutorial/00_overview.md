# Voxel Town: Build a Voxel Town-Building Game in Godot

A long-form guide for building a first-person voxel game in Godot 4.7,
where you start alone in the wild and grow into towns of villagers and
factories, with tiers to unlock and secrets to find.

It's a **learning project first**: every part teaches real techniques used in
shipped games, and every part ends with something you can play. It's also
written so the result is a **good game**, not just a pile of tech demos.

---

## The game

**Pitch:** You wake up alone in a vast, blocky wilderness. You chop, mine and
craft with your own hands, until you meet your first villager. Recruit
people, give them homes, food and water, and hand them the work you used to
do. Build machines, then machines that run themselves, wired to power and
linked by belts and trains. Produce what each tier asks for to unlock the
next. Explore to find resource nodes, alternate recipes and special
villagers.

**Three branches, in balance.** The full design is in **`DESIGN.md`**: it
wins over this page when they disagree.

| Branch | Inspiration | In this game |
|---|---|---|
| Exploration | Minecraft | An infinite generated world with biomes, mining and building, caves full of secrets and resource nodes |
| Town | Towns | Villagers with names and needs, jobs, buildings, towns spread across the world |
| Automation | Satisfactory | Machines, power, belts and trains, production chains, tiers unlocked by producing complex items |

Each branch feeds the other two. Tired of one? Progress in another, and it
makes the first one easier:

```mermaid
flowchart LR
  A[Automation] -- "buildings, more villagers" --> T[Town]
  A -- "weapons, movement abilities" --> E[Exploration]
  T -- "optimized production" --> A
  T -- "roads, tunnels, outposts" --> E
  E -- "alternate recipes, resource nodes" --> A
  E -- "special villagers" --> T
```

**The work ladder.** Making things and moving things climb the same steps:
**by hand → villagers → operated machines → machines that run themselves**
(power and servicing). Moving: carry → haul → belts → trains.

**Design pillars** (short version, see `DESIGN.md`): your hands first, your
town later · villagers are people, not machines · curiosity pays · progress
you can feel · balance between the branches · relax (no forced combat, the
town is never attacked, no hard time limits) · the world is generated, the
unlock tree is not.

---

## Decisions

| Topic | Decision | Why |
|---|---|---|
| Engine | Godot 4.7, GDScript, Forward+ | What you already know |
| Look | Blocky, 16×16 pixel textures | Readable, cheap to make art for |
| Balance | Every act touches all three branches; each part is tagged with the branch(es) it serves | Avoid drifting into "just Minecraft" |
| Players | Single-player | Multiplayer would double the work of every system |
| Teaching | Tutorial style: each idea is explained right where you use it, then a small task. APIs are named, new syntax is shown, the logic is yours | You learn by writing it, without getting lost |
| Part size | One hard idea per part, 4–7 short steps, 2–3 evenings | Long parts hide the one thing that matters |
| Built by you | Voxel world, player, villagers, town systems, machines and logistics, tiers | The core of the game and the best learning |
| Addons allowed | Generic chores only (debug console, UI helpers, tests), suggested in the part that needs them | Saves time where there's little to learn |
| Scale | 1 block = 1 meter, Y is up, chunks of 16×16×16 blocks | Matches Godot's physics |
| Resources | Resource nodes are infinite and feed the tiers; broken world blocks mostly feed town building | The world isn't turned into a wasteland by tech progress |

---

## Roadmap

Six acts, 42 short parts. Each act **leads with one branch but touches all
three**, and ends with the branches feeding each other a little more. Each
part has **one hard idea** (the "Main learning" column) and ends with a
playable milestone.

**Branch tags:** 🌍 exploration (world, mining, caves, secrets) · 🏘️ town
(villagers, buildings) · ⚙️ automation (recipes, machines, logistics,
tiers) · 🔧 engine (serves all three).

| Act | Part | Topic | Branch | Milestone | Main learning |
|---|---|---|---|---|---|
| **I. The world** | 1 | One chunk of blocks | 🔧 | A 16×16×16 chunk drawn as one mesh, with collision | Voxel data, building meshes in code, face culling, texture arrays |
| | 2 | First-person player, dig and build | 🌍 | Walk around, break and place blocks | `CharacterBody3D`, voxel raycast (DDA), rebuilding chunks |
| | 3 | An endless world | 🌍 | Chunks load and unload around you, without stutter | Chunk manager, noise and biomes, threads, chunk borders |
| | 4 | Soft corners and a clock | 🔧 | Every corner gets a soft shadow; the game knows what time it is | Baked vertex ambient occlusion, time as data |
| | 5 | Sun and moon | 🔧 | The sun crosses the sky, the moon lights the night, shade follows the sky | Light direction from rotations, one light for two bodies, ambient light |
| | 6 | A sky of your own | 🔧 | Your own sky: gradient, sun and moon disks, sunset glow, stars | Sky shaders, directions and dot products, the radiance cubemap |
| | 7 | Fog and the final look | 🔧 | The horizon melts into the sky at any hour; a chosen tonemapper | Aerial perspective, tonemapping, tuning in order |
| | 8 | Saving and loading | 🔧 | Quit, come back, your edits are still there | Seeds, saving only changes |
| **II. Alone in the wild** (by hand) | 9 | Items and inventory | 🔧 | Broken blocks become items in a hotbar and a bag | Data-driven `Resource`s, inventory model vs. UI |
| | 10 | Gathering and tools | 🌍 | Trees; breaking takes time; the right tool is faster | A rule between two pieces of data (block × tool), drops as data |
| | 11 | Resource nodes | 🌍⚙️ | Infinite ore and stone nodes to find, of varying purity; mining one never uses it up | Deterministic placement with rarity, a block that is a *place*, versioned saves |
| | 12 | Crafting by hand | ⚙️ | Hold to craft tools and parts from recipes | Recipes as data (inputs, outputs, time), a process over time |
| | 13 | The first workshop | ⚙️ | Place a furnace; operate it to smelt ore into ingots | Block entities: placed things with state, inventories, saved |
| | 14 | Building blueprints | 🏘️ | Place a ghost house that snaps to the terrain | Previews, snapping, a ghost shader |
| | 15 | Construction sites | 🏘️ | The ghost fills in as you bring materials (world blocks, from the town branch) | Build state, partial structures, saving them |
| | 16 | The first tier | ⚙️ | Deliver complex items to the town hall: tier 1 unlocks new recipes, buildings and a steel pickaxe | Unlocks as data, gating content |
| **III. The first villagers** | 17 | Walking on blocks | 🏘️ | A test character walks to any block you point at | A* on a voxel grid, steps and jumps |
| | 18 | The first villager | 🏘️ | Recruit a villager who follows you and idles | State machines, NPC movement |
| | 19 | Jobs and orders | 🏘️🌍 | Villagers chop, mine nodes and build on command | Job queues, task reservation |
| | 20 | Stockpiles and hauling | 🏘️⚙️ | Villagers carry materials where they're needed | Stockpiles, supply and demand |
| | 21 | Villagers at the workshop | 🏘️⚙️ | Villagers operate the furnace and workbenches from work orders | Production orders, station reservation |
| | 22 | Needs | 🏘️ | Food and water; neglected villagers slow down, never die or leave | Utility AI |
| | 23 | A day in town | 🏘️ | Villagers sleep at home, work by day, gather at facilities | Schedules from the clock, simulation over time |
| | 24 | Caves | 🌍⚙️ | Caves under the hills, with richer nodes and the first secrets | 3D noise, carving |
| **IV. Machines** | 25 | The tech tree screen | ⚙️ | Tiers 1 to 3 as a screen you look forward to | Graphs as data, tree layout, UI |
| | 26 | Power | ⚙️ | Generators and cables; machines light up when connected | Networks on a grid, connected components |
| | 27 | Machines that run themselves | ⚙️🏘️ | Powered machines work alone, slow down over time, and villagers service them | Rate-based simulation, running while unloaded, servicing as a job |
| | 28 | Belts | ⚙️ | Belts carry items between machines | Item transport simulation, ticks |
| | 29 | Measuring production | ⚙️🏘️ | Items per minute, bottlenecks, a production screen | Rates and ratios, statistics over time |
| | 30 | Ruins and alternate recipes | 🌍⚙️ | Ruins hide alternate recipes that make chains simpler | Structure placement across chunks, secret design |
| **V. A wider world** | 31 | Special villagers | 🌍🏘️ | Find villagers with unique abilities out in the world | Generated traits, ability data |
| | 32 | Roads, tunnels and outposts | 🏘️🌍 | Villagers build roads and tunnels; a second town far away | Large build orders, multi-town state |
| | 33 | Getting around | ⚙️🌍 | Tier unlocks change how you move (e.g. glider, grapple) | Movement abilities, streaming at speed |
| | 34 | Trains | ⚙️🏘️ | Rails and trains carry goods between towns | Path following on rails, logistics between far chunks |
| | 35 | Fighting (optional) | 🌍 | Hit and get hit by a monster, with weapons from the tiers | Hitboxes, enemy AI |
| | 36 | Lairs and companions (optional) | 🌍🏘️ | Clear a lair you chose to enter, with villagers, for a reward. The town is never attacked | Squad orders, encounter design |
| **VI. Quality** | 37 | Greedy meshing | 🔧 | Fewer triangles, same world | Greedy meshing, measuring |
| | 38 | Far terrain | 🔧 | See much further | LOD |
| | 39 | Many villagers, many machines | 🔧 | 100 villagers and a big factory at a smooth frame rate | Profiling, simulation LOD |
| | 40 | Sound | 🔧 | The world, the town and the factory sound alive | Audio buses, 3D sound, variation |
| | 41 | Menus and settings | 🔧 | Title screen, pause, options | UI theme, settings |
| | 42 | Playtest and game feel | 🔧 | Feedback, juice, a real playtest | Playtest loop, feedback |

**Roadmap revision (after Part 10.1).** The roadmap was reworked to balance
the three branches. Parts 1–10 kept their numbers (Part 10 lost its tool
tiers and tool wear; versioned saves moved from 8.6 to Part 11). When a
part written before the revision mentions a later part, use this table:

| Before | After |
|---|---|
| 11 Crafting | 12 Crafting by hand |
| 12 Blueprints, 13 Sites | 14, 15 |
| 14 A*, 15 Villager, 16 Jobs, 17 Hauling | 17, 18, 19, 20 |
| 18 Needs, 19 Day in town | 22, 23 |
| 20 Research | 16 The first tier (tiers by production, not research) |
| 21 Tech tree screen | 25 |
| 22 Fighting, 23 Lairs | 35, 36 |
| 24 Caves | 24 |
| 25 Ruins | 30 Ruins and alternate recipes |
| 26 Cart | dropped: trains (34) carry goods instead |
| 27 Airship | 33 Getting around (movement unlocks) |
| 28 Greedy, 29 Far terrain, 30 Many villagers | 37, 38, 39 |
| 31 Sound, 32 Menus, 33 Playtest | 40, 41, 42 |

**Older numbers.** Parts 1 to 4 were written when there were 16 longer parts.
When they mention a later part, use this table first, then the one above:

| 16-part plan | 33-part plan |
|---|---|
| 4 (steps 4.6–4.9) | 5, 6, 7 |
| 5 Saving | 8 |
| 6 Items, gathering, crafting | 9, 10, 11 |
| 7 Blueprints | 12, 13 |
| 8 First villager | 14, 15 |
| 9 Jobs | 16, 17 |
| 10 Needs | 18, 19 |
| 11 Tech tree | 20, 21 |
| 12 Combat | 22, 23 |
| 13 Exploration | 24, 25 |
| 14 Vehicles | 26, 27 |
| 15 Performance | 28, 29, 30 |
| 16 Polish | 31, 32, 33 |

**How the parts depend on each other**

```mermaid
flowchart LR
  P8[8 Save] --> P9[9 Items] --> P10[10 Gathering] --> P11[11 Nodes] --> P12[12 Crafting] --> P13[13 Workshop]
  P9 --> P14[14 Blueprints] --> P15[15 Sites]
  P13 --> P16[16 First tier]
  P15 --> P16
  P15 --> P17[17 A*] --> P18[18 Villager] --> P19[19 Jobs] --> P20[20 Hauling] --> P21[21 Villagers at workshop]
  P13 --> P21
  P20 --> P22[22 Needs] --> P23[23 Day in town]
  P11 --> P24[24 Caves]
  P16 --> P25[25 Tree screen]
  P21 --> P26[26 Power] --> P27[27 Self-running machines] --> P28[28 Belts] --> P29[29 Measuring]
  P24 --> P30[30 Ruins, alt recipes]
  P12 --> P30
  P23 --> P31[31 Special villagers]
  P23 --> P32[32 Roads, outposts] --> P34[34 Trains]
  P28 --> P34
  P25 --> P33[33 Getting around]
  P25 --> P35[35 Fighting] --> P36[36 Lairs]
  P29 --> P37[37 Greedy] --> P38[38 Far terrain] --> P39[39 Many villagers, machines]
  P39 --> P40[40 Sound] --> P41[41 Menus] --> P42[42 Playtest]
```

The order inside an act can bend. Parts 14–15 (blueprints) only need
items, so they can come before 11–13 if you want to build first. Part 24
(caves) only needs Part 11, so it's a good break whenever the town parts
feel long. Shader topics are spread out (Parts 1, 4, 6, 10, 14, 38) so you
never go long without one.

---

## How each part is organised

From Part 5 on, parts are written as **tutorials**: you read a little, do a
little, check, and move on. There is no separate "concepts" chapter to read
first. (Parts 1–4 use the older layout, concepts first, then steps.)

From Part 11 on, the **game design decisions** of a part are listed first in
`docs/design/NN_name.md` and validated before the part is written: the
game comes first, the learning second. When the part and its design file
disagree, the design file wins.

1. **Goal**: what you'll have at the end, and why it matters for the game.
2. **What you'll learn**: 3–5 bullets. The one hard idea is named.
3. **Where you are**: what your code does today, what the part changes,
   and anything I noticed in your code that matters for it.
4. **Steps** (`5.1`, `5.2`…), each one sitting (30–90 minutes):
   - **Why**: the problem this step solves, in one or two sentences.
   - **How it works**: just the idea this step needs, with a diagram or worked
     numbers. Short.
   - **Your turn**: small numbered actions. Classes, functions and properties
     are named; brand-new syntax gets a short snippet. The logic is yours.
   - **Check**: what you should see when it works.
   - **Stuck?**: one nudge, folded. Open it only after trying.
   - **Think** (sometimes): one question worth a minute.
5. **Make it feel good**: a small task about quality or game feel.
6. **Stretch goals**: optional extras.
7. **Done when…**: a checklist to know the part is finished.

The guide doesn't give you the finished code. Look things up with **F1** in
the editor (the built-in docs) as you go.

---

## How to get help

Write these in the Ziva chat. Use the step number.

| You write | You get |
|---|---|
| `hint for 1.4` | A small nudge in the right direction |
| `hint 2 for 1.4` | A more specific pointer |
| `hint 3 for 1.4` | A near-answer |
| `explain 1.4` | A deeper explanation of the concept, still without the code |
| `review 1.4` | I read your code and point at bugs, without rewriting it |
| `solution for 1.4` | The full answer, only if you ask |
| `next part` | I write the next part, adjusted to your actual code and to what you found hard |

Tips for asking:
- Say what you expected and what you see instead. A screenshot or a number
  (face count, FPS, an error) helps a lot.
- If you changed the plan (different chunk size, skipped a step), say so, and
  later parts will adapt.

---

## Conventions

**Code**
- Typed GDScript everywhere: `var count: int = 0`, `func build() -> void:`.
- Descriptive names (`block_index`, not `i`), except for domain terms you've
  learned (`uv`, `lerp`, `normal`).
- `class_name` on reusable scripts.
- One responsibility per script. Data (blocks, items, recipes) lives in
  `Resource` files, not in code.

**World**
- 1 block = 1 meter. Y is up.
- A block at integer position `(x, y, z)` fills the cube from `(x, y, z)` to
  `(x + 1, y + 1, z + 1)`.
- Chunks are 16 × 16 × 16 blocks.

**Project layout** (reorganized after Part 11.1)

```
res://
  main.tscn  main.gd   the starting scene, nothing else at the root
  DESIGN.md
  docs/                tutorial/, design/ (per-part decisions), notes/, images/ (ignored by Godot)
  common/              small helpers used everywhere (utils.gd)
  world/               World facade, coordinates, voxel raycast
    chunks/            chunk data, mesher, map, streamer, presenter, chunk shader
    generation/        terrain generator, noises, biomes/ (biomes/data/: biome .tres)
    environment/       time of day, sun and moon, sky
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
  dev/                 never runs in the game: labs/, benchmarks/, tests/ (whole-game tests)
  art_src/             art source files (ignored by Godot)
```

Rules:
- **Folders are game features, not file types.** No `shaders/` or
  `scenes/`: a shader lives next to the thing that uses it.
- **Data a registry loads goes in a `data/` folder** of its feature, and
  nothing else goes there. Recipes, tiers and machines will follow.
- **A folder past ~15 files splits** into sub-features.
- **Tests sit next to the code** (`*_test.gd`); only tests that need the
  whole game go in `dev/tests/`.
- **Game folders hold only the game.** Labs and benchmarks go in `dev/`,
  sources in `art_src/`.
- **Create a folder when its first file arrives**, not before.

Where later parts go: crafting (12) `crafting/`, workshop and machines
(13, 26–27) `machines/`, blueprints and sites (14–15) `building/`, tiers
(16, 25) `progression/`, A* (17) `navigation/`, villagers (18–23, 31)
`villagers/` and `town/`, caves and ruins (24, 30) `world/generation/`,
belts and trains (28, 34) `logistics/`.

**Old paths.** Parts 1–11 were written before the reorganization. When a
part names a file that has moved, the table below gives the new place.

| Old | New |
|---|---|
| `world/chunk*.gd`, `chunk.scn`, `chunk.gdshader`, `chunk_material.tres` | `world/chunks/` |
| `world/terrain_generator.gd`, `*_noise.tres`, `world/biomes/` | `world/generation/` (biome `.tres` in `biomes/data/`) |
| `world/time_of_day.gd`, `sky*`, `day_sky.gd`, `sun_and_moon.gd` | `world/environment/` |
| `world/world_save.gd` | `world/save/` |
| `world/target_block_outline.gd`, `outline_*`, `player_target.gdshader` | `player/targeting/` |
| `world/player_chunk_outline.gd` | `debug/` |
| `world/chunk_lab.*`, `chunk_helper.gd`, `terrain_lab.*`, `debug/ball.tscn` | `dev/labs/` |
| `world/chunk_benchmark.gd`, `debug/world_race_test.*` | `dev/benchmarks/`, `dev/tests/` |
| `blocks/*.tres`, `blocks/spritesheet_tiles.png` | `blocks/data/`, `blocks/textures/` |
| `blocks/block_breaker.gd`, `break_*` | `blocks/breaking/` |
| `items/*.tres` | `items/data/` (`tool_hand.tres` in `items/tools/`) |
| `items/tool_stats.gd`, `block_mesher.gd`, `sprite_mesher.gd`, `icon_baker.gd` | `items/tools/`, `items/meshing/` |
| `player/*_camera.*` | `player/cameras/` |
| `ui/hotbar.*`, `item_slot.*`, `ui/bag_screen.*`, `loading_screen.gd` | `ui/hud/`, `ui/screens/` |
| `ui/fonts/`, `ui/*.tres` | `ui/theme/` |
| `utils/utils.gd` | `common/` |
| `tutorial/`, `tutorial/design/` | `docs/tutorial/`, `docs/design/` |

---

## Tools and references

- **Pixel art:** Pixelorama (free, made in Godot), Aseprite, LibreSprite.
- **Free textures and models:** Kenney (kenney.nl), CC0. Its voxel and
  survival packs fit this style.
- **Godot docs:** "Procedural geometry" (ArrayMesh, SurfaceTool), "Using
  multiple threads", "Your first 3D shader", "Sky shaders" (Part 6),
  "Environment and post-processing" (Part 7).
- **Voxel articles:** 0fps.net "Meshing in a Minecraft game" (Part 37),
  Amanatides & Woo "A Fast Voxel Traversal Algorithm" (Part 2).
- **Pathfinding:** Red Blob Games, "Introduction to A*" (Part 17).
- **Game AI:** "Game AI Pro" chapters on utility AI (free online) (Part 22).
- **Automation design:** the Satisfactory wiki pages on milestones and
  alternate recipes show how tiers and optional unlocks are balanced
  (Parts 16, 25, 30).

---

## Progress

- [x] Part 1: One chunk of blocks
- [x] Part 2: First-person player, dig and build
- [x] Part 3: An endless world
- [x] Part 4: Soft corners and a clock
- [x] Part 5: Sun and moon
- [x] Part 6: A sky of your own
- [x] Part 7: Fog and the final look
- [x] Part 8: Saving and loading (without 8.6: versions come in Part 11)
- [x] Part 9: Items and inventory
- [x] Part 10: Gathering and tools
- [ ] Part 11: Resource nodes
- [ ] Part 12: Crafting by hand
- [ ] Part 13: The first workshop
- [ ] Part 14: Building blueprints
- [ ] Part 15: Construction sites
- [ ] Part 16: The first tier
- [ ] Part 17: Walking on blocks
- [ ] Part 18: The first villager
- [ ] Part 19: Jobs and orders
- [ ] Part 20: Stockpiles and hauling
- [ ] Part 21: Villagers at the workshop
- [ ] Part 22: Needs
- [ ] Part 23: A day in town
- [ ] Part 24: Caves
- [ ] Part 25: The tech tree screen
- [ ] Part 26: Power
- [ ] Part 27: Machines that run themselves
- [ ] Part 28: Belts
- [ ] Part 29: Measuring production
- [ ] Part 30: Ruins and alternate recipes
- [ ] Part 31: Special villagers
- [ ] Part 32: Roads, tunnels and outposts
- [ ] Part 33: Getting around
- [ ] Part 34: Trains
- [ ] Part 35: Fighting (optional)
- [ ] Part 36: Lairs and companions (optional)
- [ ] Part 37: Greedy meshing
- [ ] Part 38: Far terrain
- [ ] Part 39: Many villagers, many machines
- [ ] Part 40: Sound
- [ ] Part 41: Menus and settings
- [ ] Part 42: Playtest and game feel

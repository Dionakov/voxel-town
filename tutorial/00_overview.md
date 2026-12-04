# Voxel Town: Build a Voxel Town-Building Game in Godot

A long-form guide for building a first-person, Minecraft-style voxel game in
Godot 4.7, where you start alone in the wild and grow into a town of
villagers, with a tech tree, secrets to find, and vehicles.

It's a **learning project first**: every part teaches real techniques used in
shipped games, and every part ends with something you can play. It's also
written so the result is a **good game**, not just a pile of tech demos.

---

## The game

**Pitch:** You wake up alone in a vast, blocky wilderness. You chop, dig and
build with your own hands, until you meet your first villager. Recruit people,
give them homes, food and water, and send them to gather, build and fight.
Research new technology to unlock buildings, tools, villager abilities and
vehicles, and explore the world to uncover its secrets.

**Core loop**

```
   explore ──► gather ──► build ──► recruit
      ▲                                 │
      │                                 ▼
  unlock tech ◄── produce ◄── keep villagers happy
```

**Design pillars:** when you're unsure about a decision, come back here.

1. **Your hands first, your town later.** Everything a villager does, the
   player did by hand first. Delegating should feel like a reward.
2. **Every villager matters.** Villagers have names, visible needs and
   visible work. A town is people, not numbers.
3. **Curiosity pays.** The world hides things worth finding: ruins, caves,
   rare materials, clues. Exploring is never wasted time.
4. **Progress you can feel.** Each tech unlock changes *how* you play, not
   just numbers.

---

## Decisions

| Topic | Decision | Why |
|---|---|---|
| Engine | Godot 4.7, GDScript, Forward+ | What you already know |
| Look | Blocky, Minecraft-like, 16×16 pixel textures | Readable, cheap to make art for |
| Players | Single-player | Multiplayer would double the work of every system |
| Teaching | Tutorial style: each idea is explained right where you use it, then a small task. APIs are named, new syntax is shown, the logic is yours | You learn by writing it, without getting lost |
| Part size | One hard idea per part, 4–7 short steps, 2–3 evenings | Long parts hide the one thing that matters |
| Built by you | Voxel world, player, villagers, town systems, tech tree | The core of the game and the best learning |
| Addons allowed | Generic chores only (debug console, UI helpers, tests), suggested in the part that needs them | Saves time where there's little to learn |
| Scale | 1 block = 1 meter, Y is up, chunks of 16×16×16 blocks | Matches Godot's physics and Minecraft's feel |

---

## Roadmap

Five acts, 33 short parts. The order puts the **most important systems
first** and leaves detail and polish for later. Each part has **one hard
idea** (the "Main learning" column) and ends with a playable milestone.

| Act | Part | Topic | Milestone | Main learning |
|---|---|---|---|---|
| **I. The world** | 1 | One chunk of blocks | A 16×16×16 chunk drawn as one mesh, with collision | Voxel data, building meshes in code, face culling, texture arrays |
| | 2 | First-person player, dig and build | Walk around, break and place blocks | `CharacterBody3D`, voxel raycast (DDA), rebuilding chunks |
| | 3 | An endless world | Chunks load and unload around you, without stutter | Chunk manager, noise and biomes, threads, chunk borders |
| | 4 | Soft corners and a clock | Every corner gets a soft shadow; the game knows what time it is | Baked vertex ambient occlusion, time as data |
| | 5 | Sun and moon | The sun crosses the sky, the moon lights the night, shade follows the sky | Light direction from rotations, one light for two bodies, ambient light |
| | 6 | A sky of your own | Your own sky: gradient, sun and moon disks, sunset glow, stars | Sky shaders, directions and dot products, the radiance cubemap |
| | 7 | Fog and the final look | The horizon melts into the sky at any hour; a chosen tonemapper | Aerial perspective, tonemapping, tuning in order |
| | 8 | Saving and loading | Quit, come back, your edits are still there | Seeds, saving only changes, versioned saves |
| **II. Alone in the wild** | 9 | Items and inventory | Broken blocks become items in a hotbar and a bag | Data-driven `Resource`s, inventory model vs. UI |
| | 10 | Gathering and tools | Chopping takes time; a pickaxe digs faster | Break progress, tool tiers, drops as data |
| | 11 | Crafting | Craft planks, then a tool | Recipes as data, crafting UI |
| | 12 | Building blueprints | Place a ghost house that snaps to the terrain | Previews, snapping, a ghost shader |
| | 13 | Construction sites | The ghost fills in as you bring materials | Build state, partial structures, saving them |
| **III. The town** | 14 | Walking on blocks | A test character walks to any block you point at | A* on a voxel grid, steps and jumps |
| | 15 | The first villager | Recruit a villager who follows you and idles | State machines, NPC movement |
| | 16 | Jobs and orders | Villagers gather and build on command | Job queues, task reservation |
| | 17 | Stockpiles and hauling | Villagers carry materials where they're needed | Stockpiles, supply and demand |
| | 18 | Needs | Food and water; neglected villagers slow down, never die or leave | Utility AI |
| | 19 | A day in town | Villagers sleep at home, work by day, gather at facilities | Schedules from the clock, simulation over time, balancing |
| **IV. Progress and adventure** | 20 | Research | Research unlocks buildings, abilities, tools | Graphs as data, gating |
| | 21 | The tech tree screen | A tree you look forward to | Tree layout, UI |
| | 22 | Fighting (optional) | Hit and get hit by a monster | Hitboxes, enemy AI |
| | 23 | Lairs and companions (optional) | Clear a lair you chose to enter, with villagers, for a reward. The town is never attacked | Squad orders, encounter design |
| | 24 | Caves | Caves under the hills | 3D noise, carving |
| | 25 | Ruins and secrets | Ruins, hidden loot, clues | Structure placement across chunks, secret design |
| | 26 | The cart | Drive a land cart | `VehicleBody3D` |
| | 27 | The airship | Fly over the world | Flight, streaming at speed |
| **V. Quality** | 28 | Greedy meshing | Fewer triangles, same world | Greedy meshing, measuring |
| | 29 | Far terrain | See much further | LOD |
| | 30 | Many villagers | 100 villagers at a smooth frame rate | Profiling, simulation LOD |
| | 31 | Sound | The world sounds alive | Audio buses, 3D sound, variation |
| | 32 | Menus and settings | Title screen, pause, options | UI theme, settings |
| | 33 | Playtest and game feel | Feedback, juice, a real playtest | Playtest loop, feedback |

**Old numbers.** Parts 1 to 4 were written when there were 16 longer parts.
When they mention a later part, use this table:

| Old | New |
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
  P3[3 Endless world] --> P4[4 Soft corners, clock] --> P5[5 Sun] --> P6[6 Sky] --> P7[7 Fog]
  P3 --> P8[8 Save]
  P8 --> P9[9 Items] --> P10[10 Gathering] --> P11[11 Crafting] --> P12[12 Blueprints] --> P13[13 Sites]
  P13 --> P14[14 A*] --> P15[15 Villager] --> P16[16 Jobs] --> P17[17 Hauling]
  P17 --> P18[18 Needs] --> P19[19 Day in town]
  P4 --> P19
  P19 --> P20[20 Research] --> P21[21 Tree UI]
  P20 --> P22[22 Fighting] --> P23[23 Lairs]
  P20 --> P26[26 Cart] --> P27[27 Airship]
  P3 --> P24[24 Caves] --> P25[25 Ruins]
  P19 --> P28[28 Greedy] --> P29[29 Far terrain] --> P30[30 Many villagers]
  P30 --> P31[31 Sound] --> P32[32 Menus] --> P33[33 Playtest]
```

Parts 5–7 (looks) can be moved later if you're impatient to get to
villagers: only Part 19 needs the clock, and you already have it. Shader
topics are spread out (Parts 1, 4, 6, 12, 27, 29) so you never go long
without one.

---

## How each part is organised

From Part 5 on, parts are written as **tutorials**: you read a little, do a
little, check, and move on. There is no separate "concepts" chapter to read
first. (Parts 1–4 use the older layout, concepts first, then steps.)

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

**Project layout** (you'll create it in Part 1)

```
res://
  blocks/        block definitions (.tres) and textures
  world/         chunk, chunk manager, world generation
  player/
  villagers/
  items/
  ui/
  shaders/
  debug/         debug overlays and tools
```

---

## Tools and references

- **Pixel art:** Pixelorama (free, made in Godot), Aseprite, LibreSprite.
- **Free textures and models:** Kenney (kenney.nl), CC0. Its voxel and
  survival packs fit this style.
- **Godot docs:** "Procedural geometry" (ArrayMesh, SurfaceTool), "Using
  multiple threads", "Your first 3D shader", "Sky shaders" (Part 6),
  "Environment and post-processing" (Part 7).
- **Voxel articles:** 0fps.net "Meshing in a Minecraft game" (Part 28),
  Amanatides & Woo "A Fast Voxel Traversal Algorithm" (Part 2).
- **Pathfinding:** Red Blob Games, "Introduction to A*" (Part 14).
- **Game AI:** "Game AI Pro" chapters on utility AI (free online) (Part 18).

---

## Progress

- [x] Part 1: One chunk of blocks
- [x] Part 2: First-person player, dig and build
- [x] Part 3: An endless world
- [x] Part 4: Soft corners and a clock
- [ ] Part 5: Sun and moon
- [ ] Part 6: A sky of your own
- [ ] Part 7: Fog and the final look
- [ ] Part 8: Saving and loading
- [ ] Part 9: Items and inventory
- [ ] Part 10: Gathering and tools
- [ ] Part 11: Crafting
- [ ] Part 12: Building blueprints
- [ ] Part 13: Construction sites
- [ ] Part 14: Walking on blocks
- [ ] Part 15: The first villager
- [ ] Part 16: Jobs and orders
- [ ] Part 17: Stockpiles and hauling
- [ ] Part 18: Needs
- [ ] Part 19: A day in town
- [ ] Part 20: Research
- [ ] Part 21: The tech tree screen
- [ ] Part 22: Fighting (optional)
- [ ] Part 23: Lairs and companions (optional)
- [ ] Part 24: Caves
- [ ] Part 25: Ruins and secrets
- [ ] Part 26: The cart
- [ ] Part 27: The airship
- [ ] Part 28: Greedy meshing
- [ ] Part 29: Far terrain
- [ ] Part 30: Many villagers
- [ ] Part 31: Sound
- [ ] Part 32: Menus and settings
- [ ] Part 33: Playtest and game feel

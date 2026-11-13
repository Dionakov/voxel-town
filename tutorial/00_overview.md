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
| Teaching | Concepts explained in depth; tasks and hints, no full code | You learn by writing it |
| Built by you | Voxel world, player, villagers, town systems, tech tree | The core of the game and the best learning |
| Addons allowed | Generic chores only (debug console, UI helpers, tests), suggested in the part that needs them | Saves time where there's little to learn |
| Scale | 1 block = 1 meter, Y is up, chunks of 16×16×16 blocks | Matches Godot's physics and Minecraft's feel |

---

## Roadmap

Five acts, sixteen parts. The order puts the **most important systems first**
and leaves detail and polish for later. Each part ends with a playable
milestone.

| Act | Part | Topic | Milestone | Main learning |
|---|---|---|---|---|
| **I. The world** | 1 | One chunk of blocks | A 16×16×16 chunk drawn as one mesh, with collision | Voxel data, building meshes in code, face culling, texture arrays |
| | 2 | First-person player, dig and build | Walk around, break and place blocks | `CharacterBody3D`, voxel raycast (DDA), rebuilding chunks |
| | 3 | An endless world | Chunks load and unload around you, without stutter | Chunk manager, noise and biomes, threads, chunk borders |
| | 4 | Making it look good (1) | Soft corners, fog, day and night | Baked ambient occlusion, sky shader, lighting |
| | 5 | Saving and loading | Quit, come back, your edits are still there | Seeds, saving only changes, versioned saves |
| **II. Alone in the wild** | 6 | Items, gathering, crafting | Chop a tree, craft a tool | Data-driven `Resource`s, inventory model vs. UI |
| | 7 | Building blueprints | Place a ghost house that fills in as you add materials | Previews, snapping, construction sites |
| **III. The town** | 8 | The first villager | Recruit a villager who follows you | NPC movement, A* on voxels, state machines |
| | 9 | Jobs and orders | Villagers gather, carry and build on command | Job queues, task reservation, stockpiles |
| | 10 | Needs | Housing, food, water, facilities; neglected villagers slow down, never die or leave | Utility AI, simulation over time, balancing |
| **IV. Progress and adventure** | 11 | Tech tree | Research unlocks buildings, abilities, tools | Graphs as data, gating, tree UI |
| | 12 | Combat (optional) | Clear a monster lair you chose to enter, with weapons and villager companions, for a reward. The town is never attacked | Hitboxes, enemy AI, squad orders |
| | 13 | Exploration and secrets | Caves, ruins, hidden loot and clues | 3D noise, structure placement, secret design |
| | 14 | Vehicles | A land cart, then an airship | `VehicleBody3D`, flight, streaming at speed |
| **V. Quality** | 15 | Performance and scale | Big world, many villagers, smooth frame rate | Greedy meshing, LOD, profiling, simulation LOD |
| | 16 | Polish and game feel | Sound, feedback, menus, settings, playtesting | Audio, UI theme, settings, playtest loop |

**How the parts depend on each other**

```mermaid
flowchart LR
  P1[1 Chunk] --> P2[2 Player] --> P3[3 Endless world] --> P5[5 Save]
  P3 --> P4[4 Looks]
  P2 --> P6[6 Items] --> P7[7 Blueprints] --> P8[8 Villager]
  P8 --> P9[9 Jobs] --> P10[10 Needs] --> P11[11 Tech tree]
  P11 --> P12[12 Combat]
  P11 --> P14[14 Vehicles]
  P3 --> P13[13 Secrets]
  P10 --> P15[15 Performance] --> P16[16 Polish]
```

Part 4 (looks) can be moved later if you're impatient to get to villagers.
Shader topics are spread out (Parts 1, 4, 13, 14, 15) so you never go long
without one.

---

## How each part is organised

1. **Goal**: what you'll have at the end, and why it matters for the game.
2. **Concepts**: the ideas you need, explained in depth, with diagrams,
   worked numbers and common pitfalls. Read this before starting the steps.
3. **Steps** (`1.1`, `1.2`…): each has a **task**, a **checkpoint** (what you
   should see when it works) and **questions** to think about.
4. **Make it feel good**: a small task about quality or game feel.
5. **Stretch goals**: optional extras.
6. **Done when…**: a checklist to know the part is finished.

The guide names the classes, functions and nodes you'll need, but doesn't give
you the finished code. Look things up with **F1** in the editor (the built-in
docs) as you go.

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
  multiple threads", "Your first 3D shader".
- **Voxel articles:** 0fps.net "Meshing in a Minecraft game" (Part 15),
  Amanatides & Woo "A Fast Voxel Traversal Algorithm" (Part 2).
- **Pathfinding:** Red Blob Games, "Introduction to A*" (Part 8).
- **Game AI:** "Game AI Pro" chapters on utility AI (free online) (Part 10).

---

## Progress

- [x] Part 1: One chunk of blocks
- [ ] Part 2: First-person player, dig and build
- [ ] Part 3: An endless world
- [ ] Part 4: Making it look good (1)
- [ ] Part 5: Saving and loading
- [ ] Part 6: Items, gathering, crafting
- [ ] Part 7: Building blueprints
- [ ] Part 8: The first villager
- [ ] Part 9: Jobs and orders
- [ ] Part 10: Needs
- [ ] Part 11: Tech tree
- [ ] Part 12: Combat
- [ ] Part 13: Exploration and secrets
- [ ] Part 14: Vehicles
- [ ] Part 15: Performance and scale
- [ ] Part 16: Polish and game feel

# Part 3: An Endless World

**Act I: The world**. Previous: Part 2, First-person player, dig and build.
Next: Part 4, Making it look good (1).

---

## Goal

By the end of this part you can **walk or fly in any direction for as long
as you like**. The world appears in front of you and disappears behind you.
The terrain comes from a **seed** and **noise**: hills, plains and a few
**biomes**, and the same seed always gives the same world. Faces between
chunks are **culled**, and the loading happens on **other CPU cores**, so
the game doesn't hitch while you explore.

**Why this matters for the game:** the "Curiosity pays" pillar needs a world
worth exploring, and big enough that there's always something past the next
hill. Everything later happens in this streamed world: villagers walking to a
forest (Part 9), secrets (Part 13), a cart trip (Part 14). And
**determinism** (seed + position → always the same blocks) is what keeps
Part 5's save files small: you only save what the player changed.

**What you'll learn**
- Measuring stutter: frame times, not FPS
- Streaming: a window of chunks, load and unload radius, hysteresis, priority
- The chunk lifecycle as a **state machine**
- Culling faces across chunk borders with a **padded snapshot**
- Noise: gradient noise, frequency, octaves, shaping, seeds
- Biomes, and blending them without cliffs
- Threads: `WorkerThreadPool`, what's safe on a worker, jobs, stale results,
  shutting down cleanly

**Time:** probably 6–8 evenings. This is the biggest part of Act I. Threads
(step 3.5) is the hard step. The steps before it are ordered so you arrive
there with working single-threaded code, and only have to move it.

---

## Before you start: notes on your Part 2

I read all your code and ran the game. Some of this is a real
**correction**: a few bugs that you can't see yet but that Part 3 would make
much worse.

### What's really good

- **The voxel raycast.** 15 test cases, including off-center starts,
  three-axis diagonals, a start on an exact integer and a zero direction.
  All pass. Using `min_axis_index()` and indexing a `Vector3` by axis kept it
  short. A pure function plus a table of tests is exactly how to write a
  tricky algorithm.
- **The outline shader.** Scaling `VERTEX` by 0.995 *in view space* pulls the
  outline toward the camera by 0.5 % of its distance. That's a depth bias
  that grows with distance, which is where z-fighting is worst. It's better
  than the fixed `1.002` the guide suggested.
- **Game feel.** Coyote time, jump buffering, hold to repeat, sprint with a
  FOV change and fly mode. That's all of "Make it feel good" plus two
  stretch goals.
- **The conversions** pass the 2.2 table, negatives included.

### Bugs to fix (most important first)

1. **Your overlay falls into the negative number trap, twice**
   (`debug_ui.gd`, lines 24–26).
   - `Vector3(Vector3i(position * 100) / 100)` divides a `Vector3i` by an
	 `int`, which is integer division. You get whole meters, truncated toward
	 zero. Your screenshot shows "World pos: (-7.0, 12.0, 5.0)".
   - `World._to_local_position(position)` receives a `Vector3`. GDScript
	 silently converts it to `Vector3i` **by truncating**. In your
	 screenshot, at x ≈ −7.4, the block is −8 (local 8). The overlay shows
	 local 9, which comes from −7. The line labeled "Block pos" also shows
	 the *local* position, not the block position.
   - Fix: write the third conversion that 2.2 asked for (world position →
	 block position, using floor), use it everywhere, and show floats with
	 `"%.2f"`. Then redo the 2.9 checkpoint going from x = 0 to x = −1. In
	 Part 3, "which chunk is the player in?" drives all the loading, so it
	 must be right.

2. **You can place a block inside your own head** (`player.gd`, line 123).
   The player's AABB starts at `global_position - player_size / 2.0`, so
   it's **centered on the feet**: from 0.9 m below them to 0.9 m above. But
   the body's origin *is* the feet (Part 2, C3). Test: stand in a 2-high
   tunnel, look straight up at the ceiling and right-click. The block goes
   into the cell at head height and you're stuck inside it. Fix: offset only
   x and z by half the size. (I checked: `AABB.intersects()` returns `false`
   for boxes that only touch, so standing on a block still counts as "not
   inside it".)

3. **Timers are connected to the wrong handlers** (`player.tscn`, the last
   lines). `EarlyJumpTimer.timeout` is also connected to
   `_on_late_jump_timer_timeout`, and `BreakBlockTimer.timeout` to *both*
   jump handlers. So every 0.25 s of holding the left button cancels coyote
   time and the jump buffer. The root cause: the timers aren't `one_shot`,
   so you needed handlers to stop them. Set `one_shot = true` on all three,
   then delete the three handlers and their connections. In `main.scn`,
   `Player.new_look_target` is also connected to
   `Player._on_new_look_target`, a method that doesn't exist.

4. **Accelerations are per tick, and applied to the whole velocity**
   (`player.gd`, lines 63–64).
   - No `× delta`: `ground_acceleration = 0.5` means 0.5 m/s *per tick*,
	 which is 30 m/s² only because physics runs at 60 Hz. Change the tick
	 rate and the game feels different. `fov_transition_speed` in
	 `first_person_camera.gd` (line 38) is worse: it's per **frame**. That's
	 0.6° × 165 = 99°/s on your monitor and 36°/s on a 60 Hz one. Rule:
	 write rates *per second* and multiply by `delta`.
   - `velocity.move_toward(target, ...)` on the full `Vector3`: the target's
     `y` is 0, so part of each step is spent pulling the vertical speed
	 toward 0. (The result's `y` is thrown away, but the step budget isn't.)
     Falling at 10 m/s, only about 40 % of the air acceleration goes
     sideways (4.3 ÷ √(4.3² + 10²) ≈ 0.39). Air control fades the faster you
	 fall. That's the pitfall from Part 2, C2.

5. **The click that captures the mouse also breaks a block** (2.4, task 2).
   Breaking reads `Input.is_action_pressed()`, which doesn't care whether an
   event was handled, and the camera never marks it as handled anyway. Also,
   after Escape, clicks still break and place blocks. Only act while the
   mouse is captured. While you're there, put breaking, placing and
   targeting on **one** clock: right now placing runs in `_input()`,
   breaking in `_process()` and targeting in `_physics_process()`. The rule
   from Part 2, C5: game logic runs in `_physics_process()`.

6. **The camera is tilted.** The `Camera3D` inside
   `first_person_camera.tscn` still has a −11.9° pitch left over from the
   third-person camera. So "pitch 0" doesn't look level, and your ±70° clamp
   is really −82° to +58°. Reset its transform.

7. **Errors at startup and missing stats.** `world.gd`, line 113 sets
   `global_position` before `add_child()`. That prints 16 errors
   ("`!is_inside_tree()`") every run. Use `position` (the World sits at the
   origin), or set it after adding the child. And you connect `mesh_built`
   *after* `add_child()`, which is when `_ready()` builds the mesh, so the
   first 16 builds are never reported. That's why the overlay shows −1 at
   startup.

8. **12 warnings** in the Debugger: 6 unused `delta`, 3 integer divisions, a
   narrowing conversion, a ternary mixing `int` and `float`, and a parameter
   `is_on_floor` that shadows the method. Part 3 adds threads, and errors in
   worker threads show up in the same list. You need it empty to notice
   them.

### Will get in the way in Part 3

9. **`VoxelRaycast.Hit` uses `Vector3`** for the block position and the
   normal, and the `Callable` receives a `Vector3` that `World.is_solid()`
   silently converts to `Vector3i`. It works today only because the values
   are already whole numbers. Make them `Vector3i`, so the type itself says
   "this is a block position" (Part 2, C6). Add the `distance` too:
   villagers will need it (Part 8).
10. **Every `Chunk` listens for C** (`debug_rebuild_chunk`). In `main.scn`,
	pressing C turns all 16 chunks into test shapes, and soon there will be
	a thousand chunks. Move the test shapes into a script for the chunk lab.
	`Chunk` should only display what it's given.
11. **`World` does too much**: chunks, conversions and the outline mesh.
    Part 3 adds a lot to `World`. Move the outline into its own node (for
    example `BlockOutline`, listening to `new_look_target`).
12. **The player depends on whichever camera is current.**
    `get_viewport().get_camera_3d()` drives both aiming and movement, and the
	ray starts at the camera's *interpolated* position (updated in
	`_process()`), not at the physics position. In 3.8 you may add a debug
	camera to watch chunks load from above, and your player would then walk
	relative to *that* camera. Give the player an explicit reference (an
	`@export`), or keep yaw and pitch on the player as Part 2 suggested.
13. **Small ones.**
	- `_to_chunk_position` and `_to_local_position` start with `_`
	  ("private") but `DebugUi` uses them. Make them public.
	- `set_block()` outside the loaded chunks prints an error (your
	  screenshot: "Chunk at (-1, 1, 0) is not loaded"). Placing on top of
	  the world is normal gameplay, not an error. Return `false` instead.
	- `world_test.gd` prints one case. It doesn't check the 2.2 table.
    - `DebugUi` finds the player by name in `current_scene`. Use an
      `@export`.
    - `var _target_fov: float = fov` runs **before** the Inspector value is
      applied. Member initializers run when the object is created, and
      exported values are set after that. Assign it in `_ready()`.

**Your Part 2 numbers** (from your screenshot): one edit costs about
11.8 ms (mesh) + 2.7 ms (collision) = 14.5 ms, that's 2.4 frames at 165 Hz.
Keep that number in mind for C1.

Did you feel a bump when crossing a chunk border (2.8)? Write it down in 3.0
if you haven't yet. Part 3 adds a lot more borders.

---

## Concepts

### C1. Stutter: measure frame times, not FPS

FPS is an **average**. Picture a second with 164 frames of 6 ms and one
frame of 30 ms. The counter still says about 160 FPS, but you clearly see
the camera freeze. What players feel is the **worst frame**, not the
average.

| Monitor | Time you have per frame |
|---|---|
| 60 Hz | 16.7 ms |
| 144 Hz | 6.9 ms |
| 165 Hz (yours) | 6.06 ms |

The engine needs part of that for rendering and physics, so your scripts get
maybe half.

**What your code costs today** (I timed your actual code, headless, on your
Mac):

| Work, for one chunk | Time |
|---|---|
| `fill_for_testing()` (a `Callable` per block) | ≈ 3 ms |
| Mesh, terrain chunk (≈ 1500 quads) | ≈ 12–13 ms |
| Mesh, chunk full of stone | ≈ 13 ms |
| Mesh, chunk of only air | ≈ 4 ms, **and an error** (see C9) |
| Collision (`create_trimesh_shape()`) | 1–3 ms |

So one chunk costs about 17 ms, roughly 3 frames. With a view radius of 8
chunks, each time you cross a chunk border about 17 new columns of chunks
come into range. That's about 100 chunks to generate and maybe 35 to mesh:
**close to a second of main-thread work** with today's code, every few
seconds of walking.

You'll fix it with three tools, all in this part:

1. **Do less work.** Skip empty chunks, skip hidden faces, generate per
   column instead of per block (about 15 times faster, see C5).
2. **Spread the work.** Give it a time budget per frame.
3. **Move the work** to other CPU cores (C7).

(Making the mesher itself much faster is Part 15.)

**How to measure:** add "worst frame time in the last second" to your
overlay, computed from `_process(delta)`. For details, use the Godot
profiler (Debugger → Profiler) and the Monitors tab. You'll add your own
monitors in 3.8.

### C2. A window of chunks

An infinite world is a **function**, not data. Memory only holds a window
of chunks around the player.

**Vertically: a world with a fixed height.** Decision: chunks are stacked in
**columns** from chunk y = 0 to y = 5 (blocks 0 to 95). Why:
- Heightmap terrain, villager pathfinding (Part 8) and questions like "what's
  the highest block at x, z?" are much simpler with a known top and bottom.
- Minecraft does the same.
- Caves (Part 13) fit inside. Airships (Part 14) fly above the top, where
  there's nothing to load.

Horizontally: no limit.

**How many chunks?** Load the columns inside a **circle**
(`dx² + dz² ≤ radius²`, counted in chunks), not a square. At radius 8, a
square has 289 columns instead of 197, about 45 % more chunks, mostly in
corners you rarely look at.

| Load radius (chunks) | Columns in the circle | Chunks (× 6 layers) | View distance |
|---|---|---|---|
| 4 | 49 | 294 | 64 m |
| 8 | 197 | 1182 | 128 m |
| 12 | 441 | 2646 | 192 m |

**Recompute only when something changes.** Compute the set of wanted chunks
when the player's chunk **column** changes, not every frame. Web analogy:
it's an `onchange` handler, not polling.

**Hysteresis.** Load chunks within radius R, but only unload them beyond
R + 2.

```
unload radius = load radius               unload radius = load radius + 2

player walks back and forth               player walks back and forth
across a chunk border:                    across a chunk border:

step  →  load row 9,   unload row −9      step  →  load row 9
step  ←  load row −9,  unload row 9       step  ←  nothing (row 9 stays)
step  →  load row 9,   unload row −9      step  →  nothing
...      (all that work, every step)      ...
```

A thermostat works the same way: it heats until 21 °C and only starts again
at 19 °C, otherwise it would click on and off every few seconds. Web
analogy: a debounce.

**Priority.** Nearest first. Sort the wanted chunks by distance to the
player. (Stretch: chunks in front of the camera first.)

### C3. A chunk's life: a state machine

A chunk now goes through several steps. Some run on another thread, and any
of them can become useless when the player walks away. Make the steps
**explicit states**, like a loading state in a web app (`idle → loading →
loaded`, `error`).

```mermaid
stateDiagram-v2
  [*] --> Generating: enters the data ring
  Generating --> Generated: data ready
  Generated --> Meshing: all 6 neighbors have data
  Meshing --> Ready: mesh and collision applied
  Ready --> Meshing: edited (dirty)
  Generated --> [*]: beyond the unload radius
  Ready --> [*]: beyond the unload radius
```

(A chunk can also leave while it's `Generating` or `Meshing`. The job can't
be stopped, so you mark the chunk as gone and throw the result away when it
arrives. See C7.)

**Why "all 6 neighbors have data"?** To cull a face on the border, you need
the block on the other side (C4). If you mesh before the neighbor exists,
you have to guess. Guess "air" and you draw faces that will need a second
mesh when the neighbor arrives, so twice the work. Guess "solid" and you get
holes. So use **two rings**:

```
 D D D D D D D       D = data only (generated, not meshed, no node)
 D M M M M M D       M = meshed (has a node, if not empty)
 D M M M M M D       P = the player's chunk column
 D M M P M M D
 D M M M M M D       mesh ring: radius R
 D M M M M M D       data ring: radius R + 1
 D D D D D D D
```

(Drawn as a square for readability; yours are circles.)

Vertically, outside the world range: treat **above the top as air** and
**below the bottom as solid**. Nobody ever sees the underside of the world,
so why draw it?

**Where the state lives.** Keep one small object per loaded chunk (for
example a `ChunkEntry`, a `RefCounted`): its position, its state, its
`ChunkData`, its node (or `null`), a dirty flag, the job in flight. The
World keeps a `Dictionary[Vector3i, ChunkEntry]`. The `Chunk` node becomes a
pure **view**: it receives a mesh and a collision shape, nothing else. Same
idea as separating the model from the view in a web app.

### C4. Culling across borders: the padded snapshot

With the Part 1 rule "outside the chunk is air", every chunk draws its 6
border walls, even deep underground. A full wall is 16 × 16 = 256 quads per
side, so with a thousand chunks that's a lot of invisible geometry.

It also answers a Part 2 question. Once borders are culled, editing a block
on a border *without* rebuilding the neighbor shows a **hole into the
void**: the neighbor didn't draw its face because your block was there, and
nobody tells it the block is gone.

**The mesher needs the neighbors' blocks.** Three ways to give them:

| Option | How | Problem |
|---|---|---|
| A. Ask the World | `world.get_block()` for every neighbor check | ≈ 25 000 dictionary lookups per chunk; the mesher is no longer pure; not thread-safe (the main thread changes the dictionary while you read it) |
| B. Pass the 6 neighbor `ChunkData` | the mesher picks the right one per lookup | a branch on every lookup; the main thread can **edit** them while a worker reads them |
| C. Copy into a **padded** 18 × 18 × 18 array | the chunk plus a 1-block shell from its neighbors | 5832 bytes to copy; then one array, no branches, and the copy belongs to the job |

Choose **C**. In the padded array, coordinates go from −1 to 16, so shift
them by 1:

```
padded_index = (x + 1) + (z + 1) × 18 + (y + 1) × 18 × 18
```

Same formula shape as your Part 1 index, with 18 instead of 16.

**Copy the edges and corners of the shell too.** Face culling only needs the
6 direct neighbors, but Part 4's ambient occlusion looks at **diagonal**
neighbors. If the snapshot already has them, Part 4 just works.

**Pitfall: packed arrays are shared on assignment.**
`var copy: PackedByteArray = chunk_data.blocks` does **not** copy. I checked
in Godot 4.7: writing through `copy` changes `chunk_data.blocks` too. When
you need a real copy, call `.duplicate()`. (The padded snapshot is a new
array anyway, so it's safe, but remember this for C7.)

**Edits on a border.** When `set_block()` changes a block at local x = 0, the
neighbor at −X must be rebuilt too. At x = 15, the one at +X. Same for y and
z.

| Local position edited | Chunks to rebuild |
|---|---|
| (5, 5, 5) | this one |
| (0, 5, 5) | this one, −X |
| (15, 5, 0) | this one, +X, −Z |
| (0, 0, 0) | this one, −X, −Y, −Z |

(In Part 4, ambient occlusion makes diagonal neighbors matter too: up to 7.)

**Numbers to check:** two full chunks side by side → 1536 − 256 =
**1280** quads each. A full chunk with full neighbors on all 6 sides →
**0** quads.

### C5. Noise: terrain as a function

What we want from `height(x, z)`:

| Property | Why |
|---|---|
| **Deterministic** | Same seed + position → same height. Any chunk can be generated alone, in any order, on any thread. Part 5 only saves edits. |
| **Continuous** | Neighbors differ by 0 or 1 block most of the time: walkable (your Part 1 `sin` lesson). |
| **Not repetitive** | `sin` waves repeat. Nature doesn't. |

`randf()` fails the first two. `sin()` fails the third.

**Gradient noise, the idea (in 1D).** Put a point every N blocks. At each
point, pick a random **slope**, taken from the seed and the point's
coordinates (a hash, so it's always the same, not `randf()`). Between two
points, blend the two slopes smoothly.

```
height
  ▲         ╱‾‾╲                        ╱‾╲
  │   ╱‾‾‾‾╱    ╲         ╱‾‾‾‾╲       ╱   ╲
  │──╱───────────╲───────╱──────╲─────╱─────╲──
  │               ╲_____╱        ╲___╱
  └──┼─────────┼─────────┼─────────┼─────────┼──► x
     a point every N blocks, each with its own random slope
```

You get smooth hills about N blocks apart that never repeat exactly. Perlin
noise (1983) and Simplex noise (2001) are versions of this idea. Godot's
`FastNoiseLite` implements both.

**`FastNoiseLite` settings**

| Property | Meaning | Start with |
|---|---|---|
| `seed` | Another seed → another world | any `int` |
| `noise_type` | The algorithm | Simplex Smooth (the default) |
| `frequency` | 1 ÷ feature size in blocks. `0.01` → hills about 100 blocks apart | 0.005–0.02 |
| `fractal_type` | How layers are combined | FBM (the default) |
| `fractal_octaves` | Number of layers | 4–5 |
| `fractal_lacunarity` | Each layer's frequency is multiplied by this | 2.0 |
| `fractal_gain` | Each layer's strength is multiplied by this | 0.5 |

**Octaves (FBM, "fractal Brownian motion").** One layer of noise gives
smooth, boring blobs. FBM adds smaller and weaker layers on top:

| Layer | Feature size | Strength | Gives |
|---|---|---|---|
| 1 | 100 m | 1.0 | hills and valleys |
| 2 | 50 m | 0.5 | slopes on the hills |
| 3 | 25 m | 0.25 | bumps |
| 4 | 12.5 m | 0.125 | roughness |

Like music: a bass line, a melody, then hi-hats on top. Each octave is one
more noise evaluation, so more octaves cost more.

**The range: measure it, don't assume it.** The docs say "about −1 to 1".
I sampled 100 000 points with 4 octaves and got **−0.81 to 0.75**. Your
height formula has to work with what actually comes out, so measure the
min and max once, in your lab (below).

**From noise to height.** `height = base_height + noise × amplitude`. With
base 40 and amplitude 20: noise 0.5 → 50, noise −0.8 → 24.

To shape it (wide plains, sharp peaks), remap first: `t = (noise + 1) ÷ 2`
gives 0 to 1, then `curve.sample(t)` with an exported `Curve` that you draw
in the Inspector. Flat in the middle and steep at the end = plains with
mountains.

**Per column, not per block.** The height doesn't depend on y. Compute the
256 heights of a chunk (16 × 16) once, then fill each column in a loop. I
measured: 256 noise calls take 0.03 ms, and filling 4096 blocks with direct
index writes takes 0.15 ms. Your `fill_for_testing()` takes 3 ms: about
**15 times slower**.

Why? In GDScript, **function calls** cost much more than the work inside
them. Looping over a chunk with your `foreach()` (one `Callable` call per
block) and doing nothing takes 1.2 ms. A plain loop over the
`PackedByteArray` takes 0.04 ms. Same 4096 blocks.

**Loop order.** Your index is `x + z × 16 + y × 256`, so x changes fastest in
memory. Make x the **innermost** loop: you then walk through memory in
order.

**Several noises, several seeds.** If the height noise and the biome noise
(C6) use the same seed, their patterns are related: say, mountains always in
the same biome. Use `seed`, `seed + 1`, `seed + 2`…

**See it before walking in it.** Build a **terrain lab**: a `@tool` scene
that draws `height(x, z)` for a 512 × 512 area into an `Image` (gray =
height, later a color per biome) and shows it with an `ImageTexture` in a
`TextureRect` or `Sprite2D`. Add an `@export_tool_button` to regenerate (you
already know it). Tuning noise by walking around takes minutes per try. With
a picture it takes seconds.

**Threads note.** The generator will run on worker threads (C7).
`get_noise_2d()` only reads the noise's settings, so several threads can
call it at the same time, as long as nobody **changes** the settings during
generation.

### C6. Biomes without cliffs

A biome is a set of parameters for a region of the world: the shape of the
terrain, the surface blocks, and later trees, resources for villagers to
gather (Part 9) and secrets (Part 13).

**Choosing the biome:** a second noise with a very low frequency, for
example 0.002, so regions are around 500 blocks wide. Call its value the
**biome value**. 500 m at 4.3 m/s is about 2 minutes of walking. Biome size
is a design decision: too small and the world is a patchwork, too big and
it's boring. Think of the "Balance" pillar in your DESIGN.md.

Start with **one** biome value and **three** biomes along it, for example:

```
biome value:   −1 ───────────── 0 ───────────── +1
               desert         plains         hills
```

With one value, biomes only touch their neighbors on that line: here, desert
never touches hills. (Minecraft uses two values, temperature and humidity,
to avoid that. Stretch goal.)

**The seam problem.** If each biome has its own height formula and you pick
one per column with a threshold, the height **jumps** at the border:

```
plains height 30 │ hills height 55
                 │█████████
                 │█████████   ← a 25-block wall, along the whole border
█████████████████│█████████
```

**Blend the heights.** Compute a weight that goes smoothly from 0 to 1
across a band around the threshold, and mix the two heights:

```
weight = smoothstep(−0.1, 0.1, biome_value)
height = lerp(plains_height, hills_height, weight)
```

Worked example (I checked the `smoothstep` values in Godot), with
plains_height = 30 and hills_height = 54:

| biome value | weight | height |
|---|---|---|
| −0.2 | 0 | 30 (plains) |
| 0.0 | 0.5 | 42 |
| 0.05 | 0.84 | ≈ 50 |
| 0.2 | 1 | 54 (hills) |

How many blocks wide is that band? It depends on the biome noise frequency:
look at it in your lab image.

The **surface block** can switch sharply (the biome with the bigger weight
wins). A clear line between sand and grass looks natural enough.

**Data-driven, like `BlockType`:** a `Biome` resource (`.tres`) with a name,
base height, height amplitude, surface block, the block under it and its
depth. New blocks: **sand** and **snow** (snow above a certain height in the
hills), with new layers in your texture array.

### C7. Threads

The **main thread** does input, physics, every `_process()`, and sends work
to the GPU. Your Mac has 10 cores (`OS.get_processor_count()`). The main
thread uses one.

**`WorkerThreadPool`** is a set of threads that Godot starts with the game.
You give it a `Callable` and one of the threads runs it. `add_task(callable,
high_priority)` returns a task id. A rule from the docs: **every task must
be waited for** with `wait_for_task_completion(id)` at some point, so its
resources are cleaned up. If the task is already finished, waiting returns
immediately.

**What can a worker touch?**

| Safe on a worker | Not safe |
|---|---|
| Objects **only this job** touches: its snapshot, its mesher, its result | Nodes in the scene tree: `add_child()`, `position`, `mesh = ...`, `queue_free()` |
| Shared data that **nobody writes** while jobs run: `BlockRegistry` after loading, noise settings, `Biome` resources | Data the main thread changes: the World's chunk dictionary, a `ChunkData` the player edits |
| Building packed arrays | Physics shapes and bodies (physics isn't thread-safe unless Project Settings → Physics → 3D → Run on Separate Thread is on) |
| Creating a new resource (like an `ArrayMesh`) and handing it to the main thread (docs, "Thread-safe APIs", Resources) | Changing a resource that's already in use |

And from the same docs page: for GDScript arrays and dictionaries, reading
and writing **elements** from several threads is OK, but anything that
changes the **size** (adding, removing, resizing) needs a `Mutex`.

**The job pattern.** It's like a JavaScript `Promise`:

1. **Main thread:** take a **snapshot** (a copy) of everything the job needs.
2. **Main thread:** create a job object (a `RefCounted`) with the inputs and
   an empty `result`, and `add_task()` its `run` method.
3. **Worker:** compute, and write the result **into the job object**. Touch
   nothing else.
4. **Main thread, every frame:** for each job in flight, if
   `is_task_completed(id)`, call `wait_for_task_completion(id)` (instant),
   then read the result and apply it.

```mermaid
sequenceDiagram
  participant Main as Main thread
  participant Pool as WorkerThreadPool
  participant Worker as A worker
  Main->>Main: snapshot (padded copy)
  Main->>Pool: add_task(job.run)
  Pool->>Worker: run the job
  Worker->>Worker: build arrays, write job.result
  Main->>Pool: is_task_completed(id)? (each frame)
  Pool-->>Main: true
  Main->>Pool: wait_for_task_completion(id)
  Main->>Main: create mesh, shape, node (within budget)
```

No `Mutex` needed: before completion, only the worker touches the job; after
it, only the main thread does. `wait_for_task_completion()` is also what
guarantees you see everything the worker wrote.

Two other patterns you should know:
- **A shared result queue with a `Mutex`:** workers append results under the
  lock, and the main thread takes the whole queue under the lock (swap it
  with an empty array, then unlock; hold a lock as briefly as possible).
  This is the classic one.
- **`apply_result.call_deferred(result)` from the worker:** the easiest, but
  every result arriving in a frame gets applied in that frame, with no
  budget.

**Keep the queue on your side.** Jobs in the pool can't be cancelled or
reordered. If you add 1000 jobs and the player turns around, the workers
still go through the old ones first. Keep your own sorted list of wanted
work, and keep only a **few jobs in flight** (for example 2 per worker).
Each frame, top up from the front of your list. Browsers do the same: a few
connections per server, the rest waits in the page's own queue.

**A budget on the main thread.** Applying a result (create the
`ArrayMesh`, the collision shape and the node) must happen on the main
thread. I measured `add_surface_from_arrays()` at about 0.06 ms and
`ConcavePolygonShape3D.set_faces()` at about 0.02 ms (headless). That's
small, but adding nodes and the physics engine's first use of a new shape
cost more. Measure it in your game. Then apply results until about **2 ms**
have passed this frame (`Time.get_ticks_usec()`), and keep the rest for the
next frame.

**Collision.** Your mesh isn't indexed (6 vertices per quad), so the
**vertex array already is** the list of collision triangles. Give it to
`set_faces()` on the main thread. You don't need `create_trimesh_shape()`.

**Stale results.** The classic threading bug:

```
frame 10  main:    snapshot chunk A, start a mesh job      (A is dirty → clean?)
frame 11  player:  breaks a block in A                     (A becomes dirty)
frame 12  worker:  done, but the mesh still has the block
```

If you clear the dirty flag **when the result arrives** (frame 12), the edit
from frame 11 is lost forever: the block is gone from the data but still
drawn and still solid. Rule: **clear "dirty" when you take the snapshot**.
An edit during the job sets it again, so another job follows. The old
result can be applied for a frame or thrown away (compare version numbers:
increment a `version` on every edit, store it in the job). Either is fine,
as long as a newer job follows.

Web analogy: search-as-you-type. Responses for old queries can arrive after
newer ones, and you ignore them (a request id, or `AbortController`).

**Unloaded while running.** A job finishes for a chunk that's no longer in
the dictionary, or that has a **new** entry (the player left and came back).
Drop the result. Compare the entry *object*, not only the position.

**Edits must feel instant.** A player edit gets a `high_priority` job. The
**data** changes immediately (the raycast reads the data), and the mesh
follows 1 to 3 frames later, which you won't see. Collision a frame or two
late is fine too.

**Shutting down.** When the game quits, jobs may still be running and using
your objects. In the World's `_exit_tree()`, wait for every task in flight.
Otherwise you get errors when quitting, or worse.

**Debugging threads.** Breakpoints in worker code are unreliable and prints
from several threads get mixed up. Two tricks:

1. **A `use_threads` switch** (an export). When it's off, call `job.run()`
   directly on the main thread: same code, no threads. If a bug disappears
   with threads off, it's a timing problem (a race). If it stays, it's
   ordinary logic.
2. **Make races likely.** Temporarily add `OS.delay_msec(300)` at the end of
   the mesh job. Now the window for "edit during a job" is 300 ms instead of
   a fraction of a millisecond. Then test: edits, walking away, coming back,
   quitting.

**Don't expect a linear speedup.** I ran 8 identical GDScript tasks of
28 ms each on your Mac (headless). They took 146 ms in total, not 28. Some
reasons: your chip has fast "performance" cores and slower "efficiency"
cores, and the editor runs a debug build. Here threads are mostly about
keeping the **main thread free**, not about raw speed. Measure your own
numbers in 3.5.

### C8. The player and the edge of the world

**Problem 1, spawning.** When the game starts, nothing is loaded. The player
falls, respawns at the spawn point, falls again…

**Problem 2, outrunning the loader.** Fly faster than chunks load, reach a
place with no collision yet, and fall through the world.

**Solutions**
- **Spawn height from the generator, not from chunks.**
  `get_surface_height(0, 0)` is a pure function (C5). Put the player at that
  height + 1 before any chunk exists. Use the **same function** as the fill,
  so there's one source of truth.
- **Freeze** the player (no movement, no gravity) until the chunk it's in
  and the one below are `Ready` (they have collision). Minecraft does the
  same ("Loading terrain…").
- Sorting by distance already loads the player's chunk first.
- Raycast and edits in unloaded chunks: `get_block()` returns air (nothing
  to target) and `set_block()` refuses. You already have that.

### C9. Empty chunks: doing nothing, fast

With 6 layers, a column of hilly terrain has 1 or 2 chunks that contain the
surface. The others are all air (above) or all stone (below).

- **All air.** The mesh is empty. Your mesher still spends **4 ms** looping
  over an empty chunk, then `add_surface_from_arrays()` fails with
  "Condition `array_len == 0`". Godot can't create a surface with zero
  vertices. So an empty chunk gets no mesh, no collision, no node.
- **Buried.** All stone, with all 6 neighbors all stone: 0 quads after
  border culling, but 13 ms of looping to find that out.
- **Cheap trick:** keep a count of air blocks in `ChunkData` (count it when
  generating, update it in `set_block()`).
  - Air count = 4096 → empty, skip the mesh job.
  - Air count = 0 for the chunk **and** its 6 neighbors → buried, skip.

  (This treats "air" as "not opaque". When glass arrives, count non-opaque
  blocks instead.)

---

## Steps

### 3.0 Fix Part 2, and measure frames

**Task**
1. Fix bugs 1 to 8 from "Before you start". Do 9 to 13 when you touch those
   files.
2. Add **worst frame time in the last second** to the overlay, in ms with one
   decimal, from `_process(delta)`.
3. Write down whether you feel a bump when crossing a chunk border.
	-> I do not feel a bump when crossing a chunk border

**Checkpoint**
- No warnings, no errors when the game starts.
- At x = −0.3 the overlay shows block −1, chunk −1, world position −0.30.
- In a 2-high tunnel, you can't place a block above your head.
- Standing still, the worst frame time is close to your normal frame time
  (≈ 6 ms).

### 3.1 Measure first

**Task**
1. In an `EditorScript`, time each stage for one terrain chunk, averaged over
   20 runs: fill, mesh, collision. Use your current code.
2. Temporarily make the World 8 × 8 chunks and time the whole startup.
3. Write the numbers in a table (in a comment, a Markdown file, a
   notebook). You'll fill in an "after" column at the end of this part.

**Checkpoint:** your numbers are close to the table in C1.

**Question:** which stage would you speed up first? Hint: the biggest one
isn't always the answer. Which work can move to a worker, and which can't?

### 3.2 The terrain generator

**Task**
1. Write `TerrainGenerator` (`world/terrain_generator.gd`, a `RefCounted`
   with a `class_name`). It's created with a seed and owns a
   `FastNoiseLite`. Two methods:
   `get_surface_height(block_x, block_z) -> int` and
   `generate(chunk_position) -> ChunkData`.
2. Fill **per column**, x in the innermost loop (C5). Stone, then 3 blocks of
   dirt, then grass on top.
3. Keep an **air count** in `ChunkData`, correct after every `set_block()`
   (C9).
4. Take `fill_for_testing()` out of the game's path. The test shapes go to
   the chunk lab.
5. Build the **terrain lab** (C5): a 512 × 512 heightmap image, a regenerate
   button, and it prints the min and max noise values it saw.

**Checkpoint**
- Same seed → same `hash(chunk_data.blocks)` for the same chunk position, on
  two different runs. Another seed → a different hash.
- `generate()` takes **under 0.5 ms** per chunk (it was 3 ms).
- The lab image looks like terrain: smooth shapes, no grid, no repetition.

**Questions**
- What frequency gives hills about 64 blocks apart?
- Why must `generate()` never call `randf()`? What would break in Part 5 if
  it did?
- In your lab image, which way is −Z (Godot's "forward")? Image y grows
  downward. Pick a convention and write it in the lab, or you'll get
  confused comparing the image with the game.

### 3.3 Chunks that see their neighbors

**Task**
1. Write a function that builds the **padded snapshot** (C4): an 18³
   `PackedByteArray` from a chunk and its neighbors, edges and corners
   included. A neighbor that doesn't exist: air above the top of the world,
   stone below the bottom, air otherwise (for now).
2. The mesher reads **only** the padded array.
3. A border edit marks the neighbors dirty (C4 table).
4. An empty result → no surface, no mesh, no collision, and no error.
5. Test it in an `EditorScript`, without nodes:

| Setup | Expected quads for the middle chunk |
|---|---|
| One full chunk, no neighbors | 1536 |
| Full chunk, full chunk at +X | 1280 |
| Full chunk, full chunks on all 6 sides | 0 |
| One block at local (15, 5, 5); the +X neighbor has one block at local (0, 5, 5) | 5 |
| All air | 0, and no error |

**Checkpoint:** in the game (still the 4 × 4 world), the total number of
quads drops. Break a block on a chunk border and look from both sides: no
hole into the void. The chunk lab still shows 6 / 10 / 1536 / 12 288.

**Question:** total quads before and after? What percentage were border
walls nobody could see?

### 3.4 The chunk manager, single-threaded

Threads come next. First get the **logic** right without them: a state
machine bug is much easier to find when everything happens in order.

**Task**
1. `ChunkEntry` and its states (C3). The World keeps a
   `Dictionary[Vector3i, ChunkEntry]`.
2. When the player's chunk **column** changes: rebuild the sorted list of
   wanted work (data ring R + 1, mesh ring R, 6 layers), and unload entries
   beyond R + 2 (C2).
3. Each frame, do at most N pieces of work, on the main thread: generate one
   chunk, or mesh one chunk whose 6 neighbors all have data.
4. Remove the fixed 4 × 4 world. Export `load_radius` and start small (4).
5. Skip empty and buried chunks (C9).

**Checkpoint**
- Fly in a straight line for two minutes. The number of entries stays
  **stable** instead of growing.
- The world fills in nearest first.
- You see the hitches in your "worst frame" readout. That's expected, and
  3.5 fixes it. Write down the number.
- Fly back: the chunks come back **identical** (determinism), but your edits
  are gone. Part 5 fixes that.

**Questions**
- Stand exactly on a chunk border and step back and forth. Count load and
  unload events with an unload radius of R and of R + 2.
- How many of your entries have a node? (Put it in the overlay.)

### 3.5 Threads

Read C7 again before starting.

**Task**
1. Job objects for **generating** and **meshing**: inputs (the snapshot),
   `run()`, `result`.
2. A maximum number of jobs in flight. Top up each frame from your sorted
   list.
3. Poll, wait, and apply the results within a ~2 ms budget per frame.
4. Handle stale results (versions) and chunks unloaded during a job.
5. Player edits get `high_priority` jobs.
6. The World's `_exit_tree()` waits for every job in flight.
7. A `use_threads` switch.

**Checkpoint**
- With `load_radius` 8, fly straight for a minute. The worst frame stays
  below **about twice your normal frame time** (≈ 12 ms at 165 Hz). Compare
  with `use_threads` off.
- With an artificial 300 ms delay in the mesh job:
  - break a block while its chunk is meshing: it still disappears (a bit
    later);
  - fly away and back quickly: no errors, no chunk drawn twice;
  - quit while chunks are loading: no errors.
- The Debugger has no errors.

**Debugging**
- **A chunk drawn twice, flickering:** two results applied for the same
  chunk, or the old node wasn't freed.
- **A hole you filled comes back:** an old result was applied *after* a newer
  one. Compare versions.
- **Errors or a crash when quitting:** `_exit_tree()` doesn't wait for all
  jobs.
- **Nothing loads:** check that your jobs actually run (errors from workers
  still appear in the Debugger) and that you call `wait_for_task_completion()`
  once per completed task.

**Questions**
- Why is it safe to read the job's result without a `Mutex` after
  `wait_for_task_completion()`?
- What could go wrong if the mesh job read the neighbors' `ChunkData`
  directly instead of a snapshot? Describe one sequence of events.
- How many workers does the pool use on your machine (Project Settings →
  Threading → Worker Pool → Max Threads, −1 = automatic)? What do your
  measurements say about speedup?

### 3.6 The player and the edge

**Task**
1. Spawn at `get_surface_height(0, 0) + 1` (C8).
2. Freeze the player until the chunk it's in and the one below are `Ready`.
   Show "Loading…" somewhere.
3. Same freeze when the player outruns the loading.

**Checkpoint:** at startup, you never fall. With `load_radius` 2, fly toward
unloaded land: you stop at the edge, then continue when it loads. You never
fall through the world.

**Question:** freezing in mid-air during a jump at the edge: acceptable? What
else could you do?

### 3.7 Biomes

**Task**
1. A `Biome` resource and three `.tres` biomes (for example desert, plains,
   hills).
2. A biome noise (`seed + 1`), heights blended with `smoothstep` (C6). The
   biome with the bigger weight picks the surface blocks.
3. New blocks: sand and snow (textures in your array, `BlockType` `.tres`).
4. The lab image: a color per biome, shaded by height.

**Checkpoint:** no walls at biome borders (walk across one). The lab image
shows regions hundreds of blocks wide. The biome under the player is in the
overlay.

**Questions**
- With one biome value, which biomes can never touch? Is that a problem for
  your game? How would a second value (humidity) change it?
- `generate()` now costs more (two noises, more work per column). Measure
  again: still under 0.5 ms?

### 3.8 Debug tools, part 3

**Task**
1. Overlay: the seed, the biome, the number of entries in each state, jobs
   in flight, results waiting, entries with a node, worst frame time.
2. `Performance.add_custom_monitor()` for "chunks loaded" and "jobs in
   flight". They show up as graphs in Debugger → Monitors.
3. A key (a new action, `toggle_chunk_borders`) that draws the borders of the
   player's chunk column with lines, like your block outline but 16 times
   bigger.

**Checkpoint:** while flying, the "chunks loaded" graph stays flat, and the
"jobs in flight" graph jumps each time you cross a chunk border, then drops
back to zero.

---

## Make it feel good

- **Hide the edge.** Turn on depth fog in your `WorldEnvironment`
  (`Environment.fog_mode` set to Depth, `fog_depth_begin`, `fog_depth_end`),
  ending a little before `load_radius × 16`. Chunks popping in at the
  horizon become "mist". Set the fog end **from code**, from the load
  radius, so changing one updates the other. Part 4 does sky and fog
  properly.
- **Spawn somewhere nice.** Search a few positions near the origin for a
  spot in the plains, not on a peak, using only `get_surface_height()` and
  the biome. No chunk needed.
- Take your Part 3 screenshot from a hilltop.

---

## Stretch goals

- **Look direction first:** weight the sort with the dot product between the
  camera's forward direction and the direction to the chunk.
- **Node pooling:** reuse `Chunk` nodes instead of freeing and creating
  them. Measure first: is it worth it?
- **Seed from text:** `"my world".hash()`.
- **Trees:** per chunk, with a `RandomNumberGenerator` seeded from a hash of
  (seed, chunk position), so it's deterministic. The hard part: a tree near
  the border needs blocks in the **neighbor** chunk. Think about how. Part 13
  comes back to it with structures.
- **Bedrock:** an unbreakable layer at y = 0 (add `is_breakable` to
  `BlockType`).
- **Softer biome borders:** mix sand and grass blocks near the border, using
  a hash of the position.
- **Two biome values** (temperature and humidity) and a lookup table.

---

## Done when…

- [ ] Part 2 bugs fixed: overlay coordinates with negatives, no block inside
      your head, timers, accelerations × delta, capture click, camera tilt,
      no errors at startup, no warnings
- [ ] Worst frame time shown in the overlay
- [ ] Terrain from a seed: same seed → same world, tested with a hash
- [ ] Generation per column, under 0.5 ms per chunk
- [ ] Border faces culled, border edits update neighbors, the test table
      passes
- [ ] Empty and buried chunks have no node and cost no meshing
- [ ] Chunks load and unload around you, nearest first, with hysteresis
- [ ] Generation and meshing run on worker threads; an edit during a job is
      never lost; quitting is clean
- [ ] The player never falls through unloaded ground
- [ ] Three biomes with smooth borders
- [ ] Written down: each stage's time before and after, worst frame time with
      and without threads
- [ ] Everything committed

**Next:** Part 4, Making it look good (1). When you're done (or stuck),
write `next part`, `hint for 3.x` or `review 3.x` in the Ziva chat.

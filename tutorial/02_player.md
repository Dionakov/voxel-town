# Part 2: First-Person Player, Dig and Build

**Act I: The world**. Previous: Part 1, One chunk of blocks. Next: Part 3, An
endless world.

---

## Goal

By the end of this part you'll **walk around a small world in first person**,
jump up one-block steps, look at a block and see it **outlined**, **break** it
with the left mouse button and **place** a block of your choice with the right
one. The world is a small grid of chunks (4 × 4 of them, 64 × 64 m), so you
already work with **world coordinates** that cross chunk borders and go
negative.

**Why this matters for the game:** this is the first time it's a *game*.
Pillar 1, "your hands first", starts here: everything villagers will do in
Part 9 (dig, carry, build), you do by hand first. The movement must feel good,
because you'll spend hundreds of hours walking in it while testing every later
part.

**What you'll learn**
- `CharacterBody3D` vs `RigidBody3D`: who owns the motion
- Designing movement from *feel* (jump height, time) and deriving the numbers
- Collider shapes for voxel worlds, and ghost collisions
- First-person mouse look: yaw, pitch, and why they live in different places
- Physics ticks vs rendered frames, and **physics interpolation**
- World, chunk and local coordinates, and the **negative number trap**
- The **voxel raycast** (DDA), the main algorithm of this part
- Editing data and rebuilding meshes with a **dirty flag**

**Time:** probably 4–6 evenings.

---

## Before you start: notes on your Part 1

I read your code. It's good work: the data/mesher/node split is exactly right,
`_static_init()` to precompute the face corners is a nice touch, and using the
`BlockType.Face` enum as the key for both directions and texture layers keeps
things in one place. A few things to fix first, because Part 2 builds on them:

1. **Your "Faces" counter counts triangles, not faces.**
   `mesh.get_faces()` returns 3 positions per *triangle*. So "Faces: 4036"
   means 4036 triangles = **2018 quads**, and "Vertices: 12108" is triangle
   corners, not mesh vertices. The checkpoints in this guide (6 / 10 / 1536 /
   12 288) are in quads. Count quads inside the mesher (you add 6 vertices per
   quad) and return or expose that number.
2. **Your build times are in milliseconds, as integers.** "Collision: 2 ms"
   means anything from 2.000 to 2.999. Use `Time.get_ticks_usec()` and show
   `ms` with one or two decimals. You'll need the precision in this part.
3. **`chunk_data` is a local variable in `_rebuild()`.** It disappears after
   the mesh is built. To dig, the chunk must **keep** its data.
4. **The test terrain is too steep to walk.** `sin(x)` with whole-number `x`
   jumps between −3 and +3 from one block to the next, which gives pillars
   (your screenshot). Scale the input (`sin(x * 0.3)`) so neighbors differ by
   0 or 1 block most of the time.
5. **Six warnings** in the Debugger tab (unused parameter, narrowing
   conversion, integer division, shadowed variables). Fix them now; warnings
   you ignore hide the ones that matter.
6. **Small ones:** your "FULL" shape is actually the terrain, so you never
   checked the 1536 number for a full chunk; there's no wireframe key yet; and
   `BlockRegistry` silently overwrites a block if two `.tres` files have the
   same `id`. An `assert()` in the loader catches that.

None of this is a problem in itself. It's just easier to fix before there's a
player on top of it.

---

## Concepts

### C1. RigidBody3D vs CharacterBody3D: who owns the motion?

Your ball is a `RigidBody3D`. You never set its position. You push it with
forces and impulses, and **the physics engine** decides where it goes:
gravity, bounces, friction, rolling.

A player in a voxel game needs the opposite. When you release W, you want to
stop *now*, not roll on. When you walk off a step, you don't want to tip over.
You want **exact control**, and the physics engine should only make sure you
don't go through walls.

That's `CharacterBody3D`. Each physics tick:

1. **You** compute `velocity` (a `Vector3`, in m/s) from input, gravity and
   your own rules.
2. You call `move_and_slide()`. It moves the body by `velocity × delta`. If it
   hits something, it **slides** along the surface instead of stopping, and
   updates `velocity` (hitting a wall removes the part going into the wall).
3. Afterwards you can ask: `is_on_floor()`, `is_on_wall()`, `is_on_ceiling()`.

A web analogy: a `RigidBody3D` is like an **uncontrolled input**: the engine
owns the state and you nudge it. A `CharacterBody3D` is a **controlled
input**: you own the state (`velocity`) and set it every frame; the engine
only enforces the rules (no walking through walls).

**Pitfall:** `velocity` is in **m/s**. Don't multiply it by `delta` yourself
before `move_and_slide()`; it already does. But **changes** to velocity (gravity,
acceleration) *are* per second, so those you do multiply by `delta`:

```
velocity.y -= gravity × delta     ✓   (gravity is in m/s per second)
velocity    = direction × speed   ✓   (a speed, not a change)
```

### C2. Designing movement from feel

Beginners pick `jump_velocity = 4.5` and `gravity = 9.8` and fiddle until it
"kind of works". A better way: decide what the player should **experience**,
then compute the numbers.

**What you want** (close to Minecraft, which players know):

| Feel | Value |
|---|---|
| Jump onto a 1-block step, not a 2-block one | jump height ≈ **1.25 m** |
| A jump feels snappy, not floaty | time to the top ≈ **0.3 s** |
| Walking speed | ≈ **4.3 m/s** |

**The two formulas** (from basic physics, for a jump straight up with constant
gravity):

```
jump_speed     = √(2 × gravity × jump_height)
time_to_apex   = jump_speed ÷ gravity
```

**Worked example with Earth gravity**, 9.8 m/s², height 1.25 m:

```
jump_speed   = √(2 × 9.8 × 1.25) = √24.5 ≈ 4.95 m/s
time_to_apex = 4.95 ÷ 9.8        ≈ 0.51 s       ← floaty, like the Moon
```

**Same height, gravity 30 m/s²:**

```
jump_speed   = √(2 × 30 × 1.25) = √75 ≈ 8.66 m/s
time_to_apex = 8.66 ÷ 30        ≈ 0.29 s        ← snappy
```

Games almost always use gravity **2–3× stronger** than Earth's. Real gravity
feels slow on a screen because you don't feel your stomach drop.

So: export `jump_height` and `gravity` (the things you *think* in), and
**compute** the jump speed from them. When you tweak the gravity, the jump
height stays right.

**Acceleration instead of instant speed**

Setting `velocity.x = input × speed` works but feels robotic. A tiny bit of
acceleration feels much better:

```
horizontal_velocity = horizontal_velocity.move_toward(target_velocity, acceleration × delta)
```

With `acceleration = 40 m/s²` and `speed = 4.3 m/s`, you reach full speed in
4.3 ÷ 40 ≈ **0.1 s**. Barely noticeable, but it removes the "on/off" feel.

Use **two** accelerations: a high one on the ground, a low one in the air
("air control"). That gives jumps some commitment while still letting the
player correct a bit.

**Pitfall:** `move_toward()` on the full `velocity` would also slow down your
falling. Only apply it to the horizontal part (`x` and `z`); `y` belongs to
gravity and jumping.

### C3. The player's collider: box, not capsule

The default choice for a character is a `CapsuleShape3D`. In a voxel world, a
**box** is usually better.

```
   capsule on a block edge            box on a block edge

        ( )                              ┌──┐
        │ │                              │  │
        ╰─╯  ← round bottom              └──┘
     ████     slides off the edge       ████    stands on the edge
```

- A capsule's round bottom rolls off block edges. Standing at the edge of a
  cliff, you slowly slide off. A box stands still.
- The world is made of boxes, so a box collider behaves predictably: "can I
  fit in this gap?" is simple arithmetic.

**Size.** Minecraft's player is **0.6 m wide, 1.8 m tall**, eyes at **1.62 m**.

- **0.6 wide** fits through a 1-block-wide gap with 0.2 m on each side.
  A 1.0-wide box would get stuck in every 1-wide tunnel.
- **1.8 tall** fits through a 2-block-high gap, but not a 1-high one.
  You can't walk under a 1-high overhang, which is what players expect.

**Where's the origin?** Put the body's origin at the **feet** (move the
collision shape up by half its height). Then `global_position.y` is "the
height you're standing at", which is much easier to reason about than the
middle of the body.

**Ghost collisions.** Your chunk collision is a mesh of triangles. A flat
floor is many triangles side by side. When a box slides across it, the
physics engine sometimes thinks it hit the **edge between two triangles**,
and the player gets a tiny bump or stops for a frame, on a perfectly flat
floor. These are "ghost collisions".

Jolt (your physics engine) has a fix called *enhanced internal edge removal*,
already on by default for `move_and_slide()` (Project Settings → Physics →
Jolt Physics 3D → Motion Queries). But it only works for edges **inside one
body**. Each chunk is its own `StaticBody3D`, so **crossing a chunk border**
can still bump you. Watch for it in Step 2.8. Part 15 looks at better
collision for voxels.

### C4. Mouse look: yaw and pitch

First-person looking is two angles:

- **Yaw**: turning left/right, a rotation around the **Y axis** (up).
- **Pitch**: looking up/down, a rotation around the camera's **X axis**
  (its right).

You already did this for your third-person camera:
`rotation = Vector3(pitch, yaw, 0)`.

**Why the order matters.** Turn 90° right, then look up. Or look up, then
turn 90° right. With Euler angles in the wrong order you'd get a tilted head
(roll). Godot's default Euler order for `rotation` is **YXZ**: yaw is applied
first, then pitch is applied around the *already turned* X axis. That's
exactly first-person look, which is why `Vector3(pitch, yaw, 0)` just works.

Many tutorials put yaw on the body and pitch on a child "Head" node. That
works too, and it's the same YXZ order, split over two nodes. In this part
you'll do something slightly different (see C5), so keep the two angles as
**plain variables** you own.

**Clamp the pitch** to about ±89°, not ±90°. At exactly 90° the camera looks
straight up, its "forward" is parallel to "up", and anything that needs a
horizontal forward direction (your movement code) gets a zero-length vector.

**Mouse sensitivity** is in **radians per pixel**. `0.003` rad/px means
moving the mouse 500 px turns you 1.5 rad ≈ 86°. Use `screen_relative`, like
your third-person camera, so window scaling doesn't change the sensitivity.

**Moving relative to where you look.** WASD should move you along the
**ground** in the direction you face, ignoring pitch. Build the forward and
right directions from the **yaw only**:

```
forward = (−sin(yaw), 0, −cos(yaw))       yaw = 0 → (0, 0, −1), Godot's forward
right   = ( cos(yaw), 0, −sin(yaw))       yaw = 0 → (1, 0,  0)
```

(Or rotate `Vector3.FORWARD` around `Vector3.UP` by `yaw`. Same result.)
Check: with `yaw = 90°` (turned left), forward should be `(−1, 0, 0)`, west.

### C5. Ticks and frames: physics interpolation

Your game renders at **165 FPS** (your monitor). Physics runs at a fixed
**60 ticks per second**. So between two physics ticks, about 2.75 frames are
drawn, and the body only moves on ticks:

```
time  ──┼───────────────┼───────────────┼──────►
physics tick 1        tick 2          tick 3        (60 per second)
frames   ▲    ▲    ▲     ▲    ▲    ▲    ▲    ▲      (165 per second)
          3 frames see    2 frames see
          the same spot   the same spot
```

Some frames show the player in the same place as the previous frame, some
show a jump forward. For a first-person camera, that's the whole screen
stuttering while you walk. It's subtle, but you'll *feel* it, and on other
monitors (144 Hz, 75 Hz) the pattern is different each time.

**The fix: physics interpolation.** Turn on **Project Settings → Physics →
Common → Physics Interpolation**. Godot then draws each node *between* its
last two physics positions, according to how far the current frame is
between the two ticks. The movement looks perfectly smooth, at the cost of
being drawn up to one tick (16 ms) "late".

**But the camera is special.** Mouse look must react **every frame**, not on
ticks, or aiming feels laggy. So the recommended setup (from the Godot docs,
"Advanced physics interpolation") is:

1. The camera is **not** a child that inherits the player's transform. Make
   it `top_level = true` (or put it elsewhere in the tree), and set its
   `physics_interpolation_mode` to **Off**.
2. In `_process()` (every frame), set its **position** from the player's
   **interpolated** position (`get_global_transform_interpolated()`) plus the
   eye height.
3. Set its **rotation** directly from your yaw and pitch variables, which
   you update in `_unhandled_input()` as the mouse moves.

The player body itself doesn't need to rotate at all: the box collider
looks the same in every direction, and movement only needs the yaw value.

**Rule of thumb from now on:** game logic (moving, digging, placing) runs in
`_physics_process()`, using normal `global_position`. Only the camera uses
the interpolated transform.

**Pitfall:** when you **teleport** the player (respawn), call
`reset_physics_interpolation()` on it, or it will be drawn sliding from the
old position to the new one.

### C6. Three kinds of coordinates

From now on there are three kinds of positions. Mixing them up is the number
one source of voxel bugs, so give them **distinct names** in your code.

| Name | Type | Meaning | Example |
|---|---|---|---|
| **world position** | `Vector3` | Any point in meters | `(-0.3, 12.7, 5.5)` |
| **block position** (world) | `Vector3i` | Which block a point is in, in the whole world | `(-1, 12, 5)` |
| **chunk position** | `Vector3i` | Which chunk, counted in chunks | `(-1, 0, 0)` |
| **local position** | `Vector3i` | Which block inside its chunk, 0 to 15 | `(15, 12, 5)` |

**World position → block position:** take the **floor** of each axis. The
block at `(x, y, z)` fills `x` to `x + 1` (Part 1 convention), so
`x = 5.5` is in block 5 and `x = −0.3` is in block **−1**.

**The negative number trap.** Most "round to an integer" operations
**truncate toward zero**, which is wrong for negative numbers:

| Operation | `5.5` | `−0.3` | Correct? |
|---|---|---|---|
| `int(x)` | 5 | **0** | ✗ |
| `Vector3i(some_vector3)` | 5 | **0** | ✗ (it truncates too) |
| `floori(x)`, `Vector3.floor()` | 5 | **−1** | ✓ |

**Block position → chunk position + local position:** the same trap, with
integers. For block `x = −1`:

```
−1 / 16        = 0       ✗  GDScript integer division truncates toward zero
floori(−1 / 16.0) = −1   ✓  chunk −1
−1 % 16        = −1      ✗  remainder keeps the sign
posmod(−1, 16) = 15      ✓  local 15
```

Check: chunk −1 covers blocks −16 to −1, so block −1 is its **last** block,
local 15. ✓

Because 16 = 2⁴, C-family voxel engines often use bit tricks instead:
`x >> 4` (floor division by 16) and `x & 15` (positive remainder). In
GDScript, `x & 15` works, but the parser **rejects `>>` on negative
constants** ("Only positive operands are supported"), so stick to `floori()`
and `posmod()`: clear, and correct. Put each conversion in **one function**,
like the index formula in Part 1.

**Where the conversion lives.** The player shouldn't know chunks exist. It
asks a **World** for `get_block(block_position)` and `set_block(...)`. The
World converts to chunk + local and forwards to the right `ChunkData`. In
Part 3, the World starts loading and unloading chunks, and the player code
won't change at all.

### C7. Finding the block you're looking at: the voxel raycast

When you click, you need: **which block** is under the crosshair, and **which
face** of it you're looking at (to place a new block against that face).

**Option A: a physics raycast.** Cast a ray against the collision shapes and
get a hit point and a normal. It works, but:

| | Physics raycast | Voxel raycast (DDA) |
|---|---|---|
| Reads | Collision shapes | **The block data** (the truth) |
| After an edit | Wrong until collision is rebuilt | Right immediately |
| Hit point on a face boundary | Must nudge it by ±0.5 × normal, then floor | Gives the block directly |
| Non-solid blocks (tall grass, water, Part 4+) | Invisible to it | Can select them by rule |
| Villagers, without nodes (Part 8) | Need a physics space | Just need data |

The data is the truth (Part 1, C1), so we read the data.

**Option B: walk through the grid.** Start at the eye, and visit **every
block the ray passes through, in order**, until one is solid or you've gone
too far. This is the **DDA** (Digital Differential Analyzer) algorithm, as
described by Amanatides & Woo (1987). It's what Minecraft-like games use.

**The naive version, and why it's wrong:** "step along the ray every 0.1 m
and check the block". It's slow (50 checks for 5 m), and it can **skip** a
block whose corner the ray only clips for 0.05 m. DDA never skips a block
and does exactly one step per block crossed.

**The idea.** The ray crosses grid lines. Between two crossings it's inside
one block. So the question at each step is: **which grid line do I cross
next, an X line, a Y line or a Z line?** Whichever is **closest along the
ray** wins, and you move one block in that direction.

**The values you keep, per axis** (shown for X; Y and Z are the same):

| Name | Meaning |
|---|---|
| `step_x` | `+1` or `−1`: which way the ray goes in X |
| `distance_per_block_x` | How far along the ray you travel to cross **one full block** in X: `abs(1 / direction.x)` |
| `distance_to_next_x` | How far along the ray the **next** X grid line is, from the start |

Each step: pick the axis with the smallest `distance_to_next_*`, move
`block_position` by `step` on that axis, then add that axis's
`distance_per_block` to its `distance_to_next`.

**Worked example, in 2D** (X right, Y up; Z works the same way).

Start at `(2.25, 1.5)`, which is in block `(2, 1)`. Direction `(0.8, 0.6)`
(already length 1).

```
step_x = +1                       step_y = +1
distance_per_block_x = 1 / 0.8    distance_per_block_y = 1 / 0.6
                     = 1.25                            ≈ 1.667

next X line is x = 3:             next Y line is y = 2:
distance_to_next_x = (3 − 2.25) / 0.8     distance_to_next_y = (2 − 1.5) / 0.6
                   = 0.9375                                  ≈ 0.833
```

| Step | Smallest | Move | New block | Entered through | Update |
|---|---|---|---|---|---|
| start | | | (2, 1) | | next_x 0.9375, next_y 0.833 |
| 1 | Y 0.833 | y + 1 | (2, 2) | bottom face, normal (0, −1) | next_y = 0.833 + 1.667 = 2.5 |
| 2 | X 0.9375 | x + 1 | (3, 2) | west face, normal (−1, 0) | next_x = 0.9375 + 1.25 = 2.1875 |
| 3 | X 2.1875 | x + 1 | (4, 2) | west face | next_x = 3.4375 |
| 4 | Y 2.5 | y + 1 | (4, 3) | bottom face | next_y ≈ 4.167 |

Check step 1 with the ray formula `point = start + direction × distance`:
at distance 0.833, the point is `(2.25 + 0.8 × 0.833, 1.5 + 0.6 × 0.833)`
= `(2.917, 2.0)`. Exactly on the line `y = 2`, still in column `x = 2`. ✓
Do the same check for step 2 (distance 0.9375): you should land exactly on
`x = 3`.

Draw this one on squared paper: the grid, the start point, the ray, and the
four crossings. Seeing the ray alternate between X and Y crossings makes the
algorithm obvious.

**The face you hit** comes for free: it's the face you **entered
through**, so its normal is **minus the step** on the axis you just
moved. In step 2, you moved `x + 1`, so you entered through the west face,
normal `(−1, 0, 0)`.

**Placing a block** then goes at `hit_block + normal`: the empty block in
front of the face you're looking at.

**When to stop:** when the block is solid (a hit), or when the smallest
`distance_to_next_*` is beyond your **reach** (about 5 m), which means no
hit.

**Edge cases to handle**

- **A direction component of 0** (looking exactly along an axis):
  `1 / 0`. That axis is never crossed, so its distances should be
  **infinite** (`INF`). Set them explicitly instead of trusting division
  by zero.
- **Negative direction:** the next line is the block's **own** lower edge
  (`block_x`), not `block_x + 1`. So for `step_x = −1`:
  `distance_to_next_x = (start.x − block_x) / −direction.x`.
- **The start block is solid** (your head is inside a block, possible after
  placing a block or a bug). Decide what to return: probably "hit at
  distance 0, no face".

**Make it a pure function.** Like the mesher, the raycast shouldn't know
about nodes. Give it the start, the direction, the max distance, and a way
to ask "is this block solid?". A `Callable` works great for that: the
World passes `func(block_position): return is_solid(block_position)`, and a
test can pass a fake world with one block in it.

### C8. Editing: change the data, mark dirty, rebuild once

Breaking a block is, as Part 1 promised: set its data to air, rebuild the
mesh. But **when** to rebuild?

If you rebuild **immediately** inside `set_block()`, then any code that
changes 10 blocks (an explosion, a villager building a wall, Part 9) builds
the same mesh 10 times. Instead:

1. `set_block()` changes the data and **marks the chunk dirty**
   (`needs_rebuild = true`).
2. Once per frame, each dirty chunk rebuilds **once** and clears the flag.

Web analogy: it's how React batches state updates. Ten `setState()` calls in
one event handler, one re-render.

**Which chunks?** For now, only the chunk that contains the block. With the
Part 1 rule "outside the chunk is air", chunk borders always have their faces
drawn, so breaking a block at a border never shows a hole in the neighbor.
(That's also why your chunks draw hidden faces at every border. Part 3 fixes
that, and then a border edit must also rebuild the neighbor.)

**How long does it take?** Your Part 1 numbers: about **11 ms** for the
terrain mesh, **2 ms** for the collision. At 165 FPS, a frame lasts
**6 ms**. So every edit costs 2 or 3 dropped frames: a small hitch. At 60
FPS (16.7 ms per frame) it would barely fit. That's acceptable for this
part; measure it in Step 2.7 and write it down. Part 3 (threads) and Part 15
(faster meshing) make it smooth.

### C9. Showing what you're aiming at

Players need to know **exactly** which block they'll break. Minecraft draws
a thin black outline around it.

**Build it like your chunk mesh**, with `Mesh.PRIMITIVE_LINES` instead of
triangles: each **pair** of vertices is one line. A cube has 12 edges, so 24
vertices. Use an unshaded black material.

**Z-fighting.** If the outline is exactly the size of the block, its lines
lie exactly on the block's faces. The depth buffer stores depth with limited
precision, so for each pixel it's a coin flip which one is "in front", and
the line flickers in and out. The fix: make the outline **a tiny bit
bigger**, e.g. from `−0.002` to `1.002`. Then it's always clearly in front.

---

## Steps

### 2.0 Tidy up and reorganise

**Task**
1. Fix the six points from "Before you start" (at least 1 to 5).
2. Keep your current test scene as a **chunk lab**: rename it (for example
   `debug/chunk_lab.tscn`), with its test shapes and its key to cycle them.
   You'll come back to it in Part 15.
3. Create the real game scene, `main.tscn`, and set it as the main scene.
4. Change `Chunk` so it **owns** a `ChunkData` (a member, not a local
   variable) and has a way to rebuild the mesh and collision **from its
   current data**, separate from filling it with a test shape.
5. Turn on **Physics Interpolation** (C5).

**Checkpoint:** no warnings. The lab shows **6 / 10 / 1536 / 12 288** quads
for the four shapes, and times with decimals.

**Question:** your mesher builds 6 vertices per face (no index array). An
indexed mesh would use 4. How many vertices would that save for your
terrain? Is it worth it now? (Write the number down, Part 15 will ask.)

### 2.1 Input first

The overview warned you: in your previous project, keyboard input never
reached the running game. Check input **before** writing the player.

**Task**
1. Add input actions: `break_block` (left mouse), `place_block` (right
   mouse), `hotbar_1` to `hotbar_4` (keys 1 to 4), `toggle_debug` (F3). You
   already have WASD, jump and `debug_rebuild_chunk`.
2. Print each action when it's pressed, in a temporary script. Run the game
   and press everything.

**Checkpoint:** every action prints, both with the game window **and** with
the embedded Game tab focused.

### 2.2 The World

**Task**
1. Write `World` (`world/world.gd`, extends `Node3D`). It creates a **4 × 1 ×
   4 grid of chunks**, at chunk positions `x` and `z` from **−2 to 1**, so
   the world origin is in the middle and half the world has negative
   coordinates. Keep the chunks in a `Dictionary[Vector3i, Chunk]` keyed by
   chunk position.
2. Each `Chunk` node is placed at `chunk_position × 16`.
3. Make the test terrain **continuous** across chunks: the fill function
   needs the chunk's position, so it can compute the terrain height from
   **world** block coordinates, not local ones.
4. Write the conversions from C6, each in **one** static function:
   world position → block position, block position → chunk position, block
   position → local position.
5. Write `World.get_block(block_position)` and
   `World.set_block(block_position, block_id)`. Outside the loaded chunks,
   `get_block()` returns air.

**Checkpoint:** 16 chunks, the terrain flows across borders with no seams in
the shape. A test (an `EditorScript`, like your `test_script.gd`) confirms:

| Block position | Chunk position | Local position |
|---|---|---|
| `(0, 5, 0)` | `(0, 0, 0)` | `(0, 5, 0)` |
| `(15, 5, 16)` | `(0, 0, 1)` | `(15, 5, 0)` |
| `(−1, 5, −1)` | `(−1, 0, −1)` | `(15, 5, 15)` |
| `(−16, 5, −17)` | `(−1, 0, −2)` | `(0, 5, 15)` |

And world position `(−0.3, 4.9, 0.0)` → block `(−1, 4, 0)`.

**Questions**
- Why is the chunk dictionary keyed by **chunk** position and not by the
  chunk's world position in meters?
- The mesher still only sees its own `ChunkData`, so every chunk draws all
  its border faces. What will have to change in Part 3 so faces at chunk
  borders are culled?

### 2.3 The player body

**Task**
1. Create `player/player.tscn`: a `CharacterBody3D` with a
   `CollisionShape3D` using a **box** of 0.6 × 1.8 × 0.6, moved up so the
   body's origin is at the **feet** (C3).
2. In `_physics_process()`: gravity, WASD movement relative to a `yaw`
   variable (fixed at 0 for now), jumping only when `is_on_floor()`, then
   `move_and_slide()`.
3. Export `walk_speed`, `jump_height`, `gravity`, `ground_acceleration`,
   `air_acceleration`. **Compute** the jump speed from height and gravity
   (C2).
4. Spawn the player above the terrain at the world origin. Keep the
   third-person camera for now (target the player) so you can see the box.
5. If the player falls below `y = −20`, put it back at the spawn point.

**Checkpoint:**
- You can walk, and you stop quickly when you release the keys.
- You can jump onto a **1-block** step, but not a **2-block** one.
- You don't slide off block edges.
- You fit through a 1-wide, 2-high tunnel (dig one by hand in the data, or
  carve one in the terrain function).

**Questions**
- Print `velocity` right after `move_and_slide()` while walking into a wall.
  What happened to the part of your velocity that went into the wall?
- What happens if you jump while under a 2-high ceiling? Look at
  `is_on_ceiling()`. Should the upward speed be reset when you bump your
  head?

### 2.4 First-person camera

**Task**
1. Store `yaw` and `pitch` on the player (C4). Update them from
   `InputEventMouseMotion.screen_relative` in `_unhandled_input()`; clamp
   the pitch to ±89°.
2. Mouse capture: capture on click, release on Escape (like your
   third-person camera). **The click that captures the mouse must not also
   break a block**: mark that event as handled.
3. Add a `Camera3D` with `top_level = true` and physics interpolation
   **off**. In `_process()`, place it at the player's **interpolated**
   position plus the eye height (1.62 m), and set its rotation from yaw and
   pitch (C5).
4. Remove the third-person camera from `main.tscn`.

**Checkpoint:**
- Looking around is instant and smooth.
- Walking while looking at a block edge: the edge doesn't jitter.
  Compare by turning physics interpolation off and on again; you should see
  the difference at 165 FPS.
- WASD moves along the ground in the direction you look, even when looking
  straight down.

**Questions**
- With pitch at exactly 90°, what would `forward` be if you computed it from
  the camera's basis instead of from the yaw? Why does that break movement?
- Why is it fine for the raycast (next step) to start at
  `global_position + eye height` (the physics position) and not at the
  camera's interpolated position? How far apart can the two be, at most, when
  walking at 4.3 m/s?

### 2.5 The voxel raycast

The main algorithm of this part. Read C7 again before starting.

**Task**
1. Write `world/voxel_raycast.gd`: a static function that takes a start
   (`Vector3`), a direction (`Vector3`, length 1), a max distance and a
   `Callable` that answers "is this block position solid?". It returns
   `null` (nothing hit) or a small result object (a `RefCounted` class) with
   the **block position**, the **face normal** (`Vector3i`) and the
   **distance**.
2. Handle the edge cases from C7: zero direction components, negative
   directions, starting inside a solid block.
3. Test it **without the game**, in an `EditorScript`, with a fake world
   (a `Callable` that says only one block is solid). Reproduce the worked
   example from C7, extended to 3D with `direction.z = 0`.

**Checkpoint:** your test passes for at least these cases:

| Start | Direction | Solid block | Expected block | Expected normal |
|---|---|---|---|---|
| `(2.25, 1.5, 0.5)` | `(0.8, 0.6, 0)` | `(4, 2, 0)` | `(4, 2, 0)` | `(−1, 0, 0)` |
| `(2.25, 1.5, 0.5)` | `(0.8, 0.6, 0)` | `(4, 3, 0)` | `(4, 3, 0)` | `(0, −1, 0)` |
| `(0.5, 5.5, 0.5)` | `(0, −1, 0)` | `(0, 2, 0)` | `(0, 2, 0)` | `(0, 1, 0)` |
| `(−0.5, 0.5, 0.5)` | `(−1, 0, 0)` | `(−3, 0, 0)` | `(−3, 0, 0)` | `(1, 0, 0)` |
| `(0.5, 0.5, 0.5)` | `(1, 0, 0)` | `(9, 0, 0)` | `null` (max distance 5) | |

**Debugging**
- **Infinite loop:** a `distance_to_next_*` never grows, usually a zero
  `distance_per_block`, or a 0 direction that wasn't turned into `INF`.
- **Off by one block for negative directions:** see the "negative
  direction" edge case in C7.
- **Right block, wrong normal:** you're using the normal of the *next*
  step, not the one you just took.

**Questions**
- Why does DDA visit at most about `max_distance × 3` blocks, however the
  ray is oriented? (Hint: how many grid lines can a 5 m ray cross on each
  axis?)
- Should the raycast stop at blocks that are **solid** or **opaque**? Think
  of glass (opaque false, solid true) and tall grass (later: neither, but
  you still want to break it).

### 2.6 Outline the targeted block

**Task**
1. In `_physics_process()`, cast your voxel ray from the eye, along the
   camera's forward direction, with a reach of 5 m. Keep the result.
2. Build the outline mesh once (C9): `PRIMITIVE_LINES`, 24 vertices,
   slightly bigger than a block. Put it in a `MeshInstance3D` with
   `top_level = true` and an unshaded black material.
3. Each frame, show it at the hit block (hidden when nothing is hit).

**Checkpoint:** the outline follows your crosshair block by block, never
flickers, and disappears when you look at the sky or further than 5 m.

### 2.7 Break blocks

**Task**
1. On `break_block`, set the targeted block to air through the World.
2. Implement the dirty flag (C8): `set_block()` marks the chunk, and each
   chunk rebuilds at most once per frame.
3. Show the **last rebuild time** in the debug overlay.

**Checkpoint:** blocks disappear, the hole has correct faces inside it, and
you can fall into a pit you dug. Write down: rebuild time for one edit, and
whether you can see the hitch.

**Questions**
- Break a block at a chunk border and look at it from the neighbor chunk's
  side. Why is there no hole? What would you see if chunk borders were
  culled (Part 3) and you **didn't** rebuild the neighbor?
- Your `_physics_process()` runs at 60 Hz and your chunk rebuild happens
  in... which callback? Does it matter which one?

### 2.8 Place blocks

**Task**
1. On `place_block`, set `hit_block + normal` to the **selected** block
   type.
2. Keys 1 to 4 select the block type (stone, dirt, grass, and a fourth one
   if you made one). Show the selected one in the overlay for now; a real
   hotbar comes in Part 6.
3. **Don't place a block inside the player.** Build an `AABB` for the
   player (from the feet position and the box size) and one for the block,
   and refuse if they intersect.
4. Don't place outside the loaded world.

**Checkpoint:**
- You can build a staircase and climb it.
- Placing a block where you stand does nothing. Placing one right next to
  your feet works.
- Walk across a **chunk border** on flat ground. Do you feel a bump (C3)?
  Write down what you see; don't fix it yet.

**Questions**
- Read the docs for `AABB.intersects()`. Is a block **touching** the player
  (you stand on top of it) counted as intersecting? Should it be?
- What should happen when you place a block **above** your head while
  jumping?

### 2.9 Debug overlay, part 2

**Task**
1. Add to the overlay: player world position, block position, chunk
   position, the targeted block (position, type name, face normal), the
   selected block type, the last chunk rebuild time.
2. Toggle the overlay with F3.
3. Replace `1 / delta` with `Engine.get_frames_per_second()` (smoother, and
   no warning).

**Checkpoint:** walking across a chunk border, the chunk position changes
exactly when the block position goes from 15 to 16, or from 0 to −1.

---

## Make it feel good

- **Crosshair.** A small `+` in the center of the screen (a centered
  `Control`). Without it, first-person aiming is guesswork.
- **Coyote time.** Let the player jump for **0.1 s** after walking off an
  edge. Players press jump a bit late all the time and feel cheated when it
  doesn't work. A timer that resets while `is_on_floor()` is enough.
- **Jump buffering.** If jump is pressed **0.1 s before** landing, jump on
  landing. Same idea, the other way around.
- **Hold to repeat.** Holding the mouse button breaks or places a block every
  0.25 s, not every frame (try every frame once, to see why).
- Take your Part 2 screenshot, from inside the world this time.

---

## Stretch goals

- **Fly mode** (debug): a key toggles flying with no gravity and no
  collision. You'll use it constantly from Part 3 on, to look at the world
  from above.
- **Sprint:** hold Shift for 1.3× speed, and widen the camera's `fov` by a
  few degrees while sprinting, with a smooth transition. A small change that
  makes speed *feel* fast.
- **Sneak:** hold Ctrl to walk slowly, and **refuse to walk off edges**
  while sneaking (test the position you're about to move to: is there still
  a solid block under some part of your box?). Very useful for building.
- **Hold to break:** blocks take time to break (add a `hardness` to
  `BlockType`), with a progress shown on the outline. Part 6 will bring
  tools that speed it up.
- **Break particles:** a short burst of small cubes in the broken block's
  color (`CPUParticles3D`, one-shot).
- **Raycast benchmark:** time 10 000 random rays and write down the average.
  Villagers will cast rays too (Part 8).

---

## Done when…

- [ ] Part 1 leftovers fixed: quad counts, µs timings, no warnings
- [ ] Physics interpolation is on and the camera is handled manually
- [ ] A 4 × 4 world of chunks, continuous terrain, half of it at negative
      coordinates
- [ ] Coordinate conversions exist in one place each and pass the test
      table, including negatives
- [ ] A `CharacterBody3D` player with a box collider walks, jumps 1 block
      (not 2), and respawns after falling
- [ ] Movement values are designed (jump height, gravity), not guessed
- [ ] The voxel raycast is a pure function and passes the test table
- [ ] An outline shows the targeted block, without flicker
- [ ] You can break and place blocks; never inside yourself
- [ ] Chunks rebuild once per frame at most, with a dirty flag
- [ ] You've written down: rebuild time per edit, and whether chunk borders
      bump you
- [ ] Everything is committed

**Next:** Part 3, An endless world. When you're done (or stuck), write
`next part`, `hint for 2.x` or `review 2.x` in the Ziva chat.

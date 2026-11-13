# Part 1: One Chunk of Blocks

**Act I: The world**. Previous: none. Next: Part 2, First-person player.

---

## Goal

By the end of this part you'll have a **16 × 16 × 16 chunk of textured blocks**
drawn as **a single mesh** that you built in code, with **collision** so a ball
can roll on it, and a small **debug overlay** that tells you how much geometry
you're drawing and how long it took to build.

**Why this matters for the game:** everything else stands on this. The player
digs and builds in it (Part 2), the endless world is made of these chunks
(Part 3), villagers walk on it (Part 8), and secrets hide in it (Part 13). A
chunk that's correct, fast and easy to change will save you weeks later.

**What you'll learn**
- Separating **data** (which block is where) from **presentation** (the mesh)
- Storing a 3D grid in a flat array
- Building a mesh vertex by vertex: corners, triangles, winding order,
  normals, UVs
- **Face culling**: only drawing faces that can be seen
- **Texture arrays** and a small block shader
- Collision from a generated mesh
- Measuring instead of guessing

**Time:** probably 3–5 evenings.

---

## Concepts

Read all of this before Step 1.1. Come back to it while you work.

### C1. What a voxel world really is

A voxel game keeps two separate things:

1. **The data:** a big 3D grid of numbers. Each number says which block is
   in that cell: `0` = air, `1` = stone, `2` = dirt…
2. **The mesh:** triangles built *from* the data so the GPU can draw it.

The data is the **truth**. The mesh is just a picture of it, rebuilt whenever
the data changes.

You know this pattern from web development: the data is the **state**, the
mesh is the **rendered DOM**. You never edit the DOM directly. You change the
state and re-render. Same here: to break a block, you set its cell to `0` and
rebuild the chunk's mesh.

This separation matters a lot later:
- **Threads (Part 3)** will generate data and build meshes in the background.
  Plain data is safe to use from another thread; nodes in the scene tree are
  not.
- **Saving (Part 5)** saves data, never meshes.
- **Villagers (Part 8)** find paths by reading the data. They never look at
  triangles.

### C2. Storing a chunk: one flat array

A chunk is 16 × 16 × 16 = **4096 cells**. You could store that as nested
arrays (`blocks[x][y][z]`) or a `Dictionary` keyed by `Vector3i`. Both work,
and both are slow and wasteful in GDScript: every inner array or dictionary
entry is a separate object.

Instead, use **one flat array** of 4096 numbers, and a formula that turns a
3D position into a position in that array:

```
index = x + z × 16 + y × 16 × 16
```

Think of it like a book: `x` is the letter in a line, `z` is the line on a
page (16 letters per line), `y` is the page (256 letters per page).

**Worked example:** the block at `(x=3, y=2, z=5)`:

```
index = 3 + 5 × 16 + 2 × 256
      = 3 + 80 + 512
      = 595
```

And back, from 595 to `(x, y, z)`:

```
y = 595 ÷ 256 = 2        (integer division, remainder 83)
z =  83 ÷ 16  = 5        (remainder 3)
x =   3
```

**Which array type?** `PackedByteArray` stores each value in **1 byte**
(0–255), so a chunk is just **4 KB**, and it's fast to copy and save. 256 block
types is plenty for now. A world of 512 × 128 × 512 blocks is 8192 chunks, or
about **32 MB**, which is fine.

**Pitfall:** the order (`x` first, then `z`, then `y`) is a choice. Any order
works, but **use the same order everywhere**. Put the formula in **one**
function and never write it by hand anywhere else.

**Outside the chunk:** asking for `x = 16` or `x = -1` is outside the array.
For now, decide that anything outside the chunk is **air**. Part 3 changes
that rule, when chunks get neighbors.

### C3. Why one mesh for the whole chunk

The obvious approach is one `MeshInstance3D` with a `BoxMesh` per block. For
one chunk that's up to 4096 nodes. The problem isn't the triangle count; it's
the **draw calls**. Each separate mesh is a separate request from the CPU to
the GPU, and each request has a fixed cost. A few thousand per frame is
already a lot. A world of hundreds of chunks would be hundreds of thousands.

Instead, build **one mesh per chunk** that contains all the visible faces.
That's **one draw call** per chunk, whatever is inside it. This is what every
voxel game does.

### C4. Anatomy of a block face

A block is a cube with **6 faces**. Each face is a square ("quad"), and the
GPU only draws triangles, so each quad is **2 triangles**.

**The six directions**

| Face | Normal | Neighbor to check |
|---|---|---|
| Top | `(0, 1, 0)` | `y + 1` |
| Bottom | `(0, -1, 0)` | `y - 1` |
| East | `(1, 0, 0)` | `x + 1` |
| West | `(-1, 0, 0)` | `x - 1` |
| South | `(0, 0, 1)` | `z + 1` |
| North | `(0, 0, -1)` | `z - 1` |

Put this in a table in your code (an array of directions), not in six copies
of the same code.

**Corners and triangles**

```
   d ─────── c
   │       ╱ │       triangle 1: a, b, c
   │     ╱   │       triangle 2: a, c, d
   │   ╱     │
   │ ╱       │
   a ─────── b
```

With an **index array**, you add the 4 corners once and then list 6 indices
(`a b c a c d`) that say which corners make each triangle. Without indices,
you'd add 6 vertices per face, repeating `a` and `c`.

**Winding order: which side is the front**

To save work, the GPU skips triangles seen from behind ("back-face culling").
It decides front and back from the **order** of the corners on screen:
**Godot treats corners going clockwise, as seen by the camera, as the front.**

So for each face, list the corners so they go **clockwise when you look at the
face from outside the block**.

Worked example, the **top face** of the block at the origin. Its corners are at
`y = 1`. Seen from above (looking down, with X to the right and −Z towards the
top of the screen):

```
          −Z (north)
   (0,1,0) ─────── (1,1,0)
      a               b
      │               │
      d               c
   (0,1,1) ─────── (1,1,1)
          +Z (south)
```

Going `a → b → c → d` is clockwise as seen from above. So
`a = (0,1,0), b = (1,1,0), c = (1,1,1), d = (0,1,1)` works.

**A check you can do with numbers:** for a front face in Godot,
`(b - a).cross(c - a)` points **into** the block, the opposite of the face's
normal. For the top face: `(1,0,0).cross(1,0,1) = (0,-1,0)`, which points down
into the block. ✓ Use this to check the other five faces.

**Normals: one per corner, flat per face**

Each corner also gets a normal for lighting. A cube's faces are flat, so all 4
corners of a face get the face's normal (from the table above).

That's why a cube needs **24 vertices, not 8**. Each geometric corner of the
cube touches 3 faces, and each of those faces needs a different normal (and
different UVs). A vertex is not just a position; it's a position **plus** all
its attributes. Different attributes mean a different vertex.

**UVs: which part of the texture goes where**

Each corner also gets a UV: `(0, 0)` to `(1, 1)` across the texture.
**In Godot, UV `(0, 0)` is the top-left of the image and V goes down.** (You
met this in the terrain tutorial, Part 8.) So on a side face, the corners at
the **top** of the block should get **V = 0**, or your grass-side texture will
be upside down.

### C5. Face culling: only draw what can be seen

A face between two solid blocks is hidden on both sides. Drawing it is pure
waste. The rule:

> Add a face only if the neighbor in that direction is **air** (or, later,
> any block you can see through, like glass or leaves).

The difference is huge:

| Shape | Faces without culling | Faces with culling |
|---|---|---|
| 1 block alone | 6 | 6 |
| 2 blocks side by side | 12 | 10 |
| Full 16×16×16 chunk | 4096 × 6 = 24 576 | 6 × 16 × 16 = **1536** |
| 3D checkerboard (every other block) | 2048 × 6 = 12 288 | 12 288 |

Culling cuts the solid chunk by **94%**. The checkerboard is the **worst
case**: no two solid blocks touch, so nothing can be hidden. Keep it as a test
to measure your slowest build.

These numbers are your **checkpoints**: if your counter says 1536 for a full
chunk, your culling works.

### C6. Textures: atlas vs. texture array

You need different textures per block type, and sometimes per face (grass has
a green top, a grass-dirt side and a dirt bottom).

**Option A, a texture atlas:** one big image with all block textures side by
side, and UVs that point at the right square.
- Simple, but at a distance mipmapping blends neighboring squares, and you
  get colored lines at block edges ("bleeding"). Fixing it needs padding
  around each square.

**Option B, a texture array (`Texture2DArray`):** a stack of same-size images
("layers"). In the shader, you pick a layer by number:
`texture(block_textures, vec3(uv, layer))`.
- No bleeding, each layer has its own mipmaps, and the UVs are always 0–1.
- This is what we'll use.

How to create one: draw each texture as 16 × 16 pixels, then put them **in a
vertical strip** in a single PNG (16 pixels wide, 16 × N tall). In the
**Import** dock, change **Import As** to **Texture2DArray** and set the number
of vertical slices to N. (You can also build one in code with
`create_from_images()`, but importing is simpler.)

**Passing the layer to the shader:** each vertex needs one extra number, the
layer. A mesh has spare per-vertex slots for this. Look at `ARRAY_TEX_UV2`
(read in the shader as `UV2`) or the `CUSTOM0` slot. Every corner of a face
gets the same layer.

**Pixel art filtering:** by default, textures are smoothed when magnified,
which turns 16 × 16 pixel art into blur. For crisp pixels, the shader's
sampler needs a **nearest** filter. You still want mipmaps for distant blocks
(otherwise distant terrain shimmers), so look for the filter hint that is
nearest **and** uses mipmaps.

### C7. Collision from the mesh

Physics doesn't see meshes. You need a collision shape. For now, the easiest
way: ask the mesh for a matching shape with `Mesh.create_trimesh_shape()`. It
returns a `ConcavePolygonShape3D` made of the same triangles. Put it in a
`CollisionShape3D` under a `StaticBody3D`.

That's fine for a first version. It has a cost: rebuilding it whenever a block
changes takes time, and concave shapes can only be used by static bodies.
Part 15 looks at cheaper options. For now: make it work, then measure.

### C8. How the code fits together

```
BlockType (Resource, .tres)      one file per block: name, solid?, texture layers
      │
BlockRegistry                    loads all BlockTypes, looks them up by id
      │
ChunkData (RefCounted)           the 4096 block ids + get/set by (x, y, z)
      │                          plain data: no nodes, safe for threads later
ChunkMesher                      ChunkData ──► ArrayMesh
      │                          pure function: data in, mesh out
Chunk (Node3D)                   MeshInstance3D + StaticBody3D in the scene;
                                 asks the mesher for a mesh, shows it
```

Each box does **one thing**. In particular, `ChunkData` and `ChunkMesher` know
nothing about the scene tree. That keeps them testable, and ready for
threads in Part 3.

---

## Steps

### 1.1 Create the project

**Task**
1. Create a **new Godot project** for the game (Forward+). Keep it separate
   from your shader test project.
2. Put it under version control (git) from day one. Make a commit at the end
   of every step; it's your undo button.
3. Create the folders from the overview's **Project layout**.
4. Check **Project Settings → Physics → 3D → Physics Engine**. Jolt is the
   recommended choice.
5. Write the game's **design pillars** (from the overview) in your own words in
   a `DESIGN.md` at the project root. Three or four lines each. You'll come
   back to it whenever you have to choose between two ideas.

**Checkpoint:** an empty project, committed, with your folders and design
notes.

**Note:** in your test project, keyboard input never reached the running
game. Only install editor addons you actually need here, and test input early
in Part 2.

### 1.2 Block types

**Task**
1. Write a `BlockType` script extending `Resource`, with exported properties
   for: an `id`, a display name, whether it's **solid** (blocks movement),
   whether it's **opaque** (hides faces behind it), and the texture **layer**
   to use for the top, the sides and the bottom.
2. Create `.tres` files for **air** (id 0), **stone**, **dirt** and **grass**.
3. Write a `BlockRegistry` that loads them and returns a `BlockType` from an
   id. Decide: autoload singleton, or a static class? Write down why.

**Checkpoint:** from a test script, you can ask the registry for id 3 and get
"grass", with its three texture layers.

**Questions**
- Why separate **solid** and **opaque**? Think of glass, leaves and water.
- Should ids be typed by hand in each `.tres`, or assigned by the registry
  when it loads? What can go wrong in each case? (Hint: think of save files
  in Part 5.)

### 1.3 Chunk data and a test terrain

**Task**
1. Write `ChunkData` (extends `RefCounted`): a `PackedByteArray` of 4096
   bytes, a function that turns `(x, y, z)` into an index (the only place the
   formula appears), `get_block()` and `set_block()`.
2. `get_block()` returns air for anything outside the chunk (C2).
3. Write a small function that fills a chunk with a test terrain: stone at the
   bottom, a few layers of dirt, grass on top, with some height variation.
   A `sin`/`cos` of `x` and `z` is enough for now; real noise comes in Part 3.
4. Also write fill functions for the test shapes in C5: one block, two blocks
   side by side, a full chunk, a checkerboard.

**Checkpoint:** with `print()`, the block at a few positions you choose has the
id you expect. Converting an index to `(x, y, z)` and back gives the same
index for **all** 4096 cells (write a loop that checks this).

**Questions**
- What should `set_block()` do with a position outside the chunk?
- How would you write the index formula using bit shifts instead of
  multiplications? (16 = 2⁴.) Is it worth it? Measure later.

### 1.4 One face, then one cube

**Task**
1. Write `ChunkMesher` with one function that takes a `ChunkData` and returns
   an `ArrayMesh`. Build the mesh with `PackedVector3Array`s for positions and
   normals, a `PackedVector2Array` for UVs, and a `PackedInt32Array` for
   indices, then `ArrayMesh.add_surface_from_arrays()`. (`SurfaceTool` also
   works, but the arrays are faster and you'll see exactly what's going on.)
2. Start with **only the top face** of a single block. Show it with a
   `Chunk` node (a `MeshInstance3D`) in a test scene with a camera and a
   `DirectionalLight3D`.
3. Add the other five faces, using the direction table from C4.

**Checkpoint:** one cube, lit, all six faces visible as you move the camera
around it. Your counters say **6 faces, 24 vertices, 36 indices**.

**Debugging**
- **A face is missing:** its winding is reversed, so you see its back, which
  is culled. Temporarily add `render_mode cull_disabled;` to a test shader. If
  the face appears, it's the winding. Fix the corner order with the cross
  product check from C4.
- **A face is too dark or too bright:** its normal is wrong, or not length 1.
- **Corners are in the wrong place:** remember the block fills `(x, y, z)` to
  `(x + 1, y + 1, z + 1)`.

**Questions**
- Why does the cube need 24 vertices and not 8? (C4.)
- What happens to the lighting if you give each corner the average of its
  three face normals instead?

### 1.5 The whole chunk

**Task**
1. Loop over all 4096 cells. For each solid block, add all 6 faces at its
   position. No culling yet.
2. Count faces as you go.
3. Measure how long the build takes: `Time.get_ticks_usec()` before and after.
   **Write the number down.**

**Checkpoint:** your test terrain appears. The full chunk gives **24 576
faces**. Note the build time for the full chunk and for the checkerboard.

**Question:** before you add culling, predict how many faces your test
terrain should have after culling. Then check in the next step.

### 1.6 Face culling

**Task:** add a face only if the neighbor in that direction is not opaque (C5).
Use `get_block()` for the neighbor, so chunk edges count as air.

**Checkpoint:** the counters match the table in C5: **6** for one block,
**10** for two side by side, **1536** for the full chunk, **12 288** for the
checkerboard. Visually, nothing changes.

**Questions**
- How much faster is the build now, for the full chunk? Why does culling save
  time even though it adds a neighbor check per face?
- Fly the camera *inside* the full chunk. What do you see, and why?

### 1.7 Block textures

**Task**
1. Draw (or find) 16 × 16 textures: stone, dirt, grass top, grass side.
   Kenney's CC0 packs are a good start if you'd rather not draw.
2. Combine them in a vertical strip and import it as a `Texture2DArray` (C6).
3. Write `shaders/block.gdshader`: a `sampler2DArray` uniform, with the hints
   for color data, nearest filtering with mipmaps, and no repeat. Sample it
   with the face's UV and layer, and output `ALBEDO`.
4. In the mesher, give each face's corners the right layer from its
   `BlockType` (top, side or bottom), using a spare vertex slot.

**Checkpoint:** grass blocks have a green top, a grass-dirt side the **right
way up**, and a dirt bottom. Pixels are crisp up close; distant blocks don't
shimmer.

**Debugging**
- **Everything shows layer 0:** output the layer as a color
  (`ALBEDO = vec3(layer / 4.0)`), the same debugging approach as the terrain
  tutorial.
- **Side textures upside down:** see the UV note in C4.
- **Blurry pixels:** check the filter hint.
- **The import fails, or layers look shifted:** every layer must be the same
  size; check the slice count.

**Question:** how could the side of a grass block show grass on top and dirt
below **in only one layer**, versus combining two layers in the shader? Which
is more flexible for later (snow-covered grass, for example)?

### 1.8 Collision

**Task**
1. Under your `Chunk`, add a `StaticBody3D` with a `CollisionShape3D`.
   Give it the shape from `create_trimesh_shape()` (C7).
2. Drop a `RigidBody3D` ball (you've made one before) on the terrain.
3. Measure how long creating the shape takes.

**Checkpoint:** the ball lands on the blocks and rolls down steps. With
**Debug → Visible Collision Shapes**, the collision matches the visible blocks
exactly.

**Question:** when a single block changes in Part 2, what will you have to
rebuild? How long will it take, using your measurements?

### 1.9 Debug overlay

You'll use this tool for the rest of the project.

**Task**
1. Add a `CanvasLayer` with a `Label` showing: FPS, face count, vertex count,
   mesh build time, collision build time.
2. Add a key to rebuild the chunk with each test shape (one block, full,
   checkerboard, terrain), so you can compare numbers quickly.
3. Add a key to toggle wireframe. Look up `Viewport.debug_draw`; wireframe
   also needs `RenderingServer.set_debug_generate_wireframes()` to be called
   early.

**Checkpoint:** you can switch shapes and views with keys and read all the
numbers on screen.

---

## Make it feel good

Even a test scene should look like the game you want to make.

- Pick a **small, consistent palette** for your four textures. Colors that
  belong together matter more than detail.
- Add a `WorldEnvironment` with a sky and a soft ambient light, and tilt the
  `DirectionalLight3D` so the three visible sides of a block get three
  different brightnesses. That alone makes blocks readable.
- Take a screenshot. Keep one per part: by Part 16, you'll be glad to see how
  far you came.

---

## Stretch goals

- **Color variation:** tint each block very slightly differently based on its
  position (a small hash of `x, y, z`, passed as a vertex color), so large
  flat areas look less repetitive.
- **Random rotation:** rotate the UVs of grass tops by 0°, 90°, 180° or 270°
  per block, chosen from its position, to hide tiling.
- **Editor preview:** make the chunk build in the editor with `@tool`. Read
  about the risks of tool scripts first (they run inside the editor).
- **Benchmark:** build the checkerboard 100 times and record the average. Keep
  this number for Part 15.

---

## Done when…

- [ ] Blocks are defined in `.tres` files, looked up through a registry
- [ ] `ChunkData` stores 4096 blocks in a `PackedByteArray`; the index formula
      exists in exactly one place
- [ ] The chunk is one mesh, built from arrays, with correct winding, normals
      and UVs
- [ ] Face counts match: 6 / 10 / 1536 / 12 288
- [ ] Textures come from a `Texture2DArray`, crisp, right way up
- [ ] A ball can roll on the chunk
- [ ] The debug overlay shows FPS, faces, vertices and build times, and you've
      written down your numbers
- [ ] Everything is committed

**Next:** Part 2, First-person player, dig and build. When you're done (or
stuck), write `next part`, `hint for 1.x` or `review 1.x` in the Ziva chat.

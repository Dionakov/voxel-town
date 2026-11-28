# Part 4: Making It Look Good (1)

**Act I: The world**. Previous: Part 3, An endless world. Next: Part 5,
Saving and loading.

---

## Goal

By the end of this part the world has **soft corners**: every inside edge,
every block at the foot of a wall, every cave mouth gets a gentle shadow
baked into the mesh. A **day goes by**: the sun rises, crosses the sky and
sets, shadows turn, the sky changes color, the night falls (dark, but never
pitch black), and the moon comes up. The **fog** takes its color from the sky,
so the edge of the world melts into the horizon at noon and at midnight.

**Why this matters for the game:** two pillars depend on it.
- **"Curiosity pays":** a world is worth exploring when it *reads* well. Right
  now, a hill seen from the front is one flat color, and you can't tell a
  step from a wall until you walk into it. Soft shadows give shape.
- **"Relax":** a day/night cycle gives rhythm (villagers will sleep and work
  in Part 10) but must never punish you. Nights stay readable and short.

And one decision with long consequences: **time becomes game data**. The
clock you write here is what villagers' schedules (Part 10) and the save
file (Part 5) will read. The sky only *displays* it.

**What you'll learn**
- How a real-time renderer builds a lit pixel: direct light, ambient light,
  occlusion, fog, tonemapping
- **Baked vertex ambient occlusion**: the classic voxel algorithm, and the
  quad-flip trick that makes it look right
- Spatial shader outputs: `AO`, `AO_LIGHT_AFFECT`, and why multiplying
  `ALBEDO` is a cheat (a useful one)
- Modeling **time** separately from what shows it
- Rotating a sun, the cost of shadows, and why two shadowed lights is one
  too many
- **Sky shaders**: `shader_type sky`, `EYEDIR`, the radiance cubemap and when
  it updates
- Fog that matches the sky (aerial perspective), and **tonemapping**

**Time:** probably 4–6 evenings. AO (4.2–4.4) is the hard part. The sky is
the fun part.

---

## Before you start: notes on your Part 3

Part 3 changed a lot, and much of the final code was written in our
sessions, so this review is short and only lists what's **still open**.

### What's really good

- **The generator fills the padding itself.** That's why you didn't need
  the data ring, and it's why Part 4 is easier than planned: AO needs the
  **diagonal** neighbors (edges and corners of the 18³ snapshot), and your
  column templates already cover all of them.
- **Edits already update up to 7 neighbors** (`ChunkMap.set_block`). The
  guide said "Part 4 will need it". You already have it.
- **The split of `World`.** `ChunkMap`, `ChunkStreamer`, `ChunkPresenter`,
  `WorldCoords`, `Main`: Part 4 adds a day/night cycle, and you'll see it
  fits next to `Main` without touching the world at all.
- **A race test.** `debug/world_race_test.tscn` is your safety net for every
  mesher change in this part. Run it after 4.2, 4.3 and 4.4.

### Still open (do these in 4.0)

1. **The chunk lab is broken**, and Part 4 needs it. `chunk_lab.gd` still
   uses `chunk.chunk_data`, `chunk.rebuild()` without arguments and the
   `mesh_built` / `collision_built` signals, which no longer exist.
   `chunk_benchmark.gd` calls `ChunkData.new()` and `fill_for_testing()`.
   AO is much easier to tune on hand-made shapes (a step, an inside corner, a
   one-block hole) than in a random hillside. Rebuild the lab on today's API:
   fill a `ChunkData` (18³, padding included), then `Chunk.rebuild(data)`.
2. **The Part 3 checklist isn't finished:** 3.8's custom monitors
   (`Performance.add_custom_monitor()`), the chunk border lines, and the
   "after" column of `chunk_benchmark.md` (you only have the "before"
   numbers). The monitors take 15 minutes and you'll want them when you
   measure the sky in 4.7.
3. **The biome noise and the first biome's height noise use the same seed.**
   In `TerrainGenerator._init()`, `_biome_noise.seed = noise_seed` and the
   first biome starts at `current_biome_seed = noise_seed` too. Part 3, C5:
   same seed, related patterns. Use `noise_seed + 1 + biome.id`. Warning: it
   changes your world, so check that `Main.spawn_column` is still a nice
   place.
4. **Small things.**
   - The action `debug_rebuild_chunk` now prints chunk counts. Rename it
     (`debug_print_chunks`).
   - `main.scn` is a **binary** scene: git can't show you what changed in it.
     Save it once as `main.tscn` (Scene → Save As) and point
     `application/run/main_scene` at it.
   - Leftovers: `world/biomes/hills.tres.bak`, `blocks/blocks copie.png`,
     `editor_screenshot_*.png` at the root, `test_script.gd`.
   - The worst frame still spikes to 15–18 ms now and then, and nobody
     profiled it. Do it once in 4.0 (Debugger → Profiler, fly for 10 s, sort
     by "Self"), so you know your baseline *before* adding a sky shader.

**Your numbers going into Part 4** (I measured your current mesher,
headless, on 47 surface chunks of your world):

| | |
|---|---|
| Mesh time, surface chunk | **7.6 ms** (on a worker) |
| Quads per surface chunk | **220** on average |
| Of which: looping 4096 blocks × 6 faces, even when there's nothing | ≈ 3.8 ms |
| Of which: ≈ 13 000 neighbor checks with `get_block()` (0.23 µs each) | ≈ 3.0 ms |
| Building the 220 quads themselves | well under 1 ms |

Keep this table in mind for C2: the cost of a mesher is the **loop**, not the
quads.

---

## Concepts

### C1. How a pixel gets its color

Every pixel of a block face is roughly:

```
color = albedo × (direct + ambient × occlusion)     then fog, then tonemapping
```

| Term | What it is | In your game today |
|---|---|---|
| **Albedo** | The texture color | Your texture array (`source_color`, good) |
| **Direct** | Light from the sun: `N · L` (bright when the face looks at the sun), times the shadow | One `DirectionalLight3D`, fixed |
| **Ambient** | Light that bounced around and arrives from everywhere | `AMBIENT_SOURCE_COLOR`: flat white, energy 0.2 |
| **Occlusion** | How much of that ambient light is blocked by nearby geometry | Nothing |
| **Fog** | Distance fades toward a color | Depth fog, a **fixed** light blue |
| **Tonemapping** | Fits the light (which can be > 1) into the screen's 0–1 | **Linear**: anything above 1 is clipped |

**Why voxel worlds look flat:** all faces of a hillside facing the same way
get exactly the same `N · L` and the same flat ambient. Two blocks at
different depths look identical. Shadows from the sun help only where the
sun is blocked. What's missing is **occlusion**: in real life an inside
corner is darker because half of the sky can't reach it. That's what
Minecraft's "smooth lighting" fakes, and what 4.2 adds.

Two more things change once the sun moves:
- At night the **flat white ambient** stays at 0.2: a white glow with no
  sun. The ambient has to come from the **sky** so it follows its color.
- Your fog color is a fixed `(0.35, 0.69, 1.0)` blue. At night, the edge of
  the world will **glow blue** against a black sky. Try it in 4.6 before
  fixing it in 4.8: it's a good example of a bug you only see once something
  else moves.

### C2. Baked vertex ambient occlusion

**The idea:** for each **corner of each visible face**, look at the blocks
around that corner, on the air side of the face. The more of them are solid,
the less sky that corner sees, so the darker it gets. Store one number per
vertex; the GPU interpolates it across the face, which gives the soft
gradient. This is the algorithm from 0fps.net, "Ambient occlusion for
Minecraft-like worlds" (Mikola Lysenko, 2013).

Take a top face. Its air side is the layer just above it. Each of its 4
corners touches 3 blocks of that layer: two **sides** and one **corner**:

```
   seen from above, the layer above the face (F = the face)

     corner  side1  .
     side2    F     .
       .      .     .

   for the top-left vertex of F: side1 (above), side2 (left), corner (diagonal)
```

```
ao(side1, side2, corner):
    if side1 and side2: return 0          # both sides solid: the corner block can't matter
    return 3 - (side1 + side2 + corner)   # 3 = fully open, 0 = darkest
```

| side1 | side2 | corner | AO level |
|---|---|---|---|
| 0 | 0 | 0 | 3 (open) |
| 1 | 0 | 0 | 2 |
| 0 | 0 | 1 | 2 |
| 1 | 0 | 1 | 1 |
| 1 | 1 | any | 0 (inside corner) |

Why the special case? With both sides solid, the corner block is hidden
behind them whatever it is. Without the rule, an inside corner would get
level 0 or 1 depending on a block you can't see.

**"Solid" here means opaque.** Use `BlockRegistry.is_opaque()`, like face
culling. Glass (later) shouldn't darken anything.

**Where the blocks come from:** the 3 blocks of a corner are in the face's
**neighbor plane**: `block + normal + side directions`. Near a chunk border,
some are in the **padding**, including its **edges and corners** (a top face
at local (15, y, 15) needs the block at (16, y + 1, 16)). Your generator
already fills all of it. Check it once anyway, in the lab.

**Sharing the lookups.** The 4 corners of a face read 12 blocks, but only 8
are different: the ring of 8 blocks around the face's air neighbor. Read
the ring once per face, then compute the 4 levels from it.

**Cost**, from your numbers: 220 quads × 8 lookups × 0.23 µs ≈ **0.4 ms**
per chunk, so about +5 % on a 7.6 ms mesh, and only on workers. That's
nothing next to the 3.8 ms the loop costs when there's nothing to draw.
(Optional quick win while you're in the mesher: skip air blocks *before*
looping over the 6 faces. Measure before and after.)

**Why not Godot's SSAO** (Environment → SSAO, one checkbox)? Try it in 4.2,
side by side:

| | Baked vertex AO | SSAO (screen space) |
|---|---|---|
| Cost | Once per mesh, on a worker | Every frame, every pixel, on the GPU |
| Stability | Doesn't move | Changes with the camera, can shimmer |
| Off-screen geometry | Counts | Ignored: what isn't visible can't occlude |
| Look | Blocky, readable, "Minecraft" | Soft, can halo around edges |
| After an edit | Needs a re-mesh (you have that) | Free |

They can also be combined. Decide by looking, but for a voxel world the
baked one is the standard.

### C3. Interpolation and the flipped quad

A quad is two triangles. The GPU interpolates the AO **per triangle**, not
per quad. When the 4 corners don't agree, which diagonal you cut along
changes the result:

```
 AO levels at the corners:        cut along A-D:                  cut along B-C:

   A=0 ─────── B=3                   A ───── B                      A ───── B
   │           │                     │ ╲     │                      │     ╱ │
   │           │                     │   ╲   │                      │   ╱   │
   C=3 ─────── D=3                   C ───── D                      C ───── D

                                  the dark corner A bleeds along   the dark stays in corner A:
                                  the whole diagonal: a dark       triangle A-B-C is dark at A,
                                  stripe through the face          B-C-D is fully bright
```

**Rule (0fps):** if `ao(A) + ao(D) > ao(B) + ao(C)`, cut along A–D;
otherwise along B–C. In other words: put the diagonal between the two
corners that look most alike.

Your mesh isn't indexed: each face is 6 vertices in a fixed order
(`face_template_coords`). Flipping means using a **second template** with
the other diagonal, chosen per face. Keep the UVs matching vertex by vertex
(Part 1 pitfall: a flipped template with the old UVs gives a scrambled
texture), and keep the winding (front faces stay counter-clockwise, or the
face disappears).

### C4. AO in the shader: `AO` vs multiplying `ALBEDO`

Store the **level** (0–3) in the mesh, not a brightness. Your `UV2.x` is
already the texture layer, so `UV2.y` is free. In the shader, map the level
to brightness with a uniform, so you can tune it **without re-meshing**:

```
uniform vec4 ao_curve = vec4(0.45, 0.65, 0.85, 1.0);   // brightness for levels 0..3
```

(Pass the level through a normal, interpolated varying: **not** `flat` like
your texture layer. The interpolation is the whole point.)

Two ways to apply it:

| | `ALBEDO *= ao` | `AO = ao;` (+ `AO_LIGHT_AFFECT`) |
|---|---|---|
| What it darkens | Everything: sun and ambient | Only ambient light by default. `AO_LIGHT_AFFECT` (0–1) sets how much it also darkens direct light |
| Look in full sun | Strong, "Minecraft" | Subtle: a sunlit floor stays bright up to the wall |
| Physically | Wrong: an occluded corner in full sun isn't dark | Closer to right |

Both compile in Godot 4.7 (I checked: `AO` and `AO_LIGHT_AFFECT` are
fragment outputs of spatial shaders). Try `AO` with `AO_LIGHT_AFFECT`
between 0.3 and 0.7: readable in sun, deep in shade. The point is to know
which one you chose and why.

**Face shading (the oldest trick).** Minecraft also gives each face
direction a fixed brightness: top 1.0, sides 0.8 and 0.6, bottom 0.5. It's
not physics. It's so that a hillside reads at dusk, in shadow and at night,
when `N · L` gives nothing. You can do it in the shader from `NORMAL`, or
from the world normal (`MODEL_MATRIX`), since your chunks don't rotate. Step
4.1.

### C5. Time is data

Separate the **clock** from what **shows** it:

```mermaid
flowchart LR
  Clock[TimeOfDay: the clock] -->|time 0..1, day number| Sky[DayNightVisuals: sun, moon, sky, fog]
  Clock -->|Part 10| Villagers[villager schedules]
  Clock -->|Part 5| Save[save file]
  Debug[debug keys] -->|speed, set time| Clock
```

- **The clock** knows the time of day as a fraction (0 = midnight,
  0.25 = sunrise, 0.5 = noon, 0.75 = sunset) and the day number. It
  advances in `_physics_process` (game logic, Part 2, C5), has a speed (for
  debugging), and nothing else. It never touches a light.
- **The visuals** read the clock every frame and set the sun, the sky and
  the fog. They own no state you'd need to save.

Why this way: in Part 5, saving the time is one float, and loading it puts
the sun in the right place for free. In Part 10, "villagers go home at
dusk" reads the clock, not the sun's angle. And you can test the clock
without rendering anything.

**How long is a day?** Minecraft: 20 minutes, 7 of them night. Think about
"Relax" and "Balance" in your DESIGN.md: a long night is a chore if there's
nothing to do in it. Make the day length and the share of night **exports**,
and decide by playing. A starting point: 16 minutes, a quarter of it night.

**Uneven day and night.** If 0.25–0.75 is day, day and night are equal. To
get a shorter night, remap the clock before turning it into a sun angle
(a `Curve` resource drawn in the Inspector works well: time in, sun angle
out).

### C6. Sun, moon, ambient

**The sun's path.** A `DirectionalLight3D` shines along its own −Z. Rotate it
around a horizontal axis (say X) as the day goes: angle `time × TAU`, plus
an offset so that 0.5 is straight above. A sun that rises exactly east and
passes exactly overhead looks artificial and casts no shadow at noon. Tilt
the axis a little (rotate the pivot around Z by 20–30°) so noon shadows
still show shape.

**Color and strength.** Sample exported `Gradient`s and `Curve`s by time of
day: warm and weak at sunrise and sunset, white at noon. Data in resources,
not numbers in code (your BlockType and Biome rule).

**The moon: one light, not two.** Each directional light with shadows
renders its own shadow maps: with your `PSSM 4 splits` and 100 m distance,
that's every chunk within 100 m drawn **4 more times per light**. Two lights
with shadows doubles that. The trick: **one** `DirectionalLight3D` that is
the sun by day and the moon by night. Near the horizon its energy is ≈ 0,
so you can swap its direction, color and energy there without anyone
seeing it. The sky shader draws both disks from its own uniforms (C7).

**Ambient from the sky.** Switch `ambient_light_source` from Color to
**Sky**. Ambient then comes from the sky's radiance cubemap: blue at noon,
orange at sunset, dark blue at night. That's most of the "time of day"
feeling for free.

**Night must stay readable** ("Relax"). Two knobs: the moon's energy, and a
floor on the ambient (`ambient_light_sky_contribution`,
`ambient_light_energy`, or simply a night sky that isn't black). Target: at
midnight you can still tell grass from dirt at 10 m.

**Shadows on a moving sun.**
- **Acne** (striped self-shadowing on big flat faces) when the sun is low:
  raise `shadow_bias` / `shadow_normal_bias` a little.
- **Shimmer:** the shadow edges crawl as the sun turns a tiny bit every
  frame. Watch it with a 16-minute day. If it bothers you, update the sun
  angle in small steps (every 0.25°) instead of continuously.
- **Distance:** `directional_shadow_max_distance` is 100 m; your view
  distance is 256 m. Beyond 100 m there are no shadows, which the fog mostly
  hides. Measure FPS at 50, 100 and 150 m before deciding.

### C7. Sky shaders

A sky shader is a shader with one function, `sky()`, that returns the color
of the sky in the direction you're looking:

```
shader_type sky;

void sky() {
    // EYEDIR: unit vector from the camera toward this pixel of the sky
    COLOR = ...;
}
```

What you'll use:

| Built-in | Meaning |
|---|---|
| `EYEDIR` | Direction of this pixel. `EYEDIR.y` = 1 straight up, 0 at the horizon |
| `LIGHT0_DIRECTION`, `LIGHT0_ENERGY`, `LIGHT0_ENABLED` | The first directional light (there are `LIGHT0` to `LIGHT3`) |
| `AT_CUBEMAP_PASS` | True while Godot renders the **radiance cubemap** (used for ambient light and reflections) rather than the visible sky |
| `TIME` | Seconds. Using it forces the cubemap to update every frame (see below) |

**A sky in three layers**, cheapest first:
1. **Gradient by height:** mix a horizon color and a zenith color with
   `EYEDIR.y`. Pick both from gradients sampled by time of day (uniforms set
   by your visuals script, or two `GradientTexture1D` uniforms and a `float
   time_of_day`).
2. **Sun and moon disks:** `dot(EYEDIR, sun_direction)` close to 1 means
   "near the sun". `smoothstep` on it gives a disk with a soft edge, `pow`
   gives a glow. Add a horizon glow toward the sun at sunset (more orange
   when `EYEDIR` is both near the horizon and near the sun).
3. **Stars at night:** a hash of the direction, rounded to a grid
   (`floor(EYEDIR * 200.0)` → hash → keep only values above 0.998), faded in
   when the sun is below the horizon. Rotate the direction with the time
   first, so they turn slowly across the night.

**Pass the sun direction as your own uniform** rather than relying on
`LIGHT0_*`: with the sun/moon swap from C6, "light 0" is the moon half of
the time.

**The radiance cubemap: the hidden cost.** The ambient light (C6) comes from
a cubemap Godot renders **by running your sky shader**. From the docs, it's
re-rendered when you use `TIME`, when any **uniform** changes, or when a
directional light changes while you use `LIGHT0_*`. Your sky changes every
frame, so it updates every frame. Two things keep that cheap:
- **`Sky.process_mode`**: Automatic picks Incremental when the shader uses
  uniforms (high quality, spread over several frames: right for a slow
  day). Real-time is the fastest filter, but needs `radiance_size` 256.
- **`AT_CUBEMAP_PASS`**: skip the stars and the sun disk there. The ambient
  light doesn't need them.

Measure (with your 3.8 monitors and the profiler): FPS with
`ProceduralSkyMaterial`, then your shader, then your shader with uniforms
updated every frame vs only when the time has changed by more than 0.001.

### C8. Fog and atmosphere

Your fog today: depth fog from about 207 m to 258 m (set by `Main` from
`load_radius` 16, good),
`fog_sky_affect` 1 (it covers the sky at the horizon, good), and a **fixed**
color. Three properties matter now:

| Property | Effect |
|---|---|
| `fog_aerial_perspective` | Above 0, the fog color comes from the **sky** (its radiance cubemap, blurred), in the direction of each pixel. At 1, entirely from the sky. Needs the background to be a Sky (yours is) |
| `fog_sun_scatter` | Tints the fog with the sun's color when you look toward it: hazy sunsets |
| `fog_light_color` | The color when aerial perspective is 0 |

With `fog_aerial_perspective = 1`, distant chunks fade into **exactly** the
sky behind them, at any time of day, with no code. Its limit (from the
docs): it works with thin fog. Thick fog lets the sky "shine through". Your
fog is a horizon fade, which is the good case.

### C9. Tonemapping and exposure

Lights in Godot aren't limited to 1: the sun at energy 1 on a white face
plus ambient can give 1.3. The screen can only show 0–1. **Tonemapping**
decides how to squeeze it.

| Mode (4.7) | Look |
|---|---|
| Linear (yours) | Everything above 1 is clipped: flat white patches in the sun |
| Reinhardt | Soft, a bit gray |
| Filmic, ACES | Film-like contrast. ACES shifts colors |
| AgX | Handles bright saturated colors best (no neon greens). Newer |

Pixel-art textures are picky: a tonemapper can make your grass look
washed out. Compare at noon and at sunset on the same view, adjust
`tonemap_exposure`, and pick one. Don't tune the sky colors before choosing
the tonemapper: it changes all of them.

---

## Steps

### 4.0 Fix Part 3 leftovers, and take "before" pictures

**Task**
1. Rebuild the **chunk lab** on today's API (see "Still open", 1). Test
   shapes: one block on a floor, a 1-block step, an inside corner (L-shaped
   wall), a 1-block pit, a 2-block-wide tunnel, and a shape that crosses the
   lab chunk's border into the padding.
2. Fix the seeds, rename the debug action, clean the leftovers (2–4 above).
3. Finish 3.8: the two custom monitors.
4. Profile 10 s of flight once. Write down the worst frame and what the
   profiler blames.
5. **Before pictures:** the same 3 views every time from now on (a hillside
   in front of you, an inside corner you dig, a view toward the horizon).
   Same position and direction: write them down, or add a debug key that
   teleports there.

**Checkpoint:** the lab shows your test shapes. The game has no errors, no
warnings. Three screenshots saved.

### 4.1 Face shading

**Task:** in `chunk.gdshader`, multiply the albedo by a brightness picked
from the face direction (top 1.0, ±X 0.8, ±Z 0.6, bottom 0.5, as a uniform
`vec4` or 6 floats, so you can tune it).

**Checkpoint:** on your hillside view, every step of the terrain is
readable even in the sun's shadow.

**Question:** you use `NORMAL` in `fragment()`. Is that in world space or
view space? What happens to your face shading when you turn the camera if
you pick the wrong one?

### 4.2 Vertex AO in the mesher

**Task**
1. In `ChunkMesher`, for each visible face: read the 8 blocks around the
   face's air neighbor, compute the 4 AO levels (C2), and write them into
   `UV2.y` (one value per vertex, matching the template order).
2. A pure static function `vertex_ao(side1: bool, side2: bool, corner: bool)
   -> int`, tested against the C2 table in an `EditorScript` (all 8
   combinations).
3. Shader: read the level, map it with `ao_curve`, apply with `AO` and
   `AO_LIGHT_AFFECT` (C4). Add a uniform `bool show_ao_only` that sets
   `ALBEDO = vec3(1.0)`, so you see the AO alone.
4. Measure the mesh time again on the same chunks.

**Hint (directions without a big table).** For a corner of a face, its
offset from the face center, with the normal's axis set to zero, points
toward its two sides: each non-zero axis of `sign(corner - center)` is one
side direction, and their sum is the corner direction.

**Checkpoint**
- In the lab, with `show_ao_only`: a single block on a floor has a soft dark
  ring around its base. An inside corner gets darker toward the corner. A
  flat open floor has no AO at all (all level 3).
- Mesh time grows by less than 10 %.
- The race test still passes.

**Questions**
- Toggle SSAO on in the Environment, with and without your AO. Describe one
  case where SSAO looks wrong and yours doesn't.
- Why is the AO computed on the **air** side of the face and not inside the
  block?

### 4.3 The quad flip

**Task:** a second face template with the other diagonal (positions **and**
UVs), chosen per face with the C3 rule.

**Checkpoint:** in the lab, a block on a floor: the ring around it is
smooth, with no dark streak running along the diagonal of the floor faces.
Toggle the flip off and on with a debug export to see the difference.

**Question:** draw the 4 corner levels of one floor face next to the block,
with and without the flip. Which triangle carries the dark corner each time?

### 4.4 AO across chunk borders and edits

**Task**
1. In the lab, a shape that crosses the chunk border (in the padding):
   check that AO is continuous across the border.
2. In the game, stand at a chunk corner (turn on your 3.8 chunk border
   lines). Place a block exactly at local (0, y, 0), then at (15, y, 15).
   The AO around it must update on **all** sides, in every chunk it
   touches.

**Checkpoint:** no seam in the AO along chunk borders, before or after an
edit. The race test still passes.

**Question:** an edit at local (1, 5, 5) doesn't re-mesh the −X neighbor.
Can it change the AO of a face in that neighbor? Explain with the blocks the
neighbor's faces actually read.

### 4.5 The clock

**Task**
1. `TimeOfDay` (C5): time of day 0–1, day number, `day_length_seconds`
   export, a speed multiplier, advanced in `_physics_process`. A signal when
   the day number changes. Where does it live? It's not part of the world
   (it doesn't load chunks) and not part of the player. A child of `Main`
   is a good place.
2. Debug keys (new actions): speed ×60 while held, jump +1 hour, freeze.
3. Overlay: "Day 3, 18:42".

**Checkpoint:** with speed ×60 a day lasts 16 seconds (with a 16-minute
day). The overlay counts days. Nothing visual changes yet: that's the point.

**Question:** what should happen to the clock while the loading screen is
up? While the game is paused (Part 16)?

### 4.6 Sun, moon and ambient

**Task**
1. A visuals script (C5) that reads the clock each frame and sets the
   `DirectionalLight3D`: rotation (tilted axis, C6), color and energy from
   exported `Gradient` and `Curve`.
2. The sun/moon swap on a single light (C6).
3. Ambient source: Sky.

**Checkpoint**
- At speed ×60: shadows turn and stretch at sunset, the light goes orange,
  then dark blue. The moon's light comes up without a visible jump.
- At midnight you can read the terrain at 10 m.
- Write down what the fog does at night (C1). Don't fix it yet.

**Questions**
- Turn shadows on for a second light. Measure the FPS. Was it worth it?
- Shimmer: do you see the shadow edges crawl at normal speed? Try stepping
  the angle.

### 4.7 The sky shader

**Task**
1. Replace the `ProceduralSkyMaterial` with a `ShaderMaterial` and your own
   `shader_type sky` (C7): height gradient, sun and moon disks, sunset glow,
   stars.
2. The visuals script sets its uniforms from the clock.
3. Keep the cubemap pass cheap (`AT_CUBEMAP_PASS`), choose a
   `Sky.process_mode`, and measure (C7, last paragraph).

**Checkpoint**
- A full day at ×60 looks continuous: no pop at sunrise, sunset or midnight.
- The ambient light on the terrain follows the sky (orange at sunset).
- Your measurements are written down, with the mode you picked.

**Question:** why can't you see the stars in the ambient light, even though
the cubemap is rendered by the same shader? Should you?

### 4.8 Fog that belongs to the sky

**Task:** aerial perspective (C8), a little sun scatter for sunsets, and
check the fog distance still comes from `load_radius`.

**Checkpoint:** the night-fog glow from 4.6 is gone. At noon, sunset and
midnight, chunks loading at the horizon fade into the sky behind them,
without a band of a different color.

### 4.9 Tonemapping and final tuning

**Task**
1. Compare Linear, Filmic and AgX on your three views at noon and at sunset
   (C9). Pick one, adjust the exposure.
2. Re-tune in this order: tonemapper → sun and sky colors → AO curve and
   `AO_LIGHT_AFFECT` → face shading → fog.
3. Shadows: bias for low sun, max distance from your measurements.
4. **After pictures**: the same three views, same positions, at noon.

**Checkpoint:** your before/after pairs. The worst frame time while flying
at noon and at night is within 10 % of your 4.0 profile.

---

## Make it feel good

- **Golden hour.** Spend extra time on the 10 minutes around sunset: that's
  when players take screenshots. Long shadows, warm light, the sun disk
  slightly bigger and redder near the horizon.
- **First morning.** Start the game at 0.27 (just after sunrise) instead of
  noon: the first thing the player sees is the world lighting up.
- **Sharper textures at a distance.** Your texture array uses
  `filter_nearest_mipmap`. Try `filter_nearest_mipmap_anisotropic`: the
  ground in front of you stays crisp at grazing angles instead of turning
  to mush.
- Take your Part 4 screenshot at sunset, from the same hilltop as Part 3.

---

## Stretch goals

- **Biome tint.** Grass and leaves tinted per biome (a color in your
  `BiomeDefinition`, passed per vertex), blended across biome borders like
  the heights. Dry yellow-green in the desert edges, deep green in the
  plains.
- **Clouds.** In the sky shader: 2D noise projected on a plane above the
  camera (`EYEDIR.xz / EYEDIR.y`), moving with time, lit by the sun color.
  Use the half-resolution pass (`render_mode use_half_res_pass`, then
  `AT_HALF_RES_PASS` / `HALF_RES_COLOR`) if it costs too much.
- **A glowing block.** A block with an emissive texture, plus an
  `OmniLight3D` added by `ChunkPresenter` for each one (keep it to a few).
  Then think about real block light (torches lighting a cave block by
  block): it spreads up to 15 blocks, so a chunk would need to know its
  neighbors' light, far beyond your 1-block padding. That's where a data
  ring would come back.
- **Weather:** an overcast day is just other gradients and a lower sun
  energy. Rain is particles.
- **A sky gradient lab:** a scene that shows the sky at 8 times of day side
  by side, regenerated with an `@export_tool_button`, like your terrain lab.

---

## Done when…

- [ ] Part 3 leftovers fixed: chunk lab works, seeds, custom monitors,
      action name, cleanup
- [ ] Before/after screenshots of the same 3 views
- [ ] Face shading, tunable
- [ ] Vertex AO in the mesher, tested (`vertex_ao` table), with the quad flip
- [ ] AO continuous across chunk borders and updated after edits; the race
      test passes
- [ ] Mesh time measured before and after AO (< +10 %)
- [ ] A clock (`TimeOfDay`) separate from the visuals, with debug controls
      and an overlay line
- [ ] Sun and moon on one light; ambient from the sky; readable nights
- [ ] Your own sky shader, measured, with a chosen process mode
- [ ] Fog color from the sky at every time of day
- [ ] A tonemapper chosen; worst frame time within 10 % of 4.0
- [ ] Everything committed

**Next:** Part 5, Saving and loading. When you're done (or stuck), write
`next part`, `hint for 4.x` or `review 4.x` in the Ziva chat.

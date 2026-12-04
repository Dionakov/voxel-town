# Part 6: A Sky of Your Own

**Act I: The world**. Previous: Part 5, Sun and moon. Next: Part 7, Fog and
the final look.

---

## Goal

The `ProceduralSkyMaterial` goes, and your own sky shader takes its place:
a gradient that follows the clock, a sun disk exactly where the shadows come
from, a moon, an orange glow on the horizon at sunset, and stars that turn
slowly through the night. And it stays cheap.

**Why this matters for the game:** the sky is the biggest thing on screen,
and the one thing that's always there. It's where "time of day" is felt
most. It also *lights* the world (Part 5's ambient), so it's not just
decoration.

**What you'll learn**
- **The one hard idea: a sky shader is a function from a direction to a
  color.** Everything (gradient, disks, glow, stars) is a question about
  `EYEDIR`.
- The dot product as "how close are these two directions"
- Shaping numbers with `smoothstep`, `pow` and masks that multiply
- Procedural points from a hash
- Sending data from GDScript to a shader
- The radiance cubemap: when it's re-rendered, and what it costs

**Time:** 2–3 evenings, 6 steps. Shaders are best learned by playing with
numbers: leave room for it.

---

## Where you are

After Part 5 you have:
- `SunAndMoon` with `get_sun_direction()` and `get_moon_direction()`.
- `DaySky`, which samples `zenith_colors` and `horizon_colors` by time and
  sets the procedural sky's colors.
- Ambient light from the sky.

This part keeps all of it. `DaySky` changes target: shader parameters
instead of material properties.

Keep your Part 4 monitors and the Profiler at hand: step 6.6 measures.

---

## 6.1 Hello, sky

**Why.** Get a sky shader on screen, and learn to *see* the direction it
works with.

**How it works.** A sky shader has one function, `sky()`. Godot calls it for
every pixel of sky on screen. `EYEDIR` is the unit vector from the camera
toward that pixel. You write `COLOR`.

```glsl
shader_type sky;

void sky() {
	COLOR = vec3(0.2, 0.5, 1.0);
}
```

A useful trick to *look at* a vector: map it from −1..1 to 0..1 and show it
as a color.

```glsl
COLOR = EYEDIR * 0.5 + 0.5;
```

**Your turn**
1. In the `Sky` resource of your environment, replace the `sky_material`
   with a new `ShaderMaterial`, and give it a new shader saved as
   `res://shaders/sky.gdshader`. (`DaySky` will print errors for now:
   comment out its body.)
2. Show `EYEDIR` as a color. Look around.

**Check:** straight up is light green (0.5, 1, 0.5). Find the direction
that's reddest: that's +X. Is it your "east" from 5.2?

**Think:** the shade on your terrain changed too, even though you didn't
touch any light. Why?

---

## 6.2 The gradient

**Why.** The base of any sky: a color at the zenith, another at the horizon.

**How it works.** `EYEDIR.y` goes from 0 at the horizon to 1 straight up.
`mix(a, b, t)` blends two colors. But a straight `mix` by `EYEDIR.y` looks
flat: real skies keep the horizon color in a thin band. **Shape** `t` before
mixing:

```
t = EYEDIR.y                    t = pow(EYEDIR.y, 0.5)
 1 │      ╱                      1 │   ___───
   │    ╱                          │ ╱
   │  ╱                            │╱
 0 └──────                       0 └──────
   horizon → zenith                horizon → zenith
```

Uniforms are the shader's inputs. A `vec3` with `source_color` shows a
color picker and accepts a `Color` from GDScript:

```glsl
uniform vec3 zenith_color : source_color = vec3(0.2, 0.4, 0.9);
```

From GDScript: `material.set_shader_parameter("zenith_color", color)`.

**Your turn**
1. Two color uniforms, a shaped mix. Tune the shape in the Inspector.
2. Below the horizon (`EYEDIR.y < 0`): pick something (a darker horizon
   color?). Make sure there's no hard line at 0.
3. Bring `DaySky` back: same gradients, but now it sets the shader
   parameters.

**Check:** at ×60 the sky goes through the same colors as in Part 5. No
visible line at the horizon.

<details><summary>Stuck?</summary>

`pow()` with a negative base is undefined in GLSL: use `max(EYEDIR.y, 0.0)`
for the sky part, and handle below the horizon separately.
</details>

**Think:** below the horizon is hidden by the terrain almost everywhere. But
it's in the radiance cubemap, so it lights something. What? (Look at the
underside of an overhang while you change it.)

---

## 6.3 Sun and moon disks

**Why.** The sun should sit exactly where the shadows come from, and the moon
too.

**How it works.** For two unit vectors, `dot(a, b)` is the cosine of the
angle between them: 1 when they're the same, 0 at 90°, −1 opposite. So
`dot(EYEDIR, sun_direction)` says "how close to the sun am I looking".

A disk of angular radius `r` is everything where the angle is less than
`r`, so where the dot is **greater than** `cos(r)`. Worked numbers:

| Radius | `cos(radius)` |
|---|---|
| 0.27° (the real sun) | 0.99999 (too small for a game) |
| 1.5° | 0.99966 |
| 2.0° | 0.99939 |

Hard edge: `step(cos_r, d)`. Soft edge: `smoothstep(cos_outer, cos_inner,
d)` with two radii a little apart. A **glow** around it: `pow(max(d, 0.0),
k)`, with a big `k` (100–1000) for a tight glow.

**Your turn**
1. Uniforms `sun_direction` and `moon_direction` (`vec3`), set every frame
   by `DaySky` from `SunAndMoon`.
2. A sun disk with a soft edge, plus a glow. Colors and radii as uniforms.
3. A moon disk: smaller glow, pale color.
4. Put the radii in degrees in the Inspector, and convert in the shader
   (`radians()`, `cos()`). Numbers like 0.99966 are impossible to tune.

**Check:** stand next to a pillar at 10:00. The shadow points exactly away
from the disk. At 18:00 the sun sinks below the horizon and the moon rises
on the other side.

<details><summary>Stuck?</summary>

For `smoothstep(edge0, edge1, x)`, the outer radius has the **smaller**
cosine, so it goes in `edge0`.
</details>

**Think:** sky shaders have `LIGHT0_DIRECTION` built in. Why pass your own
uniforms instead?

<details><summary>Answer</summary>

Light 0 is the moon half of the time (Part 5's swap), so a sun drawn from
it would be in the wrong place at night. And reading `LIGHT0_*` makes Godot
re-render the radiance cubemap every time the light changes (6.6).
</details>

---

## 6.4 Sunset glow

**Why.** At sunset the horizon around the sun turns orange, while the other
side stays blue. That's the shot players screenshot.

**How it works.** A general shader technique: build each condition as a
**mask** between 0 and 1, then **multiply** the masks. The product is 1 only
where every condition holds. Here you want the glow where:

| Mask | 1 when… | 0 when… |
|---|---|---|
| toward the sun | `EYEDIR` near `sun_direction` (wide, not the disk) | looking away |
| near the horizon | `EYEDIR.y` near 0 | looking up |
| sun is low | sun's `y` between about −0.1 and 0.3 | noon, or deep night |

Debug one mask at a time with `COLOR = vec3(mask);` White is 1.

**Your turn**
1. Write the three masks. Look at each one alone.
2. Multiply them, and add `glow_color * glow` to the sky.

**Check:** at sunset, orange around the sun at the horizon, blue behind you.
At noon and at midnight, no orange anywhere.

<details><summary>Stuck?</summary>

"Between −0.1 and 0.3, fading at both ends" is one `smoothstep` going up
times one `smoothstep` going down: `smoothstep(a, b, y) * (1.0 -
smoothstep(c, d, y))`.
</details>

---

## 6.5 Stars

**Why.** A night sky without stars is a black ceiling. Stars that turn make
the night feel like it goes somewhere.

**How it works.** Shaders have no `randf()`. Instead, you use a **hash**: a
function that turns a position into a number that *looks* random but is
always the same for the same input. Here's a common one (Dave Hoskins,
"Hash without Sine"). It's boilerplate, copy it:

```glsl
float hash13(vec3 p) {
	p = fract(p * 0.1031);
	p += dot(p, p.zyx + 31.32);
	return fract((p.x + p.y) * p.z);
}
```

The recipe for stars:
1. Cut the sky into cells: `floor(direction * density)`. Every direction in
   a cell gets the same cell id.
2. Hash the cell id. Keep it only if the hash is above a threshold (0.998
   keeps about 1 cell in 500).
3. Fade the stars in as the sun goes down.

To make them **turn with the sky**, don't hash `EYEDIR`: turn it into the
sky's own frame first. The stars are fixed in the frame of the sun's
rotation, so pass that rotation as a `mat3` uniform (a GDScript `Basis`
converts to it), and hash `sky_rotation * EYEDIR`.

**Your turn**
1. Stars from cells and a hash, with `star_density` and `star_threshold`
   uniforms.
2. Fade them with the sun's elevation.
3. A `mat3 sky_rotation` uniform, set by `DaySky`.

**Check:** stars appear after sunset and fade at dawn. At ×60 they turn
slowly around the same axis as the sun. They stay put when you turn the
camera.

<details><summary>Stuck?</summary>

- Hint 1: build the sky's basis from the **sun** angle, not from the light's
  basis: the light jumps half a turn at the swap, and so would the stars.
- Hint 2: you want "the direction, seen from the sky", which is the
  **inverse** of the sky's rotation. For a pure rotation, `inverse()` and
  `transposed()` are the same.
- Stars that flicker when you turn the camera are smaller than a pixel:
  lower the density.
</details>

**Think:** should the stars twinkle? `TIME` would make it easy. Read 6.6
before you decide.

---

## 6.6 The hidden cost

**Why.** Your shader doesn't only draw the sky you see. It also renders the
radiance cubemap that lights the world, and that can cost more than the
sky itself.

**How it works.** Godot renders the cubemap **by running your `sky()`** on
every pixel of a cube's six faces, then blurs it. It re-renders it when
(from the docs):
- the shader uses `TIME`,
- the shader uses `POSITION` and the camera moves,
- the shader uses `LIGHTX_*` and a directional light changes,
- **any uniform changes**.

`DaySky` changes uniforms every frame, so the cubemap is re-rendered every
frame. Three tools to keep that cheap:

| Tool | What it does |
|---|---|
| `AT_CUBEMAP_PASS` | True while rendering the cubemap. Skip what the ambient light doesn't need |
| `Sky.process_mode` | **Incremental**: high quality, spread over several frames (fine for a slow sky). **Real-time**: fastest filter, but needs `radiance_size` 256. **Automatic** picks for you: Incremental when you use uniforms |
| Update less often | Only send the uniforms when the time has moved enough. At a 45-minute day, the time moves by 0.001 every 2.7 s |

**Your turn**
1. In the cubemap pass, skip the stars and the disks.
2. Measure on your horizon view (Profiler, and **Debugger → Visual
   Profiler** for GPU time). Fill in:

| Setup | Frame time (ms) |
|---|---|
| `ProceduralSkyMaterial` (from git) | |
| Your sky, uniforms every frame, Automatic | |
| Same, Real-time, `radiance_size` 256 | |
| Same, uniforms only when the time moved by 0.001 | |

3. Choose a setup and write why.

**Check:** the table is filled, and your choice is written next to it. The
ambient on the terrain still follows the sky at ×60.

**Think**
- The stars aren't in the ambient light anymore. Should they be? What would
  the difference even look like?
- In Part 7 the fog will take its color from this cubemap. What will
  distant fog look like if your cubemap pass is much simpler than the
  visible sky?

---

## Make it feel good

- **Golden-hour sun.** Make the sun disk a little bigger and redder as it
  gets close to the horizon (one more mask).
- **A sky that isn't uniform.** Make the zenith a touch darker in the
  direction opposite the sun. Barely visible, but the sky stops looking
  like a gradient.

## Stretch goals

- **Clouds.** 2D noise projected on a plane above the camera
  (`EYEDIR.xz / EYEDIR.y`), moving with time, lit by the sun color. Use the
  half-resolution pass (`render_mode use_half_res_pass`, then
  `AT_HALF_RES_PASS` / `HALF_RES_COLOR`) if it costs too much.
- **Moon phases.** Shade the moon disk with a second, offset disk, driven
  by the day number.
- **A sky lab.** A scene that shows the sky at 8 times of day side by side,
  regenerated with an `@export_tool_button`, like your terrain lab.
- **Weather.** An overcast day is just other gradients and a lower sun
  energy.

## Done when…

- [ ] Your own `shader_type sky`; the procedural sky is gone
- [ ] Shaped height gradient driven by the clock, no line at the horizon
- [ ] Sun and moon disks exactly where the light comes from, sizes in
      degrees
- [ ] Sunset glow only at sunset, only toward the sun
- [ ] Stars that fade in and turn with the sky
- [ ] Cubemap pass trimmed; cost table; a process mode chosen
- [ ] Everything committed

**Next:** Part 7, Fog and the final look. When you're done (or stuck), write
`next part`, `hint for 6.x` or `review 6.x` in the Ziva chat.

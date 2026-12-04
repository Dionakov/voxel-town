# Part 5: Sun and Moon

**Act I: The world**. Previous: Part 4, Soft corners and a clock. Next:
Part 6, A sky of your own.

---

## Goal

Your clock from Part 4 starts to show. The sun rises, crosses the sky on a
tilted path and sets. Shadows stretch and turn. Then the moon comes up and
lights the night in pale blue. The shade follows the sky: blue at noon, warm
at sunset, dark at night, but always readable.

**Why this matters for the game:** "Relax" and "Curiosity pays". A day gives
the world a rhythm (villagers will live by it in Part 19), and a sunset on a
hilltop is a reason to climb it. A night that's too dark is a chore.

**What you'll learn**
- **The one hard idea: a light is just a direction.** How a rotation becomes
  a direction, how to read it back, and how to pick it from the clock.
- One node per rotation (a pivot), and why rotations don't mix well
- Driving a light from `Curve` and `Gradient` resources
- The one-light sun/moon trick, and what a shadowed light costs
- Ambient light from the sky, and keeping nights readable

**Time:** 2–3 evenings, 6 steps.

---

## Where you are

You started 4.6 already, so this part picks up from your `SunAndMoon`:

- It sets `rotation.x = time * TAU + 1.57` and samples `energy_curve` and
  `color_gradient` by time. That's a working sun for the day.
- Your energy curve goes back up to 0.3 at midnight. But at midnight your
  light points **up, from under the ground**: it lights the bottom of blocks
  and every top face is in shadow. That's not a moon yet. Step 5.3 is about
  exactly this.
- In `main.tscn`, the light still has the Y and Z rotation from when you
  placed it by hand. Setting `rotation.x` keeps them, so the path of your sun
  depends on angles you set by accident. Step 5.2 replaces them with
  something you choose.
- Ambient is a flat white color at 0.2. The sky is a `ProceduralSkyMaterial`
  with its default colors.
- Day length is 45 minutes. `load_radius` is 32, so the fog ends around
  500 m. Shadows stop at 100 m.

Two small things to fix on the way (no hints needed):
- `var time = ...` and `1.57` in `SunAndMoon`: a missing type and a magic
  number.
- `TimeOfDay.day`'s setter: look at what `day_changed` receives as `old`.

---

## 5.1 Where is the sun?

**Why.** Before moving the sun around, you need to *see* where it is, as a
number. You'll use this in every step of this part and in Part 6.

**How it works.** A `DirectionalLight3D`'s position doesn't matter, only its
orientation. It shines along its own **−Z** axis. So, from its global basis:

```
the light travels along:     -global_basis.z
toward the sun:              +global_basis.z     (a unit vector)
```

The `y` of "toward the sun" is the **sine of the sun's elevation**:

```
                 y = 1  (zenith, 90°)
                  │
        y = 0.5 ╲ │        elevation = asin(y)
                 ╲│
   ───────────────┼─────────────── y = 0  (horizon, 0°)
                  │
                 y < 0  (below the horizon: night)
```

**Your turn**
1. In `SunAndMoon`, add `get_direction_to_light() -> Vector3`.
2. Add a line to your debug overlay: `Sun: 37°`. You'll need `asin()` and
   `rad_to_deg()`.
3. Freeze time, then use your "+1 hour" key around the clock. Write a small
   table: time → elevation.

**Check:** at 06:00 and 18:00 the elevation is about 0°. Midnight is
negative. If noon isn't 90°, that's the leftover rotation from "Where you
are".

<details><summary>Stuck?</summary>

`global_basis` is a property of every `Node3D`. Its `.z` is already a unit
vector, as long as you never scale the light.
</details>

**Think:** your light sits at y = 34 in the scene. If you move it to
y = −1000, what changes?

---

## 5.2 A tilted path

**Why.** A sun that goes straight overhead casts no shadow at noon, and every
day looks the same at noon. Real suns cross the sky at an angle.

**How it works.** Rotations don't commute: "turn around X, then around Z"
isn't "turn around Z, then around X". A node's `rotation` stores three
angles applied in a fixed order (Y, X, Z by default), so a "tilt" and a
"time of day" mixed in one `rotation` are hard to reason about. The usual
trick is **one node per rotation**:

```
SunPivot (Node3D)          rotation.z = tilt, fixed      → tilts the axis
  └─ SunAndMoon (light)    rotation.x = from the clock   → turns around the tilted axis
```

A child rotates in its parent's space, so the light's X axis *is* the
tilted axis.

Worked numbers: with a 25° tilt, the highest the sun gets is
90° − 25° = **65°**. A 1 m block then casts a noon shadow of
1 / tan(65°) ≈ **0.47 m**: visible, but short.

**Your turn**
1. Add a `Node3D` called `SunPivot` under `Main`, and move `SunAndMoon`
   under it.
2. Reset the light's transform (Inspector → Transform → the reset arrows).
   Its only rotation from now on comes from your script.
3. Set the pivot's Z rotation to 20–30° in the Inspector. No script needed.
4. Replace `1.57` with a named constant. Don't copy it: work out which
   angle puts the sun on the horizon at time 0.25, using what you learned in
   5.1.

**Check:** your 5.1 table again. Sunrise and sunset still at 06:00 and
18:00, noon at 90° minus the tilt. At noon, shadows fall visibly to one
side.

<details><summary>Stuck?</summary>

Rotating the vector (0, 0, 1) around X by an angle `a` gives
(0, −sin a, cos a). You want the `y` of that to be 0 and going up at
time 0.25.
</details>

**Think:** where does your sun rise: +X, −X, +Z or −Z? Pick which way is
"east" in your world and write it down. A compass, a map and villagers'
houses facing the morning sun will all need it.

---

## 5.3 One light for two bodies

**Why.** You want a moon. The obvious way is a second `DirectionalLight3D`.
Don't.

**How it works.** A directional light with shadows draws the scene again
into its **shadow map**, once per split. Yours has 4 splits up to 100 m:
every chunk within 100 m is drawn 4 extra times per frame. A second shadowed
light: 4 more. (You'll measure it in 5.6.)

The trick: the moon is up when the sun is down. So **one** light is the sun
by day and the moon by night. The moon is placed opposite the sun (good
enough: a full moon every night):

```
sun angle   = from the clock
moon angle  = sun angle + half a turn
the light   = the sun if the sun is above the horizon, else the moon
```

The swap happens when both are on the horizon. If the light's energy is
**zero** there, nobody can see the swap.

That suggests one change: sample the curves by **elevation** instead of by
time.

| | By time (now) | By elevation |
|---|---|---|
| Is the swap invisible? | Only if you place the curve points exactly by hand | Yes, as long as `curve(0) = 0` |
| You change the tilt or the night length | Redraw the curves | Nothing to do |
| Sun and moon look different | One curve does both | Two simple curves |

**Your turn**
1. Four exports: `sun_energy` (`Curve`), `sun_color` (`Gradient`),
   `moon_energy`, `moon_color`. The x axis is the sine of the elevation,
   0 to 1. Moon: pale blue, energy around 0.1–0.2 for now (you'll tune it
   in 5.5). Keep your old curve and gradient until the new ones work.
2. In `_process`: compute the sun angle from the clock, decide which body is
   up, set `rotation.x`, then energy and color from that body's resources.
3. Add `get_sun_direction()` and `get_moon_direction()`. Part 6's sky needs
   both, at any time, whichever one the light is following.

**Check:** at ×60, the light fades to nothing at sunset, then the moon's
shadows come in from the other side, with no jump. At midnight, top faces
are lit (dimly) and shadows fall away from the moon.

<details><summary>Stuck?</summary>

The body that's up has a positive elevation. The moon's elevation is minus
the sun's. And since the light follows whichever is up, the direction of the
other one is just the opposite of `get_direction_to_light()`.
</details>

**Think:** at exactly 0.25, what is `light_energy` in your code? Why does it
matter that it's *exactly* that value, and not just "small"?

---

## 5.4 Ambient light from the sky

**Why.** Everything in shade is lit by the **ambient** light only: a flat
white at 0.2. At night, with no sun, the shade still gets that white: the
night looks gray, not dark. At sunset, shade should be warm.

**How it works.** With `Environment.ambient_light_source = Sky`, Godot
lights the shade with the sky's **radiance cubemap**: a blurry picture of
the whole sky. A blue sky gives a bluish shade, an orange one a warm shade.
But your `ProceduralSkyMaterial` has fixed colors: it stays blue at midnight.
So the sky must change color too.

Part 6 replaces it with your own shader. For now, drive the procedural sky's
colors from gradients: that's where you design the palette, and Part 6
reuses it as it is.

The properties: `sky_top_color`, `sky_horizon_color`,
`ground_horizon_color`, `ground_bottom_color`, `sky_energy_multiplier`.

**Your turn**
1. Take a screenshot of a shaded wall at noon. Switch
   `ambient_light_source` to Sky. Take it again. Compare.
2. A new script on a new node under `Main`, say `DaySky`: it reads the clock
   and owns two gradients, `zenith_colors` and `horizon_colors`. Each frame
   it sets the sky material's colors. Ground colors: start with the horizon
   color, darker.
3. Gradients: 5–7 points. Midnight, dawn, morning, noon, evening, dusk.

**Check:** at ×60, shade goes orange at sunset and dark blue at night. The
sun disk the procedural sky draws follows your light.

<details><summary>Stuck?</summary>

`world_environment.environment.sky.sky_material`, cast with
`as ProceduralSkyMaterial`. Export the `WorldEnvironment` like `Main` does.
</details>

**Think**
- Here the gradients are sampled by **time**, not elevation. Why is time
  the better key for the sky? (Think of dawn and dusk.)
- At night, the procedural sky draws a "sun" disk where the moon is. Why?
  (Part 6 fixes it.)

---

## 5.5 Readable nights

**Why.** "Relax": the night is a mood, not a punishment. Target: at
midnight, you can tell grass from dirt at 10 m and see the shape of a hill
at 50 m.

**How it works.** Three knobs, strongest first:

| Knob | Where | Lights |
|---|---|---|
| Moon energy | `moon_energy` curve | Faces turned toward the moon. Casts shadows |
| Night sky colors | Your gradients, at night | The shade (ambient now comes from the sky) |
| A fixed floor | `ambient_light_sky_contribution` below 1, with `ambient_light_color` and `ambient_light_energy` | Blends a fixed color into the sky's ambient, so it never goes fully black |

Your face shading from Part 4 helps too: it keeps the four sides of a
block different even in flat light.

**Your turn**
1. Freeze at midnight on your hillside view. Change **one** knob at a time,
   with a screenshot each time, until the target is met.
2. Turn to your horizon view. Write down what the fog does at night. Don't
   fix it: that's Part 7.

**Check:** a midnight screenshot where the hillside reads. A note about the
fog.

**Think:** in Minecraft, nights are dark because monsters come out. Your
design has no forced enemies. So how dark *should* your nights be? And what
could make a player *want* to be out at night?

---

## 5.6 Shadows that move

**Why.** A sun that moves shows problems a fixed one hid. And now that you
can, it's time to measure what shadows cost.

**How it works.**
- **Acne**: stripes on large flat faces when the sun is low. The shadow map
  compares depths, and at grazing angles the error gets bigger than the
  bias. Raise `shadow_bias` or `shadow_normal_bias` a little. Too much, and
  shadows come loose from the foot of walls ("peter panning").
- **Shimmer**: the shadow map is aligned with the light, so when the light
  turns a tiny bit every frame, the shadow edges crawl. Fix: move the sun in
  small steps (`snappedf()` on the angle, every 0.1–0.25°).
- **Cost and distance**: `directional_shadow_max_distance` is 100 m. Every
  meter more puts more chunks in the 4 extra passes.

**Your turn**
1. Freeze at about 07:00 (low sun) over a flat area. Tune the biases until
   the stripes go, and the foot of a wall still touches its shadow.
2. At normal speed, stand still and watch a shadow edge for 30 s. Do you see
   it crawl? Try snapping. Which do you prefer: a slow crawl, or a tiny jump
   every few seconds?
3. Measure on your horizon view at noon, with the Profiler or your
   monitors. Fill in:

| Setup | Frame time (ms) |
|---|---|
| Shadows to 50 m | |
| Shadows to 100 m | |
| Shadows to 150 m | |
| 100 m + a temporary second shadowed light | |

**Check:** the table is filled and you've picked a distance (write why).
The second light is deleted.

**Think:** which shadows would nobody miss? Look at your moon energy.

---

## Make it feel good

- **Golden hour.** Spend extra time on the 10 minutes around sunset: that's
  when players take screenshots. Long shadows, warm light, a sun color that
  goes deep orange just before it touches the horizon.
- **First morning.** Start the game at 0.27, just after sunrise, instead of
  0: the first thing the player sees is the world lighting up.
- **Shorter nights.** 45 minutes with half of it night is a lot of night.
  Remap the clock before turning it into an angle: a `Curve` with time in,
  angle out, steep at night and gentle by day. If you sampled by elevation
  in 5.3, nothing else needs to change. That's the reward.

## Stretch goals

- **Moon phases.** The moon's energy changes with the day number (you have
  a `day_changed` signal). In Part 6 the moon disk can show the phase.
- **Seasons.** The tilt changes slowly with the day number: long summer
  days, low winter sun.

## Done when…

- [ ] The sun's elevation shows in the debug overlay
- [ ] A pivot with a tilt you chose; no rotation left in the light from the
      editor; "east" decided
- [ ] One light, sun by day and moon by night, swapping invisibly at the
      horizon
- [ ] Energies and colors from resources, sampled by elevation
- [ ] Ambient from the sky; the sky's colors follow the clock
- [ ] Readable midnight; a note about the night fog
- [ ] Shadow biases tuned for a low sun; shimmer decision; shadow cost
      table and a chosen distance
- [ ] Everything committed

**Next:** Part 6, A sky of your own. When you're done (or stuck), write
`next part`, `hint for 5.x` or `review 5.x` in the Ziva chat.

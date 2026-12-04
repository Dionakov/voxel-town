# Part 7: Fog and the Final Look

**Act I: The world**. Previous: Part 6, A sky of your own. Next: Part 8,
Saving and loading.

---

## Goal

The edge of the world melts into the sky behind it, at noon, at sunset and
at midnight. Sunsets get a warm haze. A tonemapper you chose on purpose
keeps your pixel-art colors right. Then you tune everything once, in the
right order, and take your "after" pictures next to Part 4's "before".

**Why this matters for the game:** this is the end of Act I. The world you
built over seven parts should look like a place you want to explore
("Curiosity pays"), and the frame rate should be as good as before you
started adding looks.

**What you'll learn**
- **The one hard idea: the fog and the tonemapper change every color on
  screen**, so they come before any other tuning.
- Aerial perspective: fog colored by the sky
- Fog as a mood, not just a hider of chunk edges
- What tonemapping does, and choosing one by looking
- Tuning in order, and checking you haven't lost frame time

**Time:** 1–2 evenings, 5 steps. The shortest part of the act: enjoy it.

---

## Where you are

- Depth fog from about 400 m to 500 m, set by `Main._update_fog()` from
  `load_radius`. A **fixed** blue `fog_light_color`.
- Your note from 5.5 about what the fog does at night.
- Your sky shader from Part 6, and the cost table, with a cubemap pass that
  skips the stars and disks.
- Tonemapping: **Linear**.

---

## 7.1 Fog that belongs to the sky

**Why.** Your note from 5.5: at night the fog stays a fixed daytime blue,
so the edge of the world glows against a dark sky. A bug you could only see
once something else moved.

**How it works.** Two ways to fix it:

| | Drive `fog_light_color` from code | Aerial perspective |
|---|---|---|
| How | Set it from your horizon gradient each frame | `fog_aerial_perspective = 1` |
| Fog color | One color for the whole horizon | The sky **behind each pixel**, from the blurred radiance cubemap |
| At sunset | Same color toward and away from the sun | Orange toward the sun, blue behind you |

Aerial perspective reads the cubemap from Part 6, so the fog matches the
**cubemap** version of your sky. It works best with thin fog that fades
toward the horizon, which is what yours is.

**Your turn**
1. Set `fog_aerial_perspective` to 1. Look at your horizon view at noon,
   sunset and midnight.
2. Fly toward the edge of the loaded world at each of these times and
   watch chunks appear.

**Check:** at every time of day, distant chunks fade into exactly the sky
behind them. No band of a different color between the land and the sky.

**Think:** in Part 6 you answered "what will distant fog look like if your
cubemap pass is simpler than the visible sky?". Was your guess right?

---

## 7.2 Hazy sunsets and morning mist

**Why.** Fog isn't only there to hide chunks popping in. It's one of the
strongest tools for mood, and it costs nothing.

**How it works.**
- `fog_sun_scatter` tints the fog with the light's color when you look
  toward it: a warm haze toward the setting sun.
- The fog's **start** can move with the time of day: closer at dawn for a
  morning mist, far at noon. But its **end** must stay where `Main` puts it,
  just before the edge of the loaded world, or chunks pop in again.

**Your turn**
1. Add a little sun scatter. Look toward the sunset, then away.
2. Optional, but worth it: a `Curve` export "fog start by time" (as a
   fraction of the fog end). Who sets it each frame: `Main`, which owns the
   fog distance today, or `DaySky`, which owns everything else that changes
   with time? Decide, and keep only one owner of the fog.

**Check:** a hazy sunset toward the sun. At dawn, nearby hills fade into
mist; at noon you see far. Chunks never pop in at the horizon.

<details><summary>Stuck?</summary>

If both scripts write `fog_depth_begin`, the last one to run wins, and it
changes depending on the node order. That's why there must be one owner.
</details>

---

## 7.3 Tonemapping

**Why.** The light in your scene isn't limited to 1: sun at full energy on a
white face, plus ambient, plus your sun disk, can reach 1.5 or more. The
screen can only show 0 to 1.

**How it works.** The **tonemapper** is the last step before the screen: a
curve that squeezes any brightness into 0–1.

```
 screen
  1 ┤        ______ Filmic / AgX: bright values roll off gently
    │     .─'
    │   ╱ ┊ Linear: straight line, then a hard cut at 1
    │  ╱  ┊
  0 ┼─────┴──────
    0     1     2   scene brightness
```

| Mode | Look |
|---|---|
| Linear (yours) | Exact below 1. Above 1, clipped: flat white patches in the sun |
| Reinhard | Soft, a bit gray |
| Filmic, ACES | Film-like contrast. ACES shifts colors |
| AgX | Handles bright saturated colors best (no neon greens) |

`tonemap_exposure` scales the brightness *before* the curve. Pixel-art
textures are picky: a tonemapper can make your grass look washed out, and
exposure brings it back.

**Your turn**
1. Freeze at noon on your hillside view. Take a screenshot per mode, with
   the exposure adjusted so the grass looks like your texture.
2. Same at sunset.
3. Pick one. Write why in a comment in the scene's description or in your
   notes.

**Check:** a set of screenshots and a choice. Nothing looks clipped in the
sun.

**Think:** you tuned the sky's colors in Parts 5 and 6 under Linear. Look at
the sky now. Why does this step have to come before any final tuning?

---

## 7.4 Tune in order

**Why.** Every setting from Parts 4 to 7 changes how the others look. Tuned
in the wrong order, you go round in circles.

**How it works.** Go from what changes **everything** to what changes
**one thing**:

```
tonemapper + exposure   → every pixel
sun / moon colors       → every lit face
sky gradients           → the sky, the ambient, the fog
AO curve + AO_LIGHT_AFFECT → corners
face shading            → block sides
fog start and scatter   → the distance
```

When you change something higher up, go back down the list.

**Your turn**
1. Go down the list once, at noon, sunset and midnight, on your three
   views.
2. Shadows: final biases for a low sun, and the max distance from your 5.6
   table.

**Check:** you're happy with the three views at three times. You didn't
have to go back up the list more than once or twice.

---

## 7.5 After pictures, and the bill

**Why.** Seven parts of world. Time to see how far it came, and to check it
didn't cost you your frame rate.

**Your turn**
1. **After pictures**: the same three views as Part 4.0, same positions,
   at noon. Put them next to the "before" ones.
2. Profile 10 s of flight at noon and 10 s at midnight, like in 4.0. Write
   the worst frame and what the profiler blames.

**Check:** the worst frame time is within 10 % of your Part 4.0 profile. If
it isn't, your tables from 5.6 and 6.6 tell you where to look first.

---

## Make it feel good

- **The Act I screenshot.** Sunset, from the same hilltop as Parts 3 and 4.
  Put the three side by side.
- **A first impression.** Start a new game and watch the first 30 seconds
  as if you'd never seen it: loading screen, first frame, first sunrise.
  Write down one thing that feels off, and fix it.

## Stretch goals

- **Valley mist.** A `FogVolume` (volumetric fog) in low areas at dawn.
  Measure: volumetric fog isn't free.
- **Weather.** Overcast days: other sky gradients, a lower sun energy, a
  closer fog start. Rain is particles.
- **Photo mode.** A key that hides the HUD and freezes time.

## Done when…

- [ ] Fog color from the sky at every time of day (aerial perspective)
- [ ] Sun scatter; one owner for the fog settings
- [ ] A tonemapper and an exposure chosen, with screenshots
- [ ] Tuned in order at noon, sunset and midnight; final shadow settings
- [ ] Before/after pictures of the same 3 views
- [ ] Worst frame time within 10 % of Part 4.0
- [ ] Everything committed

**Next:** Part 8, Saving and loading. When you're done (or stuck), write
`next part`, `hint for 7.x` or `review 7.x` in the Ziva chat.

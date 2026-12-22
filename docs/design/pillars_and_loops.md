# Pillars and loops: draft for critique

> **Outdated draft, kept for reference.** The approved pillars are in
> [`DESIGN.md`](../../DESIGN.md), and the current loops are on the Notion page
> *Pillars and loops*.

A draft built from `DESIGN.md`. Nothing here is decided yet. Edit freely: rewrite
a proposal, or add a note under **Your call**. Once validated, the pillars and
loops move into `DESIGN.md`.

★ = shapes the game most.

---

## 1. ★ Player fantasy

**Proposal:**

> *I arrived alone with my bare hands. Now I look over a valley of towns whose
> people I know by name, fed by machines I designed, built from places only I
> found.*

Each part of the sentence maps to a branch: "places only I found" is exploration,
"people I know by name" is the town, "machines I designed" is automation. "Alone
with my bare hands" is the starting point of the work ladder.

**How to use it:** when a feature doesn't move the player closer to that picture,
it's a stretch goal.

**Your call:**

---

## 2. ★ Pillars, made testable

The pillars in `DESIGN.md` say what we want. To make decisions faster, each one
gets a **test question** to ask of any feature, and what it **rules out**.

| Pillar | Test question | Rules out |
|---|---|---|
| **Your hands first, your town later** | Did the player do this job by hand before a villager or machine takes it over? | Jobs that appear already delegated; a machine for a resource the player never touched |
| **Villagers are people, not machines** | Could the player tell two villagers apart, and name one? | Anonymous worker pools; villagers as a number on a building |
| **Curiosity pays** | What does the player get for going over that hill, and is it different from last time? | Exploration required for tiers; the same loot everywhere; empty biomes |
| **Progress you can feel** | Does this unlock change a *verb* (what you do), not just a number? | Tiers whose reward is only "+20% speed" |
| **Balance** | If the player ignores this branch for an hour, can they still progress in another? | Hard gates between branches (e.g. a tier needing an explored item) |
| **Relax** | Can the player walk away mid-task without losing anything? | Raids, deaths from needs, timers, tool wear, machine breakdowns |

**Proposed change:** "Procedural content" (generated world, authored unlock tree)
reads like a **design rule**, not a pillar: it doesn't say what the player feels.
Proposal: move it to a "Rules" section of `DESIGN.md`.

**Your call:**

---

## 3. ★ Tensions between pillars

Pillars pull against each other. Naming the tension now avoids fixing it by
accident later.

| Tension | Risk | Proposed resolution |
|---|---|---|
| **Relax** vs. **Progress you can feel** | With no threat and no clock, what pushes the player forward? | The pull comes from goals you can see: the next tier's items, a visible villager wish, a landmark on the horizon. Pull, not pressure |
| **Hands first** vs. **Balance** | Early game is all hand work, so it can feel like Minecraft only | The first villager arrives early (Part 18); hand work already feeds a tier (Part 16) and a building (Part 15) |
| **Villagers are people** vs. hardcore optimization | Optimizers will treat villagers as numbers | Optimize their *wellbeing* (happier = faster), not grind them. No mechanic rewards neglect |
| **Curiosity pays** vs. **Balance** ("never required") | If exploration is optional, players may skip it, or feel it's useless | Exploration makes automation *simpler* (alternate recipes, pure nodes), so it saves time without being required |
| **Progress you can feel** vs. accessible complexity | Each tier adds systems; the game can get overwhelming | One new verb per tier; older systems stay as they are |

**Your call:**

---

## 4. ★ Loops at three time scales

### Seconds: the moment-to-moment loop

```mermaid
flowchart LR
  Aim[Aim at something] --> Act[Hold to act: mine, chop, craft, build]
  Act --> Feedback[Feedback: crack, particles, pop]
  Feedback --> Reward[Item in hotbar / block placed]
  Reward --> Aim
```

**Goal:** this loop must feel good on its own, because the player repeats it
thousands of times. Parts 10–11 build it; "Make it feel good" tasks polish it.

### Minutes: the session loop (one evening of play)

```mermaid
flowchart LR
  Goal[Pick a goal: next tier item, a building, a villager need] --> Gather[Gather: nodes, trees, world blocks]
  Gather --> Make[Make: craft, smelt, produce]
  Make --> Place[Place: build, set up a machine]
  Place --> Delegate[Hand off: assign villagers, automate]
  Delegate --> Free[Free time: explore, decorate, optimize]
  Free --> Goal
```

**Goal:** each pass hands one more job off to villagers or machines, so the next
pass starts higher on the work ladder.

### Hours: the progression loop

```mermaid
flowchart LR
  Tier[Tier goal: N complex items] --> Chain[Build the production chain]
  Chain --> Unlock[Tier unlocks: new verbs, buildings, recipes]
  Unlock --> Expand[Expand: more villagers, new towns, further trips]
  Expand --> Find[Find: nodes, alternate recipes, special villagers]
  Find --> Tier
```

**Your call:**

---

## 5. ★ How the branches feed each other, concretely

`DESIGN.md` says each branch feeds the other two. This names *what* flows along
each arrow, so every part can say which arrow it builds.

```mermaid
flowchart LR
  E[🌍 Exploration] -- "resource nodes, better purity" --> A[⚙️ Automation]
  E -- "alternate recipes" --> A
  E -- "special villagers" --> T[🏘️ Town]
  E -- "world blocks: stone, wood, sand" --> T
  T -- "labor: operating, hauling, servicing" --> A
  T -- "roads, tunnels, outposts" --> E
  A -- "tier unlocks: buildings, more villagers" --> T
  A -- "movement abilities, weapons" --> E
```

| Arrow | Built in part(s) |
|---|---|
| Exploration → Automation: nodes | 11, 24 |
| Exploration → Automation: alternate recipes | 30 |
| Exploration → Town: world blocks | 10, 15 |
| Exploration → Town: special villagers | 31 |
| Town → Automation: labor | 21, 27 |
| Town → Exploration: roads, outposts | 32 |
| Automation → Town: buildings, villagers | 16, 25 |
| Automation → Exploration: movement, weapons | 33, 35 |

**What the table shows:** Town → Exploration only arrives in Part 32, and
Automation → Exploration in Part 33. Through Acts II–IV, exploration gives a lot
and gets little back. **Open:** should an early tier (Part 16 or 25) already
give exploration something, like a lantern for caves or a simple map marker?

**Your call:**

---

## 6. Player journey (rough guess)

| Time played | The player… | Feels | Branches |
|---|---|---|---|
| First 5 minutes | Wakes up, breaks blocks, chops a tree, spots a boulder | Curious, free | 🌍 |
| First hour | Mines a node, crafts tools, smelts the first ingots, places a ghost house | Capable | 🌍⚙️🏘️ |
| Hours 2–5 | Builds the first house, unlocks tier 1, meets the first villager | "I'm not alone anymore" | 🏘️⚙️ |
| Hours 5–15 | A small town with jobs and needs; caves; first powered machines | Busy, in control | all three |
| Hours 15–40 | Belts, alternate recipes, special villagers, a second town | Proud, ambitious | all three |
| 40+ | Trains between towns, optimizing throughput and wellbeing, last secrets | Mastery; setting own goals | all three |

**Open:** when does the first villager arrive? The roadmap puts it after the first
tier (Part 16 → 18). If hours 2–5 feel lonely, a villager could come earlier,
for example as a reward for building the first house.

**Your call:**

---

## 7. Open questions this draft raises

Added to the ones in `DESIGN.md`:

1. **Motivation without pressure:** besides tiers, what visible goals pull the
   player forward? (Villager wishes? Landmarks? A town "level"?)
2. **Recruiting:** how does a villager join? Found in the world, attracted by
   housing, or both?
3. **Night:** the day/night cycle exists (Parts 4–5). Does night change anything
   in play, given *Relax*?
4. **What the first tier asks for:** which complex item proves "you mastered
   hand work"?
5. **Exploration's early return** (see 5).

**Your call:**

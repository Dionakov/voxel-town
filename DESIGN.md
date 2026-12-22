# Voxel Town: design

**The town is the factory.** You design a production system as you would in
Satisfactory, but its moving parts are people. You start alone in an endless
block world, grow a camp into a town of a hundred or more, and end up with a
network of towns.

The full design lives in Notion, where the *Game concept* page leads. This file
is the short version to keep next to the code. Numbers are first guesses until
they have been played.

# Design pillars

## The town comes first

Exploration and automation serve the town. If a machine doesn't improve
someone's life, or a system only feeds itself, cut it.

When the player tires of one activity, another should still move them forward:
building, improving the layout, recruiting or exploring.

## Your hands first, your town later

Everything a villager does, the player did by hand first. Delegating should feel like a reward.

The player decides which task is most important by assigning more or fewer villagers to it. This has to feel like an impactful and rewarding decision.

## Villagers should not feel like machines

Villagers have names, visible needs and visible work. The player should be able to differentiate them and feel for them.

In a large town, the player knows the first settlers, the foremen and the rare quirks. The others still have names and faces, but form the crowd.

Quirks have small effects that the player can see.

Attending to the villagers' needs should not feel like a chore and get in the way. It should rather make the player feel like they are people.

## Curiosity pays

The world hides things worth finding: ruins, caves, rare materials, clues.

These things should vary in their difficulty / rarity and have matching rewards.

They should not feel repetitive.

Exploration is needed to find resources and biomes. Only hunting for secrets is optional: secrets make things simpler or faster, and no tier requires one.

## Progress you can feel

Growth is the main reward: more people, more buildings, and work that visibly goes faster. An endgame town should look nothing like the first camp.

Each tier gives the player something new to *do*, not just better numbers.

The player should be able to look forward to the next few unlocks and feel excited when they become available.

The town mechanics should get increasingly more complex, but stay accessible. You shouldn't need a PhD to finish the game.

Hardcore players should be able to optimize / expand their towns to the extreme and measure their success in that.

## Relax

Enemy encounters are never forced on the player. They are a challenge they choose in hope of a reward.

The town cannot be attacked or destroyed.

There are no hard time constraints: even a villager who has been thirsty for a long time is safe, though their productivity will suffer.

The player can always leave. Distant towns keep producing at their last steady rate and never collapse.

# The game in three steps

Each step hands over the work mastered in the one before.

| Step | What the player does | What they hand over |
|---|---|---|
| 1. Your hands | Chop, mine, craft, build a home. Explore, and leave small bases anywhere | Single jobs, to the first villagers |
| 2. Your town | Place homes, workshops, storage and roads. Find what is slow and fix it | The daily running of the town |
| 3. Your network of towns | Found a town in another biome with a few pioneers. Villagers build the road, and the towns trade | Building itself: crews raise streets from saved designs |

# What we take from each inspiration

| Inspiration | What we take |
|---|---|
| Towns | Villagers, jobs, needs, and the pleasure of a growing crowd |
| Satisfactory | Tiers that build on each other, production chains, layouts, bottlenecks, alternate recipes |
| Minecraft | An infinite generated world with biomes, mining and building blocks, caves |

What we do *not* take from Minecraft: survival as the core, material tool ladders, finite ores, forced combat.

# How the town works

## Layout

**Walking distance is the belt speed.** Where things are placed decides how much gets made. A road, a bridge or a tunnel is an upgrade.

Every workplace shows what it makes and what it is waiting for, so the player can see a bottleneck.

## Work: hands, then villagers, then machines

**Machines multiply people and never replace them.** A water wheel lets one miller do the work of several, which feeds more mouths, so the town can grow again.

| Stage | Making things | Moving things |
|---|---|---|
| 1. By hand | The player harvests, mines, crafts simple items | The player carries everything |
| 2. Villagers | Villagers do the same jobs | Villagers haul |
| 3. Simple machines | One person does the work of several (e.g. a water wheel) | Carts, then minecarts |
| 4. Later machines | Need power, and people to run or service them | Belts and trains, only once carts are fun |

Servicing never means breakdown or loss (see *Relax*): an unserviced machine is only slower.

## Buildings are the player's own designs

- The player builds the first building of each type block by block, starting with their home and the Trade Spot.
- It counts if it meets that type's simple rules, such as walls, a roof and a door. It has no set shape.
- Saving it creates a design that villagers can repeat.
- The player can keep several designs per type, replace them, swap materials and move finished buildings.
- Machines are crafted objects, not designs.

## Growing and managing

| Town size | Managing | Recruiting |
|---|---|---|
| Small | Jobs for people one by one | Each villager chosen at the Trade Spot |
| Medium | Goals for crews, each led by a foreman | Small groups arrive when there are homes and food |
| Large | Goals for whole districts | Larger groups arrive; special villagers are still handpicked |

The game is first person. A town map with a planning view comes with the first real town.

## Many towns

Code should treat a town as one of many from the start. Distant towns are not simulated in full: record what each one makes and uses, and apply those rates until the player returns.

# Progression

- **Tiers unlock by meeting the town's wants**, with goods built on those of the tier before.
- Unmet wants slow progress but never punish.
- **Coins** are for trading and recruiting. They don't unlock buildings or recipes.
- **Secrets** found by exploring are optional and improve other aspects of play, e.g. alternate recipes.

| Tier | Villagers | They want | The player produces | It unlocks |
|---|---|---|---|---|
| 1. Camp | 1 to 5 | A home and simple food | Planks, cut stone, apples | Farm, mill, bakery |
| 2. Village | up to ~15 | Bread every day | Wheat, flour, bread | Smithy, carts, water wheel |
| 3. Craft town | up to ~40 | Comfort: lamps, better furniture | Iron, tools, nails | Minecarts, larger buildings |

Later tiers take the town to 100 villagers or more. The second town comes well after tier 3.

# World and resources

- The world is procedurally generated, and so are the villagers' looks and attributes. The unlock tree is not.
- **Resource nodes** (on the surface and in caves) are **infinite** and feed production and tiers.
- **World blocks** broken by the player or villagers mostly feed **town building** (e.g. stone to expand the town).
- Why: the blocks you break scale with the town's footprint, not with progress. If tiers ate world blocks, the world would turn into a wasteland.
- Balancing this may be hard; resource nodes come first.
- Caves exist to hold secrets and resource nodes.

# The prototype

It answers two questions, in this order: is it fun to improve a town by changing its layout, and does a growing crowd feel exciting?

- **In:** a small ready-made area, five named villagers, one chain of farm, mill and bakery with storage. Each job can be done by hand, then assigned. Buildings can be moved and paths laid. Workplaces show their output and what they wait for, and a counter shows bread per day. A button then adds villagers, up to 30, who gather wood and raise a simple house together.
- **Out:** recruiting, coins, needs, tiers, machines, quirks, saved designs, exploration goals and a second town.

# Endgame

Like Satisfactory, the "ending" is inconsequential: a long-term goal before players set their own.

- **Town:** big towns spread across the world, good-looking, with optimized villager wellbeing and productivity.
- **Production:** throughput optimization of the last tier's goods.
- **Exploration:** finding cool-looking spots and every secret.

# Open questions

- Which villager abilities are special and found by exploring?
- What needs do villagers have, and how do they act on them?
- How does the player choose a foreman, and what does a foreman do that a job doesn't?
- How many tiers are there after the first three?
- What does each biome lack and offer, so a second town doesn't repeat the first?
- Power: sources, distribution, and how it fits the voxel world.
- Can the game run a hundred villagers finding their way through a block world?

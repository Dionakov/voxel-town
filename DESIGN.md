# Design pillars

## Your hands first, your town later

Everything a villager does, the player did by hand first. Delegating should feel like a reward.

The player decides which task is most important by assigning more or fewer villagers to it. This has to feels like an impactful and rewarding decision.

## Villagers should not feel like machines

Villagers have names, visible needs and visible work. The player should be able to differentiate them and feel for them.

Attending to the villagers' needs should not feel like a chore and get in the way. It should rather make the player feel like they are people.

## Curiosity pays 

The world hides things worth finding: ruins, caves, rare materials, clues. 

These things should vary in their difficulty / rarity and have matching rewards.

They should not feel repetitive.

## Progress you can feel

Each tech unlock changes *how* you play, not just numbers.

The player should be able to look forward to the next few unlocks and feel excited when they become available. 

The town mechanics should get increasingly more complex, but stay accessible. You shouldn't need a PhD to finish the game. 

Hardcore players should be able to optimize / expand their towns to the extreme and measure their success in that.

## Balance

This is as much an exploration game as it is a sandbox building game as it is an automation game. 

When the player gets tired of one aspect of the game, they should be able to engage in another aspect and keep progressing.

## Relax

Enemy encounters are never forced on the player. They are a challenge they choose in hope of a reward. 

The town cannot be attacked or destroyed. 

There are no hard time constraints: even a villager who has been thirsty for a long time is safe, though their productivity will suffer.

## Procedural content

The world is procedurally generated. The unlock tree is not.

The villagers looks and attributes are generated.

# The three branches

The game borrows from three games, in balance. None of them should dominate.

| Branch | Inspiration | What we take |
|---|---|---|
| Exploration | Minecraft | An infinite generated world with biomes, mining and building blocks, caves |
| Town | Towns | Villagers, jobs, needs, buildings, towns spread across the world |
| Automation | Satisfactory | Machines, logistics, production chains, tiered unlocks, alternate recipes |

What we do *not* take from Minecraft: survival as the core, material tool ladders, finite ores, forced combat.

## Each branch feeds the other two

This is the core of the design. When the player gets tired of one branch, they progress in another, and that makes the other branches easier.

| From | Gives |
|---|---|
| Automation (tech tiers) | Weapon recipes, better movement abilities, more and better buildings, so more villagers |
| Exploration | Alternate recipes, special villagers with unique abilities, resource nodes |
| Town | Optimized production; villagers help exploration by building roads, tunnels, and more |

Exploration rewards make automation less tedious and less complex. Exploration is never required to progress the tiers.

(Rough starter ideas, to expand and refine.)

## Work: hands, then villagers, then machines

The same ladder applies to making things and to moving them.

| Stage | Making things | Moving things |
|---|---|---|
| 1. By hand | The player harvests, mines, crafts simple items | The player carries everything |
| 2. Villagers | Villagers do the same jobs | Villagers haul |
| 3. Low-tech machines | Faster, more options; need the player or a villager to operate them | |
| 4. Complex machines | Run on their own; unlocked later; need power; lose efficiency until serviced by the player or a villager | Belts, then trains; need power and servicing |

Servicing never means breakdown or loss (see *Relax*): an unserviced machine is only slower.

## Progression

- Main techs, buildings and recipes are grouped in **tiers**, like Satisfactory.
- A tier is unlocked by **producing a set number of complex items** that need the current tier's new unlocks.
- **Exploration unlocks** are optional and improve other aspects of play, e.g. alternate recipes found in the world.

## Resources

- **Resource nodes** (on the surface and in caves) are **infinite** and feed automation and tier progression.
- **World blocks** broken by the player or villagers mostly feed **town building** (e.g. stone to expand the town).
- Why: the blocks you break scale with the town's footprint, not with tech progress. If tiers ate world blocks, the world would turn into a wasteland.
- Balancing this may be hard; resource nodes come first.
- Caves exist to hold secrets and resource nodes.

## The player

First person, for now. How to handle a large, complex world from first person (maps, planning tools, a top-down view) is a problem for much later.

## Endgame

Each branch has its own long-term goal. Like Satisfactory, the "ending" is inconsequential: a long-term goal before players set their own.

- **Automation:** throughput optimization of the last tier's items.
- **Town:** big towns spread across the world, good-looking, with optimized villager wellbeing and productivity.
- **Exploration:** finding cool-looking spots and every secret.

Hardcore players should be able to optimize throughput, but it is too early to design for that.

# Open questions

- Which villager abilities are special and found by exploring?
- How exactly do town and automation share resources without one starving the other?
- What makes a "complex item" for a tier, and how many tiers?
- Power: sources, distribution, and how it fits the voxel world.

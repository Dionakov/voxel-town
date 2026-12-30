# Villagers: design decisions

Edit freely. These are first guesses, made to get a villager walking. Change any of them.

## Walking

- A villager is two blocks tall. They climb one block, by jumping, and drop three at most.
- They swim at the surface, at half their walking speed. They go around water when the way around is short.
- They walk 3 blocks per second. The player walks 4.3.
- When a block changes on their way, they look for another way. Without one, they give up.
- When the ground goes, they fall. Falling never hurts.
- They walk through each other and through the player. Nobody can place a block inside a villager.

## Without work

- They stroll within 8 blocks of where they were added or last sent, with pauses of 1 to 5 seconds.
- They never pick a place they couldn't come back from.

## Skills

- A villager has 0 to 5 stars in each job. Each star makes the work itself 10% faster, never the walking.
- About 30 minutes of doing the job earn a star. Whoever helps everywhere earns stars in what they do at the time. Skills never go down.
- The fifth star makes a master: a title beside the name, and 20% more speed. A master works 1.7 times as fast as a beginner.
- Newcomers have 0 to 2 stars in most jobs, rarely 3 or 4, even in jobs that the town doesn't have yet. The player sees them at the trade counter.
- Foremen and the + buttons send the most skilled person to a job first.

## Look

- Kenney's Blocky Characters, 1.8 blocks tall. Eight characters that look like townspeople give 8 heads, 8 tops and 8 pairs of trousers, and each newcomer gets a random mix. It only changes how they look.
- About one newcomer in three wears one of four hats, made of boxes.
- A top shows hands and a neck, so its picture exists in three skin tones. `dev/labs/villager_lab.tscn` shows a crowd.
- The pack also has robots, a ninja, a pirate, a zombie and others, which could suit rare villagers.
- The model has more animations for later, such as picking something up, using something, sitting and nodding.

## Saving

- The world's save keeps where each villager is, where they are going, where they stroll and what they wear.

## Not decided or not built

- Doors: there is no door block yet.
- Needs, jobs and orders.

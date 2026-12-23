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

## Saving

- The world's save keeps where each villager is, where they are going and where they stroll.

## Not decided or not built

- Doors: there is no door block yet.
- Names, faces and stats: they come with recruiting.
- Needs, jobs and orders.
- Art: villagers are plain boxes until there is a model or a skin for them.

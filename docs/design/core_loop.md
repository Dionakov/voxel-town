# The core loop: design decisions

Edit freely. This is the first rough version of the whole loop, made to be played and changed. The approved
design is in Notion ("Game concept", "The first hour"); this file says how the first version fills its gaps.
**Guess** marks what nobody has approved yet. Numbers live in `.tres` files, not here, unless they explain a choice.

## The loop

1. Fell trees, eat an apple, craft planks and a carpentry bench.
2. Build a home, block by block.
3. Build a Trade Spot, put food in a chest, and welcome a villager who has a home waiting.
4. Put down a chest, give the villager a job, and set how much of each good the town should keep.
5. Welcome more people. When the camp's wants are met, wheat, the mill and the bakery unlock.
6. Lay out farm, mill and bakery so that bread keeps up with the town.

A list of goals on the screen leads through these steps. Finishing a stage unlocks the recipes of the next one.

## Gathering

- Breaking any log of a tree fells the whole tree. It takes as long as breaking its logs one by one.
- A tree is a group of joined logs that touches leaves. **Guess:** at least 5 leaves, so a log wall is not a tree.
- A felled tree gives its logs, 4 fiber, 1 or 2 seeds and sometimes an apple. It doesn't grow back.
- A shovel digs earth, sand, clay and snow faster. Only the player uses it: builders dig with their hammer.
- A hoe turns grass or dirt into a field. The first seed planted there chooses the crop of the whole field: wheat, trees or
  apple trees. Villagers plant the rest with seeds from the chests. They fell wild trees too, but they never plant outside
  a field. To change the crop, plant another seed in an empty place.
- A tree seed planted on grass or dirt grows into a tree. **Guess:** in 15 minutes, a third of a day, to be seen in one sitting.
- Right-click picks apples from an apple tree. **Guess:** they grow back in 10 minutes.
- The player gets hungry. Apples and bread help. Empty hunger only slows the player (**guess**), and never kills.

## Crafting

- The bag shows the recipes that can be made here: by hand, and at the stations within reach. A switch shows the others.
  Filters show only goods, workstations, building, furniture or tools, or several of them.
- A missing ingredient is made first, when the bag holds enough for it and its own station is within reach.
- The player takes the recipe's time, like a villager. They can walk around the station meanwhile, but not away from it, and order more things to make after.
- Recipes and amounts come from the Trade Spot economy draft.

## Buildings

- A building is a room the player built around one special block, which decides its type.
- A room is closed: walls, a roof, and a floor that isn't bare ground. Doors and glass count as walls.
- Doors open by themselves for anyone. Nobody has to click them, and villagers never get locked in.

| Building | Special block | Also needs |
|---|---|---|
| Home | Bed | Door, table, chair |
| Trade Spot | Trade counter | Door |
| Mill | Millstone | Door |
| Bakery | Oven | Door |
| Smithy | Furnace | Door, anvil |

- Right-click on the special block shows which rules are met.
- **Guess:** a home sleeps one person per bed.
- The carpentry bench and the trade counter are two blocks wide. The second block goes to the left of where the player aims.
- A bed is two blocks long. It is placed at the foot, and the pillow goes one block further away from the player. If there is
  no room for the pillow, the game says so. R turns the bed around its foot, to the next side that has room.
- The player can keep one bed for themselves, on the screen of the bed. Nobody else gets it, and nothing asks the player to do so.
- **Guess:** a bench, a chest and fields need no building.

## Building high

- Scaffolding is made by hand: 2 planks give 8. The player walks into it, and goes up with the jump key and down with Ctrl. They
  stay at the height where they let go, to build from there, and stand on top.
- The place button shows a see-through column that grows up to where the player looks, and stops below a ceiling. A second press
  places it, and the break button cancels.
- Holding the place button on scaffolding for 1.5 seconds takes the whole column down, back into the bag.
- Only the player uses it. Builders reach any height, and scaffolding never becomes a part of a design.

## Saved designs

Approved: the first building of each type is built by hand, then saved; several designs per type; other materials;
a design is the exact blocks of the building, whatever its shape, and the player corrects them by pointing.

- P, while looking at a finished building or standing inside, saves it. P again to choose a design and place it.
- The game starts from the room and follows every placed block that touches it, diagonals included. It stops at the
  next building, at roads and rails, and at ground. **Guess:** it also stops 16 blocks from the room.
- Moving a building or taking it down starts with the same selection. A wall shared with the next building stays.
- A design keeps how deep the building sits in the ground. Untouched ground and trees stay out of it.
- A copy needs space for its own blocks and for its closed rooms, and nothing else. So a building can go around a tree.
- Placing it makes a construction site. **Guess:** nothing is paid in advance, and a site refuses water, resource nodes
  and whatever people built, but takes away ground, plants and trees.
- What is left to do is read from the world. So the player can help by hand, and saves can't get out of step.
- Walls, a floor or a roof of one kind of block are a construction site too: two corners, a height, and the block in hand.
- A zone to dig up is a construction site that wants air. It is how the town gets clay and sand.
- **Guess:** cancelling a site leaves what is already built.
- **Guess:** changing materials is for one copy. The saved design keeps its own.
- **Guess:** a new design goes into the category of its building type, such as "Home". The player can type another
  category, which exists as long as a design is in it.
- A design can be copied as text and pasted by another player, with the materials that the screen shows. The game
  refuses a text with blocks that nobody can place.

## Trading and recruiting

- The Trade Spot buys from the player's bag and from the chests, in Toxels. The chests keep half of each stock goal. Each sale lowers the price of that item; prices recover with time.
- Three people are for hire at first. Another comes every 5 minutes until there are 8, and nobody leaves. The next one is
  of the kind that the list has the fewest of. An ordinary one costs 1,000, one with a drawback 750, one with a talent 2,500.
  The first villager costs 500, unless they have a talent.
- Recruiting needs a free bed in a valid home.
- People also come for free and ask to stay. They need a Trade Spot, a free bed, and 3 meals in the chests for each villager
  and each newcomer. **Guess:** the first comes a minute after that, and the next ones every 5 minutes. From 8 villagers on,
  groups come every 10 minutes. The trade counter and the Villagers tab say when somebody comes, or why nobody does.
- The player sees who it is before answering. Whoever is sent away is replaced after the same time.

## Villagers at work

- Chests hold the town's stock. A villager takes from and brings to the nearest chest that will do.
- The town has a list of tasks, each with a goal: keep this much in stock. The player changes the goals.
- Each villager has one or several jobs, or helps everywhere. They do what is missing most among the tasks of their jobs.

| Job | Tasks |
|---|---|
| Builder | Clear the ground of a construction site, bring blocks from a chest, build. When no block is ready, make one that is missing, if one recipe is enough |
| Woodcutter | Fell trees, and plant fields of trees |
| Gatherer | Pick apples |
| Miner | Mine a resource node |
| Carpenter | Make planks and cut stone at a bench, and the furniture that construction sites are missing |
| Farmer | Harvest ripe wheat and sow it again |
| Miller | Grind flour in a mill |
| Baker | Bake bread in a bakery |
| Smith | Make iron, nails and tools in a smithy |

- What construction sites are missing counts on top of the stock goals: builders are never stopped by a goal.
- **Guess:** builders reach 3 blocks sideways and any height, take half a second per block, and throw dug ground and rock away.
- **Guess:** they work within 48 blocks of any chest, and carry 8 items. A chest beside a far mine makes an outpost.
- A villager without work says why, in the town screen and over their head: no chest, no ripe wheat, goal reached.
- What a villager can't get to, they leave alone for a minute. After five failures in a row they are put back beside their bed.
- **Guess:** a new villager has no job until the player gives one.

## Needs

- Food and rest, from 0 to 100. Villagers eat from a chest, and sleep in their bed.
- **Guess:** they look after a need at 40, slow down below 15, and work at half speed at 0. Nobody dies or leaves.

## Stages

| Stage | Goals | Unlocks |
|---|---|---|
| Settle in | Fell a tree, eat, craft a bench, build a home | Trade counter, chest, first decorations, the town screen |
| Open the gates | Build a Trade Spot, put down a chest, welcome someone, give them a job | Cut stone, decorations of stone, the designs screen |
| Camp | 3 villagers; 40 planks, 20 cut stone and 20 apples in stock | Wheat fields, millstone, oven, paving, more decorations |
| Daily bread | A field, a mill, a bakery, 30 blocks of paving, 8 villagers, 60 bread made in a day | Furnace, anvil, iron, nails, tools, timber-framed walls, roof tiles |
| Smithy | A chest beside an iron node, 20 iron ore, an anvil, a smithy, 10 iron made in a day, 3 villagers with a tool | Water wheel, hand cart |
| Wheels | A water wheel, 3 villagers with a cart, 12 villagers, 90 bread made in a day | Lamp, cupboard, rug |
| Comfort | 8 beds in a comfortable home, 8 villagers with an iron tool, 15 villagers | See [tiers.md](tiers.md) |

## Left out on purpose

- A bed of the player's own that moves the respawn point: nothing makes the player respawn yet, except falling out of the world.
- Water, happiness, foremen, quirks beyond speed and strength, treasure, the town map, roads that speed people up.
- Machines, carts, metal. Ore can only be sold.
- A second town. The code keeps a town as one object, so that there can be several.
